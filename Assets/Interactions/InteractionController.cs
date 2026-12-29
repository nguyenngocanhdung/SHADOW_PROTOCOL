using TMPro;
using UnityEngine;

public class InteractionController : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 1.5f;
    [SerializeField] private LayerMask interactableLayer;
    [SerializeField] private GameObject interactionPrompt;

    [Header("Keys")]
    [Tooltip("Phím tương tác máy tính / Extract Data")]
    [SerializeField] private KeyCode extractDataKey = KeyCode.E;

    [Tooltip("Phím bấm nút mở cổng")]
    [SerializeField] private KeyCode openGateKey = KeyCode.Q;

    [Header("Prompt Text")]
    [SerializeField] private string extractPromptText = "PRESS [E] TO EXTRACT DATA";
    [SerializeField] private string disableCameraPromptText = "PRESS [E] TO DISABLE CAMERA";
    [SerializeField] private string openGatePromptText = "PRESS [Q] TO OPEN GATE";
    [SerializeField] private string bothPromptText = "[E] EXTRACT DATA  |  [Q] OPEN GATE";
    [SerializeField] private string cameraAndGatePromptText = "[E] DISABLE CAMERA  |  [Q] OPEN GATE";

    [Header("UI Reference")]
    [SerializeField] private TerminalUI terminalUI;

    private IInteractable currentDataTarget;
    private bool currentTargetIsCamera;
    private ComputerInteractable currentComputerTarget;
    private SecurityCamera currentCameraTarget;
    private GateButton currentGateButton;
    private TMP_Text promptLabel;

    public bool CanInteractComputer => currentComputerTarget != null && !currentComputerTarget.IsExtracted;
    public bool CanInteractGate => currentGateButton != null && !currentGateButton.IsActivated;
    public bool CanInteractCamera => currentCameraTarget != null && !currentCameraTarget.IsDisabled;

    private void Awake()
    {
        if (interactionPrompt == null)
        {
            interactionPrompt = FindInteractionPromptInScene();
        }

        if (interactionPrompt != null)
        {
            promptLabel = interactionPrompt.GetComponentInChildren<TMP_Text>(true);
        }

        if (terminalUI == null)
        {
            terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        }
    }

    private static GameObject FindInteractionPromptInScene()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            Transform[] children = canvases[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < children.Length; j++)
            {
                if (children[j].name == "InteractionPrompt")
                {
                    return children[j].gameObject;
                }
            }
        }
        return null;
    }

    private void Update()
    {
        // Nếu Terminal đang mở thì trên PC vẫn cho phép bấm E để Extract Data (kể cả khi game đang dừng Time.timeScale = 0)
        if (terminalUI != null && terminalUI.IsOpen)
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }

            if (PlatformInput.IsDesktop && PlatformInput.WasKeyPressedThisFrame(extractDataKey))
            {
                if (!terminalUI.IsExtracting || terminalUI.IsShowingConfirmation)
                {
                    terminalUI.ExtractData();
                }
            }
            return;
        }

        if (Time.timeScale == 0f) return;

        DetectTargets();

        // Trên Mobile chỉ dùng 3 nút cảm ứng Panda Paw, tắt phím bàn phím E/Q
        if (PlatformInput.IsDesktop)
        {
            if (currentDataTarget != null && PlatformInput.WasKeyPressedThisFrame(extractDataKey))
            {
                currentDataTarget.Interact();
            }

            if (currentGateButton != null && !currentGateButton.IsActivated && PlatformInput.WasKeyPressedThisFrame(openGateKey))
            {
                currentGateButton.Interact();
            }
        }
    }

    private void DetectTargets()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            interactionRange,
            interactableLayer
        );

        IInteractable closestData = null;
        bool closestIsCamera = false;
        float closestDataDistSqr = float.PositiveInfinity;

        ComputerInteractable closestComputer = null;
        float closestComputerDistSqr = float.PositiveInfinity;

        SecurityCamera closestCamera = null;
        float closestCameraDistSqr = float.PositiveInfinity;

        GateButton closestButton = null;
        float closestButtonDistSqr = float.PositiveInfinity;

        Vector2 origin = transform.position;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null) continue;

            float distSqr = ((Vector2)hit.transform.position - origin).sqrMagnitude;

            GateButton gateButton = hit.GetComponent<GateButton>();
            if (gateButton != null)
            {
                if (!gateButton.IsActivated && distSqr < closestButtonDistSqr)
                {
                    closestButton = gateButton;
                    closestButtonDistSqr = distSqr;
                }
                continue;
            }

            SecurityCamera securityCamera = hit.GetComponent<SecurityCamera>();
            if (securityCamera != null)
            {
                if (!securityCamera.IsDisabled)
                {
                    if (distSqr < closestCameraDistSqr)
                    {
                        closestCamera = securityCamera;
                        closestCameraDistSqr = distSqr;
                    }
                    if (distSqr < closestDataDistSqr)
                    {
                        closestData = securityCamera;
                        closestIsCamera = true;
                        closestDataDistSqr = distSqr;
                    }
                }
                continue;
            }

            ComputerInteractable computer = hit.GetComponent<ComputerInteractable>();
            if (computer != null)
            {
                if (!computer.IsExtracted)
                {
                    if (distSqr < closestComputerDistSqr)
                    {
                        closestComputer = computer;
                        closestComputerDistSqr = distSqr;
                    }
                    if (distSqr < closestDataDistSqr)
                    {
                        closestData = computer;
                        closestIsCamera = false;
                        closestDataDistSqr = distSqr;
                    }
                }
                continue;
            }

            IInteractable interactable = hit.GetComponent<IInteractable>();
            if (interactable != null && distSqr < closestDataDistSqr)
            {
                closestData = interactable;
                closestIsCamera = false;
                closestDataDistSqr = distSqr;
            }
        }

        currentDataTarget = closestData;
        currentTargetIsCamera = closestIsCamera;
        currentComputerTarget = closestComputer;
        currentCameraTarget = closestCamera;
        currentGateButton = closestButton;

        UpdatePrompt();
    }

    private void UpdatePrompt()
    {
        if (interactionPrompt == null) return;

        // Trên Mobile đã có 3 nút tương tác Panda Paw hiện theo đúng loại object -> ẩn dòng chữ "PRESS [E]/[Q]"
        if (PlatformInput.IsMobile)
        {
            interactionPrompt.SetActive(false);
            return;
        }

        bool showData = currentDataTarget != null;
        bool showGate = currentGateButton != null && !currentGateButton.IsActivated;

        interactionPrompt.SetActive(showData || showGate);

        if (promptLabel == null) return;

        if (showData && showGate)
        {
            promptLabel.text = currentTargetIsCamera ? cameraAndGatePromptText : bothPromptText;
        }
        else if (showData)
        {
            promptLabel.text = currentTargetIsCamera ? disableCameraPromptText : extractPromptText;
        }
        else if (showGate)
        {
            promptLabel.text = openGatePromptText;
        }
    }

    public bool TryInteractComputer()
    {
        if (Time.timeScale == 0f || !CanInteractComputer) return false;
        currentComputerTarget.Interact();
        return true;
    }

    public bool TryInteractGate()
    {
        if (Time.timeScale == 0f || !CanInteractGate) return false;
        currentGateButton.Interact();
        return true;
    }

    public bool TryInteractCamera()
    {
        if (Time.timeScale == 0f || !CanInteractCamera) return false;
        currentCameraTarget.Interact();
        return true;
    }

    public void DisableInteraction()
    {
        currentDataTarget = null;
        currentComputerTarget = null;
        currentCameraTarget = null;
        currentGateButton = null;

        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }

        enabled = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}
