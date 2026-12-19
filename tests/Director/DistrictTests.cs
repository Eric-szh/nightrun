using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;
using Kit = NightRun.Rules.Loadout;

internal static class DistrictTests {
    static void Need(bool ok,string what) {
        if(!ok) throw new Exception("District: "+what);
    }
    static void Finish(Route r,int id,RulesConfig cfg) {
        var node=r.Nodes[id];
        Need(!node.Done && r.RubbleGate(node)==null && RouteNet.Move(r,id,cfg).Path!=null,"illegal step "+r.MapId+"/"+r.Entry+" -> "+id);
        r.Enter(node);
        node.Done=true;
    }
    internal static void Run(SiteDef site,RulesConfig cfg,object card) {
        var coverage=new HashSet<(string,int)>();
        for(ulong seed=1;seed<=120;seed++){
            Route Roll(){
                var rng=new Rng(seed);
                ulong before=rng.State;
                var route=Sites.Generate(site.Id,rng,0,cfg);
                Need(route.Seed==before && rng.State==before,"draw changed legacy trip seed");
                return route;
            }
            var r=Roll();var copy=Roll();
            Need(r.Seed==copy.Seed && r.MapId==copy.MapId && r.Entry==copy.Entry && r.Entry>=0 && r.Entry<3,"determinism");
            coverage.Add((r.MapId,r.Entry));
            Need(Sites.MapOf(r)==site.Maps.Single(m=>m.Id==r.MapId),"drawing definition");
            Need(r.Exits.Count==4 && r.Exits.Count(e=>e.FromEntry)==2 && r.Exits.Select(e=>e.Room).Distinct().Count()==4 &&
                r.Exits.Where(e=>e.FromEntry).All(e=>e.Entry!=r.Entry && e.Room==e.Entry),"dynamic exits");
            Need(!r.Exits.Any(e=>RouteNet.ExitMove(r,e.Index,cfg).Path!=null),"no instant exit");
            BoxLoot.Plan(r,site.Id,0,new LootTrip(),cfg,new Rng(seed),null);
            string saved=Scouting.Encode(r);
            Need(saved.StartsWith("NRD30:") && Scouting.Decode(copy,saved) && Scouting.Encode(copy)==saved,"scout roundtrip");
            BoxLoot.Plan(copy,site.Id,0,new LootTrip(),cfg,new Rng(seed+500),null);
            Need(Scouting.Encode(copy)==saved && copy.Nodes[7].Boxes==null && copy.Nodes.Take(7).All(n=>n.Boxes!=null),"no rest loot or reroll");
        }
        Need(coverage.Count==6,"all map/entry combinations");
        foreach(var map in site.Maps){
            var issues=RouteNetDrawing.Problems(map);
            Need(issues.Count==0 && RouteNetDrawing.Crossings(map)==0,"drawing "+string.Join(",",issues));
            Need(map.Stations.Length==8 && map.Entries.Length==3 && map.Exits.Length==2,"template size");
            Need(map.Links.Where(x=>x.A==6||x.B==6).Single().A==4,"heart gated by rotor");
            Need(map.Links.Single(x=>x.Kind==EdgeKind.Rubble).B==4 && map.Links.Single(x=>x.Kind==EdgeKind.Known).B==4,"core shortcuts");
            foreach(int entry in Enumerable.Range(0,3))
            foreach(bool unlocked in new[]{false,true}){
                var r=Sites.BuildNet(site,map,new Rng(5),0,cfg);
                r.SetEntry(entry);r.ShortcutOpen=unlocked;
                Need(r.ShortcutKey==site.Id+"."+map.Id+".cleared" && !r.Finished,"independent progress");
                for(int k=0;k<8;k++){
                    Need(!r.CanEnter(r.Nodes[6]) || r.Finished,"skip rotor");
                    var next=r.Nodes.FirstOrDefault(n=>!n.Done && r.RubbleGate(n)==null && RouteNet.Move(r,n.Id,cfg).Path!=null);
                    Need(next!=null,"no detour");
                    Finish(r,next!.Id,cfg);
                }
                Need(r.Finished && !r.Edges.Single(e=>e.Kind==EdgeKind.Rubble).Cleared &&
                    r.Exits.All(e=>RouteNet.ExitMove(r,e.Index,cfg).Path!=null),"detour to all exits");
            }
        }
        Console.WriteLine("PASS district seeds=120 scout snapshots=120 starts=6 geometry=2 detours=12");
        Session(site,cfg,card);
    }

    // Run last in the isolated test process. Keep the real route decisions and
    // loadout rules, intercept UI, inventory, diagnostics and disk storage.
    const BindingFlags Stat=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly Dictionary<string,int> progress=new();
    static int supplies, exits;
    static bool FinishBoundary(bool __0){
        Need(!__0,"early exit classified as defeat");
        exits++;
        return false;
    }
    static string? tool,reward;
    static bool Skip()=>false;
    // The native exception logger touches Unity.Time. Invoke the delegate directly
    // so errors fail the test even when Unity is absent.
    static void Invoke(string name,Action action)=>action();
    static IEnumerable<CodeInstruction> Direct(IEnumerable<CodeInstruction> original){
        foreach(var ins in original) {
            if(ins.operand is MethodInfo m && m.DeclaringType?.Name=="ProbeLog" && m.Name=="Try")
                ins.operand=typeof(DistrictTests).GetMethod(nameof(Invoke),Stat)!;
            yield return ins;
        }
    }
    static bool Supply(){supplies++;return false;}
    static bool Find(string __0,ref GameItem? __result){__result=tool==__0?ChipFixture.Make(__0):null;return false;}
    static bool Give(string __0){reward=__0;return false;}
    static bool Load(string __0,string __1,int __2,ref int __result){
        __result=progress.TryGetValue(__0+"/"+__1,out int n)?n:__2;return false;
    }
    static bool Write(string __0,string __1,int __2){progress[__0+"/"+__1]=__2;return false;}
    static void Session(SiteDef site,RulesConfig cfg,object card) {
        var h=new Harmony("test.hive.district");
        Type Native(string name)=>typeof(Route).Assembly.GetType("NightRun."+name,true)!;
        var session=Native("RunSession");
        void Hook(Type type,string name,string handler=nameof(Skip)){
            foreach(var m in type.GetMethods(Stat).Where(m=>m.Name==name).DefaultIfEmpty())
                h.Patch(m??throw new MissingMethodException(name),prefix:new HarmonyMethod(typeof(DistrictTests).GetMethod(handler,Stat)!));
        }
        void Set(string name,object? value)=>session.GetField(name,Stat)!.SetValue(null,value);
        object? Get(string name)=>session.GetField(name,Stat)!.GetValue(null);
        void Call(string name,params object[] args)=>session.GetMethod(name,Stat)!.Invoke(null,args);
        // Locate the original read/write callbacks by their references, independent of compiler numbering.
        void Shortcut(string owner,string method) {
            if(session.GetMethod(owner+"Base",Stat)!=null)owner+="Base";
            var nested=session.GetNestedType("<>c",BindingFlags.NonPublic)!;
            var fn=nested.GetMethods(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)
                .Single(f=>f.Name.StartsWith("<"+owner+">") && PatchProcessor.GetOriginalInstructions(f)
                    .Any(ins=>ins.operand is MethodInfo mi && mi.DeclaringType==typeof(ModHelper) && mi.Name==method));
            fn.Invoke(nested.GetField("<>9",Stat)!.GetValue(null),null);
        }
        try{
            foreach(string name in new[]{"ShowRoute","Notify","DataRecRoomIn","DataRecRubble","SwapGround","CloseCapture","NetToll","LightCarried"})
                Hook(session,name);
            Hook(Native("ProbeLog"),"Flush");
            h.Patch(session.GetMethod("EnterNode",Stat)!,transpiler:new HarmonyMethod(typeof(DistrictTests).GetMethod(nameof(Direct),Stat)!));
            Hook(session,"OpenRestSupplies",nameof(Supply));
            Hook(session,"FindLoose",nameof(Find));
            Hook(Native("GameBridge"),"DevGive",nameof(Give));
            Hook(typeof(ModHelper),"GetModDataInt",nameof(Load));
            Hook(typeof(ModHelper),"SetModDataInt",nameof(Write));
            var rules=(RulesConfig)Get("Cfg")!;
            Set("_location",card);
            Set("_rng",new Rng(843));
            foreach(var map in site.Maps){
                bool ring=map==site.Maps[0];
                Route Start(int entry){
                    var r=Sites.BuildNet(site,map,new Rng(84),0,cfg);
                    r.SetEntry(entry);Set("_route",r);
                    Set("_state",new Kit{Hp=rules.PlayerMaxHp/2,Needs=new Needs{Fed=rules.FedMax/2,Water=rules.WaterMax/2},Intake=new Intake()});
                    Shortcut("StartRun","GetModDataInt");
                    return r;
                }
                var rest=Start(0);
                Alarms.Assign(rest,cfg,new Rng(84));
                Finish(rest,0,cfg);
                if(!ring)Finish(rest,3,cfg);
                var stop=rest.Nodes[7];
                var kit=(Kit)Get("_state")!;
                int hp=kit.Hp,done=(int)Get("_roomsDone")!,initial=supplies;
                Need(RouteNet.Move(rest,7,cfg).Path!=null && !rest.ShortcutOpen && !rest.Finished,"rest approach");
                Call("EnterNode",stop);
                Need(stop.Done && rest.Current==7 && kit.Hp==Math.Min(hp+rules.RestHeal,rules.PlayerMaxHp) && kit.Hp>hp &&
                    kit.Needs.Fed==rules.FedMax && kit.Needs.Water==rules.WaterMax && supplies==initial+1,"first rest");
                rest.Enter(rest.Nodes[ring?0:3]);
                kit.Hp=hp;kit.Needs.Fed--;kit.Needs.Water--;
                Call("EnterNode",stop);
                Need(kit.Hp==hp && kit.Needs.Fed<rules.FedMax && kit.Needs.Water<rules.WaterMax &&
                    supplies==initial+1 && (int)Get("_roomsDone")! ==done+1 && !rest.Finished,"no repeat supply/healing");
                foreach(string? pick in Rubble.Tools.Cast<string?>().Append(null)){
                    int entry=ring?1:0;
                    var r=Start(entry);
                    Finish(r,entry,cfg);
                    if(!ring)Finish(r,3,cfg);
                    var gate=r.RubbleGate(r.Core);
                    Need(gate!=null && !gate.Cleared && !r.ShortcutOpen,"first approach");
                    Call("EnterNode",r.Core);
                    Need(Get("_rubbleEdge")==gate && Get("_rubbleNode")==r.Core && !r.Finished,"native prompt");
                    tool=reward=null;
                    if(pick==null) Call("RubbleCrawl");
                    else{
                        Call("RubbleClear",pick);
                        Need(!gate!.Cleared && reward==null,"missing tool");
                        tool=pick;Call("RubbleClear",pick);
                        Need(reward==Rubble.Reward(pick),"salvage");
                    }
                    Need(gate!.Cleared && Get("_rubbleEdge")==null && r.RubbleGate(r.Core)==null && !r.Finished,"cleared once");
                    Finish(r,4,cfg);Need(r.Finished && !r.Nodes[6].Done,"core without boss");
                }
                Shortcut("FinishRun","SetModDataInt");
                Need(progress["nightrun/"+rest.ShortcutKey]==1,"native progress write");
                foreach(bool open in new[]{false,true}){
                    int entry=ring?0:2;
                    var r=Start(entry);
                    Need(r.ShortcutOpen && !r.Edges.Single(e=>e.Kind==EdgeKind.Rubble).Cleared,"permanent shortcut, fresh rubble");
                    r.ShortcutOpen=open;
                    Finish(r,entry,cfg);Finish(r,ring?3:5,cfg);
                    Need((RouteNet.Move(r,4,cfg).Path!=null)==open && r.CanEnter(r.Core)==open,"known gate");
                }
            }
            Need(progress.Count==2,"keys isolated");
            // The two short paths from the original native branch are independent
            // of the core. Stop at the transition to shop settlement (which needs Unity).
            Hook(session,"FinishRun",nameof(FinishBoundary));
            var active=session.GetProperty("Active",Stat)!;
            active.SetValue(null,true);
            Set("_battle",null);
            foreach(var map in site.Maps)
            for(int entry=0;entry<3;entry++){
                var r=Sites.BuildNet(site,map,new Rng(84),0,cfg);
                r.SetEntry(entry);
                Set("_route",r);
                int before=exits;
                int target=entry==0 ? 0:1;
                Call("ExitFromMap",target);
                Need(exits==before,"cannot leave before arrival");
                int[] path=entry==0 ? new[]{0,3}:entry==1 ? new[]{1,2,5}:new[]{2,5};
                foreach(int index in path)Finish(r,index,cfg);
                Need(!r.Finished && r.Current==r.Exits[target].Room,"early path");
                Call("ExitFromMap",target);
                Need(exits==before+1 && (int)Get("_exitUsed")! == target && ReferenceEquals(Get("_exitRoute"),r),"early extraction");
            }
            Need(exits==6,"early coverage");
            Console.WriteLine("PASS early: 6 native ExitFromMap callbacks, 6 pre-entry rejections");
            Console.WriteLine("PASS district native session: first/repeat rest x2, missing tools + clear x6, crawl x2, shortcut callbacks x2, locked/open paths x4");
        }finally{h.UnpatchAll(h.Id);}
    }
}
