
using UnityEngine;
using TMPro;

public class AlarmUI : MonoBehaviour
{
    [Header("Alarm System")]
    public AlarmSystem alarmSystem;

    [Header("UI References")]
    public TMP_Text alarmWarning;
    public TMP_Text alarmSubtitle;

    [Header("Blink Settings")]
    public bool enableBlink = true;
    public float blinkSpeed = 3f;

    private Color warningOriginalColor;
    private Color subtitleOriginalColor;

    void OnEnable()
    {
        if (alarmSystem != null)
        {
            alarmSystem.OnAlarmActivated += ShowAlarm;
            alarmSystem.OnAlarmDeactivated += HideAlarm;
        }
    }

    void Start()
    {
        if (alarmWarning != null)
            warningOriginalColor = alarmWarning.color;

        if (alarmSubtitle != null)
            subtitleOriginalColor = alarmSubtitle.color;

        if (alarmSystem != null && alarmSystem.isAlarmActive)
        {
            ShowAlarm();
        }
        else
        {
            HideAlarm();
        }
    }

    void Update()
    {
        if (!enableBlink || alarmWarning == null)
            return;

        if (!alarmWarning.gameObject.activeSelf)
            return;

        // Hieu ung nhap nhay nhe
        float alpha =
            0.65f + Mathf.PingPong(
                Time.time * blinkSpeed,
                0.35f
            );

        Color warningColor = warningOriginalColor;
        warningColor.a = alpha;

        alarmWarning.color = warningColor;

        if (alarmSubtitle != null)
        {
            Color subtitleColor = subtitleOriginalColor;
            subtitleColor.a = alpha;

            alarmSubtitle.color = subtitleColor;
        }
    }

    public void ShowAlarm()
    {
        if (alarmWarning != null)
            alarmWarning.gameObject.SetActive(true);

        if (alarmSubtitle != null)
            alarmSubtitle.gameObject.SetActive(true);

        Debug.Log("ALARM UI: HIEN CANH BAO!");
    }

    public void HideAlarm()
    {
        if (alarmWarning != null)
            alarmWarning.gameObject.SetActive(false);

        if (alarmSubtitle != null)
            alarmSubtitle.gameObject.SetActive(false);

        Debug.Log("ALARM UI: AN CANH BAO!");
    }

    void OnDisable()
    {
        if (alarmSystem != null)
        {
            alarmSystem.OnAlarmActivated -= ShowAlarm;
            alarmSystem.OnAlarmDeactivated -= HideAlarm;
        }
    }
}
