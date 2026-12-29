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
    [SerializeField] private string openGatePromptText = "PRESS [Q] TO OPEN GATE";
    [SerializeField] private string bothPromptText = "[E] EXTRACT DATA  |  [Q] OPEN GATE";

    [Header("UI Reference")]
    [SerializeField] private TerminalUI terminalUI;

    private IInteractable currentDataTarget;
    private GateButton currentGateButton;
    private TMP_Text promptLabel;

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
        // Nếu Terminal đang mở thì vẫn cho phép bấm E để Extract Data (kể cả khi game đang dừng Time.timeScale = 0)
        if (terminalUI != null && terminalUI.IsOpen)
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }

            if (Input.GetKeyDown(extractDataKey))
            {
                terminalUI.ExtractData();
            }
            return;
        }

        if (Time.timeScale == 0f) return;

        DetectTargets();

        if (currentDataTarget != null && Input.GetKeyDown(extractDataKey))
        {
            currentDataTarget.Interact();
        }

        if (currentGateButton != null && !currentGateButton.IsActivated && Input.GetKeyDown(openGateKey))
        {
            currentGateButton.Interact();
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
        float closestDataDistSqr = float.PositiveInfinity;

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

            ComputerInteractable computer = hit.GetComponent<ComputerInteractable>();
            if (computer != null)
            {
                if (!computer.IsExtracted && distSqr < closestDataDistSqr)
                {
                    closestData = computer;
                    closestDataDistSqr = distSqr;
                }
                continue;
            }

            IInteractable interactable = hit.GetComponent<IInteractable>();
            if (interactable != null && distSqr < closestDataDistSqr)
            {
                closestData = interactable;
                closestDataDistSqr = distSqr;
            }
        }

        currentDataTarget = closestData;
        currentGateButton = closestButton;

        UpdatePrompt();
    }

    private void UpdatePrompt()
    {
        if (interactionPrompt == null) return;

        bool showData = currentDataTarget != null;
        bool showGate = currentGateButton != null && !currentGateButton.IsActivated;

        interactionPrompt.SetActive(showData || showGate);

        if (promptLabel == null) return;

        if (showData && showGate)
        {
            promptLabel.text = bothPromptText;
        }
        else if (showData)
        {
            promptLabel.text = extractPromptText;
        }
        else if (showGate)
        {
            promptLabel.text = openGatePromptText;
        }
    }

    public void DisableInteraction()
    {
        currentDataTarget = null;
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
