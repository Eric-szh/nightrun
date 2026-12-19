using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

static class CoreTrial {
    const BindingFlags S=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    public static void Run(Assembly mod, SiteDef site){
        object Call(string t,string method,params object[] args)=>mod.GetType("NightRunRatDirector."+t,true)!.GetMethod(method,S)!.Invoke(null,args)!;
        object M(Battle b,Unit u)=>Call("Machines","Of",b,u);
        object Get(object obj,string field)=>obj.GetType().GetField(field,I)!.GetValue(obj)!;
        string Mode(Battle b,Unit u)=>Get(M(b,u),"Action").ToString()!;
        void Need(bool ok,string msg){if(!ok)throw new Exception("CoreTrial "+msg);}
        var center=new Pos(11,8);
        var start=BattleAction.Search(814);
        RoomRecorder? recording=null;
        Battle Room(int level,ulong seed,out RoomSetup rs,bool clear=true,bool record=false,int forced=-1){
            rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)level,Objective=RoomObjective.Fetch};
            Call("HivePatrol","Prepare",6,rs);Call("Frames","Trial",rs,6,seed,forced);
            var b=new Battle(rs,new RulesConfig(),seed){RecordEvents=true};
            if(record)recording=RoomRecorder.Start(b,rs,seed,null);
            if(clear)foreach(var u in b.Units.Where(x=>!x.IsAlly)){
                u.Hp=0;u.Down=u.Escaped=true;u.Body=BodyState.Fled;
            }
            b.Player.Hp=b.Player.MaxHp=5000;b.Player.FeelsPain=false;b.Player.AP=40;
            b.Player.Pos=center;
            return b;
        }
        Unit[] Live(Battle b)=>b.Units.Where(u=>!u.IsAlly&&!u.Down&&!u.Escaped&&u.Hp>0).ToArray();
        object Defense(Battle b)=>Call("CoreDefense","For",b);
        string Status(Battle b)=>(string)Defense(b).GetType().GetProperty("Status",I)!.GetValue(Defense(b))!;
        void Prepare(Battle b,Func<BattleAction,bool>? recorded=null){
            bool Play(BattleAction a)=>recorded!=null?recorded(a):b.Apply(a);
            var before=Live(b).Select(u=>u.Pos).ToArray();int n=b.Units.Count;
            int attacks=b.Stats.EnemyAttacks;
            Need(Play(start)&&b.Units.Count==n&&!b.CanApply(start,out _)&&!b.Doors[0].Open,"no wave on activation");
            Need((int)Get(Defense(b),"Prep")==2&&((string)Get(Defense(b),"Last")).Contains("1 回合后"),"notice");
            Need(Play(BattleAction.EndTurn())&&b.Units.Count==n&&b.Player.AP==b.Cfg.ActionPoints,"full prep turn");
            Need((int)Get(Defense(b),"Prep")==1&&Status(b).Contains("1 回合后")&&!b.Doors[0].Open,"full turn warning");
            Need(Live(b).All(x=>x.Intent.Kind==IntentKind.Wait)&&!b.CanApply(start,out _),"frozen guards");
            Need(Play(BattleAction.EndTurn())&&b.Units.Count==n+(b.Difficulty==RunDifficulty.Master?3:2),"first wave");
            Need((int)Get(Defense(b),"Prep")==0&&(int)Get(Defense(b),"Elapsed")==0,"round one");
            Need(b.Stats.EnemyAttacks==attacks&&Live(b).Take(before.Length).Select(x=>x.Pos).SequenceEqual(before),"no prep attacks or movement");
        }
        int blank=0,search=0,stale=0,zero=0;
        // Real setup, map, start action, initiative and end turns. Remove prior patrol
        // so every attack here has to come from the original defense wave budget.
        for(int d=0;d<3;d++){
            int actions=0,hits=0,miss=0,empty=0,hunt=0,first=0;
            for(ulong seed=1;seed<=20;seed++){
                var b=Room(d,seed,out _);
                Prepare(b);
                empty+=Live(b).Count(u=>u.Intent.Kind==IntentKind.None);
                bool fired=false;
                for(int i=0;i<5+d;i++){
                    foreach(var u in Live(b)){
                        actions++;if(Mode(b,u)=="Search")hunt++;
                    }
                    Need(b.Apply(BattleAction.EndTurn())&&!b.IsOver,"end "+d+"/"+seed+"/"+i);
                    if(!fired&&b.Stats.EnemyAttacks>0){fired=true;first+=i+1;}
                }
                if(!fired)miss++;
                hits+=b.Stats.EnemyAttacks;
            }
            Console.WriteLine($"CoreTrial tier={d} seeds=20 actions={actions} emptyFirst={empty} search={hunt} attacks={hits} zero={miss} sumFirst={first}");
            blank+=empty;search+=hunt;zero+=miss;
        }
        {
            var b=Room(0,834,out _);
            Prepare(b);
            for(int i=0;i<2;i++)Need(b.Apply(BattleAction.EndTurn()),"wave3");
            var u=b.UnitAt(new Pos(5,1))!;
            Need(Mode(b,u)=="Advance","expected F02 advance");
            var old=u.Intent.PlanAt;
            b.Player.Pos=new Pos(2,4);
            Call("Tracking","Observe",b,true);
            if(u.Intent.PlanAt!=b.Player.Pos)stale++;
            Console.WriteLine($"CoreTrial moving F02 old={old} current={b.Player.Pos} plan={u.Intent.PlanAt} stale={stale}");
        }
        Need(blank+search+zero+stale==0,$"blank={blank} search={search} zero={zero} stale={stale}");
        void CheckOrders(Battle b,string tag){
            foreach(var u in Live(b)){
                string mode=Mode(b,u);
                Need(mode!="Search"&&u.Intent.Kind!=IntentKind.Investigate,tag+" investigate #"+u.Id);
                if(u.StunTurns>0)continue;
                Need(u.Mood==Mood.Hostile&&u.Intent.Kind!=IntentKind.None,tag+" empty #"+u.Id);
                if(mode=="Advance"||mode=="Chase"||u.Intent.Card==K.Pursue||u.Intent.Card==K.LockOn)
                    Need(u.Intent.PlanAt==b.TargetFor(u).Pos,tag+" stale #"+u.Id+" aim="+u.Intent.PlanAt+" current="+b.Player.Pos);
            }
        }
        for(int d=0;d<3;d++){
            int walks=0,shots=0,none=0;
            for(ulong seed=1;seed<=20;seed++){
                var b=Room(d,seed,out _,record:true);
                var tape=recording!;
                bool Apply(BattleAction action)=>tape.Apply(b,action)&&!tape.Broken;
                Prepare(b,Apply);
                string tag=$"tier={d} seed={seed}";
                var path=new[]{new Pos(12,8),new Pos(13,8),new Pos(13,9),new Pos(13,10),
                               new Pos(12,10),new Pos(11,10),new Pos(11,11)};
                int waveTotal=0;string trace="";
                for(int i=0;i<5+d+2;i++){
                    if(i==5+d){
                        Need(b.Doors[0].Open&&!b.Doors[0].Locked&&b.Events.Count(x=>x.Type==EventType.DoorOpened)==1,"auto gate");
                        waveTotal=b.Units.Count;shots+=b.Stats.EnemyAttacks;
                        if(b.Stats.EnemyAttacks==0){none++;if(none==1)Console.WriteLine("evaded "+tag+trace);}
                    }
                    if(i>=5+d)Need(b.Units.Count==waveTotal,"spawn after defense");
                    else Need(b.Doors[0].Locked&&!b.Doors[0].Open,"early gate");
                    if(i<path.Length&&b.CanApply(BattleAction.Move(path[i]),out _)){
                        Need(Apply(BattleAction.Move(path[i])),"move");walks++;
                    }
                    CheckOrders(b,tag+" wave "+i);
                    if(d==0)trace+="\n"+i+" "+b.Player.Pos+" "+string.Join(" ",Live(b).Select(u=>$"{u.Id}@{u.Pos}-{Mode(b,u)}:{u.Intent.Card}→{u.Intent.Dest}"));
                    Need(Apply(BattleAction.EndTurn())&&!b.IsOver,"moving end "+tag);
                }
                Need(b.Units.Count==waveTotal,"late spawn");
                var replay=RoomReplay.Run(tape.Finish(b,null),null);
                Need(replay.Ok&&replay.Matched==replay.Steps&&replay.Steps>6,"moving replay "+tag+" "+replay.Error+" "+replay.FailWhat);
            }
            Need(walks>=60&&none==0,"fixed route move samples / no attacks "+walks+"/"+none);
            Console.WriteLine($"PASS CoreTrial moving tier={d} trials=20 moves={walks} attacks={shots} zero={none} replay=20 postDefense=2");
        }
        {
            var b=Room(0,91,out var rs,false);
            var patrol=Live(b).First();patrol.Mood=Mood.Hostile;patrol.VisionCells=1;
            patrol.Brain.Plan(b,patrol,new HashSet<int>());
            Need(Mode(b,patrol)=="Search","pre-activation search");
            b.Player.Pos=b.Entry;
            Need(!b.Apply(start)&&Mode(b,patrol)=="Search","failed activation changed search");
            b.Player.Pos=center;
            Need(b.CanApply(start,out _)&&Mode(b,patrol)=="Search","dry run changed search");
            Prepare(b);
            CheckOrders(b,"existing patrol");
            var copy=b.Clone(834);
            copy.Player.Pos=new Pos(12,8);Call("Tracking","Observe",copy,true);
            CheckOrders(copy,"clone");CheckOrders(b,"original");
            var mem=b.Remember(null);
            var setup=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
            setup.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(mem,RecCodec.Memory),RecCodec.Memory);
            var again=new Battle(setup,b.Cfg,91);
            Need(Live(again).Length==Live(b).Length,"restored units");
            CheckOrders(again,"revisit");
        }
        // Isolate one guard in an open field after genuine activation.
        (Battle,Unit) Guard(int kind,int distance){
            var b=Room(0,834,out _);
            Prepare(b);
            var u=Live(b).First();
            foreach(var x in Live(b).Skip(1)){x.Down=true;x.Hp=0;x.Body=BodyState.Fled;}
            b.Grid=new Grid(23,17,false);b.Doors.Clear();b.Containers.Clear();
            u.Pos=new Pos(5,8);b.Player.Pos=new Pos(5+distance,8);u.VisionCells=14;
            Call("Frames","Reinforce",b,u,kind);
            return (b,u);
        }
        void Plan(Battle b,Unit u)=>u.Brain.Plan(b,u,new HashSet<int>());
        foreach(var k in new[]{K.RatCharge,K.Haymaker}){
            var (b,u)=Guard(3,k==K.RatCharge?5:2);
            u.Cards.Pile=new List<int>{(int)k};Plan(b,u);
            var locked=u.Intent;
            Need(locked.Card==k,"force "+k);
            b.Player.Pos=new Pos(5,11);u.SuppressLayers=1;
            Call("Tracking","Observe",b,true);Plan(b,u);
            Need(u.Intent.Card==k&&u.Intent.PlanAt==locked.PlanAt&&u.Intent.Dest==locked.Dest,"changed telegraph "+k);
            u.Brain.Act(b,u);
            Need(b.Stats.EnemyAttacks==0,"switched attack");
            if(k==K.RatCharge)Need(u.Pos==new Pos(9,8)&&(int)Get(M(b,u),"Heat")==1,"pinned charge");
        }
        {
            var (b,u)=Guard(3,8);
            Plan(b,u);Need(Mode(b,u)=="Advance","advance");
            b.Player.Pos=new Pos(5,11);u.SuppressLayers=1;Call("Tracking","Observe",b,true);
            var pile=u.Cards.Pile.ToArray();
            u.Brain.Act(b,u);u.Brain.Act(b,u);
            Need(u.Pos==new Pos(5,10)&&pile.SequenceEqual(u.Cards.Pile)&&b.Stats.EnemyAttacks==0,"advance must not attack");
        }
        foreach(int model in new[]{0,1,3}){
            var (b,u)=Guard(model,3);
            u.VisionCells=1;u.Cards.Pile=new List<int>{(int)K.Pursue};
            for(int y=6;y<=10;y++)b.Grid.Set(new Pos(6,y),Terrain.FullCover);
            Plan(b,u);CheckOrders(b,"wall");
            var old=u.Pos;u.Brain.Act(b,u);
            Need(u.Pos!=old&&b.Stats.EnemyAttacks==0&&u.Pos!=new Pos(6,8),"wall bypass "+model+" pos="+u.Pos+" goal="+b.Player.Pos+" intent="+u.Intent.Card+" dest="+u.Intent.Dest+" attacks="+b.Stats.EnemyAttacks+" action="+Mode(b,u));
        }
        {
            var (b,u)=Guard(0,3);
            u.VisionCells=1;u.Cards.Pile=new List<int>{(int)K.Pursue};
            b.Grid.Set(new Pos(6,8),Terrain.FullCover);
            Plan(b,u);u.Brain.Act(b,u);
            Need(b.Grid.Adjacent(u.Pos,b.Player.Pos)&&b.CanSee(u.Pos,b.Player.Pos)&&b.Stats.EnemyAttacks==1,"round corner into legal contact");
        }
        {
            var b=Room(0,403,out _,false,forced:2);
            var u=Live(b).First(x=>(bool)(M(b,x).GetType().GetProperty("Cal",I)!.GetValue(M(b,x))!));
            u.VisionCells=1;
            Prepare(b);
            var p=u.Pos;var loaded=u.Gun.Loaded;
            Need(Mode(b,u)=="Chase","calibrator needs firing line");
            u.Brain.Act(b,u);
            Need(u.Pos!=p&&u.Gun.Loaded==loaded&&b.Stats.EnemyAttacks==0,"no blind shots");
        }
        {
            var (b,u)=Guard(0,8);
            var state=M(b,u);
            state.GetType().GetField("Heat",I)!.SetValue(state,2);
            Plan(b,u);
            var p=u.Pos;var left=u.Cards.Pile.ToArray();
            b.Player.Pos=new Pos(6,8);Call("Tracking","Observe",b,true);
            Need(Mode(b,u)=="Cool","no override cooling");
            u.Brain.Act(b,u);
            Need(u.Pos==p&&(int)Get(state,"Heat")==0&&u.Cards.Pile.SequenceEqual(left)&&b.Stats.EnemyAttacks==0,"cooling");
            b.Round++;u.StunTurns=1;Plan(b,u);Call("Tracking","Observe",b,true);u.Brain.Act(b,u);
            Need(u.Intent.Kind==IntentKind.Stunned&&u.Pos==p&&b.Stats.EnemyAttacks==0,"no stun bypass");
        }
        {
            var b=Room(0,712,out var rs);
            b.Player.AP=b.Cfg.CostOther;
            Need(b.Apply(start)&&b.Player.AP==0,"activate at last AP");
            for(int phase=2;phase>=1;phase--){
                var copy=b.Clone(12);
                var setup=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
                setup.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(b.Remember(null),RecCodec.Memory),RecCodec.Memory);
                var again=new Battle(setup,b.Cfg,712);
                foreach(var restored in new[]{copy,again}){
                    Need((int)Get(Defense(restored),"Prep")==phase&&!restored.CanApply(start,out _),"prep restore");
                    Need(restored.Apply(BattleAction.EndTurn())&&(int)Get(Defense(restored),"Prep")==phase-1,"prep step");
                }
                Need((int)Get(Defense(b),"Prep")==phase&&b.Apply(BattleAction.EndTurn()),"prep independent");
                if(phase==2)Need(b.Player.AP==b.Cfg.ActionPoints&&b.Apply(BattleAction.Move(new Pos(12,8))),"prep usable");
            }
            CheckOrders(b,"after prep move");
        }
        Console.WriteLine("PASS CoreTrial full preparation turn, last AP, warning, clone, revisit, automatic gate, continued pursuit");
        Console.WriteLine("PASS CoreTrial defense, activation, prior patrol, copy, revisit, wall, pressure, retained attack and no follow-up");
    }
}
