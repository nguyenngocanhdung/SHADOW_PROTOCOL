using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Tên Scene khi bấm Play")]
    [SerializeField] private string gameplaySceneName = "Gameplay_Test";

    public void PlayGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void ExitGame()
    {
        Debug.Log("Đã bấm thoát game!");
        Application.Quit();
    }
}