
using UnityEngine;

public class ComputerInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private TerminalUI terminalUI;

    private void Awake()
    {
        if (terminalUI == null)
        {
            terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        }
    }

    public void Interact()
    {
        if (terminalUI == null)
        {
            terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        }

        if (terminalUI != null)
        {
            terminalUI.OpenTerminal();
        }
        else
        {
            Debug.LogWarning("TerminalUI is not assigned!");
        }
    }
}
