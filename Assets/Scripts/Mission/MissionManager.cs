
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MissionManager : MonoBehaviour
{
    [Header("Mission Objective")]
    [Tooltip("Bật: tự đếm tất cả ComputerInteractable trong màn. Tắt: dùng Required Computers bên dưới.")]
    [SerializeField] private bool autoCountComputersInScene = true;
    [SerializeField] private int requiredComputers = 1;

    [Header("Mission Progress")]
    public bool dataExtracted = false;
    public bool missionCompleted = false;

    [Header("Objective & Exit Notification UI")]
    [Tooltip("Text HUD hiển thị tiến độ thu thập dữ liệu (tùy chọn).")]
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private string objectiveFormat = "DATA: {0}/{1}";
    [SerializeField] private string objectiveCompleteFormat = "DATA: {0}/{1} - GO TO EXIT";

    [Tooltip("Panel hoặc GameObject hiện thông báo khi chạm Exit Portal mà chưa đủ dữ liệu.")]
    [SerializeField] private GameObject notificationPanel;
    [Tooltip("Text bên trong Notification Panel (để trống sẽ tự tìm TMP_Text trong con của Notification Panel).")]
    [SerializeField] private TMP_Text notificationText;
    [SerializeField] private float notificationDuration = 2.5f;
    [SerializeField] private string incompleteMessageFormat = "DATA INCOMPLETE ({0}/{1})! EXTRACT ALL COMPUTERS FIRST";

    [Header("Victory UI & Navigation")]
    [SerializeField] private GameObject victoryPanel;
    [Tooltip("Tên scene Level Selector (dùng cho nút bấm trên Victory Panel).")]
    [SerializeField] private string levelSelectorSceneName;
    [Tooltip("Tên scene màn kế tiếp (tùy chọn, dùng cho nút Next Level trên Victory Panel).")]
    [SerializeField] private string nextSceneName;

    private int extractedCount;
    private int totalComputers = 1;
    private Coroutine notificationCoroutine;

    public int ExtractedCount => extractedCount;
    public int TotalComputers => totalComputers;
    public bool AllDataExtracted => extractedCount >= totalComputers;

    public event Action<int, int> OnProgressChanged;
    public event Action<string> OnExitBlocked;
    public event Action OnMissionCompleted;

    private void Awake()
    {
        if (autoCountComputersInScene)
        {
            int found = FindObjectsByType<ComputerInteractable>(FindObjectsSortMode.None).Length;
            totalComputers = found > 0 ? found : Mathf.Max(1, requiredComputers);
        }
        else
        {
            totalComputers = Mathf.Max(1, requiredComputers);
        }

        if (notificationPanel != null && notificationText == null)
        {
            notificationText = notificationPanel.GetComponentInChildren<TMP_Text>(true);
        }

        HideNotification();
        UpdateObjectiveUI();
    }

    public bool CompleteDataExtraction()
    {
        if (AllDataExtracted)
        {
            Debug.Log("ALL DATA ALREADY EXTRACTED!");
            return false;
        }

        extractedCount++;
        dataExtracted = AllDataExtracted;

        UpdateObjectiveUI();
        OnProgressChanged?.Invoke(extractedCount, totalComputers);

        if (AllDataExtracted)
        {
            Debug.Log($"MISSION OBJECTIVE COMPLETED: ALL DATA EXTRACTED ({extractedCount}/{totalComputers})!");
        }
        else
        {
            Debug.Log($"DATA EXTRACTED: {extractedCount}/{totalComputers}");
        }

        return true;
    }

    public void CompleteMission()
    {
        if (missionCompleted)
        {
            Debug.Log("MISSION ALREADY COMPLETED!");
            return;
        }

        if (!AllDataExtracted)
        {
            string message = string.Format(incompleteMessageFormat, extractedCount, totalComputers);
            Debug.LogWarning($"CANNOT COMPLETE MISSION: {message}");
            ShowNotification(message);
            OnExitBlocked?.Invoke(message);
            return;
        }

        missionCompleted = true;
        HideNotification();

        // Dừng di chuyển nhân vật khi đã thắng màn
        PlayerMovement playerMovement = FindFirstObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.StopMovement();
            playerMovement.enabled = false;
        }

        Debug.Log("MISSION COMPLETED! KAI ESCAPED SUCCESSFULLY!");

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("VictoryPanel is not assigned on MissionManager!");
        }

        AudioManager.Instance?.PlayVictory();
        OnMissionCompleted?.Invoke();
    }

    public void LoadMainMenu()
    {
        MainMenuController.OpenLevelSelectorOnLoad = false;
        string targetScene = string.IsNullOrEmpty(levelSelectorSceneName) ? "MainMenu" : levelSelectorSceneName;
        LoadSceneSafe(targetScene, "Main Menu");
    }

    public void LoadLevelSelector()
    {
        MainMenuController.OpenLevelSelectorOnLoad = true;
        LoadSceneSafe(levelSelectorSceneName, "Level Selector");
    }

    public void LoadNextLevel()
    {
        LoadSceneSafe(nextSceneName, "Next Level");
    }

    public void ReplayLevel()
    {
        LoadSceneSafe(SceneManager.GetActiveScene().name, "Current Level");
    }

    private void LoadSceneSafe(string sceneName, string label)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning($"{label} scene name is not assigned on MissionManager!");
            return;
        }

        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Cannot load scene '{sceneName}': scene is not in Build Settings!");
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void UpdateObjectiveUI()
    {
        if (objectiveText == null) return;

        string format = AllDataExtracted ? objectiveCompleteFormat : objectiveFormat;
        objectiveText.text = string.Format(format, extractedCount, totalComputers);
    }

    private void ShowNotification(string message)
    {
        if (notificationText != null)
        {
            notificationText.text = message;
        }

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
        }
        else if (notificationText != null)
        {
            notificationText.gameObject.SetActive(true);
        }
        else
        {
            return;
        }

        if (notificationCoroutine != null)
        {
            StopCoroutine(notificationCoroutine);
        }

        notificationCoroutine = StartCoroutine(HideNotificationAfterDelay());
    }

    private IEnumerator HideNotificationAfterDelay()
    {
        yield return new WaitForSeconds(notificationDuration);
        HideNotification();
    }

    private void HideNotification()
    {
        if (notificationCoroutine != null)
        {
            StopCoroutine(notificationCoroutine);
            notificationCoroutine = null;
        }

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
        else if (notificationText != null)
        {
            notificationText.gameObject.SetActive(false);
        }
    }
}

