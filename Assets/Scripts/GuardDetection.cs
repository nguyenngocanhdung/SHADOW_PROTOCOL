using UnityEngine;

/// <summary>
/// Chịu trách nhiệm "nhìn" của Guard: kiểm tra khoảng cách, góc nhìn (hướng nhìn)
/// và đường thẳng tới Player (line of sight) để quyết định Guard có phát hiện
/// được Player hay không.
///
/// Script này KHÔNG tự di chuyển hay đổi trạng thái Guard - nó chỉ trả lời câu hỏi
/// "có đang thấy Player không?" để GuardAI dùng kết quả đó.
/// </summary>
public class GuardDetection : MonoBehaviour
{
    [Header("Vùng quan sát")]
    [Tooltip("Bán kính tối đa Guard có thể nhìn thấy Player")]
    [SerializeField] private float viewRadius = 5f;
    [Tooltip("Khoảng cách phát hiện Player ở mọi hướng")]
    [SerializeField] private float closeDetectionRadius = 1.5f;

    [Tooltip("Góc nhìn của Guard (độ). 90 = nhìn được 45 độ mỗi bên so với hướng mặt")]
    [Range(0f, 360f)]
    [SerializeField] private float viewAngle = 90f;

    [Header("Va chạm / che khuất")]
    [Tooltip("Những layer được coi là vật cản chặn tầm nhìn (tường, thùng...)")]
    [SerializeField] private LayerMask obstacleMask;

    [Tooltip("Layer của Player, dùng để tìm Player trong vùng bán kính")]
    [SerializeField] private LayerMask playerMask;

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;

    // Hướng mặt hiện tại của Guard (do GuardMovement cập nhật mỗi frame)
    public Vector2 FacingDirection { get; set; } = Vector2.down;

    /// <summary>
    /// Kiểm tra xem Guard có đang nhìn thấy Player hay không.
    /// Trả về true và gán transform Player ra "player" nếu phát hiện được.
    /// </summary>
    public bool CanSeePlayer(out Transform player)
    {
        player = null;

        Collider2D target = Physics2D.OverlapCircle(transform.position, viewRadius, playerMask);
        if (target == null)
        {
            return false; // 1. Kiểm tra khoảng cách: không có Player trong bán kính
        }

        Vector2 directionToPlayer = (target.transform.position - transform.position).normalized;

        // 2. Kiểm tra hướng nhìn: Player có nằm trong góc nhìn (viewAngle) không
        // 2. Kiểm tra khoảng cách và hướng nhìn
        float distanceToPlayer = Vector2.Distance(
            transform.position,
            target.transform.position
        );

        float angleToPlayer = Vector2.Angle(
            FacingDirection,
            directionToPlayer
        );

        // Nếu Player ở ngoài vùng cảnh giác gần,
        // Guard phải kiểm tra góc nhìn bình thường.
        if (distanceToPlayer > closeDetectionRadius &&
            angleToPlayer > viewAngle / 2f)
        {
            return false;
        }

        // 3. Kiểm tra vật cản chắn tầm nhìn (line of sight) bằng Raycast
     
        RaycastHit2D hit = Physics2D.Raycast(transform.position, directionToPlayer, distanceToPlayer, obstacleMask);

        if (hit.collider != null)
        {
            return false; // Bị tường/vật cản che mất, không phát hiện được
        }

        // 4. Thỏa mãn cả khoảng cách, góc nhìn và không bị che -> phát hiện Player
        player = target.transform;
        return true;
    }

    public float ViewRadius => viewRadius;
    public float ViewAngle => viewAngle;

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;

        Gizmos.color = new Color(1f, 1f, 0f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, viewRadius);

        Vector3 facing = FacingDirection == Vector2.zero ? Vector3.down : (Vector3)FacingDirection;
        Vector3 leftBoundary = DirectionFromAngle(-viewAngle / 2f, facing);
        Vector3 rightBoundary = DirectionFromAngle(viewAngle / 2f, facing);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + leftBoundary * viewRadius);
        Gizmos.DrawLine(transform.position, transform.position + rightBoundary * viewRadius);
    }

    private Vector3 DirectionFromAngle(float angleDegrees, Vector3 baseDirection)
    {
        float baseAngle = Mathf.Atan2(baseDirection.y, baseDirection.x) * Mathf.Rad2Deg;
        float angle = baseAngle + angleDegrees;
        return new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
    }
}
