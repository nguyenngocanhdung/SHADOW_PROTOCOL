using UnityEngine;

/// <summary>
/// "Con mắt" của Camera an ninh - giống GuardDetection nhưng dùng cho một vật thể
/// đứng yên tại chỗ (Camera), chỉ xoay hướng nhìn chứ không di chuyển.
///
/// SecurityCamera.cs sẽ cập nhật FacingDirection mỗi frame theo góc quét hiện tại,
/// rồi gọi CanSeePlayer() để kiểm tra có phát hiện Player hay không.
/// </summary>
public class CameraDetection : MonoBehaviour
{
    [Header("Vùng quan sát")]
    [Tooltip("Khoảng cách tối đa Camera có thể nhìn thấy Player")]
    [SerializeField] private float viewRadius = 6f;

    [Tooltip("Góc nhìn của Camera (độ), giới hạn 75° giống góc nhìn camera an ninh thực tế")]
    [Range(0f, 180f)]
    [SerializeField] private float viewAngle = 75f;

    [Header("Va chạm / che khuất")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private LayerMask playerMask;

    [Header("Gắn trên tường (Wall-mount)")]
    [Tooltip("Bật: nếu Camera đặt trực tiếp lên tile tường, tự dịch tâm chiếu ra sát mép ngoài của bức tường đó theo hướng gắn để vẫn hiện cone và vẫn bị chắn bởi các tường khác.")]
    [SerializeField] private bool exitMountingWall = true;

    [Tooltip("Khoảng cách tối đa dịch ra khỏi tile tường gắn camera (1 tile = 1.0)")]
    [SerializeField] private float maxWallExitDistance = 1.1f;

    [Tooltip("Đệm nhỏ sau khi thoát khỏi mép tường để tia Raycast không bị dính lại collider tường đó")]
    [SerializeField] private float wallExitMargin = 0.05f;

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;

    // Hướng camera đang nhìn hiện tại, do SecurityCamera cập nhật theo góc quét
    public Vector2 FacingDirection { get; set; } = Vector2.down;

    // Hướng gốc camera gắn trên tường (do SecurityCamera đồng bộ từ baseDirection)
    public Vector2 MountDirection { get; set; } = Vector2.down;

    /// <summary>
    /// Trả về tâm chiếu thực tế của ống kính Camera:
    /// - Nếu Camera nằm ngoài tường -> trả về đúng vị trí Camera (+ extraOffset).
    /// - Nếu Camera đặt lên tile thuộc Grid Wall -> tự dịch dọc theo MountDirection ra ngay sát mép ngoài bức tường đó
    ///   để không bị chính bức tường đang gắn che mất 360°, trong khi mọi tường/vật cản khác vẫn chắn bình thường.
    /// </summary>
    public Vector2 GetDetectionOrigin(Vector2 extraOffset = default)
    {
        Vector2 start = (Vector2)transform.position + extraOffset;
        if (!exitMountingWall || obstacleMask.value == 0)
        {
            return start;
        }

        if (Physics2D.OverlapPoint(start, obstacleMask) == null)
        {
            return start;
        }

        Vector2 dir = MountDirection.sqrMagnitude > 0.0001f
            ? MountDirection.normalized
            : (FacingDirection.sqrMagnitude > 0.0001f ? FacingDirection.normalized : Vector2.down);

        const float step = 0.04f;
        float maxDist = Mathf.Max(0.1f, maxWallExitDistance);

        for (float d = step; d <= maxDist; d += step)
        {
            Vector2 candidate = start + dir * d;
            if (Physics2D.OverlapPoint(candidate, obstacleMask) == null)
            {
                Vector2 nudged = candidate + dir * wallExitMargin;
                return Physics2D.OverlapPoint(nudged, obstacleMask) == null ? nudged : candidate;
            }
        }

        return start;
    }

    /// <summary>
    /// Kiểm tra Camera có đang nhìn thấy Player hay không (khoảng cách + góc nhìn + không bị che khuất).
    /// </summary>
    public bool CanSeePlayer(out Transform player)
    {
        player = null;

        Vector2 origin = GetDetectionOrigin();

        Collider2D target = Physics2D.OverlapCircle(origin, viewRadius, playerMask);
        if (target == null)
        {
            return false;
        }

        Vector2 toPlayer = (Vector2)target.transform.position - origin;
        float distanceToPlayer = toPlayer.magnitude;
        if (distanceToPlayer <= 0.0001f)
        {
            player = target.transform;
            return true;
        }

        Vector2 directionToPlayer = toPlayer / distanceToPlayer;

        float angleToPlayer = Vector2.Angle(FacingDirection, directionToPlayer);
        if (angleToPlayer > viewAngle / 2f)
        {
            return false;
        }

        RaycastHit2D hit = Physics2D.Raycast(origin, directionToPlayer, distanceToPlayer, obstacleMask);
        if (hit.collider != null)
        {
            return false;
        }

        player = target.transform;
        return true;
    }

    public float ViewRadius => viewRadius;
    public float ViewAngle => viewAngle;
    public LayerMask ObstacleMask => obstacleMask;

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;

        Vector3 origin = Application.isPlaying ? (Vector3)GetDetectionOrigin() : transform.position;

        Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
        Gizmos.DrawWireSphere(origin, viewRadius);

        Vector3 facing = FacingDirection == Vector2.zero ? Vector3.down : (Vector3)FacingDirection;
        Vector3 leftBoundary = DirectionFromAngle(-viewAngle / 2f, facing);
        Vector3 rightBoundary = DirectionFromAngle(viewAngle / 2f, facing);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + leftBoundary * viewRadius);
        Gizmos.DrawLine(origin, origin + rightBoundary * viewRadius);
    }

    private Vector3 DirectionFromAngle(float angleDegrees, Vector3 baseDirection)
    {
        float baseAngle = Mathf.Atan2(baseDirection.y, baseDirection.x) * Mathf.Rad2Deg;
        float angle = baseAngle + angleDegrees;
        return new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
    }
}
