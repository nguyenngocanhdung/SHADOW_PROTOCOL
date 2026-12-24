
using UnityEngine;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private RectTransform healthBarFill;

    private void Update()
    {
        if (playerHealth == null || healthBarFill == null)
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

