using UnityEngine;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
/// <summary>
/// Feeds the scripted pointer to the UI's input module while <see cref="PointerInput.IsScripted"/>.
/// Added to the EventSystem on demand; removed again when the mouse comes back.
/// </summary>
public class PointerBaseInput : UnityEngine.EventSystems.BaseInput
{
    public override bool mousePresent => true;
    public override Vector2 mousePosition => PointerInput.Position;
    public override Vector2 mouseScrollDelta => Vector2.zero;
    public override int touchCount => 0;
    public override bool GetMouseButton(int button) => PointerInput.GetButton(button);
    public override bool GetMouseButtonDown(int button) => PointerInput.GetButtonDown(button);
    public override bool GetMouseButtonUp(int button) => PointerInput.GetButtonUp(button);

    internal static void Attach(bool attach)
    {
        var system = UnityEngine.EventSystems.EventSystem.current;
        if (system == null) return;
        var module = system.GetComponent<UnityEngine.EventSystems.BaseInputModule>();
        if (module == null) return;
        var input = system.GetComponent<PointerBaseInput>();
        if (attach)
        {
            if (input == null) input = system.gameObject.AddComponent<PointerBaseInput>();
            module.inputOverride = input;
        }
        else if (input != null && module.inputOverride == input)
        {
            // The component stays: destroyed at the end of the frame, it would die under a take started in this same one.
            module.inputOverride = null;
        }
    }
}
#endif
