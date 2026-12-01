#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary>
/// F5 in capture mode: a slow eased push-in on the combat camera (and the cameras stacked on it), for trailer shots.
/// Press again to ease back. The authored camera transform is restored exactly.
/// </summary>
public class CapturePushIn : MonoBehaviour
{
    const float Duration = 6f;
    const float Distance = 0.12f;   // fraction of the camera's distance to the board centre

    static CapturePushIn instance;

    Transform cam;
    Vector3 startPos;
    Vector3 endPos;
    float t;
    int direction;

    public static void Toggle()
    {
        if (instance == null)
        {
            Camera main = Camera.main;
            if (main == null) { Debug.Log("Capture mode: no main camera"); return; }
            instance = new GameObject("CapturePushIn").AddComponent<CapturePushIn>();
            instance.cam = main.transform;
            instance.startPos = main.transform.position;
            Vector3 forward = main.transform.forward;
            float depth = Mathf.Abs(main.transform.position.y) > 0.01f && Mathf.Abs(forward.y) > 0.01f
                ? Mathf.Abs(main.transform.position.y / forward.y)
                : 50f;
            instance.endPos = instance.startPos + forward * depth * Distance;
            instance.direction = 1;
            return;
        }

        instance.direction = -instance.direction;
    }

    void Update()
    {
        if (cam == null) { Destroy(gameObject); return; }
        t = Mathf.Clamp01(t + direction * Time.unscaledDeltaTime / Duration);
        float eased = t * t * (3f - 2f * t);
        cam.position = Vector3.LerpUnclamped(startPos, endPos, eased);
        if (direction < 0 && t <= 0f)
        {
            cam.position = startPos;
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (cam != null) cam.position = startPos;
        if (instance == this) instance = null;
    }
}
#endif
