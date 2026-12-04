using UnityEngine;
using UnityEngine.UI;

/// <summary>层数显示：把 ShaftGame 的当前层数写到文字上。字体、字号、位置以 ShaftHUD prefab 里摆的为准。</summary>
[RequireComponent(typeof(Text))]
public class ShaftFloorLabel : MonoBehaviour
{
    [SerializeField] private ShaftGame game;
    [Tooltip("显示格式，{0} 处替换为层数")]
    [SerializeField] private string format = "第 {0} 层";

    private Text label;

    private void Awake()
    {
        label = GetComponent<Text>();
    }

    private void OnEnable()
    {
        game.FloorChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        game.FloorChanged -= Refresh;
    }

    private void Refresh()
    {
        label.text = string.Format(format, game.Floor);
    }
}
