<#
Uploads Builds/Steam/Windows to Steam with SteamCMD (see README.md in this folder).

  powershell -ExecutionPolicy Bypass -File Tools/Steam/push.ps1 -Description "v0.80 (abc1234)"
  powershell -ExecutionPolicy Bypass -File Tools/Steam/push.ps1 -Description "test" -Preview   # checks everything, uploads nothing

Uses the login SteamCMD remembers from the last interactive login (no password here). Prints one result line:
  STEAM UPLOAD OK BuildID=<id>   (exit 0)
  STEAM LOGIN NEEDED             (exit 2: run  steamcmd +login <account> +quit  yourself once)
  STEAM UPLOAD FAILED            (exit 1, followed by the end of SteamCMD's output)
#>
param(
    [Parameter(Mandatory = $true)][string]$Description,
    [switch]$Preview,
    [int]$TimeoutSeconds = 1800
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$config = Get-Content (Join-Path $PSScriptRoot 'steam.json') -Raw | ConvertFrom-Json
$localPath = Join-Path $PSScriptRoot 'steam.local.json'
if (-not (Test-Path $localPath)) { Write-Output "STEAM UPLOAD FAILED"; Write-Output "Missing $localPath (account + steamcmd path; see README.md)."; exit 1 }
$local = Get-Content $localPath -Raw | ConvertFrom-Json

$steamcmd = $local.steamcmd
if (-not (Test-Path $steamcmd)) { Write-Output "STEAM UPLOAD FAILED"; Write-Output "steamcmd not found at $steamcmd"; exit 1 }

$contentRoot = Join-Path $repo $config.contentRoot
if (-not (Test-Path (Join-Path $contentRoot 'Hecatomb.exe'))) { Write-Output "STEAM UPLOAD FAILED"; Write-Output "No build at $contentRoot (run ReleaseBuild.Build first)."; exit 1 }
if (Get-ChildItem $contentRoot -Directory -Filter '*_DoNotShip' -ErrorAction SilentlyContinue) { Write-Output "STEAM UPLOAD FAILED"; Write-Output "A *_DoNotShip folder is still in the build."; exit 1 }

$work = Join-Path $repo 'Builds\Steam'
$scripts = Join-Path $work 'scripts'
$output = Join-Path $work 'output'
New-Item -ItemType Directory -Force $scripts, $output | Out-Null

$desc = ($Description -replace '"', "'")
$depotVdf = Join-Path $scripts ("depot_" + $config.depotId + ".vdf")
$appVdf = Join-Path $scripts ("app_" + $config.appId + ".vdf")

@"
"DepotBuild"
{
	"DepotID" "$($config.depotId)"
	"FileMapping"
	{
		"LocalPath" "*"
		"DepotPath" "."
		"Recursive" "1"
	}
	"FileExclusion" "*.pdb"
	"FileExclusion" "*_DoNotShip*"
}
"@ | Set-Content -Encoding ASCII $depotVdf

@"
"AppBuild"
{
	"AppID" "$($config.appId)"
	"Desc" "$desc"
	"Preview" "$(if ($Preview) { '1' } else { '0' })"
	"SetLive" "$($config.setLive)"
	"ContentRoot" "$contentRoot"
	"BuildOutput" "$output"
	"Depots"
	{
		"$($config.depotId)" "$depotVdf"
	}
}
"@ | Set-Content -Encoding ASCII $appVdf

# Empty stdin: if SteamCMD's remembered login has expired it asks for a password, gets EOF and fails fast instead of hanging.
$stdin = Join-Path $work 'stdin.txt'
Set-Content -Path $stdin -Value '' -Encoding ASCII
$log = Join-Path $work 'steamcmd_output.txt'
$err = Join-Path $work 'steamcmd_error.txt'

$steamArgs = @('+login', $local.account, '+run_app_build', "`"$appVdf`"", '+quit')
$proc = Start-Process -FilePath $steamcmd -ArgumentList $steamArgs -NoNewWindow -PassThru `
    -RedirectStandardInput $stdin -RedirectStandardOutput $log -RedirectStandardError $err
if (-not $proc.WaitForExit($TimeoutSeconds * 1000)) {
    $proc.Kill()
    Write-Output "STEAM UPLOAD FAILED"
    Write-Output "SteamCMD timed out after $TimeoutSeconds s."
    exit 1
}

$text = (Get-Content $log -Raw -ErrorAction SilentlyContinue) + "`n" + (Get-Content $err -Raw -ErrorAction SilentlyContinue)
$ok = [regex]::Match($text, 'Successfully finished AppID (\d+) build \(BuildID (\d+)\)')
if ($ok.Success) {
    Write-Output ("STEAM UPLOAD OK BuildID=" + $ok.Groups[2].Value + $(if ($Preview) { ' (preview: nothing uploaded)' } else { '' }))
    exit 0
}
if ($Preview -and $text -match 'Successfully finished AppID') {
    Write-Output "STEAM UPLOAD OK (preview: nothing uploaded)"
    exit 0
}
if ($text -match '(?i)password:|Login Failure|Invalid Password|Two-factor|Steam Guard|need.*login|Cached credentials not found|No cached credentials') {
    Write-Output "STEAM LOGIN NEEDED"
    Write-Output ("Run once in a terminal:  & '" + $steamcmd + "' +login " + $local.account + " +quit")
    exit 2
}
Write-Output "STEAM UPLOAD FAILED"
($text -split "`n" | Select-Object -Last 30) -join "`n" | Write-Output
exit 1
