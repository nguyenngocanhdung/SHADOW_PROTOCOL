using System;
using UnityEngine;

/// <summary>
/// Trung tâm báo động của toàn map: bất kỳ Guard hoặc Camera nào phát hiện Player
/// đều gọi AlarmSystem.Instance.TriggerAlarm(vị trí) để báo động.
///
/// Các hệ thống khác (GuardAI, UI, âm thanh...) đăng ký lắng nghe sự kiện
/// OnAlarmTriggered / OnAlarmCleared để phản ứng (ví dụ: các Guard khác chạy tới
/// vị trí báo động để hỗ trợ kiểm tra, hoặc UI hiển thị trạng thái báo động).
///
/// Đặt script này trên 1 GameObject duy nhất trong Scene (ví dụ "GameManager" hoặc
/// "AlarmSystem"), KHÔNG đặt trên nhiều object cùng lúc.
/// </summary>
public class AlarmSystem : MonoBehaviour
{
    public static AlarmSystem Instance { get; private set; }

    [Header("Thời gian")]
    [Tooltip("Nếu không có Guard/Camera nào báo động thêm trong khoảng thời gian này, báo động tự tắt")]
    [SerializeField] private float alarmCooldown = 5f;

    public bool IsAlarmActive { get; private set; }
    public Vector2 AlarmPosition { get; private set; }

    /// <summary>Được gọi khi báo động vừa được kích hoạt (hoặc cập nhật vị trí mới). Tham số: vị trí báo động.</summary>
    public event Action<Vector2> OnAlarmTriggered;

    /// <summary>Được gọi khi báo động tắt (hết cooldown, không ai phát hiện thêm Player).</summary>
    public event Action OnAlarmCleared;

    private float cooldownTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        if (!IsAlarmActive) return;

        cooldownTimer += Time.deltaTime;
        if (cooldownTimer >= alarmCooldown)
        {
            ClearAlarm();
        }
    }

    /// <summary>
    /// Gọi hàm này từ GuardAI hoặc SecurityCamera khi phát hiện Player.
    /// Có thể gọi nhiều lần liên tục (mỗi lần phát hiện sẽ reset lại bộ đếm thời gian tắt báo động).
    /// </summary>
    public void TriggerAlarm(Vector2 position)
    {
        bool isNewAlarm = !IsAlarmActive;

        IsAlarmActive = true;
        AlarmPosition = position;
        cooldownTimer = 0f;

        OnAlarmTriggered?.Invoke(position);

        if (isNewAlarm)
        {
            Debug.Log("[AlarmSystem] Báo động được kích hoạt tại: " + position);
        }
    }

    /// <summary>Tắt báo động thủ công (ví dụ khi Player thoát khỏi căn cứ thành công).</summary>
    public void ClearAlarm()
    {
        if (!IsAlarmActive) return;

        IsAlarmActive = false;
        cooldownTimer = 0f;
        OnAlarmCleared?.Invoke();

        Debug.Log("[AlarmSystem] Báo động đã tắt.");
    }
}
