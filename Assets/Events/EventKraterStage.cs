using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Pharmakos.Events
{
    /// <summary>
    /// The krater stage for events (<c>3DAreas/EventArea/KraterStage</c>): the event's myth is painted round a krater
    /// standing on the reward altar, and its choices are written on tablets lying in front of it. Hovering a tablet
    /// turns the krater to that choice's panel; clicking it chooses.
    ///
    /// Frieze layout (see <c>Tools/Events/compose_frieze.py</c>, which places the panels this way): the panels are evenly
    /// spaced round the pot, panel k centred at u = (k + 0.5) / panelCount, with the scene on panel 0. The choices sit
    /// round the scene in the order of their tablets: the left half of the options to its left, the rest to its right,
    /// so hovering a tablet on the left turns the krater counter-clockwise (seen from above) and one on the right turns
    /// it clockwise, and moving along the tablets keeps turning the same way (<see cref="OptionSteps"/>). The krater
    /// mesh has u = 0 facing local -Z, so turning it by 360 * u degrees round Y brings u to face the camera.
    ///
    /// <see cref="EventHandler"/> owns the event flow; this only stages it and reports the clicked option.
    /// </summary>
    public class EventKraterStage : MonoBehaviour
    {
        public Camera StageCamera;
        public Transform Krater;
        [Tooltip("Where the hovered choice's reward stands (EventHandler drives it).")]
        public EventRewardDisplay RewardDisplay;
        public Renderer KraterRenderer;
        [Tooltip("Material slot on the krater that carries the frieze.")]
        public int FriezeMaterialIndex = 1;
        [Tooltip("Choice tablets in left-to-right order. Options fill them from the left; unused ones hide, and the used ones are re-spaced across Tablet Span.")]
        [FormerlySerializedAs("Sherds")]
        public List<EventChoiceTablet> Tablets = new List<EventChoiceTablet>();
        [Tooltip("Local X range the used tablets are spread across (centre of the first to centre of the last, for four).")]
        [FormerlySerializedAs("SherdSpan")]
        public float TabletSpan = 2.1f;

        [Header("Turning")]
        [Tooltip("Seconds for the krater to come round to a new panel.")]
        public float TurnTime = 0.45f;
        [Tooltip("Seconds after the pointer leaves the tablets before the krater turns back to the scene.")]
        public float ReturnDelay = 0.35f;
        [Tooltip("Slow drift round the pot while nothing is hovered, degrees per second (0 = still).")]
        public float IdleDrift = 0f;

        [Header("Sound")]
        [Tooltip("The krater grinding softly on its stand, a seamless loop. Empty: Resources/Audio/SFX/Events/KraterTurn (Tools/Audio/build_stone_drag.py).")]
        public AudioClip TurnClip;
        [Tooltip("Its loudness at full speed. It follows how fast the krater is turning.")]
        [Range(0f, 1f)] public float TurnVolume = 0.5f;
        [Tooltip("Degrees per second at which it's at its loudest.")]
        public float TurnFullSpeed = 110f;

        AudioSource turnSource;

        public event Action<int> OptionHovered;
        public event Action<int> OptionChosen;

        public bool Interactive { get; set; }

        EventDefinition definition;
        int panelCount = 1;
        float angle;
        float angleVelocity;
        float targetAngle;
        int hoveredOption = -1;
        float unhoveredAt;
        MaterialPropertyBlock block;
        readonly List<Vector3> tabletRests = new List<Vector3>();
        bool restsCaptured;

        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        public void Show(EventDefinition eventDefinition, Func<int, string> choiceText, Func<int, string> rewardText, Func<int, bool> canChoose)
        {
            definition = eventDefinition;
            int options = definition != null && definition.Options != null ? definition.Options.Count : 0;
            panelCount = Mathf.Max(1, options + 1);

            if (KraterRenderer != null && definition != null && definition.Frieze != null)
            {
                block ??= new MaterialPropertyBlock();
                KraterRenderer.GetPropertyBlock(block, FriezeMaterialIndex);
                block.SetTexture(BaseMapId, definition.Frieze);
                KraterRenderer.SetPropertyBlock(block, FriezeMaterialIndex);
            }

            LayoutTablets(options, choiceText, rewardText, canChoose);

            hoveredOption = -1;
            TurnToScene();
            angle = targetAngle;
            angleVelocity = 0f;
            ApplyAngle();

            gameObject.SetActive(true);
            if (StageCamera != null)
                StageCamera.gameObject.SetActive(true);
            Interactive = true;
        }

        public void Hide()
        {
            Interactive = false;
            hoveredOption = -1;
            if (RewardDisplay != null)
                RewardDisplay.Hide();
            if (StageCamera != null)
                StageCamera.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        /// <summary>Marks <paramref name="option"/> chosen, dims the others, and keeps the krater on its panel.</summary>
        public void ShowChoice(int option)
        {
            Interactive = false;
            hoveredOption = -1;
            foreach (EventChoiceTablet tablet in Tablets)
            {
                if (tablet == null || !tablet.gameObject.activeSelf)
                    continue;
                tablet.SetState(tablet.OptionIndex == option ? EventChoiceTablet.State.Chosen : EventChoiceTablet.State.Dismissed);
            }
            TurnToOption(option);
        }

        /// <summary>Where the tablet carrying <paramref name="option"/> is on screen (its centre), for placing its reward popup.</summary>
        public bool TryGetTabletScreenPoint(int option, out Vector2 point)
        {
            point = Vector2.zero;
            if (StageCamera == null)
                return false;
            foreach (EventChoiceTablet tablet in Tablets)
            {
                if (tablet != null && tablet.gameObject.activeSelf && tablet.OptionIndex == option)
                {
                    point = StageCamera.WorldToScreenPoint(tablet.transform.position);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Turns the krater so option <paramref name="option"/>'s panel faces the camera, the way its tablet lies.</summary>
        public void TurnToOption(int option)
        {
            targetAngle = SceneAngle + OptionSteps(option, panelCount - 1) * 360f / panelCount;
        }

        /// <summary>Turns the krater back to the scene.</summary>
        public void TurnToScene()
        {
            targetAngle = SceneAngle;
        }

        float SceneAngle => 180f / panelCount;

        /// <summary>
        /// How many panels round from the scene option <paramref name="option"/> of <paramref name="options"/> sits:
        /// negative = counter-clockwise (to the scene's left), positive = clockwise. The left half (options / 2) sit to
        /// the left, nearest last, so left-to-right the tablets run -L .. -1, +1 .. +R. Its panel index on the frieze is
        /// this modulo the panel count (compose_frieze.py's panel_order does the same).
        /// </summary>
        public static int OptionSteps(int option, int options)
        {
            int left = options / 2;
            return option < left ? option - left : option - left + 1;
        }

        void LayoutTablets(int options, Func<int, string> choiceText, Func<int, string> rewardText, Func<int, bool> canChoose)
        {
            if (!restsCaptured)
            {
                tabletRests.Clear();
                foreach (EventChoiceTablet tablet in Tablets)
                    tabletRests.Add(tablet != null ? tablet.transform.localPosition : Vector3.zero);
                restsCaptured = true;
            }

            int used = Mathf.Min(options, Tablets.Count);
            for (int i = 0; i < Tablets.Count; i++)
            {
                EventChoiceTablet tablet = Tablets[i];
                if (tablet == null)
                    continue;
                if (i >= used)
                {
                    tablet.Hide();
                    continue;
                }

                // Spread the used tablets evenly, keeping each one's authored depth and height.
                Vector3 rest = tabletRests[i];
                float t = used == 1 ? 0.5f : i / (float)(used - 1);
                float span = TabletSpan * Mathf.Min(1f, (used - 1) / 3f);
                rest.x = Mathf.Lerp(-span * 0.5f, span * 0.5f, t);
                tablet.transform.localPosition = rest;
                tablet.Load(i, choiceText(i), rewardText(i), canChoose(i));
            }
        }

        void Update()
        {
            if (Interactive)
                UpdatePointer();

            if (hoveredOption < 0 && Interactive && Time.unscaledTime - unhoveredAt > ReturnDelay)
                targetAngle = SceneAngle + (IdleDrift != 0f ? Mathf.Sin(Time.unscaledTime * 0.25f) * IdleDrift : 0f);

            // Unwrapped on purpose: targets are laid out so the turn goes the way the tablets lie, not the short way.
            angle = Mathf.SmoothDamp(angle, targetAngle, ref angleVelocity, TurnTime, Mathf.Infinity, Time.unscaledDeltaTime);
            ApplyAngle();
            UpdateTurnSound();
        }

        void UpdateTurnSound()
        {
            float speed = Mathf.Clamp01(Mathf.Abs(angleVelocity) / Mathf.Max(1f, TurnFullSpeed));
            bool turning = speed > 0.02f;
            if (turnSource == null)
            {
                if (!turning)
                    return;
                if (TurnClip == null)
                    TurnClip = Resources.Load<AudioClip>("Audio/SFX/Events/KraterTurn");
                turnSource = gameObject.AddComponent<AudioSource>();
                turnSource.clip = TurnClip;
                turnSource.loop = true;
                turnSource.playOnAwake = false;
                turnSource.spatialBlend = 0f;
                turnSource.outputAudioMixerGroup = View.Instance != null && View.Instance.AudioHandler != null
                    ? View.Instance.AudioHandler.BoardGroup : null;
            }

            turnSource.volume = TurnVolume * Mathf.SmoothStep(0f, 1f, speed);
            turnSource.pitch = Mathf.Lerp(0.85f, 1f, speed);
            if (turning && !turnSource.isPlaying)
            {
                // Each turn starts somewhere else in the loop, so no two sound the same
                if (turnSource.clip != null)
                    turnSource.time = UnityEngine.Random.Range(0f, turnSource.clip.length * 0.9f);
                turnSource.Play();
            }
            else if (!turning && turnSource.isPlaying)
                turnSource.Stop();
        }

        void ApplyAngle()
        {
            if (Krater != null)
                Krater.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        void UpdatePointer()
        {
            EventChoiceTablet over = null;
            if (StageCamera != null && HoverGate.CanHoverWorld)
            {
                Ray ray = StageCamera.ScreenPointToRay(PointerInput.Position);
                float best = float.MaxValue;
                foreach (EventChoiceTablet tablet in Tablets)
                {
                    if (tablet == null || !tablet.gameObject.activeSelf || tablet.Hitbox == null)
                        continue;
                    if (tablet.Hitbox.Raycast(ray, out RaycastHit hit, 100f) && hit.distance < best)
                    {
                        best = hit.distance;
                        over = tablet;
                    }
                }
            }

            int option = over != null ? over.OptionIndex : -1;
            if (option != hoveredOption)
            {
                foreach (EventChoiceTablet tablet in Tablets)
                {
                    if (tablet != null && tablet.gameObject.activeSelf)
                        tablet.SetState(tablet == over && tablet.Selectable ? EventChoiceTablet.State.Hovered : EventChoiceTablet.State.Idle);
                }
                if (hoveredOption >= 0 && option < 0)
                    unhoveredAt = Time.unscaledTime;
                hoveredOption = option;
                if (option >= 0)
                    TurnToOption(option);
                OptionHovered?.Invoke(option);
            }

            if (over != null && over.Selectable && PointerInput.GetButtonDown(0) && !InputGuard.IsBlocked)
            {
                InputGuard.BlockFor(0.35f);
                OptionChosen?.Invoke(over.OptionIndex);
            }
        }
    }
}
