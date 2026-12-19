using System;
using System.Linq;
using System.Collections;
using System.Reflection;
using System.Collections.Generic;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

static class ResponseTrial {
    const BindingFlags S=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static int checks;
    static void Need(bool ok,string why){checks++;if(!ok)throw new Exception("Response "+why);}
    internal static void Run(Assembly mod,SiteDef site){
        Type T(string n)=>mod.GetType("NightRunRatDirector."+n,true)!;
        object Call(string t,string method,params object[] args)=>T(t).GetMethod(method,S)!.Invoke(null,args)!;
        object Native(Battle b,string name,params object[] args)=>typeof(Battle).GetMethod(name,I)!.Invoke(b,args)!;
        object State(Battle b,Unit u)=>Call("Machines","Of",b,u);
        object Get(object m,string name)=>m.GetType().GetField(name,I)!.GetValue(m)!;
        void Set(object m,string name,object v)=>m.GetType().GetField(name,I)!.SetValue(m,v);
        void Plan(Battle b,Unit u)=>u.Brain.Plan(b,u,new HashSet<int>());
        void Act(Battle b,Unit u)=>u.Brain.Act(b,u);
        void Sound(Battle b,Pos pos,int r,int k,bool calm,Unit? from)=>Native(b,"Sound",pos,r,k,calm,from!);
        Battle Room(int room=0,int model=0){
            var rs=new RoomSetup{SiteId=site.Id,Difficulty=RunDifficulty.Master,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",room,rs);Call("Frames","Trial",rs,room,834UL,model);
            var b=new Battle(rs,new RulesConfig(),834);b.Dark=false;b.Alarm=null;b.AlarmRunnerId=-1;
            if(room==0){
                var first=b.UnitAt(new Pos(5,8))!;
                b.Grid=new Grid(b.Grid.W,b.Grid.H,b.Grid.Diagonal);b.Doors.Clear();
                b.Player.Pos=new Pos(8,6);b.Player.Hp=b.Player.MaxHp=500;
                int j=0;
                foreach(var e in b.Units.Where(t=>!t.IsAlly)){
                    e.Pos=e==first?new Pos(7,6):new Pos(1+j++,1);
                    e.Mood=e==first?Mood.Hostile:Mood.Unaware;e.VisionCells=8;
                }
            }
            return b;
        }
        Unit First(Battle b)=>b.UnitAt(new Pos(7,6))!;
        var heart=Room(6);heart.Player.Pos=new Pos(5,11);
        var crowd=heart.Units.Where(t=>!t.IsAlly).ToArray();
        var origin=heart.UnitAt(new Pos(6,4))!;
        origin.Mood=Mood.Hostile;
        foreach(var t in crowd)t.VisionCells=3;
        Sound(heart,origin.Pos,6,NoiseKind.Shout,true,origin);
        var claims=new HashSet<int>();
        foreach(var t in crowd)t.Brain.Plan(heart,t,claims);
        var listeners=crowd.Where(t=>t!=origin&&t.Mood==Mood.Hostile).ToArray();
        int unique=listeners.Select(t=>t.Intent.Dest).Distinct().Count();
        var legacy=Room();var a=First(legacy);
        var held=a.Grabbed=new HeldItem();a.Stolen=2;
        Plan(legacy,a);var card=a.Intent.Card;
        Act(legacy,a);
        Console.WriteLine("Response heart listeners="+listeners.Length+" destinations="+unique+" held="+card+" attacked="+legacy.Stats.EnemyAttacks);
        Need(listeners.Length>=5&&unique==listeners.Length,"distinct destinations");
        Need(listeners.All(t=>t.Intent.Kind==IntentKind.Investigate&&t.Intent.Dest!=heart.Player.Pos&&heart.Grid.Walkable(t.Intent.Dest)),"search by sound only");
        Need(card!=K.Flee&&card!=K.Snatch&&card!=K.ThiefDisarm&&ReferenceEquals(a.Grabbed,held)&&a.Stolen==2,"legacy property");
        Need(!legacy.CanDraw(a,K.ThiefDisarm)&&!legacy.DeckList(a).Any(k=>k==K.Flee||k==K.ThiefDisarm||k==K.Snatch),"filtered hand");
        a.Cards.Pile=new List<int>{(int)K.ThiefDisarm,(int)K.Pursue};
        legacy.Round++;Plan(legacy,a);
        Need(a.Intent.Card==K.Pursue,"legacy pile");int hits=legacy.Stats.EnemyAttacks;Act(legacy,a);
        Need(legacy.Stats.EnemyAttacks==hits+1&&ReferenceEquals(a.Grabbed,held),"no idle after disarm");
        {
            var b=Room();var u=First(b);var m=State(b,u);
            u.VisionCells=1;b.Player.Pos=new Pos(12,6);
            Sound(b,b.Player.Pos,6,NoiseKind.Gunshot,false,null);
            Need((Pos)Get(m,"Clue")==b.Player.Pos&&Get(m,"Lead").ToString()=="Sound","heard without calm precheck");
            Plan(b,u);var old=u.Intent;Need(old.Dest==new Pos(12,6),"sound endpoint independent of unseen occupancy");
            b.Player.Pos=new Pos(11,8);
            Sound(b,b.Player.Pos,2,NoiseKind.Gunshot,false,null);
            Need((Pos)Get(m,"Clue")==old.Dest,"far sound ignored");
            Sound(b,b.Player.Pos,7,NoiseKind.Gunshot,false,null);
            Call("Tracking","Observe",b,true);
            Need(u.Intent.Kind==IntentKind.Investigate&&u.Intent.Dest==b.Player.Pos&&u.Intent.Dest!=old.Dest,"new sound redirected");
            var prev=u.Intent.Dest;
            Sound(b,new Pos(6,6),18,NoiseKind.Gunshot,true,null);
            Need((Pos)Get(m,"Clue")==prev,"no friendly fire noise diversion");
            b.Player.Pos=new Pos(13,9);
            var description=(string)Call("ResponseLog","Describe",b,u,m);
            Need(!description.Contains("N10")&&description.Contains("L09")&&description.Contains("失去视野"),"hidden coordinates not tracked");
            var c=b.Clone(14);
            Need(Get(State(c,c.Find(u.Id)),"Lead").ToString()=="Sound","copy clue source");
        }
        {
            var b=Room();var u=First(b);var other=b.Units.First(t=>!t.IsAlly&&t!=u);
            var sleeper=b.Units.Last(t=>!t.IsAlly&&t!=u);
            other.Mood=Mood.Hostile;other.Pos=new Pos(5,6);other.VisionCells=1;
            var m=State(b,other);
            u.Silenced=true;Call("Tracking","Observe",b,false);
            Need(!(bool)Get(m,"HasClue"),"silence");
            u.Silenced=false;Call("Tracking","Observe",b,false);
            Need(Get(m,"Lead").ToString()=="Report"&&(Pos)Get(m,"Clue")==b.Player.Pos,"direct contact report");
            Need(sleeper.Mood==Mood.Unaware,"no alarm or wake-up from report");
            u.Pos=new Pos(20,10);b.Player.Pos=new Pos(21,10);b.Cfg.ShoutRadius=2;
            Call("Tracking","Observe",b,false);
            Need((Pos)Get(m,"Clue")==new Pos(8,6),"report outside hearing ignored");
        }
        foreach(var model in new[]{0,2}){
            var b=Room(0,model);var u=First(b);var m=State(b,u);
            b.Player.Pos=new Pos(10,6);u.VisionCells=2;
            Sound(b,b.Player.Pos,6,NoiseKind.Gunshot,false,null);
            Plan(b,u);Need(u.Intent.Kind==IntentKind.Investigate,"pre-contact search");
            if(model==2)u.Cards.Pile=new List<int>{(int)K.GunCross,(int)K.Volley};
            Need(b.Apply(BattleAction.Move(new Pos(9,6))),"player move into sight");
            Need(u.Intent.Kind!=IntentKind.Investigate&&u.Intent.Card!=K.None,"same round contact "+u.Intent.Kind);
            if(model==2){
                var locked=u.Intent.PlanAt;int left=u.Cards.Pile.Count;
                Need(u.Intent.Card==K.Volley&&left==1&&u.Cards.Pile[0]==(int)K.GunCross,"one immediate draw");
                b.Player.Pos=new Pos(8,6);Call("Tracking","Observe",b,true);
                Need(u.Intent.PlanAt==locked&&u.Cards.Pile.Count==left,"locked intent unchanged");
            }
        }
        {
            var b=Room();var u=First(b);u.Pos=new Pos(5,6);u.VisionCells=1;
            b.Player.Pos=new Pos(9,6);
            for(int y=2;y<=9;y++)b.Grid.Set(new Pos(6,y),Terrain.FullCover);
            var dest=new Pos(8,6);
            var step=(Pos)Call("Tracking","Landing",b,u,dest,2);
            Need(step!=u.Pos&&b.Grid.Walkable(step)&&b.Grid.Distance(u.Pos,step)<=2,"take detour");
        }
        foreach(var model in new[]{0,2}){
            var b=Room(0,model);var u=First(b);var m=State(b,u);
            Set(m,"Heat",2);Plan(b,u);var cell=u.Pos;
            var view=typeof(Battle).Assembly.GetType("NightRun.BattleView",true)!;
            var field=view.GetField("_b",S)!;var saved=field.GetValue(null);
            var heads=view.GetMethod("HeadActs",S)!;
            var active=T("ResponseLog").GetField("Active",S)!;
            var batch=Activator.CreateInstance(T("ResponseLog+Batch"),true)!;
            Set(batch,"Room",b);
            try{
                field.SetValue(null,b);
                var list=(IList)heads.Invoke(null,new object?[]{u,null,null,"",new UnityEngine.Color(),null})!;
                Need(list.Count==1&&(string)Get(list[0]!,"Icon")=="nr_icon_breathe"&&
                    (string)Get(list[0]!,"Text")=="散热 2/2","native cooldown badge");
                var same=(IList)heads.Invoke(null,new object?[]{u,null,null,"",new UnityEngine.Color(),null})!;
                Need((string)Get(same[0]!,"Text")=="散热 2/2","reuse unchanged label");
                Set(m,"Heat",1);
                var changed=(IList)heads.Invoke(null,new object?[]{u,null,null,"",new UnityEngine.Color(),null})!;
                Need((string)Get(changed[0]!,"Text")=="散热 1/2","stale cooldown label");
                Set(m,"Heat",2);
                var tip=(string)view.GetMethod("HeadTip",S)!.Invoke(null,new object[]{u})!;
                Need(tip.Contains("强制散热")&&tip.Contains("不攻击"),"native cooldown tooltip");
                active.SetValue(null,batch);
                var copy=b.Clone(42);Act(copy,copy.Find(u.Id));
                Need(((IList)Get(batch,"Cooled")).Count==0,"simulation log isolation");
                Act(b,u);
                Need((int)Get(m,"Heat")==0&&u.Pos==cell&&b.Stats.EnemyAttacks==0,"cooldown only");
                Need(((IList)Get(batch,"Cooled")).Count==1&&((string)Call("ResponseLog","Cooling",batch)).Contains("2/2 → 0/2"),"cooldown log");
                var pending=view.GetField("_holdLog",S)!;
                var previous=pending.GetValue(null);
                try{
                    var notes=new List<string>();
                    pending.SetValue(null,notes);
                    var cooling=(string)Call("ResponseLog","Cooling",batch);
                    Call("ResponseLog","StatusLine","状态");
                    Call("ResponseLog","StatusLine",cooling);
                    Need(notes.SequenceEqual(new[]{"状态",cooling}),"status notes missing or reordered");
                }finally{pending.SetValue(null,previous);}
                b.Round++;u.VisionCells=1;b.Player.Pos=new Pos(13,6);Plan(b,u);
                list=(IList)heads.Invoke(null,new object?[]{u,null,null,"",new UnityEngine.Color(),null})!;
                Need(list.Count==1&&(string)Get(list[0]!,"Text")=="搜索","native search badge");
            }finally{field.SetValue(null,saved);active.SetValue(null,null);}
        }
        {
            var b=Room(0,2);var u=First(b);var m=State(b,u);
            b.RecordEvents=true;u.Cards.Pile=new List<int>{(int)K.Volley};
            Plan(b,u);
            foreach(var other in b.Units.Where(t=>t!=u&&!t.IsAlly))other.Down=true;
            var target=b.Player.Pos;
            Need(b.Apply(BattleAction.Move(new Pos(9,6)))&&b.CanUndoMove,"ordinary move reversible");
            Need((Pos)Get(m,"Clue")==b.Player.Pos&&u.Intent.PlanAt==target,"new sight, old locked aim");
            Need(b.UndoMove()&&b.Player.Pos==target&&(Pos)Get(m,"Clue")==target,"undo removes sighting");
        }
        {
            var b=Room(0,2);var u=First(b);var m=State(b,u);
            u.VisionCells=2;b.RecordEvents=true;b.Player.Pos=new Pos(10,6);
            Sound(b,b.Player.Pos,5,NoiseKind.Gunshot,false,null);Plan(b,u);
            Need(b.Apply(BattleAction.Move(new Pos(9,6)))&&u.Intent.Card!=K.None&&!b.CanUndoMove,
                "native reveal and undo safety");
        }
        {
            var rs=new RoomSetup{SiteId=site.Id,Difficulty=RunDifficulty.Normal,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",0,rs);Call("Frames","Trial",rs,0,834UL,2);
            var b=new Battle(rs,new RulesConfig(),834);
            var u=b.UnitAt(new Pos(5,8))!;u.Mood=Mood.Hostile;
            u.VisionCells=1;b.Dark=false;b.Player.Pos=new Pos(5,11);
            Plan(b,u);Need(u.Intent.Kind==IntentKind.Investigate,"ordinary initial search");
            u.Cards.Pile=new List<int>{(int)K.Hesitate,(int)K.PinShot};
            b.Player.Pos=new Pos(5,9);
            Need(!b.CanDraw(u,K.Hesitate)&&b.CanDraw(u,K.PinShot),"prefer attack on contact");
            Plan(b,u);
            Need(u.Intent.Card==K.PinShot&&u.Cards.Pile.SequenceEqual(new[]{(int)K.Hesitate}),"idle copy preserved");
            Act(b,u);b.Round++;
            Need(b.CanDraw(u,K.Hesitate),"idle allowed again");
        }
        {
            var rs=new RoomSetup{SiteId=Sites.DenId,Difficulty=RunDifficulty.Master,Objective=RoomObjective.Sneak};
            Call("HivePatrol","Prepare",0,rs);rs.SiteId=Sites.DenId;
            var b=new Battle(rs,new RulesConfig(),834);
            var u=b.UnitAt(new Pos(5,8))!;u.Mood=Mood.Hostile;
            u.Grabbed=new HeldItem();Plan(b,u);
            Need(State(b,u)==null&&u.Intent.Card==K.Flee,"other site keeps vanilla loot and flee");
        }
        Console.WriteLine("PASS Response "+checks+" checks");
    }
}
