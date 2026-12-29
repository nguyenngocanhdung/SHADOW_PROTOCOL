
using UnityEngine;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private RectTransform healthBarFill;

    private void Awake()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }
    }

    private void Update()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (playerHealth == null || healthBarFill == null || playerHealth.MaxHealth <= 0)
        {
            return;
        }

        float healthPercent =
            (float)playerHealth.CurrentHealth / playerHealth.MaxHealth;

        healthPercent = Mathf.Clamp01(healthPercent);

        healthBarFill.localScale = new Vector3(
            healthPercent,
            1f,
            1f
        );
    }
}

