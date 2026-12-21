
using UnityEngine;

public class TerminalUI : MonoBehaviour
{
    [Header("Terminal UI")]
    [SerializeField] private GameObject terminalPanel;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Mission")]
    [SerializeField] private MissionManager missionManager;

    public void OpenTerminal()
    {
        terminalPanel.SetActive(true);

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        Debug.Log("NEXUS TERMINAL OPENED");
    }

    public void CloseTerminal()
    {
        terminalPanel.SetActive(false);

        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }

        Debug.Log("NEXUS TERMINAL CLOSED");
    }
    public void ExtractData()
    {
        if (missionManager == null)
        {
            Debug.LogWarning("MissionManager is not assigned!");
            return;
        }

        bool success = missionManager.CompleteDataExtraction();

        if (success)
        {
            Debug.Log("CLASSIFIED DATA EXTRACTED!");
        }
    }

}
