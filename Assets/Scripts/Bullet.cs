using UnityEngine;

/// <summary>
/// Viên đạn do Guard bắn ra: bay thẳng theo 1 hướng cố định, gây sát thương khi
/// chạm Player, và tự huỷ khi chạm vật cản (tường) hoặc hết thời gian sống.
///
/// Gắn script này + Rigidbody2D (Body Type = Kinematic) + Collider2D (Is Trigger = true)
/// lên prefab viên đạn.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [Header("Va chạm")]
    [Tooltip("Layer được coi là vật cản (tường...) - đạn chạm vào sẽ tự huỷ mà không gây sát thương")]
    [SerializeField] private LayerMask obstacleMask;

    [Tooltip("Layer của Player - đạn chạm vào sẽ gây sát thương rồi tự huỷ")]
    [SerializeField] private LayerMask playerMask;

    [Header("Thời gian sống")]
    [Tooltip("Tự huỷ sau từng này giây nếu không trúng gì, tránh đạn bay mãi ra ngoài map")]
    [SerializeField] private float lifeTime = 4f;

    private Rigidbody2D rb;
    private int damage;
    private GameObject shooter; // Guard đã bắn ra viên đạn này, dùng để không tự va vào chính nó

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>Gọi ngay sau khi Instantiate để thiết lập hướng bay, tốc độ và sát thương.</summary>
    public void Fire(Vector2 direction, float speed, int damageAmount, GameObject shooterObject)
    {
        damage = damageAmount;
        shooter = shooterObject;

        // Xoay viên đạn theo hướng bay (phòng khi sprite đạn có hình dạng định hướng, ví dụ hình mũi tên)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        rb.linearVelocity = direction * speed;

        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (shooter != null && other.gameObject == shooter) return; // không tự va vào Guard đã bắn ra nó

        if (IsInLayerMask(other.gameObject.layer, playerMask))
        {
            IDamageable damageable = other.GetComponent<IDamageable>();
            damageable?.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (IsInLayerMask(other.gameObject.layer, obstacleMask))
        {
            Destroy(gameObject);
        }
    }

    private static bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }
}

/// <summary>
/// Interface để Bullet gây sát thương mà không cần biết trước Player dùng hệ thống máu gì.
/// Gắn interface này vào script máu của Player (vd: PlayerHealth : MonoBehaviour, IDamageable).
/// </summary>
public interface IDamageable
{
    void TakeDamage(int amount);
}
