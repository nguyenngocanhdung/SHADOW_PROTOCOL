
using UnityEngine;

public class TerminalUI : MonoBehaviour
{
    [Header("Terminal UI")]
    [SerializeField] private GameObject terminalPanel;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private bool closeOnExtract = true;
    [SerializeField] private bool pauseGameWhileOpen = true;

    [Header("Mission")]
    [SerializeField] private MissionManager missionManager;

    private ComputerInteractable currentComputer;
    private bool didPauseGame;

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

    private void OnDestroy()
    {
        if (didPauseGame)
        {
            didPauseGame = false;
            Time.timeScale = 1f;
        }
    }

    public bool IsOpen => terminalPanel != null && terminalPanel.activeSelf;

    public void OpenTerminal()
    {
        OpenTerminal(null);
    }

    public void OpenTerminal(ComputerInteractable computer)
    {
        currentComputer = computer;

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
            playerMovement.StopMovement(); // dừng hẳn + về Idle trước khi tắt, tránh bị trôi
            playerMovement.enabled = false;
        }

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
            didPauseGame = true;
        }

        Debug.Log("NEXUS TERMINAL OPENED");
    }

    public void CloseTerminal()
    {
        currentComputer = null;

        if (terminalPanel != null)
        {
            terminalPanel.SetActive(false);
        }

        if (didPauseGame)
        {
            didPauseGame = false;
            bool isPauseMenuOpen = missionManager != null && missionManager.IsPaused;
            if (!isPauseMenuOpen)
            {
                Time.timeScale = 1f;
            }
        }

        if (playerMovement != null)
        {
            PlayerHealth health = playerMovement.GetComponent<PlayerHealth>();
            bool isDead = health != null && health.IsDead;
            bool isMissionDone = missionManager != null && missionManager.missionCompleted;

            if (!isDead && !isMissionDone)
            {
                playerMovement.enabled = true;
            }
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

        if (currentComputer != null && currentComputer.IsExtracted)
        {
            Debug.Log("THIS COMPUTER WAS ALREADY EXTRACTED!");
            return;
        }

        bool success = missionManager.CompleteDataExtraction();

        if (success)
        {
            currentComputer?.MarkExtracted();
            Debug.Log($"CLASSIFIED DATA EXTRACTED! ({missionManager.ExtractedCount}/{missionManager.TotalComputers})");

            if (closeOnExtract)
            {
                CloseTerminal();
            }
        }
    }

}
