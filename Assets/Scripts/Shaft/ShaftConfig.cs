using System;
using UnityEngine;

/// <summary>
/// "是男人就下100层"的玩法数值：只放无法在场景里直接摆出来的节奏参数。
/// 场地大小、尖刺、平台尺寸与效果等都以场景和 prefab 里摆放的为准，不在这里配置。
/// 难度按层数分阶段：到达某阶段的起始层数后，平台的上升速度、间距、出现权重切换为该阶段的数值。
/// </summary>
[CreateAssetMenu(menuName = "Shaft/Shaft Config", fileName = "ShaftConfig")]
public class ShaftConfig : ScriptableObject
{
    [Serializable]
    public struct PlatformWeight
    {
        public GameObject prefab;
        [Min(0f)] public float weight;
    }

    [Serializable]
    public class Stage
    {
        [Tooltip("到达这一层后启用本阶段")]
        [Min(1)] public int startFloor = 1;
        [Tooltip("平台层上升速度（单位/秒）")]
        [Min(0f)] public float riseSpeed = 1.5f;
        [Tooltip("新平台与上一块平台的最小竖直间距（单位）")]
        [Min(0f)] public float gapMin = 1.6f;
        [Tooltip("新平台与上一块平台的最大竖直间距（单位）")]
        [Min(0f)] public float gapMax = 2.4f;
        [Tooltip("本阶段会出现的平台及出现权重，按权重比例随机；不在列表里的平台本阶段不出现")]
        public PlatformWeight[] platforms;

        public float PickGap() => UnityEngine.Random.Range(gapMin, gapMax);

        /// <summary>按权重随机取一个平台 prefab。</summary>
        public GameObject PickPlatform()
        {
            float total = 0f;
            foreach (PlatformWeight p in platforms) total += p.weight;
            float roll = UnityEngine.Random.Range(0f, total);
            foreach (PlatformWeight p in platforms)
            {
                if (roll < p.weight) return p.prefab;
                roll -= p.weight;
            }
            return platforms[platforms.Length - 1].prefab;
        }
    }

    [Tooltip("平台每升过几块算下了一层")]
    [Min(1)] public int platformsPerFloor = 3;
    [Tooltip("难度阶段，每个阶段从各自的起始层数开始生效，与列表顺序无关")]
    public Stage[] stages;

    /// <summary>取当前层数所处的阶段：起始层数不超过当前层数的阶段中，起始层数最大的那个。</summary>
    public Stage StageAt(int floor)
    {
        Stage result = null;
        foreach (Stage s in stages)
        {
            if (s.startFloor <= floor && (result == null || s.startFloor > result.startFloor))
                result = s;
        }
        return result ?? stages[0];
    }
}
