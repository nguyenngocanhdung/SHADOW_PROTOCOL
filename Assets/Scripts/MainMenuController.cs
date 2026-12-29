using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    /// <summary>
    /// Nếu bật true trước khi load scene MainMenu (vd: từ nút Level Select sau khi thắng màn),
    /// MainMenu sẽ mở thẳng sang bảng Level Selector.
    /// </summary>
    public static bool OpenLevelSelectorOnLoad { get; set; }

    [Header("Panels (Để trống sẽ tự tìm trong MainMenuCanvas và tự tạo LevelSelectorPanel)")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject levelSelectorPanel;

    [Header("Danh sách màn chơi (Grid)")]
    [Tooltip("Tổng số ô màn chơi hiển thị trên Grid (vd: 10 = 5x2, 15 = 5x3).")]
    [SerializeField] private int totalLevels = 10;
    [Tooltip("Tiền tố tên scene tự động: 'Lv' -> ô 1 mở 'Lv1', ô 2 mở 'Lv2'...")]
    [SerializeField] private string levelScenePrefix = "Lv";
    [Tooltip("Tùy chọn: ghi đè tên scene riêng cho từng màn theo thứ tự (để trống sẽ tự dùng Lv1, Lv2...).")]
    [SerializeField] private string[] customLevelSceneNames;

    [Tooltip("Bật: tự khóa các ô màn chưa có trong Build Settings.")]
    [SerializeField] private bool disableUnavailableLevels = true;

    [Header("Grid Layout & Style")]
    [SerializeField] private int gridColumns = 5;
    [SerializeField] private Vector2 cellSize = new Vector2(110f, 110f);
    [SerializeField] private Vector2 cellSpacing = new Vector2(22f, 22f);
    [SerializeField] private Color panelBackgroundColor = new Color(0.039f, 0.067f, 0.118f, 0.94f);
    [SerializeField] private Color accentCyanColor = new Color(0f, 0.898f, 1f, 1f);
    [SerializeField] private Color levelButtonColor = new Color(0.063f, 0.165f, 0.271f, 0.96f);
    [SerializeField] private Color lockedButtonColor = new Color(0.075f, 0.098f, 0.137f, 0.72f);
    [SerializeField] private Color backButtonColor = new Color(0.118f, 0.149f, 0.208f, 0.96f);

    private readonly List<GameObject> mainMenuObjects = new List<GameObject>();
    private bool isResolved;

    private void Awake()
    {
        ResolvePanels();
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (OpenLevelSelectorOnLoad)
        {
            OpenLevelSelectorOnLoad = false;
            ShowLevelSelector();
        }
        else
        {
            ShowMainMenu();
        }
    }

    private void Update()
    {
        // Chỉ cho phép bấm Esc quay lại Main Menu trên PC (tắt Esc trên Mobile)
        if (PlatformInput.IsDesktop && levelSelectorPanel != null && levelSelectorPanel.activeSelf && PlatformInput.WasEscapePressedThisFrame())
        {
            ShowMainMenu();
        }
    }

    /// <summary>Gắn vào nút PLAY trên Main Menu -> mở Level Selector và ẩn Main Menu.</summary>
    public void PlayGame()
    {
        ShowLevelSelector();
    }

    /// <summary>Mở bảng chọn màn và ẩn hoàn toàn giao diện Main Menu.</summary>
    public void ShowLevelSelector()
    {
        ResolvePanels();

        SetMainMenuVisible(false);

        if (levelSelectorPanel != null)
        {
            levelSelectorPanel.SetActive(true);
            levelSelectorPanel.transform.SetAsLastSibling();
        }
    }

    /// <summary>Quay lại Main Menu và ẩn bảng chọn màn.</summary>
    public void ShowMainMenu()
    {
        ResolvePanels();

        if (levelSelectorPanel != null)
        {
            levelSelectorPanel.SetActive(false);
        }

        SetMainMenuVisible(true);
    }

    /// <summary>Alias cho nút Back trên Level Selector.</summary>
    public void BackToMainMenu()
    {
        ShowMainMenu();
    }

    private void SetMainMenuVisible(bool visible)
    {
        for (int i = 0; i < mainMenuObjects.Count; i++)
        {
            if (mainMenuObjects[i] != null)
            {
                mainMenuObjects[i].SetActive(visible);
            }
        }
    }

    /// <summary>Tải màn chơi theo chỉ số 0-based (0 = Lv1, 1 = Lv2, ...).</summary>
    public void LoadLevel(int levelIndex)
    {
        if (levelIndex < 0)
        {
            Debug.LogWarning($"[MainMenuController] Invalid level index: {levelIndex}");
            return;
        }

        LoadLevelByName(GetSceneNameForLevel(levelIndex));
    }

    private string GetSceneNameForLevel(int levelIndex)
    {
        if (customLevelSceneNames != null &&
            levelIndex < customLevelSceneNames.Length &&
            !string.IsNullOrEmpty(customLevelSceneNames[levelIndex]))
        {
            return customLevelSceneNames[levelIndex];
        }

        return $"{levelScenePrefix}{levelIndex + 1}";
    }

    /// <summary>Tải màn chơi theo tên scene (vd: "Lv1").</summary>
    public void LoadLevelByName(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[MainMenuController] Level scene name is empty!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[MainMenuController] Cannot load scene '{sceneName}': scene is not in Build Settings!");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void ExitGame()
    {
        Debug.Log("Đã bấm thoát game!");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // --- Tự động tìm UI Main Menu và tạo LevelSelectorPanel khớp giao diện nếu chưa gán trong Inspector ---

    private void ResolvePanels()
    {
        if (isResolved && levelSelectorPanel != null && mainMenuObjects.Count > 0)
        {
            return;
        }

        Canvas canvas = FindMainMenuCanvas();

        if (levelSelectorPanel == null && canvas != null)
        {
            Transform existing = canvas.transform.Find("LevelSelectorPanel");
            if (existing != null)
            {
                levelSelectorPanel = existing.gameObject;
            }
            else
            {
                levelSelectorPanel = BuildDefaultLevelSelectorPanel(canvas.transform);
            }
        }

        mainMenuObjects.Clear();

        if (mainMenuPanel != null)
        {
            // Nếu người dùng kéo cả MainMenuCanvas (cha của LevelSelectorPanel) vào mainMenuPanel,
            // chỉ ẩn các object con thuộc Main Menu (không ẩn chính Canvas để LevelSelectorPanel vẫn hiện).
            if (levelSelectorPanel != null && levelSelectorPanel.transform.IsChildOf(mainMenuPanel.transform))
            {
                CollectMenuChildren(mainMenuPanel.transform);
            }
            else
            {
                mainMenuObjects.Add(mainMenuPanel);
            }
        }
        else if (canvas != null)
        {
            // Ẩn toàn bộ phần tử Main Menu trong Canvas (trừ Background và LevelSelectorPanel)
            // để dù CenterFrame bị đổi tên hay tách rời vẫn không bị hiện chèn.
            CollectMenuChildren(canvas.transform);
        }

        isResolved = true;
    }

    private Canvas FindMainMenuCanvas()
    {
        if (mainMenuPanel != null)
        {
            Canvas c = mainMenuPanel.GetComponentInParent<Canvas>();
            if (c != null) return c;
        }

        if (levelSelectorPanel != null)
        {
            Canvas c = levelSelectorPanel.GetComponentInParent<Canvas>();
            if (c != null) return c;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i].name.Contains("MainMenu") || canvases[i].transform.Find("CenterFrame") != null)
            {
                return canvases[i];
            }
        }

        return canvases.Length > 0 ? canvases[0] : null;
    }

    private void CollectMenuChildren(Transform root)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);

            if (levelSelectorPanel != null &&
                (child == levelSelectorPanel.transform || levelSelectorPanel.transform.IsChildOf(child)))
            {
                continue;
            }

            // Giữ lại nền Background và lớp phủ tối Scrim để màn hình chọn level vẫn đồng bộ
            if (child.name == "Background" || child.name == "BackgroundOverlay")
            {
                continue;
            }

            mainMenuObjects.Add(child.gameObject);
        }
    }

    private GameObject BuildDefaultLevelSelectorPanel(Transform canvasTransform)
    {
        Transform styleSource = mainMenuPanel != null ? mainMenuPanel.transform : canvasTransform;

        TMP_FontAsset font = styleSource.GetComponentInChildren<TMP_Text>(true)?.font;
        Sprite buttonSprite = styleSource.GetComponentInChildren<Button>(true)?.GetComponent<Image>()?.sprite;

        Vector2 frameSize = new Vector2(860f, 620f);
        Transform centerFrame = canvasTransform.Find("CenterFrame");
        if (centerFrame != null && centerFrame.TryGetComponent(out RectTransform centerRect))
        {
            frameSize = centerRect.sizeDelta;
        }
        else if (mainMenuPanel != null && mainMenuPanel.TryGetComponent(out RectTransform mainRect) && mainRect.sizeDelta != Vector2.zero)
        {
            frameSize = mainRect.sizeDelta;
        }

        GameObject panel = new GameObject("LevelSelectorPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(canvasTransform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = frameSize;

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = panelBackgroundColor;

        Outline panelOutline = panel.GetComponent<Outline>();
        panelOutline.effectColor = new Color(accentCyanColor.r, accentCyanColor.g, accentCyanColor.b, 0.45f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(56, 56, 44, 40);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // Thanh nhấn phía trên + 4 góc khung chiến thuật (bỏ qua layout group)
        AddDecorativeFrameElements(panel.transform, accentCyanColor);

        // Nhãn trạng thái nhỏ
        TMP_Text tag = CreateLabel(panel.transform, "LevelSelectTag", "// OPERATION DEPLOYMENT", 16f, FontStyles.Bold, accentCyanColor, 24f, font);
        tag.characterSpacing = 6f;

        // Tiêu đề
        TMP_Text title = CreateLabel(panel.transform, "LevelSelectTitle", "SELECT LEVEL", 44f, FontStyles.Bold, new Color(0.945f, 0.961f, 0.976f, 1f), 56f, font);
        title.characterSpacing = 8f;

        // Đường kẻ ngang phân tách
        GameObject dividerObj = new GameObject("Divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        dividerObj.transform.SetParent(panel.transform, false);
        dividerObj.GetComponent<Image>().color = new Color(accentCyanColor.r, accentCyanColor.g, accentCyanColor.b, 0.45f);
        LayoutElement divLe = dividerObj.GetComponent<LayoutElement>();
        divLe.preferredHeight = 2f;
        divLe.preferredWidth = 220f;

        // Container dạng Grid (5x2, 5x3...) chứa các ô 1, 2, 3...
        GameObject gridObj = new GameObject("LevelGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
        gridObj.transform.SetParent(panel.transform, false);

        GridLayoutGroup grid = gridObj.GetComponent<GridLayoutGroup>();
        grid.cellSize = cellSize;
        grid.spacing = cellSpacing;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, gridColumns);
        grid.childAlignment = TextAnchor.MiddleCenter;

        LayoutElement gridLayoutElement = gridObj.GetComponent<LayoutElement>();
        gridLayoutElement.flexibleWidth = 1f;
        gridLayoutElement.flexibleHeight = 1f;

        int count = Mathf.Max(1, totalLevels);
        for (int i = 0; i < count; i++)
        {
            string sceneName = GetSceneNameForLevel(i);
            bool available = !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
            bool interactable = available || !disableUnavailableLevels;

            int capturedIndex = i;
            string levelLabel = (i + 1).ToString("D2");
            Color outlineColor = interactable
                ? new Color(accentCyanColor.r, accentCyanColor.g, accentCyanColor.b, 0.72f)
                : new Color(0.28f, 0.34f, 0.44f, 0.32f);

            Button btn = CreateButton(
                gridObj.transform,
                $"Button_Lv{i + 1}",
                levelLabel,
                interactable ? levelButtonColor : lockedButtonColor,
                interactable ? new Color(0.945f, 0.961f, 0.976f, 1f) : new Color(0.42f, 0.49f, 0.59f, 0.6f),
                outlineColor,
                34f,
                cellSize.x,
                cellSize.y,
                buttonSprite,
                font
            );

            btn.interactable = interactable;
            btn.onClick.AddListener(() => LoadLevel(capturedIndex));
        }

        // Nút Back quay lại Main Menu
        Button backBtn = CreateButton(
            panel.transform,
            "Button_Back",
            "BACK",
            backButtonColor,
            new Color(0.945f, 0.961f, 0.976f, 1f),
            new Color(0.58f, 0.64f, 0.72f, 0.55f),
            22f,
            260f,
            56f,
            buttonSprite,
            font
        );
        backBtn.onClick.AddListener(ShowMainMenu);

        string hintText = PlatformInput.IsMobile ? "TAP BACK TO RETURN" : "PRESS [ESC] TO RETURN";
        TMP_Text hint = CreateLabel(panel.transform, "LevelSelectHint", hintText, 13f, FontStyles.Normal, new Color(0.58f, 0.64f, 0.72f, 0.85f), 20f, font);
        hint.characterSpacing = 4f;

        panel.SetActive(false);
        return panel;
    }

    private static void AddDecorativeFrameElements(Transform parent, Color accentColor)
    {
        // Thanh nhấn sáng trên cùng
        GameObject topBar = new GameObject("TopAccentBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        topBar.transform.SetParent(parent, false);
        topBar.GetComponent<LayoutElement>().ignoreLayout = true;
        topBar.GetComponent<Image>().color = accentColor;
        RectTransform topRect = topBar.GetComponent<RectTransform>();
        topRect.anchorMin = new Vector2(0f, 1f);
        topRect.anchorMax = new Vector2(1f, 1f);
        topRect.pivot = new Vector2(0.5f, 1f);
        topRect.anchoredPosition = Vector2.zero;
        topRect.sizeDelta = new Vector2(0f, 5f);

        // 4 góc chữ L chiến thuật
        CreateCornerBracket(parent, "Corner_TL", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), 1f, -1f, accentColor);
        CreateCornerBracket(parent, "Corner_TR", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), -1f, -1f, accentColor);
        CreateCornerBracket(parent, "Corner_BL", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 14f), 1f, 1f, accentColor);
        CreateCornerBracket(parent, "Corner_BR", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 14f), -1f, 1f, accentColor);
    }

    private static void CreateCornerBracket(
        Transform parent,
        string name,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 offset,
        float dirX,
        float dirY,
        Color color)
    {
        const float length = 26f;
        const float thickness = 3f;

        GameObject h = new GameObject($"{name}_H", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        h.transform.SetParent(parent, false);
        h.GetComponent<LayoutElement>().ignoreLayout = true;
        h.GetComponent<Image>().color = color;
        RectTransform hRect = h.GetComponent<RectTransform>();
        hRect.anchorMin = anchor;
        hRect.anchorMax = anchor;
        hRect.pivot = new Vector2(dirX > 0 ? 0f : 1f, dirY > 0 ? 0f : 1f);
        hRect.anchoredPosition = offset;
        hRect.sizeDelta = new Vector2(length, thickness);

        GameObject v = new GameObject($"{name}_V", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        v.transform.SetParent(parent, false);
        v.GetComponent<LayoutElement>().ignoreLayout = true;
        v.GetComponent<Image>().color = color;
        RectTransform vRect = v.GetComponent<RectTransform>();
        vRect.anchorMin = anchor;
        vRect.anchorMax = anchor;
        vRect.pivot = new Vector2(dirX > 0 ? 0f : 1f, dirY > 0 ? 0f : 1f);
        vRect.anchoredPosition = offset;
        vRect.sizeDelta = new Vector2(thickness, length);
    }

    private static TMP_Text CreateLabel(
        Transform parent,
        string objectName,
        string text,
        float fontSize,
        FontStyles fontStyle,
        Color color,
        float height,
        TMP_FontAsset font)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = fontStyle;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        if (font != null) tmp.font = font;

        LayoutElement le = obj.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        return tmp;
    }

    private static Button CreateButton(
        Transform parent,
        string objectName,
        string label,
        Color bgColor,
        Color textColor,
        Color outlineColor,
        float fontSize,
        float width,
        float height,
        Sprite sprite,
        TMP_FontAsset font)
    {
        GameObject btnObj = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button), typeof(LayoutElement));
        btnObj.transform.SetParent(parent, false);

        Image img = btnObj.GetComponent<Image>();
        img.color = bgColor;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        Outline outline = btnObj.GetComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        LayoutElement le = btnObj.GetComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = height;

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 1.35f, 1.45f, 1f);
        colors.pressedColor = new Color(0.65f, 0.9f, 0.95f, 1f);
        colors.disabledColor = new Color(0.7f, 0.75f, 0.82f, 0.65f);
        btn.colors = colors;

        GameObject textObj = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(btnObj.transform, false);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = 3f;
        if (font != null) tmp.font = font;

        AudioManager.AttachClickSound(btn);
        return btn;
    }
}