using System.Collections;
using System.Collections.Generic;
using Pharmakos.Events;
using UnityEngine;

public class EventHandler : MonoBehaviour
{
    public SpriteRenderer EventBackground;
    public Camera EventCamera;
    public EventScreenHandler EventScreenHandler;
    public List<EventDefinition> Events = new List<EventDefinition>();

    [Header("Krater stage")]
    [Tooltip("Stages events that have a Frieze: the myth painted round a krater, choices on tablets.")]
    public EventKraterStage KraterStage;
    [Tooltip("Seconds from the krater stage appearing (under the fade through black) to its story starting.")]
    public float KraterTextDelay = 0.7f;

    [Header("Camera (intro)")]
    [Tooltip("Seconds from the event screen appearing (under the fade through black) to its text starting to type.")]
    public float FadeInDuration = 2.0f;
    public float ZoomedInOrthographicSize = 1.6f;

    [Tooltip("Optional transform that marks the close-up focus point.")]
    public Transform ZoomFocusPoint;

    [Header("Event image intro")]
    [Tooltip("Realtime wait after the intro fade finishes, before the event image begins moving and scaling toward the end pose (runs in parallel with body text typing).")]
    public float HoldBeforeZoomOutDuration = 3.0f;
    [Tooltip("How long the event image takes to reach the end local position and scale.")]
    public float ZoomOutDuration = 6.0f;
    public Vector3 EventImageEndLocalPosition = Vector3.zero;
    public Vector3 EventImageEndLocalScale = new Vector3(6f, 6f, 1f);

    EventDefinition _currentDefinition;
    Coroutine _sequenceRoutine;
    Coroutine _eventImageIntroRoutine;
    System.Action _onEventComplete;
    bool _eventRunning;
    // Fade-out to request on the leave transition so the heartstring strum finishes before the camera swap.
    const float HeartstringStrumTail = 0.05f;
    float _heartstringDepartureFadeOut = -1f;
    bool _usingKrater;

    /// <summary>The camera showing the current event: the krater stage's, or the backdrop camera.</summary>
    public Camera ActiveCamera => _usingKrater && KraterStage != null && KraterStage.StageCamera != null
        ? KraterStage.StageCamera
        : EventCamera;

    /// <summary>How far <see cref="ActiveCamera"/> is from what it looks at.</summary>
    public float FocusDistance => _usingKrater && KraterStage != null && KraterStage.StageCamera != null && KraterStage.Krater != null
        ? Vector3.Distance(KraterStage.StageCamera.transform.position, KraterStage.Krater.position)
        : 12f;

    /// <summary><paramref name="waiting"/>: the event The Watchman already showed on this hex, if any (an asset name).</summary>
    public void BeginRandomEvent(System.Action onEventComplete, string waiting = null)
    {
        if (Events == null || Events.Count == 0)
        {
            Debug.LogError("EventHandler: no events configured. Add Event Definition assets to the Events list.");
            onEventComplete?.Invoke();
            return;
        }

        var encountered = Controller.Instance.EncounteredEventsThisRun;

        ProgressionHandler progression = Controller.Instance.ProgressionHandler;

        // What the map named is what's here, whatever else would be picked now.
        EventDefinition foreseen = FindWaiting(waiting);
        if (foreseen != null)
        {
            if (progression != null && progression.IsFirstEventForced(out string next) && next == foreseen.name)
                progression.TryTakeForcedFirstEvent(out _);
            encountered.Add(foreseen);
            BeginEvent(foreseen, onEventComplete);
            return;
        }

        // Testing: ProgressionHandler.FORCED_FIRST_EVENT picks the run's first event.
        if (progression != null && progression.TryTakeForcedFirstEvent(out string forcedName))
        {
            EventDefinition forced = Events.Find(e => e != null && e.name == forcedName);
            if (forced == null)
                Debug.LogError("FORCED_FIRST_EVENT not found in EventHandler.Events: " + forcedName);
            else if (!IsEventAvailable(forced))
                Debug.LogWarning("FORCED_FIRST_EVENT " + forcedName + " isn't available yet (it needs a previous combat); picking at random.");
            else
            {
                encountered.Add(forced);
                BeginEvent(forced, onEventComplete);
                return;
            }
        }

        List<EventDefinition> pool = AvailableEvents();
        if (pool.Count == 0)
        {
            Debug.LogWarning("EventHandler: all events have already been encountered this run.");
            onEventComplete?.Invoke();
            return;
        }

        int idx = Controller.Instance.MetaRNG.Next(0, pool.Count);
        var def = pool[idx];
        encountered.Add(def);
        BeginEvent(def, onEventComplete);
    }

    List<EventDefinition> AvailableEvents() =>
        Events.FindAll(e => e != null && !Controller.Instance.EncounteredEventsThisRun.Contains(e) && IsEventAvailable(e));

    /// <summary>
    /// The Watchman (Boons/Watchman.cs): the event a hex will hold, decided before the player goes there. It isn't used up
    /// until it's met. <paramref name="alreadySeen"/>: events waiting on the hexes beside it.
    /// </summary>
    public string ForeseeEvent(CustomRandom rng, HashSet<string> alreadySeen)
    {
        ProgressionHandler progression = Controller.Instance.ProgressionHandler;
        if (progression != null && progression.IsFirstEventForced(out string forced) && FindWaiting(forced) != null)
            return forced;

        List<EventDefinition> pool = AvailableEvents();
        List<EventDefinition> unseen = pool.FindAll(e => !alreadySeen.Contains(e.name));
        if (unseen.Count > 0) pool = unseen;
        return pool.Count > 0 ? pool[rng.Next(0, pool.Count)].name : null;
    }

    /// <summary>A foreseen event, if it can still be met; null otherwise.</summary>
    public EventDefinition FindWaiting(string eventName) =>
        string.IsNullOrEmpty(eventName) ? null : AvailableEvents().Find(e => e.name == eventName);

    /// <summary>
    /// Events offering "become enemy from previous combat" (Pygmalion) need a recorded
    /// non-tutorial combat this run. The launch content push's events follow ActSettings.
    /// </summary>
    static bool IsEventAvailable(EventDefinition definition)
    {
        if (definition.LaunchContent && !ActSettings.Get().EventsOn)
            return false;

        if (!RequiresPreviousCombat(definition))
            return true;

        ProgressionHandler progression = Controller.Instance.ProgressionHandler;
        return progression != null && progression.HasLastFoughtEnemy;
    }

    static bool RequiresPreviousCombat(EventDefinition definition)
    {
        if (definition.Options == null) return false;
        foreach (EventOptionData option in definition.Options)
        {
            if (option?.Outcome != null && option.Outcome.OutcomeType == EventOutcomeType.BecomeLastEnemy)
                return true;
        }
        return false;
    }

    public void BeginEvent(EventDefinition eventDefinition, System.Action onEventComplete)
    {
        _eventRunning = true;
        _currentDefinition = eventDefinition;
        _onEventComplete = onEventComplete;
        if (eventDefinition != null)
            EncounterRecord.NoteEvent(eventDefinition.name); // its Compendium page
        _usingKrater = eventDefinition != null && eventDefinition.UsesKrater && KraterStage != null;
        if (EventScreenHandler != null)
            EventScreenHandler.HideContinue();

        if (_usingKrater)
        {
            if (EventCamera != null)
                EventCamera.gameObject.SetActive(false);
            if (EventBackground != null)
                EventBackground.gameObject.SetActive(false);
            if (_sequenceRoutine != null)
                StopCoroutine(_sequenceRoutine);
            _sequenceRoutine = StartCoroutine(RunKraterSequence());
            return;
        }

        if (KraterStage != null)
            KraterStage.Hide();
        if (EventCamera != null)
            EventCamera.gameObject.SetActive(true);

        if (_eventImageIntroRoutine != null)
        {
            StopCoroutine(_eventImageIntroRoutine);
            _eventImageIntroRoutine = null;
        }

        if (_sequenceRoutine != null)
            StopCoroutine(_sequenceRoutine);
        _sequenceRoutine = StartCoroutine(RunEventSequence());
    }

    IEnumerator RunEventSequence()
    {
        if (!_eventRunning || _currentDefinition == null)
        {
            CompleteAndReturn();
            yield break;
        }

        string eventBodyText = _currentDefinition.EventText;

        if (EventBackground != null)
        {
            EventBackground.gameObject.SetActive(true);
            EventBackground.sprite = _currentDefinition.BackgroundImage;
            EventBackground.transform.localPosition = _currentDefinition.ImageStartingPosition;
            EventBackground.transform.localScale = _currentDefinition.ImageStartingScale;
        }
        if (EventScreenHandler != null)
        {
            EventScreenHandler.ApplySummaryPosition(_currentDefinition.SummaryPosition);
            EventScreenHandler.HideAllOptions();
            EventScreenHandler.SetOptionsInteractable(false);
            EventScreenHandler.ClearEventText();

            EventScreenHandler.LoadOptions(_currentDefinition.Options, OnOptionSelected);
            EventScreenHandler.HideOutcomePreview();
            EventScreenHandler.SetOptionsInteractable(true);
        }

        if (EventCamera != null)
        {
            EventCamera.orthographicSize = ZoomedInOrthographicSize;
            if (ZoomFocusPoint != null)
            {
                var p = EventCamera.transform.position;
                EventCamera.transform.position = new Vector3(ZoomFocusPoint.position.x, ZoomFocusPoint.position.y, p.z);
            }
        }

        float fade = Mathf.Max(0.01f, FadeInDuration);
        for (float t = 0f; t < fade; t += Time.deltaTime)
        {
            if (!_eventRunning)
                yield break;
            yield return null;
        }

        if (!_eventRunning)
            yield break;

        _eventImageIntroRoutine = StartCoroutine(RunEventImageIntroCoroutine());

        if (EventScreenHandler != null)
            yield return StartCoroutine(EventScreenHandler.PlayEventBodyTyping(eventBodyText));

        if (!_eventRunning)
            yield break;

        if (_eventImageIntroRoutine != null)
        {
            yield return _eventImageIntroRoutine;
            _eventImageIntroRoutine = null;
        }
    }

    IEnumerator RunKraterSequence()
    {
        EventDefinition definition = _currentDefinition;
        if (EventScreenHandler != null)
        {
            EventScreenHandler.HideAllOptions();
            EventScreenHandler.ApplyKraterSummary(definition.Title);
            EventScreenHandler.ClearEventText();
        }

        KraterStage.OptionHovered -= OnKraterOptionHovered;
        KraterStage.OptionChosen -= OnKraterOptionChosen;
        KraterStage.OptionHovered += OnKraterOptionHovered;
        KraterStage.OptionChosen += OnKraterOptionChosen;
        KraterStage.Show(definition, ChoiceText, RewardText, CanChooseOption);

        for (float t = 0f; t < KraterTextDelay; t += Time.deltaTime)
        {
            if (!_eventRunning)
                yield break;
            yield return null;
        }

        if (_eventRunning && EventScreenHandler != null)
            yield return StartCoroutine(EventScreenHandler.PlayEventBodyTyping(definition.EventText));
    }

    string ChoiceText(int optionIndex) => StripRewardLine(_currentDefinition.Options[optionIndex].OptionText);

    string RewardText(int optionIndex) => EventOutcomePreview.Describe(_currentDefinition.Options[optionIndex].Outcome);

    // Older option text ends with a hand-typed "(Gain Card)" line; the krater writes that line from the outcome.
    static string StripRewardLine(string optionText)
    {
        if (string.IsNullOrEmpty(optionText))
            return string.Empty;
        string text = optionText.Trim();
        int open = text.LastIndexOf('(');
        if (open > 0 && text.EndsWith(")"))
            text = text.Substring(0, open).Trim();
        return text;
    }

    bool CanChooseOption(int optionIndex)
    {
        EventOutcomeData outcome = _currentDefinition.Options[optionIndex].Outcome;
        return outcome == null
            || outcome.HeartstringCost <= 0
            || Controller.Instance.RunHeartStrings >= outcome.HeartstringCost;
    }

    // The hovered choice's reward stands on the altar beside the krater (EventRewardDisplay), with its own popups.
    void OnKraterOptionHovered(int optionIndex)
    {
        EventRewardDisplay display = KraterStage != null ? KraterStage.RewardDisplay : null;
        if (display == null || _currentDefinition == null)
            return;
        if (optionIndex < 0 || optionIndex >= _currentDefinition.Options.Count)
            display.Hide();
        else
            display.Show(_currentDefinition.Options[optionIndex].Outcome);
    }

    void OnKraterOptionChosen(int optionIndex)
    {
        if (!_eventRunning || _currentDefinition == null)
            return;
        var options = _currentDefinition.Options;
        if (options == null || optionIndex < 0 || optionIndex >= options.Count)
            return;

        KraterStage.ShowChoice(optionIndex);
        if (EventScreenHandler != null)
            EventScreenHandler.CancelEventBodyTyping();

        EventOptionData option = options[optionIndex];
        // The chosen reward stays on the altar while the closing text is read; its popups go.
        if (KraterStage.RewardDisplay != null)
        {
            KraterStage.RewardDisplay.Show(option.Outcome);
            KraterStage.RewardDisplay.HidePopups();
        }
        if (option.Outcome != null && option.Outcome.OutcomeType == EventOutcomeType.CopyCardInDeck)
        {
            BeginCopyCardSelection();
            return;
        }

        ApplyOutcome(option.Outcome);
        CloseKraterEvent(option.ResultText);
    }

    /// <summary>
    /// Ends a krater event on its closing text and, with What the Serpent Saw, the next memory. With neither, it ends at once.
    /// </summary>
    void CloseKraterEvent(string resultText)
    {
        if (EventScreenHandler == null)
        {
            CompleteAndReturn();
            return;
        }

        string memory = SerpentMemories.TellNext();
        string closing = string.IsNullOrEmpty(memory) ? resultText
            : string.IsNullOrEmpty(resultText) ? "<i>" + memory + "</i>"
            : resultText + "\n\n<i>" + memory + "</i>";
        if (string.IsNullOrEmpty(closing))
        {
            CompleteAndReturn();
            return;
        }

        if (_sequenceRoutine != null)
            StopCoroutine(_sequenceRoutine);
        _sequenceRoutine = StartCoroutine(ShowResult(closing));
    }

    IEnumerator ShowResult(string resultText)
    {
        EventScreenHandler.ShowContinue(CompleteAndReturn);
        yield return StartCoroutine(EventScreenHandler.PlayEventBodyTyping(resultText));
    }

    IEnumerator RunEventImageIntroCoroutine()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, HoldBeforeZoomOutDuration));

        if (!_eventRunning || EventBackground == null)
            yield break;

        Transform tform = EventBackground.transform;
        Vector3 startPos = tform.localPosition;
        Vector3 startScale = tform.localScale;
        Vector3 endPos = EventImageEndLocalPosition;
        Vector3 endScale = EventImageEndLocalScale;
        float duration = Mathf.Max(0.01f, ZoomOutDuration);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (!_eventRunning)
                yield break;
            float progress = t / duration;
            tform.localPosition = Vector3.Lerp(startPos, endPos, progress);
            tform.localScale = Vector3.Lerp(startScale, endScale, progress);
            yield return null;
        }

        if (!_eventRunning)
            yield break;

        tform.localPosition = endPos;
        tform.localScale = endScale;
    }

    void OnOptionSelected(int optionIndex)
    {
        if (!_eventRunning)
            return;

        if (EventScreenHandler != null)
        {
            EventScreenHandler.SetOptionsInteractable(false);
            EventScreenHandler.HideOutcomePreview();
        }

        var options = _currentDefinition?.Options;
        if (options == null || optionIndex < 0 || optionIndex >= options.Count)
        {
            CompleteAndReturn();
            return;
        }

        EventOutcomeData outcome = options[optionIndex].Outcome;
        if (outcome != null && outcome.OutcomeType == EventOutcomeType.CopyCardInDeck)
        {
            BeginCopyCardSelection();
            return;
        }

        ApplyOutcome(outcome);
        CompleteAndReturn();
    }

    void BeginCopyCardSelection()
    {
        StopEventCoroutines();
        if (EventScreenHandler != null)
            EventScreenHandler.CancelEventBodyTyping();

        Controller.Instance.BeginCopyCardFromDeck(OnCopyCardChosen);
    }

    void OnCopyCardChosen(Card selected)
    {
        if (selected != null)
            Controller.Instance.AddCardsToPlayerDeck(new List<Card> { selected.MakeBaseCopy() });

        if (_usingKrater)
            CloseKraterEvent(null);
        else
            CompleteAndReturn();
    }

    void ApplyOutcome(EventOutcomeData outcome)
    {
        if (outcome == null) return;

        int heartstringsBefore = Controller.Instance.RunHeartStrings;
        if (outcome.HeartstringCost > 0 && !Controller.Instance.TrySpendHeartstrings(outcome.HeartstringCost))
        {
            Debug.LogWarning("EventHandler: not enough heartstrings to pay for this option.");
            return;
        }

        switch (outcome.OutcomeType)
        {
            case EventOutcomeType.None:
                break;
            case EventOutcomeType.FightEagle:
                break;
            case EventOutcomeType.IncreaseMaxHealth:
                break;
            case EventOutcomeType.CopyCardInDeck:
                break;
            case EventOutcomeType.GainCard:
            case EventOutcomeType.GainTrinket:
            case EventOutcomeType.GainHeartstring:
                EventOutcomePreview.Apply(outcome);
                break;
            case EventOutcomeType.RemoveCardFromDeck:
                break;
            case EventOutcomeType.BecomeLastEnemy:
                Controller.Instance.ProgressionHandler.ApplyBecomeLastEnemy();
                break;
            case EventOutcomeType.GoldenFleeceFight:
                break;
            case EventOutcomeType.GainRituals:
                ApplyGainRituals(outcome);
                break;
            case EventOutcomeType.RebukeTheGods:
                _onEventComplete = () => Controller.Instance.BeginArchiereusEncounter();
                break;
            case EventOutcomeType.RemoveAllSmallFollowers:
                RemoveAllSmallFollowers();
                break;
            default:
                break;
        }

        if (Controller.Instance.RunHeartStrings != heartstringsBefore)
            PlayHeartstringStrum();
    }

    /// <summary>
    /// Fade-out the next leave transition should use so a strum that just started is not cut off. Returns -1 when none is pending.
    /// </summary>
    public float ConsumeHeartstringDepartureFadeOut()
    {
        float duration = _heartstringDepartureFadeOut;
        _heartstringDepartureFadeOut = -1f;
        return duration;
    }

    void PlayHeartstringStrum()
    {
        if (View.Instance == null || View.Instance.AudioHandler == null)
            return;

        float length = View.Instance.AudioHandler.PlayHeartstringStrum();
        if (length > 0f)
            _heartstringDepartureFadeOut = length + HeartstringStrumTail;
    }

    void ApplyGainRituals(EventOutcomeData outcome)
    {
        if (!EventOutcomePreview.TryGetOfferedRituals(outcome?.Rewards, out Ritual topReward, out Ritual bottomReward))
        {
            Debug.LogWarning("EventHandler: GainRituals outcome needs two valid ritual types in RewardInfo.");
            return;
        }

        _onEventComplete = () => Controller.Instance.GoToRitualRewardScreen(topReward, bottomReward);
    }

    void RemoveAllSmallFollowers()
    {
        var deck = Controller.Instance.HumanPlayerDetails.DeckBlueprint[0];
        if (deck == null || deck.Count == 0) return;

        var toRemove = new List<Card>();
        foreach (Card card in deck)
        {
            if (card is Follower follower && follower.Costs[OfferingType.Gold] <= 1)
                toRemove.Add(card);
        }

        if (toRemove.Count > 0)
            Controller.Instance.RemoveCardsFromPlayerDeck(toRemove);
    }

    void RemoveRandomCardsFromDeck(int count)
    {
        var deck = Controller.Instance.HumanPlayerDetails.DeckBlueprint[0];
        if (deck == null || deck.Count == 0) return;

        var removed = new List<Card>();
        var selectable = new List<Card>(deck);
        int target = Mathf.Min(count, selectable.Count);
        for (int i = 0; i < target; i++)
        {
            int idx = Controller.Instance.MetaRNG.Next(0, selectable.Count);
            removed.Add(selectable[idx]);
            selectable.RemoveAt(idx);
        }

        if (removed.Count > 0)
            Controller.Instance.RemoveCardsFromPlayerDeck(removed);
    }

    void DuplicateRandomCardsInDeck(int count)
    {
        var deck = Controller.Instance.HumanPlayerDetails.DeckBlueprint[0];
        if (deck == null || deck.Count == 0) return;

        var toAdd = new List<Card>();
        for (int i = 0; i < count; i++)
        {
            int idx = Controller.Instance.MetaRNG.Next(0, deck.Count);
            toAdd.Add(deck[idx].MakeBaseCopy());
        }

        if (toAdd.Count > 0)
            Controller.Instance.AddCardsToPlayerDeck(toAdd);
    }

    void CompleteAndReturn()
    {
        if (!_eventRunning && _onEventComplete == null)
            return;

        _eventRunning = false;
        StopEventCoroutines();

        if (EventScreenHandler != null)
        {
            EventScreenHandler.CancelEventBodyTyping();
            EventScreenHandler.HideAllOptions();
            EventScreenHandler.SetOptionsInteractable(false);
            EventScreenHandler.HideContinue();
        }
        if (KraterStage != null)
        {
            KraterStage.Interactive = false;
            if (KraterStage.RewardDisplay != null)
                KraterStage.RewardDisplay.HidePopups();
        }

        var complete = _onEventComplete;
        _onEventComplete = null;
        _currentDefinition = null;
        complete?.Invoke();
        // Drop a hold the leave transition did not take, so it cannot lengthen a later return.
        _heartstringDepartureFadeOut = -1f;
    }

    void StopEventCoroutines()
    {
        if (_eventImageIntroRoutine != null)
        {
            StopCoroutine(_eventImageIntroRoutine);
            _eventImageIntroRoutine = null;
        }
    }

    /// <summary>Hides event-only visuals so a mid-zoom image does not bleed into later screens.</summary>
    public void CleanupEventPresentation()
    {
        if (EventBackground != null)
            EventBackground.gameObject.SetActive(false);

        if (EventCamera != null)
            EventCamera.gameObject.SetActive(false);

        if (KraterStage != null)
            KraterStage.Hide();
        _usingKrater = false;
    }
}
