using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CardGainRewardHandler : MonoBehaviour
{
    public Camera CardRewardCamera;
    public List<CardRewardHolder> CardRewardHolders = new List<CardRewardHolder>();

    [Tooltip("How many of the offered cards the player may take.")]
    public int rewardCount = 2;
    [Tooltip("How many cards are offered, filling the holders' slots in order.")]
    public int CardsOffered = 6;
    [Tooltip("The most copies of one card the offer may hold.")]
    public int MaxCopiesOffered = 2;
    [Tooltip("The screen's title. Its own text is for rewardCount cards.")]
    public TMP_Text TitleLabel;
    [Tooltip("The title when a boon changes how many cards may be taken. {0}: how many.")]
    public string BoonTitle = "ADD up to {0} cards to your deck";

    [Header("Continue button")]
    [Tooltip("The screen's Continue label. It reads SkipText while nothing is picked, so the reward can't be given up by accident.")]
    public TMP_Text ContinueLabel;
    public string SkipText = "Skip";
    public string ContinueText = "Continue";

    Camera activeSelectionCamera;
    // What this offer allows: rewardCount, and one more with Three Judgments.
    int cardsToTake;
    string authoredTitle;
    // Picked cards, oldest first: picking past cardsToTake lets go of the oldest pick.
    readonly List<ViewCard> picks = new List<ViewCard>();

    void OnDisable()
    {
        DeactivateMenuSelection();
    }

    public void Load(int levelCompleted)
    {
        picks.Clear();
        cardsToTake = rewardCount + (BossBoons.Carrying<ThreeJudgmentsTrinket>() ? 1 : 0);
        ShowTitle();
        List<Card> offer = RollOffer();

        int next = 0;
        foreach (CardRewardHolder holder in CardRewardHolders)
        {
            if (holder == null || !holder.gameObject.activeInHierarchy)
                continue;
            int count = Mathf.Min(holder.CardRewards.Count, offer.Count - next);
            if (count <= 0)
                break;
            holder.Load(offer.GetRange(next, count), CardClicked);
            next += count;
        }

        ActivateMenuSelection();
        RefreshContinueLabel();
    }

    void RefreshContinueLabel()
    {
        if (ContinueLabel != null)
            ContinueLabel.text = picks.Count > 0 ? ContinueText : SkipText;
    }

    void ShowTitle()
    {
        if (TitleLabel == null) return;
        if (authoredTitle == null) authoredTitle = TitleLabel.text;
        TitleLabel.text = cardsToTake == rewardCount ? authoredTitle : string.Format(BoonTitle, cardsToTake);
    }

    // CardsOffered cards from the enemy's reward pool, no card more than MaxCopiesOffered times. Each pick comes from a
    // fresh base copy, so copies are separate cards.
    List<Card> RollOffer()
    {
        List<Card> offer = new List<Card>();
        List<Card> pool = Controller.Instance.ProgressionHandler.GetPossibleCardRewards();
        if (pool.Count == 0)
            return offer;

        Dictionary<System.Type, int> copies = new Dictionary<System.Type, int>();
        while (offer.Count < CardsOffered)
        {
            List<Card> open = pool.FindAll(card => !copies.TryGetValue(card.GetType(), out int n) || n < MaxCopiesOffered);
            if (open.Count == 0)
                break;
            Card picked = open[HubrisPools.PickIndex(open, Controller.Instance.MetaRNG)];
            copies[picked.GetType()] = copies.TryGetValue(picked.GetType(), out int had) ? had + 1 : 1;
            offer.Add(picked.MakeBaseCopy());
        }
        return offer;
    }

    public void CardClicked(ViewTarget viewTarget)
    {
        ViewCard viewCard = CardViewRaycastTarget.ResolveViewCard(viewTarget);
        if (viewCard == null)
            return;

        if (picks.Remove(viewCard))
        {
            viewCard.SetHighlight(false);
            RefreshContinueLabel();
            return;
        }

        if (cardsToTake <= 0)
            return;
        while (picks.Count >= cardsToTake)
        {
            picks[0].SetHighlight(false);
            picks.RemoveAt(0);
        }
        picks.Add(viewCard);
        viewCard.SetHighlight(true, HighlightState.Choice);
        RefreshContinueLabel();
    }

    void ActivateMenuSelection()
    {
        if (View.Instance?.MenuSelectionHandler == null) return;

        Camera selectionCamera = CardRewardCamera;
        if (selectionCamera == null)
            selectionCamera = GetComponentInChildren<Camera>(true);
        if (selectionCamera == null
            && ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetScreen(ScreenName.CardGainRewards, out Screen screen))
            selectionCamera = screen.Camera;

        SetRewardCameraActive(true);
        activeSelectionCamera = selectionCamera;
        View.Instance.MenuSelectionHandler.Activate(selectionCamera, () => false, MenuSelectionHandler.CardHover.EnlargedInCorner);
    }

    // Only this screen's selection: the cleanup runs after the next screen (often the trinket reward) may have started its own.
    void DeactivateMenuSelection()
    {
        if (View.Instance?.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.DeactivateFor(activeSelectionCamera);
    }

    void SetRewardCameraActive(bool active)
    {
        if (CardRewardCamera == null)
            CardRewardCamera = GetComponentInChildren<Camera>(true);
        if (CardRewardCamera == null) return;

        CardRewardCamera.gameObject.SetActive(active);
        CardRewardCamera.enabled = active;
    }

    public void SelectCardsAndContinue()
    {
        List<Card> cards = new List<Card>();
        foreach (ViewCard pick in picks)
            if (pick != null && pick.Card != null && pick.IsHighlighted())
                cards.Add(pick.Card);
        picks.Clear();

        Controller.Instance.AddCardsToPlayerDeck(cards);

        //View.Instance.Clear();

        Controller.Instance.StartNextLevel();
        //gameObject.SetActive(false);

        Sequence moveSequence = new Sequence();
        moveSequence.Add(new Tween(Wait, 0, 1, 0.8f));
        moveSequence.Add(new SequenceAction(Cleanup));
        moveSequence.Start();
    }
    private void Wait(float progress)
    {

    }
    private void Cleanup()
    {
        DeactivateMenuSelection();

        foreach (CardRewardHolder holder in CardRewardHolders)
            if (holder != null) // not only active ones: this place has usually been switched off by now
                holder.Cleanup();
        View.Instance.Clear();
        gameObject.SetActive(false);
    }
}
