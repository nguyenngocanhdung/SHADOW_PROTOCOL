using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Giao diện điều khiển cho Mobile (Android):
/// - Bên trái: Virtual Joystick cảm ứng đa điểm để di chuyển 8 hướng.
/// - Bên phải: 3 nút tương tác bố trí theo layout bàn chân gấu trúc (Panda Paw):
///     + Nút chính (lòng bàn chân): TERMINAL (Extract Data)
///     + Ngón trái: GATE (Bấm nút mở cổng)
///     + Ngón trên: CAM (Vô hiệu hóa Camera an ninh)
/// Tự động ẩn khi mở Terminal, Pause, Victory hoặc Game Over.
/// </summary>
public class MobileControlsUI : MonoBehaviour
{
    public static MobileControlsUI Instance { get; private set; }

    /// <summary>Vector di chuyển hiện tại từ Virtual Joystick (độ dài 0..1). Luôn trả về zero trên PC.</summary>
    public static Vector2 JoystickInput =>
        PlatformInput.IsMobile && Instance != null && Instance.joystick != null && Instance.controlsRoot != null && Instance.controlsRoot.activeInHierarchy
            ? Instance.joystick.Direction
            : Vector2.zero;

    [Header("Hiển thị")]
    [Tooltip("Chỉ dùng trong Unity Editor để test nhanh giao diện Mobile trên Game View. Khi Build PC sẽ luôn tự tắt, Build Android sẽ luôn tự bật.")]
    [SerializeField] private bool simulateMobileInEditor = false;

    [Header("Kích thước & Vị trí (1920x1080 Canvas)")]
    [SerializeField] private float joystickOuterSize = 210f;
    [SerializeField] private float joystickHandleSize = 86f;
    [SerializeField] private Vector2 joystickAnchoredPos = new Vector2(165f, 160f);

    private GameObject controlsRoot;
    private VirtualJoystick joystick;

    private PawActionButton terminalPawBtn;
    private PawActionButton gatePawBtn;
    private PawActionButton cameraPawBtn;

    private InteractionController interactionController;
    private MissionManager missionManager;
    private PlayerHealth playerHealth;
    private TerminalUI terminalUI;

    private Sprite circleSprite;
    private Texture2D circleTexture;
    private Sprite ringSprite;
    private Texture2D ringTexture;

    private static readonly Color CyanColor = new Color(0f, 0.898f, 1f, 1f);
    private static readonly Color GreenColor = new Color(0.29f, 0.87f, 0.5f, 1f);
    private static readonly Color OrangeColor = new Color(1f, 0.56f, 0.18f, 1f);
    private static readonly Color DarkFill = new Color(0.039f, 0.067f, 0.118f, 0.88f);

    private struct PawActionButton
    {
        public Button Button;
        public Image FillImage;
        public Image RingImage;
        public TextMeshProUGUI Label;
        public TextMeshProUGUI SubLabel;
        public CanvasGroup CanvasGroup;
        public Color AccentColor;
    }

    public static MobileControlsUI EnsureInstance()
    {
        if (Instance != null) return Instance;

        MobileControlsUI existing = FindFirstObjectByType<MobileControlsUI>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("MobileControlsUI");
        return go.AddComponent<MobileControlsUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        PlatformInput.SimulateMobileInEditor = simulateMobileInEditor;
    }

    private void Start()
    {
        PlatformInput.SimulateMobileInEditor = simulateMobileInEditor;
        if (!PlatformInput.IsMobile)
        {
            return;
        }

        RefreshReferences();
        BuildControlsUI();
        UpdateVisibility();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (circleSprite != null) Destroy(circleSprite);
        if (circleTexture != null) Destroy(circleTexture);
        if (ringSprite != null) Destroy(ringSprite);
        if (ringTexture != null) Destroy(ringTexture);
    }

    private void Update()
    {
#if UNITY_EDITOR
        PlatformInput.SimulateMobileInEditor = simulateMobileInEditor;
        if (PlatformInput.IsMobile && controlsRoot == null)
        {
            RefreshReferences();
            BuildControlsUI();
        }
#endif
        if (controlsRoot == null) return;

        bool visible = UpdateVisibility();
        if (!visible) return;

        if (interactionController == null)
        {
            interactionController = FindFirstObjectByType<InteractionController>();
        }

        bool canTerminal = interactionController != null && interactionController.CanInteractComputer;
        bool canGate = interactionController != null && interactionController.CanInteractGate;
        bool canCamera = interactionController != null && interactionController.CanInteractCamera;

        UpdatePawButtonState(terminalPawBtn, canTerminal);
        UpdatePawButtonState(gatePawBtn, canGate);
        UpdatePawButtonState(cameraPawBtn, canCamera);
    }

    private void RefreshReferences()
    {
        interactionController = FindFirstObjectByType<InteractionController>();
        missionManager = FindFirstObjectByType<MissionManager>();
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
    }

    private bool UpdateVisibility()
    {
        if (controlsRoot == null) return false;

        bool platformAllowed = PlatformInput.IsMobile;
        bool isPaused = missionManager != null && missionManager.IsPaused;
        bool isWon = missionManager != null && missionManager.missionCompleted;
        bool isDead = playerHealth != null && playerHealth.IsDead;
        bool isTerminalOpen = terminalUI != null && terminalUI.IsOpen;

        bool shouldShow = platformAllowed && !isPaused && !isWon && !isDead && !isTerminalOpen;

        if (controlsRoot.activeSelf != shouldShow)
        {
            if (!shouldShow && joystick != null)
            {
                joystick.ResetJoystick();
            }

            controlsRoot.SetActive(shouldShow);
        }

        return shouldShow;
    }

    private void BuildControlsUI()
    {
        if (controlsRoot != null) return;

        Canvas canvas = FindGameplayCanvas();
        if (canvas == null) return;

        TMP_FontAsset font = canvas.GetComponentInChildren<TMP_Text>(true)?.font;
        CreateProceduralSprites();

        Transform safeParent = SafeAreaFitter.GetOrCreateSafeAreaRoot(canvas);
        controlsRoot = new GameObject("MobileControlsRoot", typeof(RectTransform));
        controlsRoot.transform.SetParent(safeParent != null ? safeParent : canvas.transform, false);

        RectTransform rootRect = controlsRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        controlsRoot.transform.SetAsFirstSibling();

        BuildLeftJoystick(controlsRoot.transform);
        BuildRightPandaPawButtons(controlsRoot.transform, font);
    }

    private void BuildLeftJoystick(Transform parent)
    {
        GameObject joyBase = new GameObject("MobileJoystick", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VirtualJoystick));
        joyBase.transform.SetParent(parent, false);

        RectTransform baseRect = joyBase.GetComponent<RectTransform>();
        baseRect.anchorMin = new Vector2(0f, 0f);
        baseRect.anchorMax = new Vector2(0f, 0f);
        baseRect.pivot = new Vector2(0.5f, 0.5f);
        baseRect.anchoredPosition = joystickAnchoredPos;
        baseRect.sizeDelta = new Vector2(joystickOuterSize, joystickOuterSize);

        Image baseImg = joyBase.GetComponent<Image>();
        baseImg.sprite = circleSprite;
        baseImg.color = new Color(0.039f, 0.067f, 0.118f, 0.52f);

        // Viền phát sáng nhẹ quanh joystick
        GameObject baseRing = new GameObject("Ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        baseRing.transform.SetParent(joyBase.transform, false);
        RectTransform ringRect = baseRing.GetComponent<RectTransform>();
        ringRect.anchorMin = Vector2.zero;
        ringRect.anchorMax = Vector2.one;
        ringRect.offsetMin = Vector2.zero;
        ringRect.offsetMax = Vector2.zero;
        Image ringImg = baseRing.GetComponent<Image>();
        ringImg.sprite = ringSprite;
        ringImg.color = new Color(CyanColor.r, CyanColor.g, CyanColor.b, 0.55f);
        ringImg.raycastTarget = false;

        // Núm kéo (Handle)
        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleObj.transform.SetParent(joyBase.transform, false);
        RectTransform handleRect = handleObj.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0.5f, 0.5f);
        handleRect.anchorMax = new Vector2(0.5f, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.anchoredPosition = Vector2.zero;
        handleRect.sizeDelta = new Vector2(joystickHandleSize, joystickHandleSize);

        Image handleImg = handleObj.GetComponent<Image>();
        handleImg.sprite = circleSprite;
        handleImg.color = new Color(CyanColor.r, CyanColor.g, CyanColor.b, 0.82f);
        handleImg.raycastTarget = false;

        // Tâm sáng nhỏ trên núm kéo
        GameObject innerDot = new GameObject("CenterDot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        innerDot.transform.SetParent(handleObj.transform, false);
        RectTransform dotRect = innerDot.GetComponent<RectTransform>();
        dotRect.anchorMin = new Vector2(0.5f, 0.5f);
        dotRect.anchorMax = new Vector2(0.5f, 0.5f);
        dotRect.pivot = new Vector2(0.5f, 0.5f);
        dotRect.anchoredPosition = Vector2.zero;
        dotRect.sizeDelta = new Vector2(joystickHandleSize * 0.42f, joystickHandleSize * 0.42f);
        Image dotImg = innerDot.GetComponent<Image>();
        dotImg.sprite = circleSprite;
        dotImg.color = new Color(0.95f, 0.99f, 1f, 0.9f);
        dotImg.raycastTarget = false;

        joystick = joyBase.GetComponent<VirtualJoystick>();
        joystick.Initialize(baseRect, handleRect, (joystickOuterSize - joystickHandleSize) * 0.5f);
    }

    private void BuildRightPandaPawButtons(Transform parent, TMP_FontAsset font)
    {
        // Cụm 3 nút theo layout bàn chân gấu trúc (Panda Paw) ở góc dưới bên phải:
        //         (CAM)
        //  (GATE)
        //         [DATA]   <- nút chính lớn nhất vừa tầm ngón cái phải
        GameObject pawCluster = new GameObject("PandaPawControls", typeof(RectTransform));
        pawCluster.transform.SetParent(parent, false);

        RectTransform clusterRect = pawCluster.GetComponent<RectTransform>();
        clusterRect.anchorMin = new Vector2(1f, 0f);
        clusterRect.anchorMax = new Vector2(1f, 0f);
        clusterRect.pivot = new Vector2(1f, 0f);
        clusterRect.anchoredPosition = Vector2.zero;
        clusterRect.sizeDelta = new Vector2(360f, 340f);

        // 1. Nút chính (lòng bàn chân): TERMINAL / DATA
        terminalPawBtn = CreatePawButton(
            pawCluster.transform,
            "PawBtn_Terminal",
            "DATA",
            "TERMINAL",
            new Vector2(-115f, 108f),
            122f,
            CyanColor,
            font,
            OnTerminalButtonClicked
        );

        // 2. Ngón trái: GATE / BUTTON
        gatePawBtn = CreatePawButton(
            pawCluster.transform,
            "PawBtn_Gate",
            "GATE",
            "BUTTON",
            new Vector2(-248f, 146f),
            92f,
            GreenColor,
            font,
            OnGateButtonClicked
        );

        // 3. Ngón trên: CAMERA
        cameraPawBtn = CreatePawButton(
            pawCluster.transform,
            "PawBtn_Camera",
            "CAM",
            "DISABLE",
            new Vector2(-156f, 244f),
            92f,
            OrangeColor,
            font,
            OnCameraButtonClicked
        );
    }

    private PawActionButton CreatePawButton(
        Transform parent,
        string objectName,
        string mainText,
        string subText,
        Vector2 anchoredPos,
        float diameter,
        Color accent,
        TMP_FontAsset font,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(diameter, diameter);

        Image fillImg = btnObj.GetComponent<Image>();
        fillImg.sprite = circleSprite;
        fillImg.color = DarkFill;

        // Vòng viền phát sáng tròn
        GameObject ringObj = new GameObject("Ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ringObj.transform.SetParent(btnObj.transform, false);
        RectTransform ringRect = ringObj.GetComponent<RectTransform>();
        ringRect.anchorMin = Vector2.zero;
        ringRect.anchorMax = Vector2.one;
        ringRect.offsetMin = Vector2.zero;
        ringRect.offsetMax = Vector2.zero;
        Image ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = ringSprite;
        ringImg.color = accent;
        ringImg.raycastTarget = false;

        // Nhãn chính
        TextMeshProUGUI label = CreatePawLabel(
            btnObj.transform,
            "Label",
            mainText,
            diameter * 0.22f,
            Color.white,
            new Vector2(0f, diameter * 0.08f),
            new Vector2(diameter * 0.82f, diameter * 0.34f),
            font
        );

        // Nhãn phụ nhỏ bên dưới
        TextMeshProUGUI subLabel = CreatePawLabel(
            btnObj.transform,
            "SubLabel",
            subText,
            diameter * 0.125f,
            accent,
            new Vector2(0f, -diameter * 0.16f),
            new Vector2(diameter * 0.82f, diameter * 0.24f),
            font
        );

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = fillImg;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.75f, 0.9f, 0.95f, 1f);
        colors.disabledColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
        AudioManager.AttachClickSound(btn);

        CanvasGroup cg = btnObj.GetComponent<CanvasGroup>();
        cg.alpha = 0.98f;

        fillImg.color = new Color(
            Mathf.Lerp(DarkFill.r, accent.r, 0.28f),
            Mathf.Lerp(DarkFill.g, accent.g, 0.28f),
            Mathf.Lerp(DarkFill.b, accent.b, 0.28f),
            0.94f);

        btnObj.SetActive(false);

        return new PawActionButton
        {
            Button = btn,
            FillImage = fillImg,
            RingImage = ringImg,
            Label = label,
            SubLabel = subLabel,
            CanvasGroup = cg,
            AccentColor = accent
        };
    }

    private static TextMeshProUGUI CreatePawLabel(
        Transform parent,
        string name,
        string text,
        float fontSize,
        Color color,
        Vector2 anchoredPos,
        Vector2 size,
        TMP_FontAsset font)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = 2f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 9f;
        tmp.fontSizeMax = fontSize;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        return tmp;
    }

    private static void UpdatePawButtonState(PawActionButton paw, bool isAvailable)
    {
        if (paw.Button == null) return;

        GameObject btnObj = paw.Button.gameObject;
        if (btnObj.activeSelf != isAvailable)
        {
            btnObj.SetActive(isAvailable);
        }

        paw.Button.interactable = isAvailable;
    }

    private void OnTerminalButtonClicked()
    {
        if (interactionController == null) interactionController = FindFirstObjectByType<InteractionController>();
        interactionController?.TryInteractComputer();
    }

    private void OnGateButtonClicked()
    {
        if (interactionController == null) interactionController = FindFirstObjectByType<InteractionController>();
        interactionController?.TryInteractGate();
    }

    private void OnCameraButtonClicked()
    {
        if (interactionController == null) interactionController = FindFirstObjectByType<InteractionController>();
        interactionController?.TryInteractCamera();
    }

    private Canvas FindGameplayCanvas()
    {
        if (terminalUI != null)
        {
            Canvas c = terminalUI.GetComponentInParent<Canvas>();
            if (c != null) return c;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay || canvases[i].renderMode == RenderMode.ScreenSpaceCamera)
            {
                return canvases[i];
            }
        }

        return canvases.Length > 0 ? canvases[0] : null;
    }

    private void CreateProceduralSprites()
    {
        if (circleSprite == null)
        {
            circleTexture = BuildCircleTexture(128, isRing: false, ringThicknessPx: 0f);
            circleSprite = Sprite.Create(circleTexture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f);
        }

        if (ringSprite == null)
        {
            ringTexture = BuildCircleTexture(128, isRing: true, ringThicknessPx: 5.5f);
            ringSprite = Sprite.Create(ringTexture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    private static Texture2D BuildCircleTexture(int size, bool isRing, float ringThicknessPx)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float center = (size - 1) * 0.5f;
        float outerRadius = center - 1.5f;
        float innerRadius = outerRadius - ringThicknessPx;

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha;
                if (!isRing)
                {
                    alpha = Mathf.Clamp01(outerRadius - dist + 0.5f);
                }
                else
                {
                    float outerEdge = Mathf.Clamp01(outerRadius - dist + 0.5f);
                    float innerEdge = Mathf.Clamp01(dist - innerRadius + 0.5f);
                    alpha = outerEdge * innerEdge;
                }

                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }
}

/// <summary>
/// Virtual Joystick hỗ trợ đa điểm (multi-touch Android + kéo chuột trong Editor).
/// </summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private RectTransform backgroundRect;
    private RectTransform handleRect;
    private float maxRadius = 60f;
    private const float DeadZone = 0.12f;

    private int activePointerId = int.MinValue;

    public Vector2 Direction { get; private set; }

    public void Initialize(RectTransform bg, RectTransform handle, float radius)
    {
        backgroundRect = bg;
        handleRect = handle;
        maxRadius = Mathf.Max(20f, radius);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId != int.MinValue) return;

        activePointerId = eventData.pointerId;
        UpdateStick(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId) return;

        UpdateStick(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId) return;

        ResetJoystick();
    }

    private void OnDisable()
    {
        ResetJoystick();
    }

    public void ResetJoystick()
    {
        activePointerId = int.MinValue;
        Direction = Vector2.zero;

        if (handleRect != null)
        {
            handleRect.anchoredPosition = Vector2.zero;
        }
    }

    private void UpdateStick(PointerEventData eventData)
    {
        if (backgroundRect == null) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                backgroundRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
        {
            return;
        }

        Vector2 clamped = Vector2.ClampMagnitude(localPoint, maxRadius);
        if (handleRect != null)
        {
            handleRect.anchoredPosition = clamped;
        }

        Vector2 normalized = clamped / maxRadius;
        Direction = normalized.magnitude < DeadZone ? Vector2.zero : normalized;
    }
}
