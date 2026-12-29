
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MissionManager : MonoBehaviour
{
    [Header("Mission Objective")]
    [Tooltip("Bật: tự đếm tất cả ComputerInteractable trong màn. Tắt: dùng Required Computers bên dưới.")]
    [SerializeField] private bool autoCountComputersInScene = true;
    [SerializeField] private int requiredComputers = 1;

    [Header("Mission Progress")]
    public bool dataExtracted = false;
    public bool missionCompleted = false;

    [Header("Objective & Exit Notification UI")]
    [Tooltip("Text HUD hiển thị tiến độ thu thập dữ liệu (tùy chọn).")]
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private string objectiveFormat = "DATA: {0}/{1}";
    [SerializeField] private string objectiveCompleteFormat = "DATA: {0}/{1} - GO TO EXIT";

    [Tooltip("Panel hoặc GameObject hiện thông báo khi chạm Exit Portal mà chưa đủ dữ liệu.")]
    [SerializeField] private GameObject notificationPanel;
    [Tooltip("Text bên trong Notification Panel (để trống sẽ tự tìm TMP_Text trong con của Notification Panel).")]
    [SerializeField] private TMP_Text notificationText;
    [SerializeField] private float notificationDuration = 2.5f;
    [SerializeField] private string incompleteMessageFormat = "DATA INCOMPLETE ({0}/{1})! EXTRACT ALL COMPUTERS FIRST";

    [Header("Victory UI & Navigation")]
    [SerializeField] private GameObject victoryPanel;
    [Tooltip("Tên scene Level Selector (dùng cho nút bấm trên Victory Panel).")]
    [SerializeField] private string levelSelectorSceneName;
    [Tooltip("Tên scene màn kế tiếp (tùy chọn, dùng cho nút Next Level trên Victory Panel).")]
    [SerializeField] private string nextSceneName;

    [Header("Pause Menu")]
    [Tooltip("Bật cho phép bấm ESC hoặc chạm nút Pause để mở menu Tạm dừng.")]
    [SerializeField] private bool enablePauseMenu = true;
    [Tooltip("Bật: tự hiển thị nút Pause ở góc trên phải màn hình (hỗ trợ cả click chuột lẫn chạm cảm ứng Android).")]
    [SerializeField] private bool showOnScreenPauseButton = true;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button pauseButton;

    private int extractedCount;
    private int totalComputers = 1;
    private Coroutine notificationCoroutine;
    private bool isPaused;
    private PlayerHealth cachedPlayerHealth;
    private TerminalUI cachedTerminalUI;

    public int ExtractedCount => extractedCount;
    public int TotalComputers => totalComputers;
    public bool AllDataExtracted => extractedCount >= totalComputers;
    public bool IsPaused => isPaused;

    public event Action<int, int> OnProgressChanged;
    public event Action<string> OnExitBlocked;
    public event Action OnMissionCompleted;

    private void Awake()
    {
        Time.timeScale = 1f;
        isPaused = false;

        if (autoCountComputersInScene)
        {
            int found = FindObjectsByType<ComputerInteractable>(FindObjectsSortMode.None).Length;
            totalComputers = found > 0 ? found : Mathf.Max(1, requiredComputers);
        }
        else
        {
            totalComputers = Mathf.Max(1, requiredComputers);
        }

        if (notificationPanel != null && notificationText == null)
        {
            notificationText = notificationPanel.GetComponentInChildren<TMP_Text>(true);
        }

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        HideNotification();
        UpdateObjectiveUI();
    }

    private void Start()
    {
        cachedPlayerHealth = FindFirstObjectByType<PlayerHealth>();
        cachedTerminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);

        if (enablePauseMenu && showOnScreenPauseButton)
        {
            EnsurePauseButton();
        }

        ApplySafeAreaToSceneHud();
        MobileControlsUI.EnsureInstance();
    }

    private void ApplySafeAreaToSceneHud()
    {
        Canvas canvas = FindSceneCanvas();
        if (canvas == null) return;

        Transform safeRoot = SafeAreaFitter.GetOrCreateSafeAreaRoot(canvas);
        if (safeRoot == null) return;

        // Đưa thanh máu vào SafeAreaContainer để không bị tai thỏ/camera đục lỗ Android che mất
        Transform healthBar = canvas.transform.Find("HealthBar_Background");
        if (healthBar != null && healthBar.parent == canvas.transform)
        {
            healthBar.SetParent(safeRoot, false);
        }
    }

    private void Update()
    {
        if (!enablePauseMenu)
        {
            return;
        }

        UpdatePauseButtonVisibility();

        // Trên Mobile tắt phím ESC (chỉ dùng nút Pause cảm ứng trên màn hình)
        if (PlatformInput.IsMobile || !PlatformInput.WasEscapePressedThisFrame())
        {
            return;
        }

        HandlePauseInput();
    }

    /// <summary>Gọi khi bấm phím ESC (PC / nút Back Android) hoặc chạm nút Pause trên màn hình.</summary>
    public void TogglePause()
    {
        if (!enablePauseMenu) return;
        HandlePauseInput();
    }

    private void HandlePauseInput()
    {
        if (missionCompleted)
        {
            return;
        }

        if (cachedPlayerHealth == null)
        {
            cachedPlayerHealth = FindFirstObjectByType<PlayerHealth>();
        }
        if (cachedPlayerHealth != null && cachedPlayerHealth.IsDead)
        {
            return;
        }

        // Nếu đang mở Terminal thì bấm ESC sẽ đóng Terminal trước
        if (cachedTerminalUI == null)
        {
            cachedTerminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        }
        if (!isPaused && cachedTerminalUI != null && cachedTerminalUI.IsOpen)
        {
            cachedTerminalUI.CloseTerminal();
            return;
        }

        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    private void UpdatePauseButtonVisibility()
    {
        if (pauseButton == null) return;

        bool isDead = cachedPlayerHealth != null && cachedPlayerHealth.IsDead;
        bool isTerminalOpen = cachedTerminalUI != null && cachedTerminalUI.IsOpen;
        bool shouldShow = showOnScreenPauseButton && !missionCompleted && !isDead && !isPaused && !isTerminalOpen;

        if (pauseButton.gameObject.activeSelf != shouldShow)
        {
            pauseButton.gameObject.SetActive(shouldShow);
        }
    }

    private void OnDestroy()
    {
        if (isPaused)
        {
            Time.timeScale = 1f;
        }
    }

    public bool CompleteDataExtraction()
    {
        if (AllDataExtracted)
        {
            Debug.Log("ALL DATA ALREADY EXTRACTED!");
            return false;
        }

        extractedCount++;
        dataExtracted = AllDataExtracted;

        UpdateObjectiveUI();
        OnProgressChanged?.Invoke(extractedCount, totalComputers);

        if (AllDataExtracted)
        {
            Debug.Log($"MISSION OBJECTIVE COMPLETED: ALL DATA EXTRACTED ({extractedCount}/{totalComputers})!");
        }
        else
        {
            Debug.Log($"DATA EXTRACTED: {extractedCount}/{totalComputers}");
        }

        return true;
    }

    public void CompleteMission()
    {
        if (missionCompleted)
        {
            Debug.Log("MISSION ALREADY COMPLETED!");
            return;
        }

        PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null && playerHealth.IsDead)
        {
            return;
        }

        if (!AllDataExtracted)
        {
            string message = string.Format(incompleteMessageFormat, extractedCount, totalComputers);
            Debug.LogWarning($"CANNOT COMPLETE MISSION: {message}");
            ShowNotification(message);
            OnExitBlocked?.Invoke(message);
            return;
        }

        missionCompleted = true;

        if (isPaused)
        {
            ResumeGame();
        }

        HideNotification();

        // Miễn sát thương để đạn bay lạc không bật chồng GameOver lên Victory
        if (playerHealth != null)
        {
            playerHealth.SetInvulnerable(true);
        }

        // Đóng Terminal nếu đang mở
        TerminalUI terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        if (terminalUI != null && terminalUI.IsOpen)
        {
            terminalUI.CloseTerminal();
        }

        // Khóa tương tác (E/Q) và ẩn prompt
        InteractionController interaction = FindFirstObjectByType<InteractionController>();
        if (interaction != null)
        {
            interaction.DisableInteraction();
        }

        // Dừng di chuyển nhân vật khi đã thắng màn
        PlayerMovement playerMovement = FindFirstObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.StopMovement();
            playerMovement.enabled = false;
        }

        // Dừng toàn bộ Guard và xóa đạn đang bay
        GuardAI.FreezeAllGuards();

        Debug.Log("MISSION COMPLETED! KAI ESCAPED SUCCESSFULLY!");

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("VictoryPanel is not assigned on MissionManager!");
        }

        AudioManager.Instance?.PlayVictory();
        OnMissionCompleted?.Invoke();
    }

    public void PauseGame()
    {
        if (isPaused || missionCompleted) return;

        EnsurePauseUI();
        if (pausePanel == null) return;

        isPaused = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
        pausePanel.transform.SetAsLastSibling();
    }

    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    public void LoadMainMenu()
    {
        isPaused = false;
        MainMenuController.OpenLevelSelectorOnLoad = false;
        string targetScene = string.IsNullOrEmpty(levelSelectorSceneName) ? "MainMenu" : levelSelectorSceneName;
        LoadSceneSafe(targetScene, "Main Menu");
    }

    public void LoadLevelSelector()
    {
        isPaused = false;
        MainMenuController.OpenLevelSelectorOnLoad = true;
        LoadSceneSafe(levelSelectorSceneName, "Level Selector");
    }

    public void LoadNextLevel()
    {
        isPaused = false;
        LoadSceneSafe(nextSceneName, "Next Level");
    }

    public void ReplayLevel()
    {
        isPaused = false;
        LoadSceneSafe(SceneManager.GetActiveScene().name, "Current Level");
    }

    private void LoadSceneSafe(string sceneName, string label)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning($"{label} scene name is not assigned on MissionManager!");
            return;
        }

        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Cannot load scene '{sceneName}': scene is not in Build Settings!");
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void UpdateObjectiveUI()
    {
        if (objectiveText == null) return;

        string format = AllDataExtracted ? objectiveCompleteFormat : objectiveFormat;
        objectiveText.text = string.Format(format, extractedCount, totalComputers);
    }

    private void ShowNotification(string message)
    {
        EnsureNotificationUI();

        if (notificationText != null)
        {
            notificationText.text = message;
        }

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
            notificationPanel.transform.SetAsLastSibling();
        }
        else if (notificationText != null)
        {
            notificationText.gameObject.SetActive(true);
        }
        else
        {
            return;
        }

        if (notificationCoroutine != null)
        {
            StopCoroutine(notificationCoroutine);
        }

        notificationCoroutine = StartCoroutine(HideNotificationAfterDelay());
    }

    private IEnumerator HideNotificationAfterDelay()
    {
        yield return new WaitForSeconds(notificationDuration);
        HideNotification();
    }

    private void HideNotification()
    {
        if (notificationCoroutine != null)
        {
            StopCoroutine(notificationCoroutine);
            notificationCoroutine = null;
        }

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
        else if (notificationText != null)
        {
            notificationText.gameObject.SetActive(false);
        }
    }

    // --- Tự động tạo Banner cảnh báo & Pause Panel theo style chiến thuật nếu scene chưa gán ---

    private Canvas FindSceneCanvas()
    {
        if (victoryPanel != null)
        {
            Canvas c = victoryPanel.GetComponentInParent<Canvas>();
            if (c != null) return c;
        }

        if (objectiveText != null)
        {
            Canvas c = objectiveText.GetComponentInParent<Canvas>();
            if (c != null) return c;
        }

        return FindFirstObjectByType<Canvas>();
    }

    private void EnsureNotificationUI()
    {
        if (notificationPanel != null || notificationText != null) return;

        Canvas canvas = FindSceneCanvas();
        if (canvas == null) return;

        TMP_FontAsset font = objectiveText != null
            ? objectiveText.font
            : canvas.GetComponentInChildren<TMP_Text>(true)?.font;

        Transform safeParent = SafeAreaFitter.GetOrCreateSafeAreaRoot(canvas);
        GameObject panel = new GameObject("ExitNotificationPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        panel.transform.SetParent(safeParent != null ? safeParent : canvas.transform, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -86f);
        rect.sizeDelta = new Vector2(680f, 54f);

        Image bg = panel.GetComponent<Image>();
        bg.color = new Color(0.16f, 0.04f, 0.06f, 0.92f);
        bg.raycastTarget = false;

        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(0.97f, 0.44f, 0.44f, 0.85f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject textObj = new GameObject("NotificationText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(panel.transform, false);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 4f);
        textRect.offsetMax = new Vector2(-16f, -4f);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 20f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.82f, 0.45f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 14f;
        tmp.fontSizeMax = 22f;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        panel.SetActive(false);
        notificationPanel = panel;
        notificationText = tmp;
    }

    private void EnsurePauseUI()
    {
        if (pausePanel != null) return;

        Canvas canvas = FindSceneCanvas();
        if (canvas == null) return;

        TMP_FontAsset font = objectiveText != null
            ? objectiveText.font
            : canvas.GetComponentInChildren<TMP_Text>(true)?.font;

        Sprite buttonSprite = canvas.GetComponentInChildren<Button>(true)?.GetComponent<Image>()?.sprite;

        GameObject overlay = new GameObject("PausePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlay.transform.SetParent(canvas.transform, false);

        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.78f);

        GameObject card = new GameObject("PauseCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup));
        card.transform.SetParent(overlay.transform, false);

        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(400f, 360f);

        card.GetComponent<Image>().color = new Color(0.039f, 0.067f, 0.118f, 0.96f);

        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0f, 0.898f, 1f, 0.55f);
        cardOutline.effectDistance = new Vector2(2f, -2f);

        VerticalLayoutGroup layout = card.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 32, 32);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        CreatePauseLabel(card.transform, "PauseTitle", "PAUSED", 34f, Color.white, 48f, font);

        Button resumeBtn = CreatePauseButton(card.transform, "Button_Resume", "RESUME", new Color(0.063f, 0.24f, 0.36f, 0.98f), buttonSprite, font);
        resumeBtn.onClick.AddListener(ResumeGame);

        Button restartBtn = CreatePauseButton(card.transform, "Button_Restart", "RESTART LEVEL", new Color(0.11f, 0.17f, 0.26f, 0.98f), buttonSprite, font);
        restartBtn.onClick.AddListener(ReplayLevel);

        Button menuBtn = CreatePauseButton(card.transform, "Button_PauseMainMenu", "MAIN MENU", new Color(0.24f, 0.12f, 0.15f, 0.98f), buttonSprite, font);
        menuBtn.onClick.AddListener(LoadMainMenu);

        string pauseHint = PlatformInput.IsMobile ? "TAP RESUME TO CONTINUE" : "PRESS [ESC] TO RESUME";
        CreatePauseLabel(card.transform, "PauseHint", pauseHint, 13f, new Color(0.58f, 0.64f, 0.72f, 0.9f), 20f, font);

        overlay.SetActive(false);
        pausePanel = overlay;
    }

    private void EnsurePauseButton()
    {
        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveListener(TogglePause);
            pauseButton.onClick.AddListener(TogglePause);
            AudioManager.AttachClickSound(pauseButton);
            return;
        }

        Canvas canvas = FindSceneCanvas();
        if (canvas == null) return;

        Sprite buttonSprite = canvas.GetComponentInChildren<Button>(true)?.GetComponent<Image>()?.sprite;
        Transform safeParent = SafeAreaFitter.GetOrCreateSafeAreaRoot(canvas);

        GameObject btnObj = new GameObject("Button_HUD_Pause", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button));
        btnObj.transform.SetParent(safeParent != null ? safeParent : canvas.transform, false);

        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-26f, -26f);
        rect.sizeDelta = new Vector2(68f, 68f);

        Image bg = btnObj.GetComponent<Image>();
        bg.color = new Color(0.039f, 0.067f, 0.118f, 0.9f);
        if (buttonSprite != null)
        {
            bg.sprite = buttonSprite;
            bg.type = Image.Type.Sliced;
        }

        Outline outline = btnObj.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0.898f, 1f, 0.7f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        // Vẽ biểu tượng Pause (2 thanh dọc || sắc nét ở mọi độ phân giải)
        CreatePauseIconBar(btnObj.transform, "Bar_Left", -10f);
        CreatePauseIconBar(btnObj.transform, "Bar_Right", 10f);

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = bg;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 1.3f, 1.4f, 1f);
        colors.pressedColor = new Color(0.65f, 0.9f, 0.95f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(TogglePause);
        AudioManager.AttachClickSound(btn);

        pauseButton = btn;
    }

    private static void CreatePauseIconBar(Transform parent, string name, float offsetX)
    {
        GameObject bar = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bar.transform.SetParent(parent, false);

        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(offsetX, 0f);
        rect.sizeDelta = new Vector2(9f, 30f);

        Image img = bar.GetComponent<Image>();
        img.color = new Color(0.945f, 0.961f, 0.976f, 1f);
        img.raycastTarget = false;
    }

    private static void CreatePauseLabel(Transform parent, string name, string text, float fontSize, Color color, float height, TMP_FontAsset font)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = 4f;
        if (font != null) tmp.font = font;

        LayoutElement le = obj.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
    }

    private static Button CreatePauseButton(Transform parent, string name, string label, Color bgColor, Sprite sprite, TMP_FontAsset font)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Button), typeof(LayoutElement));
        btnObj.transform.SetParent(parent, false);

        Image img = btnObj.GetComponent<Image>();
        img.color = bgColor;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        Outline outline = btnObj.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0.898f, 1f, 0.5f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        LayoutElement le = btnObj.GetComponent<LayoutElement>();
        le.preferredWidth = 300f;
        le.preferredHeight = 56f;

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 1.3f, 1.4f, 1f);
        colors.pressedColor = new Color(0.65f, 0.9f, 0.95f, 1f);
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
        tmp.fontSize = 20f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = 3f;
        if (font != null) tmp.font = font;

        AudioManager.AttachClickSound(btn);
        return btn;
    }
}

