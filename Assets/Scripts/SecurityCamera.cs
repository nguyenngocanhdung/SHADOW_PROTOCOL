using UnityEngine;

/// <summary>
/// Hành vi của một Camera an ninh gắn trên tường: quét qua lại trong một góc cố định
/// quanh "hướng gốc" (baseDirection). Khi CameraDetection phát hiện Player, Camera sẽ
/// dừng quét, chuyển màu cảnh báo (nếu có SpriteRenderer) và gọi AlarmSystem kích hoạt báo động.
/// </summary>
[RequireComponent(typeof(CameraDetection))]
public class SecurityCamera : MonoBehaviour
{
    [Header("Hướng quét")]
    [Tooltip("Hướng trung tâm Camera nhìn vào khi không báo động (ví dụ: Vector2.down)")]
    [SerializeField] private Vector2 baseDirection = Vector2.down;

    [Tooltip("Tổng góc quét qua lại quanh hướng gốc (độ)")]
    [SerializeField] private float sweepAngle = 60f;

    [Tooltip("Tốc độ quét (độ/giây)")]
    [SerializeField] private float sweepSpeed = 40f;

    [Header("Khi phát hiện Player")]
    [Tooltip("Camera dừng quét trong bao lâu sau khi phát hiện, trước khi quét tiếp")]
    [SerializeField] private float alertFreezeDuration = 2f;

    [Header("Hiển thị (tùy chọn)")]
    [SerializeField] private SpriteRenderer coneRenderer;
    [SerializeField] private Color normalColor = Color.yellow;
    [SerializeField] private Color alertColor = Color.red;

    private CameraDetection detection;
    private bool isAlerted;
    private float alertTimer;

    private void Awake()
    {
        detection = GetComponent<CameraDetection>();
        detection.FacingDirection = baseDirection.normalized;
        SetVisual(normalColor);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (isAlerted)
        {
            HandleAlertFreeze();
        }
        else
        {
            Sweep();
        }

        if (detection.CanSeePlayer(out Transform player))
        {
            OnPlayerSpotted(player);
        }
    }

    /// <summary>Xoay hướng nhìn qua lại quanh baseDirection theo kiểu Ping-Pong.</summary>
    private void Sweep()
    {
        float halfAngle = sweepAngle / 2f;
        float offset = Mathf.PingPong(Time.time * sweepSpeed, sweepAngle) - halfAngle;

        detection.FacingDirection = RotateVector(baseDirection.normalized, offset);
    }

    private void HandleAlertFreeze()
    {
        alertTimer += Time.deltaTime;
        if (alertTimer >= alertFreezeDuration)
        {
            isAlerted = false;
            alertTimer = 0f;
            SetVisual(normalColor);
        }
    }

    private void OnPlayerSpotted(Transform player)
    {
        isAlerted = true;
        alertTimer = 0f;
        SetVisual(alertColor);

        // Camera quay thẳng vào Player trong lúc báo động, thay vì tiếp tục quét
        detection.FacingDirection = ((Vector2)player.position - (Vector2)transform.position).normalized;

        if (AlarmSystem.Instance != null)
        {
            AlarmSystem.Instance.TriggerAlarm(player.position);
        }
    }

    private void SetVisual(Color color)
    {
        if (coneRenderer != null)
        {
            coneRenderer.color = color;
        }
    }

    private Vector2 RotateVector(Vector2 vector, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);

        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos
        );
    }
}
