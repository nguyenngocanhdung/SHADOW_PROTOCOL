
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private GameObject gameOverPanel;

    public void ShowGameOver()
    {
        gameOverPanel.SetActive(true);
    }
    public void RetryGame()
    {
        Debug.Log("RETRY BUTTON CLICKED!");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
