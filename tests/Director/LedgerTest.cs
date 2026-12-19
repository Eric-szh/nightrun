using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

if (args.Length != 2) throw new ArgumentException("Pass the companion DLL and game Managed directory.");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string path = Path.Combine(args[1], name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
Run(args[0]);

static void Run(string dll)
{
    const BindingFlags stat = BindingFlags.Static | BindingFlags.NonPublic;
    const BindingFlags inst = BindingFlags.Instance | BindingFlags.NonPublic;
    var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dll));
    Type T(string name) => mod.GetType("NightRunRatDirector." + name, true)!;
    object Call(string type, string method, params object[] inputs) => T(type).GetMethod(method, stat)!.Invoke(null, inputs)!;
    TValue Get<TValue>(object target, string field) => (TValue)target.GetType().GetField(field, inst)!.GetValue(target)!;
    void Set(object target, string field, object value) => target.GetType().GetField(field, inst)!.SetValue(target, value);
    void Need(bool ok, string text) { if (!ok) throw new Exception(text); }

    object Offline(object snap) {
        IEnumerable<object> Seq(object o,string k)=>Get<IEnumerable<object>>(o,k);
        var ids=Seq(snap,"Offers").GroupBy(x=>Get<Unit>(x,"Actor").Id)
            .Select(g=>g.First().GetType().GetProperty("Id",inst)!.GetValue(g.First())!);
        var first=new JArray();var backup=new JArray();var used=new HashSet<Pos>();
        foreach(var set in Seq(snap,"Actions")){
            var opts=Seq(set,"Options");
            Pos At(object x)=>Get<Pos>(x,"At");
            var pick=opts.FirstOrDefault(x=>!Get<bool>(x,"Native") && At(x)!=Get<Pos>(set,"From") && !used.Contains(At(x))) ??
                opts.FirstOrDefault(x=>!used.Contains(At(x)));
            if(pick==null)continue;
            used.Add(At(pick));first.Add(Get<string>(pick,"Id"));
            var alt=opts.FirstOrDefault(x=>x!=pick&&!used.Contains(At(x)));
            if(alt!=null) backup.Add(Get<string>(alt,"Id"));
        }
        var reply=new JObject{["card_ids"]=new JArray(ids),["action_ids"]=first,["backup_action_ids"]=backup};
        return Call("DeepSeekRequest","ParseOrders",reply,snap,null!);
    }
    var harmony = new Harmony("local.nightrun_rat_director.test050");
    // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) harmony.CreateClassProcessor(patchType).Patch();
    var slot = T("DrawFromPatch").GetField("Schedule", stat)!;
    Battle New(int i, RunDifficulty diff) => (Battle)Harness.Create(i,diff);
    {
        var input=Activator.CreateInstance(T("FixturePointer"),true)!;
        bool Block(bool panel=false,bool down=false,bool held=false,bool up=false) =>
            (bool)input.GetType().GetMethod("Blocks",inst)!.Invoke(input,new object[]{false,panel,down,held,up})!;
        Need(Block(true,true,true)&&Block(held:true)&&Block(up:true)&&!Block(),"capture release");
        Need(!Block(down:true,held:true)&&!Block(panel:true,held:true)&&!Block(panel:true,up:true),"store drag");
        Need(Block(panel:true)&&!Block(),"bounds");
        Console.WriteLine("PASS input shield, drag and release");
    }
    object Observe(Battle b) => Call("LedgerSelection","Capture",b);
    JObject Data(object s) => JObject.FromObject(Get<object>(s,"Data"));
    object? Read(object snap, JObject reply) => Call("DeepSeekRequest","ParseOrders",reply,snap,null!);
    Dictionary<int,CardKind> Picks(object model) => Get<Dictionary<int,CardKind>>(model,"Cards");
    object Plan(Battle b, object order){
        var plan=Call("Director","MakeLedgerSchedule",b,true);
        Set(plan,"Picks",Picks(order));
        Set(plan,"Current",Get<object>(order,"Actions"));
        return plan;
    }
    void Advance(Battle b, object? plan){
        slot.SetValue(null,plan);
        try { Need(b.Apply(BattleAction.EndTurn()),"end turn"); }
        finally { slot.SetValue(null,null); }
    }
    void Down(Battle b, Unit u) {
        u.Hp=0;
        typeof(Battle).GetMethod("AfterHpLoss",inst)!.Invoke(b,new object[]{u});
    }
    static bool At(JToken? point, Pos pos) => point is JArray xy &&
        (int)xy[0]! == pos.X && (int)xy[1]! == pos.Y;
    int projected=0, landings=0, warnings=0, spawned=0;
    void CheckBoard(Battle b, JObject data) {
        var p=data["player"]!;
        Need((bool)p["utility_crowbar"]! && (bool)p["can_pry"]! && (string)p["right_hand"]! == "smg" &&
            (int)p["room"]! == Ledger.RoomOf(b.Grid.W,b.Grid.H,b.Player.Pos) &&
            (int)data["width"]! == b.Grid.W && (int)data["height"]! == b.Grid.H,"global player");
        Need(data["forecast_rounds"]!.Values<int>().SequenceEqual(Enumerable.Range(b.Round+1,3)),"round indices");
        foreach(var actor in data["actors"]!){
            var unit=b.Find((int)actor["unit_id"]!);
            Need(At(actor["at"],unit.Pos) && (bool)actor["sight_to_player"]! == b.TraceSightNow(unit.Pos,b.Player.Pos,out _)
                && (bool)actor["cover_from_player"]! == b.CoverAgainst(b.Player.Pos,unit.Pos),"global unit");
        }
        // Compare to actual cycle/flip transitions, independent of which phase
        // the native UI chooses to show in ShutterBeat.
        var sim=b.Clone(b.Rng.State);
        sim.LeverFlipRound=b.PendingFlipRound;
        void Tick(string name)=>typeof(Battle).GetMethod(name,inst)!.Invoke(sim,null);
        Door DoorFor(JToken row)=>sim.Doors.Single(d=>d.Id==(int)row["id"]!);
        var rows=data["doors"]!.ToArray();
        foreach(var row in rows) {
            var door=DoorFor(row);
            Need(At(row["at"],door.Pos) && row["rooms"]!.Count()==2 &&
                (bool)row["open"]! == door.Open && (bool)row["pried"]! == door.Pried,"room links or current door");
            projected++;
        }
        Tick("LedgerFlip");
        typeof(Battle).GetMethod("LedgerOrderedOpen",inst)?.Invoke(sim,null);
        foreach(var row in rows)
            Need(DoorFor(row).Open==(bool)row["current_enemy_open"]!,"current enemy door");
        // Forecast assumes doorways are clear after this enemy phase.
        foreach(var u in sim.Units.Where(u=>sim.Doors.Any(d=>d.Pos==u.Pos))) u.Pos=sim.Entry;
        for(int k=0;k<3;k++) {
            Tick("LedgerCycle"); sim.Round++;
            foreach(var row in rows)
                Need(DoorFor(row).Open==(bool)row["start_open"]![k]!,$"door start {sim.Round} id={row["id"]}");
            Tick("LedgerFlip");
            if(k==0) foreach(var row in rows)
                Need(DoorFor(row).Open==(bool)row["next_enemy_open"]!,"next enemy door");
        }
        var rein=data["reinforcements"]!;
        Need((int)rein["soldiers"]! == b.LedgerSoldiers && (int)rein["spawned"]! == b.LedgerSpawned,"spawn counts");
        foreach(var point in rein["points"]!){
            var s=b.LedgerSpawns[(int)point["id"]!];
            Need((bool)point["warned"]! == s.Warned && At(point["at"],s.Cell),"warning");
            if(!(bool)rein["active"]!)continue;
            object[] args={s,new Pos()};
            bool ok=(bool)typeof(Battle).GetMethod("SpawnSpot",inst)!.Invoke(b,args)!;
            Need(ok ? At(point["possible_landing_now"],(Pos)args[1]) :
                point["possible_landing_now"]!.Type==JTokenType.Null,"spawn cell vs native");
            landings++;
        }
    }

    void CheckMechanics(int i,RunDifficulty diff){
        void Native(Battle game,string method) => typeof(Battle).GetMethod(method,inst)!.Invoke(game,null);
        var b=New(i,diff);
        Need(b.HasCrowbar && b.Player.UtilityCrowbar && b.PryTool()==2 && b.MyHand(0)?.Weapon==null &&
            b.WeaponInHand(1).TwoHanded && b.MyHand(1).Loaded==20,"utility slot");
        var selected=Data(Call("LedgerSelection","CaptureForHand",b,1));
        Need((int)selected["player"]!["selected_hand"]! == 1,"selected hand");
        foreach(int chance in new[]{50,0,100}){
            b=New(i,diff);
            Need(b.ShutterPryChance==50 && b.Cfg.ShutterPryCost==2,"original pry config");
            b.Cfg.ShutterPryChance=chance; // Isolated test battles exercise both RNG endpoints.
            var door=b.Doors.First(d=>!d.Open);
            b.Player.Pos=b.Grid.Steps.Select(step=>door.Pos+step).First(pos=>b.Grid.Walkable(pos)&&!b.IsOccupied(pos));
            int ap=b.Player.AP;
            Need(b.Apply(BattleAction.Unlock(b.Doors.IndexOf(door),true)) && b.Player.AP==ap-b.Cfg.ShutterPryCost,"native pry");
            if(chance==0)Need(!door.Open && !door.Pried,"failed pry");
            if(chance==100){
                var row=Data(Observe(b))["doors"]!.Single(d=>(int)d["id"]! == door.Id);
                Need(door.Open && door.Pried && row["start_open"]!.All(x=>(bool)x) && (bool)row["next_enemy_open"]!,"pried persistence");
            }
        }
        b=New(i,diff);
        var forecast=Data(Observe(b));
        int flip=(int)forecast["pending_flip_round"]!;
        if(flip!=0)b.LeverFlipRound=flip;
        for(int k=0;k<3;k++){
            Native(b,"LedgerCycle"); b.Round++;
            foreach(var row in forecast["doors"]!){
                var d=b.Doors.Single(door=>door.Id==(int)row["id"]!);
                Need(d.Open==(bool)row["start_open"]![k]!,"actual cycle vs forecast");
            }
            Native(b,"LedgerFlip");
            if(k==0)foreach(var row in forecast["doors"]!)
                Need(b.Doors.Single(d=>d.Id==(int)row["id"]!).Open==(bool)row["next_enemy_open"]!,"actual flip");
        }
        // Unequal lengths make a phase shift different from simply negating every future beat.
        foreach(int delay in new[]{0,1,2}) {
            b=New(i,diff);
            b.Cfg.ShutterOpenRounds=2;
            b.Cfg.ShutterClosedRounds=3;
            b.LeverFlipRound=b.Round+delay;
            var state=b.StateFingerprint();
            var rng=b.RngSig();
            CheckBoard(b,Data(Observe(b)));
            var sim=b.Clone(b.Rng.State);
            Native(sim,"LedgerFlip");
            for(int offset=1;offset<=2;offset++){
                Native(sim,"LedgerCycle"); sim.Round++; Native(sim,"LedgerFlip");
                var path=(Battle)Call("BossPressure","Forecast",b,offset);
                Need(path.Doors.Select(d=>d.Open).SequenceEqual(sim.Doors.Select(d=>d.Open)),
                    $"path forecast vs actual enemies, delay={delay} offset={offset}");
            }
            Need(b.StateFingerprint()==state && b.RngSig()==rng,"forecast changed live battle");
        }
        b=New(i,diff);
        var busy=b.Doors.First(d=>d.Open);
        b.Player.Pos=busy.Pos; b.LeverFlipRound=b.Round;
        var occupied=Data(Observe(b))["doors"]!.Single(d=>(int)d["id"]! == busy.Id);
        Native(b,"LedgerFlip");
        Need((bool)occupied["busy_now"]! && busy.Open && (bool)occupied["current_enemy_open"]!,"occupied flip");
        b.Player.Pos=b.Entry;
        for(int k=0;k<3;k++){
            Native(b,"LedgerCycle"); b.Round++;
            Need(busy.Open==(bool)occupied["start_open"]![k]!,"blocked flip changed phase");
        }
        b=New(i,diff);
        var rein=Data(Observe(b))["reinforcements"]!;
        if(diff==RunDifficulty.Normal){
            Need(b.LedgerSpawns.Count==0 && !(bool)rein["active"]! && !rein["conditional_windows"]!.Any(),"no normal spawns");
            return;
        }
        var window=rein["conditional_windows"]!.First!;
        var source=b.LedgerSpawns[(int)window["point"]!];
        b.Round=(int)window["warning_round"]!;
        Native(b,"LedgerSpawnTick");
        Need(source.Warned==(b.LedgerSoldiers<b.Cfg.LedgerSpawnCap),"cap at warning");
        if(!source.Warned){
            Down(b,b.Units.First(u=>!u.IsAlly&&!u.LedgerBoss)); Native(b,"LedgerSpawnTick");
        }
        Need(source.Warned,"warning not raised");
        b.Player.Pos=source.Cell;
        var data=Data(Observe(b));
        CheckBoard(b,data);
        var queued=data["reinforcements"]!["points"]!.Single(s=>(bool)s["warned"]!);
        Need((int)queued["arrival_round"]! ==(int)window["arrival_round"]! && !At(queued["possible_landing_now"],source.Cell),"warning timing");
        b.Round++; Native(b,"LedgerSpawnTick");
        Need(!source.Warned && b.LedgerSpawned==1 && At(queued["possible_landing_now"],b.Units.Last().Pos)
            && b.Units.Last().Def==EnemyDefs.CartelMelee,"actual arrival");
        b.LedgerSpawned=b.Cfg.LedgerSpawnMax;
        Need(!(bool)Data(Observe(b))["reinforcements"]!["active"]!,"budget exhausted");
    }
    void CheckRecovery() {
        var b=New(0,RunDifficulty.Master);
        Need(b.Apply(BattleAction.Move(new Pos(2,8))),"first logged move");
        var sig=b.RngSig(); var state=b.StateFingerprint();
        var full=Observe(b);
        var api=T("LedgerSelection").GetMethod("Prepare",stat)!;
        var factoryType=api.GetParameters()[1].ParameterType;
        var fail=System.Linq.Expressions.Expression.Lambda(factoryType,
            System.Linq.Expressions.Expression.Throw(System.Linq.Expressions.Expression.New(typeof(InvalidOperationException)),T("TacticalBoard"))).Compile();
        int recovered=0;string stage="";
        object[] input={b,fail,true,(Action<string>)(s=>stage=s),(Action<Exception>)(e=>recovered++),null!};
        var basic=api.Invoke(null,input)!;
        var payload=JObject.Parse(System.Text.Encoding.UTF8.GetString((byte[])input[5]));
        var recoveredData=JObject.Parse((string)payload["messages"]![1]!["content"]!);
        Need(stage=="编码基础棋盘" && recovered==1 &&
            Data(full)["next_cards"]!.Select(c=>(string)c["card_id"]!).SequenceEqual(recoveredData["next_cards"]!.Select(c=>(string)c["card_id"]!)) &&
            At(recoveredData["player"]!["at"],b.Player.Pos),"fallback did not preserve legal choices");
        Need(Picks(Offline(basic)).Count>0 && b.RngSig()==sig && b.StateFingerprint()==state,"fallback mutated");
        Need(!(bool)Call("Director","ValidKeyText","invalid\u200Bvalue") && !(bool)Call("Director","ValidKeyText","bad\r\nheader") &&
            (bool)Call("Director","ValidKeyText","visible-ascii"),"credential control characters");
        Need(!((string)Call("Director","LedgerFailure","设置认证头",new InvalidOperationException("private_marker"))).Contains("private_marker"),"log privacy");
        var ids=Data(full)["next_cards"]!.GroupBy(x=>(int)x["unit_id"]!).ToArray();
        string first=(string)ids[0].First()["card_id"]!;
        string alt=(string)ids[0].Skip(1).First()["card_id"]!;
        string foreign=(string)ids[1].First()["card_id"]!;
        var fake=Read(full,new JObject{["card_ids"]=new JArray(first),["backup_card_ids"]=new JArray(first,foreign,alt,alt,"invalid")})!;
        Need(Get<Dictionary<int,CardKind>>(fake,"BackupCards").Count==0,"invalid/duplicate/cross-unit backups");
        var ready=Call("LedgerSelection","Project",b,1);
        Need(Data(ready)["next_cards"]!.Any() && b.StateFingerprint()==state && b.RngSig()==sig,"logged opener lost");
        var buf=(byte[])Call("DeepSeekRequest","BuildPayload",T("LedgerSelection").GetField("Instruction",stat)!.GetRawConstantValue()!,Get<object>(ready,"Data"),896);
        var encoded=JObject.Parse(System.Text.Encoding.UTF8.GetString(buf));
        Need(((string)encoded["messages"]![0]!["content"]!).Contains("backup_card_ids") &&
            JObject.Parse((string)encoded["messages"]![1]!["content"]!)["doors"]!.Count()==12,"projected request format");
        Console.WriteLine("PASS simulated InvalidOperationException, same legal pool, real serialized fallback, header guard and diagnostic privacy");
    }
    CheckRecovery();

    void Compare(bool project) {
        int decisions=0, primary=0, backup=0, end=0, missing=0, skipped=0, filtered=0;
        foreach(var diff in new[]{RunDifficulty.Normal,RunDifficulty.Expert,RunDifficulty.Master})
        foreach(int i in new[]{0,1})
        for(int test=0;test<10;test++){
            var b=New(i,diff);
            if(test%2==1) {
                var walk=b.Grid.Steps.Select(d=>b.Player.Pos+d).First(p=>b.Grid.InBounds(p)&&b.Grid.Walkable(p)&&!b.IsOccupied(p));
                Need(b.Apply(BattleAction.Move(walk)),"player movement");
            }
            if(test==6 && diff!=RunDifficulty.Normal)Down(b,b.Units.First(u=>!u.IsAlly&&!u.LedgerBoss));
            for(int round=1;round<=10 && !b.IsOver && !b.Cleared;round++){
                int start=b.Round;
                var sig=b.RngSig();var state=b.StateFingerprint();
                string before=b.StateText();
                var current=Observe(b);
                var snap=project ? Call("LedgerSelection","Project",b,1) : current;
                if(sig!=b.RngSig() || state!=b.StateFingerprint()){
                    var after=b.StateText();int k=0;while(k<Math.Min(before.Length,after.Length)&&before[k]==after[k])k++;
                    throw new Exception($"projection altered actual battle {i} {test} {round} rng={sig!=b.RngSig()} at {k}: {string.Concat(before.Skip(Math.Max(0,k-68)).Take(115))} -> {string.Concat(after.Skip(Math.Max(0,k-68)).Take(115))}");
                }
                int n=Get<System.Collections.IList>(snap,"Offers").Count;
                filtered+=Get<System.Collections.IList>(current,"Offers").Count-n;
                if(n==0){skipped++;Advance(b,null);continue;}
                var old=Data(current)["next_cards"]!.Select(c=>c["card_id"]!.ToString()).ToHashSet();
                var pool=Data(snap)["next_cards"]!;
                Need(pool.All(c=>old.Contains(c["card_id"]!.ToString())),"added card in preview");
                var ids=new JArray();var alternatives=new JArray();
                foreach(var g in pool.GroupBy(c=>(int)c["unit_id"]!)){
                    string[] options=g.Select(c=>c["card_id"]!.ToString()).ToArray();
                    string pick=options.FirstOrDefault(k=>k.EndsWith(":CartelBinge")||k.EndsWith(":CartelInject"))??options[(round+test)%options.Length];
                    ids.Add(pick);
                    var other=options.FirstOrDefault(k=>k!=pick&&!k.EndsWith(":CartelBinge"));
                    if(project && other!=null)alternatives.Add(other);
                }
                var orders=Read(snap,new JObject{["card_ids"]=ids,["backup_card_ids"]=alternatives})!;
                var plan=Plan(b,orders);
                var backups=Get<Dictionary<int,CardKind>>(orders,"BackupCards");
                Set(plan,"BackupCards",backups);
                Advance(b,plan);
                if(b.Round!=start+1){end+=ids.Count;continue;}
                decisions+=ids.Count;
                object[] report={plan,0};
                Call("LedgerSelection","Report",report);
                int observed=0;
                foreach(var pair in Picks(orders)){
                    var actor=b.Find(pair.Key);
                    if((bool)Call("LedgerSelection","Adopted",plan,actor,pair.Value)){primary++;observed++;}
                    else if(backups.TryGetValue(pair.Key,out var alt) && (bool)Call("LedgerSelection","Adopted",plan,actor,alt)){backup++;observed++;}
                    else missing++;
                }
                Need(observed==(int)report[1],"incorrect report");
            }
        }
        Console.WriteLine($"COMPARE project={project} decisions={decisions} primary={primary} backup={backup} failed={missing} noNext={end} turnsWithoutChoice={skipped} filtered={filtered}");
        Need(decisions>300 && primary+backup+missing==decisions && (!project || (filtered>0 && backup>0 && missing*10<decisions)),"projection never active or too few choices");
    }
    void CheckActions(){
        int attempts=0, landed=0, changed=0, fixedCount=0, only=0, errors=0;
        var byKind=new Dictionary<string,int>();
        foreach(var diff in new[]{RunDifficulty.Normal,RunDifficulty.Expert,RunDifficulty.Master})
        foreach(int map in new[]{0,1}){
            var b=New(map,diff);
            for(int r=0;r<14 && !b.Cleared && !b.IsOver;r++){
                var hash=b.StateFingerprint(); var rng=b.RngSig();
                var s=Call("LedgerSelection","Project",b,1);
                Need(hash==b.StateFingerprint() && rng==b.RngSig(),"action projection changed board");
                errors+=Get<int>(s,"PreviewErrors");
                var offlineOrder=Offline(s);
                if(offlineOrder==null){Advance(b,null); continue;}
                var data=Data(s);
                fixedCount+=data["fixed_previews"]!.Count();
                var sets=data["current_actions"]!.ToArray();
                foreach(var set in sets){
                    var options=set["options"]!.ToArray();
                    string id=(string)options[0]["action_id"]!;
                    Need(options.Length>=2 && options.Length<=12,"candidate count");
                    Need(Read(s,new JObject{["action_ids"]=new JArray(id,id)})==null,"duplicate actor");
                    Need(Read(s,new JObject{["action_ids"]=new JArray("wrong_"+id)})==null,"unknown action");
                    var single=Read(s,new JObject{["action_ids"]=new JArray(id),["moves"]=new JArray(1,2)})!;
                    Need(single!=null && Picks(single).Count==0 && Get<System.Collections.IDictionary>(single,"Actions").Count==1,"action-only parse");
                }
                if(sets.Length>0 && r%3==0){Picks(offlineOrder).Clear();only++;}
                var plan=Plan(b,offlineOrder);
                Advance(b,plan);
                var current=Get<System.Collections.IDictionary>(plan,"Current");
                foreach(object o in current.Values){
                    attempts++;
                    var set=Get<object>(o,"Set");
                    var kind=Get<Intent>(set,"Announced").Kind.ToString();
                    if(!Get<bool>(o,"Success")){
                        Console.WriteLine("MISS "+kind+" "+Get<string>(o,"Reason"));continue;
                    }
                    landed++;
                    byKind[kind]=byKind.GetValueOrDefault(kind)+1;
                    var used=Get<object>(o,"Used");
                    Need(Get<Pos>(used,"At")==Get<Pos>(o,"Actual"),"landing mismatch");
                    if(!Get<bool>(used,"Native"))changed++;
                }
            }
        }
        Console.WriteLine($"ACTION confirmed={landed}/{attempts} nonNative={changed} fixed={fixedCount} actionOnly={only} errors={errors} "+string.Join(",",byKind));
        Need(changed>0 && fixedCount>0 && only>0 && errors==0 && byKind.ContainsKey("Pursue") && byKind.ContainsKey("Reposition") && byKind.ContainsKey("LockOn"),"actions missing");
    }
    void CheckSupport(){
        (Battle b,Unit medic) Scene(){
            var b=New(0,RunDifficulty.Master);
            var team=b.Units.Where(u=>u.Cards!=null && Battle.IsCartel(u.Kind)).ToArray();
            var medic=team.First(u=>b.DeckList(u).Contains(CardKind.CartelInject));
            var allies=team.Where(u=>u!=medic).ToArray();
            var floor=Enumerable.Range(0,b.Grid.W*b.Grid.H).Select(i=>b.Grid.At(i)).Where(p=>b.Grid.Walkable(p)&&!b.IsOccupied(p)).ToArray();
            var spots=floor.Select(p=>new {p,open=b.Grid.Flood(p,q=>b.IsOccupied(q),1,null)})
                .Where(x=>x.open.Count(d=>d==1)>=3 && b.Grid.Adjacent(x.p,medic.Pos)).ToArray();
            var spot=spots.FirstOrDefault();
            if(spot==null)throw new Exception("test geometry");
            medic.Pos=spot.p;
            var near=Enumerable.Range(0,spot.open.Length).Where(i=>spot.open[i]==1).Select(i=>b.Grid.At(i)).ToArray();
            allies[0].Pos=near[0]; allies[1].Pos=near[1];
            foreach(var a in allies){a.StunTurns=2; a.Cards.NumbUntil=0;}
            medic.Cards.Drawn=(int)CardKind.CartelInject;
            medic.Cards.DrawnRound=b.Round;
            typeof(Battle).GetMethod("ApplyCard",inst)!.Invoke(b,new object[]{medic,CardKind.CartelInject,new HashSet<int>()});
            return (b,medic);
        }
        foreach(var mode in new[]{"first","backup","lost","stale","elsewhere","disabled"}){
            var (b,medic)=Scene();
            var s=Call("LedgerSelection","Project",b,1);
            Get<System.Collections.IList>(s,"Offers").Clear();
            var boardData=Data(s); ((JArray)boardData["next_cards"]!).Clear(); Set(s,"Data",boardData);
            var api=T("LedgerSelection").GetMethod("Prepare",stat)!;
            var factory=System.Linq.Expressions.Expression.Lambda(api.GetParameters()[1].ParameterType,
                System.Linq.Expressions.Expression.Constant(s)).Compile();
            object[] input={b,factory,true,(Action<string>)(_=>{}),(Action<Exception>)(e=>throw e),null!};
            Need(api.Invoke(null,input)==s,"action only board");
            var body=JObject.Parse(System.Text.Encoding.UTF8.GetString((byte[])input[5]));
            var wire=JObject.Parse((string)body["messages"]![1]!["content"]!);
            Need(!wire["next_cards"]!.Any() && ((string)body["messages"]![0]!["content"]!).Contains("backup_action_ids"),"action-only payload");
            var set=wire["current_actions"]!.Single(a=>(int)a["unit_id"]! == medic.Id);
            var options=set["options"]!.ToArray();
            var native=options.Single(o=>(bool)o["native"]!);
            var other=options.First(o=>(int)o["support_target"]! != (int)native["support_target"]!);
            var reply=new JObject{["action_ids"]=new JArray((string)other["action_id"]!),
                ["backup_action_ids"]=new JArray((string)native["action_id"]!)};
            var answer=Read(s,reply)!;
            var plan=Plan(b,answer);
            var current=Get<System.Collections.IDictionary>(plan,"Current")[medic.Id]!;
            void Change(Battle x){
                if(mode=="backup"||mode=="lost")x.Find((int)other["support_target"]!).Cards.NumbUntil=x.Round+5;
                if(mode=="lost")x.Find((int)native["support_target"]!).Cards.NumbUntil=x.Round+5;
            }
            Change(b);
            if(mode=="stale")Set(plan,"Round",b.Round+2);
            if(mode=="elsewhere")Set(plan,"Battle",Scene().b);
            if(mode=="disabled")Set(plan,"IsFixture",false);
            Advance(b,plan);
            if(mode=="first"||mode=="backup"){
                var expected=mode=="first"?other:native;
                Need(Get<bool>(current,"Success") && b.IsNumb(b.Find((int)expected["support_target"]!)) &&
                    Get<string>(Get<object>(current,"Used"),"Id")==(string)expected["action_id"]!,"support "+mode+" "+Get<string>(current,"Reason"));
            }else{
                var control=Scene().b; Change(control); Advance(control,null);
                Need(!Get<bool>(current,"Success") && control.StateFingerprint()==b.StateFingerprint() && control.RngSig()==b.RngSig(),"support fallback "+mode);
            }
        }
        Console.WriteLine("PASS changed injection target, backup, both unavailable, stale round, wrong battle and disabled branch fallback");
    }
    void CheckLive(){
        var window=typeof(Battle).Assembly.GetType("NightRun.ChallengeWindow",true)!;
        foreach(string method in new[]{"Button","Close","Confirm"})
            Need(PatchProcessor.GetOriginalInstructions(window.GetMethod(method,stat|BindingFlags.Public)!).Any(op=>op.operand is MethodInfo m && m.DeclaringType?.Namespace=="NightRunRatDirector" && m.Name!="get_Native"),method+" native call");
        var d=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T("Director"));
        void Ui(string name)=>T("Director").GetMethod(name,inst)!.Invoke(d,null);
        Set(d,"connected",false);
        Need((bool)Call("Director","SupportedSite",Sites.CartelId) && (bool)Call("Director","SupportedSite",Sites.RatId)
            && !(bool)Call("Director","SupportedSite",Sites.ScavId),"wrong location");
        Need(!Get<bool>(d,"liveLedger") && !Get<bool>(d,"liveCards"),"default");
        void Switch(bool ledger,bool value,bool commit){
            Set(d,"challengeLedger",ledger); Set(d,"challengeDraft",value);
            if(commit)Ui("ConfirmChallenge");Ui("DiscardChallenge");
        }
        Switch(true,true,false); Need(!Get<bool>(d,"liveLedger"),"cancel ledger");
        Switch(true,true,true); Need(Get<bool>(d,"liveLedger")&&!Get<bool>(d,"liveCards"),"ledger enabled rat");
        Switch(false,true,true); Switch(true,false,false);
        Need(Get<bool>(d,"liveLedger")&&Get<bool>(d,"liveCards"),"cross-site draft");
        Switch(true,false,true); Need(!Get<bool>(d,"liveLedger")&&Get<bool>(d,"liveCards"),"disable ledger");
        var fixture=New(0,RunDifficulty.Expert);
        bool Gate(string site,bool boss,Battle current)=>(bool)Call("Director","MatchesLiveRoom",fixture,site,boss,current);
        Need(Gate(Sites.CartelId,true,fixture)&&!Gate(Sites.RatId,true,fixture)&&!Gate(Sites.CartelId,false,fixture)
            &&!Gate(Sites.CartelId,true,New(0,RunDifficulty.Expert)),"live gate");
        // ModReflect requires the live Unity loader. Exercise both sides of its
        // boundary independently with the real route and node field types.
        var session=typeof(Battle).Assembly.GetType("NightRun.RunSession",true)!;
        Need(session.GetField("_route",stat)!.FieldType==typeof(Route) && session.GetField("_node",stat)!.FieldType==typeof(RouteNode)
            && session.GetProperty("Current",stat|BindingFlags.Public)!.PropertyType==typeof(Battle)
            && session.GetProperty("Active",stat|BindingFlags.Public)!.PropertyType==typeof(bool),"RunSession API");
        bool Wants()=>(bool)T("Director").GetMethod("WantsLiveCards",inst)!.Invoke(d,new object[]{fixture})!;
        Set(d,"connected",true);Need(!Wants(),"rat toggle enabled cartel");
        Switch(true,true,true);Need(Wants(),"ledger toggle ignored");
        Set(d,"connected",false);Need(!Wants(),"key missing");
        Console.WriteLine("PASS native difficulty hooks, independent switches, confirm/cancel, site, boss and battle guards");
        int tapes=0, vanilla=0, steps=0, directed=0, moves=0, injected=0, picks=0, backups=0, solo=0, raw=0;
        foreach(var diff in new[]{RunDifficulty.Normal,RunDifficulty.Expert,RunDifficulty.Master})
        foreach(var map in Sites.CartelSite.Group("cartel_boss").Layouts.Take(2))
        for(ulong seed=0;seed<=10;seed++){
            var setup=new RoomSetup{Map=map.Map,Boss=true,SiteId=Sites.CartelId,Difficulty=diff,Switches=map.Switches,
                Reinforcements=map.Reinforcements,Loadout=new Loadout()};
            var b=new Battle(setup,new RulesConfig(),seed+1){RecordEvents=true};
            var rec=RoomRecorder.Start(b,setup,seed+1,null);
            Need(!rec.Broken,"recorder start "+rec.Error);
            var walk=b.Grid.Steps.Select(p=>p+b.Player.Pos).First(p=>b.Grid.InBounds(p)&&b.Grid.Walkable(p)&&!b.IsOccupied(p));
            Need(rec.Apply(b,BattleAction.Move(walk)),"record player move");
            int written=0;
            for(int r=0;r<10&&!b.Cleared&&!b.IsOver;r++){
                object? plan=null;
                if(seed!=0 && r!=3){
                    Call("BattleMemory","Begin",b);
                    var snapshot=Call("LedgerSelection","Project",b,1);
                    Call("BattleMemory","Attach",b,snapshot);
                    var orders=Offline(snapshot);
                    if(orders!=null){
                        var actions=Get<System.Collections.IDictionary>(orders,"Actions");
                        if(actions.Count>0 && r%4==2){Picks(orders).Clear();Get<Dictionary<int,CardKind>>(orders,"BackupCards").Clear();solo++;}
                        if(Picks(orders).Count>0 && r%4==1)actions.Clear();
                        var secondary=Get<Dictionary<int,CardKind>>(orders,"BackupCards");
                        foreach(var g in Data(snapshot)["next_cards"]!.GroupBy(c=>(int)c["unit_id"]!)){
                            if(!Picks(orders).TryGetValue(g.Key,out var primary))continue;
                            var alt=g.Select(c=>Enum.Parse<CardKind>(((string)c["card_id"]!).Split(':')[1]))
                                .FirstOrDefault(k=>k!=primary&&k!=CardKind.CartelBinge);
                            if(alt!=CardKind.None)secondary[g.Key]=alt;
                        }
                        var testPlan=Plan(b,orders);
                        Need(Call("LedgerRecording","Capture",b,testPlan)==null,"fixture leaked");
                        plan=Call("Director","MakeLedgerSchedule",b,false);
                        Set(plan,"Picks",Picks(orders));Set(plan,"Current",actions);Set(plan,"BackupCards",secondary);
                        Call("BattleMemory","Stage",b,plan,null!,orders);
                        var info=(JObject)Call("LedgerRecording","Capture",b,plan);
                        Need(info!=null,"empty record");written++;
                        backups+=info!["backup_card_ids"]!.Count()+info["alternates"]!.Count();
                        if(r==0 && seed==1){
                            var bad=(JObject)info.DeepClone();bad["round"]=99;
                            void Reject(JObject obj){
                                try{Call("LedgerRecording","Restore",b,obj);}
                                catch(TargetInvocationException e) when(e.InnerException is InvalidOperationException){return;}
                                throw new Exception("bad replay accepted");
                            }
                            Reject(bad);bad=(JObject)info.DeepClone();bad["actions"]=new JArray("unknown");Reject(bad);
                        }
                    }
                }
                slot.SetValue(null,plan);
                try{Need(rec.Apply(b,BattleAction.EndTurn())&&!rec.Broken,"record failure "+rec.Error);}
                finally{slot.SetValue(null,null);}
                if(plan==null){raw++;continue;}
                directed++;
                picks+=Get<Dictionary<int,CardKind>>(plan,"Applied").Count;
                foreach(object a in Get<System.Collections.IDictionary>(plan,"Current").Values){
                    if(!Get<bool>(a,"Success"))continue;
                    moves++;
                    if(Get<Intent>(Get<object>(a,"Set"),"Announced").Card==CardKind.CartelInject)injected++;
                }
            }
            string tape=rec.Finish(b,null);
            var recorded=JObject.Parse(tape)["steps"]!.Where(t=>t["a"]!=null).Select(t=>t["a"]!).ToArray();
            Need(recorded[0]["ledger_director_v1"]==null && recorded.Count(t=>t["ledger_director_v1"]!=null)==written &&
                !tape.Contains("rat_director_v1")&&!tape.Contains("DeepSeek")&&!tape.Contains("current_actions")&&!tape.Contains("Authorization")&&!tape.Contains("battle_memory")&&!tape.Contains("boss_strategy"),"record leakage");
            if(seed==0){Need(written==0,"vanilla changed");vanilla++;}else{Need(written>0,"silent AI");tapes++;}
            var replay=RoomReplay.Run(tape,null);
            Need(replay.Ok && replay.Matched==replay.Steps,$"replay {diff} seed={seed+1} {replay.Matched}/{replay.Steps} {replay.FailStep} {replay.FailWhat} {replay.Expected} vs {replay.Actual} {replay.Error}");
            Need(slot.GetValue(null)==null,"playback scope leaked");steps+=replay.Matched;
        }
        Console.WriteLine($"PASS LEDGER tapes={tapes} vanilla={vanilla} matchedSteps={steps} directed={directed} nativeTurns={raw} actions={moves} injections={injected} draws={picks} backups={backups} actionsOnly={solo}");
        Need(tapes==60 && vanilla==6 && moves>0 && picks>0 && backups>0 && solo>0,"replay coverage");
    }
    void CheckPressureGuards(){
        var b=New(0,RunDifficulty.Master);
        Need(b.Apply(BattleAction.Move(new Pos(2,8))),"player action");
        Call("BattleMemory","Begin",b);
        var m=Call("BattleMemory","Get",b);
        Set(m,"NoAttack",4);
        var snap=Call("LedgerSelection","Project",b,1);
        Call("BattleMemory","Attach",b,snap);
        var buf=(byte[])Call("DeepSeekRequest","BuildPayload",T("LedgerSelection").GetField("Instruction",stat)!.GetRawConstantValue()!,Get<object>(snap,"Data"),1152);
        var encoded=JObject.Parse(System.Text.Encoding.UTF8.GetString(buf));
        var board=JObject.Parse((string)encoded["messages"]![1]!["content"]!);
        Need((bool)board["boss_strategy"]!["require_progress"]! &&
             board["battle_memory"]!["current_player_actions"]!.Any(x=>(string?)x=="move") &&
             ((string)encoded["messages"]![0]!["content"]!).Contains("battle_memory"),"memory payload");
        Need(Read(snap,new JObject{["card_ids"]=new JArray("invalid"),["plan"]="invalid"})==null,"invented order");
        b.LedgerBoss.Hp=Math.Max(1,b.LedgerBoss.MaxHp/3);
        var protect=Data(Call("LedgerSelection","Project",b,1))["boss_strategy"]!;
        Need(!(bool)protect["require_progress"]! && (bool)protect["protect_low_hp"]!,"low health");
        b.LedgerBoss.Hp=b.LedgerBoss.MaxHp;
        Set(m,"NoAttack",0);
        foreach(var x in b.Units.Where(x=>x!=b.Player && !x.LedgerBoss && Battle.IsCartel(x.Kind)).Skip(2))x.Down=true;
        var support=Data(Call("LedgerSelection","Project",b,1))["boss_strategy"]!;
        Need((bool)support["prioritize_contact"]! && !(bool)support["require_progress"]!,"limited team");
        Console.WriteLine("PASS actual encoded memory, player actions, invalid order, 4-round pressure, low HP, small team");
    }
    void CheckCommands(){
        var ordered=typeof(Battle).GetProperty("OrderedDoor");
        if(ordered==null)return;
        foreach(var diff in new[]{RunDifficulty.Expert,RunDifficulty.Master})
        foreach(int delay in new[]{0,1,2}){
            var b=New(0,diff);
            var boss=b.LedgerBoss;
            var door=b.Doors.First(d=>!d.Open && d.Beat);
            b.Cfg.ShutterOpenRounds=2;
            b.Cfg.ShutterClosedRounds=3;
            b.LeverFlipRound=b.Round+delay;
            boss.Intent=new Intent{Kind=Enum.Parse<IntentKind>("OpenDoor"),Card=Enum.Parse<CardKind>("CartelOpen"),Dest=door.Pos};
            Need(ReferenceEquals(ordered.GetValue(b),door),"native opening not active");
            var state=b.StateFingerprint();var rng=b.RngSig();
            var data=Data(Observe(b));
            Need(data["doors"]!.Single(d=>(bool)d["ordered_open"]!)["id"]!.Value<int>()==door.Id,"ordered door missing");
            CheckBoard(b,data);
            var sim=b.Clone(b.Rng.State);
            void Tick(string name)=>typeof(Battle).GetMethod(name,inst)!.Invoke(sim,null);
            Tick("LedgerFlip");Tick("LedgerOrderedOpen");
            for(int offset=1;offset<=2;offset++){
                Tick("LedgerCycle");sim.Round++;Tick("LedgerFlip");
                var path=(Battle)Call("BossPressure","Forecast",b,offset);
                Need(path.Doors.Select(d=>d.Open).SequenceEqual(sim.Doors.Select(d=>d.Open)),"ordered path");
            }
            Need(state==b.StateFingerprint()&&rng==b.RngSig(),"command forecast changed battle");
            boss.StunTurns=1;
            Need(!Data(Observe(b))["doors"]!.Any(d=>(bool)d["ordered_open"]!),"stun must cancel order");
            boss.StunTurns=0;
            door.Pried=door.Open=true;
            Need(!Data(Observe(b))["doors"]!.Any(d=>(bool)d["ordered_open"]!),"pried door ordered");
            boss.Intent=new Intent{Kind=Enum.Parse<IntentKind>("Push"),Card=Enum.Parse<CardKind>("CartelPush")};
            var pushed=Data(Observe(b))["actors"]!;
            Need(pushed.Any(x=>(int)x["push_bonus"]!>0),"no guard bonus");
            foreach(var row in pushed){
                var actor=b.Find((int)row["unit_id"]!);
                Need((int)row["push_bonus"]! == (int)typeof(Battle).GetMethod("LedgerPushBonus")!.Invoke(b,new object[]{actor})!,"wrong bonus");
            }
            boss.StunTurns=1;
            Need(Data(Observe(b))["actors"]!.All(x=>(int)x["push_bonus"]! == 0),"bonus after stun");
        }
        Console.WriteLine("PASS 0.3.4 orders, flip precedence, path, pry, stun, push, RNG isolation (6 scenarios)");
    }
    CheckCommands();
    CheckPressureGuards();
    void CheckMemory(){
        var b=New(0,RunDifficulty.Master);
        b.Player.Hp=9999;
        var isolated=New(0,RunDifficulty.Master);
        var leader=b.LedgerBoss;
        int scored=0,changed=0;
        for(int i=0;i<9;i++){
            Call("BattleMemory","Begin",b);
            var state=b.StateFingerprint(); var rng=b.RngSig();
            var snap=Call("LedgerSelection","Project",b,1);
            Call("BattleMemory","Attach",b,snap);
            Need(b.StateFingerprint()==state && rng==b.RngSig(),"projection changed live state");
            Need(Call("BattleMemory","Get",isolated)==null,"session crossed battles");
            var data=Data(snap);
            var mem=data["battle_memory"]!;
            Need((int)mem["completed_rounds"]! == i && mem["recent"]!.Count()==Math.Min(i,5) &&
                (int)mem["older_rounds"]! == Math.Max(0,i-5),"history count");
            if(i>0 && i<7)Need((string?)mem["strategy"]!["goal"]=="追击","plan lost");
            if(i>=7)Need(mem["strategy"]!["goal"]!.Type==JTokenType.Null,"plan not abandoned");
            if(i>0) Need((int)mem["recent"]!.Last!["round"]! == b.Round-1,"wrong turn");
            var actions=data["current_actions"]!.Where(x=>(int)x["unit_id"]! == leader.Id);
            foreach(var a in actions)foreach(var opt in a["options"]!){
                Need(opt["pressure_score"]!=null && opt["contact_in_two"]!=null,"no forecast");
                scored++;
            }
            // Deliberately submit an offered support order under pressure on 0.3.4.
            var ids=data["next_cards"]!.GroupBy(c=>(int)c["unit_id"]!).Select(g=>
                (string)(i==3 && g.Key==leader.Id ? g.FirstOrDefault(x=>x["card_id"]!.ToString().EndsWith(":CartelPush"))??g.First() : g.First())["card_id"]!);
            var reply=new JObject{["card_ids"]=new JArray(ids),["action_ids"]=new JArray(data["current_actions"]!.Select(x=>x["options"]!.First!["action_id"])),
                ["intent"]="推进",["goal"]="追击",["plan"]="门开后前进",["review"]=i==6?"abandon":"replace"};
            var orders=i==2 || i>=7 ? Offline(snap) : Read(snap,reply)!;
            var plan=Plan(b,orders);
            Set(plan,"BackupCards",Get<object>(orders,"BackupCards"));
            Call("BattleMemory","Stage",b,plan,null!,orders);
            var correction=Get<string>(orders,"Adjustment");
            if(!string.IsNullOrEmpty(correction)) changed++;
            Console.WriteLine($"MEM {i+1} {leader.Pos} {leader.Intent.Card} idle={mem["boss_no_attack"]} mode={data["boss_strategy"]!["mode"]} correction={correction} bossOptions={string.Join(",",data["next_cards"]!.Where(c=>(int)c["unit_id"]! == leader.Id).Select(x=>x["name"]))}");
            Advance(b,plan);
        }
        Need(scored>0 && changed>0,"no pressure decisions");
        Call("BattleMemory","Forget",b);
        Need(Call("BattleMemory","Get",b)==null,"memory survived close");
        Console.WriteLine($"PASS rolling history, isolation, actual outcomes, plan fallback/abandon, scored={scored} corrections={changed}");
    }
    void CheckPressurePairs(){
        foreach(bool active in new[]{false,true}){
            int attacks=0,acted=0,departed=0,walks=0,redirects=0,count=0,turns=0;
            foreach(var map in Sites.CartelSite.Group("cartel_boss").Layouts.Take(2))
            for(ulong seed=1;seed<=10;seed++){
                var rs=new RoomSetup{Map=map.Map,Boss=true,SiteId=Sites.CartelId,Difficulty=RunDifficulty.Master,
                    Switches=map.Switches,Reinforcements=map.Reinforcements,Loadout=new Loadout()};
                var b=new Battle(rs,new RulesConfig(),seed){RecordEvents=true};
                b.Player.Hp=9999;
                var boss=b.LedgerBoss;
                int Room(Pos p)=>Ledger.RoomOf(b.Grid.W,b.Grid.H,p);
                int initial=Room(boss.Pos);
                count++;bool left=false,engaged=false;
                for(int i=0;i<18&&!b.Cleared&&!b.IsOver;i++){
                    var from=boss.Pos;
                    if(active)Call("BattleMemory","Begin",b);
                    var snap=Call("LedgerSelection","Project",b,1);
                    var o=Offline(snap);
                    object? plan=null;
                    if(o!=null){
                        if(Get<string>(o,"Adjustment")!=null)redirects++;
                        plan=Plan(b,o);
                        Set(plan,"BackupCards",Get<object>(o,"BackupCards"));
                        if(active)Call("BattleMemory","Stage",b,plan,null!,o);
                    }
                    int start=b.Events.Count;
                    Advance(b,plan);
                    var events=b.Events.Skip(start).Where(e=>e.UnitId==boss.Id);
                    bool attacked=events.Any(e=>e.Type==EventType.EnemyShotHit || e.Type==EventType.EnemyShotMiss ||
                        e.Type==EventType.EnemyHit || e.Type==EventType.EnemyMiss || e.Type==EventType.ShotgunBlast || e.Type==EventType.EnemyThrown);
                    if(attacked){attacks++;engaged=true;}
                    if(active&&!b.Cleared&&!b.IsOver)
                        Need((Get<int>(Call("BattleMemory","Get",b),"NoAttack")==0)==attacked,"attack tracking");
                    if(boss.Pos!=from)walks++;
                    if(Room(boss.Pos)>=0 && Room(boss.Pos)!=initial)left=true;
                    turns++;
                }
                if(engaged)acted++;
                if(left)departed++;
            }
            Console.WriteLine($"PAIRS policy={active} battles={count} turns={turns} moved={walks} left={departed} engagement={acted} attackRounds={attacks} adjustments={redirects}");
        }
    }
    CheckPressurePairs();
    CheckMemory();
    CheckLive();
    CheckSupport();
    CheckActions();
    Compare(false);
    Compare(true);
    int total=0,turns=0,requested=0,intercept=0,adopted=0,refills=0,lever=0,afterBoss=0,offline=0,inject=0,forced=0;
    var realDecks = new HashSet<string>();
    foreach(var diff in new[]{RunDifficulty.Normal,RunDifficulty.Expert,RunDifficulty.Master})
    foreach(int i in new[]{0,1}){
        CheckMechanics(i,diff);
        var ctrl=New(i,diff); var b=New(i,diff);
        Need(b.LedgerRoom && b.Boss && b.Difficulty==diff && b.Player.Pos==new Pos(0,i==0?9:1) &&
            b.LedgerSoldiers==(diff==RunDifficulty.Normal?2:5) && b.LedgerBoss.Hp==(diff==RunDifficulty.Normal?80:diff==RunDifficulty.Expert?150:230),"wrong setup");
        Need(b.MyHand(1).Loaded==20 && b.RecordEvents && b.Doors.Count==12,"equipment or events");
        var snap=Observe(b);
        var cards=(JArray)Data(snap)["next_cards"]!;
        var a=cards.GroupBy(k=>(int)k["unit_id"]!).Select(g=>g.First()["card_id"]!.Value<string>()!).ToArray();
        Need(a.Length>1 && Read(snap,new JObject{["moves"]=new JArray()})==null &&
            Read(snap,new JObject{["card_ids"]=new JArray("1:RatFlank","0:CartelLever")})==null,"invalid accepted");
        var partial=Read(snap,new JObject{["card_ids"]=new JArray(a[0],a[0],a[1],"X"),["moves"]=new JArray(new JObject()),["devours"]=new JArray(new JObject())});
        Need(partial!=null && Picks(partial).Count==1 && Get<System.Collections.IDictionary>(partial,"Landings").Count==0 && Get<System.Collections.IDictionary>(partial,"Devours").Count==0,"partial decision");
        Need(b.StateFingerprint()==ctrl.StateFingerprint() && b.RngSig()==ctrl.RngSig(),"capture changed opener");
        Advance(ctrl,null); Advance(b,null);
        Need(b.StateFingerprint()==ctrl.StateFingerprint() && b.RngSig()==ctrl.RngSig(),"native fallback mismatch");
        foreach(var reason in new[]{"room","round","player","unscoped","wrong_branch"}){
            b=New(i,diff);var fresh=New(i,diff);var stale=Plan(b,Offline(Observe(b)));
            if(reason=="room")Set(stale,"Battle",fresh);
            if(reason=="round")Set(stale,"Round",3);
            if(reason=="player")Set(stale,"PlayerAt",new Pos(-1,-1));
            if(reason=="unscoped")Set(stale,"IsFixture",false);
            if(reason=="wrong_branch")Set(stale,"Origin",Enum.Parse(T("LedgerOrigin"),"None"));
            Advance(b,stale);Advance(fresh,null);
            Need(Get<Dictionary<int,CardKind>>(stale,"Applied").Count==0 && b.StateFingerprint()==fresh.StateFingerprint() && b.RngSig()==fresh.RngSig(),"stale "+reason);
        }
        b=New(i,diff);Down(b,b.LedgerBoss);
        Need(b.LedgerOpen && !b.Cleared && b.Doors.All(d=>d.Open),"boss transition");
        var post=Observe(b);
        Need(Data(post)["next_cards"]!.All(c=>!c["card_id"]!.ToString().EndsWith(":CartelLever")),"lever after boss");
        Need(!(bool)Data(post)["reinforcements"]!["active"]! && !Data(post)["reinforcements"]!["conditional_windows"]!.Any() &&
            Data(post)["doors"]!.All(d=>d["start_open"]!.All(x=>(bool)x)),"boss fall forecast");
        var next=Plan(b,Offline(post));
        Advance(b,next);afterBoss+=Get<Dictionary<int,CardKind>>(next,"Applied").Count;
        Need(Get<Dictionary<int,CardKind>>(next,"Applied").Count>0,"remaining squad ignored");
        foreach(var u in b.Units.Where(u=>!u.IsAlly&&!u.Down).ToArray())Down(b,u);
        Need(b.Cleared && Get<System.Collections.IList>(Observe(b),"Offers").Count==0,"clear still requests");
        for(int test=0;test<10;test++){
            b=New(i,diff);
            if(test%2==1){
                var walk=b.Grid.Steps.Select(d=>b.Player.Pos+d).First(p=>b.Grid.InBounds(p)&&b.Grid.Walkable(p)&&!b.IsOccupied(p));
                Need(b.Apply(BattleAction.Move(walk)),"player movement");
            }
            if(test==6 && diff!=RunDifficulty.Normal)Down(b,b.Units.First(u=>!u.IsAlly&&!u.LedgerBoss));
            for(int round=1;round<=10 && !b.IsOver && !b.Cleared;round++){
                var sig=b.RngSig(); var fingerprint=b.StateFingerprint(); int r=b.Round;
                snap=Observe(b);
                Need(b.StateFingerprint()==fingerprint && sig==b.RngSig(),"board mutated");
                if(Get<System.Collections.IList>(snap,"Offers").Count==0){Advance(b,null);continue;}
                var data=Data(snap);
                CheckBoard(b,data);
                warnings+=b.LedgerSpawns.Count(s=>s.Warned);
                int beforeSpawn=b.LedgerSpawned;
                var at=data["player"]!["at"]!;
                Need((int)at[0]! == b.Player.Pos.X && (int)at[1]! == b.Player.Pos.Y && (string)data["difficulty"]! == diff.ToString() &&
                    data["doors"]!.Count()==12 && data["terrain"]!.Count()==11,"payload");
                var pool=(JArray)data["next_cards"]!;
                foreach(var row in pool){
                    var u=b.Find((int)row["unit_id"]!);
                    var pick=Enum.Parse<CardKind>(row["card_id"]!.ToString().Split(':')[1]);
                    bool refill=(bool)row["after_native_refill"]!;
                    if(refill){ refills++; Need(!u.Cards.Pile.Any(k=>b.CanDraw(u,(CardKind)k)),"early refill"); }
                    int copies=refill?b.DeckList(u).Count(k=>k==pick):u.Cards.Pile.Count(k=>k==(int)pick);
                    Need(copies>0 && copies==(int)row["copies"]! && b.CanDraw(u,pick) && b.DeckList(u).Contains(pick) &&
                        !u.Down && !u.IsAlly && u.Cards.WindUp==0 && pick!=CardKind.CartelWeld && pick!=CardKind.CartelShutter,"illegal offer");
                    if(pick==CardKind.CartelLever)Need(u.LedgerBoss,"lever actor");
                    realDecks.Add(u.Cards.Deck.ToString());
                }
                var ids=pool.GroupBy(c=>(int)c["unit_id"]!).Select(g=>g.ElementAt((round+test)%g.Count())["card_id"]!.ToString()).ToArray();
                var response=new JObject{["card_ids"]=new JArray(ids),["intent"]="验证下一轮选牌。"};
                object order=test==0?Offline(snap):Read(snap,response)!;
                if(test==0)offline++;
                var plan=Plan(b,order);
                requested+=Picks(order).Count;
                Need(Picks(order).Count==ids.Length && b.StateFingerprint()==fingerprint,"order parse");
                Advance(b,plan);
                spawned+=b.LedgerSpawned-beforeSpawn;
                var applied=Get<Dictionary<int,CardKind>>(plan,"Applied");
                intercept+=applied.Count; turns++;
                object[] values={plan,0};
                string report=(string)Call("LedgerSelection","Report",values);
                Need(!report.Contains("鼠") && report.Split('\n').Length==ids.Length,"report");
                int count=0;
                foreach(var pair in applied){
                    var u=b.Find(pair.Key);
                    if(u.Down || b.Round!=r+1 || u.Cards.DrawnRound!=b.Round || u.Intent.Card!=pair.Value || (int)pair.Value!=u.Cards.Drawn){forced++;continue;}
                    count++;
                    if(pair.Value==CardKind.CartelLever)lever++;
                    if(pair.Value==CardKind.CartelInject){inject++;Need(report.Contains("注射药剂"),"wrong injection");}
                }
                Need(count==(int)values[1],"false adoption"); adopted+=count;
            }
            total++;
        }
        Console.WriteLine($"PASS {diff} map={i+1} roles, legal cards, stale requests, fallback, phase transition");
    }
    Console.WriteLine($"Ledger runs={total} planned={turns} offline={offline} requested={requested} intercepted={intercept} confirmed={adopted} changed={forced} refillCandidates={refills} lever={lever} inject={inject} afterBoss={afterBoss}");
    Console.WriteLine($"PASS utility pry, door cycles, flips, occupancy, warnings, redirected arrival, limits. Doors={projected} landings={landings} warned={warnings} actual new soldiers={spawned}");
    Console.WriteLine("PASS 18 asymmetric shutter schedules, current and delayed flips, two enemy path forecasts each, unchanged live board and RNG");
    Need(total==60 && realDecks.Count>=3 && adopted>0 && lever>0 && inject>0 && refills>0 && afterBoss>0,"coverage");
}

internal static class Harness {
        internal const int StandardReserve = 120;
        internal const int PiercingReserve = 60;
        internal const int NonLethalReserve = 60;

        internal static Unit FixtureActor(Battle battle) => battle.Find(4);

        internal static Loadout PeacemakerLoadout(RulesConfig config)
        {
            var gun = GunMods.Spec("smg", new[] { "mag_10mm_smg" }, config)
                ?? throw new InvalidOperationException("Missing native Peacemaker");
            gun.Care = 1000;
            gun.Condition = MeleeCondition.New;
            gun.ConditionPct = 100;
            var loadout = new Loadout { Right = HeldItem.Of(gun) };
            loadout.Ammo[AmmoKeys.Key(gun.Caliber, AmmoKind.Standard)] = StandardReserve;
            loadout.Ammo[AmmoKeys.Key(gun.Caliber, AmmoKind.Piercing)] = PiercingReserve;
            loadout.Ammo[AmmoKeys.Key(gun.Caliber, AmmoKind.NonLethal)] = NonLethalReserve;
            return loadout;
        }

        internal static Battle Create(int layoutIndex, RunDifficulty difficulty)
        {
            var layouts = Sites.CartelSite.Group("cartel_boss").Layouts;
            if (layoutIndex < 0 || layoutIndex >= layouts.Length || layoutIndex > 1 ||
                (difficulty != RunDifficulty.Normal && difficulty != RunDifficulty.Expert && difficulty != RunDifficulty.Master))
                throw new ArgumentOutOfRangeException();
            var map = layouts[layoutIndex];
            var cfg = new RulesConfig();
            var loadout = PeacemakerLoadout(cfg);
            // The utility slot and the shutter unlock action read separate native flags.
            loadout.UtilityCrowbar = true;
            loadout.Crowbar = true;
            var battle = new Battle(new RoomSetup
            {
                Map = map.Map, Boss = true, SiteId = Sites.CartelId, Difficulty = difficulty,
                Switches = map.Switches, Reinforcements = map.Reinforcements,
                Loadout = loadout
            }, cfg, 1);
            if (!battle.LedgerRoom || battle.LedgerBoss == null)
                throw new InvalidOperationException("Missing Ledger boss");
            battle.RecordEvents = true;
            return battle;
        }


}
