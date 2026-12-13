<#
Builds both PICO Space Program apps on a Windows laptop with no Claude Code session needed:
Pocket Orbit (this repo) and Worldsmith (shubhamjh15/worldsmith-pico). It installs both on the PICO
Emulator and, if you ask for it, publishes the Worldsmith APK as a GitHub release.

Run it from PowerShell in the folder that holds your projects (for example C:\SpaceProgram):

  if (!(Test-Path pocket-orbit-pico)) { git clone https://github.com/shubhamjh15/pocket-orbit-pico } else { git -C pocket-orbit-pico pull }
  powershell -ExecutionPolicy Bypass -File pocket-orbit-pico\tools\build-all.ps1

Add -Release to also publish Worldsmith's APK as a GitHub release (needs the GitHub CLI, gh, signed in):

  powershell -ExecutionPolicy Bypass -File pocket-orbit-pico\tools\build-all.ps1 -Release

Other switches:
  -Only PocketOrbit | Worldsmith   build just one app
  -NoEmulator                      skip installing on the PICO Emulator
  -Unity "D:\path\to\Unity.exe"    use this Unity Editor if the script can't find it
  -WorldsmithVersion v0.2.0        release tag (default v0.1.0; a tag is never overwritten)

Everything it does is logged to Builds\*.log inside each project's unity folder. The APKs are
not committed: they are ignored by both repos.
#>
param(
    [string]$Root = "",
    [ValidateSet("Both", "PocketOrbit", "Worldsmith")][string]$Only = "Both",
    [switch]$NoEmulator,
    [switch]$Release,
    [string]$WorldsmithVersion = "v0.1.0",
    [string]$Unity = ""
)
$ErrorActionPreference = "Stop"
$UnityVersion = "6000.6.12f1"

function Step($text) { Write-Host ""; Write-Host "== $text" -ForegroundColor Cyan }
function Ok($text) { Write-Host "   $text" -ForegroundColor Green }
function Warn($text) { Write-Host "   $text" -ForegroundColor Yellow }

# Folder that holds both repos: the parent of this repo unless -Root says otherwise.
$thisRepo = Split-Path -Parent $PSScriptRoot
if (-not $Root) { $Root = Split-Path -Parent $thisRepo }
$Root = (Resolve-Path $Root).Path

function Find-Unity {
    if ($Unity) {
        if (Test-Path $Unity) { return $Unity }
        throw "No Unity Editor at $Unity"
    }
    $candidates = @(
        "$env:ProgramFiles\Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe",
        "${env:ProgramFiles(x86)}\Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe"
    )
    # Unity Hub can install editors to a custom folder; it records that folder here.
    $hubPath = Join-Path $env:APPDATA "UnityHub\secondaryInstallPath.json"
    if (Test-Path $hubPath) {
        $custom = (Get-Content $hubPath -Raw).Trim().Trim('"')
        if ($custom) { $candidates += (Join-Path $custom "$UnityVersion\Editor\Unity.exe") }
    }
    foreach ($c in $candidates) { if ($c -and (Test-Path $c)) { return $c } }
    # Last try: any installed 6000.6.x editor.
    $any = Get-ChildItem "$env:ProgramFiles\Unity\Hub\Editor" -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -like "6000.6.*" } | Sort-Object Name -Descending | Select-Object -First 1
    if ($any) { return (Join-Path $any.FullName "Editor\Unity.exe") }
    throw "Couldn't find Unity $UnityVersion. Install it with Unity Hub (with Android Build Support), or pass -Unity with the path to Unity.exe."
}

function Update-Repo($name, $url) {
    $dir = Join-Path $Root $name
    if (-not (Test-Path $dir)) {
        git clone $url $dir | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "git clone failed for $url" }
        Ok "Cloned $name"
        return $dir
    }
    if (git -C $dir status --porcelain) {
        Warn "$name has local changes, so it is built as it is, without pulling."
    } else {
        git -C $dir pull --ff-only | Out-Host
        if ($LASTEXITCODE -ne 0) { Warn "Couldn't fast-forward $name; building what is on disk." }
        else { Ok "$name is up to date" }
    }
    return $dir
}

function Build-App($repoDir, $method, $apkName) {
    $project = Join-Path $repoDir "unity"
    $builds = Join-Path $project "Builds"
    New-Item -ItemType Directory -Force -Path $builds | Out-Null
    $apk = Join-Path $builds $apkName
    $log = Join-Path $builds ($apkName -replace '\.apk$', '-build.log')
    if (Test-Path $apk) { Remove-Item $apk -Force }

    $unityArgs = @("-batchmode", "-quit", "-projectPath", "`"$project`"", "-buildTarget", "Android",
              "-executeMethod", $method, "-outputPath", "`"$apk`"", "-logFile", "`"$log`"")
    Write-Host "   Unity is building $apkName. The first build imports everything and can take 10 to 20 minutes."
    $p = Start-Process -FilePath $UnityExe -ArgumentList $unityArgs -WorkingDirectory $project -Wait -PassThru -NoNewWindow
    if ($p.ExitCode -ne 0 -or -not (Test-Path $apk)) {
        Warn "Build failed (exit code $($p.ExitCode)). Last lines of $log :"
        if (Test-Path $log) { Get-Content $log -Tail 40 | ForEach-Object { Write-Host "   | $_" } }
        throw "$apkName didn't build. The full log is $log"
    }
    $mb = [math]::Round((Get-Item $apk).Length / 1MB, 1)
    Ok "Built $apk ($mb MB)"
    return $apk
}

function Install-OnEmulator($apk) {
    $cli = Get-Command pico-cli -ErrorAction SilentlyContinue
    if (-not $cli) { Warn "pico-cli isn't on PATH, so $([IO.Path]::GetFileName($apk)) wasn't installed on the emulator."; return }
    pico-cli app install "$apk" | Out-Host
    if ($LASTEXITCODE -ne 0) { Warn "pico-cli couldn't install it. Is the PICO Emulator running?"; return }
    Ok "Installed on the PICO Emulator"
}

$UnityExe = Find-Unity
Step "Using Unity at $UnityExe"
$built = [ordered]@{}

if ($Only -ne "Worldsmith") {
    Step "Pocket Orbit"
    $po = Update-Repo "pocket-orbit-pico" "https://github.com/shubhamjh15/pocket-orbit-pico"
    $built.PocketOrbit = Build-App $po "PocketOrbitBuild.BuildAndroid" "PocketOrbit.apk"
}
if ($Only -ne "PocketOrbit") {
    Step "Worldsmith"
    $ws = Update-Repo "worldsmith-pico" "https://github.com/shubhamjh15/worldsmith-pico"
    $built.Worldsmith = Build-App $ws "WorldsmithBuild.BuildAndroid" "Worldsmith.apk"
}

if (-not $NoEmulator) {
    Step "PICO Emulator"
    foreach ($k in $built.Keys) { Install-OnEmulator $built[$k] }
    # The app installed last is the one pico-cli launches.
    if (Get-Command pico-cli -ErrorAction SilentlyContinue) {
        pico-cli app launch | Out-Host
        if ($LASTEXITCODE -eq 0) { Ok "Launched the last installed app. Open the other from the emulator's app library." }
    }
}

if ($Release) {
    Step "GitHub release for Worldsmith $WorldsmithVersion"
    if (-not $built.Worldsmith) { throw "-Release needs the Worldsmith build; don't combine it with -Only PocketOrbit." }
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw "The GitHub CLI (gh) isn't installed. Install it, run 'gh auth login', then run this again with -Only Worldsmith -Release." }
    Push-Location $ws
    try {
        & (Join-Path $ws "tools\release.ps1") -Apk $built.Worldsmith -Version $WorldsmithVersion
        Ok "Released: https://github.com/shubhamjh15/worldsmith-pico/releases/tag/$WorldsmithVersion"
    } finally { Pop-Location }
}

Step "Done"
foreach ($k in $built.Keys) { Ok "$k -> $($built[$k])" }
