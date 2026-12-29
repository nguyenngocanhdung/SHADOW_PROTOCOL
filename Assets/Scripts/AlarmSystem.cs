using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Trung tâm báo động của toàn map: bất kỳ Camera (hoặc Guard) nào phát hiện Player
/// đều gọi AlarmSystem.EnsureInstance().TriggerAlarm(vị trí) để báo động.
///
/// Tự động phát sự kiện cho GuardAI trong phạm vi chạy tới, phát âm thanh còi (nếu có),
/// và hiển thị banner cảnh báo nhấp nháy trên HUD mà không cần cài đặt thêm trên scene.
/// </summary>
public class AlarmSystem : MonoBehaviour
{
    public static AlarmSystem Instance { get; private set; }

    /// <summary>Sự kiện tĩnh giúp GuardAI luôn nhận báo động dù AlarmSystem được tạo tự động lúc runtime.</summary>
    public static event Action<Vector2> OnAnyAlarmTriggered;
    public static event Action OnAnyAlarmCleared;

    [Header("Thời gian")]
    [Tooltip("Nếu không có Camera/Guard nào báo động thêm trong khoảng thời gian này, báo động tự tắt")]
    [SerializeField] private float alarmCooldown = 5f;

    [Header("Cảnh báo HUD (tùy chọn)")]
    [SerializeField] private bool showAlarmBanner = true;
    [SerializeField] private GameObject alarmBannerObject;
    [SerializeField] private TMP_Text alarmBannerText;
    [SerializeField] private string alarmMessage = "SECURITY ALERT! GUARDS INCOMING";
    [SerializeField] private float blinkSpeed = 4.5f;

    public bool IsAlarmActive { get; private set; }
    public Vector2 AlarmPosition { get; private set; }

    /// <summary>Được gọi khi báo động vừa được kích hoạt (hoặc cập nhật vị trí mới). Tham số: vị trí báo động.</summary>
    public event Action<Vector2> OnAlarmTriggered;

    /// <summary>Được gọi khi báo động tắt (hết cooldown, không ai phát hiện thêm Player).</summary>
    public event Action OnAlarmCleared;

    private float cooldownTimer;
    private float activeCooldownDuration;
    private CanvasGroup bannerCanvasGroup;

    public static AlarmSystem EnsureInstance()
    {
        if (Instance != null) return Instance;

        AlarmSystem existing = FindFirstObjectByType<AlarmSystem>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("AlarmSystem");
        return go.AddComponent<AlarmSystem>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (alarmBannerObject != null)
        {
            alarmBannerObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            AudioManager.Instance?.SetAlarmSound(false);
            Instance = null;
        }
    }

    private void Update()
    {
        if (!IsAlarmActive || Time.timeScale == 0f) return;

        UpdateBannerBlink();

        cooldownTimer += Time.deltaTime;
        if (cooldownTimer >= activeCooldownDuration)
        {
            ClearAlarm();
        }
    }

    /// <summary>
    /// Kích hoạt báo động có giới hạn vùng (Alert Area) và số Guard tối đa (maxGuardsToAlert).
    /// Chỉ điều động tối đa maxGuardsToAlert Guard đang nằm trong vùng chữ nhật (ưu tiên gần nhất).
    /// Nếu duration > 0 sẽ dùng đúng thời gian đó (vd: alertFreezeDuration của Camera) để tắt banner & âm thanh.
    /// </summary>
    public void TriggerScopedAlarm(Vector2 playerPosition, Vector2 alertAreaCenter, Vector2 alertAreaSize, int maxGuardsToAlert, float duration = -1f)
    {
        ActivateAlarmState(playerPosition, invokeGlobalGuardEvent: false, duration: duration);
        DispatchGuardsInArea(playerPosition, alertAreaCenter, alertAreaSize, maxGuardsToAlert);
    }

    /// <summary>
    /// Gọi hàm này khi muốn phát báo động toàn cục (mọi Guard trong alarmHearRadius tự nghe thấy).
    /// </summary>
    public void TriggerAlarm(Vector2 position, float duration = -1f)
    {
        ActivateAlarmState(position, invokeGlobalGuardEvent: true, duration: duration);
    }

    private void ActivateAlarmState(Vector2 position, bool invokeGlobalGuardEvent, float duration)
    {
        bool isNewAlarm = !IsAlarmActive;

        IsAlarmActive = true;
        AlarmPosition = position;
        cooldownTimer = 0f;
        activeCooldownDuration = duration > 0f ? duration : alarmCooldown;

        if (isNewAlarm)
        {
            AudioManager.Instance?.SetAlarmSound(true);
            SetBannerVisible(true);
            Debug.Log("[AlarmSystem] Báo động được kích hoạt tại: " + position);
        }

        OnAlarmTriggered?.Invoke(position);

        if (invokeGlobalGuardEvent)
        {
            OnAnyAlarmTriggered?.Invoke(position);
        }
    }

    private void DispatchGuardsInArea(Vector2 playerPosition, Vector2 areaCenter, Vector2 areaSize, int maxGuards)
    {
        float halfW = Mathf.Max(0.5f, areaSize.x * 0.5f);
        float halfH = Mathf.Max(0.5f, areaSize.y * 0.5f);

        GuardAI[] allGuards = FindObjectsByType<GuardAI>(FindObjectsSortMode.None);
        List<GuardAI> availableCandidates = new List<GuardAI>();
        int alreadyRespondingCount = 0;

        for (int i = 0; i < allGuards.Length; i++)
        {
            GuardAI guard = allGuards[i];
            if (guard == null || !guard.enabled || !guard.CanRespondToAlarm) continue;

            Vector2 guardPos = guard.transform.position;
            bool insideArea =
                Mathf.Abs(guardPos.x - areaCenter.x) <= halfW &&
                Mathf.Abs(guardPos.y - areaCenter.y) <= halfH;

            if (!insideArea) continue;

            if (guard.IsChasing)
            {
                alreadyRespondingCount++;
                continue;
            }

            if (guard.IsInvestigating)
            {
                // Cập nhật vị trí mới nhất cho Guard đã được điều động, không gọi thêm vượt quá giới hạn
                guard.RespondToAlarm(playerPosition);
                alreadyRespondingCount++;
                continue;
            }

            availableCandidates.Add(guard);
        }

        if (availableCandidates.Count == 0) return;

        // Ưu tiên gọi các Guard gần vị trí Player nhất trong vùng báo động
        availableCandidates.Sort((a, b) =>
        {
            float distA = ((Vector2)a.transform.position - playerPosition).sqrMagnitude;
            float distB = ((Vector2)b.transform.position - playerPosition).sqrMagnitude;
            return distA.CompareTo(distB);
        });

        int toDispatch = maxGuards <= 0
            ? availableCandidates.Count
            : Mathf.Max(0, maxGuards - alreadyRespondingCount);

        int dispatched = 0;
        for (int i = 0; i < availableCandidates.Count && dispatched < toDispatch; i++)
        {
            if (availableCandidates[i].RespondToAlarm(playerPosition))
            {
                dispatched++;
            }
        }
    }

    /// <summary>Tắt báo động (hết cooldown hoặc khi kết thúc màn chơi).</summary>
    public void ClearAlarm()
    {
        if (!IsAlarmActive) return;

        IsAlarmActive = false;
        cooldownTimer = 0f;

        AudioManager.Instance?.SetAlarmSound(false);
        SetBannerVisible(false);

        OnAlarmCleared?.Invoke();
        OnAnyAlarmCleared?.Invoke();

        Debug.Log("[AlarmSystem] Báo động đã tắt.");
    }

    private void SetBannerVisible(bool visible)
    {
        if (!showAlarmBanner) return;

        if (visible)
        {
            EnsureAlarmBanner();
        }

        if (alarmBannerObject == null) return;

        alarmBannerObject.SetActive(visible);
        if (visible)
        {
            alarmBannerObject.transform.SetAsLastSibling();
            if (alarmBannerText != null)
            {
                alarmBannerText.text = alarmMessage;
            }
            if (bannerCanvasGroup != null)
            {
                bannerCanvasGroup.alpha = 1f;
            }
        }
    }

    private void UpdateBannerBlink()
    {
        if (bannerCanvasGroup == null || alarmBannerObject == null || !alarmBannerObject.activeSelf) return;

        float wave = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * blinkSpeed));
        bannerCanvasGroup.alpha = wave;
    }

    private void EnsureAlarmBanner()
    {
        if (alarmBannerObject != null)
        {
            if (bannerCanvasGroup == null)
            {
                bannerCanvasGroup = alarmBannerObject.GetComponent<CanvasGroup>();
            }
            return;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        TMP_FontAsset font = canvas.GetComponentInChildren<TMP_Text>(true)?.font;
        Transform safeParent = SafeAreaFitter.GetOrCreateSafeAreaRoot(canvas);

        GameObject banner = new GameObject("AlarmBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(CanvasGroup));
        banner.transform.SetParent(safeParent != null ? safeParent : canvas.transform, false);

        RectTransform rect = banner.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -24f);
        rect.sizeDelta = new Vector2(460f, 44f);

        Image bg = banner.GetComponent<Image>();
        bg.color = new Color(0.28f, 0.03f, 0.05f, 0.92f);
        bg.raycastTarget = false;

        Outline outline = banner.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.25f, 0.25f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        bannerCanvasGroup = banner.GetComponent<CanvasGroup>();
        bannerCanvasGroup.blocksRaycasts = false;
        bannerCanvasGroup.interactable = false;

        GameObject textObj = new GameObject("AlarmText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(banner.transform, false);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 4f);
        textRect.offsetMax = new Vector2(-14f, -4f);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.text = alarmMessage;
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.characterSpacing = 3f;
        tmp.color = new Color(1f, 0.42f, 0.42f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        banner.SetActive(false);
        alarmBannerObject = banner;
        alarmBannerText = tmp;
    }
}
