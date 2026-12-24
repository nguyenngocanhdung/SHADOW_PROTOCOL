
using UnityEngine;

public class TerminalUI : MonoBehaviour
{
    [Header("Terminal UI")]
    [SerializeField] private GameObject terminalPanel;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Mission")]
    [SerializeField] private MissionManager missionManager;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (missionManager == null)
        {
            missionManager = FindFirstObjectByType<MissionManager>();
        }
    }

    public bool IsOpen => terminalPanel != null && terminalPanel.activeSelf;

    public void OpenTerminal()
    {
        if (terminalPanel != null)
        {
            terminalPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("TerminalPanel is not assigned!");
            return;
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        Debug.Log("NEXUS TERMINAL OPENED");
    }

    public void CloseTerminal()
    {
        if (terminalPanel != null)
        {
            terminalPanel.SetActive(false);
        }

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
