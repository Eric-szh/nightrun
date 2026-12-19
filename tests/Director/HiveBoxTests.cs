using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

// Use NightRun's real OpenBox, Open (through spawn, sort, GridFit), PlaceAtOpen,
// RevealOne and SettleTaken. Substitute shop objects, visuals, audio and inventory I/O.
internal static class HiveBoxTests {
    const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static Type N(string name)=>typeof(Battle).Assembly.GetType("NightRun."+name,true)!;
    static Type L=N("LootWindow"),R=N("RunSession");
    static object? Get(Type t,string name)=>t.GetField(name,F)!.GetValue(null);
    static void Set(Type t,string name,object? value)=>t.GetField(name,F)!.SetValue(null,value);
    static object? Call(Type t,string name,params object[] args)=>t.GetMethod(name,F)!.Invoke(null,args);
    static T Raw<T>()=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    static void Need(bool ok,string reason){if(!ok)throw new Exception("Box "+reason);}
    static IEnumerable<CodeInstruction> Mute(IEnumerable<CodeInstruction> code){
        foreach(var op in code){
            if(op.opcode==OpCodes.Call&&op.operand is MethodInfo m&&(m.Name=="Mine"||m.Name=="PlaySound"||m.Name=="StartNext")){
                yield return new CodeInstruction(OpCodes.Pop).MoveLabelsFrom(op);
                yield return new CodeInstruction(OpCodes.Pop);
                if(m.ReturnType==typeof(bool))yield return new CodeInstruction(OpCodes.Ldc_I4_0);
            }else yield return op;
        }
    }
    static bool Skip()=>false;
    static IEnumerable<CodeInstruction> EmptyView(IEnumerable<CodeInstruction> code,MethodBase original){
        var t=((MethodInfo)original).ReturnType;
        if(t!=typeof(void))yield return new CodeInstruction(t==typeof(bool)?OpCodes.Ldc_I4_0:OpCodes.Ldnull);
        yield return new CodeInstruction(OpCodes.Ret);
    }
    static bool NoSkip(ref bool __result){__result=false;return false;}
    static int nativeSpawns;
    static bool Create(string __0,ref GameItem __result){
        if(IsAward(__0))return true;
        return Spawn(__0,ref __result);
    }
    static bool Spawn(string __0,ref GameItem __result){
        if(IsAward(__0))nativeSpawns++;
        __result=ChipFixture.Make(__0);__result.name=__0;__result.SetUnitCount(1);
        return false;
    }
    static bool Owner(GameItem __0,ref GameItem __result){__result=__0;return false;}
    static GameGridInventory grid=null!,bag=null!;
    static readonly List<GameItem> shown=new(),taken=new(),placed=new();
    static void Parent(GameItem item,GameInventory? to)=>typeof(GameItem).GetField("<parentInventory>k__BackingField",F)!.SetValue(item,to);
    static bool Accept(object __0,GameItem __1,ref int __result){
        if(!ReferenceEquals(__0,grid))return true;
        placed.Add(__1);Parent(__1,grid);__result=0;return false;
    }
    static void Move(GameItem x){
        Parent(x,bag);placed.Remove(x);
        var visible=(List<GameItem>)Get(L,"_inBox")!;
        Need(visible.Remove(x),"selectable");
        ((List<GameItem>)Get(L,"_maybeTaken")!).Add(x);
    }
    static bool Transfer(List<GameItem> __0,ref int __3,ref int __result){
        foreach(var x in __0.ToArray())Move(x);
        __3=0;__result=0;return false;
    }
    static void InMemoryGrid(int w,int h,List<KeyValuePair<GameItem,int>> data){
        Need(w>0&&h>0,"empty grid");
        grid=Raw<GameGridInventory>();bag=Raw<GameGridInventory>();placed.Clear();shown.Clear();taken.Clear();
        typeof(GameGridInventory).GetField("items",F)!.SetValue(grid,placed);
        Set(L,"_grid",grid);Set(L,"_window",Raw<PixelWindow>());
        Set(L,"_onReveal",(Action<GameItem,int>)((x,tier)=>{if(IsAward(x.identifier))Need(tier==3,"jackpot tier");shown.Add(x);}));
        Set(L,"_onTaken",(Action<GameItem>)(x=>taken.Add(x)));
        var immediate=new List<GameItem>();
        foreach(var kv in data)Call(L,"PlaceAtOpen",kv.Key,kv.Value,false,immediate);
        foreach(var it in ((List<GameItem>)Get(L,"_pending")!).ToArray())Call(L,"RevealOne",Get(L,"_token")!,it);
        Need(data.Count==shown.Count&&shown.All(x=>placed.Contains(x)&&x.parentInventory==grid),"reveal in grid");
    }
    static IEnumerable<CodeInstruction> NoWindow(IEnumerable<CodeInstruction> code,MethodBase original){
        int index=original.GetMethodBody()!.LocalVariables.Single(v=>v.LocalType==typeof(List<KeyValuePair<GameItem,int>>)).LocalIndex;
        int count=0;
        foreach(var op in code){
            if(op.opcode==OpCodes.Newobj&&op.operand is ConstructorInfo ci&&ci.DeclaringType==typeof(GameGridInventory)){
                count++;
                yield return CodeInstruction.LoadLocal(index).MoveLabelsFrom(op);
                yield return CodeInstruction.Call(typeof(HiveBoxTests),nameof(InMemoryGrid));
                yield return new CodeInstruction(OpCodes.Ret);
            }
            yield return op;
        }
        Need(count==1,"unexpected native Open implementation");
    }
    const string H="hypertech_electronic",B="energy_credit_hyp";
    const string Chip="local.rat_director.hive09.chip.";
    static bool IsAward(string id)=>id==H||id==B||id.StartsWith(Chip,StringComparison.Ordinal);
    static int Bits(IEnumerable<string> ids)=>ids.Sum(id=>id==H?1:id==B?2:0);
    static int Roll(ulong s,int v){
        const ulong salt=0x66AC91A0F30DE8B9UL;
        return (new Rng(s^salt).Next(10000)<v?1:0)+(new Rng(s^(salt*2)).Next(10000)<v?2:0);
    }
    static ulong Seed(int mode,int v){for(ulong s=1;s<5000000;s++)if(Roll(new Rng(s).State,v)==mode)return s;throw new Exception("seed");}
    public static void Run(Assembly plugin,Func<int,Route> blank,Action<Route,ulong> plan,Func<int,int,bool,Battle> make,int grade,Func<Route,object> lookup){
        var harmony=new Harmony("test.hive.openbox");
        void Hook(Type t,string method,string prefix){
            Console.WriteLine("offline boundary "+method);
            var m=t.GetMethod(method,F)!;
            if(prefix==nameof(Skip)||prefix==nameof(NoSkip))harmony.Patch(m,transpiler:new HarmonyMethod(typeof(HiveBoxTests).GetMethod(nameof(EmptyView),F)!));
            else harmony.Patch(m,prefix:new HarmonyMethod(typeof(HiveBoxTests).GetMethod(prefix,F)!));
        }
        var fields=new[]{"_route","_node","_battle","_lootTrip","_openRemains","_devRoute","_abandonedRun"};
        var saved=fields.Select(x=>Get(R,x)).ToArray();
        var opened=(HashSet<string>)Get(R,"_boxesOpened")!;
        var before=opened.ToArray();
        var rates=plugin.GetType("NightRunRatDirector.HiveRates",true)!;
        int oldV=(int)Get(rates,"value")!,oldC=(int)Get(rates,"count")!;
        try{
            Hook(N("GameBridge"),"CreateById",nameof(Create)); Hook(typeof(ModHelper),"SpawnItem",nameof(Spawn)); Hook(N("GameBridge"),"Claim",nameof(Owner));
            harmony.Patch(L.GetMethod("RevealOne",F)!,transpiler:new HarmonyMethod(typeof(HiveBoxTests).GetMethod(nameof(Mute),F)!));
            Hook(N("ModSettings"),"get_SkipReveal",nameof(NoSkip));
            Hook(N("TakeAll"),"Move",nameof(Transfer));Hook(typeof(GraphUtils),"TryAcceptAll",nameof(Accept));
            harmony.Patch(L.GetMethod("Open",F)!,transpiler:new HarmonyMethod(typeof(HiveBoxTests).GetMethod(nameof(NoWindow),F)!));
            var battle=make(6,0,false);Need(battle.Containers[1].Pos==new Pos(11,14),"L15 address");
            Type T(string n)=>plugin.GetType("NightRunRatDirector."+n,true)!;
            void Put(object o,string k,object v)=>o.GetType().GetField(k,F)!.SetValue(o,v);
            object Val(object o,string k)=>o.GetType().GetField(k,F)!.GetValue(o)!;
            var core=Call(T("CoreDefense"),"For",battle)
                ?? throw new InvalidOperationException("Missing attached defense at L15");
            var gate=battle.Doors[(int)Val(core,"GateId")];
            string regular=Chip+new[]{"doubao","gemini","deepseek"}[grade],gpt=Chip+"gpt";
            Set(R,"_devRoute",false);Set(R,"_abandonedRun",false);
            foreach(int scenario in (grade==2?new[]{0,1,2}:new[]{0,1})){
                Set(rates,"value",scenario==1?100:25);Set(rates,"count",scenario==1?100:300);
                var r=blank(grade);plan(r,grade==2&&scenario==1?Seed(3,100):834UL);
                var n=r.Nodes[6];var trip=lookup(r);var initial=n.Boxes[1].Count;
                Set(R,"_route",r);Set(R,"_node",n);Set(R,"_battle",battle);Set(R,"_lootTrip",new LootTrip());
                Call(T("HiveFormalRun"),"Postfix",r,false,new LootTrip());
                Need((bool)Val(trip,"Formal"),"formal departure hook");
                void Open(int slot,params string[] chips){
                    nativeSpawns=0;Call(R,"OpenBox",slot);
                    Need(nativeSpawns==shown.Count(x=>IsAward(x.identifier)),"factory via native SpawnById");
                    var actual=shown.Select(x=>x.identifier).Where(id=>id.StartsWith(Chip)).OrderBy(id=>id).ToArray();
                    Need(actual.SequenceEqual(chips.OrderBy(id=>id)),"L15 d="+grade+" scenario="+scenario+" slot="+slot+" want "+string.Join(",",chips)+" got "+string.Join(",",actual));
                    Need(taken.Count==0&&!n.Done&&!(bool)Val(trip,"Defended"),"not settled");
                }
                void Close(int slot){
                    var left=placed.Select(x=>new BoxItem{Id=x.identifier,Tier=IsAward(x.identifier)?3:0,Seen=true,Units=1}).ToList();
                    Set(R,"_battle",null);((Action<int,List<BoxItem>>)Get(L,"_onClosed")!)(slot,left);
                    Call(L,"Forget");Set(R,"_battle",battle);battle.SetEmptied(slot,left.Count==0);
                }
                void Restore(){
                    var snap=Scouting.Encode(r);var copy=blank(grade);
                    Need(snap.StartsWith("NRD31:")&&Scouting.Decode(copy,snap)&&Scouting.Encode(copy)==snap,"chip snapshot");
                    r=copy;n=r.Nodes[6];trip=lookup(r);Put(trip,"Formal",true);Set(R,"_route",r);Set(R,"_node",n);
                }
                void Order(bool fixture,bool used){
                    object draw=Activator.CreateInstance(T("CardSchedule"),true)!;
                    Put(draw,"Battle",battle);Put(draw,"IsFixture",fixture);
                    var devour=Activator.CreateInstance(T("DevourOrder"),true)!;Put(devour,"Devoured",used);
                    ((System.Collections.IDictionary)Val(draw,"Devours")).Add(1,devour);
                    Call(T("HiveChipSettlement"),"Applied",battle,draw,draw);
                }
                Put(core,"Elapsed",-1);gate.Open=false;
                Open(1);Close(1);
                Put(core,"Elapsed",((Array)Val(core,"Waves")).Length);gate.Open=true;
                Open(0);Close(0);Open(2);Close(2);
                Set(R,"_devRoute",true);Open(1);Close(1);Set(R,"_devRoute",false);
                Set(R,"_abandonedRun",true);Open(1);Close(1);Set(R,"_abandonedRun",false);
                Set(R,"_battle",null);Order(false,true);Set(R,"_battle",battle);
                Order(true,true);Order(false,false);
                Need(!(bool)Val(trip,"LiveAdopted"),"fixture or unapplied order");
                bool dual=grade==2&&scenario==1;
                if(scenario==1){Order(false,true);Order(false,true);if(dual)Restore();}
                string[] want=dual?new[]{regular,gpt}:new[]{regular};
                battle.Player.Pos=new Pos(11,13);battle.Player.AP=40;
                Need(battle.Apply(BattleAction.Search(1))&&!battle.ObjectiveDone,"native search before vault objective");
                Open(1,want);
                Need(shown.Count==initial+want.Length&&(!dual||Bits(shown.Select(x=>x.identifier))==3),"additive to L15 stock");
                Close(1);
                var left=n.Boxes[1];var prize=left.Single(x=>x.Id==regular);
                left.Add(prize.Clone());Need(!Scouting.Decode(blank(grade),Scouting.Encode(r)),"reject duplicate chip");left.RemoveAt(left.Count-1);
                n.Boxes[0].Add(prize.Clone());Need(!Scouting.Decode(blank(grade),Scouting.Encode(r)),"reject wrong box chip");n.Boxes[0].RemoveAt(n.Boxes[0].Count-1);
                prize.Units=2;Need(!Scouting.Decode(blank(grade),Scouting.Encode(r)),"reject stacked chip");prize.Units=1;
                prize.ChallengeKind=2;Need(!Scouting.Decode(blank(grade),Scouting.Encode(r)),"reject bonus chip");prize.ChallengeKind=0;
                var id=prize.Id;prize.Id=Chip+"invalid";Need(!Scouting.Decode(blank(grade),Scouting.Encode(r)),"reject wrong chip");prize.Id=id;
                Restore();Open(1,want);
                var primary=shown.Single(x=>x.identifier==regular);Move(primary);Call(L,"SettleTaken",primary);
                Need(taken.Single()==primary&&primary.parentInventory==bag,"chip dragged");
                Close(1);Restore();Open(1,dual?new[]{gpt}:Array.Empty<string>());
                Call(L,"TakeAllNow");
                Need(placed.Count==0&&taken.Count(x=>x.identifier==gpt)==(dual?1:0),"chip take all");
                Close(1);Restore();Open(1);Need(shown.Count==0,"no chip refill");Close(1);
                if(scenario==2){
                    Order(false,true);Need(!battle.Containers[1].Emptied,"reactivate only for late GPT");
                    Need(battle.Apply(BattleAction.Search(1)),"native late GPT search");
                    Open(1,gpt);Need(shown.Count==1,"late GPT alone");Call(L,"TakeAllNow");Close(1);
                    Order(false,true);Need(battle.Containers[1].Emptied,"no second late GPT");
                    Restore();Open(1);Need(shown.Count==0,"no late refill");Close(1);
                }
                Console.WriteLine($"PASS CHIP L15 grade={grade} case={scenario} items={string.Join(",",want)} native reveal / drag / take-all / restore / no refill");
            }
            if(grade!=2)return;
            foreach(int mode in new[]{0,1,2,3})foreach(int style in new[]{0,1,2,3}){
                int v=new[]{25,100,300,300}[style];
                int count=style==3?300:v==25?300:v==300?25:100;
                Set(rates,"value",v);Set(rates,"count",count);
                ulong seed=Seed(mode,v);
                var route=blank(2);plan(route,seed);var node=route.Nodes[6];
                var expected=node.Boxes[1].Select(x=>x.Id).ToList();
                Need(Bits(expected)==mode,"seed selection "+mode+" "+seed);
                node.Boxes[1].Add(new BoxItem{Id="turbo_booster_hypertech"});
                Set(R,"_route",route);Set(R,"_node",node);Set(R,"_battle",battle);Set(R,"_lootTrip",new LootTrip());
                void Open(){
                    nativeSpawns=0;Call(R,"OpenBox",1);
                    Need(nativeSpawns==shown.Count(x=>IsAward(x.identifier)),"native factory call");
                    Need(!shown.Any(x=>x.identifier=="turbo_booster_hypertech"),"retired turbo");
                }
                void Shut(){
                    var left=placed.Select(x=>new BoxItem{Id=x.identifier,Tier=IsAward(x.identifier)?3:0,Seen=true}).ToList();
                    Set(R,"_battle",null);
                    ((Action<int,List<BoxItem>>)Get(L,"_onClosed")!)(1,left);
                    Call(L,"Forget");Set(R,"_battle",battle);
                }
                Open();Need(Bits(shown.Select(x=>x.identifier))==mode&&shown.Count==expected.Count&&taken.Count==0,"box before exit");
                Shut();Need(Bits(node.Boxes[1].Select(x=>x.Id))==mode,"untaken stock");
                Open();
                if(mode==3){
                    var first=shown.Single(x=>x.identifier==H);
                    Move(first);Call(L,"SettleTaken",first);
                    Need(taken.Count==1&&taken[0]==first&&first.parentInventory==bag,"drag");
                    Shut();Open();Need(Bits(shown.Select(x=>x.identifier))==2,"revisit after taking one");
                }
                Call(L,"TakeAllNow");
                Need(Bits(taken.Select(x=>x.identifier))==(mode==3?2:mode)&&placed.Count==0,"take all");
                Shut();Open();Need(shown.Count==0,"no refill");Shut();
                Console.WriteLine($"PASS R16 OpenBox L15 V={v} C={count} seed={seed} bits={mode} native reveal, close, reopen, take-all");
            }
        }finally{
            Call(L,"Forget");harmony.UnpatchAll(harmony.Id);opened.Clear();opened.UnionWith(before);
            for(int i=0;i<fields.Length;i++)Set(R,fields[i],saved[i]);
            Set(rates,"value",oldV);Set(rates,"count",oldC);
        }
    }
}
