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
    [SerializeField] private Vector2 cellSize = new Vector2(104f, 104f);
    [SerializeField] private Vector2 cellSpacing = new Vector2(24f, 24f);
    [SerializeField] private Color panelBackgroundColor = new Color(0.06666667f, 0.09803922f, 0.15294118f, 1f);
    [SerializeField] private Color levelButtonColor = new Color(0.11f, 0.24f, 0.38f, 1f);
    [SerializeField] private Color lockedButtonColor = new Color(0.14f, 0.17f, 0.22f, 0.75f);
    [SerializeField] private Color backButtonColor = new Color(0.28f, 0.16f, 0.19f, 1f);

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
        // Cho phép bấm Esc để quay lại Main Menu khi đang ở Level Selector
        if (levelSelectorPanel != null && levelSelectorPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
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
        Application.Quit();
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

            // Giữ lại nền Background để màn hình chọn level vẫn có nền tối đồng bộ
            if (child.name == "Background")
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

        Vector2 frameSize = new Vector2(820f, 620f);
        Transform centerFrame = canvasTransform.Find("CenterFrame");
        if (centerFrame != null && centerFrame.TryGetComponent(out RectTransform centerRect))
        {
            frameSize = centerRect.sizeDelta;
        }
        else if (mainMenuPanel != null && mainMenuPanel.TryGetComponent(out RectTransform mainRect) && mainRect.sizeDelta != Vector2.zero)
        {
            frameSize = mainRect.sizeDelta;
        }

        GameObject panel = new GameObject("LevelSelectorPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(canvasTransform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = frameSize;

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = panelBackgroundColor;

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(50, 50, 36, 36);
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // Tiêu đề
        CreateLabel(panel.transform, "LevelSelectTitle", "SELECT LEVEL", 40f, FontStyles.Bold, Color.white, 60f, font);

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
            Button btn = CreateButton(
                gridObj.transform,
                $"Button_Lv{i + 1}",
                (i + 1).ToString(),
                interactable ? levelButtonColor : lockedButtonColor,
                interactable ? Color.white : new Color(0.5f, 0.56f, 0.64f, 0.65f),
                36f,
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
            Color.white,
            24f,
            240f,
            52f,
            buttonSprite,
            font
        );
        backBtn.onClick.AddListener(ShowMainMenu);

        panel.SetActive(false);
        return panel;
    }

    private static void CreateLabel(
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
    }

    private static Button CreateButton(
        Transform parent,
        string objectName,
        string label,
        Color bgColor,
        Color textColor,
        float fontSize,
        float width,
        float height,
        Sprite sprite,
        TMP_FontAsset font)
    {
        GameObject btnObj = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnObj.transform.SetParent(parent, false);

        Image img = btnObj.GetComponent<Image>();
        img.color = bgColor;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        LayoutElement le = btnObj.GetComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = height;

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.65f);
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
        if (font != null) tmp.font = font;

        return btn;
    }
}