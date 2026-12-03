# VFX notes

- **Post-processing pulses:** `PostFXPulse` makes its own GameObject and runtime global Volume (priority 100) on first use
  and animates that volume's weight; settings come from `Resources/Content/PostFXPulseSettings`. Triggers today:
  human damage in `ChangeStatsAnimation`; ritual gathering and climax in `RitualInvocationRun` (see `Rituals/CLAUDE.md`). View code only: never call it
  from game logic (the AI simulates off the main thread). Full post-processing guide: `Docs/PostProcessing.md`.
- **Fire burns** (`VfxLibrary.FireBrushStrokes`: temple tribute, main-menu altar, Strings of Fate discards, a defeated
  portrait) carry a `FireGlow` on the flurry's `Glow` field: a flickering point light and stretched ember particles,
  played in the flurry's own space so they follow the same anchor and area. Sizes are in anchor units (a card is ~5.4
  wide) and light intensity is multiplied by the anchor's scale squared (URP lights fall off with distance squared),
  so one preset fits the temple's small cards (scale 0.15) and the board's (1.2). Particle colours are 8-bit, so ember
  brightness for bloom lives on a material copy (`EmberBrightness` → `_BaseColor`), not in the colours. Embers leave
  the anchor when the fire ends so the last ones finish rising after the card is hidden. Water floods have no glow.
