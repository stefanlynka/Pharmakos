using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pharmakos.Events
{
    /// <summary>
    /// The krater stage's reward: while a choice is hovered, what it gives stands on the altar beside the krater as the
    /// real thing (cards, trinket pucks, ritual stones, heartstring cords), each leaning in a black-glaze stand like the
    /// choice tablets, with the hover popup it has everywhere else (a trinket's text, a follower's keywords). After a
    /// choice the chosen reward stays until the event ends. Choices with nothing to show (remove a card, become the
    /// last enemy...) show nothing: their tablet's reward line says it.
    ///
    /// Objects are laid out left to right across <see cref="Spot"/>, centred on it, each scaled to its kind's width.
    /// The stands are real children (<see cref="Stands"/>), placed and sized by code per reward. Cards come from the
    /// view's card pool and go back to it; trinkets, rituals and heartstrings are instantiated once from their prefabs
    /// and reused.
    /// </summary>
    public class EventRewardDisplay : MonoBehaviour
    {
        [Tooltip("Where the reward stands: its foot, on the altar top. Objects spread across its X and lean back by Lean.")]
        public Transform Spot;
        public Camera StageCamera;
        [Tooltip("Stands for the leaning objects, one per object (two is the most a reward has). Placed and sized by code.")]
        public List<Transform> Stands = new List<Transform>();
        [Tooltip("The stands' width at scale 1 (the tablet stand mesh), to size them to each object.")]
        public float StandWidth = 0.69f;

        [Header("Objects")]
        public GameObject TrinketPrefab;
        public GameObject RitualPrefab;
        public GameObject HeartstringPrefab;

        [Header("Sizes (world width of one object)")]
        public float CardWidth = 0.34f;
        public float TrinketWidth = 0.34f;
        public float RitualWidth = 0.36f;
        public float HeartstringWidth = 0.32f;
        [Tooltip("Space between two objects.")]
        public float Gap = 0.035f;

        [Header("Pose")]
        [Tooltip("Lean back from upright, degrees: about the krater camera's elevation, so the objects face it.")]
        public float Lean = 36f;
        [Tooltip("Heartstrings lie on the altar rather than leaning in a stand: their lean, degrees (90 = flat).")]
        public float HeartstringLean = 72f;
        [Tooltip("How high the stands hold an object's foot (the tablet stand's top).")]
        public float StandHeight = 0.034f;

        [Header("Motion")]
        [Tooltip("Seconds for a reward to rise into place.")]
        public float RiseTime = 0.16f;
        [Tooltip("How far below its place a reward starts rising, world units.")]
        public float RiseDepth = 0.07f;

        [Header("Popups")]
        public PopupPosition PopupSide = PopupPosition.Above;

        enum Kind { Card, Trinket, Ritual, Heartstring }

        class Shown
        {
            public Kind Kind;
            public Transform Root;
            public Vector3 Rest;
            public ViewCard Card;
            public Trinket Trinket;
            public Ritual Ritual;
        }

        readonly List<Shown> shown = new List<Shown>();
        readonly List<ViewBuff> trinketViews = new List<ViewBuff>();
        readonly List<ViewRitual> ritualViews = new List<ViewRitual>();
        readonly List<GameObject> heartstringViews = new List<GameObject>();
        EventOutcomeData current;
        float shownAt;
        bool popupsShown;
        bool popupsHeld;   // HidePopups after a choice: keep them down until the reward changes

        public bool IsShowing => current != null;

        /// <summary>Shows what <paramref name="outcome"/> gives; nothing for outcomes with nothing to hold.</summary>
        public void Show(EventOutcomeData outcome)
        {
            if (outcome == current && outcome != null)
                return;
            Clear();
            if (outcome == null)
                return;

            switch (outcome.OutcomeType)
            {
                case EventOutcomeType.GainCard:
                    foreach (string name in outcome.RewardInfo)
                    {
                        Card card = EventOutcomePreview.TryCreateCard(name);
                        if (card != null && shown.Count < 2)
                            AddCard(card);
                    }
                    break;
                case EventOutcomeType.GainTrinket:
                    foreach (string name in outcome.RewardInfo)
                    {
                        Trinket trinket = EventOutcomePreview.TryCreateTrinket(name);
                        if (trinket != null && shown.Count < 2)
                            AddTrinket(trinket);
                    }
                    break;
                case EventOutcomeType.GainRituals:
                    foreach (string name in outcome.RewardInfo)
                    {
                        Ritual ritual = EventOutcomePreview.TryCreateRitual(name);
                        if (ritual != null && shown.Count < 2)
                            AddRitual(ritual);
                    }
                    break;
                case EventOutcomeType.GainHeartstring:
                    int amount = Mathf.Clamp(EventOutcomePreview.HeartstringAmount(outcome.RewardInfo), 1, 2);
                    for (int i = 0; i < amount; i++)
                        AddHeartstring();
                    break;
            }

            if (shown.Count == 0)
                return;

            current = outcome;
            Layout();
            shownAt = Time.unscaledTime;
            popupsShown = false;
            UpdateRise();
        }

        /// <summary>Takes the reward away and its popups with it.</summary>
        public void Hide()
        {
            Clear();
        }

        /// <summary>Hides the popups but leaves the objects (after a choice, while the result is read).</summary>
        public void HidePopups()
        {
            popupsHeld = true;
            if (!popupsShown)
                return;
            popupsShown = false;
            PopupScreenHandler popups = PopupScreenHandler.Instance;
            if (popups == null)
                return;
            foreach (Shown item in shown)
                popups.HideTextPopup(item.Root);
            popups.HideImagePopup(PopupSlot.One);
            popups.HideImagePopup(PopupSlot.Two);
            popups.HideHandKeywordReminders(PopupSlot.One);
            popups.HideHandKeywordReminders(PopupSlot.Two);
        }

        void Clear()
        {
            HidePopups();
            popupsHeld = false;
            foreach (Shown item in shown)
            {
                if (item.Kind == Kind.Card && item.Card != null && View.Instance != null)
                {
                    item.Card.transform.SetParent(null, false);
                    View.Instance.ReleaseCard(item.Card);
                }
                else if (item.Root != null)
                {
                    item.Root.gameObject.SetActive(false);
                }
            }
            shown.Clear();
            foreach (Transform stand in Stands)
            {
                if (stand != null)
                    stand.gameObject.SetActive(false);
            }
            current = null;
        }

        void AddCard(Card card)
        {
            if (View.Instance == null)
                return;
            ViewCard view = View.Instance.MakeNewViewCard(card, false);
            if (view == null)
                return;
            view.transform.SetParent(Spot, false);
            view.gameObject.SetActive(true);
            view.Load(card, null);
            view.SetDescriptiveMode(true);
            view.SetHighlight(false);
            if (view.CardCollider != null)
                view.CardCollider.enabled = false;
            shown.Add(new Shown { Kind = Kind.Card, Root = view.transform, Card = view });
        }

        void AddTrinket(Trinket trinket)
        {
            ViewBuff view = TakeView(trinketViews, TrinketPrefab, trinketViews.Count(v => v.gameObject.activeSelf));
            if (view == null)
                return;
            view.SetBuffData(trinket.MyEffect, trinket.GetDescriptionData());
            view.SetVisible(true);
            view.SetHighlight(false);
            view.SetOnClick(null);
            foreach (Collider c in view.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            shown.Add(new Shown { Kind = Kind.Trinket, Root = view.transform, Trinket = trinket });
        }

        void AddRitual(Ritual ritual)
        {
            ViewRitual view = TakeView(ritualViews, RitualPrefab, ritualViews.Count(v => v.gameObject.activeSelf));
            if (view == null)
                return;
            view.Init(ritual, false);
            // The altar carries its own spotlight, sized for the board; the stage's brazier lights it here.
            foreach (Light light in view.GetComponentsInChildren<Light>(true))
                light.enabled = false;
            shown.Add(new Shown { Kind = Kind.Ritual, Root = view.transform, Ritual = ritual });
        }

        void AddHeartstring()
        {
            int index = 0;
            while (index < heartstringViews.Count && heartstringViews[index].activeSelf)
                index++;
            if (index >= heartstringViews.Count)
            {
                if (HeartstringPrefab == null)
                    return;
                GameObject made = Instantiate(HeartstringPrefab, Spot);
                heartstringViews.Add(made);
            }
            GameObject view = heartstringViews[index];
            view.SetActive(true);
            shown.Add(new Shown { Kind = Kind.Heartstring, Root = view.transform });
        }

        T TakeView<T>(List<T> pool, GameObject prefab, int inUse) where T : Component
        {
            if (inUse < pool.Count)
            {
                T reused = pool[inUse];
                reused.gameObject.SetActive(true);
                return reused;
            }
            if (prefab == null)
                return null;
            GameObject made = Instantiate(prefab, Spot);
            made.name = prefab.name;
            T view = made.GetComponent<T>();
            if (view == null)
            {
                Destroy(made);
                return null;
            }
            pool.Add(view);
            return view;
        }

        float WidthOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Card: return CardWidth;
                case Kind.Trinket: return TrinketWidth;
                case Kind.Ritual: return RitualWidth;
                default: return HeartstringWidth;
            }
        }

        void Layout()
        {
            float total = -Gap;
            foreach (Shown item in shown)
                total += WidthOf(item.Kind) + Gap;

            float x = -total * 0.5f;
            for (int i = 0; i < shown.Count; i++)
            {
                Shown item = shown[i];
                float width = WidthOf(item.Kind);
                float centre = x + width * 0.5f;
                x += width + Gap;

                Transform root = item.Root;
                if (root.parent != Spot)
                    root.SetParent(Spot, false);
                bool flat = item.Kind == Kind.Heartstring;
                float lean = flat ? HeartstringLean : Lean;

                // Fit the object's own size to the width, with its foot on the stand (or the altar).
                root.localRotation = Quaternion.Euler(lean, 0f, 0f);
                root.localScale = Vector3.one;
                root.localPosition = Vector3.zero;
                Bounds local = LocalBounds(root);
                float scale = local.size.x > 1e-4f ? width / local.size.x : 1f;
                root.localScale = Vector3.one * scale;
                // The object's own centre and foot (in its upright frame) after scaling.
                Vector3 centreOffset = new Vector3(local.center.x, local.center.y, local.center.z) * scale;
                float halfHeight = local.extents.y * scale;
                Quaternion rot = root.localRotation;
                Vector3 foot = new Vector3(centre, flat ? 0.004f : StandHeight, 0f);
                // Put the bottom-centre of the upright object at the foot, then lean it about there.
                Vector3 uprightOffset = -centreOffset + new Vector3(0f, halfHeight, 0f);
                item.Rest = foot + rot * uprightOffset;
                root.localPosition = item.Rest;

                if (!flat && i < Stands.Count && Stands[i] != null)
                {
                    Transform stand = Stands[i];
                    stand.gameObject.SetActive(true);
                    stand.localPosition = new Vector3(centre, 0f, 0f);
                    stand.localRotation = Quaternion.identity;
                    stand.localScale = new Vector3((width + 0.05f) / StandWidth, 1f, 1f);
                }
            }
        }

        /// <summary>Bounds of a root's renderers in its own unrotated, unscaled frame (taken with it at identity).</summary>
        static Bounds LocalBounds(Transform root)
        {
            Quaternion rot = root.rotation;
            Vector3 pos = root.position;
            Vector3 scale = root.localScale;
            root.rotation = Quaternion.identity;
            root.localScale = Vector3.one;
            bool any = false;
            Bounds b = new Bounds();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r.GetComponent<TMPro.TMP_SubMesh>() != null)
                    continue;
                if (r.gameObject.name.StartsWith("Highlight"))
                    continue;
                Bounds rb = r.bounds;
                if (!any) { b = rb; any = true; }
                else b.Encapsulate(rb);
            }
            Vector3 lossy = root.lossyScale;
            root.rotation = rot;
            root.position = pos;
            root.localScale = scale;
            if (!any)
                return new Bounds(Vector3.zero, Vector3.one * 0.1f);
            // world -> the root's frame at identity rotation (only translation and scale apply)
            Vector3 c = b.center - pos;
            Vector3 inv = new Vector3(1f / Mathf.Max(lossy.x, 1e-6f), 1f / Mathf.Max(lossy.y, 1e-6f), 1f / Mathf.Max(lossy.z, 1e-6f));
            return new Bounds(Vector3.Scale(c, inv), Vector3.Scale(b.size, inv));
        }

        void Update()
        {
            if (current == null)
                return;
            UpdateRise();
            if (!popupsShown && !popupsHeld && Time.unscaledTime - shownAt >= RiseTime)
                ShowPopups();
        }

        void UpdateRise()
        {
            float t = RiseTime > 0f ? Mathf.Clamp01((Time.unscaledTime - shownAt) / RiseTime) : 1f;
            float ease = 1f - (1f - t) * (1f - t);
            foreach (Shown item in shown)
            {
                if (item.Root != null)
                    item.Root.localPosition = item.Rest + Vector3.down * (RiseDepth * (1f - ease));
            }
        }

        void ShowPopups()
        {
            // Not while the screen changes (they'd be dropped at once): try again next frame. Covers (pause, deck
            // viewers, the pointer over UI) are PopupScreenHandler's: it holds the popups back and brings them back.
            PopupScreenHandler popups = PopupScreenHandler.Instance;
            if (popups == null || HoverGate.ScreenChanging)
                return;
            popupsShown = true;
            for (int i = 0; i < shown.Count; i++)
            {
                Shown item = shown[i];
                PopupSlot slot = i == 0 ? PopupSlot.One : PopupSlot.Two;
                switch (item.Kind)
                {
                    case Kind.Card:
                        if (item.Card != null && item.Card.Card is Follower follower)
                            popups.ShowHandKeywordReminders(follower, item.Root, slot, StageCamera);
                        break;
                    case Kind.Trinket:
                        PlayerEffectDescriptionData data = item.Trinket.GetDescriptionData();
                        string description = data != null && !string.IsNullOrEmpty(data.Description) ? data.Description : item.Trinket.Description;
                        if (data != null && data.HoverCard != null)
                            popups.ShowCardPopup(data.HoverCard, item.Root, PopupSide, slot, StageCamera, reminderText: description);
                        else
                            popups.ShowTextPopup(description, item.Root, PopupSide, StageCamera, showKeywordReminders: true);
                        break;
                }
            }
        }
    }
}
