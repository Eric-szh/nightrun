using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NightRun.Rules;

static class PlateTests {
    const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly string[,] Expected={
        {"light","light","light","standard"},
        {"light","light","standard","special"},
        {"standard","light","special","heavy"}
    };
    static void Need(bool ok,string label){if(!ok)throw new Exception("Plate "+label);}
    public static void CheckKit(Unit u,int d,int kind){
        string name="nightrun.plate_"+Expected[d,kind];
        Need(u.Kit!=null&&u.Kit.Pieces.Length==1&&u.Kit.Pieces[0].Id==name&&u.Kit.Pieces[0].Plate&&u.Armor==0,
             $"one plate d={d} model={kind} expected={name} got={u.Kit?.Pieces.FirstOrDefault()?.Id} flat={u.Armor}");
    }
    public static void Run(Assembly plugin,SiteDef site,RulesConfig cfg,int d){
        Type T(string name)=>plugin.GetType("NightRunRatDirector."+name,true)!;
        object Call(string t,string m,params object[] args)=>T(t).GetMethod(m,S)!.Invoke(null,args)!;
        object Native(Battle b,string m,params object[] args)=>typeof(Battle).GetMethod(m,I)!.Invoke(b,args)!;
        int Model(Battle b,Unit u)=>(int)Call("Frames","Model",b,u);
        var flags=(int[])T("HiveRates").GetField("flags",S)!.GetValue(null)!;
        var prev=flags[d];
        var pick=new ChallengePick(site.Id,d==0?Array.Empty<string>():new[]{d==1?"expert":"master"},33,false,false,true,cfg);
        foreach(var def in Challenge.All){
            if(def.IsDifficulty||def.Key==Challenge.Crowded||def.Key==Challenge.Armor||!pick.Usable(def))continue;
            if(def.MaxLevel==1){if(pick.LevelNow(def.Key)==0)pick.Toggle(def.Key);}
            else for(int i=0;i<def.MaxLevel;i++)if(!pick.Step(def.Key,1))break;
        }
        Need(pick.LevelNow("tough")==5&&pick.LevelNow("armor")==0,"native levels");
        Route Plan(bool plates,bool fast=true){
            flags[d]=plates?2:0;
            var r=Sites.Generate(site.Id,new Rng(345),0,cfg);
            RoomBudget.Assign(r,(RunDifficulty)d,cfg);
            var entries=pick.Entries();
            if(!fast)entries.Remove("fast");
            Challenge.Apply(r,entries,site,cfg);
            r.ChallengeCap=33;
            BoxLoot.Plan(r,site.Id,0,new LootTrip(),cfg,new Rng(834),null);
            Alarms.Assign(r,cfg,new Rng(834));
            return r;
        }
        RoomSetup Room(Route r,int index,int model,RoomMemory? mem=null){
            var node=r.Nodes[index];
            var rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Memory=mem,Objective=index==6?RoomObjective.Fetch:RoomObjective.Sneak};
            Challenge.Setup(r,node,rs);
            Need(rs.EnemyHpPct==200&&rs.EnemyArmored==0,"native setup");
            Call("HivePatrol","Prepare",index,rs);
            if(mem==null)Call("Frames","Trial",rs,index,834UL,model);
            else Call("Frames","Prepare",r,node,rs);
            rs.EnemyArmored=2; // Simulate stale data from a stock armor pick.
            Call("Station","Setup",r,node,rs);
            Need(rs.EnemyArmored==0&&rs.EnemyArmoredFrom==0,"no distributed plate");
            return rs;
        }
        Battle Restore(RoomSetup rs)=>new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs)),cfg,834UL){RecordEvents=true};
        RoomMemory Save(Battle b)=>RecCodec.Decode<RoomMemory>(RecCodec.Encode(b.Remember(null),RecCodec.Memory),RecCodec.Memory);
        void Tape(RoomSetup rs){
            var b=Restore(rs);
            var rec=RoomRecorder.Start(b,rs,834UL,null);
            Need(rec.Apply(b,BattleAction.EndTurn())&&!rec.Broken,"record round");
            var replay=RoomReplay.Run(rec.Finish(b,null),null);
            Need(replay.Ok&&replay.Steps==replay.Matched,"round playback "+replay.FailWhat+" "+replay.Error);
        }
        // Use an empty lane to compare the declared move with the executed turn.
        void Movement(Route route,int bonus){
            var rs=Room(route,0,3);
            int walk=2+bonus,advance=3+bonus,charge=4+bonus;
            foreach(var k in new[]{CardKind.Pursue,CardKind.LockOn,CardKind.MeatRam,CardKind.RatCharge,CardKind.None})
            foreach(int layers in new[]{0,1}){
                var b=Restore(rs);var u=b.UnitAt(new Pos(5,8))!;
                int raw=k==CardKind.None?advance:k==CardKind.RatCharge?charge:walk;
                int gap=k==CardKind.None?9:k==CardKind.RatCharge?charge:walk+1;
                b.Grid=new Grid(23,17,false);b.Doors.Clear();b.Containers.Clear();
                b.Dark=false;b.Alarm=null;b.AlarmRunnerId=-1;
                int col=1;foreach(var other in b.Units.Where(t=>!t.IsAlly&&t!=u))other.Pos=new Pos(col++,1);
                u.Mood=Mood.Hostile;u.VisionCells=14;b.Player.Pos=new Pos(5+gap,8);
                b.Player.Hp=b.Player.MaxHp=500;
                var m=Call("Machines","Of",b,u);
                int Budget()=>(int)Call("CloseCombat","Budget",b,u,m);
                void Replan()=>u.Brain.Plan(b,u,new HashSet<int>());
                var card=new CardDef{Kind=k,Move=k==CardKind.RatCharge?5:3};
                string tag=$"fast={bonus} card={k} layers={layers}";
                Need(b.MoveOf(u)==walk&&b.MoveCellsOf(u)==walk&&b.EnemyMoveBonus==bonus,"walk "+tag);
                if(k!=CardKind.None){
                    Need(b.CardMove(u,card)==raw,"preview "+tag);
                    u.Cards.Pile=new List<int>{(int)k};
                }
                Replan();
                Need((k==CardKind.None?T("Machine").GetField("Action",I)!.GetValue(m)!.ToString()=="Advance":u.Intent.Card==k)
                    &&Budget()==raw,"commit "+tag+" "+u.Intent.Card+" "+Budget());
                u.SuppressLayers=layers;
                int expected=raw-layers;
                for(int j=0;j<3;j++){
                    Replan();
                    Need(Budget()==expected&&b.MoveOf(u)==walk-layers,"no double slow "+tag);
                    if(k!=CardKind.None)Need(b.CardMove(u,card)==expected,"committed range "+tag);
                    if(k==CardKind.RatCharge)Need(b.ZoneCells(u).Count==expected,"zone "+tag);
                }
                var shadow=b.Clone(834);var copy=shadow.Find(u.Id);
                u.Brain.Act(b,u);copy.Brain.Act(shadow,copy);
                int actual=k==CardKind.RatCharge?Math.Min(charge-1,expected):expected;
                Need(u.Pos==new Pos(5+actual,8)&&copy.Pos==u.Pos,"action "+tag+" got "+u.Pos);
                if(k==CardKind.RatCharge)Need(b.Stats.EnemyAttacks==(layers==0?1:0),"charge reach "+tag);
            }
            Console.WriteLine($"PASS heavy movement fast={bonus} walk={walk} advance={advance} charge={charge} approach={walk} 10 actions + replan, suppression, clone");
        }
        // The plate API is absent before 0.3.5.2. Use the same tests and plugin on both generations.
        void CheckDrops(RoomSetup setup,int kind){
            if(HiveTestVersion.Current is "0.3.5" or "0.3.5.1")return;
            var b=new Battle(setup,new RulesConfig{GunDropChance=100},834UL);
            var unit=b.UnitAt(new Pos(5,8))!;
            CheckKit(unit,d,kind);
            var plate=unit.Kit.Pieces.Single();
            plate.Dur-=3;
            unit.LootPct=100;unit.Down=true;unit.Body=BodyState.Dead;unit.Hp=0;
            // A second, unregistered enemy wears a plate of the exact same model.
            var other=Enemies.Thief(9107,new Pos(1,1),b.Cfg);
            var stock=ArmorDefs.New(plate.Id,b.Cfg);
            stock.Dur-=5;
            other.Kit=ArmorKit.Of(new[]{stock});other.LootPct=100;
            other.Down=true;other.Body=BodyState.Dead;other.Hp=0;
            b.Units.Add(other);
            var drops=typeof(Battle).GetMethod("PlateDrops",I, null,Type.EmptyTypes,null)!;
            object[] Read() => ((System.Collections.IEnumerable)drops.Invoke(b,null)!).Cast<object>().ToArray();
            object Field(object row,string key)=>row.GetType().GetField(key,I)!.GetValue(row)!;
            string tag=$"d={d} model={kind}";
            Need((bool)Call("Machines","Active",b)&&Call("Machines","Of",b,unit)!=null&&Call("Machines","Of",b,other)==null,"mixed drop fixture "+tag);
            var before=b.StateFingerprint();
            for(int check=0;check<2;check++){
                var rows=Read();
                Need(rows.Length==1 && (int)Field(rows[0],"UnitId")==other.Id &&
                    (string)Field(rows[0],"PlateId")==stock.Id && (int)Field(rows[0],"Dur")==stock.Dur,
                    $"only stock plate should drop {tag}, got {rows.Length}");
            }
            Need(before==b.StateFingerprint()&&unit.Kit.Pieces.Single()==plate,"drop preview must be pure "+tag);
            other.Kit.Pieces.Single().Dur=0; // ArmorKit.Of clones its input.
            Need(Read().Length==0,"broken plate "+tag);
            Console.WriteLine("PASS plate drops "+tag+" machine excluded, original durability, repeat, broken");
        }
        int Full(int k)=>new[]{70,60,40,160}[k]*(5+d)/5*2;
        void Fresh(Battle b,Unit u,int k){
            Need(Model(b,u)==k&&u.Hp==Full(k)&&u.MaxHp==Full(k),$"no extra HP d={d} k={k} hp={u.Hp}/{u.MaxHp}");
            CheckKit(u,d,k);
            var original=ArmorDefs.New("nightrun.plate_"+Expected[d,k],cfg);
            Need(u.Kit.Dur==original.Max&&u.Kit.Temp==original.TempHp&&u.Kit.Weight(cfg)==u.ArmorWeight,"native durability, temp and weight");
            Need(b.ArmorCut(100,u)==ArmorKit.Of(new[]{original}).Absorb(DamageCalc.Of(100),0,cfg).Ceil(),"one native damage reduction");
            int speed=new[]{3,4,2,3}[k]+b.EnemyMoveBonus-(k==3&&d==2?1:0);
            Need(u.MoveCells==speed,"class movement "+u.MoveCells+" expected "+speed);
        }
        try{
            var plain=Plan(false);var active=Plan(true);
            var cached=Scouting.Encode(active);
            if(d==2){Movement(Plan(true,false),0);Movement(active,1);}
            for(int k=0;k<4;k++){
                var practice=Activator.CreateInstance(T("Practice"),I,null,new object[]{0,d,834UL,k},null)!;
                var pb=(Battle)T("Practice").GetField("Room",I)!.GetValue(practice)!;
                CheckKit(pb.UnitAt(new Pos(5,8))!,d,k);
                if(d==2&&k==3)Need(pb.MoveOf(pb.UnitAt(new Pos(5,8))!)==2,"trial one cell penalty");
                flags[d]=0; // Mid-route edits cannot change the active trip.
                var rs=Room(active,0,k);
                CheckDrops(rs,k);
                var b=new Battle(rs,cfg,834UL);
                var u=b.UnitAt(new Pos(5,8))!;
                Fresh(b,u,k);
                if(k==3){
                    var card=new CardDef{Kind=CardKind.RatCharge,Move=5};
                    int budget=5+b.EnemyMoveBonus-(d==2?1:0);
                    Need(b.CardMove(u,card)==budget,"charge preview");
                    if(d==2)Need(b.DodgeTotal(u,15)<=0,"native heavy dodge limit");
                }
                var naked=Restore(Room(plain,0,k)).Find(u.Id);
                Need(naked.Kit==null&&naked.MaxHp==u.MaxHp,"unselected hp "+k);
                var back=Restore(rs);
                Fresh(back,back.Find(u.Id),k);
                Need(b.StateFingerprint()==back.StateFingerprint(),"encoded setup");
                var preview=b.Clone(555);
                var copy=preview.Find(u.Id);
                Native(preview,"TearArmor",copy,5);
                Need(u.Kit.Dur==u.Kit.Max&&copy.Kit.Dur==u.Kit.Dur-5,"isolated preview");
                int hp=u.Hp,cut=b.ArmorCut(50,u),tmp=u.Kit.Temp;
                var strike=ArmorStrike.Of(0,7,false);
                if(typeof(Battle).GetMethod("HurtBy",I)!.GetParameters().Length==5)
                    Native(b,"HurtBy",u,DamageCalc.Of(50),default(WeaponClass),strike,null!);
                else Native(b,"HurtBy",u,DamageCalc.Of(50),default(WeaponClass),strike);
                Need(u.Hp==hp-Math.Max(0,cut-tmp)&&u.Kit.Temp==Math.Max(0,tmp-cut)&&u.Kit.Dur==u.Kit.Max-7,
                    $"native hit d={d} k={k} hp={u.Hp} before={hp} cut={cut} temp={u.Kit.Temp} dur={u.Kit.Dur}");
                Call("Machines","Join",b,u,k);
                Need(u.Kit.Dur==u.Kit.Max-7&&u.Hp==hp-Math.Max(0,cut-tmp),"no reset on duplicate join");
                var revisit=Room(active,0,k,Save(b));
                var again=Restore(revisit);
                var kept=again.Find(u.Id);
                CheckKit(kept,d,k);
                Need(kept.MoveCells==u.MoveCells&&kept.MaxHp==u.MaxHp&&kept.Hp==u.Hp&&kept.Kit.Temp==u.Kit.Temp&&kept.Kit.Dur==u.Kit.Dur,"worn return");
                Tape(revisit);
                Native(again,"TearArmor",kept,999);
                var empty=Restore(Room(active,0,k,Save(again)));
                var broken=empty.Find(u.Id);
                Need(broken.MoveCells==u.MoveCells&&broken.Kit.Dur==0&&empty.ArmorCut(100,broken)==100&&broken.Kit.Temp==kept.Kit.Temp,"broken stays broken");
                if(k==3)Console.WriteLine($"PASS plated breaker d={d} hp={hp} plate={Expected[d,k]} temp={tmp} dur={u.Kit.Max} move={u.MoveCells} damage50={hp-u.Hp}");
                flags[d]=2;
            }
            foreach(int k in new[]{0,1,3}){
                int index=k==3?6:0;
                var b=Restore(Room(active,index,0));
                var at=Enumerable.Range(0,b.Grid.Count).Select(i=>b.Grid.At(i)).First(p=>b.Grid.Walkable(p)&&!b.IsOccupied(p)&&!b.AlarmBlocks(p)&&p!=b.Entry);
                var u=(Unit)Call("Salvage","AddEnemy",b,at,true);
                if(k==3)Call("Frames","Defense",b,u,new[]{3,3,2}[d],new[]{0,1,0}[d]);
                else Call("Frames","Reinforce",b,u,k);
                Fresh(b,u,k);
                Native(b,"TearArmor",u,11);Native(b,"SoakTemp",u,3);
                var revisit=Room(active,index,0,Save(b));
                var again=Restore(revisit);var restored=again.Find(u.Id);
                Need(restored!=null&&restored.MoveCells==u.MoveCells&&restored.Kit.Dur==u.Kit.Dur&&restored.Kit.Temp==u.Kit.Temp&&restored.MaxHp==Full(k),"reinforcement return "+k);
                CheckKit(restored!,d,k);
                Tape(revisit);
            }
            var core=Restore(Room(active,6,0));
            foreach(var enemy in core.Units.Where(e=>!e.IsAlly)){enemy.Down=enemy.Escaped=true;enemy.Hp=0;enemy.Body=BodyState.Fled;}
            core.Player.Pos=new Pos(11,8);core.Player.Hp=core.Player.MaxHp=5000;core.Player.FeelsPain=false;core.Player.AP=40;
            Need(core.Apply(BattleAction.Search(814)),"armored core start");
            for(int t=0;t<7+d;t++)Need(core.Apply(BattleAction.EndTurn())&&!core.IsOver,"armored core wave "+t);
            var wave=core.Units.Where(e=>!e.IsAlly&&!e.Escaped).ToArray();
            foreach(var enemy in wave){
                int model=Model(core,enemy);
                CheckKit(enemy,d,model);
                Need(enemy.MaxHp==Full(model),"live wave hp");
            }
            Need(wave.Count(u=>Model(core,u)==3)==1+d,"live breakers reserved");
            Console.WriteLine($"PASS live waves d={d} units={wave.Length} breakers={1+d}");
            Need(Scouting.Encode(active)==cached,"no changes to preplanned supplies");
            var previous=Environment.GetEnvironmentVariable("HIVE_PRE_MOVE");
            if(!string.IsNullOrEmpty(previous))foreach(int bonus in new[]{0,1}){
                string basename=Path.Combine(previous,d+"-"+bonus);
                var rs=RecCodec.DecodeSetup(File.ReadAllText(basename+".setup"));
                var b=Restore(rs);
                var u=b.UnitAt(new Pos(5,8))!;
                Need(b.StateFingerprint().ToString()==File.ReadAllText(basename+".hash"),"0.8.3.30 fingerprint "+basename);
                Need(b.MoveOf(u)==3+bonus-(d==2?2:0)&&b.CardMove(u,new CardDef{Kind=CardKind.RatCharge,Move=5})==5+bonus-(d==2?2:0),"0.8.3.30 movement");
                Tape(rs);
                Console.WriteLine($"PASS old speed d={d} fast={bonus} move={b.MoveOf(u)} fingerprint and replay");
            }
            var old=Environment.GetEnvironmentVariable("HIVE_PRE_PLATE");
            if(!string.IsNullOrEmpty(old))foreach(int station in new[]{0,6}){
                string basename=Path.Combine(old,d+"-"+station);
                var rs=RecCodec.DecodeSetup(File.ReadAllText(basename+".setup"));
                var b=Restore(rs);
                Need(b.StateFingerprint().ToString()==File.ReadAllText(basename+".hash"),"0.8.3.29 state mismatch "+basename);
                var u=b.Units.First(t=>!t.IsAlly&&Model(b,t)==3);
                Need(u.Kit==null&&u.MaxHp==new[]{368,442,516}[d],"legacy recording preserved");
                Console.WriteLine($"PASS old setup d={d} station={station} hp={u.MaxHp} exact fingerprint");
            }
            Console.WriteLine($"PASS plates difficulty={d} 4 models, native hit, trial, clone, memory, broken, 3 reinforcements, 7 round replays");
        }finally{flags[d]=prev;}
    }
}
