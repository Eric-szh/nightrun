# Offline tests only. CoreCLR cannot JIT a call to Unity's native component getter.
# Create a private test double in the runner's temporary directory, never in Managed.
# Make calls throw so any unexpected use of live Unity components fails the suite.
param([Parameter(Mandatory)][string]$Managed,[Parameter(Mandatory)][string]$Work,[switch]$TooltipCanvas)
$ErrorActionPreference='Stop'
$file=Join-Path $Work 'UnityEngine.CoreModule.dll'
if((Test-Path -LiteralPath $file) -or [IO.Path]::GetFullPath($Work) -eq [IO.Path]::GetFullPath($Managed)){throw "Expected a fresh runner directory"}
[void][Reflection.Assembly]::LoadFrom("$Managed\DseCecil.dll")
$engine=[DseCecil.AssemblyDefinition]::ReadAssembly("$Managed\UnityEngine.CoreModule.dll")
try{
    # Harmony needs a JIT-able original body before it can intercept CreateDisplay.
    # Real texture I/O remains unavailable, just like Component.gameObject.
    $bindings=@($engine.MainModule.GetType('UnityEngine.Component').Methods|Where-Object Name -eq 'get_gameObject')
    $bindings+=@($engine.MainModule.GetType('UnityEngine.Texture').Methods|Where-Object Name -in @('set_wrapMode','set_filterMode','set_mipMapBias'))
    if($bindings.Count -ne 4){throw 'Missing offline Unity bindings'}
    # UnitBox and Build are patched for gauges and zoom. The CLR needs bodies even
    # when the offline simulation never enters the native render loop.
    $bindings+=@($engine.MainModule.GetType('UnityEngine.Transform').Methods|Where-Object {
        $_.IsInternalCall -and $_.Name -in 'SetParent','SetAsFirstSibling','SetAsLastSibling','get_childCount','GetChild'
    })
    $bindings+=@($engine.MainModule.GetType('UnityEngine.GameObject').Methods|Where-Object {
        $_.IsInternalCall -and $_.Name -in 'get_activeSelf','SetActive','get_transform'
    })
    foreach($binding in $bindings){
        if(!$binding.IsInternalCall){throw 'Unexpected Unity engine binding'}
        $binding.IsInternalCall=$false
        $binding.Body=[DseCecil.Cil.MethodBody]::new($binding)
        $il=$binding.Body.GetILProcessor()
        $il.Emit([DseCecil.Cil.OpCodes]::Ldnull)
        $il.Emit([DseCecil.Cil.OpCodes]::Throw)
    }
    if($TooltipCanvas){
        # NightRun 0.3.5.1 ProbeLog.Try reads a native clock on a headless CLR.
        foreach($getter in ($engine.MainModule.GetType('UnityEngine.Time').Methods|Where-Object Name -in @('get_realtimeSinceStartup','get_unscaledTime'))){
            $getter.IsInternalCall=$false
            $getter.Body=[DseCecil.Cil.MethodBody]::new($getter)
            $il=$getter.Body.GetILProcessor()
            $il.Emit([DseCecil.Cil.OpCodes]::Ldc_R4,[single]1)
            $il.Emit([DseCecil.Cil.OpCodes]::Ret)
        }
    }
    $engine.Write($file)
}finally{$engine.Dispose()}
if($TooltipCanvas){
    # RichTextBuilder.Add reads the canvas scale to decide whether to keep bold.
    # Stub just this Unity native call in the private runner, leaving the game
    # builder, module stat formatting and RichText output untouched.
    $uiFile=Join-Path $Work 'UnityEngine.UIModule.dll'
    if(Test-Path -LiteralPath $uiFile){throw 'Expected a fresh UI runner directory'}
    $ui=[DseCecil.AssemblyDefinition]::ReadAssembly("$Managed\UnityEngine.UIModule.dll")
    try {
        $getter=$ui.MainModule.GetType('UnityEngine.Canvas').Methods|Where-Object Name -eq 'get_scaleFactor'
        if(!$getter.IsInternalCall){throw 'Unexpected Canvas getter'}
        $getter.IsInternalCall=$false
        $getter.Body=[DseCecil.Cil.MethodBody]::new($getter)
        $il=$getter.Body.GetILProcessor()
        $il.Emit([DseCecil.Cil.OpCodes]::Ldc_R4,[single]2)
        $il.Emit([DseCecil.Cil.OpCodes]::Ret)
        $ui.Write($uiFile)
    } finally {$ui.Dispose()}
}
# Only the offline CoreCLR needs managed bodies to JIT WatchRoomTools.
$path=Join-Path $Work 'UnityEngine.InputLegacyModule.dll'
if(Test-Path -LiteralPath $path){throw 'Expected fresh input module'}
$inputModule=[DseCecil.AssemblyDefinition]::ReadAssembly("$Managed\UnityEngine.InputLegacyModule.dll")
try{
    $binding=$inputModule.MainModule.GetType('UnityEngine.Input').Methods | Where-Object Name -eq GetMouseButton
    if(!$binding.IsInternalCall){throw 'Unexpected Input binding'}
    $binding.IsInternalCall=$false
    $binding.Body=[DseCecil.Cil.MethodBody]::new($binding)
    $il=$binding.Body.GetILProcessor()
    $il.Emit([DseCecil.Cil.OpCodes]::Ldnull)
    $il.Emit([DseCecil.Cil.OpCodes]::Throw)
    $inputModule.Write($path)
}finally{$inputModule.Dispose()}
