using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Choosing a Descent in the world: once the New Run card has burned, the menu altar grinds back off a stair, the altar's
/// camera goes down through the floor, and three landings come up out of the dark, one below the other. Each has a
/// <see cref="DescentLanding"/> with its name on the stone and two fires; a locked one stays dark. Clicking a landing walks
/// on down past it; Back (or Escape) climbs out and slides the altar home.
///
/// <see cref="MainMenuAltar"/> runs it (<see cref="Choose"/>) and shows what the Descent opens with (DescentMenu). The place
/// is 3DAreas/MenuTemple/DescentStair, its stone built by Tools > Main Menu > Build Descent Stair. The stair is only on
/// while it's open; at rest the altar covers the hole.
/// </summary>
public class DescentStair : MonoBehaviour
{
    [Serializable]
    public class CameraKey
    {
        [Tooltip("Where the camera passes; its forward is where it looks.")]
        public Transform Point;
        [Tooltip("Seconds after the camera sets off.")]
        public float Time;
    }

    [Header("Scene")]
    public Camera Camera;
    [Tooltip("Everything below the floor: switched on only while the stair is open.")]
    public GameObject Stair;
    [Tooltip("From the top of the stair down.")]
    public DescentLanding[] Landings;

    [Header("The altar")]
    [Tooltip("Everything that moves with the altar.")]
    public Transform[] Sliding;
    [Tooltip("How far the altar slides, in world units. It has to clear the hole.")]
    public Vector3 SlideBy = new Vector3(0f, 0f, 27f);
    [Tooltip("Keep in step with the sound (Tools/Audio/build_altar_slide.py, SECONDS).")]
    public float SlideDuration = 2.4f;
    [Tooltip("It catches, then moves, then slows to a stop.")]
    public AnimationCurve SlideCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("How far the camera shakes while the altar moves (the Screen Shake setting scales it).")]
    public float Rumble = 0.05f;
    [Tooltip("Dust along the altar's foot while it moves.")]
    public ParticleSystem[] Dust;
    public AudioSource SlideSource;

    [Header("Going down")]
    [Tooltip("The way down from the camera's own resting pose. The last one is where the player chooses.")]
    public CameraKey[] Path;
    [Tooltip("The camera sets off this long after the altar starts to move.")]
    public float CameraDelay = 1.5f;
    [Tooltip("The first landing's fires catch this long after the camera sets off, the others one after another.")]
    public float FirstFire = 1.2f;
    public float FireStagger = 0.35f;
    [Tooltip("A click or key on the way hurries it by this much.")]
    public float HurrySpeed = 4f;

    [Header("Choosing")]
    [Tooltip("How far the view leans toward the landing under the pointer.")]
    [Range(0f, 0.3f)] public float Lean = 0.05f;
    [Tooltip("The Back button's group (screen UI).")]
    public CanvasGroup Controls;
    public Button BackButton;
    public AudioClip HoverSound;
    [Range(0f, 1f)] public float HoverVolume = 1f;

    [Header("The way on")]
    [Tooltip("The camera walks on toward the chosen landing for this long before the screen changes.")]
    public float LeaveDuration = 1.3f;
    [Tooltip("How much of the way to the landing it covers.")]
    [Range(0f, 1f)] public float LeaveDistance = 0.6f;

    [Header("Coming back")]
    public float ReturnSpeed = 1.6f;

    /// <summary>The stair while it's open; null otherwise.</summary>
    public static DescentStair Current { get; private set; }

    /// <summary>The player can pick now: the camera has arrived and nothing is chosen yet.</summary>
    public bool IsChoosing { get; private set; }

    Vector3[] slidingHome;
    float slide;              // 0 = the altar at home, 1 = off the stair
    Vector3 restPosition;
    Quaternion restRotation;
    Pose cameraPose;
    float hurry = 1f;
    bool backAsked;
    DescentLanding hovered;
    DescentLanding pressed;
    Descent chosen;
    float leaning;
    Vector3 leanTo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Current = null;

    void Awake()
    {
        slidingHome = new Vector3[Sliding.Length];
        for (int i = 0; i < Sliding.Length; i++)
            if (Sliding[i] != null) slidingHome[i] = Sliding[i].position;
        if (Stair != null) Stair.SetActive(false);
        if (BackButton != null) BackButton.onClick.AddListener(Back);
        ShowControls(0f);
    }

    // ------------------------------------------------------------------------------------- the whole thing ---

    /// <summary>
    /// Opens the stair and waits for a choice. Hands back None if the player went back up, with the altar home again.
    /// After a real choice the stair stays open, dark behind whatever follows, until <see cref="ResetNow"/>.
    /// </summary>
    public IEnumerator Choose(Action<Descent> onDone)
    {
        Begin();
        yield return Open();
        if (!backAsked) yield return Pick();
        if (chosen == Descent.None)
        {
            yield return Close();
            onDone(Descent.None);
            yield break;
        }
        yield return Leave();
        onDone(chosen);
    }

    /// <summary>Escape or the Back button: back up to the altar.</summary>
    public void Back()
    {
        if (chosen == Descent.None) backAsked = true;
    }

    /// <summary>Puts everything back at once: the menu is about to show again, or has gone.</summary>
    public void ResetNow()
    {
        if (Current != this || Camera == null) return;
        StopSlideSound(0f);
        SetSlide(0f);
        Camera.transform.SetPositionAndRotation(restPosition, restRotation);
        End();
    }

    void Begin()
    {
        Current = this;
        restPosition = Camera.transform.position;
        restRotation = Camera.transform.rotation;
        cameraPose = new Pose(restPosition, restRotation);
        chosen = Descent.None;
        backAsked = IsChoosing = false;
        hovered = pressed = null;
        hurry = 1f;
        leaning = 0f;
        Stair.SetActive(true);
        foreach (DescentLanding landing in Landings) landing.Prepare();
        ShowControls(0f);
    }

    void End()
    {
        IsChoosing = false;
        ShowControls(0f);
        SetDust(false);
        if (Stair != null) Stair.SetActive(false);
        if (Current == this) Current = null;
    }

    IEnumerator Open()
    {
        PlaySlideSound();
        SetDust(true);
        float travel = Path[Path.Length - 1].Time;
        float end = Mathf.Max(SlideDuration, CameraDelay + travel);
        int lit = 0;
        for (float t = 0f; t < end && !backAsked;)
        {
            yield return null;
            if (PointerInput.GetButtonDown(0) || (Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape))) hurry = HurrySpeed;
            t += Time.unscaledDeltaTime * hurry;

            float u = Mathf.Clamp01(t / SlideDuration);
            SetSlide(SlideCurve.Evaluate(u));
            if (u >= 1f) SetDust(false);
            if (hurry > 1f && u >= 1f) StopSlideSound(0.4f);
            cameraPose = PathPose(t - CameraDelay);
            Place(u > 0f && u < 1f ? Rumble : 0f);

            while (lit < Landings.Length && t >= CameraDelay + FirstFire + FireStagger * lit) Landings[lit++].Kindle();
        }
        if (backAsked) yield break;
        while (lit < Landings.Length) Landings[lit++].Kindle();
        SetSlide(1f);
        SetDust(false);
    }

    IEnumerator Pick()
    {
        IsChoosing = true;
        hurry = 1f;
        float shown = 0f;
        yield return null; // a click that hurried the way down doesn't choose too
        while (chosen == Descent.None && !backAsked)
        {
            float dt = Time.unscaledDeltaTime;
            shown = Mathf.MoveTowards(shown, 1f, dt / 0.3f);
            ShowControls(shown);
            UpdatePointer();

            leaning = Mathf.Lerp(leaning, hovered != null ? Lean : 0f, 1f - Mathf.Exp(-4f * dt));
            if (hovered != null) leanTo = Vector3.Lerp(leanTo, hovered.Centre, leanTo == Vector3.zero ? 1f : 1f - Mathf.Exp(-4f * dt));
            Place(0f);
            yield return null;
        }
        IsChoosing = false;
        foreach (DescentLanding landing in Landings) landing.SetHovered(false);
        hovered = pressed = null;
        ShowControls(0f);
    }

    /// <summary>On down the stair toward the chosen landing, whose fires flare as the others sink.</summary>
    IEnumerator Leave()
    {
        DescentLanding target = Array.Find(Landings, l => l.Descent == chosen);
        foreach (DescentLanding landing in Landings) landing.Settle(landing == target);
        Pose from = new Pose(Camera.transform.position, Camera.transform.rotation);
        cameraPose = from;
        leaning = 0f;
        Vector3 to = Vector3.Lerp(from.position, target.Centre, LeaveDistance);
        for (float t = 0f; t < LeaveDuration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / LeaveDuration);
            k = k * k * (3f - 2f * k);
            cameraPose = new Pose(Vector3.Lerp(from.position, to, k), from.rotation);
            Place(0f);
            yield return null;
        }
        target.FadeWords();
    }

    /// <summary>Up the way we came, from wherever the camera is, with the altar sliding home behind it.</summary>
    IEnumerator Close()
    {
        foreach (DescentLanding landing in Landings) landing.Douse();
        Pose from = new Pose(Camera.transform.position, Camera.transform.rotation);
        leaning = 0f;
        float travel = NearestTime(from.position);
        float slideFrom = slide;
        float up = travel / Mathf.Max(0.1f, ReturnSpeed);
        float slideTime = SlideDuration * slideFrom;
        // The altar starts home as soon as the camera is out from under it.
        float slideAt = up * 0.75f;
        bool sounding = false;
        StopSlideSound(0.2f);
        hurry = 1f;
        for (float t = 0f; t < Mathf.Max(up, slideAt + slideTime);)
        {
            yield return null;
            if (PointerInput.GetButtonDown(0)) hurry = HurrySpeed;
            t += Time.unscaledDeltaTime * hurry;
            float k = up > 0f ? Mathf.Clamp01(t / up) : 1f;
            float eased = k * k * (3f - 2f * k);
            Pose path = PathPose(travel * (1f - eased));
            // Off the path at first (the lean, or a turn back halfway): ease onto it.
            float join = Mathf.Clamp01(k * 4f);
            cameraPose = new Pose(Vector3.Lerp(from.position, path.position, join), Quaternion.Slerp(from.rotation, path.rotation, join));

            if (t >= slideAt && slideFrom > 0f)
            {
                if (!sounding)
                {
                    sounding = true;
                    PlaySlideSound(SlideSource != null && SlideSource.clip != null ? SlideDuration - slideTime : 0f);
                    SetDust(true);
                }
                float u = slideTime > 0f ? Mathf.Clamp01((t - slideAt) / slideTime) : 1f;
                SetSlide(slideFrom * (1f - SlideCurve.Evaluate(u)));
                Place(u < 1f ? Rumble : 0f);
            }
            else Place(0f);
        }
        if (hurry > 1f) StopSlideSound(0.4f);
        SetSlide(0f);
        Camera.transform.SetPositionAndRotation(restPosition, restRotation);
        End();
    }

    // ------------------------------------------------------------------------------------------- pointing ---

#if UNITY_EDITOR
    // Editor-only test seam, like MainMenuAltar's: drives the pointer without a real mouse.
    [NonSerialized] public Vector3? DebugPointer;
    [NonSerialized] public bool DebugDown, DebugUp;
    Vector3 PointerPosition => DebugPointer ?? PointerInput.Position;
    bool PointerDown => DebugDown || PointerInput.GetButtonDown(0);
    bool PointerUp => DebugUp || PointerInput.GetButtonUp(0);
#else
    static Vector3 PointerPosition => PointerInput.Position;
    static bool PointerDown => PointerInput.GetButtonDown(0);
    static bool PointerUp => PointerInput.GetButtonUp(0);
#endif

    void UpdatePointer()
    {
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
#if UNITY_EDITOR
        if (DebugPointer.HasValue) overUI = false;
#endif
        bool free = !overUI && !InputGuard.IsBlocked && ConfirmDialog.Open == null
            && (Controller.Instance == null || !Controller.Instance.GamePaused);
        DescentLanding under = free ? LandingUnderPointer() : null;
        if (under != hovered)
        {
            if (hovered != null) hovered.SetHovered(false);
            hovered = under;
            if (hovered != null)
            {
                hovered.SetHovered(true);
                if (hovered.IsOpen && HoverSound != null && View.Instance != null && View.Instance.AudioHandler != null)
                    View.Instance.AudioHandler.PlayHover(HoverSound, HoverVolume);
            }
        }
        if (PointerDown) pressed = hovered;
        if (PointerUp)
        {
            if (pressed != null && pressed == hovered && pressed.IsOpen) chosen = pressed.Descent;
            pressed = null;
        }
#if UNITY_EDITOR
        DebugDown = DebugUp = false;
#endif
    }

    DescentLanding LandingUnderPointer()
    {
        Ray ray = Camera.ScreenPointToRay(PointerPosition);
        DescentLanding best = null;
        float nearest = float.MaxValue;
        foreach (DescentLanding landing in Landings)
            if (landing.ClickArea != null && landing.ClickArea.Raycast(ray, out RaycastHit hit, Camera.farClipPlane) && hit.distance < nearest)
            {
                nearest = hit.distance;
                best = landing;
            }
        return best;
    }

    // --------------------------------------------------------------------------------- the altar and camera ---

    void SetSlide(float amount)
    {
        slide = amount;
        for (int i = 0; i < Sliding.Length; i++)
            if (Sliding[i] != null) Sliding[i].position = slidingHome[i] + SlideBy * amount;
    }

    void Place(float rumble)
    {
        Vector3 position = cameraPose.position;
        Quaternion rotation = cameraPose.rotation;
        if (leaning > 0.0001f)
        {
            Quaternion toward = Quaternion.LookRotation(leanTo - position, Vector3.up);
            rotation = Quaternion.Slerp(rotation, toward, leaning * 2f);
            position = Vector3.Lerp(position, leanTo, leaning);
        }
        rumble *= GameSettings.ScreenShakeScale;
        if (rumble > 0f)
        {
            float t = Time.unscaledTime * 21f;
            position += rotation * new Vector3(Mathf.PerlinNoise(t, 1.3f) - 0.5f, Mathf.PerlinNoise(7.1f, t) - 0.5f, 0f) * (2f * rumble);
        }
        Camera.transform.SetPositionAndRotation(position, rotation);
    }

    Vector3 KeyPosition(int i) => i <= 0 ? restPosition : Path[Mathf.Min(i, Path.Length) - 1].Point.position;
    Quaternion KeyRotation(int i) => i <= 0 ? restRotation : Path[Mathf.Min(i, Path.Length) - 1].Point.rotation;
    float KeyTime(int i) => i <= 0 ? 0f : Path[Mathf.Min(i, Path.Length) - 1].Time;

    /// <summary>The camera this long after it set off: from its resting pose, through the keys, eased at both ends.</summary>
    Pose PathPose(float seconds)
    {
        float travel = KeyTime(Path.Length);
        float k = Mathf.Clamp01(seconds / travel);
        float t = k * k * (3f - 2f * k) * travel;
        int seg = 0;
        while (seg < Path.Length - 1 && t >= KeyTime(seg + 1)) seg++;
        float u = Mathf.InverseLerp(KeyTime(seg), KeyTime(seg + 1), t);
        Vector3 position = CatmullRom(KeyPosition(seg - 1), KeyPosition(seg), KeyPosition(seg + 1), KeyPosition(seg + 2), u);
        Vector3 look = CatmullRom(KeyRotation(seg - 1) * Vector3.forward, KeyRotation(seg) * Vector3.forward,
            KeyRotation(seg + 1) * Vector3.forward, KeyRotation(seg + 2) * Vector3.forward, u);
        return new Pose(position, Quaternion.LookRotation(look, Vector3.up));
    }

    float NearestTime(Vector3 position)
    {
        float travel = KeyTime(Path.Length), best = 0f, nearest = float.MaxValue;
        for (int i = 0; i <= 60; i++)
        {
            float t = travel * i / 60f;
            float distance = (PathPose(t).position - position).sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            best = t;
        }
        return best;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
    {
        float u2 = u * u, u3 = u2 * u;
        return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (3f * p1 - p0 - 3f * p2 + p3) * u3);
    }

    // ------------------------------------------------------------------------------------- sound and screen ---

    float slideVolume = -1f;
    Coroutine fading;

    void PlaySlideSound(float from = 0f)
    {
        if (SlideSource == null || SlideSource.clip == null) return;
        if (fading != null) StopCoroutine(fading);
        fading = null;
        if (slideVolume < 0f) slideVolume = SlideSource.volume;
        SlideSource.volume = slideVolume;
        SlideSource.time = Mathf.Clamp(from, 0f, SlideSource.clip.length - 0.05f);
        SlideSource.Play();
    }

    void StopSlideSound(float fade)
    {
        if (SlideSource == null || !SlideSource.isPlaying || fading != null) return;
        if (fade <= 0f || !isActiveAndEnabled) SlideSource.Stop();
        else fading = StartCoroutine(FadeSlideSound(fade));
    }

    IEnumerator FadeSlideSound(float seconds)
    {
        float from = SlideSource.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            SlideSource.volume = from * (1f - t / seconds);
            yield return null;
        }
        SlideSource.Stop();
        fading = null;
    }

    void SetDust(bool on)
    {
        if (Dust == null) return;
        foreach (ParticleSystem dust in Dust)
        {
            if (dust == null || dust.isEmitting == on) continue;
            if (on) dust.Play();
            else dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void ShowControls(float alpha)
    {
        if (Controls == null) return;
        Controls.alpha = alpha;
        Controls.interactable = Controls.blocksRaycasts = alpha > 0f;
    }

    void OnDisable()
    {
        if (Current == this) ResetNow();
    }
}
