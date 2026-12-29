using System.Collections;
using UnityEngine;

/// <summary>
/// Chịu trách nhiệm bắn tia Laze của Guard khi phát hiện Player:
/// - Giai đoạn 1 (chargeTime): Chiếu tia ngắm cảnh báo mảnh (màu vàng) về phía Player -> Player có thể né.
/// - Giai đoạn 2 (beamDuration): Bắn tia Laze đậm (màu đỏ), dừng lại khi chạm tường (obstacleMask),
///   gây sát thương qua IDamageable nếu trúng Player (playerMask).
/// - Tự tạo LineRenderer nếu chưa gắn sẵn trong Inspector.
/// </summary>
public class GuardLaser : MonoBehaviour
{
    [Header("Tia Laze")]
    [Tooltip("Vị trí xuất phát của tia laze. Để trống sẽ bắn từ tâm Guard")]
    [SerializeField] private Transform muzzle;

    [Tooltip("Tầm xa tối đa của tia laze")]
    [SerializeField] private float maxLaserDistance = 12f;

    [Tooltip("Sát thương gây ra khi tia laze bắn trúng Player")]
    [SerializeField] private int laserDamage = 1;

    [Header("Thời gian & Nhịp bắn")]
    [Tooltip("Thời gian chiếu tia ngắm cảnh báo trước khi nổ tia laze thật (giúp Player kịp né)")]
    [SerializeField] private float chargeTime = 0.55f;

    [Tooltip("Thời gian tia laze thật tồn tại trên màn hình")]
    [SerializeField] private float beamDuration = 0.2f;

    [Tooltip("Thời gian hồi giữa 2 lần bắn laze (giây)")]
    [SerializeField] private float fireCooldown = 1.8f;

    [Header("Hiển thị tia Laze")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private float warningWidth = 0.04f;
    [SerializeField] private float beamWidth = 0.16f;
    [SerializeField] private Color warningColor = new Color(1f, 0.85f, 0.15f, 0.75f);
    [SerializeField] private Color beamColor = new Color(1f, 0.12f, 0.12f, 1f);
    [SerializeField] private int sortingOrder = 5;

    [Header("Va chạm")]
    [Tooltip("Layer vật cản (tường) làm tia laze dừng lại")]
    [SerializeField] private LayerMask obstacleMask;

    [Tooltip("Layer của Player")]
    [SerializeField] private LayerMask playerMask;

    [Header("Âm thanh")]
    [Tooltip("Âm thanh bắn tia laze (để trống sẽ dùng Guard Laser Clip trên AudioManager)")]
    [SerializeField] private AudioClip laserFireClip;

    private float lastShotTime = -999f;
    private Coroutine laserCoroutine;
    private Material runtimeLineMaterial;

    public bool IsFiring => laserCoroutine != null;
    public bool IsOnCooldown => Time.time - lastShotTime < fireCooldown;

    private void Awake()
    {
        EnsureLineRenderer();
        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    private void EnsureLineRenderer()
    {
        if (lineRenderer != null) return;

        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.numCapVertices = 4;
        lineRenderer.sortingOrder = sortingOrder;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            runtimeLineMaterial = new Material(shader);
            lineRenderer.material = runtimeLineMaterial;
        }
    }

    private void OnDestroy()
    {
        if (runtimeLineMaterial != null)
        {
            Destroy(runtimeLineMaterial);
            runtimeLineMaterial = null;
        }
    }

    /// <summary>
    /// Bắt đầu nạp và bắn tia laze về phía targetPosition.
    /// Trả về true nếu bắt đầu bắn, false nếu đang bắn hoặc đang hồi chiêu.
    /// </summary>
    public bool TryFireLaser(Vector2 targetPosition)
    {
        if (IsFiring || IsOnCooldown)
        {
            return false;
        }

        Vector2 origin = muzzle != null ? (Vector2)muzzle.position : (Vector2)transform.position;
        Vector2 direction = (targetPosition - origin).normalized;
        if (direction == Vector2.zero) direction = Vector2.down;

        lastShotTime = Time.time;
        laserCoroutine = StartCoroutine(LaserRoutine(direction));
        return true;
    }

    /// <summary>Hủy tia laze ngay lập tức (vd: khi Guard mất dấu Player).</summary>
    public void CancelLaser()
    {
        if (laserCoroutine != null)
        {
            StopCoroutine(laserCoroutine);
            laserCoroutine = null;
        }

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    private IEnumerator LaserRoutine(Vector2 lockedDirection)
    {
        EnsureLineRenderer();

        // 1. Giai đoạn ngắm cảnh báo (Player nhìn thấy tia vàng để né)
        lineRenderer.enabled = true;
        SetLineVisual(warningWidth, warningColor);

        float elapsed = 0f;
        while (elapsed < chargeTime)
        {
            UpdateBeamEndpoints(lockedDirection, out _, out _);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // 2. Giai đoạn bắn tia laze thật (kiểm tra trúng xuyên suốt beamDuration, mỗi tia chỉ gây sát thương 1 lần)
        SetLineVisual(beamWidth, beamColor);
        PlayLaserSound();

        bool hasDamagedPlayer = false;
        float beamElapsed = 0f;
        do
        {
            if (Time.timeScale > 0f)
            {
                UpdateBeamEndpoints(lockedDirection, out Vector2 origin, out float beamLength);

                if (!hasDamagedPlayer && CheckPlayerHit(origin, lockedDirection, beamLength))
                {
                    hasDamagedPlayer = true;
                }

                beamElapsed += Time.deltaTime;
            }

            yield return null;
        }
        while (beamElapsed < beamDuration);

        lineRenderer.enabled = false;
        laserCoroutine = null;
    }

    private void PlayLaserSound()
    {
        if (AudioManager.Instance == null) return;

        if (laserFireClip != null)
            AudioManager.Instance.PlaySFX(laserFireClip);
        else
            AudioManager.Instance.PlayGuardLaser();
    }

    private void SetLineVisual(float width, Color color)
    {
        lineRenderer.startWidth = width;
        lineRenderer.endWidth = width;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
    }

    private void UpdateBeamEndpoints(Vector2 direction, out Vector2 origin, out float beamLength)
    {
        origin = muzzle != null ? (Vector2)muzzle.position : (Vector2)transform.position;

        RaycastHit2D wallHit = Physics2D.Raycast(origin, direction, maxLaserDistance, obstacleMask);
        beamLength = wallHit.collider != null ? wallHit.distance : maxLaserDistance;
        Vector2 endPoint = origin + direction * beamLength;

        lineRenderer.SetPosition(0, origin);
        lineRenderer.SetPosition(1, endPoint);
    }

    private bool CheckPlayerHit(Vector2 origin, Vector2 direction, float beamLength)
    {
        float castRadius = Mathf.Max(0.05f, beamWidth * 0.45f);
        RaycastHit2D playerHit = Physics2D.CircleCast(origin, castRadius, direction, beamLength, playerMask);
        if (playerHit.collider == null) return false;

        IDamageable damageable = playerHit.collider.GetComponent<IDamageable>();
        if (damageable == null) return false;

        damageable.TakeDamage(laserDamage);
        return true;
    }
}
