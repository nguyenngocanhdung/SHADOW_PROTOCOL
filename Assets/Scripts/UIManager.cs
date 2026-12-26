using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Các Panel giao diện")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Thành phần HUD")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private Image alarmBadge;
    [SerializeField] private TextMeshProUGUI alarmText;
    [SerializeField] private TextMeshProUGUI missionText;

    [Header("Tên Scene Main Menu")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isPaused = false;
    private bool isGameEnded = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        isPaused = false;
        isGameEnded = false;

        SetPanelActive(hudPanel, true);
        SetPanelActive(pausePanel, false);
        SetPanelActive(victoryPanel, false);
        SetPanelActive(gameOverPanel, false);

        if (healthSlider != null)
        {
            UpdateHealth(healthSlider.value, healthSlider.maxValue);
        }

        UpdateAlarmUI(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !isGameEnded)
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
        {
            panel.SetActive(active);
        }
    }

    // --- HÀM CHO THÀNH VIÊN 1 & 4 GỌI ---

    public void UpdateHealth(float currentHealth, float maxHealth)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = Mathf.Clamp(currentHealth, 0f, maxHealth);
        }

        if (healthText != null)
        {
            healthText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
        }
    }

    public void UpdateAlarmUI(bool isAlarmActive)
    {
        if (alarmText != null)
        {
            if (isAlarmActive)
            {
                alarmText.text = "CẢNH BÁO: BỊ PHÁT HIỆN!";
                alarmText.color = new Color32(248, 113, 113, 255);
            }
            else
            {
                alarmText.text = "TRẠNG THÁI: AN TOÀN";
                alarmText.color = new Color32(74, 222, 128, 255);
            }
        }

        if (alarmBadge != null)
        {
            alarmBadge.color = isAlarmActive
                ? new Color32(45, 10, 14, 230)
                : new Color32(15, 41, 30, 220);
        }

        // Thêm dòng này: bật/tắt còi báo động theo trạng thái alarm
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetAlarmSound(isAlarmActive);
        }
    }

    public void UpdateMissionProgress(int collectedData, int totalData, string objectiveNote)
    {
        if (missionText != null)
        {
            missionText.text = $"DỮ LIỆU MẬT: {collectedData} / {totalData}\nMỤC TIÊU: {objectiveNote}";
        }
    }

    public void ShowVictory()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        isPaused = false;
        Time.timeScale = 0f;

        SetPanelActive(hudPanel, false);
        SetPanelActive(pausePanel, false);
        SetPanelActive(victoryPanel, true);

        // Thêm dòng này: tắt báo động và phát nhạc thắng
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayVictory();
        }
    }

    public void ShowGameOver()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        isPaused = false;
        Time.timeScale = 0f;

        SetPanelActive(hudPanel, false);
        SetPanelActive(pausePanel, false);
        SetPanelActive(gameOverPanel, true);

        // Thêm dòng này: tắt báo động và phát nhạc thua
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGameOver();
        }
    }

    // --- HÀM GẮN CHO NÚT BẤM UI ---

    public void PauseGame()
    {
        if (isGameEnded) return;
        isPaused = true;
        Time.timeScale = 0f;
        SetPanelActive(pausePanel, true);
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        SetPanelActive(pausePanel, false);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}