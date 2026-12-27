using UnityEngine;

/// <summary>
/// The mouse, for game code: read the pointer here, not from <see cref="Input"/>.
/// Release builds pass straight through to <see cref="Input"/>. In the editor and dev builds a
/// scripted pointer (Dev/ClipDirector, for recording clips) can stand in for the real mouse;
/// UI follows it too, through <see cref="PointerBaseInput"/> on the EventSystem.
/// </summary>
public static class PointerInput
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>True while a scripted pointer stands in for the mouse.</summary>
    public static bool IsScripted { get; private set; }

    static Vector3 scriptedPosition;
    // Frame the scripted left button went down / came up. Presses and releases take effect on the
    // next frame, so every script sees the whole frame the same, whatever its update order.
    static int downFrame = int.MaxValue;
    static int upFrame = -1;
    static int rightFrame = -1; // a scripted right click lasts one frame

    public static Vector3 Position => IsScripted ? scriptedPosition : Input.mousePosition;

    public static bool GetButton(int button) =>
        IsScripted ? button == 0 && Time.frameCount >= downFrame && (upFrame < downFrame || Time.frameCount < upFrame)
                   : Input.GetMouseButton(button);

    public static bool GetButtonDown(int button) =>
        IsScripted ? (button == 0 && Time.frameCount == downFrame) || (button == 1 && Time.frameCount == rightFrame)
                   : Input.GetMouseButtonDown(button);

    public static bool GetButtonUp(int button) =>
        IsScripted ? button == 0 && Time.frameCount == upFrame : Input.GetMouseButtonUp(button);

    /// <summary>Hands the pointer to a script (true) or back to the mouse (false).</summary>
    public static void SetScripted(bool scripted)
    {
        if (IsScripted == scripted) return;
        IsScripted = scripted;
        downFrame = int.MaxValue;
        upFrame = -1;
        scriptedPosition = Input.mousePosition;
        PointerBaseInput.Attach(scripted);
    }

    public static void ScriptMove(Vector2 screenPosition) => scriptedPosition = screenPosition;

    /// <summary>The left button goes down on the next frame.</summary>
    public static void ScriptPress()
    {
        if (ScriptedHeld) return;
        downFrame = Time.frameCount + 1;
    }

    /// <summary>The left button comes up on the next frame.</summary>
    public static void ScriptRelease()
    {
        if (!ScriptedHeld) return;
        upFrame = Mathf.Max(Time.frameCount + 1, downFrame + 1);
    }

    /// <summary>A right click on the next frame, for code that polls <see cref="GetButtonDown"/> (UI events only see the left button).</summary>
    public static void ScriptRightClick() => rightFrame = Time.frameCount + 1;

    /// <summary>True from a press until its release, counting ones that land next frame.</summary>
    public static bool ScriptedHeld => downFrame != int.MaxValue && upFrame < downFrame;
#else
    public static Vector3 Position => Input.mousePosition;
    public static bool GetButton(int button) => Input.GetMouseButton(button);
    public static bool GetButtonDown(int button) => Input.GetMouseButtonDown(button);
    public static bool GetButtonUp(int button) => Input.GetMouseButtonUp(button);
#endif
}
