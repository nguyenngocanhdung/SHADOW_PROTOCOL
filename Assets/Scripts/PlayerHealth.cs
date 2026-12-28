
using UnityEngine;
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    private int currentHealth;
    public int CurrentHealth
    {
        get { return currentHealth; }
    }
    public int MaxHealth
    {
        get { return maxHealth; }
    }
    private bool isDead = false;
    [SerializeField] private GameOverUI gameOverUI;
    private void Awake()
    {
        currentHealth = maxHealth;
    }
    public void TakeDamage(int damage)
    {
        if (damage <= 0)
        {
            return;
        }
        if (isDead)
        {
            return;
        }
        currentHealth -= damage;
        if (currentHealth < 0)
        {
            currentHealth = 0;
        }
        Debug.Log("Player Health: " + currentHealth);
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    private void Die()
    {
        isDead = true;
        // Dừng di chuyển của KAI
        PlayerMovement playerMovement = GetComponent<PlayerMovement>();

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        // Dừng vận tốc của Rigidbody2D
        Rigidbody2D rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        if (gameOverUI != null)
        {
            gameOverUI.ShowGameOver();
        }
        AudioManager.Instance?.PlayGameOver();
        Debug.Log("KAI has died!");
    }

}

