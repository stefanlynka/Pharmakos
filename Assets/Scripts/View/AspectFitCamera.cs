using UnityEngine;

/// <summary>
/// Keeps a perspective camera's horizontal view at least as wide as it is at the reference aspect (16:9).
/// Unity holds the vertical field of view fixed, so on narrower screens (16:10: Steam Deck, most laptops) the board's
/// sides were cut off, altars and offering counters included. On those screens this widens the vertical FOV just
/// enough to keep the 16:9 width; at 16:9 and wider it leaves the camera alone.
/// The authored Field of View on the Camera stays the 16:9 value the inspector shows; the widened one is only applied
/// at runtime and is shown read-only below.
/// </summary>
[RequireComponent(typeof(Camera))]
public class AspectFitCamera : MonoBehaviour
{
    [Tooltip("The aspect ratio the camera's Field of View was authored for.")]
    public float ReferenceAspect = 16f / 9f;

    [SerializeField, Tooltip("Runtime only: the vertical FOV in use on this screen.")]
    float appliedFieldOfView;

    Camera cam;
    float authoredFieldOfView;
    float lastAspect = -1f;

    /// <summary>
    /// The field of view the camera was authored with. Code that stores a field of view to tween or restore must read it
    /// here: on a narrow screen Camera.fieldOfView is already widened, and setting it back would widen it again.
    /// </summary>
    public static float AuthoredFieldOfView(Camera camera)
    {
        AspectFitCamera fit = camera.GetComponent<AspectFitCamera>();
        return fit != null && fit.lastAspect > 0f && Mathf.Approximately(camera.fieldOfView, fit.appliedFieldOfView)
            ? fit.authoredFieldOfView
            : camera.fieldOfView;
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        authoredFieldOfView = cam.fieldOfView;
    }

    void OnEnable()
    {
        // Before anything frames itself with this camera's view (the map picks its starting spot as it opens).
        Fit();
    }

    void OnDisable()
    {
        if (cam != null) cam.fieldOfView = authoredFieldOfView;
        lastAspect = -1f;
    }

    void LateUpdate()
    {
        Fit();
    }

    void Fit()
    {
        if (cam == null || cam.orthographic) return;

        // Someone (the inspector, a camera tween) set the FOV since we last did: that's the new authored value.
        if (lastAspect > 0f && !Mathf.Approximately(cam.fieldOfView, appliedFieldOfView))
        {
            authoredFieldOfView = cam.fieldOfView;
            lastAspect = -1f;
        }

        float aspect = cam.aspect;
        if (Mathf.Approximately(aspect, lastAspect)) return;
        lastAspect = aspect;

        float fov = authoredFieldOfView;
        if (aspect > 0f && aspect < ReferenceAspect)
        {
            float halfWidth = Mathf.Tan(authoredFieldOfView * 0.5f * Mathf.Deg2Rad) * ReferenceAspect;
            fov = 2f * Mathf.Atan(halfWidth / aspect) * Mathf.Rad2Deg;
        }

        cam.fieldOfView = fov;
        appliedFieldOfView = fov;
    }
}
