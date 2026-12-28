using UnityEngine;

public class GateButton : MonoBehaviour, IInteractable
{
    [Header("Gate Targets")]
    [SerializeField] private LaserGate[] gatesToOpen;

    [Tooltip("Nếu chưa gán cổng cụ thể, nút sẽ tự tìm cổng đang đóng gần nhất trong scene.")]
    [SerializeField] private bool openNearestGateIfUnassigned = true;

    [Header("Behavior")]
    [SerializeField] private bool oneTimeUse = true;
    [SerializeField] private bool triggerOnStep = false;
    [SerializeField] private Color activatedColor = new Color(0.35f, 1f, 0.45f, 1f);

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private bool isActivated;

    public bool IsActivated => isActivated;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        // Giữ nút đứng yên ở frame 0 khi chưa bấm
        if (animator != null)
        {
            animator.speed = 0f;
            animator.Play(0, 0, 0f);
            animator.Update(0f);
        }
    }

    public void Interact()
    {
        if (oneTimeUse && isActivated)
        {
            return;
        }

        bool openedAny = false;

        if (gatesToOpen != null && gatesToOpen.Length > 0)
        {
            foreach (LaserGate gate in gatesToOpen)
            {
                if (gate != null && !gate.IsOpen)
                {
                    gate.OpenGate();
                    openedAny = true;
                }
            }
        }
        else if (openNearestGateIfUnassigned)
        {
            LaserGate nearest = FindNearestClosedGate();
            if (nearest != null)
            {
                nearest.OpenGate();
                openedAny = true;
            }
        }

        if (openedAny)
        {
            isActivated = true;

            if (animator != null)
            {
                animator.speed = 1f;
                animator.Play(0, 0, 0f);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = activatedColor;
            }
            AudioManager.Instance?.PlayInteract();
            Debug.Log($"[GateButton] {gameObject.name} activated!");
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggerOnStep) return;
        if (other.GetComponent<PlayerMovement>() == null) return;

        Interact();
    }

    private LaserGate FindNearestClosedGate()
    {
        LaserGate[] allGates = FindObjectsByType<LaserGate>(FindObjectsSortMode.None);
        LaserGate nearest = null;
        float bestDistSqr = float.PositiveInfinity;
        Vector2 origin = transform.position;

        foreach (LaserGate gate in allGates)
        {
            if (gate == null || gate.IsOpen) continue;

            float distSqr = ((Vector2)gate.transform.position - origin).sqrMagnitude;
            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                nearest = gate;
            }
        }

        return nearest;
    }
}
