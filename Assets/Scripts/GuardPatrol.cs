using UnityEngine;

/// <summary>
/// Quản lý hành vi tuần tra của Guard:
/// - Chế độ Waypoint: đi lần lượt qua danh sách điểm Waypoint, dừng chờ tại mỗi điểm.
/// - Chế độ Random Wander: đi ngẫu nhiên trong một vùng giới hạn cố định (patrolAreaCenter + patrolAreaSize)
///   để Guard không bao giờ đi ra ngoài map.
/// </summary>
public class GuardPatrol : MonoBehaviour
{
    [Header("Chế độ tuần tra")]
    [Tooltip("Bật: Guard tự đi ngẫu nhiên trong vùng giới hạn. Tắt: Guard đi lần lượt qua từng Waypoint.")]
    [SerializeField] private bool useRandomWander = true;

    [Tooltip("Danh sách điểm Waypoint (chỉ dùng khi Use Random Wander đang TẮT).")]
    [SerializeField] private Transform[] waypoints;

    [Tooltip("Thời gian Guard đứng chờ tại mỗi điểm trước khi đi tiếp (giây).")]
    [SerializeField] private float waitTimeAtWaypoint = 2f;

    [Header("Vùng giới hạn Random Wander")]
    [Tooltip("Bật: lấy vị trí ban đầu của Guard làm tâm vùng tuần tra. Tắt: dùng Patrol Area Center bên dưới.")]
    [SerializeField] private bool useStartPositionAsCenter = true;

    [Tooltip("Tâm vùng tuần tra cố định (chỉ dùng khi Use Start Position As Center đang TẮT).")]
    [SerializeField] private Vector2 patrolAreaCenter = Vector2.zero;

    [Tooltip("Kích thước (rộng, cao) của vùng giới hạn tuần tra cố định.")]
    [SerializeField] private Vector2 patrolAreaSize = new Vector2(8f, 8f);

    [Tooltip("Quãng đường tối đa Guard đi mỗi lần khi Random Wander.")]
    [SerializeField] private float wanderDistance = 3f;

    [Header("Chống kẹt khi tuần tra")]
    [Tooltip("Nếu Guard đi mà gần như không nhúc nhích trong khoảng thời gian này (giây) thì tự chọn hướng mới")]
    [SerializeField] private float stuckCheckInterval = 0.45f;

    [Tooltip("Quãng đường tối thiểu Guard phải đi được trong mỗi chu kỳ kiểm tra kẹt")]
    [SerializeField] private float minProgressDistance = 0.08f;

    private Vector2 resolvedCenter;
    private Vector2 wanderTarget;
    private bool hasWanderTarget;
    private int currentWaypointIndex;
    private float waitTimer;
    private bool isWaiting;

    private Vector2 lastStuckCheckPos;
    private float stuckTimer;
    private Vector2 lastBlockedDirection;
    private bool hasBlockedDirection;

    private void Awake()
    {
        resolvedCenter = useStartPositionAsCenter ? (Vector2)transform.position : patrolAreaCenter;
        lastStuckCheckPos = transform.position;
    }

    /// <summary>Gọi mỗi frame khi Guard đang ở trạng thái Patrol.</summary>
    public void TickPatrol(GuardMovement movement)
    {
        if (movement == null) return;

        if (useRandomWander)
        {
            UpdateRandomWander(movement);
            return;
        }

        UpdateWaypointPatrol(movement);
    }

    /// <summary>Reset trạng thái chờ để Guard tiếp tục tuần tra ngay (vd: vừa mất dấu Player).</summary>
    public void ResetWait()
    {
        isWaiting = false;
        waitTimer = 0f;
        hasWanderTarget = false;
        hasBlockedDirection = false;
        ResetStuckCheck();
    }

    /// <summary>Xử lý khi Guard đụng tường/vật cản trong lúc tuần tra -> đổi hướng ngay.</summary>
    public void HandleObstacleHit()
    {
        isWaiting = false;
        waitTimer = 0f;

        if (useRandomWander)
        {
            if (hasWanderTarget)
            {
                Vector2 toTarget = wanderTarget - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    lastBlockedDirection = toTarget.normalized;
                    hasBlockedDirection = true;
                }
            }

            hasWanderTarget = false;
            ResetStuckCheck();
            return;
        }

        if (waypoints == null || waypoints.Length == 0) return;
        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
    }

    private void ResetStuckCheck()
    {
        lastStuckCheckPos = transform.position;
        stuckTimer = 0f;
    }

    private void UpdateWaypointPatrol(GuardMovement movement)
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            movement.Stop();
            return;
        }

        if (isWaiting)
        {
            movement.Stop();
            waitTimer += Time.deltaTime;
            if (waitTimer >= waitTimeAtWaypoint)
            {
                isWaiting = false;
                waitTimer = 0f;
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            }
            return;
        }

        Transform targetTransform = waypoints[currentWaypointIndex];
        if (targetTransform == null)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            return;
        }

        bool arrived = movement.MoveTowardsPatrol(targetTransform.position);
        if (arrived)
        {
            isWaiting = true;
            waitTimer = 0f;
        }
    }

    private void UpdateRandomWander(GuardMovement movement)
    {
        if (isWaiting)
        {
            movement.Stop();
            waitTimer += Time.deltaTime;
            if (waitTimer >= waitTimeAtWaypoint)
            {
                isWaiting = false;
                waitTimer = 0f;
                hasWanderTarget = false;
                hasBlockedDirection = false;
                ResetStuckCheck();
            }
            else
            {
                return;
            }
        }

        if (!hasWanderTarget)
        {
            PickNewWanderTarget();
            ResetStuckCheck();
        }

        bool arrived = movement.MoveTowardsPatrol(wanderTarget);
        if (arrived)
        {
            isWaiting = true;
            waitTimer = 0f;
            hasWanderTarget = false;
            hasBlockedDirection = false;
            ResetStuckCheck();
            return;
        }

        // Chống kẹt: nếu vị trí Guard gần như không đổi sau stuckCheckInterval -> chọn hướng mới
        stuckTimer += Time.deltaTime;
        if (stuckTimer >= stuckCheckInterval)
        {
            float moved = Vector2.Distance(transform.position, lastStuckCheckPos);
            if (moved < minProgressDistance)
            {
                Vector2 toTarget = wanderTarget - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    lastBlockedDirection = toTarget.normalized;
                    hasBlockedDirection = true;
                }

                hasWanderTarget = false;
            }
            else
            {
                hasBlockedDirection = false;
            }

            ResetStuckCheck();
        }
    }

    private void PickNewWanderTarget()
    {
        Vector2 halfSize = new Vector2(Mathf.Max(0.5f, patrolAreaSize.x * 0.5f), Mathf.Max(0.5f, patrolAreaSize.y * 0.5f));
        Vector2 min = resolvedCenter - halfSize;
        Vector2 max = resolvedCenter + halfSize;
        Vector2 currentPos = transform.position;

        Vector2 fallbackCandidate = resolvedCenter;
        bool foundFallback = false;

        // Thử tối đa 16 lần để chọn điểm ngẫu nhiên nằm trong vùng giới hạn, đủ xa và không bị vật cản chắn ngay trước mặt
        for (int attempt = 0; attempt < 16; attempt++)
        {
            float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 randomDirection = new Vector2(Mathf.Cos(randomAngle), Mathf.Sin(randomAngle));

            // 8 lần đầu ưu tiên tránh hướng vừa bị kẹt
            if (hasBlockedDirection && attempt < 8 && Vector2.Dot(randomDirection, lastBlockedDirection) > 0.2f)
                continue;

            float step = Random.Range(Mathf.Min(1f, wanderDistance), Mathf.Max(1f, wanderDistance));

            Vector2 candidate = currentPos + randomDirection * step;
            candidate.x = Mathf.Clamp(candidate.x, min.x, max.x);
            candidate.y = Mathf.Clamp(candidate.y, min.y, max.y);

            float dist = Vector2.Distance(currentPos, candidate);
            if (dist < 0.4f)
                continue;

            if (!foundFallback)
            {
                fallbackCandidate = candidate;
                foundFallback = true;
            }

            if (!IsPathBlocked(currentPos, candidate))
            {
                wanderTarget = candidate;
                hasWanderTarget = true;
                return;
            }
        }

        // Fallback: ưu tiên một hướng khác còn đi được thay vì luôn quay về tâm bị kẹt
        wanderTarget = foundFallback ? fallbackCandidate : resolvedCenter;
        hasWanderTarget = true;
    }

    private bool IsPathBlocked(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        if (distance <= 0.05f) return false;

        // Chỉ kiểm tra đoạn ngắn phía trước (~1.2m) để Guard không chọn hướng đâm thẳng vào tường/vật cản
        float checkDistance = Mathf.Min(distance, 1.2f);
        RaycastHit2D[] hits = Physics2D.CircleCastAll(from, 0.35f, delta / distance, checkDistance);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger) continue;
            if (col.gameObject == gameObject) continue;
            if (col.GetComponent<PlayerMovement>() != null) continue;
            // Bỏ qua va chạm sát biên (distance ~ 0) để không khóa hướng đi ra khỏi tường đang chạm
            if (hits[i].distance <= 0.01f) continue;

            return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (useRandomWander)
        {
            Vector2 center = Application.isPlaying
                ? resolvedCenter
                : (useStartPositionAsCenter ? (Vector2)transform.position : patrolAreaCenter);

            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(center, new Vector3(patrolAreaSize.x, patrolAreaSize.y, 0f));
        }

        if (waypoints == null || waypoints.Length == 0) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawWireSphere(waypoints[i].position, 0.15f);

            Transform next = waypoints[(i + 1) % waypoints.Length];
            if (next != null)
            {
                Gizmos.DrawLine(waypoints[i].position, next.position);
            }
        }
    }
}
