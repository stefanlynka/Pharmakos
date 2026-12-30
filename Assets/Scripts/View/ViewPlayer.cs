using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ViewPlayer : ViewTarget
{
    public ViewPlayerPortrait ViewPlayerPortrait;

    public Player Player;
    public ViewResources ViewResources;

    public ViewHandHandler HandHandler;

    public ViewBattleRow BattleRow;

    public ViewRitual ViewMinorRitual;
    public ViewRitual ViewMajorRitual;

    public List<ViewBuff> Buffs = new List<ViewBuff>();
    public MeshHighlightEffect MeshHighlightEffect;

    // Only the portrait itself grows on target hover, not the buffs and other children of the player.
    public override Transform HoverScaleTransform
    {
        get
        {
            Transform container = ViewPlayerPortrait != null ? ViewPlayerPortrait.PortraitContainer : null;
            return container != null ? container : transform;
        }
    }

    public void Load(Player player)
    {
        Player = player;
        Target = player;

        PlayerChanged(0);

        player.OnHealthChange -= PlayerChanged;
        player.OnHealthChange += PlayerChanged;

        ViewResources.Init(Player);

        HandHandler.Scale = View.CombatCardScale;
        BattleRow.Setup(Player.BattleRow);

        ViewMinorRitual.Init(Player.MinorRitual);
        ViewMajorRitual.Init(Player.MajorRitual);

        SetHealth(player.Health);

        ViewPlayerPortrait.Load(player);
    }

    public void Clear()
    {
        HandHandler.Clear();
        BattleRow.Clear();

        ViewMinorRitual.Init(null);
        ViewMajorRitual.Init(null);

        ClearBuffs();
    }

    public void UpdatePlayer()
    {
        HandHandler.UpdateHand();
        BattleRow.UpdateRow();
        HandHandler.UpdateKeywordReminders();
        ViewMajorRitual.UpdateRitual();
        ViewMinorRitual.UpdateRitual();
    }

    /// <summary>The portrait is only ever highlighted as a valid target; its MeshHighlightEffect is assigned the TargetMesh preset.</summary>
    public void SetHighlight(bool active)
    {
        if (MeshHighlightEffect != null)
        {
            if (ViewPlayerPortrait != null && ViewPlayerPortrait.Highlight != null)
                ViewPlayerPortrait.Highlight.enabled = false;

            MeshHighlightEffect.SetActive(active);
            return;
        }

        if (ViewPlayerPortrait != null && ViewPlayerPortrait.Highlight != null)
            ViewPlayerPortrait.Highlight.enabled = active;
    }

    private void PlayerChanged(int healthChange)
    {
        //HealthText.text = Player.Health.ToString();
    }
    public void ChangeHealth(int change)
    {
        ViewPlayerPortrait.ChangeHealth(change);
    }
    public void SetHealth(int newHealth)
    {
        ViewPlayerPortrait.SetHealth(newHealth);
    }
    public void SetHeartStrings(int current, int max)
    {
        ViewPlayerPortrait.SetHeartStrings(current, max);
    }
    public int GetHealth()
    {
        return ViewPlayerPortrait.GetHealth();
    }
    public void FlareBuff(StaticPlayerEffect effect)
    {
        if (effect == null)
            return;

        foreach (ViewBuff buff in Buffs)
        {
            if (buff == null || buff.PlayerEffect == null || !buff.ParentObject.activeSelf)
                continue;

            if (!buff.IsBuffCompatible(effect))
                continue;

            buff.FlareHighlight();
            return;
        }
    }

    /// <summary>Where this effect's icon is, if it's showing here.</summary>
    public bool TryGetBuffPosition(StaticPlayerEffect effect, out Vector3 position)
    {
        foreach (ViewBuff buff in Buffs)
        {
            if (buff == null || buff.PlayerEffect == null || !buff.ParentObject.activeSelf || !buff.IsBuffCompatible(effect))
                continue;
            position = buff.Icon != null ? buff.Icon.transform.position : buff.transform.position;
            return true;
        }
        position = default;
        return false;
    }

    public void ClearBuffs()
    {
        foreach (ViewBuff buff in Buffs)
        {
            buff.SetVisible(false);
        }
    }
    public void AddBuff(StaticPlayerEffect playerEffect)
    {
        foreach (ViewBuff buff in Buffs)
        {
            if (buff.ParentObject.activeSelf)
            {
                if (buff.IsBuffCompatible(playerEffect))
                {
                    buff.IncreaseAmount();
                    return;
                }
            }
            else
            {
                PlayerEffectDescriptionData descriptionData = playerEffect.GetDescriptionData();
                buff.SetBuffData(playerEffect, descriptionData, inFight: true);
                buff.SetVisible(true);
                return;
            }
        }
    }

    /// <summary>Hits shown so far. With quick hits a number can still be up when the next one lands: only the last takes it down.</summary>
    public int DamageShown { get; private set; }

    public void ShowDamage(int damage)
    {
        DamageShown++;
        ViewPlayerPortrait.ShowDamage(damage);
    }
    public void HideDamage()
    {
        ViewPlayerPortrait.HideDamage();
    }

    // Same fire brushstroke flurry (and FlameStart sound) used when a card is sacrificed at a temple.
    // Holds until the strokes have finished so the caller can wait before leaving the fight.
    // The portrait art is tilted, so the flurry is parented to that sprite and lifted along its facing.
    public void PlayDeathFlames(Action onComplete)
    {
        BrushStrokeFlurryVfx fire = VfxLibrary.FireBrushStrokes();
        fire.QueueHold = fire.Duration + fire.StrokeLifetime;

        SpriteRenderer portrait = ViewPlayerPortrait != null ? ViewPlayerPortrait.PortraitRenderer : null;
        if (portrait != null)
        {
            fire.AnchorOverride = portrait.transform;
            fire.Lift = 0.2f;
            if (portrait.sprite != null)
            {
                Bounds bounds = portrait.sprite.bounds;
                fire.AreaCenter = bounds.center;
                fire.AreaSize = new Vector2(bounds.size.x, bounds.size.y);
            }
        }

        fire.Play(new VfxContext(null, this), onComplete);
    }
}
