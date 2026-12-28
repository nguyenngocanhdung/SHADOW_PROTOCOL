
using UnityEngine;

public class ComputerInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private TerminalUI terminalUI;

    [Header("Extracted Visual")]
    [SerializeField] private bool tintWhenExtracted = true;
    [SerializeField] private Color extractedColor = new Color(0.35f, 1f, 0.45f, 1f);

    private SpriteRenderer spriteRenderer;
    public bool IsExtracted { get; private set; }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (terminalUI == null)
        {
            terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        }
    }

    public void Interact()
    {
        if (IsExtracted)
        {
            return;
        }

        if (terminalUI == null)
        {
            terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        }

        if (terminalUI != null)
        {
            terminalUI.OpenTerminal(this);
        }
        else
        {
            Debug.LogWarning("TerminalUI is not assigned!");
        }
    }

    public void MarkExtracted()
    {
        if (IsExtracted) return;

        IsExtracted = true;

        if (tintWhenExtracted && spriteRenderer != null)
        {
            spriteRenderer.color = extractedColor;
        }

        AudioManager.Instance?.PlayInteract();
    }
}
