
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
    public bool IsDead => isDead;

    private bool isDead = false;
    private bool isInvulnerable = false;

    [SerializeField] private GameOverUI gameOverUI;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (gameOverUI == null)
        {
            gameOverUI = FindFirstObjectByType<GameOverUI>(FindObjectsInactive.Include);
        }
    }

    public void SetInvulnerable(bool value)
    {
        isInvulnerable = value;
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || isDead || isInvulnerable)
        {
            return;
        }

        MissionManager missionManager = FindFirstObjectByType<MissionManager>();
        if (missionManager != null && missionManager.missionCompleted)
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

        // Đóng Terminal nếu đang mở
        TerminalUI terminalUI = FindFirstObjectByType<TerminalUI>(FindObjectsInactive.Include);
        if (terminalUI != null && terminalUI.IsOpen)
        {
            terminalUI.CloseTerminal();
        }

        // Khóa tương tác (E/Q) và ẩn prompt
        InteractionController interaction = GetComponent<InteractionController>();
        if (interaction != null)
        {
            interaction.DisableInteraction();
        }

        // Dừng di chuyển của KAI
        PlayerMovement playerMovement = GetComponent<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.StopMovement();
            playerMovement.enabled = false;
        }

        // Dừng vận tốc của Rigidbody2D
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        // Dừng toàn bộ Guard và xóa đạn đang bay
        GuardAI.FreezeAllGuards();

        if (gameOverUI == null)
        {
            gameOverUI = FindFirstObjectByType<GameOverUI>(FindObjectsInactive.Include);
        }

        if (gameOverUI != null)
        {
            gameOverUI.ShowGameOver();
        }

        AudioManager.Instance?.PlayGameOver();
        Debug.Log("KAI has died!");
    }
}

