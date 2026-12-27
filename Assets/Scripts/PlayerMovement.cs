using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Animator animator;

    private Vector2 movement;
    private Vector2 lastMoveDirection = Vector2.down;
    private string currentAnimation;
   
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }
    private void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        movement = new Vector2(moveX, moveY);
        movement = movement.normalized;
        if (movement != Vector2.zero)
        {
            lastMoveDirection = movement;
        }
        UpdateAnimation();
    }
    private void FixedUpdate()
    {
        rb.linearVelocity = movement * moveSpeed;
    }

    /// <summary>
    /// Dừng nhân vật ngay lập tức (xoá input, vận tốc) và chuyển về animation Idle.
    /// Gọi trước khi tắt script này (vd: mở Terminal) vì khi bị disable, Update/FixedUpdate
    /// không còn chạy nên vận tốc cũ của Rigidbody2D sẽ giữ nguyên và nhân vật bị trôi.
    /// </summary>
    public void StopMovement()
    {
        movement = Vector2.zero;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (animator != null)
        {
            UpdateAnimation();
        }
    }
    private string GetDirectionName(Vector2 direction)
    {
        int x = Mathf.RoundToInt(direction.x);
        int y = Mathf.RoundToInt(direction.y);

        if (x == 0 && y < 0)
            return "South";

        if (x == 0 && y > 0)
            return "North";

        if (x > 0 && y == 0)
            return "East";

        if (x < 0 && y == 0)
            return "West";

        if (x > 0 && y > 0)
            return "NorthEast";

        if (x < 0 && y > 0)
            return "NorthWest";

        if (x > 0 && y < 0)
            return "SouthEast";

        if (x < 0 && y < 0)
            return "SouthWest";

        return "South";
    }
    private void UpdateAnimation()
    {
        bool isMoving = movement != Vector2.zero;

        Vector2 direction = isMoving ? movement : lastMoveDirection;

        string directionName = GetDirectionName(direction);

        string animationName;

        if (isMoving)
        {
            animationName = "Player_Walk_" + directionName;
        }
        else
        {
            animationName = "Player_Idle_" + directionName;
        }

        if (currentAnimation != animationName)
        {
            animator.Play(animationName);
            currentAnimation = animationName;
        }
    }
}

