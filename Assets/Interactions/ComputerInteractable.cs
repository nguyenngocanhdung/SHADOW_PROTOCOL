
using UnityEngine;

public class ComputerInteractable : MonoBehaviour, IInteractable

{
    [SerializeField] private TerminalUI terminalUI;
    public void Interact()
    {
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
