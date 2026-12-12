using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arriving at a place (the overworld or an encounter), its camera starts a little way back and glides in to where it
/// belongs, as the shop's camera does (the shop has its own, in ShopHandler). One row per place, edited here.
///
/// It plays when <see cref="Controller.PlaceScreen"/> changes to a listed place, which happens under the black of the
/// screen change; a trip to Status, Pause or a deck viewer doesn't change the place, so coming back doesn't replay it.
/// Only what the camera renders is moved (its view matrix, rebuilt from the transform every frame), never the
/// transform: the overworld's panning, screen shake and the altar drop keep driving the cameras as before, and the
/// offset is simply gone when the glide ends.
/// </summary>
[DefaultExecutionOrder(31000)] // after everything that moves cameras in LateUpdate (AltarDropTransition is 10000)
public class PlaceCameraGlide : MonoBehaviour
{
    [System.Serializable]
    public class Place
    {
        public ScreenName Screen;
        [Tooltip("The cameras that show this place. Inactive ones are skipped, so a screen with two (the event's krater and backdrop cameras) can list both. List overlay cameras that share the main camera's view too (combat's UICamera), or they'd drift apart.")]
        public Camera[] Cameras;
        [Tooltip("How far back the camera starts, in world units along its view (the shop uses about 16% of its distance to the stock).")]
        public float Pullback = 1f;
        [Tooltip("Seconds for the glide in (eases out).")]
        public float Duration = 1.8f;
        [Tooltip("Seconds after the place changes (under the black) before the glide starts.")]
        public float Delay = 0.1f;
        [Tooltip("Hold the camera back until the combat board's darkness (the fight intro) starts to lift, then glide.")]
        public bool WaitForBoardDarkness;
    }

    public List<Place> Places = new List<Place>();

    [Tooltip("With Wait For Board Darkness, the glide starts once the darkness falls below this.")]
    [Range(0f, 1f)] public float DarknessThreshold = 0.9f;

    Place active;
    float elapsed;
    bool waiting;
    ScreenName lastPlace = ScreenName.Blank;
    readonly List<Camera> touched = new List<Camera>();

    void LateUpdate()
    {
        Controller controller = Controller.Instance;
        if (controller == null)
            return;

        ScreenName place = controller.PlaceScreen;
        if (place != lastPlace)
        {
            lastPlace = place;
            Begin(Find(place));
        }

        if (active == null)
            return;

        if (waiting)
        {
            waiting = HoverGate.BoardDarkness > DarknessThreshold;
            elapsed = 0f;
        }
        else
        {
            elapsed += Time.deltaTime;
        }

        float t = active.Duration > 0f ? Mathf.Clamp01((elapsed - active.Delay) / active.Duration) : 1f;
        if (t >= 1f)
        {
            End();
            return;
        }

        float eased = 1f - Mathf.Pow(1f - t, 3f);
        Apply(active, active.Pullback * (1f - eased));
    }

    void OnDisable()
    {
        End();
    }

    Place Find(ScreenName screen)
    {
        foreach (Place place in Places)
            if (place != null && place.Screen == screen)
                return place;
        return null;
    }

    void Begin(Place place)
    {
        End();
        active = place;
        elapsed = 0f;
        waiting = place != null && place.WaitForBoardDarkness;
        if (place != null)
            Apply(place, place.Pullback);
    }

    void End()
    {
        foreach (Camera camera in touched)
            if (camera != null)
                camera.ResetWorldToCameraMatrix();
        touched.Clear();
        active = null;
    }

    // The view the transform gives, pushed back along the camera's view. Rebuilt every frame from the transform, so
    // whatever moved the camera this frame is kept. Orthographic cameras don't change size with distance, so theirs
    // is widened instead (the same framing a step back would give at the place's own distance).
    void Apply(Place place, float pullback)
    {
        if (place.Cameras == null)
            return;

        foreach (Camera camera in place.Cameras)
        {
            if (camera == null || !camera.isActiveAndEnabled)
                continue;

            if (!touched.Contains(camera))
                touched.Add(camera);

            camera.ResetWorldToCameraMatrix();
            Matrix4x4 view = camera.worldToCameraMatrix;
            if (camera.orthographic)
            {
                float scale = 1f + pullback / Mathf.Max(0.01f, camera.orthographicSize * 4f);
                camera.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1f / scale, 1f / scale, 1f)) * view;
            }
            else
            {
                // View space looks down -z: moving the camera back pushes everything further down -z.
                camera.worldToCameraMatrix = Matrix4x4.Translate(new Vector3(0f, 0f, -pullback)) * view;
            }
        }
    }
}
