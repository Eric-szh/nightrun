param(
    [Parameter(Mandatory=$true)][string]$Game,
    [string]$Native = '',
    [string]$CollectorRoot="-",
    [string]$Plugin = ''
)
# Run under PowerShell 7 with a .NET SDK and .NET 8 desktop runtime installed.
$ErrorActionPreference='Stop'
if (!$Native) { $Native=(Resolve-Path "$PSScriptRoot/../../build/NightRun/NightRun.dll").Path }
if (!$Plugin) { $Plugin=$Native }
if ($Native -ne $Plugin) {throw 'Expected integrated DLL'}
$managed=Join-Path $Game 'Probably Stolen_Data\Managed'
$runtime=dotnet --list-runtimes | Where-Object {$_ -match '^Microsoft.NETCore.App 8\.0\.\d+ \['} | Select-Object -Last 1
if ($runtime -notmatch '^Microsoft.NETCore.App (8\.0\.\d+) \[(.*)\]') { throw 'Install the .NET 8 runtime.' }
$rt=Join-Path $Matches[2] $Matches[1]
$compiler=dotnet --list-sdks |Select-Object -Last 1
if ($compiler -notmatch '^(\S+) \[(.*)\]') { throw 'Install the .NET SDK.' }
$csc=Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$work=Join-Path ([IO.Path]::GetTempPath()) ('ledger-verify-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($work)
Copy-Item -LiteralPath $Native,"$managed\0Harmony.dll","$managed\Newtonsoft.Json.dll" -Destination $work
$refs=foreach($a in (Get-ChildItem $rt -Filter '*.dll')) {try{[void][Reflection.AssemblyName]::GetAssemblyName($a.FullName); "-r:"+$a.FullName}catch{}}
[IO.File]::WriteAllText("$work\HoverTrial.runtimeconfig.json",'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"MonoMod.DMDType":"cecil"}}}')
$suite=@("$PSScriptRoot\HoverTrial.cs","$PSScriptRoot\HiveTestVersion.cs")
dotnet $csc -nologo -debug:portable -target:exe -nullable:enable "-out:$work\HoverTrial.dll" $refs "-r:$work\NightRun.dll" "-r:$work\0Harmony.dll" "-r:$work\Newtonsoft.Json.dll" "-r:$managed\Assembly-CSharp.dll" "-r:$managed\UnityEngine.CoreModule.dll" $suite
if($LASTEXITCODE){ throw 'Test build failed' }
& "$PSScriptRoot\New-OfflineEngine.ps1" -Managed $managed -Work $work
dotnet "$work\HoverTrial.dll" "$work/NightRun.dll" $managed $CollectorRoot
if($LASTEXITCODE){ throw 'Hover test failed' }


