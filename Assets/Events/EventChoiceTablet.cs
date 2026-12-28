using TMPro;
using UnityEngine;

namespace Pharmakos.Events
{
    /// <summary>
    /// One choice on the krater stage: a fired-clay tablet with the button tile on its face (terracotta, black key) and
    /// the choice written on it, leaning in a black-glaze stand in front of the krater. A button made into an object:
    /// it rests tipped back in its stand, and on hover lifts out of it, turns to face the camera and brightens, like a
    /// UI button's hover. <see cref="EventKraterStage"/> raycasts its <see cref="Hitbox"/> (on the still root, so
    /// the moving tablet can't slide out from under the pointer) and drives its state; the tablet only animates its
    /// own <see cref="Pivot"/> and tint. The label is a real child, so its size and placement are edited in the scene.
    /// </summary>
    public class EventChoiceTablet : MonoBehaviour
    {
        public enum State
        {
            Idle,
            Hovered,
            Chosen,
            Dismissed,
        }

        [Tooltip("The tablet and its label: rotated round X by the lean, lifted on hover. Its rest pose is the Rest Lean below, not the scene value.")]
        public Transform Pivot;
        [Tooltip("The choice text, laid on the tablet's face.")]
        public TextMeshPro Label;
        public Renderer Body;
        public Collider Hitbox;

        [Header("Pose")]
        [Tooltip("Lean back from upright at rest, degrees.")]
        public float RestLean = 44f;
        [Tooltip("Lean while hovered or chosen: about the krater camera's elevation seen from the tablet, so it faces the camera square on.")]
        public float HoverLean = 35f;
        [Tooltip("Local lift while hovered or chosen: up out of the stand and a little toward the camera.")]
        public Vector3 HoverOffset = new Vector3(0f, 0.05f, -0.05f);
        public float HoverScale = 1.04f;
        [Tooltip("Seconds to settle into a new pose.")]
        public float PoseTime = 0.1f;

        [Header("Tint (the UI button's states)")]
        [Tooltip("Multiplies the clay at rest, like a button's normal state.")]
        public float IdleBrightness = 0.85f;
        [Tooltip("Hovered or chosen, like a button's highlighted state.")]
        public float HoverBrightness = 1f;
        [Tooltip("A choice that can't be taken (too few heartstrings), or one not chosen, like a disabled button.")]
        public float DimBrightness = 0.5f;
        [Tooltip("Label colour. TMP vertex colours skip the sRGB conversion in this linear project, so this is Kiln Black (#141110) in linear values; it shows as Kiln Black.")]
        public Color LabelColor = new Color(0.0070f, 0.0056f, 0.0052f, 1f);

        [Header("Reward line")]
        [Tooltip("The reward line under the choice (written from the outcome), as a TMP colour tag in linear values, like Label Color (#070504 shows as Kiln Black); set apart from the choice by its typeface (Cinzel).")]
        public string RewardColor = "#070504";
        [Tooltip("Reward line size, percent of the choice text.")]
        public int RewardSizePercent = 76;
        [Tooltip("Bold, with the letters drawn a little closer: Cinzel's thin strokes fade out at this size, and the reward is what the choice hangs on.")]
        public bool RewardBold = true;

        public int OptionIndex { get; private set; } = -1;
        public bool Selectable { get; private set; }

        Vector3 pivotRest;
        Vector3 pivotScale;
        bool restCaptured;
        State state = State.Idle;
        float blend;
        float blendVelocity;
        float brightness = -1f;
        float brightnessVelocity;
        MaterialPropertyBlock block;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void CaptureRest()
        {
            if (restCaptured || Pivot == null)
                return;
            pivotRest = Pivot.localPosition;
            pivotScale = Pivot.localScale;
            restCaptured = true;
        }

        public void Load(int optionIndex, string choice, string reward, bool selectable)
        {
            CaptureRest();
            OptionIndex = optionIndex;
            Selectable = selectable;
            if (Label != null)
            {
                string rewardLine = GameFonts.InDisplayFont(reward);
                if (RewardBold) rewardLine = "<b><cspace=-0.05em>" + rewardLine + "</cspace></b>";
                Label.text = string.IsNullOrEmpty(reward)
                    ? choice
                    : choice + "\n<size=" + RewardSizePercent + "%><color=" + RewardColor + ">" + rewardLine + "</color></size>";
            }
            state = State.Idle;
            blend = 0f;
            blendVelocity = 0f;
            brightness = TargetBrightness();
            brightnessVelocity = 0f;
            gameObject.SetActive(true);
            ApplyPose();
            ApplyTint();
        }

        public void Hide()
        {
            CaptureRest();
            OptionIndex = -1;
            Selectable = false;
            gameObject.SetActive(false);
        }

        public void SetState(State next)
        {
            state = next;
        }

        float TargetBrightness()
        {
            if (state == State.Dismissed || !Selectable)
                return DimBrightness;
            return state == State.Hovered || state == State.Chosen ? HoverBrightness : IdleBrightness;
        }

        void Update()
        {
            float targetBlend = state == State.Hovered || state == State.Chosen ? 1f : 0f;
            blend = Mathf.SmoothDamp(blend, targetBlend, ref blendVelocity, PoseTime, Mathf.Infinity, Time.unscaledDeltaTime);
            brightness = Mathf.SmoothDamp(brightness, TargetBrightness(), ref brightnessVelocity, PoseTime, Mathf.Infinity, Time.unscaledDeltaTime);
            ApplyPose();
            ApplyTint();
        }

        void ApplyPose()
        {
            if (!restCaptured || Pivot == null)
                return;
            Pivot.localPosition = pivotRest + HoverOffset * blend;
            Pivot.localRotation = Quaternion.Euler(Mathf.Lerp(RestLean, HoverLean, blend), 0f, 0f);
            Pivot.localScale = pivotScale * Mathf.Lerp(1f, HoverScale, blend);
        }

        void ApplyTint()
        {
            if (Body == null)
                return;
            block ??= new MaterialPropertyBlock();
            Material[] materials = Body.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                    continue;
                Color baseColor = materials[i].GetColor(BaseColorId);
                Body.GetPropertyBlock(block, i);
                block.SetColor(BaseColorId, new Color(baseColor.r * brightness, baseColor.g * brightness, baseColor.b * brightness, baseColor.a));
                Body.SetPropertyBlock(block, i);
            }
        }
    }
}
