# Steam builds

Say **"push a build to Steam"** to Claude: the `steam-push` skill (`.claude/skills/steam-push/SKILL.md`) runs everything below and leaves you one step, setting the build live in Steamworks.

| Step | How |
|---|---|
| Pre-flight checks | `ReleaseBuild.Preflight()` (also **Tools → Steam → Pre-flight Check**): compiles, scene saved, only GameScene in the build, no active Test Chamber button, no testing toggles left on (`OverworldMapNode.DevMoveAnywhere`, `ProgressionHandler.FORCED_FIRST_EVENT` / `FORCED_STARTER_BUNDLE_RITUAL` / `HUBRIS_OVERRIDE`), bug-report webhook file present |
| Version | `ReleaseBuild.BumpVersion()`: +0.01, committed as "Version X.XX for Steam" |
| Build | `ReleaseBuild.Build()` (also **Tools → Steam → Build Release (Windows)**): clean release build into `Builds/Steam/Windows`, `*_DoNotShip` removed |
| Smoke test | `Tools/Steam/smoke.ps1`: runs the build for 25 s with its own log and fails on crashes or exceptions |
| Upload | `Tools/Steam/push.ps1 -Description "..."` (add `-Preview` to check without uploading): SteamCMD from the Steamworks SDK, upload only |
| Record | local git tag `steam-X.XX` (never pushed) |
| **You** | set the build live: https://partner.steamgames.com/apps/builds/4820630 |

## Files

- `steam.json`: app 4820630 (demo) and depot 4820631. `setLive` is empty (upload only). Set it to a branch name to make each push go live on that non-default branch (the branch must exist in Steamworks).
- `steam.local.json` (**git-ignored**, per machine): `account` (Steam login name) and `steamcmd` (path to `steamcmd.exe`, here the SDK's `tools/ContentBuilder/builder/steamcmd.exe`).
- Generated each push under `Builds/Steam/` (git-ignored): `scripts/` (the VDFs), `output/` (SteamCMD logs and manifests), `steamcmd_output.txt`, `smoke.log`.

## Login

The scripts never handle your password. SteamCMD remembers the last interactive login on this machine (a token that lasts months). When it expires, the push stops with `STEAM LOGIN NEEDED`. Then run this once in a terminal, enter your password and confirm on your phone:

```
C:\SteamworksSDK\sdk\tools\ContentBuilder\builder\steamcmd.exe +login <account> +quit
```

## Demo or full game

One flag decides: **Demo** at the top of `Assets/Resources/Content/ActSettings`. Ticked, players only get the First Descent, the menu shows the other two as coming in the full game, and winning ends on the demo's own words with a wishlist button (**Store Page**, same place, is what it opens; it still has the demo's app number, so put the full game's there). The demo holds the old game's fights, bosses and events plus Hubris, with Zeus, Ares and Apollo (**Demo Has New Gods** adds Poseidon and Aphrodite); the switches under it only matter for the full game. To play exactly that in the editor without ticking it: Ctrl+Shift+D on the main menu. The pre-flight report says which one you're about to build and what's switched on. `steam.json` points at the demo's app, so tick it before a push there, and commit the change.

To push the full game too, add its app and depot to `steam.json` and extend `push.ps1`.
