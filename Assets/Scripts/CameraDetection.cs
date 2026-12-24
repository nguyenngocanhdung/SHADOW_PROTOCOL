
using UnityEngine;
using System.Collections;

public class CameraDetection : MonoBehaviour
{
    [Header("Auto Reactivation")]
    public bool autoReactivate = true;
    public float reactivationDelay = 10f;

    private Coroutine reactivationCoroutine;

    [Header("Alarm System")]
    public AlarmSystem alarmSystem;

    [Header("Vision Settings")]
    public float viewAngle = 90f;
    public float viewDistance = 5f;
    public int segments = 180;

    [Header("Obstacle Settings")]
    [Tooltip("Chi chon Layer vat can, khong chon Player")]
    public LayerMask obstacleLayer;

    [Tooltip("Chon ca Obstacle va Player de chan vung chieu")]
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
    // ==================================
    // START
    // ==================================

    void Start()
    {
        if (visionCone == null)
        {
            Debug.LogError("Chua gan VisionCone!");
            enabled = false;
            return;
        }

        meshFilter = visionCone.GetComponent<MeshFilter>();
        meshRenderer = visionCone.GetComponent<MeshRenderer>();

        if (meshFilter == null || meshRenderer == null)
        {
            Debug.LogError(
                "VisionCone can co MeshFilter va MeshRenderer!"
            );

            enabled = false;
            return;
        }

        if (cameraLight != null)
        {
            cameraLight.color = normalLightColor;
        }

        CreateVisionMesh();
        CreateVisionMaterial();

        visionCone.SetActive(!isDisabled);

        if (visionBlockerLayer.value == 0)
        {
            Debug.LogWarning(
                "Chua chon Vision Blocker Layer!"
            );
        }
    }

    // ==================================
    // UPDATE
    // ==================================

    void Update()
    {
        if (isDisabled)
        {
            if (visionCone != null)
                visionCone.SetActive(false);

            if (cameraLight != null)
                cameraLight.color = normalLightColor;

            return;
        }

        if (visionCone != null && !visionCone.activeSelf)
        {
            visionCone.SetActive(true);
        }

        UpdateVisionMesh();
        CheckPlayer();
        UpdateCameraLight();
    }

    // ==================================
    // CHECK PLAYER
    // ==================================


    void CheckPlayer()
    {
        Collider2D[] objects =
            Physics2D.OverlapCircleAll(
                transform.position,
                viewDistance
            );

        bool foundPlayer = false;
        Transform detectedTarget = null;

        foreach (Collider2D obj in objects)
        {
            if (!obj.CompareTag("Player"))
                continue;

            Vector2 direction =
                (Vector2)obj.bounds.center -
                (Vector2)transform.position;

            float distance = direction.magnitude;

            if (distance <= 0.001f)
                continue;

            float angle = Vector2.Angle(
                transform.up,
                direction
            );

            if (angle > viewAngle / 2f)
                continue;

            RaycastHit2D hit =
                Physics2D.Raycast(
                    transform.position,
                    direction.normalized,
                    distance,
                    obstacleLayer
                );

            if (hit.collider != null)
                continue;

            foundPlayer = true;
            detectedTarget = obj.transform;
            break;
        }

        if (foundPlayer && !playerDetected)
            Debug.Log("CAMERA: PHAT HIEN PLAYER!");

        if (!foundPlayer && playerDetected)
            Debug.Log("CAMERA: MAT DAU PLAYER!");

        playerDetected = foundPlayer;
        DetectedPlayer = detectedTarget;

        if (alarmSystem != null)
        {
            alarmSystem.SetCameraDetection(
                this,
                foundPlayer
            );
        }
    }


    // ==================================
    // VISION AND CAMERA LIGHT FLASH
    // ==================================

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

        // VisionCone mau do trong suot
        if (visionMaterial != null)
        {
            Color color = alertVisionColor;

            color.a = Mathf.Lerp(
                alertVisionColor.a * minFlashIntensity,
                alertVisionColor.a,
                pulse
            );

            visionMaterial.color = color;
        }

        // Den Camera nhap nhay neu da gan SpriteRenderer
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

    // ==================================
    // CREATE MESH
    // ==================================

    void CreateVisionMesh()
    {
        visionMesh = new Mesh();
        visionMesh.name = "Camera Vision Cone";

        meshFilter.sharedMesh = visionMesh;

        UpdateVisionMesh();
    }

    // ==================================
    // UPDATE MESH WITH OBSTACLES
    // ==================================

    void UpdateVisionMesh()
    {
        if (visionMesh == null)
            return;

        int safeSegments = Mathf.Max(3, segments);

        Vector3[] vertices =
            new Vector3[safeSegments + 2];

        int[] triangles =
            new int[safeSegments * 6];

        Transform coneTransform = visionCone.transform;

        // Tam hinh non
        vertices[0] =
            coneTransform.InverseTransformPoint(
                transform.position
            );

        for (int i = 0; i <= safeSegments; i++)
        {
            float angle =
                -viewAngle / 2f +
                viewAngle * i / safeSegments;

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle)
                * transform.up;

            // Raycast phat hien ca Player va vat can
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
                    // Cho vung sang tien vao Collider Player
                    // mot chut de giam vung toi bao quanh nhan vat
                    distance = Mathf.Min(
                        viewDistance,
                        hit.distance + playerLightPenetration
                    );
                }
                else
                {
                    // Tuong va vat can van chan anh sang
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
                int index = i * 6;

                triangles[index] = 0;
                triangles[index + 1] = i + 1;
                triangles[index + 2] = i + 2;

                triangles[index + 3] = 0;
                triangles[index + 4] = i + 2;
                triangles[index + 5] = i + 1;
            }
        }

        visionMesh.Clear();

        visionMesh.vertices = vertices;
        visionMesh.triangles = triangles;

        visionMesh.RecalculateBounds();
        visionMesh.RecalculateNormals();
    }

    // ==================================
    // CREATE TRANSPARENT MATERIAL
    // ==================================

    void CreateVisionMaterial()
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            Debug.LogError(
                "Khong tim thay Shader Sprites/Default!"
            );

            return;
        }

        visionMaterial = new Material(shader);

        visionMaterial.color = visionColor;

        meshRenderer.material = visionMaterial;

        // Giu thu tu hien thi dang su dung
        meshRenderer.sortingLayerName = "Default";
        meshRenderer.sortingOrder = 1;
    }

    // ==================================
    // DISABLE CAMERA
    // ==================================

    public void DisableCamera()
    {
        if (isDisabled)
            return;

        isDisabled = true;
        playerDetected = false;

        // Bao AlarmSystem Camera da tat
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

    // ==================================
    // AUTO REACTIVATION
    // ==================================

    private IEnumerator ReactivationRoutine()
    {
        Debug.Log(
            "CAMERA: SE TU BAT LAI SAU "
            + reactivationDelay + " GIAY!"
        );

        yield return new WaitForSeconds(
            reactivationDelay
        );

        reactivationCoroutine = null;

        EnableCamera();
    }

    // ==================================
    // ENABLE CAMERA
    // ==================================

    public void EnableCamera()
    {
        if (reactivationCoroutine != null)
        {
            StopCoroutine(reactivationCoroutine);
            reactivationCoroutine = null;
        }

        isDisabled = false;
        playerDetected = false;

        if (visionMaterial != null)
            visionMaterial.color = visionColor;

        if (cameraLight != null)
            cameraLight.color = normalLightColor;

        if (visionCone != null)
            visionCone.SetActive(true);

        Debug.Log("CAMERA: DA HOAT DONG TRO LAI!");
    }

    // ==================================
    // CLEANUP
    // ==================================

    void OnDestroy()
    {
        if (alarmSystem != null)
            alarmSystem.RemoveCamera(this);

        if (visionMesh != null)
            Destroy(visionMesh);

        if (visionMaterial != null)
            Destroy(visionMaterial);
    }
}
