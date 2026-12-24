
using UnityEngine;
using UnityEngine.SceneManagement;

public class MissionManager : MonoBehaviour
{
    [Header("Mission Progress")]
    public bool dataExtracted = false;
    public bool missionCompleted = false;

    [Header("Completion Settings")]
    [Tooltip("Để trống nếu muốn hiện Victory Panel (hoặc tự chuyển màn tiếp theo).")]
    [SerializeField] private string nextSceneName;
    [SerializeField] private GameObject victoryPanel;

    public bool CompleteDataExtraction()
    {
        if (dataExtracted)
        {
            Debug.Log("DATA ALREADY EXTRACTED!");
            return false;
        }

        dataExtracted = true;

        Debug.Log("MISSION OBJECTIVE COMPLETED: DATA EXTRACTED!");

        return true;
    }

    public void CompleteMission()
    {
        if (missionCompleted)
        {
            Debug.Log("MISSION ALREADY COMPLETED!");
            return;
        }

        if (!dataExtracted)
        {
            Debug.LogWarning("CANNOT COMPLETE MISSION: DATA NOT EXTRACTED!");
            return;
        }

        missionCompleted = true;

        Debug.Log("MISSION COMPLETED! KAI ESCAPED SUCCESSFULLY!");

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
    }
}

