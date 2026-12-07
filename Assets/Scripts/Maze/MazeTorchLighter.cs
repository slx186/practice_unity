using System.Collections.Generic;
using UnityEngine;

/// <summary>记录交互范围内的火把，按住交互键时锁定移动并累计进度。</summary>
[RequireComponent(typeof(PlayerInputController))]
[DefaultExecutionOrder(-1)]
public class MazeTorchLighter : MonoBehaviour
{
    private readonly List<MazeTorch> nearby = new List<MazeTorch>();
    private PlayerInputController input;
    private MazeTorch lightingTarget;

    public MazeTorch Target
    {
        get
        {
            for (int i = 0; i < nearby.Count; i++)
            {
                MazeTorch torch = nearby[i];
                if (torch != null && torch.isActiveAndEnabled && !torch.IsLit)
                    return torch;
            }
            return null;
        }
    }
    public bool IsLighting => lightingTarget != null && input.InteractHeld;
    public float Progress { get; private set; }

    private void Awake()
    {
        input = GetComponent<PlayerInputController>();
    }

    private void Update()
    {
        MazeTorch target = Target;
        if (!input.InteractHeld || target == null)
        {
            CancelLighting();
            return;
        }

        if (lightingTarget != target)
        {
            Progress = 0f;
            lightingTarget = target;
        }

        input.MoveLocked = true;
        Progress = Mathf.Clamp01(Progress + Time.deltaTime / target.LightDuration);
        if (Progress < 1f) return;

        target.Ignite();
        CancelLighting();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger && other.TryGetComponent(out MazeTorch torch))
            nearby.Add(torch);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.isTrigger || !other.TryGetComponent(out MazeTorch torch)) return;

        nearby.Remove(torch);
        if (lightingTarget == torch)
            CancelLighting();
    }

    private void OnDisable()
    {
        CancelLighting();
    }

    private void CancelLighting()
    {
        lightingTarget = null;
        Progress = 0f;
        input.MoveLocked = false;
    }
}
