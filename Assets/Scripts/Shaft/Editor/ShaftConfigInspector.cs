using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

// ShaftConfig 的 Inspector 显示：只影响编辑器里的样子，不影响运行。

/// <summary>
/// 难度阶段逐个直接排列，展开多高就占多高（Unity 6 自带的列表有高度上限，超出会在列表内部滚动）。
/// 每个阶段下方有"删除此阶段"按钮，末尾"添加阶段"会复制最后一个阶段。
/// </summary>
[CustomEditor(typeof(ShaftConfig))]
public class ShaftConfigInspector : Editor
{
    private SerializedProperty stages;
    private VisualElement stageList;

    public override VisualElement CreateInspectorGUI()
    {
        stages = serializedObject.FindProperty("stages");

        var root = new VisualElement();
        root.Add(new PropertyField(serializedObject.FindProperty("platformsPerFloor")));

        var header = new Label("Stages");
        header.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.style.marginTop = 8;
        header.tooltip = "难度阶段，每个阶段从各自的起始层数开始生效，与排列顺序无关";
        root.Add(header);

        stageList = new VisualElement();
        root.Add(stageList);
        root.Add(new Button(AddStage) { text = "添加阶段" });

        // 撤销等操作改变阶段数量时重建
        root.TrackPropertyValue(stages.FindPropertyRelative("Array.size"), _ => RebuildStages());
        RebuildStages();
        return root;
    }

    private void RebuildStages()
    {
        serializedObject.Update();
        stageList.Clear();
        for (int i = 0; i < stages.arraySize; i++)
        {
            int index = i;
            var stage = new PropertyField(stages.GetArrayElementAtIndex(i));
            stage.Bind(serializedObject);
            stageList.Add(stage);

            var remove = new Button(() => RemoveStage(index)) { text = "删除此阶段" };
            remove.style.alignSelf = Align.FlexEnd;
            remove.style.marginBottom = 6;
            stageList.Add(remove);
        }
    }

    private void AddStage()
    {
        stages.arraySize++;
        serializedObject.ApplyModifiedProperties();
        RebuildStages();
    }

    private void RemoveStage(int index)
    {
        stages.DeleteArrayElementAtIndex(index);
        serializedObject.ApplyModifiedProperties();
        RebuildStages();
    }
}

/// <summary>每个阶段显示为可折叠的一块，标题为"第 X 层起"。</summary>
[CustomPropertyDrawer(typeof(ShaftConfig.Stage))]
public class ShaftStageDrawer : PropertyDrawer
{
    private static readonly string[] Fields = { "startFloor", "riseSpeed", "gapMin", "gapMax", "platforms" };

    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        var foldout = new Foldout { value = true };

        SerializedProperty startFloor = property.FindPropertyRelative("startFloor");
        foldout.text = Title(startFloor);
        foldout.TrackPropertyValue(startFloor, p => foldout.text = Title(p));

        foreach (string field in Fields)
            foldout.Add(new PropertyField(property.FindPropertyRelative(field)));
        return foldout;
    }

    private static string Title(SerializedProperty startFloor) => $"第 {startFloor.intValue} 层起";
}

/// <summary>平台权重占一行：左边拖平台 prefab，右边填权重。</summary>
[CustomPropertyDrawer(typeof(ShaftConfig.PlatformWeight))]
public class ShaftPlatformWeightDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };

        var prefab = new ObjectField { objectType = typeof(GameObject), allowSceneObjects = false };
        prefab.style.flexGrow = 1;
        prefab.BindProperty(property.FindPropertyRelative("prefab"));

        var weight = new FloatField();
        weight.style.width = 60;
        weight.style.marginLeft = 4;
        weight.BindProperty(property.FindPropertyRelative("weight"));
        weight.RegisterValueChangedCallback(e => { if (e.newValue < 0f) weight.value = 0f; });

        row.Add(prefab);
        row.Add(weight);
        return row;
    }
}
