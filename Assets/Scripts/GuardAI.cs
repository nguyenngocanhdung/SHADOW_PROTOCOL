using UnityEngine;

/// <summary>
/// Điều phối hành vi giám sát của Guard gồm 2 trạng thái:
///   Patrol (tuần tra)  <-->  Chasing (phát hiện Player -> đuổi theo + tấn công)
///
/// Hỗ trợ 2 kiểu tấn công (Attack Type):
/// - Bullet: đuổi theo và bắn đạn (dùng GuardShooter).
/// - Laser: đuổi theo, chiếu tia ngắm cảnh báo rồi bắn tia laze (dùng GuardLaser).
/// </summary>
[RequireComponent(typeof(GuardMovement))]
[RequireComponent(typeof(GuardPatrol))]
[RequireComponent(typeof(GuardDetection))]
public class GuardAI : MonoBehaviour
{
    public enum GuardAttackType
    {
        Bullet,
        Laser
    }

    private enum GuardState
    {
        Patrol,
        Chasing
    }

    [Header("Kiểu tấn công")]
    [Tooltip("Bullet = bắn đạn (GuardShooter), Laser = bắn tia laze (GuardLaser)")]
    [SerializeField] private GuardAttackType attackType = GuardAttackType.Bullet;

    [Header("Tầm bắn")]
    [Tooltip("Khoảng cách tối đa Guard tấn công Player (nên <= View Radius của GuardDetection)")]
    [SerializeField] private float shootRange = 5f;

    [Tooltip("Khi Player ở gần hơn khoảng cách này, Guard đứng yên tại chỗ để ngắm bắn thay vì tiếp tục lao tới")]
    [SerializeField] private float stopToShootDistance = 1.5f;

    [Header("Va chạm tường")]
    [Tooltip("Thời gian tối thiểu giữa 2 lần xử lý va chạm, tránh bị gọi liên tục nhiều frame khi dính tường")]
    [SerializeField] private float obstacleReactionCooldown = 0.5f;

    private GuardMovement movement;
    private GuardPatrol patrol;
    private GuardDetection detection;
    private GuardShooter shooter;
    private GuardLaser laser;

    private GuardState currentState = GuardState.Patrol;
    private Transform playerTransform;
    private float lastObstacleReactionTime = -999f;

    private void Awake()
    {
        movement = GetComponent<GuardMovement>();
        patrol = GetComponent<GuardPatrol>();
        detection = GetComponent<GuardDetection>();
        shooter = GetComponent<GuardShooter>();
        laser = GetComponent<GuardLaser>();
    }

    private void OnEnable()
    {
        movement.OnHitObstacle += HandleHitObstacle;
    }

    private void OnDisable()
    {
        movement.OnHitObstacle -= HandleHitObstacle;
    }

    /// <summary>Guard đụng tường trong lúc Patrol -> báo GuardPatrol đổi hướng ngay.</summary>
    private void HandleHitObstacle()
    {
        if (Time.time - lastObstacleReactionTime < obstacleReactionCooldown) return;
        if (currentState != GuardState.Patrol) return;

        lastObstacleReactionTime = Time.time;
        patrol.HandleObstacleHit();
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f) return;

        bool canSeePlayer = detection.CanSeePlayer(out Transform seenPlayer);

        if (canSeePlayer)
        {
            playerTransform = seenPlayer;
            currentState = GuardState.Chasing;
        }
        else if (currentState == GuardState.Chasing)
        {
            // Mất dấu Player -> hủy truy đuổi, ngừng bắn và quay lại tuần tra ngay lập tức
            currentState = GuardState.Patrol;
            playerTransform = null;
            laser?.CancelLaser();
            patrol.ResetWait();
        }

        if (currentState == GuardState.Chasing)
        {
            UpdateChasing();
        }
        else
        {
            patrol.TickPatrol(movement);
        }
    }

    private void UpdateChasing()
    {
        if (playerTransform == null) return;

        if (attackType == GuardAttackType.Laser && laser != null)
        {
            UpdateLaserChasing();
            return;
        }

        UpdateBulletChasing();
    }

    private void UpdateBulletChasing()
    {
        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer <= stopToShootDistance)
        {
            movement.Stop();
            movement.FaceDirection(((Vector2)playerTransform.position - (Vector2)transform.position).normalized);
        }
        else
        {
            movement.MoveTowardsChase(playerTransform.position);
        }

        if (distanceToPlayer <= shootRange && shooter != null)
        {
            shooter.TryShoot(playerTransform.position);
        }
    }

    private void UpdateLaserChasing()
    {
        // Đang nạp/bắn tia laze thì đứng yên giữ hướng để Player có cơ hội né
        if (laser.IsFiring)
        {
            movement.Stop();
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        Vector2 dirToPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;

        if (distanceToPlayer <= shootRange)
        {
            movement.Stop();
            movement.FaceDirection(dirToPlayer);
            laser.TryFireLaser(playerTransform.position);
        }
        else
        {
            movement.MoveTowardsChase(playerTransform.position);
        }
    }

    /// <summary>
    /// Dừng và vô hiệu hóa toàn bộ Guard + xóa đạn đang bay (dùng khi Player chết hoặc đã thắng màn).
    /// </summary>
    public static void FreezeAllGuards()
    {
        GuardAI[] guards = FindObjectsByType<GuardAI>(FindObjectsSortMode.None);
        for (int i = 0; i < guards.Length; i++)
        {
            GuardAI guard = guards[i];
            if (guard == null) continue;

            guard.laser?.CancelLaser();
            guard.movement?.Stop();
            guard.enabled = false;
        }

        Bullet[] bullets = FindObjectsByType<Bullet>(FindObjectsSortMode.None);
        for (int i = 0; i < bullets.Length; i++)
        {
            if (bullets[i] != null)
            {
                Destroy(bullets[i].gameObject);
            }
        }
    }
}
