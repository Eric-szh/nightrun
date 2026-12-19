using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using HarmonyLib;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    internal static class Calibration {
        // Private deck ID. Do not add to the global deck tables.
        internal const DeckKind Deck=(DeckKind)8302;
        static readonly K[][] Lists={
            new[]{K.SeekFire,K.Volley,K.Volley,K.Spray,K.PinShot,K.Hesitate},
            new[]{K.SeekFire,K.Volley,K.Volley,K.Spray,K.PinShot,K.GunSuppress},
            new[]{K.SeekFire,K.Volley,K.GunSuppress,K.GunCross,K.GunHeadshot,K.GunFlash}
        };
        internal static List<int> Pile(RunDifficulty d)=>Lists[(int)d].Select(k=>(int)k).ToList();
        internal static bool Walk(K k)=>k==K.SeekFire||k==K.GunSuppress||k==K.GunCross;
        internal static bool Charge(K k)=>k==K.Spray||k==K.GunHeadshot;
        internal static int Heat(K k)=>Charge(k)?2:k==K.SeekFire||k==K.Hesitate?0:1;
        static CardDef Def(K k,int count){
            return new CardDef{Kind=k,Count=count,Move=Walk(k)?2:0,
                Mode=Walk(k)?CardMode.Semi:Charge(k)?CardMode.Ultimate:k==K.Hesitate?CardMode.Still:CardMode.Zone,
                Fx=k==K.GunFlash||k==K.Hesitate?0:CardFx.Gun,
                Shots=k==K.Volley?2:k==K.Spray?3:1,HitBonus=k==K.GunSuppress?-15:0};
        }
        static DeckDef Make(K[] cards)=>new DeckDef{Deck=Deck,BaseMove=2,Aim=DeckAim.Gun,Base=K.SeekFire,
            Cards=cards.GroupBy(k=>k).Select(g=>Def(g.Key,g.Count())).ToArray()};
        internal static readonly DeckDef[] Decks=Lists.Select(Make).ToArray();
        internal static bool Ready(Unit u)=>u.Gun?.Weapon!=null && !u.Gun.Jammed && u.Gun.Loaded>0;
        internal static bool Visible(Battle b,Unit u)=>!b.Player.Down && b.SeesAlly(u,b.Player,true);
        internal static bool Shootable(Battle b,Unit u,Pos p)=>b.CanSee(u.Pos,p)&&b.CanShoot(u,u.Pos,p,null);
        static bool Spot(Battle b,Unit u,K k,Pos aim,out Pos dest){
            var keep=u.Intent;
            try{
                u.Intent=new Intent{Kind=IntentKind.Reposition,From=u.Pos,PlanAt=aim,HasPlanAt=true,TargetId=b.Player.Id,Card=k,Dest=u.Pos};
                dest=b.SeekStand(u,aim,out bool fires);
                return fires&&b.CanSee(dest,aim)&&b.CanShoot(u,dest,aim,null);
            }finally{u.Intent=keep;}
        }
        internal static bool Legal(Battle b,Unit u,Machine m,K k){
            if(m.Armed||!Lists[(int)b.Difficulty].Contains(k)||m.Heat>=2||m.Charging||u.Down||u.StunTurns>0||
               u.Mood!=Mood.Hostile||!Ready(u)||!Visible(b,u))return false;
            var p=b.Player.Pos;
            if(Walk(k))return Spot(b,u,k,p,out var stand)&&(k!=K.GunCross||b.CrossPartner(u,stand,p)!=null);
            switch(k){
                case K.GunFlash:return !m.FlashUsed && (bool)ModReflect.Call(b,"ThrowReaches",u,p);
                case K.Hesitate:return true;
                case K.Volley:return u.Gun.Loaded>=2&&Shootable(b,u,p);
                case K.Spray:return u.Gun.Loaded>=Math.Max(1,b.Cfg.CardSprayNeed)&&!b.UltimateBusy(u)&&b.Grid.Within(u.Pos,p,6)&&Shootable(b,u,p);
                case K.GunHeadshot:return !b.UltimateBusy(u)&&Shootable(b,u,p);
                case K.PinShot:return Shootable(b,u,p);
                default:return false;
            }
        }
        internal static bool InFan(Battle b,Pos origin,Pos aim,Pos at)=>
            at!=origin&&b.Grid.Within(origin,at,6)&&Battle.InCone(origin,aim,at,45)&&b.CanSee(origin,at);
        internal static List<Pos> Area(Battle b,Unit u,Intent it){
            var a=new List<Pos>();var at=it.PlanAt;
            if(it.Card==K.GunHeadshot||it.Card==K.PinShot){a.Add(at);return a;}
            if(it.Card!=K.Spray&&it.Card!=K.Volley&&it.Card!=K.GunFlash)return a;
            int range=it.Card==K.Spray?6:1;
            Pos center=it.Card==K.Spray?it.From:at;
            for(int y=center.Y-range;y<=center.Y+range;y++)
                for(int x=center.X-range;x<=center.X+range;x++){
                    var p=new Pos(x,y);
                    if(!b.Grid.InBounds(p))continue;
                    if(it.Card==K.Spray&&!InFan(b,it.From,at,p))continue;
                    if(it.Card==K.GunFlash&&!b.FlashReaches(at,p))continue;
                    a.Add(p);
                }
            return a;
        }
        internal static void Commit(Battle b,Unit u,Machine m,Intent it,MachineAction action){
            m.Action=action;m.Planned=b.Round;m.Committed=true;m.Locked=it;u.Intent=it;
        }
        internal static void Announce(Battle b,Unit u,Machine m,K k){
            var p=b.Player;
            var it=new Intent{Kind=IntentKind.Zone,Card=k,TargetId=p.Id,From=u.Pos,Dest=u.Pos,PlanAt=p.Pos,HasPlanAt=true};
            m.Partner=-1;
            if(Charge(k)){
                it.Kind=IntentKind.WindUp;m.Origin=u.Pos;
                var s=u.Cards;s.WindUp=(int)k;s.WindUpRound=b.Round;s.WindUpAt=p.Pos;
                s.WindUpCells=Area(b,u,it);
                u.Facing=DirUtil.Toward(u.Pos,p.Pos,u.Facing);
            }else if(Walk(k)){
                it.Kind=IntentKind.Reposition;
                Spot(b,u,k,p.Pos,out it.Dest);
                if(k==K.GunCross)m.Partner=b.CrossPartner(u,it.Dest,p.Pos)?.Id??-1;
            }else if(k==K.Hesitate)it.Kind=IntentKind.Wait;
            else if(k==K.PinShot)u.Cards.PinAt=p.Pos;
            u.Cards.Drawn=(int)k;u.Cards.DrawnRound=b.Round;
            Commit(b,u,m,it,MachineAction.Card);
        }
        static K Draw(Battle b,Unit u){
            var s=u.Cards;
            if(s.Pile.Count==0)s.Pile=Pile(b.Difficulty);
            var k=(K)ModReflect.Call(b,"DrawFrom",u,s);
            if(k!=K.None)return k;
            var left=s.Pile;s.Pile=Pile(b.Difficulty);
            k=(K)ModReflect.Call(b,"DrawFrom",u,s);
            if(k==K.None)s.Pile=left;
            return k;
        }
        internal static void Plan(Battle b,Unit u,Machine m,HashSet<int> claimed){
            var idle=new Intent{From=u.Pos,Dest=u.Pos,Kind=IntentKind.Wait,TargetId=b.Player.Id};
            if((m.Charging||m.Committed&&Charge(m.Locked.Card))&&(u.Cards.WindUp==0||m.Origin!=u.Pos)){
                Cancel(u,m);
                Commit(b,u,m,idle,MachineAction.None);return;
            }
            if(m.Committed){
                u.Intent=m.Locked;claimed?.Add(b.Grid.Index(u.Intent.Dest));return;
            }
            if(m.Charging){
                var it=m.Locked;it.Kind=IntentKind.Unleash;
                Commit(b,u,m,it,MachineAction.Card);return;
            }
            if(m.Heat>=2){Commit(b,u,m,idle,MachineAction.Cool);return;}
            if(!m.Cal){Search(b,u,m,claimed);return;}
            if(u.Gun!=null&&u.Gun.Loaded>0&&u.Gun.Jammed){
                idle.Kind=IntentKind.ClearJam;Commit(b,u,m,idle,MachineAction.Clear);return;
            }
            if(u.Gun!=null&&u.Gun.Loaded==0&&u.SpareMags>0){
                idle.Kind=IntentKind.Reload;Commit(b,u,m,idle,MachineAction.Reload);return;
            }
            if(!Visible(b,u)){
                Search(b,u,m,claimed);return;
            }
            if(u.Gun==null || (u.Gun.Loaded<=0 && u.SpareMags<=0)){
                idle.Kind=IntentKind.Pursue;idle.Dest=b.Player.Pos;idle.HasPlanAt=true;idle.PlanAt=idle.Dest;
                Commit(b,u,m,idle,MachineAction.Emergency);return;
            }
            var k=Draw(b,u);
            if(k==K.None){Search(b,u,m,claimed);return;}
            Announce(b,u,m,k);claimed?.Add(b.Grid.Index(u.Intent.Dest));
        }
        internal static void Search(Battle b,Unit u,Machine m,HashSet<int> claimed=null){
            if(CorePursuit.Active(b)){CorePursuit.Approach(b,u,m,claimed);return;}
            var dest=Tracking.Destination(b,u,m,claimed);
            m.Retarget=false;m.Reacquiring=true;
            Commit(b,u,m,new Intent{Kind=IntentKind.Investigate,From=u.Pos,Dest=dest},MachineAction.Search);
            claimed?.Add(b.Grid.Index(dest));
        }
        internal static void Cancel(Unit u,Machine m){
            m.Committed=m.Charging=false;m.Action=MachineAction.None;
            if(u.Cards!=null){u.Cards.WindUp=0;u.Cards.WindUpCells=null;}
        }
        static readonly Type[] ShotTypes={typeof(Unit),typeof(int)};
        [ThreadStatic] internal static Unit Shooter,Victim;
        [ThreadStatic] internal static bool Fired;
        static bool Fire(Battle b,Unit u,Unit t,int count){
            if(!Ready(u)||u.Gun.Loaded<count||t.Down||u.Down||b.IsOver||!Shootable(b,u,t.Pos))return false;
            var before=u.Gun.Loaded;
            var prior=Shooter;var victim=Victim;
            try{
                Shooter=u;Victim=t;Fired=false;
                ModReflect.Call(b,"EnemyShoot",ShotTypes,new object[]{u,count});
                return u.Gun.Loaded<before && Fired;
            }finally{Shooter=prior;Victim=victim;}
        }
        static void Move(Battle b,Unit u,Pos dest,int steps){
            if(dest!=u.Pos&&steps>0)ModReflect.Call(b,"EnemyMoveToward",u,dest,steps);
        }
        static bool Execute(Battle b,Unit u,Machine m,Intent it){
            var p=b.Player;var k=it.Card;
            if(k==K.Hesitate){m.Heat=0;return true;}
            if(k==K.GunFlash){
                if(m.FlashUsed||!b.Grid.Within(u.Pos,it.PlanAt,b.Cfg.ThrowRange)||!b.Grid.LineOfSight(u.Pos,it.PlanAt,b.ClosedDoorAt))return false;
                m.FlashUsed=true;ModReflect.Call(b,"ActFlashCard",u);return true;
            }
            if(!Ready(u))return false;
            if(Charge(k)){
                if(u.Pos!=m.Origin||u.Cards.WindUp==0)return false;
                if(it.Kind==IntentKind.WindUp){m.Charging=true;return false;}
                if(k==K.Spray){
                    var targets=b.Units.Where(t=>t!=u&&!t.Down&&u.Cards.WindUpCells.Contains(t.Pos)&&InFan(b,it.From,it.PlanAt,t.Pos))
                        .OrderBy(t=>b.Grid.Distance(u.Pos,t.Pos)).ThenBy(t=>t.Id).Take(3).ToArray();
                    foreach(var t in targets)Fire(b,u,t,1);
                    u.Facing=DirUtil.Toward(it.From,it.PlanAt,u.Facing);
                }else if(p.Pos==it.PlanAt)Fire(b,u,p,1);
                return true;
            }
            if(k==K.PinShot)return p.Pos==it.PlanAt&&Fire(b,u,p,1);
            if(k==K.Volley)return Battle.InBlast(it.PlanAt,p.Pos)&&Fire(b,u,p,2);
            if(!Walk(k))return false;
            // Re-evaluate movement only while the target remains visible.
            Pos dest=it.Dest;
            if(Visible(b,u)){
                var next=b.SeekStand(u,p.Pos,out bool fires);
                if(fires)dest=next;
            }
            Move(b,u,dest,b.SuppressedCells(u,HiveModifiers.Walk(b,u,2)));
            if(u.Down||u.StunTurns>0||b.IsOver||!Visible(b,u)||!Fire(b,u,p,1))return false;
            if(k==K.GunSuppress&&!u.Down)u.Cards.SuppressRound=b.Round+1;
            return true;
        }
        internal static void Act(Battle b,Unit u,Machine m){
            if(!m.Committed||m.Acted==b.Round||u.StunTurns>0||u.Down)return;
            var it=m.Locked;u.Intent=it;m.Committed=false;m.Acted=b.Round;
            switch(m.Action){
                case MachineAction.Cool:m.Heat=0;break;
                case MachineAction.Chase:
                    int cap=CloseCombat.Budget(b,u,m);
                    Move(b,u,CorePursuit.Step(b,u,b.TargetFor(u).Pos,cap),cap);
                    break;
                case MachineAction.Search:
                    int budget=m.Cal?b.SuppressedCells(u,HiveModifiers.Walk(b,u,2)):b.MoveOf(u);
                    var start=u.Pos;
                    Move(b,u,Tracking.Landing(b,u,it.Dest,budget),budget);
                    if(u.Pos==it.Dest||u.Pos==start)m.Sweep=(m.Sweep+1)%9;
                    if(u.Pos!=start)u.Facing=DirUtil.Toward(start,u.Pos,u.Facing);
                    break;
                case MachineAction.Clear:if(u.Gun!=null)ModReflect.Call(b,"EnemyClearJam",u);break;
                case MachineAction.Reload:if(u.Gun!=null&&u.Gun.Loaded==0)ModReflect.Call(b,"EnemyReload",u);break;
                case MachineAction.Emergency:
                    Move(b,u,it.Dest,b.SuppressedCells(u,HiveModifiers.Walk(b,u,2)));
                    if(!u.Down&&!b.IsOver&&u.StunTurns==0&&Visible(b,u)&&b.Grid.Adjacent(u.Pos,b.Player.Pos))
                        ModReflect.Call(b,"EnemyAttack",u,b.Player,0,0);
                    break;
                case MachineAction.Card:
                    if(Execute(b,u,m,it))m.Heat=Math.Min(2,m.Heat+Heat(it.Card));
                    if(Charge(it.Card)&&(it.Kind==IntentKind.Unleash||!m.Charging))Cancel(u,m);
                    break;
            }
            m.Action=MachineAction.None;
        }
    }
}


