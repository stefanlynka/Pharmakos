using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets the Game view to a fixed resolution (adding it to the size list if needed), so recordings come out at that
/// size whatever the window: GameViewSize.Set(2560, 1440). Used by the shorts pipeline (Tools/Shorts/README.md) to
/// record at 1440p, which leaves room to crop a sharp 9:16 frame out of the 16:9 game.
/// </summary>
public static class GameViewSize
{
    static readonly Type GameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
    static readonly Type SizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
    static readonly Type SizeType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
    static readonly Type SizeKindType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");

    public static string Current => $"{UnityEngine.Screen.width}x{UnityEngine.Screen.height}";

    /// <summary>Selects width x height in the Game view (adding a fixed-resolution entry if there is none).</summary>
    public static string Set(int width, int height)
    {
        object group = CurrentGroup();
        int index = Find(group, width, height);
        if (index < 0)
        {
            object kind = Enum.Parse(SizeKindType, "FixedResolution");
            object size = Activator.CreateInstance(SizeType, kind, width, height, $"Capture {width}x{height}");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            index = Find(group, width, height);
        }
        EditorWindow window = EditorWindow.GetWindow(GameViewType, false, null, false);
        PropertyInfo selected = GameViewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        selected.SetValue(window, index, null);
        window.Repaint();
        return $"selected {width}x{height} (index {index})";
    }

    static object CurrentGroup()
    {
        object sizes = typeof(ScriptableSingleton<>).MakeGenericType(SizesType).GetProperty("instance").GetValue(null, null);
        object groupType = SizesType.GetProperty("currentGroupType").GetValue(sizes, null);
        return SizesType.GetMethod("GetGroup").Invoke(sizes, new[] { groupType });
    }

    static int Find(object group, int width, int height)
    {
        Type groupType = group.GetType();
        int count = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
        MethodInfo get = groupType.GetMethod("GetGameViewSize");
        for (int i = 0; i < count; i++)
        {
            object size = get.Invoke(group, new object[] { i });
            string kind = SizeType.GetProperty("sizeType").GetValue(size, null).ToString();
            int w = (int)SizeType.GetProperty("width").GetValue(size, null);
            int h = (int)SizeType.GetProperty("height").GetValue(size, null);
            if (kind == "FixedResolution" && w == width && h == height) return i;
        }
        return -1;
    }
}
