using UnityEngine;

// Built trinkets from the Hubris design pass (Docs/Design/HubrisContent.md). Real behaviour, borrowed icons. Nothing puts
// them into a run until a pool lists them. Keep class names: saves store trinkets by class name.

/// <summary>A built Hubris trinket with a borrowed icon (a Resources path).</summary>
public abstract class BuiltTrinket<T> : Trinket<T>, IHubrisContent where T : StaticPlayerEffect
{
    readonly string iconPath;

    protected BuiltTrinket(string name, string description, string iconPath)
    {
        Name = name;
        Description = description;
        this.iconPath = iconPath;
        AvailableAsStartingTrinket = false;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        if (data.Icon == null) data.Icon = Resources.Load<Sprite>(iconPath);
        return data;
    }
}

// K10. The oil flask left at graves. Peltast Trumpet's Bone twin; capped because a Doomed never fills the row, so
// with a cheap ritual and a Crop refund it would otherwise loop forever.
public class LekythosTrinket : BuiltTrinket<LekythosTrinketEffectDef>
{
    public const string Text = "When you use a ritual, summon a Doomed (3 times a turn)";

    public LekythosTrinket() : base("Lekythos", Text, DraftIcons.Lekythos) { }
}

public class LekythosTrinketEffectDef : TrinketPlayerEffect
{
    PerTurnCap cap;

    public LekythosTrinketEffectDef(Player owner)
    {
        Owner = owner;
        TargetPlayer = owner;
    }

    public override void Apply()
    {
        Owner.GameState.RitualUsed += OnRitualUsed;
    }

    public override void Unapply()
    {
        Owner.GameState.RitualUsed -= OnRitualUsed;
    }

    void OnRitualUsed(Ritual ritual)
    {
        if (ritual.Owner != TargetPlayer) return;
        if (!cap.TryUse(TargetPlayer.GameState)) return;
        Doomed.Summon(TargetPlayer, this);
    }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        LekythosTrinketEffectDef copy = (LekythosTrinketEffectDef)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    protected override string GetDescription() => LekythosTrinket.Text;
}
