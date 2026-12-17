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

The demo and the full game are the same build (no demo flag in code). To push the full game too, add its app and depot to `steam.json` and extend `push.ps1`.
