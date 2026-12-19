using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

static class PhaseFour {
    const BindingFlags S=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static int checks;
    static void Need(bool ok,string msg){checks++;if(!ok)throw new Exception("Phase4 "+msg);}
    internal static void Run(Assembly mod,SiteDef site){
        Type T(string name)=>mod.GetType("NightRunRatDirector."+name,true)!;
        object Call(string name,string method,params object[] args)=>T(name).GetMethod(method,S)!.Invoke(null,args)!;
        object State(Battle b,Unit u)=>Call("Machines","Of",b,u);
        object Get(object x,string f)=>x.GetType().GetField(f,I)!.GetValue(x)!;
        void Set(object x,string f,object val)=>x.GetType().GetField(f,I)!.SetValue(x,val);
        Battle Room(int d,int model,int distance=5){
            var rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",0,rs);Call("Frames","Trial",rs,0,834UL,model);
            var b=new Battle(rs,new RulesConfig(),834);
            var u=b.UnitAt(new Pos(5,8))!;
            b.Grid=new Grid(23,17,b.Grid.Diagonal);b.Doors.Clear();b.Containers.Clear();
            b.Dark=false;b.Alarm=null;b.AlarmRunnerId=-1;
            int j=1;foreach(var a in b.Units.Where(x=>!x.IsAlly)){a.Pos=new Pos(j++,1);a.Mood=Mood.Unaware;}
            u.Pos=new Pos(5,8);u.Mood=Mood.Hostile;u.VisionCells=14;
            b.Player.Pos=new Pos(5+distance,8);b.Player.Hp=b.Player.MaxHp=500;
            return b;
        }
        Unit A(Battle b)=>b.UnitAt(new Pos(5,8))!;
        void Plan(Battle b,Unit u)=>u.Brain.Plan(b,u,new HashSet<int>());
        void Act(Battle b,Unit u)=>u.Brain.Act(b,u);
        void Force(Battle b,Unit u,K k){
            u.Cards.Pile=new List<int>{(int)k};Plan(b,u);
            Need(u.Intent.Card==k&&u.Cards.Pile.Count==0,"forced "+k+" got "+u.Intent.Card);
        }
        var all=new HashSet<K>();int pairs=0;
        foreach(int model in new[]{3,1,0,2}){
            var kinds=new HashSet<K>();
            for(int d=0;d<3;d++){
                var b=Room(d,model);var u=A(b);var list=b.DeckList(u);
                Need(list.Count==(model==2?6:d==0?7:11),"deck "+model+"/"+d+" = "+string.Join(",",list));
                if(model==3)Need(list.Count(k=>k==K.RatCharge)==(d==0?1:2)&&list.Count(k=>k==K.LockOn)==(d==0?0:3),"breaker copies");
                kinds.UnionWith(list);
            }
            pairs+=kinds.Count;all.UnionWith(kinds);
        }
        Need(all.Count==24&&pairs==36,"24 active / 36 bindings");
        Console.WriteLine("PASS Phase4 B03 four model decks / 24 skills / 36 bindings / 7,11,11 breaker");
        int Heat(Battle b,Unit u)=>(int)Get(State(b,u),"Heat");
        int Cap(Battle b,Unit u)=>(int)Call("CloseCombat","Budget",b,u,State(b,u));
        foreach(bool pain in new[]{true,false})for(int l=0;l<=4;l++){
            var b=Room(0,3);var u=A(b);u.FeelsPain=pain;u.SuppressLayers=l;
            foreach(int cap in new[]{0,1,3,4,5})
                Need(b.SuppressedCells(u,cap)==(cap==0?0:Math.Max(1,cap-l)),"base suppression");
            Need(b.CanDraw(u,K.RatCharge)==(l==0),"preselect range");
            Need(u.StunTurns==0&&!u.Down,"no stun");
            u.SuppressLayers=1;u.PinnedExtraCells=1;
            Need(b.SuppressedCells(u,5)==3&&b.SuppressedCells(u,3)==1&&b.SuppressedCells(u,4)==2,"extra pin");
            u.Wounds=new Wounds{Leg=1};b.Cfg.PartLegCellLoss=1;
            Need(b.SuppressedCells(u,1)==0,"leg after min");
        }
        foreach(int l in new[]{0,1,3,4}){
            var b=Room(0,3);var u=A(b);Force(b,u,K.RatCharge);
            var at=u.Intent.PlanAt;
            u.SuppressLayers=l;Plan(b,u);
            Need(u.Intent.Card==K.RatCharge&&u.Intent.PlanAt==at&&Cap(b,u)==5-l&&u.Cards.Pile.Count==0,"fixed charge");
            Need(b.ZoneCells(u).Count==5-l&&b.CardHitsAt(u,at)==(l==0),"red line "+l);
            var clone=b.Clone(b.Rng.State);var copy=clone.Find(u.Id);
            Act(b,u);Act(clone,copy);
            Need(u.Pos==new Pos(5+Math.Min(4,5-l),8)&&Heat(b,u)==1&&b.Stats.EnemyAttacks==(l==0?1:0),"no follow-up "+l);
            Need(copy.Pos==u.Pos&&Heat(clone,copy)==1&&clone.Stats.EnemyAttacks==b.Stats.EnemyAttacks,"charge clone");
        }
        {
            var b=Room(0,3,4);var u=A(b);u.SuppressLayers=1;Force(b,u,K.RatCharge);
            Act(b,u);Need(u.Pos==new Pos(8,8)&&b.Stats.EnemyAttacks==1,"fourth cell");
        }
        foreach(var k in new[]{K.Pursue,K.MeatRam,K.LockOn}){
            var b=Room(1,3,4);var u=A(b);Force(b,u,k);u.SuppressLayers=1;Plan(b,u);
            Need(Cap(b,u)==2,"approach suppression");
            Act(b,u);Need(u.Pos==new Pos(7,8)&&b.Stats.EnemyAttacks==0&&b.Player.Pos==new Pos(9,8),"short "+k);
        }
        foreach(int l in new[]{0,1,3}){
            var b=Room(0,3,6);var u=A(b);var pile=u.Cards.Pile.ToArray();
            Plan(b,u);Need(Get(State(b,u),"Action").ToString()=="Advance","passive");
            u.SuppressLayers=l;Plan(b,u);Act(b,u);
            Need(u.Pos==new Pos(9-l,8)&&pile.SequenceEqual(u.Cards.Pile)&&b.Stats.EnemyAttacks==0&&Heat(b,u)==0,"advance "+l);
        }
        {
            var b=Room(0,3,5);var u=A(b);Force(b,u,K.RatCharge);b.Player.Pos=new Pos(10,9);
            b.Grid.Set(new Pos(8,8),Terrain.HalfCover);Act(b,u);
            Need(u.Pos==new Pos(7,8)&&b.Stats.EnemyAttacks==0&&Heat(b,u)==1,"blocked charge");
        }
        foreach(string test in new[]{"hit","block","interrupt","miss","leg","moved","stay"}){
            var b=Room(0,3,test=="stay"?1:2);var u=A(b);Force(b,u,K.Haymaker);
            Need(b.WindUpCells(u).Count==3,"row preview");var foot=u.Intent.Dest;
            Need(!b.CardHitsYou(u),"idle during windup "+test);
            Act(b,u);Need(Heat(b,u)==0,"windup");
            b.Round++;u.SuppressLayers=1;
            if(test=="block")b.Units.First(x=>!x.IsAlly&&x!=u).Pos=foot;
            if(test=="interrupt")typeof(Battle).GetMethod("BreakWindUp",I)!.Invoke(b,new object[]{u,false});
            if(test=="miss")b.Player.Pos=new Pos(10,10);
            if(test=="leg"){u.Wounds=new Wounds{Leg=1};b.Cfg.PartLegCellLoss=1;}
            if(test=="moved")u.Pos=new Pos(5,9);
            if(test!="interrupt"){
                Plan(b,u);
                Need(b.CardHitsYou(u)==(test=="hit"||test=="stay"),"release preview "+test);
                Act(b,u);
            }
            bool success=test=="hit"||test=="miss"||test=="stay";
            Need(Heat(b,u)==(success?2:0)&&u.Cards.WindUp==0,"release "+test);
            if(success){
                Need(u.Pos==foot&&b.Stats.EnemyAttacks==(test=="miss"?0:1),"foot "+test);
                b.Round++;Plan(b,u);Act(b,u);Need(Heat(b,u)==0&&u.Pos==foot&&u.Cards.Pile.Count==0,"cool");
            }
        }
        {
            var b=Room(2,3,2);var u=A(b);Force(b,u,K.MeatCrush);
            int hp=u.Hp;Need(b.WindUpCells(u).Count==5,"cross");
            Act(b,u);b.Round++;Plan(b,u);Act(b,u);
            Need(u.Hp==hp&&Heat(b,u)==2&&b.Stats.EnemyAttacks==1,"self immune");
        }
        {
            var b=Room(0,3,3);var u=A(b);var at=new Pos(6,8);
            b.Grid.Set(at,Terrain.HalfCover);Force(b,u,K.ShotgunBreach);
            var clone=b.Clone(13);Act(b,u);
            Need(b.Grid.Walkable(at)&&!clone.Grid.Walkable(at)&&Heat(b,u)==2,"cover clone");
            b.Grid.Set(at,Terrain.HalfCover);Set(State(b,u),"Heat",0);
            Need(!b.CanDraw(u,K.ShotgunBreach),"breach cap");
            var v=clone.Find(u.Id);clone.Containers.Add(new Container{Pos=at});
            Act(clone,v);Need(!clone.Grid.Walkable(at)&&Heat(clone,v)==0,"protect mission box");
        }
        {
            var b=Room(0,3,5);var u=A(b);Force(b,u,K.RatCharge);u.SuppressLayers=1;u.StunTurns=1;
            Need(b.Apply(BattleAction.EndTurn())&&u.SuppressLayers==1&&u.StunTurns==0,"skip keeps suppression");
            Need(b.Apply(BattleAction.EndTurn())&&u.SuppressLayers==0&&Heat(b,u)==1&&b.Stats.EnemyAttacks==0,"wake consumes once");
        }
        Console.WriteLine("PASS Phase4 B04 B05 S01-S04: movement, original line, pin, wound, blocked foot, heat, clone, stun");
        foreach(int model in new[]{0,1,3})for(int d=0;d<3;d++){
            var room=Room(d,model);
            foreach(K k in room.DeckList(A(room)).Distinct()){
                int dist=k==K.RatCharge||k==K.ShotgunBreach||k==K.RatBurrow?3:k==K.Pounce?2:1;
                var b=Room(d,model,dist);var u=A(b);
                if(k==K.CartelInject)u.Hp=u.MaxHp/2;
                if(k==K.ShotgunBreach||k==K.RatBurrow)b.Grid.Set(new Pos(6,8),Terrain.HalfCover);
                if(k==K.RatFlank)b.Units.First(x=>x!=u&&!x.IsAlly).Pos=new Pos(6,9);
                Force(b,u,k);var hp=u.Hp;var it=u.Intent;
                Act(b,u);
                if(it.Kind==IntentKind.WindUp){b.Round++;Plan(b,u);Act(b,u);}
                Need(Heat(b,u)==(int)Call("CloseCombat","Heat",k),"heat "+model+" "+k);
                if(k==K.CartelInject)Need(u.Hp==hp+(u.MaxHp*15+50)/100&&!b.CanDraw(u,k),"repair once");
                if(k!=K.Hesitate&&k!=K.ShotgunBreach&&k!=K.CartelInject)
                    Need(b.Stats.EnemyAttacks==1,"attack once "+k+" "+model+" "+d);
            }
        }
        Console.WriteLine("PASS Phase4 all melee cards, all tiers");
        {
            var b=Room(0,3,6);var u=A(b);
            b.Grid.Set(new Pos(6,8),Terrain.HalfCover);Plan(b,u);Act(b,u);
            Need(u.Pos!=new Pos(5,8)&&b.Grid.Walkable(u.Pos)&&b.Stats.EnemyAttacks==0,"corner advance");
            b=Room(0,3,6);u=A(b);u.VisionCells=1;
            Call("Tracking","Learn",State(b,u),new Pos(9,8),Enum.Parse(T("Cue"),"Sound"));
            Plan(b,u);Act(b,u);Need(u.Pos==new Pos(9,8)&&b.Stats.EnemyAttacks==0,"stop at clue");
        }
        {
            var b=Room(0,1,1);var u=A(b);var p=b.Player;
            u.AttackHit=1000;
            Force(b,u,K.RatAnkle);Act(b,u);
            Need(p.HobbledRound==b.Round+1&&!b.CanDraw(u,K.RatAnkle),"ankle applied");
            int step=b.MoveCellsOf(p);b.Round++;
            Need(b.MoveCellsOf(p)==Math.Max(1,step-1),"first move slowed");
            p.AP=20;Need(b.Apply(BattleAction.Move(new Pos(7,8)))&&b.MoveCellsOf(p)==step,"second move full");
            b.Round++;Need(b.MoveCellsOf(p)==step,"expired");
        }
        {
            var b=Room(2,1,2);var u=A(b);var v=b.Units.First(x=>!x.IsAlly&&x!=u);
            v.Pos=new Pos(7,9);Force(b,u,K.RatFlank);v.Down=true;Act(b,u);
            Need(b.Stats.EnemyAttacks==0,"lost partner");
            b=Room(0,0,1);u=A(b);u.Hp=u.MaxHp/2;Force(b,u,K.CartelInject);
            u.Hp--;int hp=u.Hp;Act(b,u);Need(u.Hp==hp,"repair cancelled");
            b=Room(0,3,1);u=A(b);Force(b,u,K.Sweep);b.Player.Pos=new Pos(4,8);Act(b,u);
            Need(b.Stats.EnemyAttacks==0,"locked facing");
        }
        {
            var b=Room(0,3);var u=A(b);
            u.SuppressLayers=1;
            var snap=Call("HiveOrders","Capture",b,new HashSet<int>());
            var offers=(System.Collections.IEnumerable)Get(snap,"Offers");
            Need(!offers.Cast<object>().Any(x=>(K)Get(x,"Kind")==K.RatCharge),"no long AI charge");
            u.SuppressLayers=0;Plan(b,u);var intent=u.Intent;
            var left=u.Cards.Pile.ToArray();
            Call("HiveOrders","Capture",b,new HashSet<int>());
            Need(u.Intent.Card==intent.Card&&left.SequenceEqual(u.Cards.Pile),"immutable preview");
        }
        Console.WriteLine("PASS Phase4 clue, corner, single slow, partner, repair, sweep, AI preview");
        int tapes=0;
        for(int d=0;d<3;d++)foreach(int model in new[]{0,1,2,3}){
            var setup=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",0,setup);Call("Frames","Trial",setup,0,834UL,model);
            var b=new Battle(setup,new RulesConfig(),834UL){RecordEvents=true};
            var tape=RoomRecorder.Start(b,setup,834,null);
            var u=A(b);b.Dark=false;b.Player.Hp=b.Player.MaxHp=2000;
            var at=b.Grid.Steps.Select(dir=>u.Pos+dir).First(p=>b.Grid.Walkable(p)&&!b.IsOccupied(p));
            b.Player.Pos=at;u.Mood=Mood.Hostile;u.SuppressLayers=1;
            Plan(b,u);
            for(int i=0;i<5&&!b.IsOver;i++)Need(tape.Apply(b,BattleAction.EndTurn())&&!tape.Broken,"record end turn");
            var result=RoomReplay.Run(tape.Finish(b,null),null);
            Need(result.Ok&&result.Matched==result.Steps&&result.Matched>0,"tape "+d+"/"+model+" "+result.Error+" "+result.FailWhat);
            tapes++;
        }
        Console.WriteLine("PASS Phase4 end turn under suppression and replay x"+tapes);
        // A delayed patrol must not acquire the player's position at the time
        // of entry. Use a known investigation square and move behind cover.
        for(int d=1;d<=2;d++){
            int eligible=0,replayed=0;
            for(ulong seed=1;seed<=36;seed++){
                var rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=RoomObjective.Sneak};
                Call("HivePatrol","Prepare",0,rs);Call("Frames","Trial",rs,0,seed,-1);
                var b=new Battle(rs,new RulesConfig(),seed);
                var s=Call("Salvage","For",b);
                void Tick(Battle x){
                    var state=Call("Salvage","For",x);
                    state.GetType().GetMethod("Round",I)!.Invoke(state,new object[]{x});
                }
                var dispatch=new Pos(5,8);
                b.InvestigatorId=A(b).Id;b.InvestigateTarget=dispatch;b.AlertSolid=15;
                Tick(b);
                int due=(int)Get(s,"Due");
                Need(due>b.Round,"patrol scheduled");
                b.InvestigateTarget=b.Player.Pos;b.InvestigatorId=-1;
                var before=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
                before.Memory=b.Remember(null);
                var waiting=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(before)),b.Cfg,seed+456);
                b.Round=due;Tick(b);
                if(Call("Frames","Notice",b)==null)continue;
                eligible++;
                var pending=Call("Salvage","For",waiting);
                waiting.Round=(int)Get(pending,"Due");Tick(waiting);
                waiting.Round++;Call("Frames","Arrive",waiting);
                var recruit=waiting.Units.Single(x=>!x.IsAlly&&(int)Call("Frames","Model",waiting,x)==1);
                Need((Pos)Get(State(waiting,recruit),"Clue")==dispatch,"preserve clue through pre-reservation exit");
                var entryCount=b.Units.Count;
                var copy=b.Clone(seed);
                copy.Round++;Call("Frames","Arrive",copy);
                var t=copy.Units.Last();
                Need(copy.Units.Count==entryCount+1&&(int)Call("Frames","Model",copy,t)==1,"patrol tracker delivered");
                var state=State(copy,t);
                Need(t.Mood==Mood.Hostile&&(bool)Get(state,"HasClue")&&(Pos)Get(state,"Clue")==dispatch,"patrol arrived with the original dispatch clue");
                Plan(copy,t);Act(copy,t);
                Need((bool)Get(state,"Arrival")&&copy.Stats.EnemyAttacks==0&&t.Intent.Kind==IntentKind.Wait,"protected arrival");
                var next=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
                next.Memory=b.Remember(null);
                var again=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(next)),b.Cfg,seed+123);
                again.Round++;Call("Frames","Arrive",again);
                var restored=again.Find(t.Id);
                Need(restored!=null&&(Pos)Get(State(again,restored),"Clue")==dispatch,"pending dispatch survives return");
                if(replayed==0){
                    var recorded=RecCodec.DecodeSetup(RecCodec.EncodeSetup(next));
                    var live=new Battle(recorded,new RulesConfig(),seed+789){RecordEvents=true};
                    var tape=RoomRecorder.Start(live,recorded,seed+789,null);
                    for(int turn=0;turn<3;turn++){
                        Need(tape.Apply(live,BattleAction.EndTurn())&&!tape.Broken,"tracker native turn");
                        var arrived=live.Find(t.Id);
                        Need(arrived!=null && arrived.Mood==Mood.Hostile,"active tracker in native round");
                        if(turn==0)Need((bool)Get(State(live,arrived!),"Arrival")&&arrived!.Pos==t.Pos,"native protection");
                        if(turn==1)Need(!(bool)Get(State(live,arrived!),"Arrival")&&arrived!.Intent.Kind!=IntentKind.None,"native plan after protection");
                        if(turn==2)Need(arrived!.Pos!=t.Pos||live.Stats.EnemyAttacks>0,"native active movement");
                    }
                    var replay=RoomReplay.Run(tape.Finish(live,null),null);
                    Need(replay.Ok&&replay.Matched==3,"native dispatch replay "+replay.Error+" "+replay.FailWhat);
                    replayed++;
                }
                copy.Round++;copy.Grid=new Grid(23,17,copy.Grid.Diagonal);copy.Doors.Clear();copy.Alarm=null;
                t.Pos=new Pos(2,13);copy.Player.Pos=new Pos(19,13);
                A(copy).Pos=new Pos(1,1);
                for(int y=0;y<17;y++)copy.Grid.Set(new Pos(15,y),Terrain.FullCover);
                int distance=copy.Grid.Distance(t.Pos,dispatch);
                Plan(copy,t);
                Need(t.Intent.Kind==IntentKind.Investigate&&t.Intent.Dest==dispatch,"hidden target never retargeted");
                Act(copy,t);
                Need(copy.Grid.Distance(t.Pos,dispatch)<distance&&copy.Stats.EnemyAttacks==0,"move toward dispatch on first active turn");
                copy.Round++;
                copy.Player.Pos=copy.Grid.Steps.Select(dir=>t.Pos+dir).First(p=>copy.Grid.Walkable(p)&&!copy.IsOccupied(p));
                t.Facing=DirUtil.Toward(t.Pos,copy.Player.Pos,t.Facing);
                Plan(copy,t);
                Need((Pos)Get(state,"Clue")==copy.Player.Pos&&Get(state,"Lead").ToString()=="Sight","reacquire by genuine sight");
                Need(Call("Frames","Notice",b)!=null,"copy did not consume original wave");
            }
            Need(eligible==(d==1?22:29)&&replayed==1,"patrol probability retained");
            Console.WriteLine($"PASS Tracker patrol tier={d} active={eligible}/36, delayed clue, return, clone, first pursuit, no hidden retarget, sight, native replay");
        }
        for(int d=0;d<3;d++){
            int yes=0;
            for(ulong seed=1;seed<=36;seed++){
                var setup=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=RoomObjective.Sneak};
                Call("HivePatrol","Prepare",0,setup);Call("Frames","Trial",setup,0,seed,-1);
                var b=new Battle(setup,new RulesConfig(),seed);
                int count=b.Units.Count;
                object salvage=Call("Salvage","For",b);
                var method=salvage.GetType().GetMethod("Spawn",I)!;
                var picks=(Pos[])salvage.GetType().GetMethod("Picks",I)!.Invoke(salvage,new object[]{b,true,2})!;
                var alarmAt=b.Player.Pos;
                b.AlertSolid=d==0?16:d==1?12:10;Call("Frames","Observe",b);b.AlertSolid=0;
                Need((int)method.Invoke(salvage,new object[]{b,2,true})! ==2,"two slots");
                if(Call("Frames","Notice",b)==null){Need(b.Units.Count==count+2,"ordinary alarm");continue;}
                yes++;var entry=picks[0];
                Need(b.UnitAt(entry)==null&&b.Units.Count==count+1,"tracker waits");
                var copy=b.Clone(seed);copy.Player.Pos=entry;copy.Round++;
                Call("Frames","Arrive",copy);
                Need(Call("Frames","Notice",copy)!=null&&copy.Units.Count==count+1,"blocked no reroute");
                var memory=copy.Remember(null);
                var next=RecCodec.DecodeSetup(RecCodec.EncodeSetup(setup));
                next.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(memory,RecCodec.Memory),RecCodec.Memory);
                var again=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(next)),b.Cfg,seed);
                again.Round++;Call("Frames","Arrive",again);Call("Frames","Arrive",again);
                var tracker=again.UnitAt(entry);
                Need(tracker!=null&&(int)Call("Frames","Model",again,tracker)==1&&tracker.MoveCells==4&&
                    again.Units.Count==count+2,"tracker codec restore");
                Need((Pos)Get(State(again,tracker!),"Clue")==alarmAt,"blocked alarm remembers trigger cell");
                Need(b.UnitAt(entry)==null&&Call("Frames","Notice",b)!=null,"clone independence");
                b.Player.Pos=b.Grid.Steps.Select(dir=>alarmAt+dir).First(p=>b.Grid.Walkable(p)&&!b.IsOccupied(p)&&p!=entry);
                b.Round++;Call("Frames","Arrive",b);var v=b.UnitAt(entry)!;
                Need((Pos)Get(State(b,v),"Clue")==alarmAt,"alarm does not read player position on arrival");
                b.Player.Pos=b.Grid.Steps.Select(dir=>entry+dir).First(p=>b.Grid.Walkable(p)&&!b.IsOccupied(p));
                Plan(b,v);Act(b,v);Need(b.Stats.EnemyAttacks==0&&v.Pos==entry&&v.Intent.Card==K.None,"arrival is idle");
                b.Round++;Plan(b,v);Need(v.Intent.Card!=K.None,"ready on next turn");
                for(int j=0;j<3;j++){
                    method.Invoke(salvage,new object[]{b,1,true});b.Round++;Call("Frames","Arrive",b);
                }
                Need(b.Units.Count(a=>!a.IsAlly&&(int)Call("Frames","Model",b,a)==1)<=(d==2?2:1),"tracker cap");
            }
            Need(yes>0&&yes<36,"roll "+d);
            Console.WriteLine($"PASS Phase4 tracker tier={d} reserved={yes}/36; blocked, memory, clone, entry idle, cap");
        }
        for(int d=0;d<3;d++){
            var b=Room(d,2,3);
            var party=b.Units.Where(x=>!x.IsAlly).ToList();
            var cal=A(b);party.Remove(cal);
            var claw=party[0];var breaker=party[1];
            var tracker=(Unit)Call("Salvage","AddEnemy",b,new Pos(8,12),true);
            Call("Frames","Reinforce",b,tracker,1);
            Call("Frames","Reinforce",b,breaker,3);
            claw.Pos=new Pos(8,7);breaker.Pos=new Pos(12,8);
            foreach(var v in new[]{claw,tracker,breaker,cal}){
                v.Mood=Mood.Hostile;v.VisionCells=10;
                Need(!v.FeelsPain&&v.Pain==0,"mixed pain");
            }
            Force(b,claw,K.Sweep);Force(b,breaker,K.RatCharge);
            Force(b,tracker,K.Pounce);Force(b,cal,K.SeekFire);
            breaker.SuppressLayers=2;
            typeof(Battle).GetMethod("Replan",I)!.Invoke(b,new object[]{breaker});
            Need(breaker.Intent.Card==K.RatCharge&&b.ZoneCells(breaker).Count==3,"native replan");
            // Battle.Clone deliberately reseeds its independent spread / critical streams.
            // Compare two forecasts from the same snapshot and identical forecast seed.
            var original=b;
            b=original.Clone(834);var clone=original.Clone(834);
            var originalBreaker=breaker;
            breaker=b.Find(breaker.Id);
            foreach(var v in new[]{breaker,b.Find(tracker.Id),b.Find(claw.Id),b.Find(cal.Id)}){
                var twin=clone.Find(v.Id);
                Act(b,v);Act(clone,twin);
                Need(v.Pos==twin.Pos&&Heat(b,v)==Heat(clone,twin)&&b.Player.Hp==clone.Player.Hp,$"mixed clone tier={d} id={v.Id} card={v.Intent.Card} pos={v.Pos}/{twin.Pos} heat={Heat(b,v)}/{Heat(clone,twin)} hp={b.Player.Hp}/{clone.Player.Hp} rng={b.Rng.State}/{clone.Rng.State}");
            }
            Need(originalBreaker.Pos==new Pos(12,8)&&original.Player.Hp==500&&Heat(original,originalBreaker)==0,"untouched original");
            Need(breaker.Pos==new Pos(9,8)&&Heat(b,breaker)==1,"shortened mixed charge");
        }
        Console.WriteLine("PASS Phase4 combined four models, native Replan, action and clone x3");
        Console.WriteLine("PASS Phase4 "+checks+" checks");
    }
}
