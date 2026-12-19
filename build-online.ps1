param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference='Stop'
$project=Join-Path $PSScriptRoot 'src/NightRun.DirectorOnline'
$stage=Join-Path $PSScriptRoot 'build/NightRun.DirectorOnline'
if (!(Test-Path "$PSScriptRoot/build/NightRun/NightRun.dll")) {throw 'Build NightRun first'}
dotnet build $project -c Release -warnaserror:CS0649 "-p:GameManaged=$Game/Probably Stolen_Data/Managed" -o "$PSScriptRoot/build/online-release" -v q
if ($LASTEXITCODE) {throw 'Online extension build failed'}
[void][IO.Directory]::CreateDirectory($stage)
Copy-Item "$project/manifest.xml","$PSScriptRoot/build/online-release/NightRun.DirectorOnline.dll" -Destination $stage
