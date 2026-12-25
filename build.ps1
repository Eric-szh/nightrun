# Build the release version of the mod and assemble it into build\NightRun (the same folder layout as the Steam Workshop upload).
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 [-Game "<Probably Stolen install folder>"]
#
# Needs the .NET SDK and an installed copy of Probably Stolen (only referenced at compile time, nothing from the game is copied).
# Mirrors tools\install_mod.ps1 -Release -StageOnly in the private repo; tools\sync_public.py checks the result byte for byte
# against the files uploaded to the Workshop, so if one changes the other must change with it.
param(
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen'
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$proj = Join-Path $root 'src\NightRun'
$build = Join-Path $root 'build\release'
$stage = Join-Path $root 'build\NightRun'
$managed = Join-Path $Game 'Probably Stolen_Data\Managed'
if (-not (Test-Path (Join-Path $managed 'Assembly-CSharp.dll'))) { throw "Game assemblies not found: $managed (pass -Game)" }

Push-Location $proj
try {
    $out = dotnet build -c Release -nologo -v q '-p:DefineConstants=NR_RELEASE' '-p:OutputPath=..\..\build\release\' '-p:IntermediateOutputPath=obj\release\' "-p:GameManaged=$managed"
    if ($LASTEXITCODE -ne 0) { $out | Select-Object -Last 20; throw 'Build failed' }
} finally { Pop-Location }

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force (Join-Path $stage 'Textures\Items') | Out-Null
Copy-Item (Join-Path $build 'NightRun.dll') $stage
Copy-Item (Join-Path $proj 'manifest.xml') $stage
# Releases whose DLL points to the Add-on Guide also ship that pointer next to the DLL (AGENTS.md holds the text of that release).
if (Select-String -Path (Join-Path $proj 'ModApi.cs') -Pattern 'nightrun-wiki.pages.dev' -Quiet) {
    Copy-Item (Join-Path $root 'AGENTS.md') (Join-Path $stage 'README.md')
    Copy-Item (Join-Path $root 'AGENTS.md') (Join-Path $stage 'AGENTS.md')
}
$sprites = Join-Path $root 'assets\Sprites\Items'
if (Test-Path $sprites) { Copy-Item (Join-Path $sprites '*.png') (Join-Path $stage 'Textures\Items') }
$loc = Join-Path $root 'assets\Localization'
if ((Test-Path $loc) -and (Get-ChildItem $loc -Filter *.csv)) {
    New-Item -ItemType Directory -Force (Join-Path $stage 'Localization') | Out-Null
    Copy-Item (Join-Path $loc '*.csv') (Join-Path $stage 'Localization')
}
$sounds = Join-Path $root 'assets\Sounds'
if (Test-Path $sounds) {
    $wavs = @(Get-ChildItem $sounds -Filter *.wav -File)
    $oggs = @(Get-ChildItem $sounds -Filter *.ogg -File)
    if ($wavs.Count + $oggs.Count -gt 0) {
        New-Item -ItemType Directory -Force (Join-Path $stage 'Sounds') | Out-Null
        if ($wavs.Count -gt 0) { Copy-Item (Join-Path $sounds '*.wav') (Join-Path $stage 'Sounds') }
        if ($oggs.Count -gt 0) { Copy-Item (Join-Path $sounds '*.ogg') (Join-Path $stage 'Sounds') }
    }
}
$looks = Join-Path $root 'assets\Looks'
if (Test-Path $looks) {
    $lookFiles = Get-ChildItem $looks -File | Where-Object { $_.Extension -in '.png', '.json' }
    if ($lookFiles) {
        New-Item -ItemType Directory -Force (Join-Path $stage 'Looks') | Out-Null
        $lookFiles | ForEach-Object { Copy-Item $_.FullName (Join-Path $stage 'Looks') }
    }
}
$gunMods = Join-Path $root 'assets\GunMods'
if ((Test-Path $gunMods) -and (Get-ChildItem $gunMods -Filter *.json)) {
    New-Item -ItemType Directory -Force (Join-Path $stage 'GunMods') | Out-Null
    Copy-Item (Join-Path $gunMods '*.json') (Join-Path $stage 'GunMods')
}
"Built: $stage"
"NightRun.dll sha256 $((Get-FileHash (Join-Path $stage 'NightRun.dll')).Hash)"
