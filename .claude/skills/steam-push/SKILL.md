---
name: steam-push
description: Build Hecatomb and upload it to Steam with SteamCMD (pre-flight checks, version bump, release build, smoke test, upload, local tag). Use when the developer says "push a build to Steam", "upload a build", "ship a build to Steam" or similar.
---

# Push a build to Steam

The developer has authorised this whole flow by asking for it: bump, commit, build, upload to Steam (no set-live), tag locally. Work through the steps in order and stop at the first failure with a clear report. Config: `Tools/Steam/steam.json` (app 4820630 = the demo, depot 4820631, upload only). Machine-specific: `Tools/Steam/steam.local.json` (git-ignored: Steam login name, SteamCMD path). Background: `Tools/Steam/README.md`.

Never: set a build live on the default branch, change `setLive` without being asked, post announcements or store updates, push git, type a Steam password or Steam Guard code.

## 1. Before anything

- Unity MCP must be up (`read_console` works). If not, ask the developer to open Unity / start MCP for Unity.
- `git status --short`: if there are uncommitted changes outside `Claude/`, stop and list them. The build would ship them without a commit to point at, so ask whether to commit them first or leave them out.
- Play mode off (`manage_editor stop` if needed).

## 2. Pre-flight

`execute_code`: `return ReleaseBuild.Preflight();`. It must start with `PREFLIGHT OK`. On `FAIL` lines, stop and report them. Read the `note` lines too: the app in `steam.json` is the demo's, so if they say it's not a demo build, ask the developer whether to turn on **Demo** in `Content/ActSettings` before going on. Don't "fix" a dirty scene by saving it without asking: it may hold the developer's work.

## 3. Version

- **Retry rule:** if `HEAD` is a "Version X.XX for Steam" commit with no `steam-X.XX` tag, an earlier push failed after bumping. Reuse it and skip the bump.
- Otherwise `execute_code`: `return ReleaseBuild.BumpVersion();` (0.79 → 0.80). Commit only `ProjectSettings/ProjectSettings.asset` with the message `Version <new> for Steam` and the usual co-author line.

## 4. Build

`execute_code`: `return ReleaseBuild.Build();`. The MCP connection usually drops while Unity builds, so an empty or failed tool result is normal. Then:
- wait for `Builds/Steam/Windows/Hecatomb.exe` and `Hecatomb_Data/resources.assets` to exist and the `*_DoNotShip` folder to be gone (Bash loop with `sleep 5`, about 10 minutes max);
- `execute_code`: `var r = UnityEditor.Build.Reporting.BuildReport.GetLatestReport(); return r.summary.result + " " + r.summary.totalErrors + " " + r.summary.buildEndedAt.ToLocalTime();`. It must be `Succeeded` with 0 errors and end after you started.

## 5. Smoke test

`powershell -ExecutionPolicy Bypass -File Tools/Steam/smoke.ps1`. It needs `SMOKE OK`. Read any "error" lines it lists. Shader warnings and the memory summary at shutdown are normal; exceptions are not.

## 6. Upload

`powershell -ExecutionPolicy Bypass -File Tools/Steam/push.ps1 -Description "v<version> (<short commit hash>)"` (Bash timeout ≥ 10 min).
- `STEAM UPLOAD OK BuildID=<id>`: go on.
- `STEAM LOGIN NEEDED`: SteamCMD's remembered login expired. Give the developer the printed command to run in their own terminal (password + Steam Guard on their phone), then run step 6 again. Don't retry in a loop.
- `STEAM UPLOAD FAILED`: report the output tail. `Builds/Steam/steamcmd_output.txt` and `Builds/Steam/output/*.log` have the details.

`-Preview` runs everything except the upload, for testing the pipeline.

## 7. Tag and report

- `git tag -a steam-<version> -m "Steam build <BuildID>, app <appId>"` on the version commit. Local only, never pushed.
- Report: version, commit, BuildID, smoke result, files changed versus the last build (from `Builds/Steam/output/depot_build_*.log`, "Summary:" line), and the developer's remaining step: set the build live at https://partner.steamgames.com/apps/builds/4820630 (default branch is site-only).
