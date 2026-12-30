using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ViewResources : MonoBehaviour
{
    public TextMeshPro GoldText;
    public TextMeshPro BloodText;
    public TextMeshPro BonesText;
    public TextMeshPro CropsText;
    public TextMeshPro ScrollsText;

    public OfferingLabel GoldLabel;
    public OfferingLabel BloodLabel;
    public OfferingLabel BonesLabel;
    public OfferingLabel CropsLabel;
    public OfferingLabel ScrollsLabel;


    private Player player;
    private readonly Dictionary<OfferingType, int> pendingCollectReveals = new Dictionary<OfferingType, int>();
    private readonly Dictionary<OfferingType, int> displayedAmounts = new Dictionary<OfferingType, int>();
    private readonly Dictionary<OfferingType, int> reservedCollectCounts = new Dictionary<OfferingType, int>();

    // Next turn's Gold is in the player's total from the end of their last turn; the counter leaves it out until their turn starts.
    private int heldGoldIncome;

    private static readonly OfferingType[] AllOfferingTypes =
    {
        OfferingType.Gold,
        OfferingType.Blood,
        OfferingType.Bone,
        OfferingType.Crop,
        OfferingType.Scroll
    };

    public void Init(Player player)
    {
        this.player = player;

        GoldLabel.SetSummaryText("Used to play cards. Gain " + player.GoldPerTurn + " each turn and save what you don't spend, up to " + Player.MaxGold);
        BloodLabel.SetSummaryText("When a Player's life changes on your turn, gain that much Blood");
        BonesLabel.SetSummaryText("When a Follower dies on your turn, gain one Bone");
        CropsLabel.SetSummaryText("When a Follower is summoned on your turn, gain one Crop");
        ScrollsLabel.SetSummaryText("When you play a Spell on your turn, gain one Scroll");

        GoldLabel.OfferingName.text = "Gold";
        BloodLabel.OfferingName.text = "Blood";
        BonesLabel.OfferingName.text = "Bones";
        CropsLabel.OfferingName.text = "Crops";
        ScrollsLabel.OfferingName.text = "Scrolls";

        GoldLabel.Icon.sprite = OfferingHandler.Instance.GetOfferingFrameSprite(OfferingType.Gold);
        BloodLabel.Icon.sprite = OfferingHandler.Instance.GetOfferingFrameSprite(OfferingType.Blood);
        BonesLabel.Icon.sprite = OfferingHandler.Instance.GetOfferingFrameSprite(OfferingType.Bone);
        CropsLabel.Icon.sprite = OfferingHandler.Instance.GetOfferingFrameSprite(OfferingType.Crop);
        ScrollsLabel.Icon.sprite = OfferingHandler.Instance.GetOfferingFrameSprite(OfferingType.Scroll);

        player.OnOfferingsChange -= RefreshResources;
        player.OnOfferingsChange += RefreshResources;
        player.OnGoldIncome -= HoldGoldIncome;
        player.OnGoldIncome += HoldGoldIncome;
        heldGoldIncome = 0;

        CollectEpoch++;
        pendingCollectReveals.Clear();
        displayedAmounts.Clear();
        reservedCollectCounts.Clear();
        foreach (OfferingType type in AllOfferingTypes)
        {
            displayedAmounts[type] = GetActualAmount(type);
            GetOfferingLabel(type)?.SetHoverEnabled(player.IsHuman);
        }

        RefreshResources();
    }

    /// <summary>
    /// Incremented whenever labels are snapped to the player's state, so queued collect
    /// reveals from before the snap don't advance the count past the synced value.
    /// </summary>
    public int CollectEpoch { get; private set; }

    /// <summary>
    /// Called when an offering sprite arrives: reserves and returns the pitch index for
    /// the collect sound. The displayed count only advances when the queued note plays.
    /// </summary>
    public int ReserveCollectedOffering(OfferingType type)
    {
        int displayed = GetDisplayedAmount(type);
        if (!reservedCollectCounts.TryGetValue(type, out int reserved) || reserved < displayed)
            reserved = displayed;

        reserved++;
        reservedCollectCounts[type] = reserved;
        return reserved;
    }

    /// <summary>
    /// Called when a queued collect note plays: advances the displayed count by one and pulses the label.
    /// </summary>
    public void RevealCollectedOffering(OfferingType type, int epoch)
    {
        if (epoch == CollectEpoch)
        {
            if (pendingCollectReveals.TryGetValue(type, out int pending) && pending > 0)
                pendingCollectReveals[type] = pending - 1;

            displayedAmounts[type] = GetDisplayedAmount(type) + 1;
            ApplyDisplayedAmount(type);
            SyncRitualReadyState();
        }

        PlayCollectPulse(type);
    }

    public void RefreshResources()
    {
        foreach (OfferingType type in AllOfferingTypes)
        {
            // Don't clobber in-flight collect reveals.
            if (GetPending(type) > 0)
                continue;

            displayedAmounts[type] = GetActualAmount(type);
            reservedCollectCounts.Remove(type);
        }

        ApplyAllDisplayedAmounts();
    }

    /// <summary>
    /// Snap labels to the player's current offerings and cancel any in-flight collect reveals.
    /// Used when the next turn banner appears.
    /// </summary>
    public void SyncToPlayerState()
    {
        CollectEpoch++;
        pendingCollectReveals.Clear();
        reservedCollectCounts.Clear();
        foreach (OfferingType type in AllOfferingTypes)
            displayedAmounts[type] = GetActualAmount(type);

        ApplyAllDisplayedAmounts();
        SyncRitualReadyState();
    }

    private void HoldGoldIncome(int amount)
    {
        heldGoldIncome = amount;
    }

    /// <summary>
    /// The player's turn is starting: their held-back Gold joins the counter, with a "+X" floating off it.
    /// </summary>
    public void RevealGoldIncome()
    {
        int income = heldGoldIncome;
        ForgetGoldIncome();
        if (income > 0)
            GoldLabel.PlayGain(income);
    }

    /// <summary>Stops holding Gold back, without a "+X": the player's Gold was set afresh (a god or a boss's second form arrived).</summary>
    public void ForgetGoldIncome()
    {
        if (heldGoldIncome == 0)
            return;

        heldGoldIncome = 0;
        if (GetPending(OfferingType.Gold) == 0)
            displayedAmounts[OfferingType.Gold] = GetActualAmount(OfferingType.Gold);
        ApplyDisplayedAmount(OfferingType.Gold);
    }

    public void QueuePendingCollect(OfferingType type, int amount)
    {
        if (amount <= 0) return;

        pendingCollectReveals.TryGetValue(type, out int pending);
        pending += amount;
        pendingCollectReveals[type] = pending;

        // Hide newly gained amount until offerings arrive and reveal it.
        // If live totals were already end-of-turn reset, keep the current displayed value.
        int fromActual = GetActualAmount(type) - pending;
        if (fromActual >= 0)
            displayedAmounts[type] = fromActual;

        ApplyDisplayedAmount(type);
    }

    public OfferingLabel GetOfferingLabel(OfferingType type)
    {
        return type switch
        {
            OfferingType.Gold => GoldLabel,
            OfferingType.Blood => BloodLabel,
            OfferingType.Bone => BonesLabel,
            OfferingType.Crop => CropsLabel,
            OfferingType.Scroll => ScrollsLabel,
            _ => null
        };
    }

    public void PlayCollectPulse(OfferingType type)
    {
        OfferingLabel label = GetOfferingLabel(type);
        if (label != null)
            label.PlayCollectPulse();
    }

    public int GetDisplayedAmount(OfferingType type)
    {
        if (displayedAmounts.TryGetValue(type, out int displayed))
            return displayed;

        return GetActualAmount(type);
    }

    public bool HasDisplayedOfferingsFor(Ritual ritual)
    {
        if (ritual == null)
            return false;

        foreach (KeyValuePair<OfferingType, int> cost in ritual.Costs)
        {
            if (GetDisplayedAmount(cost.Key) < ritual.GetCost(cost.Key))
                return false;
        }

        return true;
    }

    /// <summary>
    /// The player tried something they can't pay for: every offering they're short of shakes and flushes. False (and no
    /// feedback) when they have enough, so something else was in the way. Pass the card's cost to flush those numbers too.
    /// </summary>
    public bool ShowShortfall(IEnumerable<KeyValuePair<OfferingType, int>> costs, ViewOfferingCost cardCost = null, bool playSound = true)
    {
        bool isShort = false;
        foreach (KeyValuePair<OfferingType, int> cost in costs)
        {
            if (GetDisplayedAmount(cost.Key) >= cost.Value)
                continue;

            isShort = true;
            OfferingLabel label = GetOfferingLabel(cost.Key);
            if (label != null)
                label.PlayShortfall();
            if (cardCost != null)
                cardCost.PlayShortfall(cost.Key);
        }

        if (isShort && playSound && View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayCannotAfford();
        return isShort;
    }

    void SyncRitualReadyState()
    {
        if (player == null || View.Instance == null)
            return;

        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(player);
        if (viewPlayer == null)
            return;

        if (viewPlayer.ViewMajorRitual != null)
            viewPlayer.ViewMajorRitual.SyncOfferingReadyState();
        if (viewPlayer.ViewMinorRitual != null)
            viewPlayer.ViewMinorRitual.SyncOfferingReadyState();
    }

    private void ApplyAllDisplayedAmounts()
    {
        ApplyDisplayedAmount(OfferingType.Gold);
        ApplyDisplayedAmount(OfferingType.Blood);
        ApplyDisplayedAmount(OfferingType.Bone);
        ApplyDisplayedAmount(OfferingType.Crop);
        ApplyDisplayedAmount(OfferingType.Scroll);
    }

    private void ApplyDisplayedAmount(OfferingType type)
    {
        OfferingLabel label = GetOfferingLabel(type);
        if (label == null || label.OfferingAmount == null)
            return;

        int shown = GetDisplayedAmount(type);
        if (type == OfferingType.Gold)
            label.OfferingAmount.text = shown + "/" + Player.MaxGold;
        else
            label.OfferingAmount.text = shown.ToString();
    }

    private int GetActualAmount(OfferingType type)
    {
        if (player == null || player.Offerings == null || !player.Offerings.ContainsKey(type))
            return 0;

        int amount = player.Offerings[type];
        return type == OfferingType.Gold ? Mathf.Max(0, amount - heldGoldIncome) : amount;
    }

    private int GetPending(OfferingType type)
    {
        pendingCollectReveals.TryGetValue(type, out int pending);
        return pending;
    }

    public Vector3 GetOfferingPosition(OfferingType type)
    {
        TextMeshPro text = type switch
        {
            OfferingType.Gold => GoldText,
            OfferingType.Blood => BloodText,
            OfferingType.Bone => BonesText,
            OfferingType.Crop => CropsText,
            OfferingType.Scroll => ScrollsText,
            _ => null
        };

        if (text == null)
        {
            Debug.LogError("Offering type not recognized: " + type.ToString());
            return transform.position;
        }

        return text.transform.position;
    }
}
