# Audio notes (place beds)

- **`AreaAmbience`** (scene object `AudioHandler/AreaAmbience`): one looping bed per 3D place, each with the place's
  cameras, clip and Volume. A bed plays while any of its cameras is enabled and crossfades (equal power, `FadeIn` 2 s,
  `FadeOut` 0.8 s) when screens change, so no screen code calls it. Areas stay active and only their cameras switch,
  which is why it watches cameras; it lives on an always-active object so nothing cuts a bed dead. A place can list
  several cameras: the temple's bed carries on into the ritual reward, the Styx's into its trinket screens, the
  aftermath covers card and trinket rewards. Each visit starts at a random point in the loop.
- **Clips** (`Resources/Audio/Ambience`) are rendered by `Tools/Audio/build_ambience.py` from known synthetic layers
  (room tone, fire breath and ticks, slow water laps and hull knocks, wind, distant crickets), 60 s seamless loops at
  -30 LUFS, peaks under -6 dBFS. Ominous places are band-limited low (Styx 1.6 kHz, aftermath 3 kHz). Imported Vorbis,
  compressed in memory (decompressed, five beds would be ~50 MB).
- **Levels:** routed to the Ambience group (+12 dB, under SFX, so the Sound Effects slider sets it). At Volume 0.18 the
  market bed measured about the same LUFS as the menu music on that screen, so beds sit at 0.06-0.08 (~9 dB under it).
  Set by meter, not by ear: tune them by listening.
- Stable Audio generations were tried first (prompts in the script, `--generated` masters them into
  `Claude/AreaIdentity/Audio/generated`): their spectrograms showed tonal hums, loud metronomic crickets and blips.
