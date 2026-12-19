#requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Game,
    [ValidateSet('Build','Quick','Hive','Combat','Replay','Migration','OnlineMock','Unity','Full','Stress','Extended')]
    [string]$Profile='Quick',
    [ValidateRange(1,100)][int]$Seeds=10,
    [string]$LegacyFolder='',
    [string]$Template='D:\workspace\NightRunTestLab\Build'
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$tests="$PSScriptRoot/Director"
$stage="$root/build/NightRun"
$ext="$root/build/NightRun.DirectorOnline"
$dll="$stage/NightRun.dll"
$transport="$ext/NightRun.DirectorOnline.dll"
$out=Join-Path $root ("build/checks/validation-"+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($out)
Write-Host "Validation $out"
$common=@{Game=$Game;Native=$dll;Plugin=$dll}
$vars=@(Get-ChildItem Env: | Where-Object Name -Match '^(NRD_|HIVE_|NIGHTRUN_TEST_|NIGHTRUN_EXTENSION$)')
$report=[ordered]@{Profile=$Profile;Seeds=$Seeds;Passed=$false;Stages=[ordered]@{}}
function Invoke-Suite([string]$Name,[scriptblock]$Run,[string[]]$Patterns){
    $script:stageName=$Name
    $log="$out/$Name.log"
    Write-Host $Name
    $LASTEXITCODE=0
    & $Run *> $log
    if($LASTEXITCODE){throw "$Name exit $LASTEXITCODE"}
    $hits=foreach ($pattern in $Patterns) {
        $hit=@(Select-String -LiteralPath $log -Pattern $pattern)
        if(!$hit.Count){throw "Missing $pattern in $log"}
        $hit.Line
    }
    $report.Stages[$Name]=@($hits)
}
function Clear-TestOptions {
    Get-ChildItem Env: | Where-Object Name -Match '^(NRD_|HIVE_|NIGHTRUN_TEST_|NIGHTRUN_EXTENSION$)' | ForEach-Object { [Environment]::SetEnvironmentVariable($_.Name,$null,'Process') }
}
try {
    Clear-TestOptions
    $stageName='Build'
    & "$root/build.ps1" -Game $Game *> "$out/build.log"
    & "$root/build-online.ps1" -Game $Game *> "$out/extension.log"
    dotnet build "$root/src/NightRun.Rules" -c Release --no-incremental -warnaserror -p:NuGetAudit=false -v q *> "$out/rules.log"
    if($LASTEXITCODE){throw 'Standalone rules failed'}
    Invoke-Suite Standalone {pwsh -NoProfile -File "$PSScriptRoot/Test-StandaloneRules.ps1" -Rules "$root/src/NightRun.Rules/bin/Release/netstandard2.1/NightRun.Rules.dll"} @('^PASS standalone rules 5 sites, 5 routes, no host binding$')
    $report.Version=([xml](Get-Content -Raw "$stage/manifest.xml")).DocumentElement.ModVersion
    $report.PluginHash=(Get-FileHash $dll).Hash
    $report.ManifestHash=(Get-FileHash "$stage/manifest.xml").Hash
    $report.ExtensionHash=(Get-FileHash $transport).Hash
    $env:NIGHTRUN_TEST_VERSION=$report.Version
    $env:NIGHTRUN_TEST_HASH=$report.PluginHash
    $stageName='Scan'
    $report.Host=& "$tests/Test-Activation.ps1" -Game $Game -Folder $stage
    $report.Online=& "$tests/Test-Activation.ps1" -Game $Game -Folder $ext -Online
    $report.Controls=& "$tests/Test-LocalControls.ps1" -Game $Game -Folder $stage
    $stageName='NativeCalls'
    $managed=Join-Path $Game 'Probably Stolen_Data/Managed'
    dotnet build "$PSScriptRoot/NativeCalls" -c Release -warnaserror -v q "-p:GameManaged=$managed" *> "$out/native-build.log"
    if($LASTEXITCODE){throw 'Native call audit build failed'}
    $auditArgs=@($dll,$managed,"$PSScriptRoot/reports/22-targets.tsv")
    if($LegacyFolder){$auditArgs+=(Resolve-Path -LiteralPath $LegacyFolder).Path}
    dotnet "$PSScriptRoot/NativeCalls/bin/Release/net8.0/NativeCalls.dll" @auditArgs > "$out/native.json" 2> "$out/native-errors.log"
    if($LASTEXITCODE){throw "Native call audit failed, see $out/native-errors.log"}
    $report.NativeCalls=Get-Content "$out/native.json" -Raw|ConvertFrom-Json
    $stageName='Assets'
    $report.Sprites=@(& "$tests/Test-ChipArt.ps1" -Folder $stage).Count
    $art=Get-Item "$root/assets/DirectorTextures"
    $textures=Get-ChildItem $art -Recurse -File
    foreach($f in $textures) {
        $rel=$f.FullName.Substring($art.FullName.Length+1)
        if((Get-FileHash $f).Hash -ne (Get-FileHash "$stage/Textures/$rel").Hash){throw "Texture $rel"}
    }
    $report.DirectorTextures=$textures.Count
    if($textures.Count -ne 120 -or $report.Sprites -ne 12){throw 'Incomplete artwork'}
    $all=$Profile -eq 'Full'
    if($all -or $Profile -in 'Quick','Replay','OnlineMock','Combat'){
        $env:NIGHTRUN_EXTENSION=$transport
        Invoke-Suite Memory {& "$tests/Verify-Ledger.ps1" @common -MemoryReplay} @('^PASS offline notice','^PASS extension attach','^PASS connectivity controller','^Ledger=False tapes=60','^Ledger=True tapes=60','^PASS stale reply guards')
        [Environment]::SetEnvironmentVariable('NIGHTRUN_EXTENSION',$null,'Process')
        Invoke-Suite Ledger {& "$tests/Verify-Ledger.ps1" @common} @('^PASS input shield','^Ledger runs=60','^PASS 18 asymmetric')
    }
    if($all -or $Profile -in 'Combat','Replay'){
        Invoke-Suite Battles {& "$tests/Run-AutoBattle.ps1" @common -Seeds $Seeds} @('^preset=')
        $groups=@{}
        foreach($line in $report.Stages.Battles){
            if($line -notmatch '^preset=(True|False) Region=(Rat|Ledger) games=(\d+) .*replayOK=(\d+)\b'){throw $line}
            $id=$Matches[1]+$Matches[2]
            if($groups.ContainsKey($id) -or [int]$Matches[3] -ne 6*$Seeds -or $Matches[3] -ne $Matches[4] -or $line -match '\b(stopped|cap|other)=[1-9]'){throw $line}
            $groups[$id]=$true
        }
        if($groups.Count -ne 4){throw 'Missing combat group'}
    }
    if($all -or $Profile -in 'Hive','Migration','Stress'){
        Invoke-Suite Compatibility {& "$tests/Run-HotfixTrial.ps1" @common} @('^PASS Legacy','^PASS \w+ Harmony')
        if($report.Stages.Compatibility.Count -ne 8){throw 'Missing API case'}
        Invoke-Suite Routes {pwsh -NoProfile -File "$tests/Test-DistrictStates.ps1" -Native $dll -Plugin $dll} @('^PASS map=')
        if($report.Stages.Routes.Count -ne 12){throw 'Missing route state'}
        $suites=[ordered]@{
            ALERT_STORE=@('^PASS native read/visit')
            ALERT_BUDGET=@('^PASS 24000 budgets, 240 scout','^PASS native LuckSwap upgrades=[1-9]','^PASS native GiveExitGoods .*payouts=240, entry exits=12')
            ROAD=@('^PASS roads 100000','^PASS 400 native','^PASS 96 corridor')
            NEWS_TURNS=@('^PASS news .*rooms=504, matchedSteps=1512')
            FULL=@('^PASS warehouse preview: two identical warnings, 14/14 steps, live HP 80','^\[NewsTrial\] PASS rooms=3024 replay=3024 returns=3024','^PASS migration:','^PASS migration reset:','^PASS board recovery:','^PASS tonight:','^PASS native board: 180','^PASS chip art','^PASS early: 6 native ExitFromMap callbacks','^PASS district native session','^PASS Hive command .* rooms=(\d+) replays=\1 ')
        }
        if($Profile -eq 'Stress'){$suites=[ordered]@{SWEEP=$suites.FULL+@('^PASS balanced sweep')}}
        foreach($mode in $suites.Keys){
            if($mode -ne 'FULL'){[Environment]::SetEnvironmentVariable("NRD_$mode",'1','Process')}
            try {Invoke-Suite $mode {& "$tests/Run-HiveTrial.ps1" @common -Seeds $Seeds} $suites[$mode]}
            finally {[Environment]::SetEnvironmentVariable("NRD_$mode",$null,'Process')}
        }
        if($Profile -eq 'Stress' -and @($report.Stages.SWEEP -match '^PASS balanced sweep').Count -ne 3){throw 'Unbalanced stress test'}
    }
    if($all -or $Profile -eq 'Extended'){
        Invoke-Suite View {& "$tests/Run-ViewTrial.ps1" @common} @('^PASS wire spool','^PASS tool refresh')
        Invoke-Suite Hover {& "$tests/Run-HoverTrial.ps1" @common} @('^PASS .*336 crossings, native=336 with mod=336')
        Invoke-Suite Compressor {& "$tests/Run-CompressorTrial.ps1" @common} @('^PASS compression suite','^PASS Phase5 native group receipts x18')
        Invoke-Suite Marker {& "$tests/Run-MarkerTrial.ps1" @common} @('^PASS test menu','^PASS art retained route station=')
        if($report.Stages.Marker.Count -ne 8){throw 'Missing station art'}
        Invoke-Suite Salvage {& "$tests/Run-SalvageTrial.ps1" @common} @('^PASS Hive live disassembly 21 rooms','^PASS maps=21 trials=21','^PASS Hive flash bag targeting 21 rooms','^PASS native log 21 detonations')
    }
    if($all -or $Profile -eq 'Unity'){
        foreach($master in $false,$true){
            Invoke-Suite "Unity-$master" {& "$tests/Run-UnityView.ps1" @common -MasterRoom:$master -OutputRoot $out -Template $Template} @('^VIEW shutdown PASS','^VIEW panel clicks PASS','^VIEW head rows PASS','^VIEW preview PASS 62 move tooltips, warehouse 14/14, dock 12/12 and pursuit 11/11','^VIEW card avoidance PASS 12 placements and dismissals','^VIEW board PASS','^VIEW zoom guards PASS','^VIEW PASS$',("^SHA256 "+$report.PluginHash))
        }
    }
    $stageName='Integrity'
    if((Get-FileHash $dll).Hash -ne $report.PluginHash -or (Get-FileHash $transport).Hash -ne $report.ExtensionHash -or (Get-FileHash "$stage/manifest.xml").Hash -ne $report.ManifestHash){throw 'Build changed during run'}
    $report.Passed=$true
} catch {
    $report.FailedStage=$stageName
    $_ | Out-String | Set-Content "$out/error.log"
    throw
} finally {
    $report|ConvertTo-Json -Depth 7|Set-Content "$out/report.json"
    Clear-TestOptions
    foreach($item in $vars){[Environment]::SetEnvironmentVariable($item.Name,$item.Value,'Process')}
}
Get-Item "$out/report.json"
