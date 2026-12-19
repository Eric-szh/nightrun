using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using HarmonyLib;
using NightRun.Rules;

// Only the engine drawing and input lock are stand-ins. Exercise native OnCellHover,
// Harmony field refs, the real ModReflect binding and the shipped LateUpdate.
AssemblyLoadContext.Default.Resolving += (_, n) => {
    var p = Path.Combine(args[1], n.Name+".dll");
    return File.Exists(p) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(p) : null;
};
Run(args[0],args[2]);
static void Run(string path, string managed)
{
    const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    var mod=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path));
    Type T(string name)=>mod.GetType("NightRunRatDirector."+name,true)!;
    void Need(bool condition,string label){if(!condition)throw new Exception(label+" paints="+Paint.Count);}
    var mods=(List<LoadedMod>)typeof(ModLoader).GetField("mods",S)!.GetValue(null)!;
    var flush=typeof(Battle).Assembly.GetType("NightRun.BattleView",true)!.GetMethod("FlushHover",S)?.CreateDelegate<Action>();
    string version;
    if(typeof(Battle).Assembly.GetType("NightRun.RunSession",true)!.GetMethod("OpenPack",S)!=null){
        HiveTestVersion.Configure(mod);
        version=HiveTestVersion.Current;
    }else {
        version=flush!=null?"0.3.4.1":typeof(Battle).GetProperty("OrderedDoor")!=null?"0.3.4":"0.3.3.1";
    }
    mods.Add(new LoadedMod{Assembly=typeof(Battle).Assembly,IsEnabled=true,Manifest=new ModManifest{ID="nightrun",ModVersion=version}});

    var v=typeof(Battle).Assembly.GetType("NightRun.BattleView",true)!;
    var b=(Battle)RuntimeHelpers.GetUninitializedObject(typeof(Battle));
    var engine=new Harmony("test.offline.paint");
    void Replace(string name,string handler)=>engine.Patch(v.GetMethod(name,S)!,transpiler:new HarmonyMethod(typeof(Paint).GetMethod(handler)!));
    Replace("Refresh","Draw");
    Replace("get_RealInputBlocked","Input");
    var x=v.GetField("_hoverX",S)!;var y=v.GetField("_hoverY",S)!;
    v.GetField("_b",S)!.SetValue(null,b);
    void Reset(){x.SetValue(null,0);y.SetValue(null,2);Paint.Count=Paint.Full=0;}
    bool Pos(int a,int c)=>(int)x.GetValue(null)! == a && (int)y.GetValue(null)! == c;
    var enter=v.GetMethod("OnCellHover",S)!.CreateDelegate<Action<int,int,bool>>();
    var refresh=v.GetMethod("Refresh",S)!.CreateDelegate<Action<bool>>();
    var d=RuntimeHelpers.GetUninitializedObject(T("Director"));
    var late=d.GetType().GetMethod("LateUpdate",I)!.CreateDelegate<Action>(d);
    void Track(Battle? active)=>d.GetType().GetMethod("TrackBattle",I)!.Invoke(d,new object?[]{active});
    void LateFrame(){late();flush?.Invoke();}
    void Cross(int i){
        enter(i%20,2,false);enter((i+1)%20,2,true);
        Need(Pos((i+1)%20,2),"same-frame target");
        LateFrame();
    }
    Reset();
    for(int i=0;i<336;i++)Cross(i);
    Need(Paint.Count==(flush==null?672:336),"baseline");
    var patch=new Harmony("test.director.hover");
    // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) patch.CreateClassProcessor(patchType).Patch();
    if(managed!="-"){
        var probe=new Harmony("test.optional.collector");
        foreach(var part in new[]{"NightRunPerf","NightRunPerfNight","NightRunPerfDirector"}){
            var asm=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(managed,part,part+".dll")));
            // Only the overlapping hooks. Other probes call Unity engine internals
            // that have no implementation on desktop .NET.
            if(part=="NightRunPerfNight"){
                foreach(var name in new[]{"Watch_hover","Watch_refresh"}){
                    var hook=asm.GetType("LocalFrameLab.NightProbe."+name,true)!;
                    // Meter.End uses Unity's native frame clock. Count its invocations
                    // in the test process instead, keeping both Harmony patch classes.
                    probe.Patch(hook.GetMethod("Postfix",S)!,transpiler:new HarmonyMethod(typeof(Paint).GetMethod("Clock")!));
                    probe.CreateClassProcessor(hook).Patch();
                }
            }
        }
        Console.WriteLine("PASS collector OnCellHover + Refresh hooks applied");
    }
    T("ChallengeBridge").GetField("Active",S)!.SetValue(null,d);
    d.GetType().GetField("initialized",I)!.SetValue(d,true);
    Track(b);
    Reset();
    for(int i=0;i<336;i++)Cross(i);
    Need(Paint.Count==336 && Paint.Full==0,"coalesced refresh");
    if(managed!="-")Need(Paint.RefreshProbe==336,"collector refresh count");
    if(flush!=null){
        Need(!((bool)T("CellHoverPatch").GetMethod("LegacyRefresh",S)!.Invoke(null,null)!),"legacy hover patch disabled");
        Need(d.GetType().GetField("hoverBatch",I)!.GetValue(d)==null,"native owns hover");
        Reset();
        enter(1,2,true);enter(2,2,true);late();
        Need(Paint.Count==0&&Pos(2,2),"native owns end of frame");
        flush();flush();Need(Paint.Count==1,"single native flush");
        enter(2,2,false);LateFrame();Need(Paint.Count==2&&Pos(-1,-1),"exit");
        enter(4,5,true);refresh(true);LateFrame();
        Need(Paint.Count==3&&Paint.Full==1&&Pos(4,5),"action wins");
        enter(6,7,true);refresh(false);LateFrame();
        Need(Paint.Count==4&&Paint.Full==1&&Pos(6,7),"mode refresh wins");
        Paint.Blocked=true;enter(4,2,true);enter(6,7,false);LateFrame();Paint.Blocked=false;
        Need(Paint.Count==4&&Pos(6,7),"blocked input");
        Track(null);Track(b);enter(7,8,true);LateFrame();
        Need(Paint.Count==5&&Pos(7,8),"reopen");
        for(int i=0;i<10000;i++)LateFrame();
        Need(Paint.Count==5,"idle");
        Console.WriteLine($"PASS {version} native FlushHover, 336 crossings, native=336 with mod=336, no duplicate, exit, blocked, action, mode, reopen, idle x10000");
        return;
    }
    Console.WriteLine("PASS 336 simulated cell crossings, native=672 optimized=336 same-frame coordinates=336");
    Reset();
    enter(0,2,true);enter(9,2,false);late();
    Need(Paint.Count==0 && Pos(0,2),"same cell or stale exit");
    enter(0,2,false);enter(0,2,true);late();
    Need(Paint.Count==0 && Pos(0,2),"reuse painted preview");
    enter(0,2,false);late();late();
    Need(Paint.Count==1 && Pos(-1,-1),"exit clears once");
    enter(2,3,true);enter(2,3,false);enter(4,5,true);
    Need(Pos(4,5) && Paint.Count==1,"immediate click position");
    refresh(true);late();
    Need(Paint.Count==2 && Paint.Full==1,"action refresh wins");
    enter(6,7,true);refresh(false);late();
    Need(Paint.Count==3 && Paint.Full==1,"mode refresh wins");
    refresh(true);refresh(true);late();
    Need(Paint.Count==5 && Paint.Full==3,"non-hover calls preserved");
    Paint.Blocked=true;enter(4,2,true);enter(6,7,false);late();
    Need(Paint.Count==5 && Pos(6,7),"blocked input");
    Paint.Blocked=false;enter(2,4,true);Track(null);late();
    Need(Paint.Count==5,"close cancels pending");
    enter(4,6,true);Need(Paint.Count==6 && Pos(4,6),"untracked native fallback");
    Track(b);enter(7,8,true);late();Need(Paint.Count==7,"reopen");
    for(int i=0;i<10000;i++)late();
    Need(Paint.Count==7,"idle");
    Console.WriteLine("PASS preview return, stale exit, blocked input, immediate native actions, close/reopen and 10000 idle ticks");
    Paint.Fail=true;enter(9,8,true);late();Paint.Fail=false;
    enter(10,8,true);Need(Paint.Count==8 && Pos(10,8),"fail open");
    late();Need(Paint.Count==8,"no replay of failure");
    Console.WriteLine("PASS failure falls back to native on subsequent hover");
}
public static class Paint
{
    public static IEnumerable<CodeInstruction> Clock(IEnumerable<CodeInstruction> original){
        foreach(var op in original){
            if(op.operand is MethodInfo m && m.DeclaringType?.FullName=="LocalFrameLab.Meter" && m.Name=="End"){
                op.operand=typeof(Paint).GetMethod("CountProbe");
            }
            yield return op;
        }
    }
    public static int RefreshProbe;
    public static void CountProbe(int index,long ticks){if(index==8)RefreshProbe++;}
    public static int Count,Full;
    public static bool Blocked,Fail;
    public static void Record(bool full){if(Fail)throw new Exception("simulated paint failure"); Count++;if(full)Full++;}
    public static IEnumerable<CodeInstruction> Draw(IEnumerable<CodeInstruction> original){
        // Preserve the actual leading _hoverDirty=false in native Refresh.
        var code=original.ToList();
        if(code.Count>1 && code[0].opcode==OpCodes.Ldc_I4_0 && code[1].opcode==OpCodes.Stsfld &&
           code[1].operand is FieldInfo f && f.Name=="_hoverDirty"){
            yield return code[0];yield return code[1];
        }
        yield return new CodeInstruction(OpCodes.Ldarg_0);
        yield return new CodeInstruction(OpCodes.Call,typeof(Paint).GetMethod("Record"));
        yield return new CodeInstruction(OpCodes.Ret);
    }
    public static IEnumerable<CodeInstruction> Input(IEnumerable<CodeInstruction> original){
        yield return new CodeInstruction(OpCodes.Ldsfld,typeof(Paint).GetField("Blocked"));
        yield return new CodeInstruction(OpCodes.Ret);
    }
}
