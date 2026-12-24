
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CameraInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    public float interactionDistance = 1f;
    public KeyCode interactKey = KeyCode.E;
    public float holdDuration = 2f;

    [Header("UI Position")]
    public Canvas targetCanvas;
    public RectTransform interactionRoot;

    public Vector2 screenOffset = new Vector2(45f, 55f);

    [Header("UI Elements")]
    public Image progressFill;
    public TMP_Text keyText;

    private CameraDetection nearestCamera;
    private CameraDetection holdingCamera;

    private float holdTimer = 0f;
    private bool isHolding = false;

    private Camera mainCamera;
    private RectTransform canvasRect;

    void Start()
    {
        mainCamera = Camera.main;

        if (targetCanvas != null)
            canvasRect = targetCanvas.GetComponent<RectTransform>();

        if (interactionRoot == null)
        {
            Debug.LogError("Chua gan InteractionRoot!");
            enabled = false;
            return;
        }

        if (targetCanvas == null || canvasRect == null)
        {
            Debug.LogError("Chua gan Canvas!");
            enabled = false;
            return;
        }

        if (progressFill != null)
        {
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Radial360;
            progressFill.fillOrigin = (int)Image.Origin360.Top;
            progressFill.fillClockwise = true;
            progressFill.fillAmount = 0f;
        }

        interactionRoot.gameObject.SetActive(false);
    }

    void Update()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        FindNearestCamera();

        if (nearestCamera == null)
        {
            CancelHolding();
            HideUI();
            return;
        }

        UpdateUIPosition();
        ShowUI();

        if (Input.GetKeyDown(interactKey))
        {
            isHolding = true;
            holdingCamera = nearestCamera;
            holdTimer = 0f;
            ResetProgress();
        }

        if (isHolding && Input.GetKey(interactKey))
        {
            if (holdingCamera != nearestCamera)
            {
                CancelHolding();
                return;
            }

            holdTimer += Time.deltaTime;

            UpdateProgress();

            if (holdTimer >= holdDuration)
            {
                CompleteDisableCamera();
                return;
            }
        }

        if (isHolding && Input.GetKeyUp(interactKey))
        {
            CancelHolding();
        }
    }

    // ==================================
    // TIM CAMERA GAN NHAT
    // ==================================

    void FindNearestCamera()
    {
        CameraDetection[] cameras =
            FindObjectsByType<CameraDetection>(
                FindObjectsSortMode.None
            );

        nearestCamera = null;

        float closestDistance = interactionDistance;

        foreach (CameraDetection camera in cameras)
        {
            if (camera == null || camera.isDisabled)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                camera.transform.position
            );

            if (distance <= closestDistance)
            {
                closestDistance = distance;
                nearestCamera = camera;
            }
        }
    }

    // ==================================
    // VI TRI UI BEN CANH PLAYER
    // ==================================

    void UpdateUIPosition()
    {
        if (mainCamera == null || canvasRect == null)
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

        Vector2 localPosition;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            uiCamera,
            out localPosition))
        {
            interactionRoot.anchoredPosition = localPosition;
        }
    }

    // ==================================
    // HIEN UI
    // ==================================

    void ShowUI()
    {
        if (interactionRoot != null &&
            !interactionRoot.gameObject.activeSelf)
        {
            interactionRoot.gameObject.SetActive(true);
        }
    }

    // ==================================
    // AN UI
    // ==================================

    void HideUI()
    {
        if (interactionRoot != null)
            interactionRoot.gameObject.SetActive(false);
    }

    // ==================================
    // CAP NHAT VONG TRON
    // ==================================

    void UpdateProgress()
    {
        if (progressFill == null)
            return;

        float progress = Mathf.Clamp01(
            holdTimer / Mathf.Max(holdDuration, 0.01f)
        );

        progressFill.fillAmount = progress;
    }

    // ==================================
    // TAT CAMERA
    // ==================================

    void CompleteDisableCamera()
    {
        if (holdingCamera != null)
        {
            holdingCamera.DisableCamera();

            Debug.Log("PLAYER: DA VO HIEU HOA CAMERA!");
        }

        CancelHolding();
        FindNearestCamera();

        if (nearestCamera == null)
            HideUI();
    }

    // ==================================
    // HUY GIU E
    // ==================================

    void CancelHolding()
    {
        isHolding = false;
        holdingCamera = null;
        holdTimer = 0f;

        ResetProgress();
    }

    void ResetProgress()
    {
        if (progressFill != null)
            progressFill.fillAmount = 0f;
    }

    // ==================================
    // GIZMOS
    // ==================================

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionDistance
        );
    }
}
