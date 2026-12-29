using System.Collections.Generic;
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
        Investigating,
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

    [Header("Phản ứng báo động (Camera an ninh)")]
    [Tooltip("Bật: Guard nghe thấy báo động từ Camera trong phạm vi sẽ chạy thẳng tới vị trí người chơi")]
    [SerializeField] private bool respondToAlarm = true;

    [Tooltip("Phạm vi tối đa Guard nghe thấy báo động từ Camera để chạy tới")]
    [SerializeField] private float alarmHearRadius = 14f;

    [Tooltip("Thời gian tối đa Guard chạy tới điểm báo động trước khi quay lại tuần tra")]
    [SerializeField] private float investigateTimeout = 10f;

    [Tooltip("Nếu Guard kẹt tường khi đang chạy tới báo động quá số giây này sẽ thử tìm đường lại hoặc quay về tuần tra")]
    [SerializeField] private float investigateStuckTime = 1.4f;

    [Header("Tìm đường tránh vật cản (A* 2D)")]
    [Tooltip("Kích thước mỗi ô lưới tìm đường (0.5 = nửa tile, đi lách qua cửa hẹp và góc tường rất mượt)")]
    [SerializeField] private float pathCellSize = 0.5f;

    [Tooltip("Bán kính va chạm dùng khi tìm đường tránh tường/Props")]
    [SerializeField] private float pathAgentRadius = 0.24f;

    [Tooltip("Khoảng cách coi như đã đi qua một điểm trung gian trên đường đi")]
    [SerializeField] private float waypointReachDistance = 0.22f;

    [Tooltip("Thời gian tối thiểu giữa 2 lần tính lại đường đi khi mục tiêu liên tục di chuyển")]
    [SerializeField] private float repathInterval = 0.45f;

    private GuardMovement movement;
    private GuardPatrol patrol;
    private GuardDetection detection;
    private GuardShooter shooter;
    private GuardLaser laser;

    private GuardState currentState = GuardState.Patrol;
    private Transform playerTransform;
    private float lastObstacleReactionTime = -999f;

    private Vector2 investigateTarget;
    private float investigateTimer;
    private float investigateStuckTimer;
    private Vector2 investigateLastPos;
    private readonly List<Vector2> investigatePath = new List<Vector2>(32);
    private int investigatePathIndex;
    private float lastRepathTime = -999f;
    private bool retriedPathOnStuck;

    public bool CanRespondToAlarm => respondToAlarm;
    public bool IsChasing => currentState == GuardState.Chasing;
    public bool IsInvestigating => currentState == GuardState.Investigating;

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
        AlarmSystem.OnAnyAlarmTriggered += HandleAlarmTriggered;
    }

    private void OnDisable()
    {
        movement.OnHitObstacle -= HandleHitObstacle;
        AlarmSystem.OnAnyAlarmTriggered -= HandleAlarmTriggered;
    }

    /// <summary>Khi nhận báo động toàn cục (không giới hạn Alert Area), Guard trong alarmHearRadius sẽ chạy tới.</summary>
    private void HandleAlarmTriggered(Vector2 alarmPosition)
    {
        if (!respondToAlarm || !enabled) return;
        if (currentState == GuardState.Chasing) return;

        float dist = Vector2.Distance(transform.position, alarmPosition);
        if (dist > alarmHearRadius) return;

        RespondToAlarm(alarmPosition);
    }

    /// <summary>Điều động Guard này chạy tới vị trí báo động (có tìm đường A* tránh tường & vật cản). Trả về true nếu tìm được đường.</summary>
    public bool RespondToAlarm(Vector2 alarmPosition)
    {
        if (!respondToAlarm || !enabled) return false;
        if (currentState == GuardState.Chasing) return false;

        bool wasInvestigating = currentState == GuardState.Investigating;
        bool targetMovedEnough = ((alarmPosition - investigateTarget).sqrMagnitude >= 0.36f);
        bool canRepathNow = Time.time - lastRepathTime >= repathInterval;

        if (!wasInvestigating)
        {
            if (!TryComputeInvestigatePath(alarmPosition))
            {
                // Không có đường thông tới điểm báo động (vd: bị chặn kín bởi cổng Laser chưa mở)
                return false;
            }

            investigateTarget = alarmPosition;
            currentState = GuardState.Investigating;
            investigateTimer = 0f;
            investigateStuckTimer = 0f;
            investigateLastPos = transform.position;
            retriedPathOnStuck = false;
            return true;
        }

        // Đang truy tìm rồi -> chỉ tính lại đường nếu mục tiêu dịch chuyển đủ xa và qua repathInterval
        investigateTarget = alarmPosition;
        investigateTimer = 0f;
        if (targetMovedEnough && canRepathNow)
        {
            TryComputeInvestigatePath(alarmPosition);
        }

        return true;
    }

    private bool TryComputeInvestigatePath(Vector2 target)
    {
        lastRepathTime = Time.time;
        bool found = GridPathfinder2D.FindPath(
            transform.position,
            target,
            gameObject,
            investigatePath,
            pathCellSize,
            pathAgentRadius
        );

        investigatePathIndex = 0;
        return found && investigatePath.Count > 0;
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
        else if (currentState == GuardState.Investigating)
        {
            UpdateInvestigating();
        }
        else
        {
            patrol.TickPatrol(movement);
        }
    }

    private void UpdateInvestigating()
    {
        investigateTimer += Time.fixedDeltaTime;
        if (investigateTimer >= investigateTimeout)
        {
            EndInvestigating();
            return;
        }

        if (investigatePath.Count == 0 || investigatePathIndex >= investigatePath.Count)
        {
            if (!TryComputeInvestigatePath(investigateTarget))
            {
                EndInvestigating();
                return;
            }
        }

        // Bỏ qua các waypoint trung gian đã đến sát để Guard rẽ góc mượt
        while (investigatePathIndex < investigatePath.Count - 1 &&
               Vector2.Distance(transform.position, investigatePath[investigatePathIndex]) <= waypointReachDistance)
        {
            investigatePathIndex++;
        }

        Vector2 currentWaypoint = investigatePath[investigatePathIndex];
        bool isFinalWaypoint = investigatePathIndex == investigatePath.Count - 1;
        bool arrived = movement.MoveTowardsChase(currentWaypoint);

        if (arrived)
        {
            if (isFinalWaypoint)
            {
                EndInvestigating();
                return;
            }

            investigatePathIndex++;
            retriedPathOnStuck = false;
        }

        // Chống kẹt: nếu hầu như không di chuyển trong investigateStuckTime -> thử tìm đường lại 1 lần, nếu vẫn kẹt thì về Patrol
        investigateStuckTimer += Time.fixedDeltaTime;
        if (investigateStuckTimer >= investigateStuckTime)
        {
            float moved = Vector2.Distance(transform.position, investigateLastPos);
            if (moved < 0.12f)
            {
                if (!retriedPathOnStuck && TryComputeInvestigatePath(investigateTarget))
                {
                    retriedPathOnStuck = true;
                }
                else
                {
                    EndInvestigating();
                    return;
                }
            }
            else
            {
                retriedPathOnStuck = false;
            }

            investigateLastPos = transform.position;
            investigateStuckTimer = 0f;
        }
    }

    private void EndInvestigating()
    {
        currentState = GuardState.Patrol;
        investigatePath.Clear();
        investigatePathIndex = 0;
        retriedPathOnStuck = false;
        patrol.ResetWait();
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

        AlarmSystem.Instance?.ClearAlarm();
        SecurityCamera.FreezeAllCameras();
    }

    private void OnDrawGizmosSelected()
    {
        if (currentState != GuardState.Investigating || investigatePath.Count == 0) return;

        Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
        Vector3 prev = transform.position;
        for (int i = investigatePathIndex; i < investigatePath.Count; i++)
        {
            Vector3 next = investigatePath[i];
            Gizmos.DrawLine(prev, next);
            Gizmos.DrawWireSphere(next, 0.1f);
            prev = next;
        }
    }
}
