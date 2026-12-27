
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class CameraDetection : MonoBehaviour
{
    [Header("Auto Reactivation")]
    public bool autoReactivate = true;
    public float reactivationDelay = 10f;

    private Coroutine reactivationCoroutine;

    [Header("Alarm System")]
    public AlarmSystem alarmSystem;

    [Header("Vision Settings")]
    [Range(1f, 180f)]
    public float viewAngle = 90f;

    public float viewDistance = 5f;
    [Range(3, 360)]
    public int segments = 180;

    [Header("Obstacle Settings")]
    [Tooltip("Chỉ chọn Layer vật cản, KHÔNG chọn Player")]
    public LayerMask obstacleLayer;

    [Tooltip("Chọn Player và Obstacle để giới hạn vùng chiếu")]
    public LayerMask visionBlockerLayer;

    public float wallOffset = 0.03f;

    [Header("Player Light Blocking")]
    [Range(0f, 0.5f)]
    public float playerLightPenetration = 0.15f;

    [Header("Vision Colors")]
    public Color visionColor =
        new Color(1f, 0.85f, 0f, 0.13f);

    public Color alertVisionColor =
        new Color(1f, 0.05f, 0.05f, 0.20f);

    [Header("Camera Light")]
    public SpriteRenderer cameraLight;
    public Color normalLightColor = Color.white;
    public Color alertLightColor = Color.red;

    [Header("Light Flash Settings")]
    public bool enableLightFlash = true;
    public float flashSpeed = 3f;

    [Range(0f, 1f)]
    public float minFlashIntensity = 0.2f;

    [Header("Vision Cone Object")]
    public GameObject visionCone;

    [Header("Camera Status")]
    public bool isDisabled = false;

    private Mesh visionMesh;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Material visionMaterial;

    private bool playerDetected = false;

    public Transform DetectedPlayer { get; private set; }

    // =========================================
    // CAMERA DIRECTION
    // Lấy hướng trực tiếp từ Transform camera.
    // CameraPatrol xoay Transform thì hướng này
    // tự động thay đổi theo.
    // =========================================

    public Vector2 FacingDirection
    {
        get
        {
            return transform.up;
        }

        set
        {
            if (value.sqrMagnitude > 0.0001f)
            {
                float angle =
                    Mathf.Atan2(value.y, value.x) *
                    Mathf.Rad2Deg - 90f;

                transform.rotation =
                    Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private bool playerAlreadyReported = false;

    // =========================================
    // START
    // =========================================

    void Start()
    {
        if (visionCone == null)
        {
            Debug.LogError(
                "CameraDetection: Chua gan VisionCone!",
                this
            );

            enabled = false;
            return;
        }

        meshFilter = visionCone.GetComponent<MeshFilter>();
        meshRenderer = visionCone.GetComponent<MeshRenderer>();

        if (meshFilter == null || meshRenderer == null)
        {
            Debug.LogError(
                "VisionCone can co MeshFilter va MeshRenderer!",
                this
            );

            enabled = false;
            return;
        }

        if (cameraLight != null)
            cameraLight.color = normalLightColor;

        CreateVisionMesh();
        CreateVisionMaterial();

        visionCone.SetActive(!isDisabled);

        if (visionBlockerLayer.value == 0)
        {
            Debug.LogWarning(
                "Chua chon Vision Blocker Layer!",
                this
            );
        }

        if (obstacleLayer.value == 0)
        {
            Debug.LogWarning(
                "Chua chon Obstacle Layer!",
                this
            );
        }
    }

    // =========================================
    // UPDATE
    // =========================================

    void Update()
    {
        if (isDisabled)
        {
            visionCone.SetActive(false);

            if (cameraLight != null)
                cameraLight.color = normalLightColor;

            playerDetected = false;
            DetectedPlayer = null;
            playerAlreadyReported = false;

            return;
        }

        if (!visionCone.activeSelf)
            visionCone.SetActive(true);

        // Luôn cập nhật vùng chiếu theo hướng camera.
        UpdateVisionMesh();

        // Kiểm tra Player.
        CheckPlayer();

        // Cập nhật màu và đèn.
        UpdateCameraLight();
    }

    // =========================================
    // FIND VISIBLE PLAYER
    // =========================================

    private Transform FindVisiblePlayer()
    {
        Collider2D[] objects =
            Physics2D.OverlapCircleAll(
                transform.position,
                viewDistance
            );

        foreach (Collider2D obj in objects)
        {
            if (obj == null)
                continue;

            if (!obj.CompareTag("Player"))
                continue;

            Vector2 direction =
                (Vector2)obj.bounds.center -
                (Vector2)transform.position;

            float distance = direction.magnitude;

            if (distance <= 0.001f)
                continue;

            // Hướng nhìn luôn đồng bộ với Transform camera.
            float angle = Vector2.Angle(
                transform.up,
                direction
            );

            if (angle > viewAngle / 2f)
                continue;

            // Kiểm tra tường có chắn Player không.
            RaycastHit2D hit = Physics2D.Raycast(
                transform.position,
                direction.normalized,
                distance,
                obstacleLayer
            );

            if (hit.collider != null)
                continue;

            return obj.transform;
        }

        return null;
    }

    // =========================================
    // CAN SEE PLAYER
    // =========================================

    public bool CanSeePlayer(out Transform player)
    {
        player = null;

        if (isDisabled)
        {
            playerAlreadyReported = false;
            return false;
        }

        Transform target = FindVisiblePlayer();

        if (target == null)
        {
            playerAlreadyReported = false;
            return false;
        }

        player = target;

        if (playerAlreadyReported)
            return false;

        playerAlreadyReported = true;

        return true;
    }

    // =========================================
    // CHECK PLAYER
    // =========================================

    void CheckPlayer()
    {
        Transform target = FindVisiblePlayer();

        bool foundPlayer = target != null;

        if (foundPlayer && !playerDetected)
        {
            Debug.Log("CAMERA: PHAT HIEN PLAYER!");
        }

        if (!foundPlayer && playerDetected)
        {
            Debug.Log("CAMERA: MAT DAU PLAYER!");
        }

        playerDetected = foundPlayer;

        DetectedPlayer = target;

        if (!foundPlayer)
            playerAlreadyReported = false;

        if (alarmSystem != null)
        {
            alarmSystem.SetCameraDetection(
                this,
                foundPlayer
            );
        }
    }

    // =========================================
    // UPDATE CAMERA LIGHT
    // =========================================

    void UpdateCameraLight()
    {
        if (!playerDetected)
        {
            if (visionMaterial != null)
                visionMaterial.color = visionColor;

            if (cameraLight != null)
                cameraLight.color = normalLightColor;

            return;
        }

        float pulse = enableLightFlash
            ? (Mathf.Sin(Time.time * flashSpeed) + 1f) / 2f
            : 1f;

        // Vùng chiếu chuyển đỏ.
        if (visionMaterial != null)
        {
            Color color = alertVisionColor;

            if (enableLightFlash)
            {
                color.a = Mathf.Lerp(
                    alertVisionColor.a * minFlashIntensity,
                    alertVisionColor.a,
                    pulse
                );
            }

            visionMaterial.color = color;
        }

        // Đèn camera chuyển đỏ.
        if (cameraLight != null)
        {
            if (enableLightFlash)
            {
                cameraLight.color = Color.Lerp(
                    alertLightColor * minFlashIntensity,
                    alertLightColor,
                    pulse
                );
            }
            else
            {
                cameraLight.color = alertLightColor;
            }
        }
    }

    // =========================================
    // CREATE VISION MESH
    // =========================================

    void CreateVisionMesh()
    {
        visionMesh = new Mesh();
        visionMesh.name = "Camera Vision Cone";

        meshFilter.sharedMesh = visionMesh;

        UpdateVisionMesh();
    }

    // =========================================
    // UPDATE VISION MESH
    // Camera xoay thì vùng chiếu xoay theo.
    // =========================================

    void UpdateVisionMesh()
    {
        if (visionMesh == null || visionCone == null)
            return;

        int safeSegments = Mathf.Max(3, segments);

        Vector3[] vertices =
            new Vector3[safeSegments + 2];

        int[] triangles =
            new int[safeSegments * 3];

        Transform coneTransform = visionCone.transform;

        // Tâm vùng chiếu.
        vertices[0] =
            coneTransform.InverseTransformPoint(
                transform.position
            );

        // Lấy hướng hiện tại của camera.
        Vector2 cameraForward = transform.up;

        for (int i = 0; i <= safeSegments; i++)
        {
            float angle =
                -viewAngle / 2f +
                viewAngle * i / safeSegments;

            // Xoay từng tia quanh hướng camera.
            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle) *
                cameraForward;

            // Raycast kiểm tra tường và Player.
            RaycastHit2D hit =
                Physics2D.Raycast(
                    transform.position,
                    direction.normalized,
                    viewDistance,
                    visionBlockerLayer
                );

            float distance = viewDistance;

            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Player"))
                {
                    distance = Mathf.Min(
                        viewDistance,
                        hit.distance + playerLightPenetration
                    );
                }
                else
                {
                    distance = Mathf.Max(
                        0f,
                        hit.distance - wallOffset
                    );
                }
            }

            Vector3 worldPoint =
                transform.position +
                (Vector3)direction.normalized * distance;

            vertices[i + 1] =
                coneTransform.InverseTransformPoint(
                    worldPoint
                );

            if (i < safeSegments)
            {
                int index = i * 3;

                triangles[index] = 0;
                triangles[index + 1] = i + 1;
                triangles[index + 2] = i + 2;
            }
        }

        visionMesh.Clear();

        visionMesh.vertices = vertices;
        visionMesh.triangles = triangles;

        visionMesh.RecalculateBounds();
        visionMesh.RecalculateNormals();
    }

    // =========================================
    // CREATE TRANSPARENT MATERIAL
    // =========================================

    void CreateVisionMaterial()
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            Debug.LogError(
                "Khong tim thay Shader Sprites/Default!",
                this
            );

            return;
        }

        visionMaterial = new Material(shader);

        visionMaterial.color = visionColor;

        meshRenderer.material = visionMaterial;

        meshRenderer.sortingLayerName = "Default";
        meshRenderer.sortingOrder = 1;
    }

    // =========================================
    // DISABLE CAMERA
    // =========================================

    public void DisableCamera()
    {
        if (isDisabled)
            return;

        isDisabled = true;

        playerDetected = false;
        DetectedPlayer = null;
        playerAlreadyReported = false;

        if (alarmSystem != null)
        {
            alarmSystem.SetCameraDetection(
                this,
                false
            );
        }

        if (visionCone != null)
            visionCone.SetActive(false);

        if (cameraLight != null)
            cameraLight.color = normalLightColor;

        if (visionMaterial != null)
            visionMaterial.color = visionColor;

        Debug.Log("CAMERA: DA VO HIEU HOA!");

        if (autoReactivate)
        {
            if (reactivationCoroutine != null)
                StopCoroutine(reactivationCoroutine);

            reactivationCoroutine =
                StartCoroutine(ReactivationRoutine());
        }
    }

    // =========================================
    // AUTO REACTIVATION
    // =========================================

    private IEnumerator ReactivationRoutine()
    {
        Debug.Log(
            "CAMERA: SE TU BAT LAI SAU " +
            reactivationDelay + " GIAY!"
        );

        yield return new WaitForSeconds(
            reactivationDelay
        );

        reactivationCoroutine = null;

        EnableCamera();
    }

    // =========================================
    // ENABLE CAMERA
    // =========================================

    public void EnableCamera()
    {
        if (reactivationCoroutine != null)
        {
            StopCoroutine(reactivationCoroutine);
            reactivationCoroutine = null;
        }

        isDisabled = false;

        playerDetected = false;
        DetectedPlayer = null;
        playerAlreadyReported = false;

        if (visionMaterial != null)
            visionMaterial.color = visionColor;

        if (cameraLight != null)
            cameraLight.color = normalLightColor;

        if (visionCone != null)
            visionCone.SetActive(true);

        Debug.Log("CAMERA: DA HOAT DONG TRO LAI!");
    }

    // =========================================
    // CLEANUP
    // =========================================

    void OnDestroy()
    {
        if (alarmSystem != null)
            alarmSystem.RemoveCamera(this);

        if (visionMesh != null)
        {
            Destroy(visionMesh);
        }

        if (visionMaterial != null)
        {
            Destroy(visionMaterial);
        }
    }
}
