using System;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using NightRun.Rules;
using HarmonyLib;

// Headless integration against the installed Rules assembly. Only renderer and
// inventory UI endpoints are substituted; movement, damage, drops and tape are native.
static class PhaseThree {
    const BindingFlags S=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    const BindingFlags I=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static int checks;
    static Action<Battle>? traceBlast;
    public static void BeforeBlast(Battle __instance)=>traceBlast?.Invoke(__instance);
    static void Check(bool ok,string why){checks++;if(!ok)throw new Exception("Phase3 "+why);}
    public static bool Completed(ref bool __result){__result=true;return false;}
    public static void Run(Assembly mod,SiteDef site,Harmony harmony){
        Type T(string n)=>mod.GetType("NightRunRatDirector."+n,true)!;
        object Call(string t,string method,params object[] args)=>T(t).GetMethod(method,S)!.Invoke(null,args)!;
        object Native(Battle b,string name,params object[] args)=>typeof(Battle).GetMethod(name,I)!.Invoke(b,args)!;
        object Get(object obj,string field)=>obj.GetType().GetField(field,I)!.GetValue(obj)!;
        void Set(object obj,string field,object v)=>obj.GetType().GetField(field,I)!.SetValue(obj,v);
        object State(Battle b,Unit u)=>Call("Machines","Of",b,u);
        bool Ready(Battle b,Unit u)=>(bool)Call("Recovery","Ready",b,u);
        bool Short(Battle b,Unit u)=>(bool)Call("Recovery","Short",b,u);
        bool Flag(Battle b,Unit u,string key)=>(bool)Get(State(b,u),key);
        void Hit(Battle b,Unit u,int dmg,WeaponClass cls=WeaponClass.Shock,bool zap=false){
            Native(b,"Hurt",u,dmg,cls,false,0,false,-1,zap,false,default(ArmorStrike));
        }
        var f=new Pos(5,8);var adj=new Pos(4,8);
        RoomSetup Setup(int d,int model){
            var rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",0,rs);Call("Frames","Trial",rs,0,834UL,model);
            return rs;
        }
        Battle Room(int d,int model,int chance=100){
            var b=new Battle(Setup(d,model),new RulesConfig{GunDropChance=chance},834){RecordEvents=true};
            b.Dark=false;b.Player.Pos=adj;b.Player.Hp=b.Player.MaxHp=1000;
            return b;
        }
        Battle Reopen(Battle b,int d,int model){
            var mem=b.Remember(null);
            var rs=Setup(d,model);
            rs.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(mem,RecCodec.Memory),RecCodec.Memory);
            var replay=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs)),b.Cfg,834);
            replay.Dark=false;replay.Player.Pos=adj;return replay;
        }
        // The old public chance getter is now just a wrapper. Check the odds
        // consumed by combat independently, including the target's dodge roll.
        var odds=typeof(Battle).GetMethod("EnemyMeleeOdds",I);
        foreach(int model in new[]{0,1,3}){
            var room=Room(1,model);var actor=room.UnitAt(f)!;
            actor.AttackHit=55;
            room.Player.Hands=new[]{new HeldItem{Weapon=new WeaponSpec{Dodge=20}},new HeldItem()};
            room.EnemyHitBonus=0;
            int expected=room.EnemyMeleeChance(actor,0,room.Player);
            room.EnemyHitBonus=13;
            Check(room.EnemyMeleeChance(actor)==expected && room.EnemyMeleeChance(actor,0,room.Player)==expected,"trial melee bonus applied twice");
            if(odds!=null){
                var roll=Native(room,"EnemyMeleeOdds",actor,0,room.Player);
                int a=(int)Get(roll,"A"),g=(int)Get(roll,"G"),p=(int)Get(roll,"P");
                Check(a==55 && g==20 && p==44 && expected==p,$"melee two rolls {model} {a}/{g}/{p}/{expected}");
            }
        }
        Console.WriteLine("PASS machine melee preview and resolution, three models, "+(odds==null?"legacy":"two rolls"));
        var current=T("Practice").GetField("Current",S)!;
        var capture=T("MachineCapture").GetField("Active",S)!;
        var playback=T("HiveStrip").GetField("Playback",S)!;
        var complete=T("StripGrid").GetMethod("get_AllRemoved",I)!;
        var hook=typeof(PhaseThree).GetMethod("Completed")!;
        harmony.Patch(complete,prefix:new HarmonyMethod(hook));
        try{
        for(int d=0;d<3;d++)for(int k=0;k<4;k++){
            string tag=d+"/"+k;
            var b=Room(d,k);var u=b.UnitAt(f)!;
            Check(!u.FeelsPain&&!Ready(b,u),"uncontrolled "+tag);
            Native(b,"FlashStun",u,b.Player,u.Pos,0);
            Check(u.StunTurns==2&&Ready(b,u)&&!Short(b,u),"flash "+tag);
            Call("Recovery","Fail",b,u);Check(!Ready(b,u),"standing tamper");
            u.StunFreeRound=b.Round;Hit(b,u,0);
            Check(!Ready(b,u)&&!u.ShockStunned,"protected does not unlock");
            u.StunFreeRound=0;Hit(b,u,0);
            Check(!u.ShockStunned&&u.StunTurns==0&&!Ready(b,u),"armed immune to shock");
            Native(b,"FlashStun",u,b.Player,u.Pos,2);
            Check(u.StunTurns==0&&!Ready(b,u),"armed immune to flash");
            b=Room(d,k);u=b.UnitAt(f)!;Hit(b,u,0);
            Check(u.ShockStunned&&u.StunTurns==2&&Ready(b,u),"ordinary control unlocks");
            u.StunTurns=3;Hit(b,u,0);Check(u.StunTurns==3,"max not sum");
            b=Room(d,k);u=b.UnitAt(f)!;u.StunFreeRound=b.Round;Hit(b,u,0);
            Check(u.StunTurns==0&&!Ready(b,u),"protected zero");
            u.Hp=1;u.StunFreeRound=0;Hit(b,u,0);
            Check(u.Hp==1&&u.StunTurns==2&&!u.Down&&Ready(b,u),"zero damage "+tag);
            var prev=u.Pos;
            Check(b.Apply(BattleAction.EndTurn())&&u.Pos==prev&&u.StunTurns==1&&Ready(b,u),"first skip "+tag);
            Check(b.Apply(BattleAction.EndTurn())&&u.Pos==prev&&u.StunTurns==0&&!Ready(b,u),"second skip "+tag);
            Hit(b,u,0);Check(u.StunTurns==0,"native free round");
            b=Room(d,k);u=b.UnitAt(f)!;u.Hp=1;Hit(b,u,0);Hit(b,u,20,WeaponClass.Blunt);
            Check(u.Down&&!Short(b,u)&&!Ready(b,u),"ordinary final damage");
            u.ShockStunned=true;u.StunTurns=2;
            Check(!Ready(b,u)&&!Ready(b,b.Player),"stale flag");
            b=Room(d,k);u=b.UnitAt(f)!;u.Hp=1;
            foreach(var other in b.Units.Where(x=>!x.IsAlly&&x!=u))other.Down=true;
            b.AlarmRunnerId=u.Id;
            var m=State(b,u);Set(m,"Committed",true);Set(m,"Charging",true);
            Hit(b,u,5,k%2==0?WeaponClass.Shock:WeaponClass.Blunt,k%2==1);
            Check(b.Cleared&&u.Down&&u.Hp==0&&Short(b,u)&&Ready(b,u),"last short "+tag);
            Check(!Flag(b,u,"Committed")&&!Flag(b,u,"Charging")&&b.AlarmRunnerId==-1&&u.Intent.Kind==IntentKind.None,"cancel order");
            Check(b.Stats.Kills==1&&b.Events.Count(x=>x.Type==EventType.Cleared)==1,"one clear");
            Check(ReferenceEquals(Call("Recovery","At",b,f),u),"body right click");
            var clone=b.Clone(123);var copy=clone.Find(u.Id);
            Check(Short(clone,copy)&&Ready(clone,copy),"copy");
            copy.Body=BodyState.Dead;copy.StunTurns=2;
            Check(!Short(clone,copy)&&!Ready(clone,copy)&&Short(b,u),"dead and clone isolation");
            b.Player.Pos=new Pos(3,8);Check(!Ready(b,u),"short far");
            b.Grid.Set(new Pos(4,8),Terrain.FullCover);
            Check(!b.CanSee(b.Player.Pos,u.Pos)&&!(bool)Call("Recovery","Candidate",b,u),"blocked line of sight");
            b.Grid.Set(new Pos(4,8),Terrain.Floor);
            b.Player.Pos=adj;
            // Pre-0.8.4.10 room with legacy retry lock and saved panel.
            Set(m,"RetryRound",b.Round);
            Check(!Ready(b,u)&&!(bool)Call("StripTrial","Resolve",b,u),"short locked");
            Set(m,"Panel","panel-progress-"+tag);
            var again=Reopen(b,d,k);var shell=again.Find(u.Id);
            Check(shell!=null&&Short(again,shell)&&shell.Pos==f&&!Ready(again,shell),"restore short and retry "+tag);
            Check((int)Call("Frames","Model",again,shell!)==k&&(string)Get(State(again,shell!),"Panel")=="panel-progress-"+tag,"progress "+tag);
            Check(again.GunDrops().Count==0&&again.CasingCarriers().Count==0&&again.Stats.Kills==0&&again.Cleared,"no duplicate reward or kill");
            Check(again.Apply(BattleAction.EndTurn())&&Ready(again,shell!)&&shell!.Hp==0,"next turn unlock");
            Check((bool)Call("StripTrial","Resolve",again,shell!)&&!Ready(again,shell!)&&again.Stats.Kills==0,"revisit once");
            Check(!(bool)Call("StripTrial","Resolve",again,shell!)&&Reopen(again,d,k).Find(u.Id)==null,"no revival");
            b.Round++;Check(Ready(b,u)&&(bool)Call("StripTrial","Resolve",b,u)&&b.Stats.Kills==1,"finish original");
            Check(!Ready(b,u)&&!(bool)Call("StripTrial","Resolve",b,u)&&b.Events.Count(x=>x.Type==EventType.Cleared)==1,"no repeat");
        }
        Console.WriteLine("PASS Phase3 D03-D07 four models x three tiers, native flashes, protected and two skipped turns, damage source, body, clear, memory and retry");
        // A native recorder and real Search action with the renderer's "all removed" gate substituted.
        var live=T("HiveStrip").GetField("Live",S)!;
        void Commit(Battle b,Unit u,RoomRecorder? film=null){
            var trial=Activator.CreateInstance(T("StripTrial"),true)!;
            var context=Activator.CreateInstance(T("Practice"),I,null,new object[]{b,trial},null)!;
            var looks=Activator.CreateInstance(T("ClawLooks"),I,null,new object[]{b,834UL},null)!;
            Set(context,"Looks",looks);
            live.SetValue(null,context);
            try{
                var grid=trial.GetType().GetMethod("State",I)!.Invoke(trial,new object[]{u})!;
                Check((int)Get(grid,"Model")== (int)Get(State(b,u),"Kind"),"panel identity");
                Set(trial,"Grid",grid);Set(trial,"Target",u);Set(trial,"confirming",true);
                int id=(int)T("HiveStrip").GetField("Base",S)!.GetRawConstantValue()!+u.Id;
                var a=BattleAction.Search(id);a.ActorId=b.Player.Id;
                var kills=b.Stats.Kills;var before=u.Down;var ammo=u.Gun?.Loaded;
                Check(b.CanApply(a,out _)&&b.Stats.Kills==kills&&u.Down==before&&u.Gun?.Loaded==ammo,"preview");
                Check((film==null?b.Apply(a):film.Apply(b,a))&&u.Down&&Flag(b,u,"Stripped")&&b.Stats.Kills==kills+(before?0:1),"commit");
                Check(!b.CanApply(a,out _)&&!Ready(b,u)&&u.Gun?.Loaded==ammo,"second blocked");
            }finally{live.SetValue(null,null);}
        }
        foreach(int d in new[]{0,1,2})foreach(int chance in new[]{0,100})foreach(int mode in new[]{0,1,2}){
            var b=Room(d,2,chance);var u=b.UnitAt(f)!;var m=State(b,u);
            u.Gun.Loaded=1;u.Gun.Jammed=true;u.SpareMags=1;
            Native(b,"FlashStun",u,b.Player,u.Pos,0);
            Check(!Flag(b,u,"Rolled")&&b.GunDrops().Count==0&&Ready(b,u),"stun has no loot");
            var failed=b.Clone(77);var bad=failed.Find(u.Id);
            Call("Recovery","Fail",failed,bad);Check(!Ready(failed,bad)&&!Flag(failed,bad,"Rolled"),"tamper no roll");
            Hit(b,u,0);
            if(mode==0)Commit(b,u);
            else {
                u.Hp=1;Hit(b,u,6,mode==1?WeaponClass.Shock:WeaponClass.Blunt);
                Check(Ready(b,u)==(mode==1)&&Flag(b,u,"Rolled"),"down roll");
                if(mode==1){
                    var keep=u.LeavesGun;b.Cfg.GunDropChance=100-chance;Commit(b,u);
                    Check(u.LeavesGun==keep&&b.Stats.Kills==1,"no reroll after short");
                }
            }
            Check(Flag(b,u,"Rolled")&&Flag(b,u,"Kept")== (chance==100)&&u.LeavesGun==(chance==100),"retained decision");
            var first=b.GunDrops().Single(x=>x.UnitId==u.Id);
            Check(first.GunLeft==(chance==100)&&first.SpareMags==1&&first.Loaded==1&&first.Jammed&&
                first.GunId==u.Gun.Weapon.Id&&first.Mods.SequenceEqual(u.GunMods),"native snapshot");
            Check(!Flag(b,u,"Offered")&&b.GunDrops().Count==1,"peek");
            capture.SetValue(null,b);
            try{
                playback.SetValue(null,1);
                Check(b.GunDrops().Count==1&&!Flag(b,u,"Offered"),"replay cannot consume capture");
                playback.SetValue(null,0);
                Check(b.GunDrops().Count==1&&Flag(b,u,"Offered")&&b.GunDrops().Count==0,"capture once");
            }finally{capture.SetValue(null,null);playback.SetValue(null,0);}
            Check(Reopen(b,d,2).GunDrops().Count==0,"no loot on return");
        }
        {
            var b=Room(1,2,0);var u=b.UnitAt(f)!;u.Hp=1;u.SpareMags=0;Hit(b,u,9);
            Check(Flag(b,u,"Rolled")&&!Flag(b,u,"Kept")&&b.GunDrops().Count==0,"nothing retained");
            var other=Setup(0,0);other.SiteId=Sites.DenId;
            var normal=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(other)),new RulesConfig(),834);
            var human=normal.UnitAt(f)!;normal.Player.Pos=adj;
            Hit(normal,human,0);
            Check(human.StunTurns==1&&!Ready(normal,human)&&State(normal,human)==null,"foreign isolation");
        }
        Console.WriteLine("PASS Phase3 W05/W06 all tiers, standing / short / ordinary down, both rolls, no spares, clone and capture isolation");
        for(int d=0;d<3;d++)for(int k=0;k<4;k++){
            var trial=Activator.CreateInstance(T("Practice"),I,null,new object[]{0,d,834UL,k,true},null)!;
            var b=(Battle)Get(trial,"Room");b.Player.Pos=adj;b.Dark=false;
            var u=b.UnitAt(f)!;
            current.SetValue(null,trial);
            var gate=new object[]{b,null!};
            try{
                Check(!(bool)Call("MachineCapture","Prefix",gate)&&capture.GetValue(null)==null,"practice blocks capture");
            }finally{Call("MachineCapture","Finalizer",gate[1]);current.SetValue(null,null);}
            var hand=b.Player.Hands[0]!;
            var a=BattleAction.Zap(0,u.Id);
            var valid=b.CanApply(a,out var why); 
            Check(hand!=null&&hand.Weapon.Zap==ZapKind.StunGun&&hand.Loaded>0&&!TwoHands.Blocked(b.Player.Hands,0)&&valid,"trial option "+hand?.Weapon?.Zap+" left="+hand?.Loaded+" dual="+TwoHands.Blocked(b.Player.Hands,0)+" why="+why);
            int left=hand!.Loaded;hand.Loaded=0;
            Check(!b.CanApply(a,out _)&&!Ready(b,u),"no charge");
            hand.Loaded=left;
            Check(b.Apply(a)&&hand.Loaded==left-1,"native trial action");
        }
        int hit=0,miss=0;
        for(ulong seed=1;seed<=60;seed++){
            var rs=Setup(0,2);var kit=HeldItem.Of(Weapons.Melee("stun_gun",WeaponClass.Shock,new RulesConfig()));
            kit.Cap=kit.Loaded=4;rs.Loadout=new NightRun.Rules.Loadout{Left=kit};
            var b=new Battle(rs,new RulesConfig(),seed){RecordEvents=true};b.Player.Pos=adj;b.Dark=false;
            var u=b.UnitAt(f)!;u.Hp=1;
            var a=BattleAction.Zap(0,u.Id);Check(b.Apply(a),"zap action");
            if(b.Events.Any(x=>x.Type==EventType.ZapMiss)){
                miss++;Check(!Short(b,u)&&!Ready(b,u)&&u.Hp==1,"miss");
            }else{hit++;Check(b.Events.Any(x=>x.Type==EventType.ZapHit)&&Ready(b,u)&&Short(b,u)==u.Down,"hit or resist");}
        }
        Check(hit>0&&miss>0,"sample covers both");
        Console.WriteLine("PASS Phase3 D04/D05 actual controlled actions hit="+hit+" miss="+miss+" empty=12");

        int tapes=0;
        foreach(int d in new[]{0,1,2})foreach(int k in new[]{0,1,2,3})foreach(bool shorted in new[]{false,true}){
            var setup=Setup(d,k);
            var b=new Battle(setup,new RulesConfig(),834){RecordEvents=true};
            var tape=RoomRecorder.Start(b,setup,834,null);
            b.Player.Pos=adj;b.Dark=false;
            var u=b.UnitAt(f)!;
            if(shorted){u.Hp=1;Hit(b,u,10);}
            else Native(b,"FlashStun",u,b.Player,f,0);
            Check(Ready(b,u)&&Short(b,u)==shorted,"record precondition");
            Commit(b,u,tape);
            Check(!tape.Broken,"record intact");
            var result=RoomReplay.Run(tape.Finish(b,null),null);
            Check(result.Ok&&result.Matched==result.Steps&&result.Matched>0,"replay "+d+"/"+k+"/"+shorted+" "+result.Error+" "+result.FailWhat);
            Check((int)playback.GetValue(null)! ==0,"isolated");
            tapes++;
        }
        Console.WriteLine("PASS Phase3 D01/D06/W06 native Search and replay x"+tapes+" on standing and shorted models");

        int blasts=0;
        int Due(Battle b,Unit u)=>(int)Get(State(b,u),"BlastRound");
        bool Armed(Battle b,Unit u)=>(bool)Call("MachineSelfDestruct","Armed",b,u);
        string? Tip(Battle b,Pos p)=>(string?)Call("SelfDestructView","Warning",b,p);
        void Alone(Battle b,Unit u){
            foreach(var other in b.Units.Where(x=>!x.IsAlly&&x!=u)){
                other.Down=true;other.Body=BodyState.Dead;other.Hp=0;
            }
        }
        foreach(int d in new[]{0,1,2})foreach(int k in new[]{0,1,2,3})foreach(int mode in new[]{0,1,2}){
            string tag=$"fuse {d}/{k}/{mode}";
            var setup=Setup(d,k);
            var b=new Battle(setup,new RulesConfig(),834){RecordEvents=true};
            var tape=RoomRecorder.Start(b,setup,834,null);
            b.Dark=false;b.Player.Pos=adj;b.Player.Hp=b.Player.MaxHp=1000;
            var u=b.UnitAt(f)!;Alone(b,u);
            if(mode==1){u.Hp=1;Hit(b,u,10);}else Native(b,"FlashStun",u,b.Player,f,0);
            Check(Ready(b,u),tag+" eligible");
            int round=b.Round;
            int power=new[]{25,35,35,200}[k];
            int radius=new[]{1,2,2,5}[k];
            tape.Sync(b);
            Call("Recovery","Fail",b,u);
            tape.Sync(b);
            Check(Due(b,u)==round+1&&Armed(b,u)&&!Ready(b,u)&&!Flag(b,u,"Stripped"),tag+" deadline");
            if(!u.Down){
                Native(b,"KnockBack",b.Player,u);
                Check(u.Pos==f,tag+" anchored");
            }
            var justArmed=Reopen(b,d,k);
            Check(Due(justArmed,justArmed.Find(u.Id))==justArmed.Round+1,tag+" full turn after immediate re-entry");
            Check(Tip(justArmed,f)!.Contains("半径 "+radius)&&
                (int)Get(State(justArmed,justArmed.Find(u.Id)),"BreakerRadius")== (k==3?5:0),tag+" radius after re-entry");
            Check(Tip(b,f)!.Contains("下回合")&&Tip(b,adj)!.Contains("减伤前 "+power)&&Tip(b,f)!.Contains("半径 "+radius),tag+" warning");
            var sample=b.Clone(123);
            Check(sample.Apply(BattleAction.EndTurn())&&sample.Apply(BattleAction.EndTurn())&&
                !Armed(sample,sample.Find(u.Id))&&b.Round==round&&Armed(b,u)&&b.Player.Hp==1000,tag+" sandbox");
            if(mode==2){u.Hp=1;Hit(b,u,20,WeaponClass.Blunt);Check(u.Down&&Armed(b,u),tag+" prekill");}
            int kills=b.Stats.Kills;
            Check(tape.Apply(b,BattleAction.EndTurn())&&b.Round==round+1&&u.Pos==f&&b.Player.Hp==1000&&
                !b.Events.Any(e=>e.Type==EventType.GrenadeBlast)&&Armed(b,u),tag+" not early");
            Native(b,"FlashStun",u,b.Player,f,3);if(!u.Down)Hit(b,u,0);
            Call("Recovery","Fail",b,u);
            Check(Due(b,u)==b.Round&&u.StunTurns==0&&!u.ShockStunned&&!Ready(b,u)&&
                !((bool)Call("HiveOrders","Eligible",b,u,1))&&!((bool)Call("StripTrial","Resolve",b,u))&&
                Tip(b,f)!.Contains("本回合"),tag+" locked");
            var re=Reopen(b,d,k);
            var shell=re.Find(u.Id);
            Check(shell!=null&&Armed(re,shell)&&Due(re,shell)==re.Round&&shell.Pos==f&&
                !Ready(re,shell)&&shell.Down==u.Down,tag+" reentry");
            re.Player.Hp=re.Player.MaxHp=1000;
            Check(re.Apply(BattleAction.EndTurn())&&re.Player.Hp==1000-power&&!Armed(re,shell!)&&
                re.Stats.Kills==(mode==0?1:0),tag+" reentry blast hp="+re.Player.Hp);
            Check(tape.Apply(b,BattleAction.EndTurn())&&b.Round==round+2&&b.Player.Hp==1000-power&&u.Down&&u.Body==BodyState.Dead&&
                b.Stats.Kills==kills+(mode==0?1:0)&&!Armed(b,u)&&Tip(b,f)==null&&!Ready(b,u),tag+" damage "+b.Player.Hp);
            Check(b.Events.Count(e=>e.Type==EventType.GrenadeBlast&&e.UnitId==u.Id&&e.To==f&&e.From==f)==1,tag+" one event");
            Check(!Flag(b,u,"Stripped")&&Due(b,u)==-1,tag+" separate from successful salvage");
            Call("Recovery","Fail",b,u);
            Check(tape.Apply(b,BattleAction.EndTurn())&&b.Player.Hp==1000-power&&b.Stats.Kills==1&&!Armed(b,u),tag+" no repeat");
            var result=RoomReplay.Run(tape.Finish(b,null),null);
            Check(!tape.Broken&&result.Ok&&result.Matched==result.Steps&&result.Matched>0,tag+" replay "+result.Error+" "+result.FailWhat);
            blasts++;
        }
        Console.WriteLine("PASS self-destruct x"+blasts+" matched tapes, standing / shorted / pre-killed, all models and difficulties, control immunity, full turn, clone and re-entry");
        int rings=0;
        foreach(bool wall in new[]{false,true})foreach(bool diagonal in new[]{false,true})
        foreach(int distance in Enumerable.Range(0,9)){
            var b=Room(1,3);var u=b.UnitAt(f)!;
            Alone(b,u);
            for(int x=2;x<=18;x++)for(int y=0;y<=16;y++)b.Grid.Set(new Pos(x,y),Terrain.Floor);
            u.Pos=new Pos(10,8);
            if(distance==0){u.Hp=1;Hit(b,u,10);} // Player may stand on a shorted body.
            Call("Recovery","Fail",b,u);
            b.Player.Pos=new Pos(10+distance,8-(diagonal?distance:0));
            if(wall&&distance>1)b.Grid.Set(new Pos(11,diagonal?7:8),Terrain.FullCover);
            int raw=wall&&distance>1?0:new[]{200,200,200,200,140,80,0,0,0}[distance];
            var cells=(List<Pos>)Call("MachineSelfDestruct","Cells",b,State(b,u));
            if(!wall)Check(cells.Count==121,"breaker 11x11 cells="+cells.Count);
            var note=Tip(b,b.Player.Pos);
            string label=distance+"/"+wall+"/"+diagonal;
            Check(cells.Contains(b.Player.Pos)==(raw>0),"tint "+label);
            Check(raw==0?note==null:note!.Contains("减伤前 "+raw)&&note.Contains("半径 5 格")&&
                note.Contains("0–3 格 200 · 4 格 140 · 5 格 80"),"ring preview "+label);
            b.Round++;Call("MachineSelfDestruct","Resolve",b);
            Check(b.Player.Hp==1000-raw,"breaker falloff "+label+" hp="+b.Player.Hp);
            rings++;
        }
        Console.WriteLine("PASS breaker 3/4/5 rings 200/140/80, 0..8 straight and diagonal, cover and preview x"+rings);
        foreach(int distance in new[]{2,3,4,5,6,7,8}){
            var setup=Setup(1,3);
            var b=new Battle(setup,new RulesConfig(),834){RecordEvents=true};
            var tape=RoomRecorder.Start(b,setup,834,null);
            b.Dark=false;b.Player.Pos=adj;b.Player.Hp=b.Player.MaxHp=1000;
            var u=b.UnitAt(f)!;Alone(b,u);Native(b,"FlashStun",u,b.Player,f,0);
            Check(Ready(b,u),"wide eligible");tape.Sync(b);
            Call("Recovery","Fail",b,u);tape.Sync(b);
            for(int x=5;x<=13;x++)b.Grid.Set(new Pos(x,8),Terrain.Floor);
            b.Player.Pos=new Pos(5+distance,8);
            Check(tape.Apply(b,BattleAction.EndTurn())&&tape.Apply(b,BattleAction.EndTurn()),"wide ends");
            int expected=distance<=3?200:distance==4?140:distance==5?80:0;
            Check(b.Player.Hp==1000-expected,"wide hp "+distance+"="+b.Player.Hp);
            var result=RoomReplay.Run(tape.Finish(b,null),null);
            Check(result.Ok&&result.Matched==result.Steps&&result.Matched>0,"wide replay "+distance+" "+result.Error);
        }
        Console.WriteLine("PASS 7 wide breaker boundary replays");
        var preview=T("Machines").GetMethod("Preview",S)!.CreateDelegate<Func<Battle,object?>>();
        var warning=T("SelfDestructView").GetMethod("Warning",S)!.CreateDelegate<Func<Battle,Pos,string?>>();
        Dictionary<Pos,bool> Tiles(object snapshot)=>(Dictionary<Pos,bool>)Get(snapshot,"Tiles");
        {
            // Same layout and blast origin as the slow 0.8.4.11 FrameLab sample.
            var setup=new RoomSetup{SiteId=site.Id,Difficulty=RunDifficulty.Expert,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",5,setup);Call("Frames","Trial",setup,5,834UL,3);
            var b=new Battle(setup,new RulesConfig(),834);
            var u=b.Units.First(x=>!x.IsAlly&&State(b,x)!=null&&(int)Get(State(b,x),"Kind")==3);
            u.Pos=new Pos(6,8);b.Round=2;
            Call("Recovery","Fail",b,u);
            var plan=preview(b)!;
            var native=b.ThrownBlastCells(u.Pos,5);
            Check(b.Grid.W==21&&b.Grid.H==15&&native.Count==51&&Tiles(plan).Keys.ToHashSet().SetEquals(native),"relay G09 native area="+native.Count);
            Check(warning(b,u.Pos)!.Contains("下回合")&&b.ThrownBlastCells(u.Pos,7).Count==57,"relay old/new");

            // Invoke the actual UGUI geometry builder with a managed VertexHelper.
            // Avoid live Canvas and GameObject access in the headless runner.
            var tileType=T("BlastTiles");
            var batch=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(tileType);
            Set(batch,"cells",native);Set(batch,"size",40f);
            var draw=tileType.GetMethod("OnPopulateMesh",I|BindingFlags.DeclaredOnly)!;
            var helper=draw.GetParameters()[0].ParameterType;
            using var mesh=(IDisposable)Activator.CreateInstance(helper)!;
            draw.Invoke(batch,new object[]{mesh});
            int vertices=(int)helper.GetProperty("currentVertCount")!.GetValue(mesh)!;
            int indices=(int)helper.GetProperty("currentIndexCount")!.GetValue(mesh)!;
            Check(vertices==native.Count*4&&indices==native.Count*6,"mesh vertices/indices");
            var badge=T("SelfDestructView+Badge");
            Check(badge.GetField("Text",S)!.GetValue(null) is Delegate,"bind native Ui.Text");

            // An unchanged refresh must exit before touching even one Unity component.
            var overlayType=T("SelfDestructView+Overlay");
            var overlay=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(overlayType);
            Set(overlay,"shown",plan);Set(overlay,"cell",40f);Set(overlay,"ox",22f);Set(overlay,"oy",33f);
            var sync=overlayType.GetMethod("Sync",I)!;
            var args=new object[]{plan,b.Grid,40f,22f,33f};
            foreach(var pos in native){
                Check(warning(b,pos)!=null&&ReferenceEquals(preview(b),plan),"relay hover "+pos);
                sync.Invoke(overlay,args);
            }
            Console.WriteLine($"PASS relay G09 {native.Count} cells, UGUI mesh {vertices} vertices/{indices} indices, native label binding, 51 unchanged overlay updates without Unity object access");
        }
        {
            var b=Room(1,3);var u=b.UnitAt(f)!;
            Check(preview(b)==null,"no warning before arming");
            u.Pos=new Pos(10,8);
            for(int x=5;x<=15;x++)for(int y=3;y<=13;y++)b.Grid.Set(new Pos(x,y),Terrain.Floor);
            b.Doors.Clear();
            var barrier=new Pos(11,8);var target=new Pos(15,8);
            var door=new Door{Pos=barrier,Open=true};
            b.Doors.Add(door);
            Call("Recovery","Fail",b,u);
            var initial=preview(b)!;
            var hints=Tiles(initial).Keys.ToDictionary(p=>p,p=>warning(b,p));
            Check(hints.Count==121&&hints[target]!.Contains("减伤前 80")&&Tiles(initial).Values.All(x=>!x),"all orange");
            var points=hints.Keys.ToArray();
            for(int i=0;i<500;i++)warning(b,points[i%points.Length]);
            var timer=new System.Diagnostics.Stopwatch();
            long before=GC.GetAllocatedBytesForCurrentThread();
            timer.Start();
            for(int i=0;i<10000;i++){
                var p=points[i%points.Length];
                if(!ReferenceEquals(initial,preview(b))||!ReferenceEquals(hints[p],warning(b,p)))
                    throw new Exception("hover recomputed at "+i);
            }
            timer.Stop();
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Check(allocated==0,"preview allocation="+allocated);
            Console.WriteLine($"PASS 10000 preview + warning cache hits on 121 cells, {allocated} allocated bytes, {timer.Elapsed.TotalMilliseconds:F2} ms (offline, no Unity rendering)");
            var clone=b.Clone(321);
            Check(!ReferenceEquals(initial,preview(clone))&&ReferenceEquals(initial,preview(b)),"battle isolation");
            door.Open=false;
            Check(warning(b,target)==null&&!Tiles(preview(b)!).ContainsKey(target),"door closed");
            door.Open=true;
            Check(warning(b,target)!.Contains("减伤前 80"),"door reopened");
            b.Grid.Set(barrier,Terrain.FullCover);
            Check(warning(b,target)==null&&!Tiles(preview(b)!).ContainsKey(target),"cover added");
            b.Grid.Set(barrier,Terrain.Floor);
            Check(warning(b,target)!=null&&Tiles(preview(b)!).Count==121,"cover removed");
            b.Round++;
            Check(warning(b,target)!.Contains("本回合")&&Tiles(preview(b)!).Values.All(x=>x),"all due");
            b.Player.Pos=target;
            b.Grid.Set(barrier,Terrain.FullCover); // no view update before damage
            Call("MachineSelfDestruct","Resolve",b);
            Check(b.Player.Hp==1000&&preview(b)==null&&warning(b,target)==null,"native impact ignores cached preview");
            Console.WriteLine("PASS preview invalidation: doors, cover, clone, round, independent impact and cleanup");
        }
        foreach(bool simultaneous in new[]{true,false}){
            var b=Room(1,3);var a=b.UnitAt(f)!;
            var c=b.Units.First(x=>x!=a&&!x.IsAlly&&State(b,x)!=null);
            c.Pos=new Pos(6,8);b.Grid.Set(c.Pos,Terrain.Floor);c.Hp=1;
            Call("Recovery","Fail",b,a);
            var first=preview(b);
            if(simultaneous)Call("Recovery","Fail",b,c);
            b.Round++;
            if(!simultaneous)Call("Recovery","Fail",b,c);
            Check(!ReferenceEquals(first,preview(b))&&Tiles(preview(b)!)[c.Pos]&&
                warning(b,c.Pos)!.Split("敌方行动结束后自爆").Length==3,"overlap has both hints and red priority");
            Call("MachineSelfDestruct","Resolve",b);
            Check(simultaneous?preview(b)==null:!Tiles(preview(b)!)[c.Pos],"remove only expired tiles");
            Check(c.Down&&Armed(b,c)==!simultaneous,"collateral damage and independent timer");
            var ids=b.Events.Where(e=>e.Type==EventType.GrenadeBlast).Select(e=>e.UnitId).ToArray();
            Check(ids.SequenceEqual(simultaneous?new[]{a.Id,c.Id}.OrderBy(x=>x).ToArray():new[]{a.Id}),"stable order");
            b.Round++;Call("MachineSelfDestruct","Resolve",b);
            Check(b.Events.Count(e=>e.Type==EventType.GrenadeBlast)==2&&!Armed(b,c),"both explode once");
        }
        Console.WriteLine("PASS breaker 200/140/80/0, cover and preview, friendly fire, multiple deadlines and no chain reaction");

        // Observe KickClock at the actual blast, after the native per-actor EnemyKickRest.
        var emitBlast=typeof(Battle).GetMethod("EmitBlast",I)!;
        var trace=typeof(PhaseThree).GetMethod("BeforeBlast",S)!;
        harmony.Patch(emitBlast,prefix:new HarmonyMethod(trace));
        try{
            var b=Room(2,3);var u=b.UnitAt(f)!;int trigger=b.Round;
            foreach(var actor in b.Units.Where(x=>!x.IsAlly))actor.Mood=Mood.Hostile;
            Native(b,"FlashStun",u,b.Player,u.Pos,2);
            Call("Recovery","Fail",b,u);b.Player.AP=0;
            var others=b.Units.Where(x=>!x.IsAlly&&x!=u).ToArray();
            int Clock(Unit x)=>(int)Get(x,"KickClock");
            int sourceClock=Clock(u);
            Check(b.Apply(BattleAction.EndTurn())&&b.Player.AP>0&&b.Round==trigger+1,"zero AP still gets a full turn");
            var previous=others.Select(Clock).ToArray();
            int[]? atBlast=null;
            traceBlast=room=>{if(room==b)atBlast=others.Select(Clock).ToArray();};
            Check(b.Apply(BattleAction.EndTurn())&&b.Events.Any(e=>e.Type==EventType.GrenadeBlast&&e.UnitId==u.Id),"blast after actors");
            Check(atBlast!=null&&others.Length>0&&atBlast.SequenceEqual(others.Select(Clock))&&
                atBlast.Zip(previous,(now,then)=>now>then).All(x=>x)&&Clock(u)==sourceClock,
                "enemy clocks at blast "+string.Join(",",atBlast??Array.Empty<int>())+" previous="+string.Join(",",previous));
            Console.WriteLine("PASS actor order, no normal turn for source, zero AP, other enemy actions before blast="+others.Length);
        }finally{traceBlast=null;harmony.Unpatch(emitBlast,trace);}
        {
            var b=Room(0,3);var u=b.UnitAt(f)!;Alone(b,u);
            b.Player.Hp=b.Player.MaxHp=50;
            Call("Recovery","Fail",b,u);
            Check(b.Apply(BattleAction.EndTurn())&&!b.IsOver,"survive warning turn");
            int round=b.Round;
            Check(b.Apply(BattleAction.EndTurn())&&b.IsOver&&b.Round==round&&b.Player.Down,"lethal blast ends battle before next round");
            Console.WriteLine("PASS lethal self-destruct stops further settlement");
        }

        // Cancel a prepared native job before it has a request. No network calls.
        var director=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T("Director"));
        var slot=T("DrawFromPatch").GetField("Schedule",S)!;
        int cancellations=0;
        foreach(int d in new[]{0,1,2}){
            var b=Room(d,2,100);var u=b.UnitAt(f)!;u.Mood=Mood.Hostile;u.Hp=1;
            var baseline=b.Clone(b.Rng.State);var control=baseline.Find(u.Id);
            var snap=Call("HiveOrders","Capture",b,new HashSet<int>());
            var order=Activator.CreateInstance(T("CardSchedule"),true)!;
            Set(order,"Battle",b);Set(order,"PlayerAt",b.Player.Pos);Set(order,"Round",b.Round);
            Set(order,"Picks",new Dictionary<int,CardKind>{{u.Id,CardKind.SeekFire}});
            var job=Activator.CreateInstance(T("Director").GetNestedType("CardJob",I)!,I,null,
                new object[]{order,BattleAction.EndTurn()},null)!;
            Set(job,"Snapshot",snap);Set(director,"cardJob",job);
            slot.SetValue(null,order);
            T("Director").GetMethod("CancelCardRequest",I)!.Invoke(director,null);
            if(slot.GetValue(null)!=null||Get(director,"cardJob")!=null||
                u.Intent.Kind!=control.Intent.Kind||u.Intent.Card!=control.Intent.Card||!u.Cards.Pile.SequenceEqual(control.Cards.Pile))
                throw new Exception("Phase3 interrupted order");
            Hit(b,u,10);Hit(baseline,control,10);
            var loot=b.GunDrops().Single();var expected=baseline.GunDrops().Single();
            if(!Short(b,u)||!Short(baseline,control)||loot.GunLeft!=expected.GunLeft||
               loot.Loaded!=expected.Loaded||loot.SpareMags!=expected.SpareMags||loot.GunId!=expected.GunId||
               (bool)Call("HiveOrders","Eligible",b,u,1))throw new Exception("Phase3 cancellation drop");
            cancellations++;
        }
        Console.WriteLine("PASS Phase3 W06 offline cancel vs baseline, no live request, tiers="+cancellations);

        }finally{current.SetValue(null,null);capture.SetValue(null,null);playback.SetValue(null,0);harmony.Unpatch(complete,hook);}
        Console.WriteLine("PASS Phase3 "+checks+" checks");
    }
}
