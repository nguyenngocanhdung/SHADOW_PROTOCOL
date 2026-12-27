
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CameraInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 1.5f;

    [Tooltip("Phim dung de vo hieu hoa Camera")]
    [SerializeField] private KeyCode interactKey = KeyCode.F;

    [SerializeField] private float holdDuration = 2f;

    [Header("UI References")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private RectTransform interactionRoot;

    [Tooltip("TMP Text nam ben trong EButton")]
    [SerializeField] private TMP_Text keyText;

    [Tooltip("Image vong tron tien trinh")]
    [SerializeField] private Image progressFill;

    [Tooltip("Text mo ta thao tac")]
    [SerializeField] private TMP_Text instructionText;

    [Header("UI Position")]
    [SerializeField]
    private Vector2 screenOffset =
        new Vector2(45f, 55f);

    [Header("UI Text")]
    [SerializeField] private string idleKeyText = "E";
    [SerializeField] private string holdingKeyText = "F";
    [SerializeField]
    private string idleInstruction =
        "Nhan E de tuong tac Camera";

    [SerializeField]
    private string holdingInstruction =
        "Dang vo hieu hoa Camera...";

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = true;

    private Camera mainCamera;
    private RectTransform canvasRect;

    private CameraDetection nearestCamera;
    private CameraDetection holdingCamera;

    private float holdTimer;
    private bool isHolding;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (targetCanvas != null)
            canvasRect = targetCanvas.GetComponent<RectTransform>();
    }

    private void Start()
    {
        if (targetCanvas == null || interactionRoot == null)
        {
            Debug.LogError(
                "CameraInteraction: Chua gan Canvas hoac InteractionRoot!",
                this
            );

            enabled = false;
            return;
        }

        if (holdDuration <= 0f)
            holdDuration = 0.1f;

        if (progressFill != null)
        {
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Radial360;
            progressFill.fillOrigin = (int)Image.Origin360.Top;
            progressFill.fillClockwise = true;
            progressFill.fillAmount = 0f;
        }

        UpdateButtonVisual(false);
        HideUI();
    }

    private void Update()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        FindNearestCamera();

        // Khong co Camera trong pham vi.
        if (nearestCamera == null)
        {
            if (isHolding)
                CancelHolding();

            HideUI();
            return;
        }

        UpdateUIPosition();
        ShowUI();

        // Bat dau giu F.
        if (!isHolding && Input.GetKeyDown(interactKey))
        {
            StartHolding();
        }

        if (!isHolding)
            return;

        // Kiem tra Camera co hop le khong.
        if (holdingCamera == null ||
            holdingCamera.isDisabled ||
            holdingCamera != nearestCamera)
        {
            CancelHolding();
            return;
        }

        // Dang giu F.
        if (Input.GetKey(interactKey))
        {
            holdTimer += Time.deltaTime;

            UpdateProgress();

            if (holdTimer >= holdDuration)
            {
                CompleteDisableCamera();
                return;
            }
        }

        // Tha F truoc khi hoan thanh.
        if (Input.GetKeyUp(interactKey))
        {
            CancelHolding();
        }
    }

    // =====================================
    // START HOLDING
    // =====================================

    private void StartHolding()
    {
        if (nearestCamera == null || nearestCamera.isDisabled)
            return;

        isHolding = true;
        holdingCamera = nearestCamera;
        holdTimer = 0f;

        UpdateButtonVisual(true);
        UpdateProgress();

        if (showDebugLog)
            Debug.Log("PLAYER: BAT DAU VO HIEU HOA CAMERA!");
    }

    // =====================================
    // FIND NEAREST CAMERA
    // =====================================

    private void FindNearestCamera()
    {
        nearestCamera = null;

        CameraDetection[] cameras =
            FindObjectsByType<CameraDetection>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

        float closestDistance = interactionDistance;

        foreach (CameraDetection cam in cameras)
        {
            if (cam == null || cam.isDisabled)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                cam.transform.position
            );

            if (distance <= closestDistance)
            {
                closestDistance = distance;
                nearestCamera = cam;
            }
        }
    }

    // =====================================
    // UI POSITION
    // =====================================

    private void UpdateUIPosition()
    {
        if (mainCamera == null ||
            canvasRect == null ||
            nearestCamera == null)
            return;

        Vector3 screenPosition =
            mainCamera.WorldToScreenPoint(transform.position);

        if (screenPosition.z < 0f)
            return;

        screenPosition.x += screenOffset.x;
        screenPosition.y += screenOffset.y;

        Camera uiCamera =
            targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : targetCanvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            uiCamera,
            out Vector2 localPosition))
        {
            interactionRoot.anchoredPosition = localPosition;
        }
    }

    // =====================================
    // SHOW UI
    // =====================================

    private void ShowUI()
    {
        if (interactionRoot != null &&
            !interactionRoot.gameObject.activeSelf)
        {
            interactionRoot.gameObject.SetActive(true);
        }

        UpdateButtonVisual(isHolding);
    }

    private void HideUI()
    {
        if (interactionRoot != null)
            interactionRoot.gameObject.SetActive(false);
    }

    // =====================================
    // BUTTON VISUAL
    // =====================================

    private void UpdateButtonVisual(bool holding)
    {
        if (keyText != null)
        {
            keyText.text = holding
                ? holdingKeyText
                : idleKeyText;
        }

        if (instructionText != null)
        {
            instructionText.text = holding
                ? holdingInstruction
                : idleInstruction;
        }
    }

    // =====================================
    // PROGRESS
    // =====================================

    private void UpdateProgress()
    {
        if (progressFill == null)
            return;

        progressFill.fillAmount = Mathf.Clamp01(
            holdTimer / holdDuration
        );
    }

    // =====================================
    // COMPLETE
    // =====================================

    private void CompleteDisableCamera()
    {
        CameraDetection target = holdingCamera;

        // Huy trang thai giu phim truoc.
        CancelHolding();

        if (target != null && !target.isDisabled)
        {
            target.DisableCamera();

            if (showDebugLog)
                Debug.Log("PLAYER: DA VO HIEU HOA CAMERA!");
        }

        FindNearestCamera();

        if (nearestCamera == null)
            HideUI();
    }

    // =====================================
    // CANCEL
    // =====================================

    private void CancelHolding()
    {
        isHolding = false;
        holdingCamera = null;
        holdTimer = 0f;

        UpdateButtonVisual(false);

        if (progressFill != null)
            progressFill.fillAmount = 0f;
    }

    // =====================================
    // GIZMOS
    // =====================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionDistance
        );
    }

    // =====================================
    // CLEANUP
    // =====================================

    private void OnDisable()
    {
        CancelHolding();
        HideUI();
    }
}
