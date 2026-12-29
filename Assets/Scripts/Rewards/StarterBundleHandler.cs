using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The starting devotion screen: three gods' shrines in a dark sanctuary (3DAreas/StarterBundleArea/Sanctuary). The fires
/// light one after another as the player arrives; choosing a god (a click anywhere on its shrine, or the arrow keys) makes
/// its fire flare and the others sink to embers, and the camera leans towards it. Nothing is chosen at first, so Continue
/// waits for a choice.
/// </summary>
public class StarterBundleHandler : MonoBehaviour
{
    public Camera StarterBundleCamera;
    [Tooltip("Left to right.")]
    public List<StarterBundleBucket> BundleBuckets = new List<StarterBundleBucket>();
    public Button ContinueButton;

    [Header("Arriving")]
    [Tooltip("Seconds of darkness after the screen appears (the screen change clears over the first half second).")]
    public float FirstFireDelay = 0.45f;
    public float FireInterval = 0.28f;
    [Tooltip("The camera starts this far from its place (sideways, up, closer) and draws back as the fires light, from the gods down to what they offer.")]
    public Vector3 ArriveFrom = new Vector3(0f, 5f, 12f);
    public float ArriveTime = 1.5f;

    [Header("Camera")]
    [Tooltip("How far the camera swings sideways when an outer shrine is chosen.")]
    public float SwingAside = 4.5f;
    [Tooltip("Degrees it turns back as it swings, so all three shrines stay in the frame.")]
    public float SwingTurn = 2.9f;
    [Tooltip("How far it moves in once a shrine is chosen.")]
    public float MoveIn = 0.8f;
    public float LeanTime = 0.7f;

    public List<StarterBundle> StarterBundles = new List<StarterBundle>();
    public Dictionary<ViewTarget, StarterBundleBucket> BucketsByTarget = new Dictionary<ViewTarget, StarterBundleBucket>();
    public StarterBundleBucket SelectedBucket;

    Vector3 restPosition;
    Quaternion restRotation;
    bool restKnown;
    float arrival;         // 1 as the screen opens, 0 once the camera is in its place
    Vector3 lean;          // x: -1 to 1 towards the chosen shrine, z: 0 to 1 closer
    Vector3 leanVelocity;
    Coroutine arriving;

    public void Load()
    {
        if (View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Activate(StarterBundleCamera, () => false, MenuSelectionHandler.CardHover.EnlargedBeside);

        StarterBundles = Controller.Instance.ProgressionHandler.GetStarterBundles();
        BucketsByTarget.Clear();
        SelectedBucket = null;
        for (int i = 0; i < BundleBuckets.Count; i++)
        {
            BundleBuckets[i].Load(StarterBundles[i], BundleClicked);
            BucketsByTarget[BundleBuckets[i].ViewTarget] = BundleBuckets[i];
            BundleBuckets[i].Shrine.Douse();
        }
        if (ContinueButton != null) ContinueButton.interactable = false;

        RestCamera();
        if (arriving != null) StopCoroutine(arriving);
        arriving = StartCoroutine(LightTheFires());
    }

    // The middle fire first, then the two beside it, so the hall opens outwards.
    IEnumerator LightTheFires()
    {
        yield return new WaitForSecondsRealtime(FirstFireDelay);
        int middle = BundleBuckets.Count / 2;
        for (int step = 0; step <= middle; step++)
        {
            for (int i = 0; i < BundleBuckets.Count; i++)
                if (Mathf.Abs(i - middle) == step && SelectedBucket == null)
                    BundleBuckets[i].Shrine.SetMood(DevotionShrine.Mood.Waiting);
            if (SelectedBucket == null) View.Instance.AudioHandler.PlayDevotionFire(step == 0 ? 0.8f : 0.5f);
            yield return new WaitForSecondsRealtime(FireInterval);
        }
        arriving = null;
    }

    void RestCamera()
    {
        Transform eye = StarterBundleCamera.transform;
        if (!restKnown)
        {
            restPosition = eye.localPosition;
            restRotation = eye.localRotation;
            restKnown = true;
        }
        lean = leanVelocity = Vector3.zero;
        arrival = 1f;
        PlaceCamera();
    }

    void Update()
    {
        if (!restKnown || StarterBundles.Count == 0) return;

        ReadKeys();

        ViewTarget hover = View.Instance.MenuSelectionHandler != null ? View.Instance.MenuSelectionHandler.CurrentHover : null;
        StarterBundleBucket hovered = hover != null ? hover.GetComponentInParent<StarterBundleBucket>() : null;
        foreach (StarterBundleBucket bucket in BundleBuckets)
            bucket.Shrine.SetHovered(bucket == hovered && bucket != SelectedBucket);

        int middle = BundleBuckets.Count / 2;
        Vector3 target = SelectedBucket == null
            ? Vector3.zero
            : new Vector3((BundleBuckets.IndexOf(SelectedBucket) - middle) / (float)Mathf.Max(1, middle), 0f, 1f);
        lean = Vector3.SmoothDamp(lean, target, ref leanVelocity, LeanTime * 0.4f, Mathf.Infinity, Time.unscaledDeltaTime);
        arrival = Mathf.MoveTowards(arrival, 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, FirstFireDelay + ArriveTime));
        PlaceCamera();
    }

    void PlaceCamera()
    {
        Transform eye = StarterBundleCamera.transform;
        float back = Mathf.SmoothStep(0f, 1f, arrival);
        eye.localPosition = restPosition + restRotation * (ArriveFrom * back + new Vector3(SwingAside * lean.x, 0f, MoveIn * lean.z));
        eye.localRotation = Quaternion.Euler(0f, -SwingTurn * lean.x, 0f) * restRotation;
    }

    void ReadKeys()
    {
        if (InputGuard.IsBlocked || Controller.Instance.GamePaused || CompendiumScreen.BlocksGameInput || ContentScrollView.BlocksGameInput) return;
        int step = 0;
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) step = -1;
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) step = 1;
        else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && SelectedBucket != null)
        {
            // Through the button, so it guards itself against a second press like a click does.
            if (ContinueButton != null) ContinueButton.onClick.Invoke();
            return;
        }
        if (step != 0) StepChoice(step);
    }

    /// <summary>Chooses the next shrine to the right (1) or left (-1); from nothing, the first one on that side.</summary>
    void StepChoice(int step)
    {
        int last = BundleBuckets.Count - 1;
        int at = SelectedBucket != null ? BundleBuckets.IndexOf(SelectedBucket) + step : (step > 0 ? 0 : last);
        Choose(BundleBuckets[Mathf.Clamp(at, 0, last)]);
    }

    public void BundleClicked(ViewTarget viewTarget)
    {
        if (viewTarget != null && BucketsByTarget.TryGetValue(viewTarget, out StarterBundleBucket bucket)) Choose(bucket);
    }

    void Choose(StarterBundleBucket chosen)
    {
        if (chosen == SelectedBucket) return;
        SelectedBucket = chosen;
        foreach (StarterBundleBucket bucket in BundleBuckets) bucket.SetSelected(bucket == chosen);
        if (ContinueButton != null) ContinueButton.interactable = true;
        View.Instance.AudioHandler.PlayDevotionFire(1f);
    }

    public void Continue()
    {
        if (SelectedBucket == null) return;

        Controller.Instance.AddCardsToPlayerDeck(SelectedBucket.StarterBundle.Cards);
        Controller.Instance.SetRituals(null, SelectedBucket.StarterBundle.Ritual);
        Controller.Instance.AddTrinket(SelectedBucket.StarterBundle.Trinket);

        BossBoons.NoteDevotionsNotTaken(StarterBundles.FindAll(b => b != SelectedBucket.StarterBundle).ConvertAll(b => b.Trinket));

        // Any boss boons (or Styx trinkets) unlocked: the player picks what to bring first.
        if (BossBoons.Offered().Count > 0)
            Controller.Instance.GoToStyxTrinketSelectScreen();
        else
            Controller.Instance.StartGame();
    }

    public void Hide()
    {
        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Deactivate();
        gameObject.SetActive(false);
    }
}

/// <summary>A starting devotion as a run offers it: the god's ritual, the cards drawn for it and a trinket.</summary>
public class StarterBundle
{
    public Ritual Ritual;
    public List<Card> Cards;
    public Trinket Trinket;
    /// <summary>How this god plays, in a few words.</summary>
    public string Line;

    public StarterBundle(Ritual ritual, List<Card> cards, Trinket trinket, string line = "")
    {
        Ritual = ritual;
        Cards = cards;
        Trinket = trinket;
        Line = line;
    }
}
