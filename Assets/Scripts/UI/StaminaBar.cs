using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 体力条：按体力比例横向缩放填充条（填充条的 Pivot X 设为 0，从左往右缩），力竭时换颜色。
/// 条的位置、大小、底色以场景里摆的为准。
/// </summary>
public class StaminaBar : MonoBehaviour
{
    [SerializeField] private CharacterStamina stamina;
    [Tooltip("填充条（Pivot X = 0）")]
    [SerializeField] private Image fill;
    [SerializeField] private Color normalColor = new Color(0.95f, 0.8f, 0.3f);
    [Tooltip("力竭（不能冲刺）时的颜色")]
    [SerializeField] private Color exhaustedColor = new Color(0.75f, 0.25f, 0.2f);

    private void Update()
    {
        fill.rectTransform.localScale = new Vector3(stamina.Normalized, 1f, 1f);
        fill.color = stamina.IsExhausted ? exhaustedColor : normalColor;
    }
}
