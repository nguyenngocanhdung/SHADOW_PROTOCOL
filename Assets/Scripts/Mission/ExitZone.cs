
using UnityEngine;

public class ExitZone : MonoBehaviour
{
    [SerializeField] private MissionManager missionManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerMovement player = other.GetComponent<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        if (missionManager != null)
        {
            missionManager.CompleteMission();
        }
        else
        {
            Debug.LogWarning("MissionManager is not assigned!");
        }
    }
}

