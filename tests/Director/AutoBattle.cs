using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

if (args.Length != 3) throw new ArgumentException("Pass the companion DLL and game Managed directory.");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string path = Path.Combine(args[1], name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
Run(args[0],ulong.Parse(args[2]));

static void Run(string dll, ulong seeds)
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
    var harmony = new Harmony("local.nightrun_rat_director.autobattle061");
    // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) harmony.CreateClassProcessor(patchType).Patch();
    var slot=T("DrawFromPatch").GetField("Schedule",stat)!;
    const BindingFlags all=stat|BindingFlags.Public;
    var night=typeof(Battle).Assembly;
    Type N(string name)=>night.GetType("NightRun."+name,true)!;
    var step=N("DevAuto").GetMethod("Step",all)!.CreateDelegate<Action<Battle>>();
    var stuck=N("DevAuto").GetField("_stuckStop",all)!;
    var gate=T("FixtureRoundGate").GetField("Defer",stat)!;
    var target=N("BattleView").GetMethod("Do",all)!;
    Need(PatchProcessor.GetOriginalInstructions(target).Any(i=>i.Calls(T("FixtureRoundGate").GetMethod("Allow",all)!)),"Missing battle gate");
    // No Unity scene or save. Keep the real auto player, developer action path and Mod gate.
    // Capture a deferred action before Unity tries to draw it. Resolve it via RoomRecorder.
    harmony.Patch(N("ProbeLog").GetMethod("Line",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("Mute")!));
    harmony.Patch(T("WhaleDialogue").GetMethod("Finish",stat)!,postfix:new HarmonyMethod(typeof(Probe).GetMethod("Capture")!));
    BattleAction? pending=null;
    gate.SetValue(null,(Func<BattleAction,bool>)(a=>{ Need(pending==null,"duplicate dispatch");pending=a;return true; }));
    Console.WriteLine($"NightRun {night.GetName().Name} / Director {mod.GetName().Version} / seeds {seeds}");
    int failures=0;
    foreach(bool preset in new[]{false,true})
    foreach(bool ledger in new[]{false,true}){
        int total=0,down=0,cleared=0,stops=0,caps=0,other=0,turns=0,orderTapes=0,lines=0,quotes=0,steps=0,replays=0,repeats=0,actionCount=0,voiced=0;
        var actions=new Dictionary<string,int>();
        var unique=new HashSet<string>();
        foreach(var level in new[]{RunDifficulty.Normal,RunDifficulty.Expert,RunDifficulty.Master})
        foreach(var map in (ledger?Sites.CartelSite.Group("cartel_boss"):Sites.Rat.Group("rat_boss")).Layouts)
        for(ulong seed=1;seed<=seeds;seed++){
            total++;
            var cfg=new RulesConfig();
            var loadout=preset ? (Loadout)Harness.PeacemakerLoadout(cfg) : new Loadout();
            if(preset && ledger) loadout.UtilityCrowbar=loadout.Crowbar=true;
            var rs=new RoomSetup{Map=map.Map,Boss=true,SiteId=ledger?Sites.CartelId:Sites.RatId,Difficulty=level,Switches=map.Switches,Reinforcements=map.Reinforcements,Loadout=loadout};
            var b=new Battle(rs,cfg,seed){RecordEvents=true};
            var rec=RoomRecorder.Start(b,rs,seed,null);
            Probe.Lines.Clear();
            stuck.SetValue(null,false);
            int count=0;
            while(!b.IsOver&&!b.BossCleared&&!b.Cleared && count<300 && b.Round<=50){
                pending=null;
                step(b);
                if((bool)stuck.GetValue(null)!) break;
                Need(pending.HasValue,"no action from DevAuto.Step");
                var act=pending!.Value;
                count++;
                var kind=act.Type.ToString();
                actions[kind]=actions.GetValueOrDefault(kind)+1;
                if(act.Type!=ActionType.EndTurn){
                    Need(rec.Apply(b,act)&&!rec.Broken,$"auto player rejected: {kind} room={ledger} seed={seed} round={b.Round} {rec.Error}");
                    actionCount++;
                    continue;
                }
                turns++;
                Call("BattleMemory","Begin",b);
                var plan=ledger?Call("Director","MakeLedgerSchedule",b,false):Call("Director","MakeSchedule",b,b.Round+1,false);
                var claims=(HashSet<int>)typeof(Battle).GetField("_claimed",inst)!.GetValue(b)!;
                var board=ledger?Call("LedgerSelection","Project",b,1):Call("TacticalBoard","Capture",b,b.Round+1,Call("CardSelection","NextOffers",b),Call("PlayerObservation","ForBoss",b,false,0),claims,null!);
                Call("BattleMemory","Attach",b,board);
                if(Get<object>(board,"Data")!=null){
                    object? movement=null;
                    object? model;
                    if(ledger) model=Offline(board);
                    else {
                        var data=JObject.FromObject(Get<object>(board,"Data"));
                        var ids=new JArray(data["next_cards"]!.GroupBy(x=>(int)x["unit_id"]!).Select(g=>g.First()["card_id"]!));
                        var reply=new JObject{["card_ids"]=ids,["moves"]=data["suggested_moves"]};
                        model=Call("DeepSeekRequest","ParseOrders",reply,board,null!);
                    }
                    if(model!=null){
                        Set(plan,"Picks",Get<object>(model,"Cards"));
                        if(ledger){
                            Set(plan,"Current",Get<object>(model,"Actions"));
                            Set(plan,"BackupCards",Get<object>(model,"BackupCards"));
                        } else {
                            movement=Call("Director","MakeSchedule",b,b.Round,false);
                            Set(movement,"Claims",claims);
                            Call("Director","StageRoundOrders",board,movement,model);
                        }
                        Call("BattleMemory","Stage",b,plan,movement!,model);
                        Call("WhaleDialogue","StageOrders",b,plan,movement!,Call("WhaleLine","Prepare",b,Get<object>(model,"Line")));
                        slot.SetValue(null,plan);
                    }
                }
                try{Need(rec.Apply(b,act)&&!rec.Broken,"end turn "+rec.Error);}
                finally{slot.SetValue(null,null);Call("MovementSelection","Forget",b);}
            }
            if(b.BossCleared||b.Cleared)cleared++;
            else if(b.Player.Down||b.Outcome==Outcome.PlayerDown)down++;
            else if((bool)stuck.GetValue(null)!)stops++;
            else if(b.IsOver)other++;
            else caps++;
            var tape=rec.Finish(b,null);
            var said=Probe.Lines.ToArray();
            if(tape.Contains(ledger?"ledger_director_v1":"rat_director_v1"))orderTapes++;
            if(said.Length>0)voiced++;
            for(int i=0;i<said.Length;i++){
                unique.Add(said[i]);
                if(said.Skip(Math.Max(0,i-5)).Take(Math.Min(5,i)).Contains(said[i])) repeats++;
            }
            lines+=said.Length;
            if(quotes++<1)Console.WriteLine("Sample "+string.Join(" / ",said));
            Probe.Lines.Clear();
            var r=RoomReplay.Run(tape,null);
            if(r.Ok&&r.Matched==r.Steps&&r.Steps==count&&SpeechMatches())replays++;
            else {
                failures++;
                Console.WriteLine($"FAIL ledger={ledger} seed={seed} diff={level} steps={count}/{r.Matched} reason={r.FailWhat} {r.Error} live={said.Length} playback={Probe.Lines.Count}");
            }
            bool SpeechMatches()=>Probe.Lines.SequenceEqual(said);
            steps+=r.Matched;
        }
        Console.WriteLine($"preset={preset} Region={(ledger?"Ledger":"Rat")} games={total} win={cleared} down={down} stopped={stops} cap={caps} other={other} directed={orderTapes} voiced={voiced} turns={turns} actions={actionCount} replayOK={replays} matchedSteps={steps} lines={lines} unique={unique.Count} repeats5={repeats}");
        Console.WriteLine(string.Join(", ",actions.Select(a=>$"{a.Key}={a.Value}")));
        Need(orderTapes>0 && voiced>0 && actionCount>0 && turns>0 && repeats==0,"coverage");
    }
    Need(failures==0,"replay mismatch");
}
public static class Probe {
    public static bool Mute()=>false;
    public static readonly List<string> Lines=new();
    public static void Capture(string? __result) { if(__result!=null) Lines.Add(__result); }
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
