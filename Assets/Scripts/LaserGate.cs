using UnityEngine;

public class LaserGate : MonoBehaviour
{
    [Header("Gate State")]
    [SerializeField] private bool startsOpen = false;

    private Collider2D[] gateColliders;
    private SpriteRenderer[] gateRenderers;
    private Animator[] gateAnimators;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        gateColliders = GetComponentsInChildren<Collider2D>(true);
        gateRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        gateAnimators = GetComponentsInChildren<Animator>(true);

        SetGateOpen(startsOpen);
    }

    public void OpenGate()
    {
        SetGateOpen(true);
    }

    public void CloseGate()
    {
        SetGateOpen(false);
    }

    public void ToggleGate()
    {
        SetGateOpen(!IsOpen);
    }

    private void SetGateOpen(bool open)
    {
        IsOpen = open;

        if (gateColliders != null)
        {
            foreach (Collider2D col in gateColliders)
            {
                if (col != null) col.enabled = !open;
            }
        }

        if (gateRenderers != null)
        {
            foreach (SpriteRenderer sr in gateRenderers)
            {
                if (sr != null) sr.enabled = !open;
            }
        }

        if (gateAnimators != null)
        {
            foreach (Animator anim in gateAnimators)
            {
                if (anim != null) anim.enabled = !open;
            }
        }
    }
}
