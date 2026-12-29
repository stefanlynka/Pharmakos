#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary>
/// A scripted combat camera for trailers: cuts and eased moves of the Main Camera (and the cameras stacked on it)
/// while a <see cref="ClipDirector"/> take runs. The take language's <c>cam</c> lines drive it (ShortsScript).
/// It writes the camera just before each frame renders, so it wins over screen shake; add shake in the edit.
/// The authored camera (position, rotation, lens, background) comes back on <see cref="Home"/>, which a take also
/// calls when it ends.
/// </summary>
public class TakeCamera : MonoBehaviour
{
    struct Pose
    {
        public Vector3 Position, Look;
        public float Fov, Roll;
    }

    static TakeCamera instance;

    Camera main;
    Camera[] cameras;
    float[] fovs;
    Vector3 homePosition;
    Quaternion homeRotation;
    CameraClearFlags homeFlags;
    Color homeBackground;
    Pose from, to;
    float started, seconds;
    bool linear;

    /// <summary>Jumps to a view: a world position, a point to look at, the lens (vertical degrees) and a tilt.</summary>
    public static void Cut(Vector3 position, Vector3 look, float fov = 45f, float roll = 0f) => Move(position, look, fov, roll, 0f, true);

    /// <summary>Glides there from wherever the camera is. Linear moves keep their speed, for cutting into and out of.</summary>
    public static void Move(Vector3 position, Vector3 look, float fov, float roll, float seconds, bool linear)
    {
        Ensure();
        if (instance == null) return;
        instance.from = instance.Current();
        instance.to = new Pose { Position = position, Look = look, Fov = fov, Roll = roll };
        instance.started = Time.unscaledTime;
        instance.seconds = seconds;
        instance.linear = linear;
    }

    /// <summary>Gives the authored camera back.</summary>
    public static void Home()
    {
        if (instance == null) return;
        Destroy(instance.gameObject);
        instance = null;
    }

    static void Ensure()
    {
        if (instance != null) return;
        Camera camera = Camera.main;
        if (camera == null) { ClipDirector.LogLine("TakeCamera: no main camera"); return; }
        instance = new GameObject("TakeCamera").AddComponent<TakeCamera>();
        instance.main = camera;
        instance.homePosition = camera.transform.position;
        instance.homeRotation = camera.transform.rotation;
        instance.homeFlags = camera.clearFlags;
        instance.homeBackground = camera.backgroundColor;
        instance.cameras = camera.GetComponentsInChildren<Camera>();
        instance.fovs = new float[instance.cameras.Length];
        for (int i = 0; i < instance.fovs.Length; i++) instance.fovs[i] = instance.cameras[i].fieldOfView;
        // Low angles see past the board's edges: black, not sky.
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        Vector3 ahead = camera.transform.position + camera.transform.forward * 60f;
        instance.from = instance.to = new Pose { Position = camera.transform.position, Look = ahead, Fov = camera.fieldOfView };
    }

    Pose Current()
    {
        float t = seconds <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - started) / seconds);
        if (!linear) t = t * t * (3f - 2f * t);
        return new Pose
        {
            Position = Vector3.LerpUnclamped(from.Position, to.Position, t),
            Look = Vector3.LerpUnclamped(from.Look, to.Look, t),
            Fov = Mathf.LerpUnclamped(from.Fov, to.Fov, t),
            Roll = Mathf.LerpUnclamped(from.Roll, to.Roll, t),
        };
    }

    void OnEnable() => Application.onBeforeRender += Apply;
    void OnDisable() => Application.onBeforeRender -= Apply;

    void Apply()
    {
        if (main == null) return;
        Pose pose = Current();
        main.transform.position = pose.Position;
        main.transform.rotation = Quaternion.LookRotation(pose.Look - pose.Position, Vector3.up) * Quaternion.Euler(0f, 0f, pose.Roll);
        foreach (Camera camera in cameras)
            if (camera != null) camera.fieldOfView = pose.Fov;
    }

    void OnDestroy()
    {
        if (main == null) return;
        main.transform.position = homePosition;
        main.transform.rotation = homeRotation;
        main.clearFlags = homeFlags;
        main.backgroundColor = homeBackground;
        for (int i = 0; i < cameras.Length; i++)
            if (cameras[i] != null) cameras[i].fieldOfView = fovs[i];
    }
}
#endif
