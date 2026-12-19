param([Parameter(Mandatory)][string]$Game,[Parameter(Mandatory)][string]$Folder,[switch]$Online)
$ErrorActionPreference='Stop'
$m=Join-Path $Game 'Probably Stolen_Data/Managed'
$meta=([xml](Get-Content "$Folder/manifest.xml" -Raw)).DocumentElement
$id=if($Online){'nightrun.director_online'}else{'nightrun'}
$name=if($Online){'NightRun.DirectorOnline.dll'}else{'NightRun.dll'}
if($meta.ID -cne $id -or $meta.Assemblies.Assembly -cne $name -or @(Get-ChildItem $Folder -Recurse -Filter *.dll).Count -ne 1){throw "Invalid mod layout $id"}
if($Online -and $meta.Prerequisites.Mod -cne 'nightrun' -or !$Online -and $meta.Prerequisites.Mod){throw 'Bad prerequisite'}
$plugin=Join-Path $Folder $name
$references=[string[]]@(Get-ChildItem -LiteralPath $m -Filter '*.dll' -File|ForEach-Object BaseName)
if($Online){$references=[string[]]($references + 'NightRun')}
foreach($asm in 'DseCecil','UnityEngine.CoreModule','0Harmony','Assembly-CSharp'){[void][Reflection.Assembly]::LoadFrom("$m/$asm.dll")}
$def=[DseCecil.AssemblyDefinition]::ReadAssembly($plugin)
try{
    if(@($def.MainModule.GetTypes()|Where-Object {$_.Interfaces.InterfaceType.FullName -contains 'IMod'}).Count -ne 1){throw 'Expected single IMod'}
    if(!$Online -and ($def.MainModule.AssemblyReferences.Name -match 'WebRequest|DirectorOnline|NightRunRatDirector|System.Net' -or $def.MainModule.GetTypeReferences().FullName -match '^System\.Net\.|UnityEngine\.Networking')){throw 'Network or extension dependency in host'}
}finally{$def.Dispose()}
$result=[ModScanner]::Scan([string[]]@($plugin),$references,$Folder,$true)
$expected=if($Online){'network'}else{''}
$report=[pscustomobject]@{Mod=$id;SHA256=(Get-FileHash $plugin).Hash;Methods=$result.MethodsScanned;Refused=$result.Refused;HardFlags=@($result.HardFlags|ForEach-Object ToString);Pending=$result.Pending.Count;Capabilities=@($result.Capabilities);Error=$result.Error}
$report
if($result.Refused -or $result.Error -or $result.HardFlags.Count -or $result.Pending.Count -or !$result.MethodsScanned -or ($result.Capabilities -join ',') -cne $expected -or ($meta.Capabilities.Capability -join ',') -cne $expected){throw "Mod scan failed $id"}
