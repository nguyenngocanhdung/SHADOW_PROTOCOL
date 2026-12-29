using System;
using UnityEngine;

/// <summary>
/// Xử lý di chuyển vật lý và animation 8 hướng cho Guard.
/// Cách làm giống PlayerMovement.cs: đổi hướng theo Vector2 di chuyển và gọi
/// animator.Play("Guard_Walk_xxx" / "Guard_Idle_xxx") trực tiếp theo tên state.
///
/// GuardAI.cs sẽ gọi hàm MoveTowards(target) mỗi FixedUpdate để điều khiển
/// Guard di chuyển tới một vị trí (waypoint, vị trí Player, vị trí cuối thấy Player...).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class GuardMovement : MonoBehaviour
{
    [Header("Tốc độ")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 3.5f;

    [Tooltip("Khoảng cách coi như đã tới nơi, dừng lại")]
    [SerializeField] private float arriveThreshold = 0.1f;

    private Rigidbody2D rb;
    private Animator animator;
    private GuardDetection detection;

    private Vector2 currentMoveDir = Vector2.zero;
    private Vector2 lastFacingDirection = Vector2.down;
    private string currentAnimation;

    [Header("Va chạm tường")]
    [Tooltip("Tên Layer được coi là tường/vật cản. Guard chạm vào sẽ báo cho GuardAI qua sự kiện OnHitObstacle")]
    [SerializeField] private string obstacleLayerName = "Obstacle";

    [Tooltip("Bật: Guard đổi hướng khi chạm mọi collider rắn (Props, Gate, Button, Computer...), chỉ bỏ qua Player và Trigger")]
    [SerializeField] private bool reactToAllSolidObstacles = true;

    [Tooltip("Tên Layer của Player để không nhầm Player là tường")]
    [SerializeField] private string playerLayerName = "Player";

    /// <summary>Được gọi khi Guard va chạm vật lý với tường/vật cản (dùng cho GuardAI xử lý đổi hướng).</summary>
    public event Action OnHitObstacle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        detection = GetComponent<GuardDetection>();

        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }

    /// <summary>
    /// Di chuyển Guard tới "targetPosition" với tốc độ patrol (dùng khi Tuần tra / Quay lại tuần tra).
    /// Trả về true khi Guard đã tới nơi (trong phạm vi arriveThreshold).
    /// </summary>
    public bool MoveTowardsPatrol(Vector2 targetPosition)
    {
        return MoveTowards(targetPosition, patrolSpeed);
    }

    /// <summary>
    /// Di chuyển Guard tới "targetPosition" với tốc độ truy đuổi (dùng khi Chase / Search).
    /// Trả về true khi Guard đã tới nơi (trong phạm vi arriveThreshold).
    /// </summary>
    public bool MoveTowardsChase(Vector2 targetPosition)
    {
        return MoveTowards(targetPosition, chaseSpeed);
    }

    private bool MoveTowards(Vector2 targetPosition, float speed)
    {
        Vector2 toTarget = targetPosition - rb.position;
        float distance = toTarget.magnitude;

        if (distance <= arriveThreshold)
        {
            Stop();
            return true;
        }

        currentMoveDir = toTarget.normalized;
        rb.linearVelocity = currentMoveDir * speed;

        lastFacingDirection = currentMoveDir;
        if (detection != null) detection.FacingDirection = lastFacingDirection;

        UpdateAnimation(isMoving: true);
        return false;
    }

    /// <summary>Dừng hẳn Guard lại (vẫn giữ nguyên hướng mặt hiện tại để đứng gác / quan sát).</summary>
    public void Stop()
    {
        currentMoveDir = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        UpdateAnimation(isMoving: false);
    }

    /// <summary>Cho Guard xoay mặt theo một hướng cụ thể mà không di chuyển (dùng khi Searching, nhìn quanh).</summary>
    public void FaceDirection(Vector2 direction)
    {
        if (direction == Vector2.zero) return;
        lastFacingDirection = direction.normalized;
        if (detection != null) detection.FacingDirection = lastFacingDirection;
        UpdateAnimation(isMoving: false);
    }

    // --- Phần animation 8 hướng, cùng cách đặt tên với PlayerMovement.cs ---

    private string GetDirectionName(Vector2 direction)
    {
        int x = Mathf.RoundToInt(direction.x);
        int y = Mathf.RoundToInt(direction.y);

        if (x == 0 && y < 0) return "South";
        if (x == 0 && y > 0) return "North";
        if (x > 0 && y == 0) return "East";
        if (x < 0 && y == 0) return "West";
        if (x > 0 && y > 0) return "NorthEast";
        if (x < 0 && y > 0) return "NorthWest";
        if (x > 0 && y < 0) return "SouthEast";
        if (x < 0 && y < 0) return "SouthWest";

        return "South";
    }

    private void UpdateAnimation(bool isMoving)
    {
        Vector2 direction = isMoving ? currentMoveDir : lastFacingDirection;
        string directionName = GetDirectionName(direction);

        string animationName = isMoving
            ? "Guard_Walk_" + directionName
            : "Guard_Idle_" + directionName;

        if (currentAnimation != animationName)
        {
            animator.Play(animationName);
            currentAnimation = animationName;
        }
    }

    // --- Phát hiện va chạm tường để báo cho GuardAI đổi hướng ---

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckObstacleHit(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        CheckObstacleHit(collision);
    }

    private void CheckObstacleHit(Collision2D collision)
    {
        if (collision.collider == null || collision.collider.isTrigger)
            return;

        if (reactToAllSolidObstacles)
        {
            int playerLayer = LayerMask.NameToLayer(playerLayerName);
            if ((playerLayer != -1 && collision.gameObject.layer == playerLayer)
                || collision.collider.GetComponent<PlayerMovement>() != null)
                return;
        }
        else
        {
            int obstacleLayer = LayerMask.NameToLayer(obstacleLayerName);
            if (obstacleLayer == -1 || collision.gameObject.layer != obstacleLayer)
                return;
        }

        if (collision.contactCount > 0)
        {
            Vector2 awayDirection = collision.GetContact(0).normal;

            if (currentMoveDir != Vector2.zero && Vector2.Dot(awayDirection, currentMoveDir) > 0f)
                awayDirection = -awayDirection;

            currentMoveDir = Vector2.zero;
            rb.linearVelocity = Vector2.zero;

            FaceDirection(awayDirection);
        }

        OnHitObstacle?.Invoke();
    }
}