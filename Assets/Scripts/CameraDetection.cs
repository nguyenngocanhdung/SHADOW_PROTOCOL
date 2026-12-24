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

    [Tooltip("Góc nhìn của Camera (độ), thường hẹp hơn Guard vì Camera đứng cố định")]
    [Range(0f, 180f)]
    [SerializeField] private float viewAngle = 50f;

    [Header("Va chạm / che khuất")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private LayerMask playerMask;

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;

    // Hướng camera đang nhìn hiện tại, do SecurityCamera cập nhật theo góc quét
    public Vector2 FacingDirection { get; set; } = Vector2.down;

    /// <summary>
    /// Kiểm tra Camera có đang nhìn thấy Player hay không (khoảng cách + góc nhìn + không bị che khuất).
    /// </summary>
    public bool CanSeePlayer(out Transform player)
    {
        player = null;

        Collider2D target = Physics2D.OverlapCircle(transform.position, viewRadius, playerMask);
        if (target == null)
        {
            return false;
        }

        Vector2 directionToPlayer = (target.transform.position - transform.position).normalized;

        float angleToPlayer = Vector2.Angle(FacingDirection, directionToPlayer);
        if (angleToPlayer > viewAngle / 2f)
        {
            return false;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, target.transform.position);
        RaycastHit2D hit = Physics2D.Raycast(transform.position, directionToPlayer, distanceToPlayer, obstacleMask);

        if (hit.collider != null)
        {
            return false;
        }

        player = target.transform;
        return true;
    }

    public float ViewRadius => viewRadius;
    public float ViewAngle => viewAngle;

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;

        Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, viewRadius);

        Vector3 facing = FacingDirection == Vector2.zero ? Vector3.down : (Vector3)FacingDirection;
        Vector3 leftBoundary = DirectionFromAngle(-viewAngle / 2f, facing);
        Vector3 rightBoundary = DirectionFromAngle(viewAngle / 2f, facing);

        Gizmos.color = Color.cyan;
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
