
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
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
