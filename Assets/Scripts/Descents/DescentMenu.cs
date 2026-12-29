using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The words a Descent opens with (<see cref="ShowOpening"/>), over the dark stair where it was chosen (DescentStair).
/// Before the stair it was the choice too, and still is on a menu with no stair (<see cref="Show"/>): one plaque per
/// Descent, with an open side, a locked side and, for the demo, a side that says it's in the full game; every text is in the
/// prefab (Prefabs/DescentMenu). Escape or Back closes it
/// and the card goes back to the hand. Author it inactive with its CanvasGroup alpha at 0, like ConfirmDialog.
/// </summary>
public class DescentMenu : MonoBehaviour
{
    [Serializable]
    public class Plaque
    {
        public Descent Descent;
        [Tooltip("Starts this Descent. On the open side.")]
        public Button Button;
        [Tooltip("Shown while this Descent can be chosen.")]
        public GameObject OpenSide;
        [Tooltip("Shown while it's locked: how to open it.")]
        public GameObject LockedSide;
        [Tooltip("Shown in a demo build instead of the locked side: it's in the full game. Empty on the one the demo has.")]
        public GameObject FullGameSide;
        [Tooltip("The whole plaque, dimmed to Locked Alpha while it's locked.")]
        public CanvasGroup Group;
    }

    [Serializable]
    public class OpeningWords
    {
        public Descent Descent;
        [TextArea(4, 12)] public string Words;
    }

    public Plaque[] Plaques;
    public Button BackButton;

    [Header("Opening words")]
    [Tooltip("What each Descent opens with, the first time it's chosen on this computer. Leave one empty to go straight in.")]
    public OpeningWords[] Openings;
    [Tooltip("Shows the words every time instead of only the first (for reading them over).")]
    public bool AlwaysShowOpening;
    [Tooltip("The demo opens with the First Descent's words too.")]
    public bool OpeningInDemo;
    [Tooltip("The plaques, title and Back button, hidden while the words are up.")]
    public GameObject Choice;
    [Tooltip("The words' own panel: fades in over the same dimmed altar. Clicking anywhere on it goes on.")]
    public CanvasGroup OpeningGroup;
    public TMPro.TextMeshProUGUI OpeningText;
    public Button OpeningButton;
    public float OpeningFadeDuration = 0.8f;

    [Header("Fade")]
    [Range(0f, 1f)] public float LockedAlpha = 0.55f;
    [Tooltip("Fades the menu in; also blocks clicks to the altar behind it.")]
    public CanvasGroup Group;
    public float FadeDuration = 0.2f;

    Action<Descent> onChosen;
    float targetAlpha;
    Descent opening; // the Descent whose words are up; None while the plaques are

    /// <summary>The menu while it's up; null otherwise. (Named apart from ConfirmDialog.Open, which works the same way.)</summary>
    public static DescentMenu Current { get; private set; }

    void Awake()
    {
        foreach (Plaque plaque in Plaques)
        {
            Descent descent = plaque.Descent;
            if (plaque.Button != null) plaque.Button.onClick.AddListener(() => Choose(descent));
        }
        if (BackButton != null) BackButton.onClick.AddListener(Close);
        if (OpeningButton != null) OpeningButton.onClick.AddListener(EndOpening);
    }

    public void Show(Action<Descent> chosen)
    {
        foreach (Plaque plaque in Plaques)
        {
            bool open = Descents.IsOpen(plaque.Descent);
            if (plaque.OpenSide != null) plaque.OpenSide.SetActive(open);
            bool fullGame = !open && Descents.Demo && plaque.FullGameSide != null;
            if (plaque.FullGameSide != null) plaque.FullGameSide.SetActive(fullGame);
            if (plaque.LockedSide != null) plaque.LockedSide.SetActive(!open && !fullGame);
            // What's in the full game is there to be read, not greyed out.
            if (plaque.Group != null) plaque.Group.alpha = open || fullGame ? 1f : LockedAlpha;
        }
        onChosen = chosen;
        SetOpening(Descent.None);
        SetVisible(true);
    }

    /// <summary>
    /// Only the words, for a Descent already chosen on the stair. False, and nothing shown, if it has none or they've been
    /// read on this computer.
    /// </summary>
    public bool ShowOpening(Descent descent, Action onRead)
    {
        string words = OpeningFor(descent);
        if (words == null) return false;
        onChosen = _ => onRead?.Invoke();
        StartOpening(descent, words);
        SetVisible(true);
        return true;
    }

    public void Choose(Descent descent)
    {
        if (Current != this || opening != Descent.None || !Descents.IsOpen(descent)) return;
        string words = OpeningFor(descent);
        if (words == null)
        {
            Commit(descent);
            return;
        }
        StartOpening(descent, words);
    }

    void StartOpening(Descent descent, string words)
    {
        PlayerPrefs.SetInt(SeenKey(descent), 1);
        PlayerPrefs.Save();
        OpeningText.text = words;
        SetOpening(descent);
    }

    /// <summary>Closes the menu, or goes on if the opening words are up: the Descent is already chosen.</summary>
    public void Close()
    {
        if (opening != Descent.None)
        {
            EndOpening();
            return;
        }
        onChosen = null;
        SetVisible(false);
    }

    void EndOpening()
    {
        if (opening != Descent.None) Commit(opening);
    }

    void Commit(Descent descent)
    {
        Action<Descent> chosen = onChosen;
        opening = Descent.None; // the words stay up while the menu fades
        onChosen = null;
        SetVisible(false);
        chosen?.Invoke(descent);
    }

    static string SeenKey(Descent descent) => "DescentOpeningSeen_" + (int)descent;

    // Null: nothing to say, or it's been said on this computer.
    string OpeningFor(Descent descent)
    {
        if (OpeningGroup == null || OpeningText == null || (Descents.Demo && !OpeningInDemo)) return null;
        OpeningWords words = Array.Find(Openings, o => o.Descent == descent);
        if (words == null || string.IsNullOrEmpty(words.Words)) return null;
        return AlwaysShowOpening || PlayerPrefs.GetInt(SeenKey(descent), 0) == 0 ? words.Words : null;
    }

    void SetOpening(Descent descent)
    {
        opening = descent;
        bool shown = descent != Descent.None;
        if (Choice != null) Choice.SetActive(!shown);
        if (OpeningGroup == null) return;
        OpeningGroup.gameObject.SetActive(shown);
        OpeningGroup.alpha = 0f;
    }

    void SetVisible(bool visible)
    {
        if (visible) Current = this;
        else if (Current == this) Current = null;

        gameObject.SetActive(true);
        targetAlpha = visible ? 1f : 0f;
        if (Group == null) return;
        Group.interactable = visible;
        Group.blocksRaycasts = visible;
    }

    void Update()
    {
        if (OpeningGroup != null && OpeningGroup.alpha < 1f)
            OpeningGroup.alpha = Mathf.MoveTowards(OpeningGroup.alpha, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, OpeningFadeDuration));
        if (Group == null) return;
        Group.alpha = Mathf.MoveTowards(Group.alpha, targetAlpha, Time.unscaledDeltaTime / Mathf.Max(0.01f, FadeDuration));
        if (targetAlpha <= 0f && Group.alpha <= 0f)
            gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (Current == this) Current = null;
    }
}
