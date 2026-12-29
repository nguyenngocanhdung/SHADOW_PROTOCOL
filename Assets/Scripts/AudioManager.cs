using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("2 Component Audio Source gắn trên object này")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource alarmSource;

    [Header("Các file âm thanh (Audio Clips)")]
    public AudioClip footstepClip;
    public AudioClip interactClip;
    public AudioClip alarmClip;
    public AudioClip victoryClip;
    public AudioClip gameOverClip;
    public AudioClip guardShootClip;
    public AudioClip guardLaserClip;
    public AudioClip uiClickClip;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        if (Instance == this)
        {
            BindAllUIButtonsInScene();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindAllUIButtonsInScene();
    }

    /// <summary>
    /// Tự động gắn tiếng click cho toàn bộ nút UI có sẵn trong scene (MainMenu, Victory, GameOver, Terminal...).
    /// Dùng chung cơ chế chống gắn trùng với các nút tạo runtime (Pause, Level Selector, 3 nút Mobile Panda Paw).
    /// </summary>
    public void BindAllUIButtonsInScene()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            AttachClickSound(buttons[i]);
        }
    }

    /// <summary>Gắn tiếng Click cho một Button UI bất kỳ (đảm bảo mỗi nút chỉ gắn đúng 1 lần).</summary>
    public static void AttachClickSound(Button button)
    {
        if (button == null) return;

        button.onClick.RemoveListener(PlayUIClickStatic);
        button.onClick.AddListener(PlayUIClickStatic);
    }

    private static void PlayUIClickStatic()
    {
        Instance?.PlayUIClick();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    // Các hàm gọi nhanh cho cả nhóm (TV1, TV3, TV4)
    public void PlayFootstep()
    {
        PlaySFX(footstepClip);
    }

    public void PlayInteract()
    {
        PlaySFX(interactClip);
    }

    public void PlayVictory()
    {
        SetAlarmSound(false);
        PlaySFX(victoryClip);
    }

    public void PlayGameOver()
    {
        SetAlarmSound(false);
        PlaySFX(gameOverClip);
    }

    public void PlayGuardShoot()
    {
        PlaySFX(guardShootClip);
    }

    public void PlayGuardLaser()
    {
        PlaySFX(guardLaserClip);
    }

    public void PlayUIClick()
    {
        PlaySFX(uiClickClip);
    }

    public void SetAlarmSound(bool isAlarmActive)
    {
        if (alarmSource == null || alarmClip == null) return;

        if (isAlarmActive)
        {
            if (!alarmSource.isPlaying || alarmSource.clip != alarmClip)
            {
                alarmSource.clip = alarmClip;
                alarmSource.loop = true;
                alarmSource.Play();
            }
        }
        else
        {
            if (alarmSource.isPlaying)
            {
                alarmSource.Stop();
            }
        }
    }
}
