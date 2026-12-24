
using UnityEngine;
using System;
using System.Collections.Generic;

public class AlarmSystem : MonoBehaviour
{
    [Header("Alarm Status")]
    public bool isAlarmActive = false;

    private HashSet<CameraDetection> detectingCameras =
        new HashSet<CameraDetection>();

    public event Action OnAlarmActivated;
    public event Action OnAlarmDeactivated;

    // Nhan trang thai phat hien tu tung Camera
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

    // Chi bao dong khi co it nhat mot Camera phat hien Player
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

    public void ActivateAlarm()
    {
        if (isAlarmActive)
            return;

        isAlarmActive = true;

        Debug.Log("ALARM: PLAYER DETECTED!");

        OnAlarmActivated?.Invoke();
    }

    public void DeactivateAlarm()
    {
        if (!isAlarmActive)
            return;

        isAlarmActive = false;

        Debug.Log("ALARM: PLAYER SAFE!");

        OnAlarmDeactivated?.Invoke();
    }

    public bool IsAlarmActive()
    {
        return isAlarmActive;
    }

    public void ResetAlarm()
    {
        detectingCameras.Clear();
        DeactivateAlarm();
    }

    // Xoa Camera neu no bi huy khoi Scene
    public void RemoveCamera(CameraDetection camera)
    {
        if (camera == null)
            return;

        detectingCameras.Remove(camera);
        UpdateAlarmStatus();
    }
}
