
using UnityEngine;

public class MissionManager : MonoBehaviour
{
    [Header("Mission Progress")]
    public bool dataExtracted = false;
    public bool missionCompleted = false;


    public bool CompleteDataExtraction()
    {
        if (dataExtracted)
        {
            Debug.Log("DATA ALREADY EXTRACTED!");
            return false;
        }

        dataExtracted = true;

        Debug.Log("MISSION OBJECTIVE COMPLETED: DATA EXTRACTED!");

        return true;
    }

    public void CompleteMission()
    {
        if (missionCompleted)
        {
            Debug.Log("MISSION ALREADY COMPLETED!");
            return;
        }

        if (!dataExtracted)
        {
            Debug.LogWarning("CANNOT COMPLETE MISSION: DATA NOT EXTRACTED!");
            return;
        }

        missionCompleted = true;

        Debug.Log("MISSION COMPLETED! KAI ESCAPED SUCCESSFULLY!");
    }

}

