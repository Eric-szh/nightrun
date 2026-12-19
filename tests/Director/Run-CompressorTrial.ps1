param(
    [Parameter(Mandatory=$true)][string]$Game,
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
$work=Join-Path ([IO.Path]::GetTempPath()) ('ledger-verify-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($work)
Copy-Item -LiteralPath $Native,"$managed\0Harmony.dll","$managed\Newtonsoft.Json.dll" -Destination $work
# Only the temporary test assembly omits Unity rendering and teardown.
[void][Reflection.Assembly]::LoadFrom("$managed\Unity.Burst.Cecil.dll")
$resolver=[Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($managed)
$reader=[Mono.Cecil.ReaderParameters]::new()
$reader.AssemblyResolver=$resolver
$ref=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$managed\Assembly-CSharp.dll",$reader)
try{
    $destroy=$ref.MainModule.GetType('GameItemElement').Methods|Where-Object Name -eq 'Destroy'
    $destroy.Body=[Mono.Cecil.Cil.MethodBody]::new($destroy)
    $destroy.Body.GetILProcessor().Emit([Mono.Cecil.Cil.OpCodes]::Ret)
    foreach($methodName in 'Validate','Expel'){
        $m=$ref.MainModule.GetType('GameGridInventory').Methods | Where-Object Name -eq $methodName
        $m.Body=[Mono.Cecil.Cil.MethodBody]::new($m)
        $il=$m.Body.GetILProcessor()
        if($methodName -eq 'Expel'){$il.Emit([Mono.Cecil.Cil.OpCodes]::Ldc_I4_0)}
        $il.Emit([Mono.Cecil.Cil.OpCodes]::Ret)
    }
    # Supply a screen hit and suppress rendering only in this temporary game
    # assembly. Keep the native press/release logic and OnSelect callback.
    $handler=$ref.MainModule.GetType('SelectableElementHandler')
    $hit=[Mono.Cecil.FieldDefinition]::new('testHit',([Mono.Cecil.FieldAttributes]::Public -bor [Mono.Cecil.FieldAttributes]::Static),$ref.MainModule.GetType('SelectableElement'))
    $handler.Fields.Add($hit)
    # Unity's native clock cannot be JITted in CoreCLR, even on an unused
    # hold branch. The trash button is a normal click, not a timed hold.
    foreach($method in ($handler.Methods|Where-Object Name -in 'UpdateHold','BeginHoldIfNeeded','IsHoldComplete')){
        foreach($ins in $method.Body.Instructions|Where-Object {$_.Operand.Name -eq 'get_unscaledTime'}){
            $ins.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldc_R4
            $ins.Operand=[single]0
        }
    }
    foreach($method in ($handler.Methods|Where-Object Name -in 'OnEventUpdate','OnEventPress')){
        $code=$method.Body.Instructions
        if($code[0].Operand.Name -ne 'get_mousePosition' -or $code[3].Operand.Name -ne 'RaycastElement'){throw 'Unexpected button hit test'}
        $code[0].OpCode=[Mono.Cecil.Cil.OpCodes]::Ldsfld
        $code[0].Operand=$hit
        foreach($i in 1..3){$code[$i].OpCode=[Mono.Cecil.Cil.OpCodes]::Nop;$code[$i].Operand=$null}
        $hover=$code|Where-Object {$_.Operand.Name -eq 'hoveringStoreUI'}
        if(!$hover -or $hover.Previous.Operand.Name -ne 'get_Instance'){throw 'Unexpected store UI test'}
        $hover.Previous.OpCode=[Mono.Cecil.Cil.OpCodes]::Nop
        $hover.Previous.Operand=$null
        $hover.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldc_I4_0
        $hover.Operand=$null
    }
    $button=$ref.MainModule.GetType('MachineryButton')
    foreach($method in ($button.Methods|Where-Object Name -in 'OnDefocus','OnHover','OnPress','OnReset','OnEnable','OnDisable','SetText')){
        $method.Body=[Mono.Cecil.Cil.MethodBody]::new($method)
        $il=$method.Body.GetILProcessor()
        if($method.Name -eq 'SetText'){
            $il.Emit([Mono.Cecil.Cil.OpCodes]::Ldarg_0)
            $il.Emit([Mono.Cecil.Cil.OpCodes]::Ldarg_1)
            $il.Emit([Mono.Cecil.Cil.OpCodes]::Call,($button.Methods|Where-Object Name -eq 'set_text'))
            $il.Emit([Mono.Cecil.Cil.OpCodes]::Ldarg_0)
        }
        $il.Emit([Mono.Cecil.Cil.OpCodes]::Ret)
    }
    # Feed two possible raycast results to native EndGroupDrag in the temporary
    # copy. Keep the selection, removal checks, destination search and commit.
    $multi=$ref.MainModule.GetType('ItemMultiSelectHandler')
    # Preserve FinalizeBand's selection and source tracking, skip visual highlights and tutorial.
    $band=($multi.Methods|Where-Object Name -eq 'FinalizeBand').Body.Instructions
    $highlight=$band|Where-Object {$_.Operand.Name -eq 'RefreshSelectionHighlight'}
    if($highlight.Previous.OpCode.Name -ne 'ldarg.0'){throw 'Unexpected selection highlight'}
    foreach($op in $band|Where-Object {$_.Offset -ge $highlight.Previous.Offset -and $_.OpCode.Name -ne 'ret'}){
        $op.OpCode=[Mono.Cecil.Cil.OpCodes]::Nop
        $op.Operand=$null
    }
    $end=($multi.Methods|Where-Object Name -eq 'EndGroupDrag').Body.Instructions
    $mouse=$end|Where-Object {$_.Operand.Name -eq 'get_mousePosition'}
    if($mouse.Next.OpCode.Name -ne 'stloc.1'){throw 'Unexpected drag position'}
    $mouse.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldloc_1
    $mouse.Operand=$null
    foreach($pair in @(@('RaycastElement','testItem','GameItem'),@('RaycastFindParentElement','testInventory','GameInventory'))){
        $op=$end|Where-Object {$_.Operand.Name -eq $pair[0]}
        if($op.Previous.Previous.Previous.OpCode.Name -ne 'ldloc.1'){throw 'Unexpected group raycast'}
        $field=[Mono.Cecil.FieldDefinition]::new($pair[1],([Mono.Cecil.FieldAttributes]::Public -bor [Mono.Cecil.FieldAttributes]::Static),$ref.MainModule.GetType($pair[2]))
        $multi.Fields.Add($field)
        $op.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldsfld
        $op.Operand=$field
        foreach($i in 1..3){$op=$op.Previous;$op.OpCode=[Mono.Cecil.Cil.OpCodes]::Nop;$op.Operand=$null}
    }
    # Skip the window refresh and sound after dropping, preserving ClearSelection and state reset.
    $refresh=($end|Where-Object {$_.Operand.Name -eq 'ClearDropTarget'}).Next
    $clear=($end|Where-Object {$_.Operand.Name -eq 'ClearSelection'}).Previous
    $audio=($end|Where-Object {$_.Operand.Name -eq 'state' -and $_.OpCode.Name -eq 'stfld'}).Next
    if($refresh.Next.Operand.Name -ne 'targetInventory' -or $clear.OpCode.Name -ne 'ldarg.0' -or $audio.Operand.DeclaringType.Name -ne 'AudioManager'){throw 'Unexpected group drag cleanup'}
    foreach($op in $end|Where-Object {($_.Offset -ge $refresh.Offset -and $_.Offset -lt $clear.Offset) -or ($_.Offset -ge $audio.Offset -and $_.OpCode.Name -ne 'ret')}){
        $op.OpCode=[Mono.Cecil.Cil.OpCodes]::Nop
        $op.Operand=$null
    }
    foreach($method in ($multi.Methods|Where-Object Name -in 'RestoreGhosts','HideBand','ClearDropTarget','ClearSelectionHighlightNodes','IsPreciseModifierHeld')){
        $method.Body=[Mono.Cecil.Cil.MethodBody]::new($method)
        $il=$method.Body.GetILProcessor()
        if($method.Name -eq 'IsPreciseModifierHeld'){$il.Emit([Mono.Cecil.Cil.OpCodes]::Ldc_I4_0)}
        $il.Emit([Mono.Cecil.Cil.OpCodes]::Ret)
    }
    $element=$ref.MainModule.GetType('GameItemElement')
    $alive=$element.Methods|Where-Object Name -eq 'IsDestroyed'
    $alive.Body=[Mono.Cecil.Cil.MethodBody]::new($alive)
    $il=$alive.Body.GetILProcessor()
    $il.Emit([Mono.Cecil.Cil.OpCodes]::Ldarg_0)
    $il.Emit([Mono.Cecil.Cil.OpCodes]::Ldfld,($element.Fields|Where-Object Name -eq 'destroyed'))
    $il.Emit([Mono.Cecil.Cil.OpCodes]::Ret)
    $ref.Write("$work\Assembly-CSharp.dll")
}finally{$ref.Dispose()}
$refs=foreach($a in (Get-ChildItem $rt -Filter '*.dll')) {try{[void][Reflection.AssemblyName]::GetAssemblyName($a.FullName); "-r:"+$a.FullName}catch{}}
[IO.File]::WriteAllText("$work\CompressorTrial.runtimeconfig.json",'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"MonoMod.DMDType":"cecil"}}}')
$suite="$PSScriptRoot\CompressorTrial.cs"
dotnet $csc -nologo -debug:portable -target:exe -nullable:enable "-out:$work\CompressorTrial.dll" $refs "-r:$work\NightRun.dll" "-r:$work\0Harmony.dll" "-r:$work\Newtonsoft.Json.dll" "-r:$managed\Assembly-CSharp.dll" "-r:$managed\UnityEngine.CoreModule.dll" $suite
if($LASTEXITCODE){ throw 'Test build failed' }
dotnet "$work\CompressorTrial.dll" "$work/NightRun.dll" $managed
if($LASTEXITCODE){ throw 'Compressor trial failed' }





