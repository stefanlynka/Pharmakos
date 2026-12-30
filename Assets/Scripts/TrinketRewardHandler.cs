using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TrinketRewardHandler : MonoBehaviour
{
    public List<ViewBuff> ViewBuffs = new List<ViewBuff>();

    /// <summary>
    /// A god fight's reward (Hubris, GodRewards) runs on this screen in stages: each has its title and its trinkets, and
    /// Continue takes the highlighted ones. The titles are written here; {0} is the god's name.
    /// </summary>
    public class Stage
    {
        public string Title;
        public List<Trinket> Trinkets = new List<Trinket>();
        /// <summary>How many of them are taken (Two Faces takes more than one). Always exactly this many are lit.</summary>
        public int Take = 1;
    }

    [Header("God fight reward (Hubris)")]
    [Tooltip("The screen's title label (TrinketRewardScreen/Title/Title). Found by that path when empty.")]
    public TMP_Text TitleLabel;
    [Tooltip("The favour stage's title. {0}: the fed god.")]
    public string FavourTitle = "{0}'s Favour";
    [Tooltip("The blessing pick's title. {0}: the god whose blessings are offered.")]
    public string BlessingTitle = "{0} Blesses You";
    [Tooltip("The anathema pick's title. {0}: the god who came down.")]
    public string AnathemaTitle = "{0} Sentences You";

    List<Trinket> trinkets = new List<Trinket>();
    Trinket[] slotTrinkets = new Trinket[0];
    // The lit trinkets, oldest first: picking another lets go of the oldest.
    readonly List<ViewBuff> picks = new List<ViewBuff>();
    int take = 1;
    List<Stage> stages;
    int stageIndex;
    Action onStagesDone;
    string authoredTitle;
    bool continuing;
    bool menuSelectionActive;
    Camera rewardCamera;

    void OnDisable()
    {
        SetRewardCameraActive(false);
        DeactivateMenuSelection();
    }

    public void Load()
    {
        stages = null;
        onStagesDone = null;
        SetTitle(null);
        ShowTrinkets(Controller.Instance.ProgressionHandler.GetRandomShopTrinkets(ViewBuffs.Count), 1);
    }

    /// <summary>A god fight's reward: each stage in turn, then onDone. Stages with no trinkets are skipped.</summary>
    public void LoadStages(List<Stage> rewardStages, Action onDone)
    {
        stages = new List<Stage>();
        foreach (Stage stage in rewardStages)
            if (stage != null && stage.Trinkets.Count > 0)
                stages.Add(stage);
        onStagesDone = onDone;
        stageIndex = 0;
        if (stages.Count == 0)
        {
            Action done = onStagesDone;
            onStagesDone = null;
            stages = null;
            done?.Invoke();
            return;
        }
        ShowStage();
    }

    void ShowStage()
    {
        Stage stage = stages[stageIndex];
        SetTitle(stage.Title);
        ShowTrinkets(stage.Trinkets, stage.Take);
    }

    void SetTitle(string title)
    {
        TMP_Text label = FindTitleLabel();
        if (label == null)
            return;
        if (authoredTitle == null)
            authoredTitle = label.text;
        label.text = string.IsNullOrEmpty(title) ? authoredTitle : title;
    }

    TMP_Text FindTitleLabel()
    {
        if (TitleLabel != null)
            return TitleLabel;
        if (ScreenHandler.Instance != null && ScreenHandler.Instance.TryGetScreen(ScreenName.TrinketRewardScreen, out Screen screen))
        {
            Transform title = screen.transform.Find("Title/Title");
            if (title != null)
                TitleLabel = title.GetComponent<TMP_Text>();
        }
        return TitleLabel;
    }

    void ShowTrinkets(List<Trinket> shown, int toTake)
    {
        continuing = false;
        trinkets = shown;
        slotTrinkets = SlotsFor(trinkets);
        take = Mathf.Max(1, toTake);
        picks.Clear();
        for (int i = 0; i < ViewBuffs.Count; i++)
        {
            ViewBuff viewBuff = ViewBuffs[i];
            if (viewBuff == null)
                continue;

            Trinket trinket = slotTrinkets[i];
            viewBuff.SetHighlight(false);
            viewBuff.SetVisible(trinket != null);
            if (trinket == null)
            {
                viewBuff.SetOnClick(null);
                continue;
            }

            viewBuff.SetBuffData(trinket.MyEffect, trinket.GetDescriptionData());
            viewBuff.SetOnClick(ViewBuffClicked);
            if (picks.Count < take)
            {
                picks.Add(viewBuff);
                viewBuff.SetHighlight(true);
            }
        }

        ActivateMenuSelection();
    }

    void ActivateMenuSelection()
    {
        Camera selectionCamera = GetRewardCamera();
        SetRewardCameraActive(true);

        if (View.Instance == null || View.Instance.MenuSelectionHandler == null)
            return;

        View.Instance.MenuSelectionHandler.Activate(selectionCamera, () => continuing);
        menuSelectionActive = true;
    }

    void DeactivateMenuSelection()
    {
        if (!menuSelectionActive)
            return;

        menuSelectionActive = false;
        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.DeactivateFor(GetRewardCamera());
    }

    Camera GetRewardCamera()
    {
        if (rewardCamera == null)
            rewardCamera = GetComponentInChildren<Camera>(true);
        return rewardCamera;
    }

    void SetRewardCameraActive(bool active)
    {
        Camera camera = GetRewardCamera();
        if (camera == null)
            return;

        camera.gameObject.SetActive(true);
        camera.enabled = active;
    }

    /// <summary>
    /// Which slot shows which trinket. A full row fills every slot in order; fewer are centred on a row of three
    /// (one in the middle, two at the ends) so a single favour or a pair of anathemas doesn't sit off to one side.
    /// </summary>
    Trinket[] SlotsFor(List<Trinket> shown)
    {
        Trinket[] slots = new Trinket[ViewBuffs.Count];
        int count = Mathf.Min(shown.Count, slots.Length);
        int[] order = slots.Length == 3 && count == 1 ? new[] { 1 }
            : slots.Length == 3 && count == 2 ? new[] { 0, 2 }
            : null;
        for (int i = 0; i < count; i++)
            slots[order != null ? order[i] : i] = shown[i];
        return slots;
    }

    List<Trinket> GetSelectedTrinkets()
    {
        var selected = new List<Trinket>();
        for (int i = 0; i < ViewBuffs.Count && i < slotTrinkets.Length; i++)
            if (slotTrinkets[i] != null && picks.Contains(ViewBuffs[i]))
                selected.Add(slotTrinkets[i]);

        if (selected.Count == 0 && trinkets.Count > 0)
            selected.Add(trinkets[0]);
        return selected;
    }

    public void Continue()
    {
        if (continuing)
            return;

        continuing = true;

        List<Trinket> selected = GetSelectedTrinkets();
        // Act 2's boss (stages are a god's reward, whose trinkets are gifts by kind).
        bool fromBoss = stages == null && Controller.Instance.ProgressionHandler.IsCurrentEnemyBoss();
        foreach (Trinket trinket in selected)
        {
            Trinket taken = trinket.MakeBaseCopy();
            taken.GivenByBoss = fromBoss;
            Controller.Instance.AddTrinket(taken);
        }

        if (stages != null)
        {
            ContinueStages();
            return;
        }

        BossBoons.LeaveBehind(trinkets.FindAll(trinket => !selected.Contains(trinket)));
        Controller.Instance.ContinueFromTrinketReward();
    }

    void ContinueStages()
    {
        stageIndex++;
        if (stageIndex < stages.Count)
        {
            // The next pick comes up through the black, like a new screen.
            ScreenTransitionAnimation transition = new ScreenTransitionAnimation(null, ShowStage);
            View.Instance.AnimationHandler.AddAnimationActionToQueue(transition);
            return;
        }

        Action done = onStagesDone;
        stages = null;
        onStagesDone = null;
        done?.Invoke();
    }

    public void Hide()
    {
        SetTitle(null);
        foreach (ViewBuff viewBuff in ViewBuffs)
        {
            if (viewBuff == null)
                continue;

            viewBuff.SetHighlight(false);
            viewBuff.SetOnClick(null);
            viewBuff.SetVisible(false);
        }

        gameObject.SetActive(false);
    }

    public void ViewBuffClicked(ViewBuff clickedViewBuff)
    {
        if (continuing || clickedViewBuff == null || picks.Contains(clickedViewBuff))
            return;

        while (picks.Count >= take)
        {
            picks[0].SetHighlight(false);
            picks.RemoveAt(0);
        }
        picks.Add(clickedViewBuff);
        clickedViewBuff.SetHighlight(true);
    }
}
