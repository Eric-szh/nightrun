using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

static class PhaseTwo {
    const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static int checks;
    static void Check(bool ok,string reason){checks++;if(!ok)throw new Exception("Phase2 "+reason);}
    internal static void Run(Assembly mod,SiteDef site){
        Type T(string n)=>mod.GetType("NightRunRatDirector."+n,true)!;
        object Call(string t,string method,params object[] args)=>T(t).GetMethod(method,S)!.Invoke(null,args)!;
        object Native(Battle b,string name,params object[] args)=>typeof(Battle).GetMethod(name,I)!.Invoke(b,args)!;
        object State(Battle b,Unit u)=>Call("Machines","Of",b,u);
        object Get(object m,string name)=>m.GetType().GetField(name,I)!.GetValue(m)!;
        void Set(object m,string name,object v)=>m.GetType().GetField(name,I)!.SetValue(m,v);
        void Plan(Battle b,Unit u)=>u.Brain.Plan(b,u,new HashSet<int>());
        void Act(Battle b,Unit u)=>u.Brain.Act(b,u);
        var expected=new[]{
            new[]{K.SeekFire,K.Volley,K.Volley,K.Spray,K.PinShot,K.Hesitate},
            new[]{K.SeekFire,K.Volley,K.Volley,K.Spray,K.PinShot,K.GunSuppress},
            new[]{K.SeekFire,K.Volley,K.GunSuppress,K.GunCross,K.GunHeadshot,K.GunFlash}
        };
        RoomSetup Setup(int d,int force=2){
            var rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",0,rs);Call("Frames","Trial",rs,0,834UL,force);return rs;
        }
        // Duct, 0.8.3.2 master trial. Investigating J13 from J08 must advance.
        void CheckDuct(){
            var north=new Pos(9,7);var middle=new Pos(9,8);var south=new Pos(9,12);
            var boxAt=new Pos(1,8);var vault=new Pos(21,1);
            void Require(bool ok,string reason){if(!ok)throw new Exception("Duct "+reason);}
            foreach(int d in new[]{2,0,1}){
                var prior=Setup(d,2);
                // This recording also predates the C07 passage and C11 cover removal.
                var wall=prior.Map[6].ToCharArray();wall[2]='#';prior.Map[6]=new string(wall);
                var cover=prior.Map[10].ToCharArray();cover[2]='h';prior.Map[10]=new string(cover);
                var oldRow=prior.Map[8].ToCharArray();
                oldRow[1]='.';oldRow[9]='C';prior.Map[8]=new string(oldRow);
                var fromRecord=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(prior)),new RulesConfig(),834);
                var cal=fromRecord.UnitAt(new Pos(5,8))!;
                Require(fromRecord.Containers[1].Pos==middle&&fromRecord.Grid.Walkable(boxAt)&&
                    State(fromRecord,cal)!=null&&cal.Gun!=null,"old recording retains J09 and model");
                var rs=Setup(d,0);rs.Dark=true;
                var b=new Battle(rs,new RulesConfig(),834);
                var u=b.UnitAt(new Pos(11,9))!;
                Require(u!=null&&b.UnitAt(north)==null&&b.UnitAt(south)==null,"fixture");
                b.Player.Pos=new Pos(2,11);
                u!.Pos=north;u.Mood=Mood.Hostile;
                var m=State(b,u);Set(m,"Alerted",true);Set(m,"HasClue",true);Set(m,"Clue",south);
                string Path(Pos p)=>((char)('A'+p.X)).ToString()+(p.Y+1).ToString("D2");
                var trace=new List<string>{Path(u.Pos)};
                for(int i=0;i<6&&u.Pos!=south;i++){
                    Plan(b,u);
                    Require(u.Intent.Kind==IntentKind.Investigate&&u.Intent.Dest==south,"last clue");
                    Act(b,u);trace.Add(Path(u.Pos));b.Round++;
                }
                Console.WriteLine("Duct "+b.Difficulty+" J09="+b.Grid.Get(middle)+" "+string.Join(" -> ",trace));
                Require(u.Pos==south&&trace.Count<=4&&!trace.Zip(trace.Skip(1),(a,c)=>a==c).Any(x=>x),"blocked J08 to J13");
                Require(b.Containers.Count==2&&b.Containers[0].Pos==vault&&b.Containers[1].Pos==boxAt,"preserve box identities");
                Require(b.Grid.Get(boxAt)==Terrain.HalfCover&&b.Grid.Walkable(middle),"relocated terrain");
                foreach(bool reverse in new[]{false,true}){
                    var start=reverse?south:north;var end=reverse?north:south;
                    u.Pos=start;
                    for(int step=1;step<=5;step++){
                        Native(b,"EnemyMoveToward",u,end,1);
                        Require(u.Pos==new Pos(9,start.Y+(reverse?-step:step)),"one-cell corridor "+step);
                    }
                }
                foreach(var near in new[]{new Pos(2,8),new Pos(1,9)}){
                    Require(b.Grid.Walkable(near)&&!b.IsOccupied(near),"approach");
                    b.Player.Pos=near;b.Player.AP=5;
                    Require(b.CanApply(BattleAction.Search(1),out _),"search from "+Path(near));
                }
            }
            Console.WriteLine("PASS Duct J08-J13 investigation, both directions at one cell/step, B09 access C09/B10 and V02 identity, old layout replay x3 tiers");
        }
        CheckDuct();
        Battle Make(int d,int force=2){
            var b=new Battle(Setup(d,force),new RulesConfig{GunJamPermillePerPoint=0,CareJamPermilleAtZero=0},834UL);
            b.Grid=new Grid(b.Grid.W,b.Grid.H,b.Grid.Diagonal);b.Doors.Clear();b.Alarm=null;b.AlarmRunnerId=-1;b.Dark=false;
            b.Player.Pos=new Pos(8,6);b.Player.Hp=b.Player.MaxHp=500;b.RecordEvents=true;b.Events.Clear();
            var u=b.UnitAt(new Pos(5,8))!;
            int j=0;
            foreach(var t in b.Units.Where(t=>!t.IsAlly)){
                t.Pos=t==u?new Pos(4,6):new Pos(1+j++,1);
                t.Mood=t==u?Mood.Hostile:Mood.Unaware;
                t.StunTurns=0;t.Warned=t.Hurt=false;t.VisionCells=12;
            }
            return b;
        }
        Unit A(Battle b)=>b.UnitAt(new Pos(4,6))!;
        Unit B(Battle b)=>b.Units.First(x=>!x.IsAlly&&x.Pos.Y==1);
        void Load(Unit u){u.Gun.Loaded=u.Gun.Weapon.Magazine;u.Gun.Jammed=false;}
        void Force(Battle b,Unit u,K k){
            u.Cards.Pile=new List<int>{(int)k};
            Check(b.CanDraw(u,k),"illegal "+k+" load="+u.Gun.Loaded+" visible="+b.SeesAlly(u,b.Player,true));
            Plan(b,u);Check(u.Intent.Card==k&&u.Cards.Pile.Count==0,"consume "+k+" got "+u.Intent.Card);
            var art=(string)Call("MachineTip","Body",b,u,State(b,u));
            Check(art.Contains((string)Call("MachineTip","Name",k))&&art.Contains("余牌"),"card tip");
        }
        for(int d=0;d<3;d++){
            var b=Make(d);var u=A(b);var c=A(Make(d));
            Check(u.Gun!=null&&u.Gun.Weapon!=null&&u.Gun.Loaded>=2&&u.SpareMags==b.Cfg.GunmanSpareMags,"assigned");
            Check(u.Hp==40+8*d&&u.MoveCells==2&&u.AttackHit==65+5*d,"stats");
            Check(u.Gun!.Weapon!.Id==c.Gun.Weapon.Id&&u.Gun.Loaded==c.Gun.Loaded&&u.GunMods.SequenceEqual(c.GunMods),"stable gear");
            b.Firepower=2;
            Check(b.DeckList(u).SequenceEqual(expected[d])&&u.Cards.Pile.Count==6,"six cards "+d);
            Check(!b.CanDraw(u,K.Flee)&&!b.CanDraw(u,K.Snatch)&&!b.CanDraw(u,K.GunCross),"no human / solo");
            u.Gun.Loaded=1;Check(!b.CanDraw(u,K.Volley)&&!b.CanDraw(u,K.Spray)&&b.CanDraw(u,K.SeekFire),"one remaining");
            Load(u);var pile=u.Cards.Pile.ToArray();
            u.Gun.Jammed=true;int mag=u.Gun.Loaded;Plan(b,u);Check(u.Intent.Kind==IntentKind.ClearJam,"maintenance plan");
            Act(b,u);Check(!u.Gun.Jammed&&u.Gun.Loaded==mag&&pile.SequenceEqual(u.Cards.Pile),"jam");
            b.Round++;u.Gun.Loaded=0;u.SpareMags=1;Set(State(b,u),"Heat",2);
            Plan(b,u);Check(u.Intent.Kind==IntentKind.Wait,"cool first");Act(b,u);
            Check(u.Gun.Loaded==0&&u.SpareMags==1&&(int)Get(State(b,u),"Heat")==0,"cool only");
            b.Round++;Plan(b,u);Check(u.Intent.Kind==IntentKind.Reload,"reload plan");Act(b,u);Act(b,u);
            Check(u.Gun.Loaded==u.Gun.Weapon.Magazine&&u.SpareMags==0&&pile.SequenceEqual(u.Cards.Pile),"single reload");
            b.Round++;u.Gun.Loaded=0;Plan(b,u);var start=u.Pos;Act(b,u);
            Check(b.Grid.Distance(start,u.Pos)<=2&&u.Pos!=start&&b.DeckList(u).SequenceEqual(expected[d])&&pile.SequenceEqual(u.Cards.Pile),"emergency");
            var rs=Setup(d);var original=new Battle(rs,new RulesConfig(),834);var owner=original.UnitAt(new Pos(5,8))!;
            owner.Gun.Loaded=1;owner.SpareMags=0;owner.Gun.Jammed=true;owner.Cards.Pile.RemoveAt(0);
            owner.Hp-=5;Set(State(original,owner),"Heat",1);Set(State(original,owner),"FlashUsed",true);
            var clone=original.Clone(82);var copy=clone.Find(owner.Id);
            Check(!ReferenceEquals(copy.Gun,owner.Gun)&&!ReferenceEquals(State(clone,copy),State(original,owner)),"deep copy");
            var memory=original.Remember(null);
            var next=Setup(d);next.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(memory,RecCodec.Memory),RecCodec.Memory);
            var replay=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(next)),original.Cfg,11);
            var v=replay.Find(owner.Id);
            Check(v.Gun.Jammed&&v.Gun.Loaded==1&&v.SpareMags==0&&v.Hp==owner.Hp&&v.Gun.Weapon.Id==owner.Gun.Weapon.Id&&v.GunMods.SequenceEqual(owner.GunMods),"no refill");
            Check((int)Get(State(replay,v),"Heat")==1&&(bool)Get(State(replay,v),"FlashUsed")&&owner.Cards.Pile.SequenceEqual(v.Cards.Pile),"memory");
            string legacy=RecCodec.EncodeSetup(rs).Replace("8303,","8301,");
            var old=new Battle(RecCodec.DecodeSetup(legacy),original.Cfg,834);
            Check(old.UnitAt(new Pos(5,8))!.Gun==null,"no retroactive equipment");
        }
        Console.WriteLine("PASS W01/W02/W03 equipment, three decks, filter, state actions, clone, room memory and legacy");
        foreach(int d in new[]{0,1,2})foreach(var k in expected[d].Distinct()){
            var b=Make(d);var u=A(b);Load(u);var partner=B(b);
            if(k==K.GunCross){
                partner.Gun=u.Gun.Clone();partner.Mood=Mood.Hostile;partner.Pos=new Pos(11,6);
            }
            Force(b,u,k);int mag=u.Gun.Loaded;
            var intent=u.Intent;Plan(b,u);
            Check(u.Cards.Pile.Count==0&&u.Intent.PlanAt==intent.PlanAt&&u.Intent.Card==k,"replan "+k);
            if(k==K.GunCross){Check((int)Get(State(b,u),"Partner")==partner.Id,"partner");partner.Down=true;}
            if(k==K.Volley)Check(b.ZoneCells(u).Count==9&&b.PreviewEnemyShot(u).Shots==2,"volley preview");
            if(k==K.PinShot)Check(b.ZoneCells(u).Count==1,"single zone");
            if(k==K.GunFlash)Check(b.ZoneCells(u).Contains(b.Player.Pos),"flash zone");
            if(k==K.Spray||k==K.GunHeadshot){
                Check(u.Intent.Kind==IntentKind.WindUp&&b.WindUpCells(u).Contains(b.Player.Pos),"charge cells "+k);
                Check(!b.CardHitsYou(u),"no shot during windup "+k);
                if(k==K.GunHeadshot)Check(b.HardShotPct(u)==125,"overload once");
                Act(b,u);Check(u.Gun.Loaded==mag,"no cost before release");b.Round++;Plan(b,u);
                Check(u.Intent.Kind==IntentKind.Unleash&&u.Intent.PlanAt==intent.PlanAt,"locked release");
                Check(b.CardHitsYou(u),"release threat "+k);
            }
            Act(b,u);
            int used=k==K.Volley?2:k==K.GunFlash||k==K.Hesitate?0:1;
            Check(mag-u.Gun.Loaded==used,"cost "+k+" expected="+used+" actual="+(mag-u.Gun.Loaded));
            int heat=k==K.Spray||k==K.GunHeadshot?2:k==K.SeekFire||k==K.Hesitate?0:1;
            Check((int)Get(State(b,u),"Heat")==heat,"heat "+k);
            if(k==K.GunFlash)Check(u.Cards.FlashRound==b.Round+1&&!b.CanDraw(u,k),"one flash");
            if(k==K.GunSuppress)Check(u.Cards.SuppressRound==b.Round+1,"suppress applied");
            if(k==K.SeekFire)Check(b.Grid.Distance(intent.From,u.Pos)<=2,"movement");
        }
        Console.WriteLine("PASS all 9 skills across 3 tiers, native actions, locked zones, cost, heat and partner fallback");
        foreach(var k in new[]{K.PinShot,K.Volley,K.GunHeadshot,K.GunFlash}){
            int d=k==K.GunHeadshot||k==K.GunFlash?2:0;
            var b=Make(d);var u=A(b);Load(u);int n=u.Gun.Loaded;
            Force(b,u,k);if(k==K.GunHeadshot){Act(b,u);b.Round++;Plan(b,u);}
            b.Player.Pos=new Pos(8,9);Act(b,u);
            Check(u.Gun.Loaded==n&&u.Cards.FlashRound==0,"evaded "+k);
        }
        {
            var b=Make(0);var u=A(b);Load(u);int n=u.Gun.Loaded;
            Force(b,u,K.Spray);Act(b,u);u.Pos=new Pos(4,7);b.Round++;Plan(b,u);
            Act(b,u);Check(u.Intent.Kind==IntentKind.Wait&&u.Gun.Loaded==n&&u.Cards.Pile.Count==0,"displaced charge");
        }
        {
            var b=Make(0);var u=A(b);Load(u);Force(b,u,K.Spray);Act(b,u);
            u.StunTurns=1;Native(b,"BreakWindUp",u,false);
            Check(u.Cards.WindUp==0&&!(bool)Get(State(b,u),"Charging"),"stun breaks");
        }
        {
            var b=Make(1);var u=A(b);Load(u);u.SuppressLayers=1;Force(b,u,K.GunSuppress);
            Check(b.CardMove(u)==1,"one movement reduction");
            var original=u.Intent.PlanAt;b.Player.Pos=new Pos(11,6);Native(b,"Replan",u);
            Check(u.Intent.PlanAt==original,"committed aim");
        }
        {
            var b=Make(0);var u=A(b);Load(u);int mag=u.Gun.Loaded;
            var extra=b.Units.Where(t=>!t.IsAlly&&t!=u).ToArray();
            extra[0].Pos=new Pos(6,5);extra[1].Pos=new Pos(6,7);
            Force(b,u,K.Spray);Act(b,u);b.Round++;Plan(b,u);Act(b,u);
            Check(mag-u.Gun.Loaded==3&&b.Stats.EnemyAttacks==3,"three separate targets");
        }
        {
            var b=Make(0);var u=A(b);u.SpareMags=0;u.Gun.Loaded=0;
            b.Player.Pos=new Pos(6,6);Plan(b,u);Act(b,u);
            Check(b.Stats.EnemyAttacks==1&&b.Grid.Adjacent(b.Player.Pos,u.Pos)&&u.Gun.Loaded==0,"empty emergency hit");
        }
        {
            var b=Make(0);var u=A(b);Load(u);Force(b,u,K.Volley);int mag=u.Gun.Loaded;
            b.Player.Pos=new Pos(9,6);b.Grid.Set(new Pos(6,6),Terrain.FullCover);
            Check(!b.CardHitsAt(u,b.Player.Pos),"blocked volley preview");Act(b,u);
            Check(u.Gun.Loaded==mag,"blocked volley");
            b.Round++;u.Gun.Jammed=true;Plan(b,u);Act(b,u);Check(!u.Gun.Jammed,"hidden repair");
        }
        for(int test=0;test<6;test++){
            var b=Make(2);var u=A(b);var v=B(b);v.Pos=new Pos(4,5);
            Call("Machines","Join",b,v,2);v.Cards=new CardState();
            u.Cards.SuppressRound=b.Round+1;
            if(test==1)v.Cards.SuppressRound=b.Round+1;
            if(test==2)v.Cards.FlashRound=b.Round+1;
            if(test==3)u.Down=true;
            if(test==4)u.StunTurns=2;
            if(test==5)b.Grid.Set(new Pos(6,6),Terrain.FullCover);
            int loss=new[]{1,1,2,0,1,0}[test];
            b.PendingApLoss(out int s,out int f);
            Check(s+f==loss,"AP preview "+test);
            b.Round++;b.Player.AP=5;Native(b,"HardGunRoundStart",b.Player);Native(b,"HardGunRoundStart",b.Player);
            Check(b.Player.AP==5-loss,"AP resolve "+test);
            u.Cards.FlashRound=b.Round;b.Player.AP=1;Native(b,"HardGunRoundStart",b.Player);
            Check(b.Player.AP==0,"AP floor");
        }
        Console.WriteLine("PASS S05 preview/settlement 1,1,2,0,1 plus wall=0, floor=0, repeated settlement");
        foreach(bool warn in new[]{true,false})foreach(int distance in new[]{10,11,18,19,9,-10}){
            var b=Make(0,0);var u=A(b);var v=B(b);var wall=distance==9||distance<0;
            u.Pos=new Pos(1,5);v.Pos=new Pos(1+Math.Abs(distance),5);
            foreach(var t in b.Units.Where(t=>!t.IsAlly&&t!=v))t.Mood=Mood.Hostile;
            if(wall)b.Grid.Set(new Pos(4,5),Terrain.FullCover);
            b.Alarm=new RoomAlarm{Cell=new Pos(10,8),State=AlarmState.Armed};
            int count=b.Units.Count;
            void Signal(){if(warn)Native(b,"Warn",u);else Native(b,"Shout",u,WeaponClass.Blade);}
            Signal();Signal();
            bool heard=Math.Abs(distance)<=(wall?9:18);
            Check((v.Mood==Mood.Hostile)==heard,"hearing "+warn+" "+distance);
            Check(!b.SiteAlerted&&b.AlarmArmed&&b.Units.Count==count,"no alarm");
            Check(b.Events.Count(e=>e.Type==EventType.Noise&&e.Amount==18)==(heard?1:0),"single signal");
            Check(b.Cfg.ShoutRadius==6,"shared config unchanged");
        }
        // Isolate the injury signal from the separate sound of the attack.
        foreach(int model in new[]{0,1,2,3}){
            foreach(string scenario in new[]{"down","held","standing","unconscious","dead"}){
                var b=Make(0,model);var u=A(b);var v=B(b);
                Check((int)Get(State(b,u),"Kind")==model,"caller model");
                u.Pos=new Pos(1,5);v.Pos=new Pos(19,5);
                void Hit(int damage)=>Native(b,"Hurt",u,damage,WeaponClass.Gun,false,0,false,-1,false,false,default(ArmorStrike));
                if(scenario=="dead"||scenario=="unconscious"){
                    u.Down=true;u.Hp=0;u.Body=scenario=="dead"?BodyState.Dead:BodyState.Unconscious;
                    Native(b,"CallOut",u); // final check for a pending call
                }else{
                    if(scenario=="held"){Native(b,"HoldShouts");Hit(1);}
                    Hit(scenario=="standing"?1:u.Hp);
                    if(scenario=="held")Native(b,"ReleaseShouts");
                    Check(u.Hurt&&u.Down==(scenario!="standing"),"injury settlement "+scenario);
                }
                bool audible=scenario=="standing";
                Check(b.Events.Count(e=>e.Type==EventType.Shouted)==(audible?1:0),"machine shout "+scenario+" model="+model);
                Check((v.Mood==Mood.Hostile)==audible,"machine listener "+scenario);
            }
        }
        {
            var b=Make(0,0);var v=B(b);v.Pos=new Pos(7,5);
            var u=Enemies.Thief(b.Units.Max(x=>x.Id)+1,new Pos(1,5),b.Cfg);
            b.Units.Add(u);
            Check(State(b,u)==null,"ordinary caller");
            Native(b,"Hurt",u,u.Hp,WeaponClass.Gun,false,0,false,-1,false,false,default(ArmorStrike));
            Check(u.Down&&b.Events.Count(e=>e.Type==EventType.Shouted)==1&&v.Mood==Mood.Hostile,"native downed caller unchanged");
        }
        Console.WriteLine("PASS Machine calls: four models x down, held, standing, unconscious, dead; ordinary caller unchanged");
        foreach(bool muted in new[]{true,false}){
            var b=Make(0,0);var u=A(b);u.Silenced=muted;u.StunTurns=muted?0:1;
            Native(b,"Shout",u,WeaponClass.Blade);
            u.Silenced=false;u.StunTurns=0;Native(b,"Shout",u,WeaponClass.Blade);
            Check(!b.Events.Any(e=>e.Type==EventType.Shouted)&&u.Hurt,"first shout only");
        }
        {
            var b=Make(0,0);var u=A(b);var v=B(b);u.Pos=new Pos(1,4);v.Pos=new Pos(13,4);
            b.Cfg.ShoutRadius=4;Native(b,"HoldShouts");Native(b,"Shout",u,WeaponClass.Blade);
            Check(v.Mood==Mood.Unaware,"deferred");Native(b,"ReleaseShouts");
            Check(v.Mood==Mood.Hostile&&b.Events.Count(e=>e.Type==EventType.Noise&&e.Amount==12)==1,"custom deferred shout");
        }
        foreach(int model in new[]{0,1,2,3}){
            var b=Make(0,model);var u=A(b);
            Check(!u.FeelsPain&&u.Pain==0,"pain");
            Native(b,"Flee",u);Check(!u.Down&&!u.Surrendered,"no flee");
            u.StunTurns=1;Native(b,"Warn",u);Check(!u.Warned,"stun silence");
            u.StunTurns=0;u.Silenced=true;Native(b,"Warn",u);Check(!u.Warned,"silence");
            u.Silenced=false;Native(b,"BecomeHostile",u);
            var clue=b.Player.Pos;b.Grid.Set(new Pos(6,6),Terrain.FullCover);
            b.Player.Pos=new Pos(11,6);Plan(b,u);
            Check(u.Intent.Dest==clue&&u.Intent.Kind==IntentKind.Investigate,"clue only");
            Act(b,u);Check(u.Mood==Mood.Hostile,"hostility");
        }
        Console.WriteLine("PASS A01/A02/C01 both signals, 10/11/18/19 and walls 9/10, no chain, four models, last clue");
        {
            var b=Make(0);var u=A(b);Load(u);var slot=T("DrawFromPatch").GetField("Schedule",S)!;
            var order=Activator.CreateInstance(T("CardSchedule"),true)!;
            Set(order,"Battle",b);Set(order,"PlayerAt",b.Player.Pos);Set(order,"Round",b.Round);
            Set(order,"Picks",new Dictionary<int,K>{{u.Id,K.PinShot}});
            var offers=Call("HiveOrders","Capture",b,new HashSet<int>());
            Check(((IEnumerable)Get(offers,"Offers")).Cast<object>().Any(o=>(K)Get(o,"Kind")==K.PinShot),"command candidate");
            slot.SetValue(null,order);try{Plan(b,u);}finally{slot.SetValue(null,null);}
            Check(u.Intent.Card==K.PinShot&&u.Cards.Pile.Count==5&&((IDictionary)Get(order,"Applied")).Count==1,"command consumed exactly once");
            int ammo=u.Gun.Loaded;Act(b,u);Check(u.Gun.Loaded==ammo-1,"command cost");
        }
        {
            var b=Make(0,0);var u=A(b);var v=B(b);v.Pos=new Pos(10,7);v.Mood=Mood.Hostile;
            b.DevAlarmIgnoreDanger=true;b.Alarm=new RoomAlarm{Cell=new Pos(10,8),State=AlarmState.Armed};
            Native(b,"PickAlarmRunner");Native(b,"PickAlarmRunner");
            Check(b.AlarmRunnerId==v.Id&&b.Events.Count(e=>e.Type==EventType.AlarmRun)==1,"unique alarm runner");
            v.StunTurns=1;Native(b,"PickAlarmRunner");
            Check(b.AlarmRunnerId==u.Id,"reselect alarm runner");
            b.Alarm.State=AlarmState.Cut;Native(b,"PickAlarmRunner");
            Check(b.AlarmRunnerId==-1,"no runner after cutting");
            b.Alarm.State=AlarmState.Armed;v.StunTurns=0;Native(b,"PickAlarmRunner");
            int before=b.Units.Count;v.Intent=new Intent{Kind=IntentKind.AlarmPull};
            Native(b,"ActAlarm",v);
            Check(b.AlarmRungHere&&b.AlarmRunnerId==-1&&b.Units.Count==before+b.ReinforcementsHere&&b.Units.Count>before,"physical alarm spawns");
            foreach(var add in b.Units.Skip(before))
                Check(State(b,add)!=null&&add.Mood==Mood.Hostile&&!add.FeelsPain,"reinforcement state");
        }
        Console.WriteLine("PASS A03 one runner, replacement, cut, physical alarm and arrivals");
        for(int d=0;d<3;d++){
            var b=Make(d);var u=A(b);var ally=B(b);
            var seen=new List<K>();
            for(int i=0;i<18&&seen.Count<6;i++){
                u.Pos=new Pos(4,6);Load(u);b.Player.Pos=new Pos(8,6);b.Player.Hp=500;
                if(d==2){ally.Gun=u.Gun.Clone();ally.Mood=Mood.Hostile;ally.Pos=new Pos(11,6);}
                int previous=u.Cards.Pile.Count;Plan(b,u);
                if(u.Intent.Card!=K.None&&u.Intent.Kind!=IntentKind.Unleash){
                    seen.Add(u.Intent.Card);Check(u.Cards.Pile.Count==previous-1,"one card per draw");
                }else Check(previous==u.Cards.Pile.Count,"cooldown or release");
                Act(b,u);b.Round++;
            }
            Check(seen.OrderBy(x=>x).SequenceEqual(expected[d].OrderBy(x=>x))&&u.Cards.Pile.Count==0,"full natural deck "+d+" "+string.Join(",",seen));
        }
        Console.WriteLine("PASS all three six-card piles through natural draws");
        Console.WriteLine("PASS Phase2 "+checks+" checks including offline director, seed 834 F09");
    }
}
