using UnityEngine;

/// <summary>
/// Camera an ninh quét trong cung 90 độ với 5 sprite theo 5 hướng:
/// - Tự vẽ vùng nhìn VisionCone 2D cắt theo tường (obstacleMask).
/// - Khi phát hiện Player: chuyển sang bộ sprite đèn đỏ (alertSprites), giữ hướng theo dõi
///   và kích hoạt AlarmSystem để các Guard trong phạm vi chạy tới.
/// - Player có thể tới gần bấm [E] (IInteractable) để vô hiệu hóa camera trong một khoảng thời gian.
/// </summary>
[RequireComponent(typeof(CameraDetection))]
public class SecurityCamera : MonoBehaviour, IInteractable
{
    [Header("Hướng quét (75 độ)")]
    [Tooltip("Hướng trung tâm Camera nhìn vào (mặc định hướng xuống dưới: Vector2.down)")]
    [SerializeField] private Vector2 baseDirection = Vector2.down;

    [Tooltip("Tổng góc quét qua lại quanh hướng gốc (độ). 75 = quét từ -37.5° tới +37.5°")]
    [Range(0f, 180f)]
    [SerializeField] private float sweepAngle = 75f;

    [Tooltip("Tốc độ quét (độ/giây)")]
    [SerializeField] private float sweepSpeed = 30f;

    [Tooltip("Thời gian dừng lại ở mỗi đầu góc quét trước khi đảo chiều (giây)")]
    [SerializeField] private float waitTimeAtEnds = 0.8f;

    [Header("5 Sprite theo 5 hướng (từ Trái -45° -> Giữa 0° -> Phải +45°)")]
    [SerializeField] private SpriteRenderer cameraSpriteRenderer;
    [SerializeField] private Sprite[] normalSprites;
    [SerializeField] private Sprite[] alertSprites;

    [Header("Vô hiệu hóa Camera")]
    [Tooltip("Thời gian camera bị vô hiệu hóa khi Player tắt (giây)")]
    [SerializeField] private float disableDuration = 10f;
    [SerializeField] private Color disabledColor = new Color(0.45f, 0.48f, 0.52f, 0.72f);

    [Header("Khi phát hiện Player")]
    [Tooltip("Camera giữ trạng thái cảnh báo bao lâu sau khi mất dấu Player")]
    [SerializeField] private float alertFreezeDuration = 2.5f;

    [Header("Vùng báo động (Alert Area - giống Patrol Area của Guard)")]
    [Tooltip("Bật: lấy vị trí đặt Camera làm tâm vùng gọi Guard. Tắt: dùng Alert Area Center bên dưới.")]
    [SerializeField] private bool useCameraPositionAsAlertCenter = true;

    [Tooltip("Tâm vùng báo động cố định (chỉ dùng khi tắt Use Camera Position As Alert Center).")]
    [SerializeField] private Vector2 alertAreaCenter = Vector2.zero;

    [Tooltip("Kích thước (rộng, cao) vùng chữ nhật gọi Guard hỗ trợ khi Camera này phát hiện Player.")]
    [SerializeField] private Vector2 alertAreaSize = new Vector2(10f, 8f);

    [Tooltip("Số Guard tối đa trong vùng báo động sẽ chạy tới (ưu tiên gần nhất). Đặt 0 = gọi toàn bộ Guard trong vùng.")]
    [Min(0)]
    [SerializeField] private int maxGuardsToAlert = 2;

    [SerializeField] private bool drawAlertAreaGizmo = true;

    [Header("Vùng nhìn Vision Cone (tự vẽ 2D cắt theo tường)")]
    [SerializeField] private bool showVisionCone = true;
    [Range(8, 120)]
    [SerializeField] private int coneSegments = 48;
    [SerializeField] private Color normalConeColor = new Color(1f, 0.88f, 0.2f, 0.22f);
    [SerializeField] private Color alertConeColor = new Color(1f, 0.12f, 0.12f, 0.34f);
    [SerializeField] private int coneSortingOrder = 1;
    [SerializeField] private Vector2 coneOriginOffset = Vector2.zero;

    [Header("Hiển thị bổ sung (tùy chọn)")]
    [SerializeField] private SpriteRenderer coneRenderer;

    private CameraDetection detection;
    private Color originalSpriteColor = Color.white;

    private float currentOffsetAngle;
    private int sweepDirection = 1;
    private float endWaitTimer;

    private bool isAlerted;
    private float alertTimer;

    private bool isDisabled;
    private float disableTimer;
    private bool isFrozen;

    // Runtime VisionCone Mesh
    private GameObject visionConeObject;
    private MeshFilter coneMeshFilter;
    private MeshRenderer coneMeshRenderer;
    private Mesh coneMesh;
    private Material coneMaterial;
    private Vector3[] coneVertices;
    private int[] coneTriangles;

    private Vector2 resolvedAlertCenter;
    private bool hasResolvedAlertCenter;

    public bool IsDisabled => isDisabled;
    public bool IsAlerted => isAlerted;
    public float RemainingDisableTime => isDisabled ? Mathf.Max(0f, disableTimer) : 0f;

    private void Awake()
    {
        detection = GetComponent<CameraDetection>();
        resolvedAlertCenter = useCameraPositionAsAlertCenter ? (Vector2)transform.position : alertAreaCenter;
        hasResolvedAlertCenter = true;

        if (cameraSpriteRenderer == null)
        {
            cameraSpriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (cameraSpriteRenderer != null)
        {
            originalSpriteColor = cameraSpriteRenderer.color;
        }

        if (baseDirection.sqrMagnitude < 0.0001f)
        {
            baseDirection = Vector2.down;
        }
        baseDirection.Normalize();

        currentOffsetAngle = 0f;
        detection.MountDirection = baseDirection;
        detection.FacingDirection = baseDirection;

        if (showVisionCone)
        {
            EnsureVisionCone();
        }

        UpdateCameraVisual();
        UpdateVisionConeMesh();
    }

    private void OnDestroy()
    {
        if (coneMesh != null)
        {
            Destroy(coneMesh);
            coneMesh = null;
        }

        if (coneMaterial != null)
        {
            Destroy(coneMaterial);
            coneMaterial = null;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f || isFrozen) return;

        if (isDisabled)
        {
            disableTimer -= Time.deltaTime;
            if (disableTimer <= 0f)
            {
                ReactivateCamera();
            }
            return;
        }

        if (isAlerted)
        {
            HandleAlertFreeze();
        }
        else
        {
            Sweep();
        }

        if (detection.CanSeePlayer(out Transform player))
        {
            OnPlayerSpotted(player);
        }

        UpdateCameraVisual();
        UpdateVisionConeMesh();
    }

    /// <summary>Player bấm [E] gần camera -> vô hiệu hóa camera trong disableDuration giây.</summary>
    public void Interact()
    {
        if (isDisabled || isFrozen) return;

        DisableCamera(disableDuration);
        AudioManager.Instance?.PlayInteract();
    }

    public void DisableCamera(float duration)
    {
        bool wasAlerted = isAlerted;

        isDisabled = true;
        disableTimer = Mathf.Max(0.5f, duration);
        isAlerted = false;
        alertTimer = 0f;

        if (cameraSpriteRenderer != null)
        {
            cameraSpriteRenderer.color = disabledColor;
        }

        SetConeVisible(false);
        UpdateCameraVisual();

        if (wasAlerted)
        {
            ClearAlarmIfNoOtherCameraAlerted();
        }

        Debug.Log($"[SecurityCamera] {gameObject.name} disabled for {disableTimer:F1}s");
    }

    public void ReactivateCamera()
    {
        isDisabled = false;
        disableTimer = 0f;
        isAlerted = false;
        alertTimer = 0f;

        if (cameraSpriteRenderer != null)
        {
            cameraSpriteRenderer.color = originalSpriteColor;
        }

        SetConeVisible(true);
        UpdateCameraVisual();
        UpdateVisionConeMesh();

        Debug.Log($"[SecurityCamera] {gameObject.name} reactivated.");
    }

    private void Sweep()
    {
        float halfAngle = sweepAngle * 0.5f;
        if (halfAngle <= 0.01f || sweepSpeed <= 0f)
        {
            currentOffsetAngle = 0f;
            detection.FacingDirection = baseDirection;
            return;
        }

        if (endWaitTimer > 0f)
        {
            endWaitTimer -= Time.deltaTime;
            return;
        }

        currentOffsetAngle += sweepDirection * sweepSpeed * Time.deltaTime;

        if (currentOffsetAngle >= halfAngle)
        {
            currentOffsetAngle = halfAngle;
            sweepDirection = -1;
            endWaitTimer = waitTimeAtEnds;
        }
        else if (currentOffsetAngle <= -halfAngle)
        {
            currentOffsetAngle = -halfAngle;
            sweepDirection = 1;
            endWaitTimer = waitTimeAtEnds;
        }

        detection.FacingDirection = RotateVector(baseDirection, currentOffsetAngle);
    }

    private void HandleAlertFreeze()
    {
        alertTimer += Time.deltaTime;
        if (alertTimer >= alertFreezeDuration)
        {
            isAlerted = false;
            alertTimer = 0f;
            SetConeColor(normalConeColor);
        }
    }

    private void OnPlayerSpotted(Transform player)
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        isAlerted = true;
        alertTimer = 0f;
        SetConeColor(alertConeColor);

        Vector2 origin = detection.GetDetectionOrigin();
        Vector2 dirToPlayer = ((Vector2)player.position - origin).normalized;
        if (dirToPlayer.sqrMagnitude > 0.0001f)
        {
            detection.FacingDirection = dirToPlayer;
            float signed = Vector2.SignedAngle(baseDirection, dirToPlayer);
            float halfAngle = Mathf.Max(1f, sweepAngle * 0.5f);
            currentOffsetAngle = Mathf.Clamp(signed, -halfAngle, halfAngle);
        }

        Vector2 areaCenter = hasResolvedAlertCenter
            ? resolvedAlertCenter
            : (useCameraPositionAsAlertCenter ? (Vector2)transform.position : alertAreaCenter);

        AlarmSystem.EnsureInstance().TriggerScopedAlarm(
            player.position,
            areaCenter,
            alertAreaSize,
            maxGuardsToAlert,
            alertFreezeDuration
        );
    }

    private void ClearAlarmIfNoOtherCameraAlerted()
    {
        if (AlarmSystem.Instance == null || !AlarmSystem.Instance.IsAlarmActive) return;

        SecurityCamera[] cameras = FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i] != this && cameras[i].IsAlerted)
            {
                return;
            }
        }

        AlarmSystem.Instance.ClearAlarm();
    }

    private void UpdateCameraVisual()
    {
        if (cameraSpriteRenderer == null) return;

        Sprite[] activeSet = (isAlerted && !isDisabled && alertSprites != null && alertSprites.Length > 0)
            ? alertSprites
            : normalSprites;

        if (activeSet == null || activeSet.Length == 0) return;

        int index = GetDirectionSpriteIndex(activeSet.Length);
        if (activeSet[index] != null)
        {
            cameraSpriteRenderer.sprite = activeSet[index];
        }
    }

    /// <summary>
    /// Ánh xạ góc lệch hiện tại trong [-sweepAngle/2, +sweepAngle/2] sang chỉ số sprite [0 .. count-1].
    /// Với 5 sprite và sweepAngle = 90°: -45° -> 0, -22.5° -> 1, 0° -> 2, +22.5° -> 3, +45° -> 4.
    /// </summary>
    private int GetDirectionSpriteIndex(int count)
    {
        if (count <= 1) return 0;

        float halfAngle = Mathf.Max(1f, sweepAngle * 0.5f);
        float t = Mathf.InverseLerp(-halfAngle, halfAngle, currentOffsetAngle);
        return Mathf.Clamp(Mathf.RoundToInt(t * (count - 1)), 0, count - 1);
    }

    private void EnsureVisionCone()
    {
        if (visionConeObject != null) return;

        visionConeObject = new GameObject("VisionCone");
        visionConeObject.transform.SetParent(transform, false);
        visionConeObject.transform.localPosition = Vector3.zero;
        visionConeObject.transform.localRotation = Quaternion.identity;
        visionConeObject.transform.localScale = Vector3.one;

        coneMeshFilter = visionConeObject.AddComponent<MeshFilter>();
        coneMeshRenderer = visionConeObject.AddComponent<MeshRenderer>();

        coneMesh = new Mesh { name = "CameraVisionConeMesh" };
        coneMesh.MarkDynamic();
        coneMeshFilter.sharedMesh = coneMesh;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            coneMaterial = new Material(shader);
            coneMaterial.color = normalConeColor;
            coneMeshRenderer.sharedMaterial = coneMaterial;
        }

        coneMeshRenderer.sortingOrder = coneSortingOrder;

        int seg = Mathf.Max(8, coneSegments);
        coneVertices = new Vector3[seg + 2];
        coneTriangles = new int[seg * 3];
        for (int i = 0; i < seg; i++)
        {
            int idx = i * 3;
            coneTriangles[idx] = 0;
            coneTriangles[idx + 1] = i + 2;
            coneTriangles[idx + 2] = i + 1;
        }
    }

    private void UpdateVisionConeMesh()
    {
        if (!showVisionCone || isDisabled) return;

        EnsureVisionCone();
        if (coneMesh == null || detection == null) return;

        int seg = coneVertices.Length - 2;
        float radius = detection.ViewRadius;
        float fov = detection.ViewAngle;
        LayerMask obstacleMask = detection.ObstacleMask;

        Vector2 originWorld = detection.GetDetectionOrigin(coneOriginOffset);
        Vector2 facing = detection.FacingDirection.sqrMagnitude > 0.0001f
            ? detection.FacingDirection.normalized
            : baseDirection;

        float baseAngleDeg = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        float startAngleDeg = baseAngleDeg - fov * 0.5f;
        float angleStep = fov / seg;

        coneVertices[0] = transform.InverseTransformPoint(originWorld);

        for (int i = 0; i <= seg; i++)
        {
            float rad = (startAngleDeg + angleStep * i) * Mathf.Deg2Rad;
            Vector2 rayDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            RaycastHit2D hit = Physics2D.Raycast(originWorld, rayDir, radius, obstacleMask);
            float dist = hit.collider != null ? hit.distance : radius;
            Vector2 worldPoint = originWorld + rayDir * dist;

            coneVertices[i + 1] = transform.InverseTransformPoint(worldPoint);
        }

        coneMesh.vertices = coneVertices;
        coneMesh.triangles = coneTriangles;
        coneMesh.RecalculateBounds();
    }

    private void SetConeVisible(bool visible)
    {
        if (visionConeObject != null)
        {
            visionConeObject.SetActive(visible && showVisionCone);
        }

        if (coneRenderer != null)
        {
            coneRenderer.enabled = visible;
        }
    }

    private void SetConeColor(Color color)
    {
        if (coneMaterial != null)
        {
            coneMaterial.color = color;
        }

        if (coneRenderer != null)
        {
            coneRenderer.color = color;
        }
    }

    private static Vector2 RotateVector(Vector2 vector, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);

        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos
        );
    }

    /// <summary>Đóng băng toàn bộ Camera khi Player chết hoặc đã hoàn thành màn chơi.</summary>
    public static void FreezeAllCameras()
    {
        SecurityCamera[] cameras = FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null)
            {
                cameras[i].isFrozen = true;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawAlertAreaGizmo) return;

        Vector2 center = Application.isPlaying && hasResolvedAlertCenter
            ? resolvedAlertCenter
            : (useCameraPositionAsAlertCenter ? (Vector2)transform.position : alertAreaCenter);

        Vector2 clampedSize = new Vector2(Mathf.Max(0.5f, alertAreaSize.x), Mathf.Max(0.5f, alertAreaSize.y));

        Gizmos.color = new Color(1f, 0.3f, 0.15f, 0.12f);
        Gizmos.DrawCube(center, new Vector3(clampedSize.x, clampedSize.y, 0f));

        Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.9f);
        Gizmos.DrawWireCube(center, new Vector3(clampedSize.x, clampedSize.y, 0f));
    }
}
