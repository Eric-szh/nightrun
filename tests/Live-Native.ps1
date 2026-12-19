#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Prepare','Launch','Watch','Verify')][string]$Action,
    [ValidatePattern('^[a-f0-9]{32}$')][string]$Session,
    [string]$Offline, [string]$Steam='D:\game', [string]$Project='D:\workspace\NightRunRatBoss'
)
$ErrorActionPreference='Stop'
$game=Join-Path $Steam 'steamapps\common\Probably Stolen'
$plugin=Join-Path $game 'Mods\NightRun'
$save=Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen'
$private=Join-Path $Project 'Backups\LiveChecks'
$store=Join-Path $private 'objects'
$player=Join-Path $save 'Player.log'
$probe=Join-Path $save 'ModData\nightrun\probe_latest.txt'
function Test-Running { [bool](Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue) }
function Get-FileDigest($path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
function Get-Slots {
    Get-ChildItem -LiteralPath $save -File -Filter 'save_*.es3' -Force |
        Where-Object Name -Match '^save_\d+([_.])'
}
function Get-SlotIds($names) {
    @($names | ForEach-Object { if ($_ -match '^save_(\d+)[_.]') { [int]$Matches[1] } }) | Sort-Object -Unique
}
function Get-Tree($dir) {
    if ((Get-Item -LiteralPath $dir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {throw "请核对链接 $dir"}
    Get-ChildItem -LiteralPath $dir -Recurse -Force | ForEach-Object {
        if ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) {throw "请核对链接 $($_.FullName)"}
        if (!$_.PSIsContainer) {$_}
    }
}
function Save-Object($file,$group,$root) {
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) {throw "请核对链接 $($file.Name)"}
    $hash=Get-FileDigest $file.FullName
    $object=Join-Path $store $hash
    if (!(Test-Path -LiteralPath $object)) { [IO.File]::Copy($file.FullName,$object,$false) }
    if ((Get-FileDigest $object) -ne $hash) {throw "备份校验失败 $object"}
    $relative=[IO.Path]::GetRelativePath($root,$file.FullName)
    [pscustomobject]@{Group=$group; Path=$relative; Hash=$hash}
}
function Get-Target {
    $mod=([xml](Get-Content -Raw -LiteralPath "$plugin\manifest.xml")).DocumentElement
    if ($mod.ID -cne 'nightrun') { throw '模组 ID 不一致' }
    $dll=Join-Path $plugin 'NightRun.dll'
    $version=$mod.ModVersion
    if ($mod.Capabilities.Capability -or $mod.Assemblies.Assembly -ne 'NightRun.dll') {throw 'Expected offline main build'}
    [pscustomobject]@{
        Version=$version; PluginHash=Get-FileDigest $dll
        ManifestHash=Get-FileDigest "$plugin\manifest.xml"
    }
}
function Test-SameTarget($a,$b) {
    foreach ($prop in 'Version','PluginHash','ManifestHash') {
        if (!$a.$prop -or $a.$prop -ne $b.$prop) {return $false}
    }
    return $true
}
function Get-Marker($path) {
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        return @{Length=(Get-Item -LiteralPath $path).Length; Hash=Get-FileDigest $path}
    }
}
function Read-Delta($path,$marker,$since) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) {return ''}
    if ((Get-Item -LiteralPath $path).LastWriteTimeUtc -lt $since) {return ''}
    $stream=[IO.File]::Open($path,'Open','Read',([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
    try {
        $bytes=[byte[]]::new($stream.Length)
        $n=$stream.ReadAtLeast($bytes,$bytes.Length,$false)
        $offset=0
        if ($marker -and $marker.Length -le $n) {
            $sha=[Security.Cryptography.SHA256]::Create()
            try { $prefix=[Convert]::ToHexString($sha.ComputeHash($bytes,0,$marker.Length)) } finally { $sha.Dispose() }
            if ($prefix -eq $marker.Hash) { $offset=$marker.Length }
        }
        return [Text.Encoding]::UTF8.GetString($bytes,$offset,$n-$offset)
    } finally { $stream.Dispose() }
}
function Get-Audit($log,$id) {
    $pat='(?m)^\[ModLoader\]\s+audit:\s+'+[regex]::Escape($id)+' v([\d.]+) source=(\S+) workshop=(\d+)[^\r\n]*? running=(True|False)\b'
    $lines=[regex]::Matches($log,$pat)
    if ($lines.Count -eq 1) {
        $g=$lines[0].Groups
        return [pscustomobject]@{Version=$g[1].Value; Source=$g[2].Value; Workshop=$g[3].Value; Running=$g[4].Value -eq 'True'}
    }
}
if ($Action -in 'Prepare','Launch') {
    if ($Session) {throw '新测试自动分配编号，请勿复用旧编号'}
    if (Test-Running) {throw '游戏已在运行，不能为已打开的游戏补记启动前基线。'}
    $target=Get-Target
    if ($Offline) {
        $test=Get-Content -Raw -LiteralPath $Offline | ConvertFrom-Json
        if ($test.Profile -ne "Full" -or $test.Passed -ne $true -or !(Test-SameTarget $test $target)) {throw '离线报告未通过或与当前安装不匹配'}
    }
    if ($Action -eq 'Launch' -and (!(Test-Path -LiteralPath "$Steam\steam.exe") -or !(Test-Path -LiteralPath "$game\Probably Stolen.exe"))) {
        throw '请核对 Steam 目录与游戏路径'
    }
    $slots=@(Get-Slots)
    if (!$slots.Count) {throw '没有识别到存档，先检查存档路径'}
    $Session=[guid]::NewGuid().ToString('N')
    $run=Join-Path $private $Session
    [void][IO.Directory]::CreateDirectory($run)
    [void][IO.Directory]::CreateDirectory($store)
    $files=@(
        foreach ($file in $slots) { Save-Object $file 'Slot' $save }
        foreach ($name in 'saves_index.es3','SaveFile.es3') {
            if (Test-Path -LiteralPath "$save\$name") { Save-Object (Get-Item -LiteralPath "$save\$name") 'Global' $save }
        }
        if (Test-Path -LiteralPath "$save\ModData") {
            foreach ($file in Get-Tree "$save\ModData") { Save-Object $file 'Data' $save }
        }
        foreach ($file in Get-Tree $plugin) { Save-Object $file 'Plugin' $plugin }
    )
    $base=[ordered]@{
        Session=$Session; Save=$save; Plugin=$plugin; Target=$target; Files=$files
        Player=Get-Marker $player; Probe=Get-Marker $probe; StartedUtc=[DateTime]::UtcNow
    }
    if ((Test-Running) -or !(Test-SameTarget (Get-Target) $target)) {throw '备份期间游戏启动或模组变动，请重新准备'}
    $base | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$run\baseline.json" -Encoding utf8
    if ($Action -eq 'Launch') {
        Start-Process -FilePath "$Steam\steam.exe" -ArgumentList '-applaunch','4348910' -WindowStyle Hidden
    }
    return [pscustomobject]@{
        Session=$Session; Target=$target; SlotFiles=$slots.Count; BackedUp=$files.Count
        SteamRequested=($Action -eq 'Launch'); Directory=$run
    }
}
if (!$Session -or $Offline) {throw 'Watch 和 Verify 需要 -Session，不能另传 -Offline'}
$run=Join-Path $private $Session
$base=Get-Content -Raw -LiteralPath "$run\baseline.json" | ConvertFrom-Json
if ($base.Session -ne $Session -or $base.Save -ne $save -or $base.Plugin -ne $plugin) {throw '测试目录或编号不匹配'}
if ($Action -eq 'Verify' -and (Test-Running)) {throw '请在游戏正常退出后再核验。游戏内查看用 Watch。'}
$current=Get-Target
$log=Read-Delta $player $base.Player $base.StartedUtc
$trace=Read-Delta $probe $base.Probe $base.StartedUtc
$audit=Get-Audit $log 'local.nightrun_rat_director'
$dep=Get-Audit $log 'nightrun'
$online=Get-Audit $log 'nightrun.director_online'
$original=@($base.Files | Where-Object Group -eq 'Slot')
$existing=@(Get-SlotIds $original.Path)
$slots=@(Get-Slots)
$newIds=@(Get-SlotIds $slots.Name | Where-Object {$_ -notin $existing -and "save_$_.es3" -in $slots.Name})
# The save UI can remove its copy suffix after sleeping. Match date, credits
# and the exact write time before choosing it, then confirm the ID via probe.
# LoadCheck adds a full-width parenthesis pair around the history filename.
# Preserve only the slot and day in reports. Count unclassified loads as unsafe.
$loadLines=[regex]::Matches($trace,'\[读档\] 读完：存档位 [^\r\n]*')
$loads=@(foreach($line in $loadLines) {
    if ($line.Value -match '^\[读档\] 读完：存档位 (\d+)(?:（[^）\r\n]+）)?，第 (\d+) 天(?:，|$)') {
        [pscustomobject]@{Slot=[int]$Matches[1];Day=[int]$Matches[2]}
    }
})
$unidentified=$loadLines.Count-$loads.Count
$events=@($trace -split '\r?\n' | Where-Object {
    $_ -match '\[目标板\].*改造体据点|出发去 改造体据点|截住：|进过道房 hive-road-|过道房收场|现在站在 #|\[箱子\]|\[房间\]'
})
$answer=[ordered]@{
    Session=$Session; Action=$Action; Running=Test-Running; TargetUnchanged=(Test-SameTarget $current $base.Target)
    Legacy=$audit; Online=$online; NightRun=$dep; LoadMatches=[bool](!$audit.Running -and !$online.Running -and
        $dep.Running -and $dep.Source -eq 'Local' -and $dep.Version -eq $base.Target.Version)
    LoadedCopies=@($loads | Where-Object Slot -In $newIds)
    OtherLoads=@($loads | Where-Object Slot -NotIn $newIds).Count + $unidentified
    OtherSlots=@($loads | Where-Object Slot -NotIn $newIds); UnidentifiedLoads=$unidentified
    NewSlots=$newIds; AlertChanges=([regex]::Matches($trace,'\[目标板\]\s*改造体据点 的戒备 \d+ → \d+')).Count
    CorridorEntries=([regex]::Matches($trace,'进过道房 hive-road-')).Count
    CorridorPassed=([regex]::Matches($trace,'过道房收场：passed')).Count
    ExceptionsToReview=([regex]::Matches($log,'(?im)^[^\r\n]*(?:\w+Exception\b|MissingMethod|TypeLoadException)')).Count
    RecentEvents=@($events | Select-Object -Last 12 | ForEach-Object {$_.Substring(0,[math]::Min(180,$_.Length))})
}
if ($Action -eq 'Watch') {
    $answer.CopyWriteTimes=@(foreach($slot in $newIds) {
        $stamp=(Get-Item -LiteralPath "$save\save_$slot.es3").LastWriteTime
        [pscustomobject]@{Slot=$slot;LocalTime=$stamp.ToString('dd/MM/yyyy - HH:mm:ss')}
    })
}
if ($Action -eq 'Verify') {
    $changed=@(foreach ($row in $original) {
        $p=Join-Path $save $row.Path
        if (!(Test-Path -LiteralPath $p) -or (Get-FileDigest $p) -ne $row.Hash) { $row.Path }
    })
    $added=@($slots | Where-Object { $_.Name -notin $original.Path -and $_.Name -match '^save_(\d+)[_.]' -and [int]$Matches[1] -in $existing } | ForEach-Object Name)
    $globals=@(foreach ($row in $base.Files | Where-Object Group -eq 'Global') {
        $p=Join-Path $save $row.Path
        if (!(Test-Path -LiteralPath $p) -or (Get-FileDigest $p) -ne $row.Hash) { $row.Path }
    })
    $install=@($base.Files | Where-Object Group -eq 'Plugin')
    $actual=@(Get-Tree $plugin)
    $drift=@(foreach ($row in $install) {
        $p=Join-Path $plugin $row.Path
        if (!(Test-Path -LiteralPath $p) -or (Get-FileDigest $p) -ne $row.Hash) { $row.Path }
    })
    $answer.InstallUnchanged=(!$drift.Count -and $actual.Count -eq $install.Count)
    $answer.OriginalFiles=$original.Count
    $answer.ChangedOrMissing=$changed
    $answer.AddedToOldSlots=$added
    $answer.OriginalSlotsIntact=(!$changed.Count -and !$added.Count)
    $answer.ChangedGlobals=$globals
    $answer | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$run\verify.json" -Encoding utf8
}
[pscustomobject]$answer
