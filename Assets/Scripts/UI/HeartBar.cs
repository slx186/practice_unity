using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 心形血条：每颗心 = 2 点血（半颗心 = 1 点）。
/// 场景里摆一颗心作为样板（含底图和填充图），运行时按角色最大血量复制出对应数量的心，
/// 用填充图的 Fill Amount 表示满心 / 半心 / 空心。心的样式、大小、间距都以场景里摆的为准。
/// </summary>
public class HeartBar : MonoBehaviour
{
    private const int HealthPerHeart = 2;

    [SerializeField] private CharacterHealth health;
    [Tooltip("样板心里的填充图（Image Type = Filled），样板心本身作为第 1 颗心")]
    [SerializeField] private Image heartFillTemplate;

    private readonly List<Image> fills = new List<Image>();

    private void Awake()
    {
        Transform heart = heartFillTemplate.transform.parent;
        int fillIndex = heartFillTemplate.transform.GetSiblingIndex();
        int hearts = Mathf.CeilToInt(health.MaxHealth / (float)HealthPerHeart);

        fills.Add(heartFillTemplate);
        for (int i = 1; i < hearts; i++)
        {
            Transform copy = Instantiate(heart, heart.parent);
            fills.Add(copy.GetChild(fillIndex).GetComponent<Image>());
        }
    }

    private void OnEnable()
    {
        health.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        health.Changed -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < fills.Count; i++)
        {
            int inThisHeart = Mathf.Clamp(health.Current - i * HealthPerHeart, 0, HealthPerHeart);
            fills[i].fillAmount = inThisHeart / (float)HealthPerHeart;
        }
    }
}
