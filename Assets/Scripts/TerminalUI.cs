using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TerminalUI : MonoBehaviour
{
    [Header("Terminal UI")]
    [SerializeField] private GameObject terminalPanel;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private bool closeOnExtract = true;
    [SerializeField] private bool pauseGameWhileOpen = true;

    [Header("Mission")]
    [SerializeField] private MissionManager missionManager;

    [Header("Extraction Sequence (Spy Terminal QoL)")]
    [Tooltip("Thời gian thanh tiến trình chạy từ 0% lên 100% (giây thực)")]
    [SerializeField] private float extractionDuration = 1.65f;

    [Tooltip("Thời gian hiện popup xác nhận DATA EXTRACTED trước khi đóng Terminal (giây thực)")]
    [SerializeField] private float confirmationDuration = 1.15f;

    [Tooltip("Thời gian hiện thông báo nhỏ trên HUD sau khi đóng Terminal")]
    [SerializeField] private float hudToastDuration = 2.2f;

    private ComputerInteractable currentComputer;
    private bool didPauseGame;
    private bool isExtracting;
    private bool isShowingConfirmation;
    private bool skipConfirmationRequested;
    private Coroutine extractionCoroutine;
    private Coroutine toastCoroutine;

    // Runtime Extraction Overlay UI (bên trong Terminal)
    private GameObject extractOverlay;
    private Image extractCardOutlineTarget;
    private Outline extractCardOutline;
    private Image extractTopBar;
    private TextMeshProUGUI extractTagText;
    private TextMeshProUGUI extractTitleText;
    private TextMeshProUGUI extractPercentText;
    private TextMeshProUGUI extractDetailText;
    private TextMeshProUGUI extractHintText;
    private RectTransform extractBarFillRect;
    private Image extractBarFillImage;

    // Runtime HUD Toast UI (hiện nhẹ sau khi đóng Terminal)
    private GameObject hudToastPanel;
    private TextMeshProUGUI hudToastText;

    private static readonly Color CyanAccent = new Color(0f, 0.898f, 1f, 1f);
    private static readonly Color GreenSuccess = new Color(0.29f, 0.87f, 0.5f, 1f);
    private static readonly Color TextLight = new Color(0.945f, 0.961f, 0.976f, 1f);
    private static readonly Color TextMuted = new Color(0.62f, 0.72f, 0.82f, 0.95f);

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (missionManager == null)
        {
            missionManager = FindFirstObjectByType<MissionManager>();
        }
    }

    private void OnDestroy()
    {
        if (didPauseGame)
        {
            didPauseGame = false;
            Time.timeScale = 1f;
        }
    }

    public bool IsOpen => terminalPanel != null && terminalPanel.activeSelf;
    public bool IsExtracting => isExtracting;
    public bool IsShowingConfirmation => isShowingConfirmation;

    public void OpenTerminal()
    {
        OpenTerminal(null);
    }

    public void OpenTerminal(ComputerInteractable computer)
    {
        currentComputer = computer;
        StopExtractionRoutine();
        HideExtractOverlay();

        if (terminalPanel != null)
        {
            terminalPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("TerminalPanel is not assigned!");
            return;
        }

        if (playerMovement != null)
        {
            playerMovement.StopMovement(); // dừng hẳn + về Idle trước khi tắt, tránh bị trôi
            playerMovement.enabled = false;
        }

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
            didPauseGame = true;
        }

        Debug.Log("NEXUS TERMINAL OPENED");
    }

    public void CloseTerminal()
    {
        StopExtractionRoutine();
        HideExtractOverlay();
        currentComputer = null;

        if (terminalPanel != null)
        {
            terminalPanel.SetActive(false);
        }

        if (didPauseGame)
        {
            didPauseGame = false;
            bool isPauseMenuOpen = missionManager != null && missionManager.IsPaused;
            if (!isPauseMenuOpen)
            {
                Time.timeScale = 1f;
            }
        }

        if (playerMovement != null)
        {
            PlayerHealth health = playerMovement.GetComponent<PlayerHealth>();
            bool isDead = health != null && health.IsDead;
            bool isMissionDone = missionManager != null && missionManager.missionCompleted;

            if (!isDead && !isMissionDone)
            {
                playerMovement.enabled = true;
            }
        }

        Debug.Log("NEXUS TERMINAL CLOSED");
    }

    public void ExtractData()
    {
        if (isShowingConfirmation)
        {
            skipConfirmationRequested = true;
            return;
        }

        if (isExtracting)
        {
            return;
        }

        if (missionManager == null)
        {
            Debug.LogWarning("MissionManager is not assigned!");
            return;
        }

        if (currentComputer != null && currentComputer.IsExtracted)
        {
            Debug.Log("THIS COMPUTER WAS ALREADY EXTRACTED!");
            return;
        }

        if (missionManager.AllDataExtracted)
        {
            Debug.Log("ALL DATA ALREADY EXTRACTED!");
            return;
        }

        extractionCoroutine = StartCoroutine(ExtractionSequenceRoutine());
    }

    private void StopExtractionRoutine()
    {
        if (extractionCoroutine != null)
        {
            StopCoroutine(extractionCoroutine);
            extractionCoroutine = null;
        }

        isExtracting = false;
        isShowingConfirmation = false;
        skipConfirmationRequested = false;
    }

    private IEnumerator ExtractionSequenceRoutine()
    {
        isExtracting = true;
        isShowingConfirmation = false;
        skipConfirmationRequested = false;

        EnsureExtractionOverlay();
        ShowExtractingState();

        // 1. Giai đoạn build up thanh tiến trình 0% -> 100% theo kiểu terminal mật vụ (chạy bằng unscaledDeltaTime)
        float duration = Mathf.Max(0.25f, extractionDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            float progress = EvaluateSpyProgressCurve(rawT);

            UpdateExtractingVisual(progress);
            yield return null;
        }

        UpdateExtractingVisual(1f);

        // 2. Thực hiện ghi nhận trích xuất dữ liệu
        bool success = missionManager.CompleteDataExtraction();
        if (!success)
        {
            isExtracting = false;
            HideExtractOverlay();
            extractionCoroutine = null;
            yield break;
        }

        currentComputer?.MarkExtracted();
        int extracted = missionManager.ExtractedCount;
        int total = missionManager.TotalComputers;
        bool allDone = missionManager.AllDataExtracted;

        Debug.Log($"CLASSIFIED DATA EXTRACTED! ({extracted}/{total})");

        // 3. Popup xác nhận DATA EXTRACTED ngay trên Terminal
        isShowingConfirmation = true;
        ShowConfirmationState(extracted, total, allDone);

        float confirmElapsed = 0f;
        float confirmTime = Mathf.Max(0.35f, confirmationDuration);
        while (confirmElapsed < confirmTime && !skipConfirmationRequested)
        {
            confirmElapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        isExtracting = false;
        isShowingConfirmation = false;
        skipConfirmationRequested = false;
        extractionCoroutine = null;

        string toastMessage = allDone
            ? $"ALL DATA EXTRACTED ({extracted}/{total}) — HEAD TO EXIT PORTAL"
            : $"DATA EXTRACTED ({extracted}/{total})";

        if (closeOnExtract)
        {
            CloseTerminal();
            ShowHudToast(toastMessage);
        }
        else
        {
            HideExtractOverlay();
            ShowHudToast(toastMessage);
        }
    }

    /// <summary>
    /// Đường cong tiến trình có 2 nhịp khựng nhẹ ở ~35% và ~72% tạo cảm giác giải mã thực tế.
    /// </summary>
    private static float EvaluateSpyProgressCurve(float t)
    {
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;

        float eased = t * t * (3f - 2f * t);
        float ripple = Mathf.Sin(t * Mathf.PI * 3f) * 0.035f * (1f - t);
        return Mathf.Clamp01(eased - ripple);
    }

    private void ShowExtractingState()
    {
        if (extractOverlay == null) return;

        extractOverlay.SetActive(true);
        extractOverlay.transform.SetAsLastSibling();

        if (extractTopBar != null) extractTopBar.color = CyanAccent;
        if (extractCardOutline != null) extractCardOutline.effectColor = new Color(CyanAccent.r, CyanAccent.g, CyanAccent.b, 0.7f);
        if (extractBarFillImage != null) extractBarFillImage.color = CyanAccent;

        if (extractTitleText != null)
        {
            extractTitleText.text = "EXTRACTING CLASSIFIED DATA";
            extractTitleText.color = TextLight;
        }

        if (extractHintText != null)
        {
            extractHintText.text = PlatformInput.IsMobile
                ? "DECRYPTING — PLEASE WAIT..."
                : "PRESS [ESC] TO ABORT CONNECTION";
        }

        UpdateExtractingVisual(0f);
    }

    private void UpdateExtractingVisual(float progress)
    {
        float clamped = Mathf.Clamp01(progress);
        int percent = Mathf.RoundToInt(clamped * 100f);

        if (extractBarFillRect != null)
        {
            extractBarFillRect.anchorMax = new Vector2(clamped, 1f);
        }

        if (extractPercentText != null)
        {
            extractPercentText.text = $"{percent}%";
            extractPercentText.color = CyanAccent;
        }

        if (extractTagText != null)
        {
            extractTagText.color = CyanAccent;
            if (percent < 28)
                extractTagText.text = "// BYPASSING NEXUS FIREWALL...";
            else if (percent < 60)
                extractTagText.text = "// DECRYPTING SHADOW PROTOCOL...";
            else if (percent < 88)
                extractTagText.text = "// TRANSFERRING CLASSIFIED PAYLOAD...";
            else
                extractTagText.text = "// VERIFYING CHECKSUM & WIPING TRACE...";
        }

        if (extractDetailText != null)
        {
            int blocks = Mathf.RoundToInt(clamped * 16f);
            string bar = new string('#', blocks) + new string('-', 16 - blocks);
            extractDetailText.text = $"STREAM [{bar}]  AES-256";
            extractDetailText.color = TextMuted;
        }
    }

    private void ShowConfirmationState(int extracted, int total, bool allDone)
    {
        if (extractOverlay == null) return;

        extractOverlay.SetActive(true);
        extractOverlay.transform.SetAsLastSibling();

        if (extractTopBar != null) extractTopBar.color = GreenSuccess;
        if (extractCardOutline != null) extractCardOutline.effectColor = new Color(GreenSuccess.r, GreenSuccess.g, GreenSuccess.b, 0.85f);
        if (extractBarFillImage != null) extractBarFillImage.color = GreenSuccess;
        if (extractBarFillRect != null) extractBarFillRect.anchorMax = new Vector2(1f, 1f);

        if (extractTagText != null)
        {
            extractTagText.text = "// UPLINK COMPLETE — TRACE ERASED";
            extractTagText.color = GreenSuccess;
        }

        if (extractTitleText != null)
        {
            extractTitleText.text = allDone ? "ALL DATA EXTRACTED" : "DATA EXTRACTED";
            extractTitleText.color = GreenSuccess;
        }

        if (extractPercentText != null)
        {
            extractPercentText.text = "100%";
            extractPercentText.color = GreenSuccess;
        }

        if (extractDetailText != null)
        {
            extractDetailText.text = allDone
                ? $"FILES SECURED: {extracted}/{total}  |  PROCEED TO EXIT PORTAL"
                : $"FILES SECURED: {extracted}/{total}  |  LOCATE NEXT TERMINAL";
            extractDetailText.color = TextLight;
        }

        if (extractHintText != null)
        {
            extractHintText.text = PlatformInput.IsMobile
                ? "TAP SCREEN OR WAIT TO DISCONNECT..."
                : "PRESS [E] OR WAIT TO DISCONNECT...";
        }
    }

    private void HideExtractOverlay()
    {
        if (extractOverlay != null)
        {
            extractOverlay.SetActive(false);
        }
    }

    private void ShowHudToast(string message)
    {
        EnsureHudToast();
        if (hudToastPanel == null || hudToastText == null) return;

        hudToastText.text = message;
        hudToastPanel.SetActive(true);
        hudToastPanel.transform.SetAsLastSibling();

        if (toastCoroutine != null)
        {
            StopCoroutine(toastCoroutine);
        }
        toastCoroutine = StartCoroutine(HideHudToastAfterDelay());
    }

    private IEnumerator HideHudToastAfterDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, hudToastDuration));
        if (hudToastPanel != null)
        {
            hudToastPanel.SetActive(false);
        }
        toastCoroutine = null;
    }

    // --- Tự động tạo Overlay tiến trình & Popup xác nhận đồng bộ giao diện Terminal ---

    private Canvas FindSceneCanvas()
    {
        if (terminalPanel != null)
        {
            Canvas c = terminalPanel.GetComponentInParent<Canvas>();
            if (c != null) return c;
        }

        return FindFirstObjectByType<Canvas>();
    }

    private TMP_FontAsset FindFont(Transform root)
    {
        if (root != null)
        {
            TMP_Text t = root.GetComponentInChildren<TMP_Text>(true);
            if (t != null && t.font != null) return t.font;
        }

        Canvas c = FindSceneCanvas();
        return c != null ? c.GetComponentInChildren<TMP_Text>(true)?.font : null;
    }

    private void EnsureExtractionOverlay()
    {
        if (extractOverlay != null) return;

        Transform parent = terminalPanel != null ? terminalPanel.transform : FindSceneCanvas()?.transform;
        if (parent == null) return;

        TMP_FontAsset font = FindFont(parent);

        // Lớp phủ mờ che nút bấm phía sau trong lúc đang trích xuất (trên Mobile chạm vào lúc đã xác nhận sẽ đóng nhanh)
        GameObject overlay = new GameObject("ExtractionOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        overlay.transform.SetParent(parent, false);

        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlayImg = overlay.GetComponent<Image>();
        overlayImg.color = new Color(0.015f, 0.025f, 0.055f, 0.88f);

        Button overlayBtn = overlay.GetComponent<Button>();
        overlayBtn.transition = Selectable.Transition.None;
        overlayBtn.onClick.AddListener(() =>
        {
            if (isShowingConfirmation)
            {
                skipConfirmationRequested = true;
            }
        });

        // Khung popup chính ở giữa Terminal
        GameObject card = new GameObject("ExtractionCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        card.transform.SetParent(overlay.transform, false);

        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(620f, 270f);

        extractCardOutlineTarget = card.GetComponent<Image>();
        extractCardOutlineTarget.color = new Color(0.035f, 0.062f, 0.11f, 0.98f);
        extractCardOutlineTarget.raycastTarget = false;

        extractCardOutline = card.GetComponent<Outline>();
        extractCardOutline.effectColor = new Color(CyanAccent.r, CyanAccent.g, CyanAccent.b, 0.7f);
        extractCardOutline.effectDistance = new Vector2(2f, -2f);

        // Thanh nhấn sáng trên cùng
        GameObject topBar = new GameObject("TopAccentBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        topBar.transform.SetParent(card.transform, false);
        RectTransform topBarRect = topBar.GetComponent<RectTransform>();
        topBarRect.anchorMin = new Vector2(0f, 1f);
        topBarRect.anchorMax = new Vector2(1f, 1f);
        topBarRect.pivot = new Vector2(0.5f, 1f);
        topBarRect.anchoredPosition = Vector2.zero;
        topBarRect.sizeDelta = new Vector2(0f, 5f);
        extractTopBar = topBar.GetComponent<Image>();
        extractTopBar.color = CyanAccent;
        extractTopBar.raycastTarget = false;

        // Nhãn trạng thái nhỏ kiểu terminal mật vụ
        extractTagText = CreateText(card.transform, "TagText", "// INITIALIZING...", 15f, FontStyles.Bold, CyanAccent, TextAlignmentOptions.Left, font,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -44f), new Vector2(-28f, -18f), 3f);

        // Tiêu đề chính
        extractTitleText = CreateText(card.transform, "TitleText", "EXTRACTING CLASSIFIED DATA", 26f, FontStyles.Bold, TextLight, TextAlignmentOptions.Left, font,
            new Vector2(0f, 1f), new Vector2(0.78f, 1f), new Vector2(28f, -92f), new Vector2(0f, -48f), 3f);

        // Phần trăm 0% -> 100%
        extractPercentText = CreateText(card.transform, "PercentText", "0%", 30f, FontStyles.Bold, CyanAccent, TextAlignmentOptions.Right, font,
            new Vector2(0.76f, 1f), new Vector2(1f, 1f), new Vector2(0f, -94f), new Vector2(-28f, -46f), 2f);

        // Khung nền thanh tiến trình
        GameObject barBg = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        barBg.transform.SetParent(card.transform, false);
        RectTransform barBgRect = barBg.GetComponent<RectTransform>();
        barBgRect.anchorMin = new Vector2(0f, 0.5f);
        barBgRect.anchorMax = new Vector2(1f, 0.5f);
        barBgRect.pivot = new Vector2(0.5f, 0.5f);
        barBgRect.anchoredPosition = new Vector2(0f, -6f);
        barBgRect.sizeDelta = new Vector2(-56f, 28f);
        Image barBgImg = barBg.GetComponent<Image>();
        barBgImg.color = new Color(0.08f, 0.13f, 0.21f, 1f);
        barBgImg.raycastTarget = false;

        Outline barOutline = barBg.GetComponent<Outline>();
        barOutline.effectColor = new Color(CyanAccent.r, CyanAccent.g, CyanAccent.b, 0.4f);
        barOutline.effectDistance = new Vector2(1f, -1f);

        // Track bên trong có đệm 3px đều 4 cạnh để fill chạy chuẩn từ 0% -> 100% không bị âm width
        GameObject barTrack = new GameObject("ProgressBarTrack", typeof(RectTransform));
        barTrack.transform.SetParent(barBg.transform, false);
        RectTransform trackRect = barTrack.GetComponent<RectTransform>();
        trackRect.anchorMin = Vector2.zero;
        trackRect.anchorMax = Vector2.one;
        trackRect.offsetMin = new Vector2(3f, 3f);
        trackRect.offsetMax = new Vector2(-3f, -3f);

        // Phần fill chạy từ 0 -> 100%
        GameObject barFill = new GameObject("ProgressBarFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barFill.transform.SetParent(barTrack.transform, false);
        extractBarFillRect = barFill.GetComponent<RectTransform>();
        extractBarFillRect.anchorMin = new Vector2(0f, 0f);
        extractBarFillRect.anchorMax = new Vector2(0f, 1f);
        extractBarFillRect.offsetMin = Vector2.zero;
        extractBarFillRect.offsetMax = Vector2.zero;
        extractBarFillImage = barFill.GetComponent<Image>();
        extractBarFillImage.color = CyanAccent;
        extractBarFillImage.raycastTarget = false;

        // Dòng chi tiết stream / kết quả xác nhận
        extractDetailText = CreateText(card.transform, "DetailText", "", 16f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center, font,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 52f), new Vector2(-24f, 88f), 2f);

        // Gợi ý phím tắt phía dưới
        extractHintText = CreateText(card.transform, "HintText", "", 13f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center, font,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 16f), new Vector2(-24f, 42f), 3f);

        overlay.SetActive(false);
        extractOverlay = overlay;
    }

    private void EnsureHudToast()
    {
        if (hudToastPanel != null) return;

        Canvas canvas = FindSceneCanvas();
        if (canvas == null) return;

        TMP_FontAsset font = FindFont(canvas.transform);
        Transform safeParent = SafeAreaFitter.GetOrCreateSafeAreaRoot(canvas);

        GameObject toast = new GameObject("ExtractedToastPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        toast.transform.SetParent(safeParent != null ? safeParent : canvas.transform, false);

        RectTransform rect = toast.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -86f);
        rect.sizeDelta = new Vector2(560f, 48f);

        Image bg = toast.GetComponent<Image>();
        bg.color = new Color(0.04f, 0.16f, 0.11f, 0.94f);
        bg.raycastTarget = false;

        Outline outline = toast.GetComponent<Outline>();
        outline.effectColor = new Color(GreenSuccess.r, GreenSuccess.g, GreenSuccess.b, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        hudToastText = CreateText(toast.transform, "ToastText", "DATA EXTRACTED", 19f, FontStyles.Bold, GreenSuccess, TextAlignmentOptions.Center, font,
            Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f), 2.5f);
        hudToastText.raycastTarget = false;

        toast.SetActive(false);
        hudToastPanel = toast;
    }

    private static TextMeshProUGUI CreateText(
        Transform parent,
        string name,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment,
        TMP_FontAsset font,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        float charSpacing)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.characterSpacing = charSpacing;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 11f;
        tmp.fontSizeMax = fontSize;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        return tmp;
    }
}
