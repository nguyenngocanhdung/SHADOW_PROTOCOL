
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private GameObject gameOverPanel;

    public void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("GameOverPanel is not assigned!");
        }
    }
    public void RetryGame()
    {
        Debug.Log("RETRY BUTTON CLICKED!");

        Time.timeScale = 1f; // phòng trường hợp game từng bị tạm dừng

        // Tải lại theo tên scene (không phụ thuộc thứ tự buildIndex nếu bạn sắp xếp lại Build Settings)
        Scene activeScene = SceneManager.GetActiveScene();

        if (!Application.CanStreamedLevelBeLoaded(activeScene.name))
        {
            Debug.LogError($"Cannot retry: scene '{activeScene.name}' is not in Build Settings! " +
                           "Hãy thêm scene vào File > Build Profiles (Build Settings) > Scenes In Build.");
            return;
        }

        SceneManager.LoadScene(activeScene.name);
    }
}
