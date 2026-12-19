param(
    [string]$Game = (Resolve-Path "$PSScriptRoot\..\..").Path,
    [string]$Native = '',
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
$work=Join-Path ([IO.Path]::GetTempPath()) ('hotfix-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($work)
Copy-Item -LiteralPath "$managed\0Harmony.dll","$managed\Newtonsoft.Json.dll" -Destination $work
$refs=foreach($a in (Get-ChildItem $rt -Filter '*.dll')) {try{[void][Reflection.AssemblyName]::GetAssemblyName($a.FullName); "-r:"+$a.FullName}catch{}}
[IO.File]::WriteAllText("$work\HotfixTrial.runtimeconfig.json",'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"MonoMod.DMDType":"cecil"}}}')
# Read the input once. Every test double lives in a fresh private runner directory.
$before=(Get-FileHash -LiteralPath $Native).Hash
[void][Reflection.Assembly]::LoadFrom("$managed\DseCecil.dll")
dotnet $csc -nologo -target:exe -nullable:enable "-out:$work\HotfixTrial.dll" $refs "-r:$Native" "-r:$managed/Assembly-CSharp.dll" "-r:$work\0Harmony.dll" "$PSScriptRoot\HotfixTrial.cs"
if($LASTEXITCODE){ throw 'Fixture build failed' }
& "$PSScriptRoot\New-OfflineEngine.ps1" -Managed $managed -Work $work
$cases=@(
    @('Control','','',''),
    @('Legacy','','',''),
    @('Board','NightRun.TargetBoard','Methods','DrawGo'),
    @('Machines','NightRun.Rules.Battle','Methods','ThrownBlastCells'),
    @('Plates','NightRun.Rules.PlateDrop','Fields','UnitId'),
    @('Combat','NightRun.Rules.Battle','Methods','ApplyCard'),
    @('Challenge','NightRun.ChallengeWindow','Methods','Button'),
    @('Capture','NightRun.RunSession','Methods','ShowCapture')
)
foreach($case in $cases){
    $label,$type,$kind,$member=$case
    $resolver=[DseCecil.DefaultAssemblyResolver]::new()
    $resolver.AddSearchDirectory($managed)
    $params=[DseCecil.ReaderParameters]::new()
    $params.AssemblyResolver=$resolver
    $fixture=[DseCecil.AssemblyDefinition]::ReadAssembly($Native,$params)
    try {
        if($label -notin 'Control','Legacy'){
            $matchesFound=@($fixture.MainModule.GetType($type).$kind | Where-Object Name -eq $member)
            if($matchesFound.Count -ne 1){ throw "Expected exactly one $type.$member" }
            $matchesFound[0].Name='Fixture_'+$member
        }
        $fixture.Write("$work\NightRun.dll")
    } finally { $fixture.Dispose(); $resolver.Dispose() }
    dotnet "$work\HotfixTrial.dll" "$work/NightRun.dll" $managed $label
    if($LASTEXITCODE){ throw "Hotfix fixture failed $label" }
}
if((Get-FileHash -LiteralPath $Native).Hash -ne $before){ throw 'Native assembly changed' }
