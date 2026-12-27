using TMPro;
using UnityEngine;

/// <summary>
/// Victory screen. The call-to-action copy stays hidden for a moment after the screen appears, then fades in.
/// At the end of a Descent that has its own words here, they replace what's written in the scene.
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
    };

    TextMeshProUGUI _callToAction;
    float _alpha;
    float _targetAlpha;
    float _delay;

    public override void Init()
    {
        CacheCallToAction();
        SetAlpha(0f);
    }

    public override void Enter(bool instant = false)
    {
        CacheCallToAction();
        // Leaving this screen reloads the scene, so the text written there comes back by itself.
        DescentWords words = System.Array.Find(Words, w => w.Descent != Descent.None && w.Descent == Descents.ThisRun);
        if (words != null && _callToAction != null)
            _callToAction.text = Descents.JustUnlocked != Descent.None ? words.Finished + "\n\n" + words.NextUnlocked : words.Finished;

        BeginCallToActionFade();
        base.Enter(instant);
    }

    public override void Exit(bool instant = false)
    {
        base.Exit(instant);
        _delay = 0f;
        _targetAlpha = _alpha;
        if (instant)
            SetAlpha(0f);
    }

    protected override void Update()
    {
        base.Update();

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
