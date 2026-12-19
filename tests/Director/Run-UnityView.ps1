param(
    [Parameter(Mandatory=$true)][string]$Game,
    [string]$Native='',
    [string]$Plugin='',
    [switch]$MasterRoom,
    [string]$Template='D:\workspace\NightRunTestLab\Build',
    [string]$OutputRoot=[IO.Path]::GetTempPath()
)
# Standalone test template only. Never replace game assemblies in place.
$ErrorActionPreference='Stop'
if (!$Native) { $Native=(Resolve-Path "$PSScriptRoot/../../build/NightRun/NightRun.dll").Path }
if (!$Plugin) { $Plugin=$Native }
if ($Native -ne $Plugin) {throw 'Expected integrated DLL'}
$managed=Join-Path $Game 'Probably Stolen_Data\Managed'
$work=Join-Path ([IO.Path]::GetFullPath($OutputRoot)) ('unity-'+[guid]::NewGuid().ToString('N'))
if ((Test-Path -LiteralPath $work) -or !(Test-Path -LiteralPath "$Template\NightRunTestLab.exe") -or
    (Get-Item -LiteralPath "$Template\UnityPlayer.dll").VersionInfo.ProductVersion -notlike '2021.3.45*'){
    throw 'Expected a fresh work path and the NightRunTestLab 2021.3.45 player template'
}
if(Get-ChildItem -LiteralPath $Template -Recurse -Force -Attributes ReparsePoint){throw 'Test template contains links'}
[void][IO.Directory]::CreateDirectory($OutputRoot)
Copy-Item -LiteralPath $Template -Destination $work -Recurse
$m="$work\NightRunTestLab_Data\Managed"
Copy-Item -LiteralPath "$managed\0Harmony.dll","$managed\Unity.TextMeshPro.dll","$managed\Newtonsoft.Json.dll",$Native -Destination $m -Force
Copy-Item -LiteralPath "$PSScriptRoot\warehouse-preview.json","$PSScriptRoot\dock-preview.json","$PSScriptRoot\pursuit-preview.json" -Destination $work
$compiler=Get-ChildItem 'C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll'|Sort-Object LastWriteTime -Descending|Select-Object -First 1
$refs=@('mscorlib','netstandard','System','System.Core','UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.UIModule','UnityEngine.UI','UnityEngine.IMGUIModule','UnityEngine.ProfilerModule','UnityEngine.TextRenderingModule','UnityEngine.ImageConversionModule','NightRun','0Harmony','Unity.TextMeshPro')|ForEach-Object {"/reference:$m\$_.dll"}
dotnet $compiler.FullName /codepage:65001 /nologo /nostdlib /langversion:latest /target:library /optimize+ $refs "/out:$m\Assembly-CSharp.dll" "$PSScriptRoot\LabRunner.cs" "$PSScriptRoot\BoardLab.cs" "$PSScriptRoot\AttackLab.cs" "$PSScriptRoot\RoomLab.cs" "$PSScriptRoot\ZoomLab.cs"
if($LASTEXITCODE){throw 'Lab build failed'}
$out="$work\View-$([guid]::NewGuid().ToString('N').Substring(0,8)).log"
$body=Join-Path (Split-Path -Parent $Native) 'Textures\Items\nr_body.png'
if(!(Test-Path -LiteralPath $body)){throw 'Missing staged sprite'}
if ((Get-FileHash "$m/NightRun.dll").Hash -ne $env:NIGHTRUN_TEST_HASH){throw 'Unity DLL mismatch'}
$version=$env:NIGHTRUN_TEST_VERSION
$level=if($MasterRoom){' -masterRoom'}else{''}
$proc=Start-Process "$work\NightRunTestLab.exe" -ArgumentList ('-batchmode -force-d3d11 -logFile "' + $out + '" -rescueTexture "'+$body+'" -boardVersion '+$version+$level) -WindowStyle Hidden -PassThru
if(!$proc.WaitForExit(60000)){throw "Lab timeout $out"}
Get-Content -LiteralPath $out | Select-String -Pattern "^VIEW|Exception|^Error|^Failed|missing|^\[长夜指挥\]|^GfxDevice|^Direct3D" | ForEach-Object Line
if(!(Select-String -LiteralPath $out -Pattern '^VIEW board PASS' -Quiet)){throw "Map tests incomplete $out"}
if(!(Select-String -LiteralPath $out -Pattern '^VIEW attack 21x15 ' -Quiet)){throw "Attack test incomplete $out"}
if(!(Select-String -LiteralPath $out -Pattern '^VIEW move\+attack PASS' -Quiet)){throw "Movement test incomplete $out"}
if(!(Select-String -LiteralPath $out -Pattern '^VIEW attack guards PASS' -Quiet)){throw "Attack guard tests incomplete $out"}
if(!(Select-String -LiteralPath $out -Pattern '^VIEW runtime binding PASS' -Quiet)){throw "Runtime binding or reuse metric missing $out"}
if($version){
    foreach($marker in '^VIEW warm outline PASS','^VIEW direction PASS','^VIEW redraw 11 units'){
        if(!(Select-String -LiteralPath $out -Pattern $marker -Quiet)){throw "Missing $marker in $out"}
    }
}
if($version){
    foreach($marker in '^VIEW map PASS','^VIEW rapid entry PASS','^VIEW first player movement=','^VIEW player gauge PASS','^VIEW action strip PASS'){
        if(!(Select-String -LiteralPath $out -Pattern $marker -Quiet)){throw "Missing $marker in $out"}
    }
}
if(!(Select-String -LiteralPath $out -Pattern '^VIEW zoom PASS' -Quiet)){throw "Zoom checks incomplete $out"}
if($version){
    foreach($feature in 'outer','invalidation','placement','card','route','reach'){
        if(!(Select-String -LiteralPath $out -Pattern "^VIEW $feature PASS" -Quiet)){throw "Missing $feature check $out"}
    }
}
if($version){
    if(!(Select-String -LiteralPath $out -Pattern '^VIEW zoom guards PASS' -Quiet) -or
       !(Select-String -LiteralPath $out -Pattern '^VIEW zoom PASS 7 transitions, 0 map builds and 7 full refresh requests' -Quiet) -or
       @(Select-String -LiteralPath $out -Pattern '^VIEW static step=\d+ redrawn=0 ').Count -ne 7 -or
       (Select-String -LiteralPath $out -Pattern '^\[长夜指挥\]\[(缩放|逐帧|进房)\]' -Quiet)){
        throw "Viewport checks failed or test logging left in release $out"
    }
}
if($proc.ExitCode -ne 0 -or (Select-String -LiteralPath $out -Pattern 'Exception:|VIEW FAIL|^ERROR:' -Quiet) -or !(Select-String -LiteralPath $out -Pattern 'VIEW PASS' -Quiet)){throw "Lab failure $out"}
"PASS $out"
"SHA256 $((Get-FileHash -LiteralPath "$m\NightRun.dll").Hash)"
