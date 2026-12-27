
using UnityEngine;
using System;
using System.Collections.Generic;

public class AlarmSystem : MonoBehaviour
{
    // ==================================
    // SINGLETON
    // ==================================

    public static AlarmSystem Instance { get; private set; }

    [Header("Alarm Status")]
    public bool isAlarmActive = false;

    private HashSet<CameraDetection> detectingCameras =
        new HashSet<CameraDetection>();

    public event Action OnAlarmActivated;
    public event Action OnAlarmDeactivated;

    // ==================================
    // AWAKE
    // ==================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "Da ton tai mot AlarmSystem khac trong Scene!",
                this
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // ==================================
    // TRIGGER ALARM
    // ==================================

    public void TriggerAlarm(Vector3 playerPosition)
    {
        if (!isAlarmActive)
        {
            ActivateAlarm();
        }

        Debug.Log(
            "ALARM: PLAYER DETECTED AT " + playerPosition
        );
    }

    // ==================================
    // CAMERA DETECTION
    // ==================================

    public void SetCameraDetection(
        CameraDetection camera,
        bool detected)
    {
        if (camera == null)
            return;

        if (detected)
        {
            detectingCameras.Add(camera);
        }
        else
        {
            detectingCameras.Remove(camera);
        }

        UpdateAlarmStatus();
    }

    // ==================================
    // UPDATE ALARM STATUS
    // ==================================

    private void UpdateAlarmStatus()
    {
        bool shouldAlarm = detectingCameras.Count > 0;

        if (shouldAlarm && !isAlarmActive)
        {
            ActivateAlarm();
        }
        else if (!shouldAlarm && isAlarmActive)
        {
            DeactivateAlarm();
        }
    }

    // ==================================
    // ACTIVATE ALARM
    // ==================================

    public void ActivateAlarm()
    {
        if (isAlarmActive)
            return;

        isAlarmActive = true;

        Debug.Log("ALARM: PLAYER DETECTED!");

        OnAlarmActivated?.Invoke();
    }

    // ==================================
    // DEACTIVATE ALARM
    // ==================================

    public void DeactivateAlarm()
    {
        if (!isAlarmActive)
            return;

        isAlarmActive = false;

        Debug.Log("ALARM: PLAYER SAFE!");

        OnAlarmDeactivated?.Invoke();
    }

    // ==================================
    // CHECK ALARM
    // ==================================

    public bool IsAlarmActive()
    {
        return isAlarmActive;
    }

    // ==================================
    // RESET ALARM
    // ==================================

    public void ResetAlarm()
    {
        detectingCameras.Clear();

        DeactivateAlarm();
    }

    // ==================================
    // REMOVE CAMERA
    // ==================================

    public void RemoveCamera(CameraDetection camera)
    {
        if (camera == null)
            return;

        detectingCameras.Remove(camera);

        UpdateAlarmStatus();
    }

    // ==================================
    // CLEANUP
    // ==================================

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
