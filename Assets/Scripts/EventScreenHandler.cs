using System.Collections;
using System.Collections.Generic;
using Pharmakos.Events;
using Pharmakos.Events.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EventScreenHandler : MonoBehaviour
{
    public List<Button> OptionButtons = new List<Button>();
    public float CharacterRevealDelay = 0.1f;

    public List<EventSummaryView> EventSummaryPositions = new List<EventSummaryView>();

    public GameObject Popup1;
    public GameObject Popup2;

    [Header("Krater stage")]
    [Tooltip("The story plaque used when the event is staged on the krater (EventDefinition.Frieze set).")]
    public EventSummaryView KraterSummary;
    [Tooltip("The myth's name above the story on the krater stage.")]
    public TextMeshProUGUI KraterTitle;
    [Tooltip("The plaque KraterTitle sits on; hidden when the event has no title.")]
    public GameObject KraterTitlePlaque;
    [Tooltip("Shown under the closing text once a choice is made, to leave the event.")]
    public Button ContinueButton;
    [Tooltip("Tallest the krater story text may lay out, so a long story's plaque stays clear of the choice tablets. "
        + "Longer stories step their font size down from the authored size, no lower than Krater Story Min Font Size.")]
    public float KraterStoryMaxHeight = 340f;
    [Tooltip("Smallest font size a long krater story is shrunk to (see Krater Story Max Height).")]
    public float KraterStoryMinFontSize = 22f;

    TextMeshProUGUI _eventText;
    float _kraterStoryFontSize = -1f; // the story text's authored size, read once; fitting changes only the runtime size

    Coroutine _typewriterRoutine;

    /// <summary>
    /// Shows the summary UI for <paramref name="position"/> and routes body text / typewriter to that view's <c>SummaryText</c>.
    /// All other entries in <see cref="EventSummaryPositions"/> have their containers hidden.
    /// </summary>
    public void ApplySummaryPosition(EventSummaryPosition position)
    {
        _eventText = null;
        if (KraterSummary != null && KraterSummary.Container != null)
            KraterSummary.Container.SetActive(false);
        if (KraterTitlePlaque != null)
            KraterTitlePlaque.SetActive(false);
        if (EventSummaryPositions == null)
            return;

        for (int i = 0; i < EventSummaryPositions.Count; i++)
        {
            var view = EventSummaryPositions[i];
            if (view == null) continue;
            if (view.Container != null)
                view.Container.SetActive(false);
        }

        for (int i = 0; i < EventSummaryPositions.Count; i++)
        {
            var view = EventSummaryPositions[i];
            if (view == null || view.Position != position) continue;

            if (view.Container != null)
                view.Container.SetActive(true);
            _eventText = view.SummaryText;
            break;
        }

        if (_eventText == null)
            Debug.LogWarning($"EventScreenHandler: no EventSummaryView for summary position {position}. Assign one in EventSummaryPositions.");
    }

    /// <summary>Hides the backdrop story boxes and routes the story to the krater stage's plaque, titled <paramref name="title"/>.</summary>
    public void ApplyKraterSummary(string title)
    {
        _eventText = null;
        if (EventSummaryPositions != null)
        {
            foreach (EventSummaryView view in EventSummaryPositions)
            {
                if (view != null && view.Container != null)
                    view.Container.SetActive(false);
            }
        }

        if (KraterSummary == null)
        {
            Debug.LogWarning("EventScreenHandler: no KraterSummary assigned for krater events.");
            return;
        }

        if (KraterSummary.Container != null)
            KraterSummary.Container.SetActive(true);
        _eventText = KraterSummary.SummaryText;
        if (KraterTitle != null)
            KraterTitle.text = title ?? string.Empty;
        if (KraterTitlePlaque != null)
            KraterTitlePlaque.SetActive(!string.IsNullOrEmpty(title));
    }

    public void ShowContinue(System.Action onContinue)
    {
        if (ContinueButton == null)
        {
            onContinue?.Invoke();
            return;
        }

        ContinueButton.onClick.RemoveAllListeners();
        ContinueButton.onClick.AddListener(() =>
        {
            HideContinue();
            onContinue?.Invoke();
        });
        ContinueButton.interactable = true;
        ContinueButton.gameObject.SetActive(true);
    }

    public void HideContinue()
    {
        if (ContinueButton == null)
            return;
        ContinueButton.onClick.RemoveAllListeners();
        ContinueButton.gameObject.SetActive(false);
    }

    public void ShowTypingText(string fullText)
    {
        if (_typewriterRoutine != null)
            StopCoroutine(_typewriterRoutine);
        _typewriterRoutine = StartCoroutine(TypeTextRoutine(fullText));
    }

    /// <summary>Runs the typewriter on the active summary's <c>SummaryText</c> and waits until it finishes (or immediately if <paramref name="fullText"/> is empty).</summary>
    public IEnumerator PlayEventBodyTyping(string fullText)
    {
        if (_typewriterRoutine != null)
        {
            StopCoroutine(_typewriterRoutine);
            _typewriterRoutine = null;
        }
        yield return TypeTextRoutine(fullText);
    }

    public void CancelEventBodyTyping()
    {
        if (_typewriterRoutine == null)
            return;

        StopCoroutine(_typewriterRoutine);
        _typewriterRoutine = null;
    }

    public void HideAllOptions()
    {
        HideOutcomePreview();

        for (int i = 0; i < OptionButtons.Count; i++)
        {
            var button = OptionButtons[i];
            if (button == null) continue;

            var optionRow = button.GetComponent<EventOptionButtonComponent>();
            if (optionRow != null)
                optionRow.ResetOption();
            else
            {
                button.onClick.RemoveAllListeners();
                button.gameObject.SetActive(false);
            }
        }
    }

    public void LoadOptions(List<EventOptionData> options, System.Action<int> onOptionClicked)
    {
        HideAllOptions();
        if (options == null) return;

        int count = Mathf.Min(options.Count, OptionButtons.Count);
        for (int i = 0; i < count; i++)
        {
            int captured = i;
            var button = OptionButtons[i];
            if (button == null) continue;

            var option = options[i];
            string optionText = option?.OptionText ?? string.Empty;
            var outcome = option?.Outcome;

            var optionRow = button.GetComponent<EventOptionButtonComponent>();
            if (optionRow != null)
            {
                optionRow.Load(optionText, outcome, this, () => onOptionClicked?.Invoke(captured));
                continue;
            }

            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.text = optionText;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onOptionClicked?.Invoke(captured));
            button.interactable = true;
            button.gameObject.SetActive(true);
        }
    }

    public void ShowOutcomePreview(EventOutcomeData outcome)
    {
        HideOutcomePreview();

        if (!EventOutcomePreview.SupportsPreview(outcome))
            return;

        EventOutcomePreview.PopupVisibility visibility = EventOutcomePreview.Populate(outcome);

        if (Popup1 != null)
            Popup1.SetActive(visibility.Popup1);
        if (Popup2 != null)
            Popup2.SetActive(visibility.Popup2);
    }

    public void HideOutcomePreview()
    {
        PopupHandler.ClearAll();

        if (Popup1 != null)
            Popup1.SetActive(false);
        if (Popup2 != null)
            Popup2.SetActive(false);
    }

    public void SetOptionsInteractable(bool isInteractable)
    {
        for (int i = 0; i < OptionButtons.Count; i++)
        {
            var button = OptionButtons[i];
            if (button == null || !button.gameObject.activeSelf) continue;

            var optionRow = button.GetComponent<EventOptionButtonComponent>();
            if (optionRow != null)
                optionRow.SetInteractable(isInteractable);
            else
                button.interactable = isInteractable;
        }
    }

    IEnumerator TypeTextRoutine(string fullText)
    {
        if (_eventText == null)
        {
            Debug.LogWarning("EventScreenHandler: no active summary text. Call ApplySummaryPosition first and ensure a matching EventSummaryView has SummaryText assigned.");
            yield break;
        }

        if (string.IsNullOrEmpty(fullText))
        {
            _eventText.maxVisibleCharacters = int.MaxValue;
            _eventText.text = string.Empty;
            Debug.LogWarning("EventScreenHandler: event body text is empty. Set Event Text on the Event Definition asset.");
            yield break;
        }

        // Lay out the finished paragraph first so auto-size and wrapping stay put while characters appear.
        _eventText.maxVisibleCharacters = int.MaxValue;
        _eventText.text = fullText;
        FitKraterStory();
        _eventText.ForceMeshUpdate();

        int count = _eventText.textInfo.characterCount;
        _eventText.maxVisibleCharacters = 0;

        float delay = Mathf.Max(0.001f, CharacterRevealDelay);
        for (int visible = 1; visible <= count; visible++)
        {
            _eventText.maxVisibleCharacters = visible;
            yield return new WaitForSecondsRealtime(delay);
        }

        _eventText.maxVisibleCharacters = int.MaxValue;
    }

    /// <summary>On the krater plaque, steps a long story's font size down until it fits <see cref="KraterStoryMaxHeight"/>.</summary>
    void FitKraterStory()
    {
        if (KraterSummary == null || _eventText != KraterSummary.SummaryText)
            return;

        if (_kraterStoryFontSize < 0f)
            _kraterStoryFontSize = _eventText.fontSize;

        float width = _eventText.rectTransform.rect.width;
        float size = _kraterStoryFontSize;
        _eventText.fontSize = size;
        while (size > KraterStoryMinFontSize && _eventText.GetPreferredValues(_eventText.text, width, 0f).y > KraterStoryMaxHeight)
        {
            size = Mathf.Max(KraterStoryMinFontSize, size - 1f);
            _eventText.fontSize = size;
        }
    }

    public void ClearEventText()
    {
        if (_eventText == null)
            return;

        _eventText.maxVisibleCharacters = int.MaxValue;
        _eventText.text = string.Empty;
    }
}
