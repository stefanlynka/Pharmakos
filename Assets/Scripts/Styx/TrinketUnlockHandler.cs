using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shown the first time the player defeats each boss that unlocks something (BossBoons), and when an act's boss
/// gives its boon for the rest of the run. The boon stands on StyxTrinketUnlockArea, with its name and effect on the
/// plaque below it.
/// </summary>
public class TrinketUnlockHandler : MonoBehaviour
{
    [Header("Scene References")]
    public Button ContinueButton;
    public StyxTrinketUnlockArea Area;
    public TMP_Text NameText;
    public TMP_Text DescriptionText;
    [Tooltip("The plaque's line about later runs. Hidden while boss boons are on: the subtitle says it, and not every boon is kept.")]
    public GameObject FutureRunsNote;

    [Tooltip("The title when boss boons are off and the run has no Styx (the demo).")]
    public string NoStyxTitle = "A Gift Has Been Unlocked";

    [Header("Boss boons")]
    [Tooltip("The screen's title. What's written on it in the scene shows when boss boons are off (ActSettings.Boons).")]
    public TMP_Text TitleLabel;
    public string BoonTitle = "A Boss Boon Has Been Unlocked";
    [Tooltip("The title when the boon was unlocked before, and is only given for this run.")]
    public string GivenTitle = "You Gain a Boss Boon";

    [Tooltip("The plaque under the title, and its text: what the player now has. Shown while boss boons are on.")]
    public GameObject SubtitlePlaque;
    public TMP_Text SubtitleLabel;
    [TextArea] public string UnlockedSubtitle = "You can bring it into later runs.";
    [TextArea] public string GivenSubtitle = "It's yours for the rest of this run.";
    [TextArea] public string UnlockedAndGivenSubtitle = "It's yours for the rest of this run, and you can bring it into later ones.";

    /// <summary>What beating the boss did with its boon.</summary>
    public enum Reveal { Unlocked, Given, UnlockedAndGiven }

    Action onContinue;

    void Awake()
    {
        if (ContinueButton != null)
            ContinueButton.onClick.AddListener(Continue);
    }

    public void Show(Trinket trinket, Reveal reveal, Action onContinueCallback)
    {
        onContinue = onContinueCallback;

        if (Area == null)
            Area = FindObjectOfType<StyxTrinketUnlockArea>(true);

        if (Area == null)
        {
            Debug.LogError("TrinketUnlockHandler: No StyxTrinketUnlockArea found in the scene.");
            return;
        }

        if (BossBoons.On && TitleLabel != null)
            TitleLabel.text = reveal == Reveal.Given ? GivenTitle : BoonTitle;
        else if (!Descents.HasStyx && TitleLabel != null)
            TitleLabel.text = NoStyxTitle;
        if (SubtitlePlaque != null)
            SubtitlePlaque.SetActive(BossBoons.On);
        if (FutureRunsNote != null)
            FutureRunsNote.SetActive(!BossBoons.On);
        if (SubtitleLabel != null)
            SubtitleLabel.text = reveal == Reveal.Given ? GivenSubtitle
                : reveal == Reveal.Unlocked ? UnlockedSubtitle : UnlockedAndGivenSubtitle;
        Area.Show(trinket);
        if (NameText != null) NameText.text = trinket.Name;
        if (DescriptionText != null) DescriptionText.text = trinket.Description;

        Camera selectionCamera = Area.AreaCamera;
        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Activate(selectionCamera, () => false);

        Screen screen = GetComponent<Screen>();
        if (screen != null)
        {
            if (screen.Camera == null && selectionCamera != null)
                screen.Camera = selectionCamera;
            screen.OnExit = HideUnlock;
        }
    }

    public void Continue()
    {
        Action callback = onContinue;
        onContinue = null;
        if (callback == null) return;

        if (Controller.Instance != null)
            Controller.Instance.ContinueFromTrinketUnlockScreen(callback);
        else
            callback.Invoke();
    }

    void HideUnlock()
    {
        if (Area != null)
            Area.Hide();

        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Deactivate();
    }
}
