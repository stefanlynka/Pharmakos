using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The altar where the player chooses what to bring into a run. With boss boons on (BossBoons.On), each boon is a trinket
/// puck and one can be lit. Off: shears are Strings of Fate, the hammer is Gates Beyond, and either or both can be taken.
/// The select screen turns the camera on while it is open.
/// </summary>
public class StyxTrinketArea : MonoBehaviour
{
    public Camera AreaCamera;
    public StyxTrinketOption Shears;
    public StyxTrinketOption Hammer;

    [Header("Boss boons")]
    [Tooltip("The pucks, one per boon there can be. Moved into centred rows for however many are shown.")]
    public List<ViewBuff> BoonSlots = new List<ViewBuff>();
    [Tooltip("Up to this many boons sit in one row; more make two rows.")]
    [Min(1)] public int BoonsInOneRow = 4;
    [Tooltip("Distance between pucks in the container: across, and between the two rows.")]
    public Vector2 BoonSpacing = new Vector2(0.4f, 0.4f);

    readonly Dictionary<ViewBuff, Trinket> boons = new Dictionary<ViewBuff, Trinket>();
    ViewBuff litBoon;

    /// <summary>The boon the player has lit; null for none.</summary>
    public Trinket SelectedBoon => litBoon != null && boons.TryGetValue(litBoon, out Trinket boon) ? boon : null;

    void EnableCamera()
    {
        if (AreaCamera == null) return;
        AreaCamera.gameObject.SetActive(true);
        AreaCamera.enabled = true;
    }

    /// <summary>Lays out these boons: one can be lit, or none. Not pickable: they're all lit, for looking at.</summary>
    public void ShowBoons(List<Trinket> shown, bool pickable)
    {
        EnableCamera();
        Configure(Shears, null);
        Configure(Hammer, null);

        boons.Clear();
        litBoon = null;
        int count = Mathf.Min(shown.Count, BoonSlots.Count);
        int topRow = count <= BoonsInOneRow ? count : (count + 1) / 2;
        for (int i = 0; i < BoonSlots.Count; i++)
        {
            ViewBuff slot = BoonSlots[i];
            slot.SetVisible(i < count);
            slot.SetOnClick(null);
            if (i >= count) continue;

            bool top = i < topRow;
            int inRow = top ? topRow : count - topRow;
            int place = top ? i : i - topRow;
            float z = count == topRow ? 0f : (top ? 0.5f : -0.5f) * BoonSpacing.y;
            Vector3 at = slot.transform.localPosition;
            slot.transform.localPosition = new Vector3((place - (inRow - 1) * 0.5f) * BoonSpacing.x, at.y, z);

            ShowBoon(slot, shown[i]);
            boons[slot] = shown[i];
            if (pickable) slot.SetOnClick(BoonClicked);
            else slot.SetHighlight(true);
        }
    }

    /// <summary>A boon on a puck; hovering it reads its name, then what it does.</summary>
    public static void ShowBoon(ViewBuff slot, Trinket boon)
    {
        PlayerEffectDescriptionData data = boon.GetDescriptionData();
        data.Description = "<u>" + boon.Name + "</u>\n" + boon.Description;
        slot.SetBuffData(boon.MyEffect, data);
    }

    void BoonClicked(ViewBuff clicked)
    {
        ViewBuff before = litBoon;
        if (before != null) before.SetHighlight(false);
        litBoon = clicked == before ? null : clicked;
        if (litBoon != null) litBoon.SetHighlight(true);
    }

    void HideBoons()
    {
        foreach (ViewBuff slot in BoonSlots)
        {
            if (slot == null) continue;
            slot.SetHighlight(false);
            slot.SetOnClick(null);
            slot.SetVisible(false);
        }
        boons.Clear();
        litBoon = null;
    }

    public void ShowUnlocked()
    {
        EnableCamera();
        HideBoons();

        if (Shears == null)
            Shears = FindOption(StyxTrinketOption.Kind.StringsOfFate);
        if (Hammer == null)
            Hammer = FindOption(StyxTrinketOption.Kind.GatesBeyond);

        Configure(Shears, StyxUnlocks.StringsOfFateUnlocked ? new StringsOfFateTrinket() : null);
        Configure(Hammer, StyxUnlocks.GatesBeyondUnlocked ? new GatesBeyondTrinket() : null);
    }

    public void Hide()
    {
        if (Shears != null)
            Shears.Hide();
        if (Hammer != null)
            Hammer.Hide();
        HideBoons();

        if (AreaCamera != null)
            AreaCamera.enabled = false;
    }

    public void CollectSelected(List<Trinket> into)
    {
        AddIfSelected(Shears, into);
        AddIfSelected(Hammer, into);
    }

    static void Configure(StyxTrinketOption option, Trinket trinket)
    {
        if (option != null)
            option.Configure(trinket);
    }

    static void AddIfSelected(StyxTrinketOption option, List<Trinket> into)
    {
        if (option != null && option.Selected && option.Trinket != null)
            into.Add(option.Trinket);
    }

    StyxTrinketOption FindOption(StyxTrinketOption.Kind kind)
    {
        StyxTrinketOption[] options = GetComponentsInChildren<StyxTrinketOption>(true);
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] != null && options[i].TrinketKind == kind)
                return options[i];
        }

        return null;
    }
}
