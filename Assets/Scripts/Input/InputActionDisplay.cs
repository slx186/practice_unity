using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

/// <summary>从输入配置读取界面上要显示的按键名。</summary>
public static class InputActionDisplay
{
    public static string Keyboard(InputAction action)
    {
        if (action == null) return string.Empty;

        var bindings = action.bindings;
        for (int index = 0; index < bindings.Count; index++)
        {
            InputBinding binding = bindings[index];
            if (binding.isComposite)
            {
                string display = KeyboardComposite(action, index);
                if (display.Length > 0) return display;
            }
            else if (!binding.isPartOfComposite && IsKeyboard(binding))
            {
                return action.GetBindingDisplayString(index);
            }
        }

        return string.Empty;
    }

    private static string KeyboardComposite(InputAction action, int index)
    {
        var bindings = action.bindings;
        var parts = new List<string>();
        var directions = new string[4];
        bool singleCharacters = true;

        for (int partIndex = index + 1; partIndex < bindings.Count && bindings[partIndex].isPartOfComposite; partIndex++)
        {
            InputBinding part = bindings[partIndex];
            if (!IsKeyboard(part)) return string.Empty;

            string display = action.GetBindingDisplayString(partIndex);
            parts.Add(display);
            singleCharacters &= display.Length == 1;

            // 四向单键按常用的上、左、下、右顺序显示，例如 WASD。
            switch (part.name?.ToLowerInvariant())
            {
                case "up": directions[0] = display; break;
                case "left": directions[1] = display; break;
                case "down": directions[2] = display; break;
                case "right": directions[3] = display; break;
            }
        }

        if (singleCharacters && parts.Count == directions.Length && Array.TrueForAll(directions, key => key != null))
            return string.Concat(directions);

        return string.Join(singleCharacters ? "" : "/", parts);
    }

    private static bool IsKeyboard(InputBinding binding)
    {
        string path = binding.effectivePath;
        if (string.IsNullOrEmpty(path)) return false;

        string layout = InputControlPath.TryGetDeviceLayout(path);
        return layout != null && InputSystem.IsFirstLayoutBasedOnSecond(layout, nameof(UnityEngine.InputSystem.Keyboard));
    }
}
