using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Animator animator;

    private Vector2 movement;
    private Vector2 lastMoveDirection = Vector2.down;
    private string currentAnimation;

    // Theo dõi phím bấm sau cùng để đảo hướng (A<->D, W<->S) luôn ăn ngay, không bị khựng về 0
    private int lastHorizontalDir;
    private int lastVerticalDir;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }

    private void OnEnable()
    {
        lastHorizontalDir = 0;
        lastVerticalDir = 0;
        currentAnimation = null;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        movement = PlatformInput.IsMobile
            ? MobileControlsUI.JoystickInput
            : ReadMoveInput();

        if (movement.sqrMagnitude > 1f)
        {
            movement.Normalize();
        }

        if (movement != Vector2.zero)
        {
            lastMoveDirection = movement;
        }

        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        rb.linearVelocity = movement * moveSpeed;
    }

    private Vector2 ReadMoveInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null)
        {
            return Vector2.zero;
        }

        bool left = kb.aKey.isPressed || kb.leftArrowKey.isPressed;
        bool right = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
        bool down = kb.sKey.isPressed || kb.downArrowKey.isPressed;
        bool up = kb.wKey.isPressed || kb.upArrowKey.isPressed;

        if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) lastHorizontalDir = -1;
        if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) lastHorizontalDir = 1;
        if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) lastVerticalDir = -1;
        if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) lastVerticalDir = 1;

        float x = (left && right) ? lastHorizontalDir : (right ? 1f : (left ? -1f : 0f));
        float y = (down && up) ? lastVerticalDir : (up ? 1f : (down ? -1f : 0f));

        return new Vector2(x, y);
    }

    /// <summary>
    /// Dừng nhân vật ngay lập tức (xoá input, vận tốc) và chuyển về animation Idle.
    /// Gọi trước khi tắt script này (vd: mở Terminal) vì khi bị disable, Update/FixedUpdate
    /// không còn chạy nên vận tốc cũ của Rigidbody2D sẽ giữ nguyên và nhân vật bị trôi.
    /// </summary>
    public void StopMovement()
    {
        movement = Vector2.zero;
        lastHorizontalDir = 0;
        lastVerticalDir = 0;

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
        if (direction.sqrMagnitude < 0.0001f)
            return "South";

        // Chia đều 8 cung 45° bằng Atan2 -> kể cả khi kéo Joystick nhẹ (< 50%) trên Android nhân vật vẫn quay đúng hướng
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;

        int octant = Mathf.RoundToInt(angle / 45f) % 8;
        switch (octant)
        {
            case 0: return "East";
            case 1: return "NorthEast";
            case 2: return "North";
            case 3: return "NorthWest";
            case 4: return "West";
            case 5: return "SouthWest";
            case 6: return "South";
            case 7: return "SouthEast";
            default: return "South";
        }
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

