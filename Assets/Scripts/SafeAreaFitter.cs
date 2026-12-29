using UnityEngine;

/// <summary>
/// Tự động co vùng HUD vào bên trong Screen.safeArea trên thiết bị Mobile (tai thỏ, camera đục lỗ, góc bo tròn, thanh cử chỉ Android).
/// Tự cập nhật lại nếu người chơi xoay ngang giữa Landscape Left <-> Landscape Right.
/// Trên PC, vùng luôn giữ toàn màn hình (0..1) không bị dịch lệch.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    private RectTransform rectTransform;
    private Rect lastSafeArea = Rect.zero;
    private Vector2Int lastScreenSize = Vector2Int.zero;
    private bool lastIsMobile;

    /// <summary>
    /// Tìm hoặc tạo 1 container "SafeAreaContainer" nằm ở lớp HUD dưới cùng của Canvas
    /// (nằm dưới TerminalPanel / PausePanel / VictoryPanel / GameOverPanel).
    /// </summary>
    public static Transform GetOrCreateSafeAreaRoot(Canvas canvas)
    {
        if (canvas == null) return null;

        Transform existing = canvas.transform.Find("SafeAreaContainer");
        if (existing != null)
        {
            if (existing.GetComponent<SafeAreaFitter>() == null)
            {
                existing.gameObject.AddComponent<SafeAreaFitter>();
            }
            return existing;
        }

        GameObject go = new GameObject("SafeAreaContainer", typeof(RectTransform), typeof(SafeAreaFitter));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Đặt ở đầu danh sách con của Canvas để mọi panel toàn màn hình (Terminal/Pause/Victory/GameOver) luôn vẽ đè lên trên HUD
        go.transform.SetAsFirstSibling();

        go.GetComponent<SafeAreaFitter>().ApplySafeArea(force: true);
        return go.transform;
    }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySafeArea(force: true);
    }

    private void OnEnable()
    {
        ApplySafeArea(force: true);
    }

    private void Update()
    {
        ApplySafeArea(force: false);
    }

    public void ApplySafeArea(bool force)
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null) return;
        }

        int screenW = Screen.width;
        int screenH = Screen.height;
        if (screenW <= 0 || screenH <= 0) return;

        bool isMobile = PlatformInput.IsMobile;
        Rect safeArea = isMobile ? Screen.safeArea : new Rect(0f, 0f, screenW, screenH);
        Vector2Int screenSize = new Vector2Int(screenW, screenH);

        if (!force && safeArea == lastSafeArea && screenSize == lastScreenSize && isMobile == lastIsMobile)
        {
            return;
        }

        lastSafeArea = safeArea;
        lastScreenSize = screenSize;
        lastIsMobile = isMobile;

        Vector2 anchorMin = new Vector2(
            Mathf.Clamp01(safeArea.xMin / screenW),
            Mathf.Clamp01(safeArea.yMin / screenH)
        );
        Vector2 anchorMax = new Vector2(
            Mathf.Clamp01(safeArea.xMax / screenW),
            Mathf.Clamp01(safeArea.yMax / screenH)
        );

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
