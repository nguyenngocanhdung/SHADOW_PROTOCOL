using UnityEngine;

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