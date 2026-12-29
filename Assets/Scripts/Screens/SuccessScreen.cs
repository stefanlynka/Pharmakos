using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Victory screen: Hades' throne in the menu's temple, empty, with the gods seated either side of it and lightning in the
/// windows (<see cref="Shot"/>: the screen's own camera and lights in 3DAreas/MenuTemple, on only while this shows). The
/// call-to-action copy stays hidden for a moment after the screen appears, then fades in.
/// At the end of a Descent that has its own words here, they replace what's written in the scene. A demo build
/// (ActSettings.Demo) has words of its own, and a button to the store page.
/// </summary>
public class SuccessScreen : Screen
{
    const string CallToActionObjectName = "CallToActionText";
    const float CallToActionDelay = 2f;
    const float CallToActionFadeDuration = 0.6f;

    [System.Serializable]
    public class DescentWords
    {
        public Descent Descent;
        [TextArea(2, 6)] public string Finished;
        [Tooltip("Added under it the first time, when the next Descent unlocks.")]
        [TextArea(2, 6)] public string NextUnlocked;
    }

    [Tooltip("What the end of each Descent says. A Descent that isn't listed (and every run while Descents are off) shows the scene's own text.")]
    public DescentWords[] Words =
    {
        new DescentWords
        {
            Descent = Descent.First,
            Finished = "You have finished the First Descent.",
            NextUnlocked = "The Second Descent is open.\nThe road goes on, through the land of the dead.",
        },
        new DescentWords
        {
            Descent = Descent.Second,
            Finished = "You have finished the Second Descent.",
            NextUnlocked = "The Third Descent is open.\nOnly the Styx lies between you and the throne.",
        },
        new DescentWords
        {
            Descent = Descent.Third,
            Finished = "You have finished the Third Descent, and the game!\nThanks for playing!",
        },
    };

    [Header("Demo builds")]
    [Tooltip("What winning the demo's one Descent says.")]
    [TextArea(4, 10)] public string DemoWords =
        "You have finished the First Descent, and the demo!\n\n"
        + "The full game goes deeper: two more Descents, with more bosses, rituals and cards. Coming soon.\n\n"
        + "If you want to help the game grow, please wishlist it and leave a review with what you'd like to see. Thanks for playing!";
    [Tooltip("Opens ActSettings' Store Page. Only shown in demo builds.")]
    public Button WishlistButton;

    public RunSummary Summary;

    [Header("The throne")]
    [Tooltip("Holds this screen's camera and extra lights; inactive in the scene.")]
    public GameObject Shot;
    [Tooltip("The temple's lightning belongs to the menu's opening flight; it is borrowed here.")]
    public MenuIntro Lightning;
    public float FirstStrikeDelay = 0.5f;
    [Tooltip("Seconds between strikes, picked at random in this range.")]
    public Vector2 StrikeEvery = new Vector2(7f, 13f);
    [Range(0f, 1f)] public float StrikeStrength = 0.8f;
    [Range(0f, 1f)] public float ThunderVolume = 0.45f;

    float _nextStrike;
    float _sinceStrike = -1f;

    TextMeshProUGUI _callToAction;
    float _alpha;
    float _targetAlpha;
    float _delay;

    public override void Init()
    {
        CacheCallToAction();
        SetAlpha(0f);
        if (WishlistButton != null)
            WishlistButton.onClick.AddListener(OpenStorePage);
    }

    public override void Enter(bool instant = false)
    {
        CacheCallToAction();
        // Leaving this screen reloads the scene, so the text written there comes back by itself.
        string text = TextFor(Descents.ThisRun);
        if (text != null && _callToAction != null)
            _callToAction.text = text;
        if (WishlistButton != null)
            WishlistButton.gameObject.SetActive(Descents.Demo && !string.IsNullOrEmpty(ActSettings.Get().StorePage));

        BeginCallToActionFade();
        if (Summary != null) Summary.Fill();
        if (Shot != null) Shot.SetActive(true);
        _nextStrike = FirstStrikeDelay;
        base.Enter(instant);
    }

    /// <summary>What to say at the end of this Descent. Null: what's written in the scene.</summary>
    string TextFor(Descent descent)
    {
        if (Descents.Demo)
            return descent == Descent.First ? DemoWords : null; // null: a run saved before the Descents, which went to the Throne

        DescentWords words = System.Array.Find(Words, w => w.Descent != Descent.None && w.Descent == descent);
        if (words == null) return null;
        return Descents.JustUnlocked != Descent.None ? words.Finished + "\n\n" + words.NextUnlocked : words.Finished;
    }

    void OpenStorePage()
    {
        BugReport.Step("Store page opened from the Success screen");
        Application.OpenURL(ActSettings.Get().StorePage);
    }

    public override void Exit(bool instant = false)
    {
        base.Exit(instant);
        if (Shot != null && Shot.activeSelf)
        {
            Shot.SetActive(false);
            _sinceStrike = -1f;
            if (Lightning != null) Lightning.PoseLightning(-1f, 0f);
        }
        _delay = 0f;
        _targetAlpha = _alpha;
        if (instant)
            SetAlpha(0f);
    }

    protected override void Update()
    {
        base.Update();
        if (IsActive) UpdateLightning();

        if (_callToAction == null)
            return;

        if (_delay > 0f)
        {
            _delay -= Time.deltaTime;
            return;
        }

        if (Mathf.Approximately(_alpha, _targetAlpha))
            return;

        float duration = Mathf.Max(0.01f, CallToActionFadeDuration);
        _alpha = Mathf.MoveTowards(_alpha, _targetAlpha, Time.deltaTime / duration);
        _callToAction.alpha = _alpha;
    }

    void UpdateLightning()
    {
        if (Lightning == null) return;

        _nextStrike -= Time.deltaTime;
        if (_nextStrike <= 0f)
        {
            _nextStrike = Random.Range(StrikeEvery.x, StrikeEvery.y);
            _sinceStrike = 0f;
            Lightning.PlayThunderAt(ThunderVolume);
        }
        if (_sinceStrike < 0f) return;

        _sinceStrike += Time.deltaTime;
        // Off with the Screen Flashes option, like every other flash.
        Lightning.PoseLightning(_sinceStrike, StrikeStrength * GameSettings.ScreenFlashScale);
        if (_sinceStrike > Lightning.LightningDuration) _sinceStrike = -1f;
    }

    void BeginCallToActionFade()
    {
        CacheCallToAction();
        _delay = CallToActionDelay;
        _targetAlpha = 1f;
        SetAlpha(0f);
    }

    void CacheCallToAction()
    {
        if (_callToAction != null)
            return;

        Transform child = transform.Find(CallToActionObjectName);
        if (child != null)
            _callToAction = child.GetComponent<TextMeshProUGUI>();

        if (_callToAction == null)
            Debug.LogWarning("SuccessScreen: CallToActionText was not found.");
    }

    void SetAlpha(float alpha)
    {
        _alpha = alpha;
        if (_callToAction != null)
            _callToAction.alpha = _alpha;
    }
}
