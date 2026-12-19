using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using NightRun.Rules;

if (args.Length != 5) throw new ArgumentException("Pass the companion DLL and game Managed directory.");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string path = Path.Combine(args[1], name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
Run(args[0],ulong.Parse(args[2]),args[3],args[4]);

static void Run(string dll, ulong seeds,string atlasPath,string output)
{
    const BindingFlags stat = BindingFlags.Static | BindingFlags.NonPublic;
    var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dll));
    Type T(string name) => mod.GetType("NightRunRatDirector." + name, true)!;
    object Call(string type, string method, params object[] inputs) => T(type).GetMethod(method, stat)!.Invoke(null, inputs)!;
    void Need(bool ok, string text) { if (!ok) throw new Exception(text); }


    var harmony=new Harmony("local.nightrun_rat_director.hivetrial");


    const BindingFlags all=stat|BindingFlags.Public;
    Type N(string n)=>typeof(Battle).Assembly.GetType("NightRun."+n,true)!;
    harmony.Patch(N("ProbeLog").GetMethod("Line",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("Mute")!));
    // Keep both setup actions, omit Unity-only diagnostic output in the isolated CLR.
    harmony.Patch(N("RunSession").GetMethod("RoomSetupFor",all)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoUnityLog")!));
    const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    object Field(object o,string name)=>o.GetType().GetField(name,priv)!.GetValue(o)!;
    object Invoke(object o,string name,params object[] args)=>o.GetType().GetMethod(name,priv)!.Invoke(o,args)!;
    object State(Battle b)=>Call("Salvage","For",b);
    var view=N("BattleView");
    var draw=view.GetMethod("DrawRange",all)!;
    // Keep the native range cache and the full plugin. Replace only engine drawing and input.
    var overlay=T("FieldMarks").GetNestedType("Overlay",BindingFlags.NonPublic)!;
    var instrumentation=new Harmony("test.markerCounter");
    void Patch(MethodInfo m,string name)=>instrumentation.Patch(m,transpiler:new HarmonyMethod(typeof(Probe).GetMethod(name)!));
    Patch(view.GetMethod("DrawRangeBase",all)!,"Range");
    Patch(overlay.GetMethod("Sync",priv)!,"Counter");
    // Keep the real reset/cleanup code. Only replace the Unity work of disposing a frame.
    Patch(T("FieldMarks").GetMethod("Reset",stat)!,"Counter");
    Patch(T("DistrictArt").GetMethod("Clear",stat)!,"SkipEngineDestroy");
    HiveTestVersion.Configure(mod);
    // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) harmony.CreateClassProcessor(patchType).Patch();
    var cfg=new RulesConfig();
    var site=(SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!;
    var setupFor=N("RunSession").GetMethod("RoomSetupFor",all)!;
    const ulong seed=15464266881552865153UL;
    T("Station").GetField("Mode",stat)!.SetValue(null,0);
    var rng=new Rng(seed);
    var r=Sites.Generate(site.Id,rng,0,cfg);
    RoomBudget.Assign(r,RunDifficulty.Master,cfg);
    Challenge.Apply(r,Challenge.Effective(new[]{"master"},site.Id),site,cfg);
    RoomGoods.Assign(r,_=>new[]{Sites.DenId},rng);
    Alarms.Assign(r,cfg,rng);
    var node=r.Nodes[2];
    node.Boxes=BoxLoot.Marks(node.Layout).Select(mark=>new List<BoxItem>{new BoxItem{Id="old"}}).ToList();
    var rs=(RoomSetup)setupFor.Invoke(null,new object[]{r,node,new Loadout{WireCutter=true},false})!;
    // The door frame disappears on opening. The patient uses BodyAt, not a duplicate marker.
    var vault=new Battle(rs,cfg,seed);
    var vs=State(vault);
    int Visible()=> (int)Call("FieldMarks","Visible",vault,vs);
    Need((Visible()&1)!=0&&vault.Doors.Single().Locked,"door frame");
    vault.Player.Pos=new Pos(20,4);
    Need(vault.Apply(BattleAction.OpenDoor(813))&&(Visible()&1)==0,"open gate frame");
    node.Boxes=BoxLoot.Marks(node.Layout).Select(mark=>new List<BoxItem>{new BoxItem{Id="old"}}).ToList();
    var b=new Battle(rs,cfg,seed){RecordEvents=true};
    var s=State(b);
    Need(s!=null && b.Grid.W==23 && b.Grid.H==17 && b.Units.Count==6,"master room");
    Console.WriteLine($"seed={seed} terrain={b.Grid.W}x{b.Grid.H} units={string.Join(" ",b.Units.Select(u=>u.Pos))} event={s!=null}");
    view.GetField("_b",all)!.SetValue(null,b);
    var cells=b.ReachableCells(b.MoveReachNow).ToHashSet();
    var two=new HashSet<Pos>();
    var signature=view.GetField("_rangeSig",all)!;
    var hx=view.GetField("_hoverX",all)!;var hy=view.GetField("_hoverY",all)!;
    var director=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T("Director"));
    void Set(string name,object value)=>T("Director").GetField(name,priv)!.SetValue(director,value);
    Set("initialized",true);
    Need(HiveTestVersion.Current.Length>0,"configured prerequisite");
    Set("ready",false);
    foreach(string name in new[]{"FieldUpdate","CacheFieldText","DrawField","TrialShortcut","DrawTrial","LaunchTrial","DrawExpedition"})
        Need(T("Director").GetMethod(name,priv)==null,"retired method present "+name);
    foreach(string name in new[]{"fieldText","hideField","updateField","trialMenu","confirmExpedition"})
        Need(T("Director").GetField(name,priv)==null,"retired field present "+name);
    Need(T("Director").GetMethod("OpenAiSettings",priv)!=null,"AI settings entry missing");
    Console.WriteLine("PASS test menu, shortcuts and permanent battle HUD removed, AI settings retained");
    Invoke(director,"TrackBattle",b);
    Need(ReferenceEquals(Field(director,"fieldBattle"),b),"not registered");
    var update=T("Director").GetMethod("UpdateBattle",priv)!.CreateDelegate<Action>(director);

    var run=draw.CreateDelegate<Action<Unit,HashSet<Pos>,HashSet<Pos>>>();
    var layer=view.GetField("_rangeLayer",all)!;
    var scale=view.GetField("_cell",all)!;
    void NewLayer()=>layer.SetValue(null,System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(layer.FieldType));
    scale.SetValue(null,60f);
    void Refresh()=>run(b.Player,cells,two);
    void Flag(string key,bool value)=>s!.GetType().GetField(key,priv)!.SetValue(s,value);
    bool Waiting()=>(bool)s!.GetType().GetProperty("Waiting",priv)!.GetValue(s)!;
    void Check100(string label,int mask,int writes){
        NewLayer();
        signature.SetValue(null,null);
        Probe.Writes=Probe.Rebuilds=0;
        var initial=Waiting();
        for(int i=0;i<100;i++){
            if(label=="hover"){hx.SetValue(null,1+i%5);hy.SetValue(null,7);}
            if(label=="forced")signature.SetValue(null,null);
            Refresh();
            Need(initial==Waiting(),"changed rescue state");
            Need(Probe.Mask==mask,"incorrect visible set");
        }
        Need(Probe.Writes==writes,"duplicate writes "+Probe.Writes);
        Need(Probe.Rebuilds==(label=="forced"?100:1),"range logic");
        Console.WriteLine($"PASS {label} refresh=100 nativeRebuilds={Probe.Rebuilds} mask={mask} writes={Probe.Writes}");
    }
    Check100("static",1,1);
    Check100("hover",1,1);
    Check100("forced",1,1);
    Need(!Waiting(),"hidden before discovery");
    Flag("Found",true);
    Refresh();
    Need(Probe.Mask==1 && Probe.Writes==1 && Waiting(),"event reveal");
    Check100("static",1,1);
    Check100("hover",1,1);
    Check100("forced",1,1);
    scale.SetValue(null,72f);
    Refresh(); Refresh();
    Need(Probe.Writes==2 && Probe.Size==72,"zoom");
    view.GetField("_ox",all)!.SetValue(null,10f);
    Refresh();Refresh();
    Need(Probe.Writes==3,"reposition");
    Flag("Helped",true);
    Refresh();
    Need(Probe.Mask==1 && Probe.Writes==3 && !Waiting(),"resolution");
    b.Doors.Single().Open=true;
    Refresh();
    Need(Probe.Mask==0 && Probe.Writes==4 && b.Doors.Single().Open,"door");
    for(int n=0;n<100;n++)update();
    long before=GC.GetAllocatedBytesForCurrentThread();
    for(int n=0;n<10000;n++)update();
    long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
    Need(Probe.Writes==4 && bytes==0,"idle "+bytes);
    Call("FieldMarks","Reset");
    Need(Probe.Mask==0 && T("FieldMarks").GetField("current",stat)!.GetValue(null)==null,"release");
    Console.WriteLine($"PASS zoom recenter resolution door cleanup no HUD idle=10000 allocated={bytes}");
    // RebuildObjects draws the terminal before DrawTints calls DrawRange. Stand in for
    // the already attached art without allocating native Unity textures in the CLR.
    var art=T("DistrictArt");
    var current=art.GetField("current",stat)!;
    var practice=T("Practice").GetField("Current",stat)!;
    var scene=view.GetField("_b",all)!;
    void CheckScene(Battle room,string mode,int index){
        Need((int)Call("DistrictArt","StationOf",room)==index,"station "+mode);
        var mounted=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(art);
        art.GetField("owner",priv)!.SetValue(mounted,room);
        var added=art.GetField("additions",priv)!;
        added.SetValue(mounted,Activator.CreateInstance(added.FieldType));
        current.SetValue(null,mounted);
        scene.SetValue(null,room);
        var first=room.ReachableCells(room.MoveReachNow).ToHashSet();
        void Check(string phase){
            run(room.Player,first,two);
            Need(ReferenceEquals(Call("DistrictArt","For",room),mounted),"scene removed during "+phase+" "+mode);
        }
        NewLayer();signature.SetValue(null,null);
        Check("first DrawRange");
        if(index==6){
            Need(Probe.Mask==5,"gate and terminal markers "+mode);
            for(int x=10;x<=12;x++)Need(room.Grid.Get(new Pos(x,7))==Terrain.FullCover,"terminal wall "+mode);
            Need(room.Grid.Walkable(new Pos(11,8)),"socket "+mode);
        }
        for(int i=0;i<100;i++)Check("cached DrawRange");
        NewLayer();Check("range layer replacement");
        scale.SetValue(null,60f);Check("zoom");
        layer.SetValue(null,null);Check("missing range");
        NewLayer();Check("range restored");
        Call("BattleClosed","After");
        Need(current.GetValue(null)==null && Probe.Mask==0,"release scene "+mode);
        Console.WriteLine($"PASS art retained {mode} station={index} first/cache/layer/zoom/detach/restore; released on close");
    }
    foreach(int index in new[]{6,0,1,2,3,4,5}){
        var trial=Activator.CreateInstance(T("Practice"),priv,null,new object[]{index,2,834UL},null)!;
        practice.SetValue(null,trial);
        try{CheckScene((Battle)Field(trial,"Room"),"simulation",index);}
        finally{practice.SetValue(null,null);}
        var entry=r.Nodes[index];
        entry.Boxes=BoxLoot.Marks(entry.Layout).Select(_=>new List<BoxItem>()).ToList();
        var setup=(RoomSetup)setupFor.Invoke(null,new object[]{r,entry,new Loadout(),false})!;
        CheckScene(new Battle(setup,cfg,834UL),"route",index);
    }
}
public static class Probe {
    public static int Writes,Mask,Rebuilds;
    public static float Size;
    public static void Mark(object owner,int slot,bool on,float x,float y,float size){
        Size=size; Writes++;
        Mask=on ? Mask|(1<<slot) : Mask&~(1<<slot);
    }
    public static void Dispose(object owner){Mask=0;}
    public static void Clear(){Rebuilds++;}
    public static IEnumerable<CodeInstruction> SkipEngineDestroy(IEnumerable<CodeInstruction> code){
        foreach(var op in code){
            if(op.operand is MethodInfo m && m.DeclaringType?.Name=="DistrictArt" && m.Name=="Remove"){
                op.opcode=System.Reflection.Emit.OpCodes.Pop;
                op.operand=null;
            }
            yield return op;
        }
    }
    public static IEnumerable<CodeInstruction> Counter(IEnumerable<CodeInstruction> code){
        foreach(var op in code){
            if(op.operand is MethodInfo m && m.DeclaringType?.Name=="Overlay" &&
               (m.Name=="Render" || m.Name=="Dispose")){
                op.opcode=System.Reflection.Emit.OpCodes.Call;
                op.operand=typeof(Probe).GetMethod(m.Name=="Render"?"Mark":"Dispose");
            }
            yield return op;
        }
    }
    public static IEnumerable<CodeInstruction> Range(IEnumerable<CodeInstruction> code){
        var ops=code.ToList();
        int first=ops.FindIndex(x=>x.opcode==System.Reflection.Emit.OpCodes.Ret);
        int stop=ops.FindIndex(x=>x.opcode==System.Reflection.Emit.OpCodes.Stsfld && x.operand is FieldInfo f && f.Name=="_rangeSig");
        if(first!=4||stop<50)throw new Exception("range signature changed");
        for(int i=first+1;i<=stop;i++)yield return ops[i];
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,typeof(Probe).GetMethod("Clear"));
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);
    }
    public static void DoSetup(string name,Action action)=>action();
    public static IEnumerable<CodeInstruction> NoUnityLog(IEnumerable<CodeInstruction> code) {
        foreach(var inst in code) {
            if(inst.operand is MethodInfo method && method.DeclaringType?.FullName=="NightRun.ProbeLog" && method.Name=="Try")
                inst.operand=typeof(Probe).GetMethod("DoSetup");
            yield return inst;
        }
    }
    public static bool Mute()=>false;
}
