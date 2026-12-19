#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$plugin=Join-Path $Folder 'NightRun.dll'
$metadata=([xml](Get-Content -Raw -LiteralPath "$Folder\manifest.xml")).DocumentElement
$cecil=[Reflection.Assembly]::LoadFrom("$Game\Probably Stolen_Data\Managed\DseCecil.dll")
$def=$cecil.GetType('DseCecil.AssemblyDefinition',$true)
$asm=$def::ReadAssembly($plugin)
$removed='BattleClock','ViewSections','ZoomTiming','PaintTiming','BeatTiming','DirectorLimit','TrialScreen','TrialDesktop','TrialFullHeight','ShowBagInTrial','TrialBagButton','TrialGearWatch','TrialGearPlace','ExpeditionEntry','ExpeditionKit','ExpeditionRequest','ExpeditionBoard','ExpeditionArrival'
$dead='TrialShortcut','LaunchTrial','DrawTrial','ReturnFromTrial','DrawExpedition','FieldUpdate','CacheFieldText','DrawField','TrialMedicine'
$pattern='Ctrl\s*\+\s*F\d|\bF[5-9]\b|正式探索配装|开始试战|鼠标移到门上查看权限|REC 战斗|[0-9]\/20 s|-- FPS|Frames-[0-7]?\.log|逐帧写入|慢帧检测|试战准备|试战退出'
try{
    if($metadata.ID -cne 'nightrun' -or !$metadata.ModVersion -or $metadata.Description -match $pattern){throw 'Unexpected player manifest'}
    $module=$asm.MainModule
    foreach($type in $removed){if($module.GetType("NightRunRatDirector.$type")){throw "Found $type"}}
    $director=$module.GetType('NightRunRatDirector.Director')
    foreach($method in $dead){if($method -in $director.Methods.Name){throw "Found $method"}}
    foreach($method in 'OpenAiSettings','RescueBanner','DrawBattleNotice','DrawChallengeOption','CoreUse'){if($method -notin $director.Methods.Name){throw "Missing $method"}}
    $keys=0;$count=0
    foreach($type in $module.GetTypes()){
        if (!$type.FullName.StartsWith('NightRunRatDirector.')) {continue}
        foreach($m in $type.Methods){
            if(!$m.HasBody){continue}
            $count++
            foreach($op in $m.Body.Instructions){
                $code=$op.OpCode.Name
                if($code -eq 'ldstr' -and $op.Operand -match $pattern){throw "Obsolete label in $m"}
                if($code -eq 'stsfld' -and $op.Operand.FullName -like '*NightRunRatDirector.Practice::Current' -and $op.Previous.OpCode.Name -ne 'ldnull'){throw "Trial dispatch in $m"}
                if($code -notin 'call','callvirt'){continue}
                $ref=$op.Operand
                if($ref.DeclaringType.Name -eq 'KeyBindHelper' -or ($ref.DeclaringType.FullName -eq 'UnityEngine.Input' -and $ref.Name -match '^Get(Key|Button)')){
                    if($ref.Name -ne 'GetKeyDown' -or $op.Previous.Operand -ne 27 -or $type.Name -ne 'StripTrial' -or $m.Name -ne 'Tick'){throw "Unexpected keyboard binding $m $ref"}
                    $keys++
                }
            }
        }
    }
    function Get-UiValues($type,$name){
        $method=$type.Methods | Where-Object Name -eq $name
        $method.Body.Instructions|Where-Object {$_.OpCode.Name -eq 'ldc.r4'}|ForEach-Object Operand
    }
    $reward=@(Get-UiValues $director 'DrawRewardPreview')
    $buttons=@(Get-UiValues $director 'DrawChallengeOption')
    $header=@(Get-UiValues $module.GetType('NightRunRatDirector.HiveChallenge') 'Header')
    if($reward.Count -ne 4 -or $buttons.Count -ne 8 -or $header.Count -ne 12){throw 'Header layout changed, check measurements'}
    if($reward[0]+$reward[2] -ge $buttons[0] -or $buttons[0]+$buttons[2] -ge $buttons[4] -or $buttons[4]+$buttons[6] -gt 1162){throw 'AI settings overlap'}
    if($header[6]+$header[9] -ge $header[2] -or $header[2]+$header[3] -ge $header[4] -or $header[4]+$header[5] -ge $header[0] -or $header[0]+$header[1] -gt 1162){throw 'Hive settings overlap'}
    [pscustomobject]@{Version=$metadata.ModVersion;SHA256=(Get-FileHash -LiteralPath $plugin).Hash;MethodBodies=$count;RemovedTypes=$removed.Count;RemovedMethods=$dead.Count;EscapeChecks=$keys;UnexpectedKeyBindings=0;ObsoleteLabels=0;HeaderSpacingPassed=$true}
}finally{$asm.Dispose()}