using UnityEngine;

/// <summary>
/// Chịu trách nhiệm bắn đạn của Guard khi phát hiện Player.
///
/// Mỗi lần bắn chỉ tạo 1 viên đạn bay thẳng về phía Player với tốc độ vừa phải
/// và nhịp bắn có cooldown để Player có thể quan sát và né được.
/// </summary>
public class GuardShooter : MonoBehaviour
{
    [Header("Đạn")]
    [Tooltip("Prefab viên đạn (phải có script Bullet gắn sẵn)")]
    [SerializeField] private Bullet bulletPrefab;

    [Tooltip("Vị trí xuất phát của đạn. Để trống sẽ bắn từ chính vị trí Guard")]
    [SerializeField] private Transform muzzle;

    [Tooltip("Tốc độ bay của đạn - để vừa phải (nhỏ hơn hoặc ngang tốc độ Player) để dễ né")]
    [SerializeField] private float bulletSpeed = 4.5f;

    [Tooltip("Sát thương mỗi viên đạn gây ra cho Player")]
    [SerializeField] private int bulletDamage = 1;

    [Header("Nhịp bắn")]
    [Tooltip("Số giây tối thiểu giữa 2 phát bắn liên tiếp")]
    [SerializeField] private float fireCooldown = 1.5f;

    [Header("Âm thanh")]
    [Tooltip("Âm thanh bắn đạn (để trống sẽ dùng Guard Shoot Clip trên AudioManager)")]
    [SerializeField] private AudioClip shootClip;

    private float lastShotTime = -999f;

    public bool IsOnCooldown => Time.time - lastShotTime < fireCooldown;

    /// <summary>
    /// Thử bắn 1 viên đạn về phía targetPosition. Trả về true nếu đã bắn,
    /// false nếu đang trong thời gian hồi chiêu hoặc chưa gán Bullet Prefab.
    /// </summary>
    public bool TryShoot(Vector2 targetPosition)
    {
        if (IsOnCooldown || bulletPrefab == null)
        {
            return false;
        }

        lastShotTime = Time.time;

        Vector2 spawnPosition = muzzle != null ? (Vector2)muzzle.position : (Vector2)transform.position;
        Vector2 direction = (targetPosition - spawnPosition).normalized;
        if (direction == Vector2.zero) direction = Vector2.down;

        Bullet bullet = Instantiate(bulletPrefab, spawnPosition, Quaternion.identity);
        bullet.Fire(direction, bulletSpeed, bulletDamage, gameObject);

        if (AudioManager.Instance != null)
        {
            if (shootClip != null)
                AudioManager.Instance.PlaySFX(shootClip);
            else
                AudioManager.Instance.PlayGuardShoot();
        }

        return true;
    }
}
