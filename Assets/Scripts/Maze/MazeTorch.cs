using System;
using UnityEngine;

/// <summary>火把只点燃一次，点燃后显示火焰和灯光并发出事件。</summary>
public class MazeTorch : MonoBehaviour
{
    [Min(0.1f)]
    [SerializeField] private float lightDuration = 1f;
    [SerializeField] private GameObject litVisuals;
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private SightTint sightTint;

    public bool IsLit { get; private set; }
    public float LightDuration => lightDuration;
    public Transform PromptAnchor => promptAnchor;

    public event Action<MazeTorch> Lit;

    private void Awake()
    {
        litVisuals.SetActive(false);
    }

    public void Ignite()
    {
        if (IsLit) return;

        IsLit = true;
        sightTint.AlwaysVisible = true;
        litVisuals.SetActive(true);
        Lit?.Invoke(this);
    }
}
