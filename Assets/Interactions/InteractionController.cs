
using UnityEngine;

public class InteractionController : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 1.5f;

    [SerializeField] private LayerMask interactableLayer;
    [SerializeField] private GameObject interactionPrompt;

    private IInteractable currentTarget;
    private bool hasInteracted = false;

    private void Update()
    {
        DetectTarget();

        if (currentTarget != null && Input.GetKeyDown(KeyCode.E))
        {
            currentTarget.Interact();
            hasInteracted = true;
        }
    }

    private void DetectTarget()
    {
        Collider2D hit = Physics2D.OverlapCircle(
            transform.position,
            interactionRange,
            interactableLayer
        );

        if (hit != null)
        {
            currentTarget = hit.GetComponent<IInteractable>();
        }
        else
        {
            currentTarget = null;
        }

        if (currentTarget == null)
        {
            hasInteracted = false;
        }

        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(currentTarget != null && !hasInteracted);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionRange
        );
    }
}
