using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Named, reusable effect presets. Every call returns a fresh instance so callers can tweak fields freely.
/// </summary>
public static class VfxLibrary
{
    const string FireStrokeMaterialPath = "VFX/Materials/BrushStrokeFire";

    // Washes on the element ramps (Docs/StyleGuide.md "Effects (VFX)"): growth green for buffs and healing, blood red for
    // harm, Votive Gold for a spent heartstring. Was a near-neon green (0.25, 0.95, 0.3) and a hot red (0.95, 0.2, 0.15).
    static readonly Color GrowthWash = new Color(0.45f, 0.76f, 0.34f, 0.3f);
    static readonly Color BloodWash = new Color(0.82f, 0.15f, 0.13f, 0.3f);
    // A player's health is life, the Blood offering's theme: healing washes the portrait in the warm top of the Blood ramp
    // (wet coral), lighter than harm's blood red. Positive follower stat changes stay growth green.
    static readonly Color HealWash = new Color(0.88f, 0.30f, 0.24f, 0.3f);
    static readonly Color GoldWash = new Color(0.9f, 0.72f, 0.35f, 0.3f);

    // A god answering a ritual: offerings stream into its sigil, then the boon lands on the target. Timed to the
    // ritual's invocation sound; look per god from its RitualTheme. See RitualInvocationVfx.
    public static RitualInvocationVfx RitualInvocation(Ritual ritual)
    {
        return new RitualInvocationVfx(ritual);
    }

    // Flame brushstrokes flurry over the anchor (e.g. a CardView) until it is completely covered, then die down
    public static BrushStrokeFlurryVfx FireBrushStrokes()
    {
        return new BrushStrokeFlurryVfx
        {
            SpriteFolder = "Images/Particles/Fire",
            // Living paint (BrushStrokeReveal _LIVING_PAINT): oxblood contours, paint flowing up through each stroke,
            // strokes charring away as they're wiped. Empty falls back to the plain stroke material.
            Material = Resources.Load<Material>(FireStrokeMaterialPath),
            // The same painted strokes in three heats (Tools/VFX/build_stroke_sets.py): it flares gold, burns orange and
            // smoulders oxblood before it clears; strokes low in the fire run hotter than the tips
            HeatFolders = new[] { "Images/Particles/FireEmber", "Images/Particles/FireFlame", "Images/Particles/FireCore" },
            // The heart stays small and low (Docs/StyleGuide.md "Effects (VFX)": three values, a small light heart)
            HeatOverTime = new AnimationCurve(
                new Keyframe(0f,    0.72f),  // the first strokes catch hot
                new Keyframe(0.25f, 0.52f),  // the body burns orange
                new Keyframe(0.6f,  0.45f),
                new Keyframe(0.85f, 0.25f),  // dying down to a smoulder
                new Keyframe(1f,    0.05f)),
            HeatByHeight = 0.45f,
            HeatJitter = 0.3f,
            StartSoundPath = "Audio/SFX/Rituals/FlameStart",
            Duration = 1f,       // how long new strokes keep being created
            PeakRate = 90f,      // strokes per second when the curve is at 1
            RateOverTime = new AnimationCurve(
                new Keyframe(0f,   0.6f),   // starts at 20% of peak (9 per second)
                new Keyframe(0.4f, 1f),     // full rate 0.8 seconds in
                new Keyframe(0.75f, 1f),    // holds full rate until 1.7 seconds
                new Keyframe(1f,   0f)),    // dies out by 2 seconds
            PaintInDuration = 0.1f,
            HoldDuration = 0.25f,
            WipeOutDuration = 0.1f,
            ScaleMin = 1.5f,
            ScaleMax = 2.5f,
            AngleJitter = 15f,
            RiseSpeed = 2f,
            WiggleAmplitude = 0.12f,
            WiggleFrequency = 1.5f,
            QueueHold = 2f,
            // Real light on what's around the flames, and embers rising off them
            Glow = new FireGlow(),
        };
    }

    // Water brushstrokes flood the anchor's area from right to left, then drain away the same way. Strokes are short-lived
    // and keep being replaced; the flood moves because of where they're allowed to spawn. The whole area is covered from
    // about SweepDuration + PaintInDuration until SweepOutDelay.
    // Callers covering a large area should set AreaSize, CoverageCellSize, scale and PeakRate to match it. The Drown spell
    // uses it; the River Styx has its own layered flood (StyxFloodVfx).
    public static BrushStrokeFlurryVfx WaterFlood()
    {
        BrushStrokeFlurryVfx flood = new BrushStrokeFlurryVfx
        {
            SpriteFolder = "Images/Particles/Sea",   // the water ramp (Tools/VFX/build_stroke_sets.py Sea)
            PeakRate = 280f,
            SweepDirection = Vector2.left,
            SweepDuration = 1.5f,
            SweepOutDelay = 2f,
            PaintInDuration = 0.15f,
            HoldDuration = 0.35f,
            WipeOutDuration = 0.2f,
            ScaleMin = 0.6f,
            ScaleMax = 1f,
            // The water sprites are vertical: turned a quarter, they lie horizontally and paint/wipe right to left
            StrokeAngle = 90f,
            AngleJitter = 8f,
            SortingOrder = 10000,
        };
        flood.Duration = flood.SweepOutDelay + flood.SweepDuration;
        flood.QueueHold = flood.Duration + flood.StrokeLifetime;
        return flood;
    }

    // The card's body fades to black over its art, text, and icons
    public static CharCardVfx CharCard()
    {
        return new CharCardVfx();
    }

    // Same wash as StatChangeTint, played on the target player's portrait.
    public static PortraitColorFlashVfx PortraitColorFlash(Color color, float duration = 0.8f)
    {
        duration = Mathf.Max(duration, 0.05f);
        return new PortraitColorFlashVfx
        {
            FlashColor = color,
            Duration = duration,
            QueueHold = duration,
        };
    }

    // Gold wash when a heartstring is spent to stop lethal damage.
    public static PortraitColorFlashVfx PortraitHeartstringFlash(float duration = 0.8f)
    {
        return PortraitColorFlash(GoldWash, duration);
    }

    // A heartstring breaks: a wave of painted gold rolls out from the player's portrait over the whole field, with embers
    // thrown off the break. Holds the queue until the wave has crossed.
    public static ParallelVfx HeartstringWave()
    {
        return new ParallelVfx(new HeartstringWaveVfx(), new ParticleBurstVfx
        {
            Count = 46,
            SpeedMin = 14f,
            SpeedMax = 40f,
            LifetimeMin = 0.5f,
            LifetimeMax = 1.3f,
            SizeMin = 0.35f,
            SizeMax = 0.9f,
            // Pale Votive Gold cooling through terracotta, like every ember
            StartColor = new Color(1f, 0.88f, 0.58f),
            EndColor = new Color(0.78f, 0.36f, 0.16f, 0f),
            Drag = 2.5f,
            LiftTowardCamera = 10f,
            SortingOrder = 22000,   // over the wave
        });
    }

    // Warm red wash when a player gains health (life, the Blood offering's colour).
    public static PortraitColorFlashVfx PortraitHealFlash(float duration = 0.8f)
    {
        return PortraitColorFlash(HealWash, duration);
    }

    // A green or red wash over the card. It fades in quickly, holds, and is gone when duration elapses.
    public static CharCardVfx StatChangeTint(bool buff, float duration)
    {
        duration = Mathf.Max(duration, 0.05f);
        return new CharCardVfx
        {
            CharColor = buff ? GrowthWash : BloodWash,
            Delay = 0f,
            FadeDuration = duration * 0.5f,
            FadeOutDuration = duration * 0.5f,
            Lifetime = duration,
            QueueHold = duration,
        };
    }

    // The card burns: a fire brushstroke flurry over it while it chars black underneath
    public static ParallelVfx FireSacrifice()
    {
        return new ParallelVfx(FireBrushStrokes(), CharCard());
    }

    public static ParticleBurstVfx LightningSparks()
    {
        return new ParticleBurstVfx
        {
            Count = 40,
            SpeedMin = 6f,
            SpeedMax = 12f,
            LifetimeMin = 0.2f,
            LifetimeMax = 0.5f,
            SizeMin = 0.08f,
            SizeMax = 0.2f,
            // Embers, not cold blue sparks (no cyan): pale gold cooling through terracotta
            StartColor = new Color(1f, 0.9f, 0.68f),
            EndColor = new Color(0.85f, 0.4f, 0.18f, 0f),
            Drag = 4f,
            QueueHold = 0.2f,
        };
    }
}
