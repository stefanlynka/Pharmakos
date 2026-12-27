using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shown at the start of a run (after the starting devotion is chosen) when the player
/// has unlocked at least one boss boon: they light one, or none, then continue. The Road Not
/// Taken adds a second step that shows the two boons it drew. With boss boons off
/// (ActSettings.Boons) the choices are the two Styx trinkets, taken or left one by one.
/// </summary>
public class StyxTrinketSelectHandler : MonoBehaviour
{
    [Header("Scene References")]
    public Button ContinueButton;
    public StyxTrinketArea Area;

    [Header("Boss boons off, and no Styx in this run (the demo)")]
    public string NoStyxTitle = "Gifts";
    [TextArea] public string NoStyxSubtitle = "Choose which gifts to begin this run with. You may take both, one, or neither.";

    [Header("Boss boons")]
    [Tooltip("The screen's title and the line under it. What's written on them in the scene shows when boss boons are off.")]
    public TMP_Text TitleLabel;
    public TMP_Text SubtitleLabel;
    public string BoonTitle = "Boss Boons";
    [TextArea] public string BoonSubtitle = "Choose one boon to bring into this run, or none.";
    [Tooltip("The Road Not Taken's second step.")]
    public string RoadTitle = "The Road Not Taken";
    [TextArea] public string RoadSubtitle = "These two come with you. Their bosses don't appear on the map.";

    bool leaving;

    void Awake()
    {
        if (ContinueButton != null)
            ContinueButton.onClick.AddListener(Continue);
    }

    public void Show()
    {
        if (Area == null)
            Area = FindObjectOfType<StyxTrinketArea>(true);

        if (Area == null)
        {
            Debug.LogError("StyxTrinketSelectHandler: No StyxTrinketArea found in the scene.");
            return;
        }

        leaving = false;
        if (BossBoons.On)
        {
            SetTexts(BoonTitle, BoonSubtitle);
            Area.ShowBoons(BossBoons.Offered(), pickable: true);
        }
        else
        {
            if (!Descents.HasStyx) SetTexts(NoStyxTitle, NoStyxSubtitle);
            Area.ShowUnlocked();
        }

        Camera selectionCamera = Area.AreaCamera;
        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Activate(selectionCamera, () => false, blockAfterClick: false);

        Screen screen = GetComponent<Screen>();
        if (screen != null)
        {
            if (screen.Camera == null && selectionCamera != null)
                screen.Camera = selectionCamera;
            screen.OnExit = HideSelection;
        }
    }

    void SetTexts(string title, string subtitle)
    {
        if (TitleLabel != null) TitleLabel.text = title;
        if (SubtitleLabel != null) SubtitleLabel.text = subtitle;
    }

    public void Continue()
    {
        if (leaving) return;

        if (BossBoons.On && Area != null)
        {
            Trinket boon = Area.SelectedBoon;
            if (boon != null)
                Controller.Instance.AddTrinket(boon);
            if (boon is TheRoadNotTakenTrinket)
            {
                ShowTheRoad();
                return;
            }
        }
        else if (Area != null)
        {
            List<Trinket> chosen = new List<Trinket>();
            Area.CollectSelected(chosen);
            for (int i = 0; i < chosen.Count; i++)
                Controller.Instance.AddTrinket(chosen[i]);
        }

        leaving = true;
        Controller.Instance.StartGame();
    }

    // The two boons are already the player's; this only shows which they are. Continuing starts the run.
    void ShowTheRoad()
    {
        List<Trinket> drawn = BossBoons.DrawForTheRoad(Controller.Instance.MetaRNG);
        foreach (Trinket boon in drawn)
            Controller.Instance.AddTrinket(boon);

        leaving = true;
        View.Instance.AnimationHandler.AddAnimationActionToQueue(new ScreenTransitionAnimation(null, () =>
        {
            leaving = false;
            SetTexts(RoadTitle, RoadSubtitle);
            Area.ShowBoons(drawn, pickable: false);
        }));
    }

    void HideSelection()
    {
        if (Area != null)
            Area.Hide();

        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Deactivate();
    }
}
