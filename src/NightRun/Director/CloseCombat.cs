using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    // Dedicated resident decks. The same card id can have different movement by model.
    internal static class CloseCombat {
        internal const K Repair=K.CartelInject;
        static readonly Dictionary<K,string> Names=new Dictionary<K,string>{
            [K.Pursue]="巡猎步",[K.Sweep]="义肢横扫",[K.Stab]="伸缩突刺",[Repair]="组织再生",
            [K.RatCharge]="活塞冲撞",[K.Haymaker]="蓄力重砸",[K.Hesitate]="神经迟滞",
            [K.ThiefTrip]="钩绊",[K.LockOn]="锁定追猎",[K.RatBurrow]="越障扑击",
            [K.Pounce]="猎手扑击",[K.RatAnkle]="缠足爪",[K.RatFlank]="协同扑击",
            [K.MeatRam]="撞退",[K.MeatCrush]="过载震地",[K.ShotgunBreach]="液压拆解"
        };
        internal static string Name(K k)=>Names.TryGetValue(k,out var s)?s:k.ToString();
        static readonly Pos[] Axes={new Pos(1,0),new Pos(0,1),new Pos(-1,0),new Pos(0,-1)};
        internal static bool Heavy(K k)=>k==K.Haymaker||k==K.MeatCrush;
        internal static bool Charge(K k)=>Heavy(k)||k==K.Stab;
        internal static int Heat(K k)=>Heavy(k)||k==K.ShotgunBreach?2:
            k==K.Pursue||k==K.LockOn||k==Repair||k==K.Hesitate?0:1;
        static int Power(K k){
            switch(k){
                case K.Haymaker:return 145;
                case K.MeatCrush:return 125;
                case K.Stab:return 120;
                case K.RatCharge:return 115;
                case K.RatBurrow:case K.RatFlank:return 110;
                case K.Pounce:return 90;
                case K.Sweep:return 85;
                case K.LockOn:return 75;
                case K.RatAnkle:return 65;
                case K.ThiefTrip:return 60;
                case K.Hesitate:case Repair:case K.ShotgunBreach:return 0;
                default:return 100;
            }
        }
        static int Range(int kind,K k){
            switch(k){
                case K.RatCharge:return kind==Frames.Breaker?5:4;
                case K.Pursue:return kind==Frames.Tracker?4:3;
                case K.Haymaker:return kind==Frames.Breaker?1:0;
                case K.RatBurrow:case K.Pounce:return 4;
                case K.MeatRam:case K.LockOn:case K.RatAnkle:case K.ThiefTrip:case K.RatFlank:return 3;
                default:return 0;
            }
        }
        internal static DeckKind Deck(int kind)=>(DeckKind)(8310+kind);
        static readonly Dictionary<DeckKind,DeckDef[]> Tables=new Dictionary<DeckKind,DeckDef[]>();
        static CloseCombat(){
            foreach(int kind in new[]{Frames.Claw,Frames.Tracker,Frames.Breaker}){
                var table=Tables[Deck(kind)]=new DeckDef[3];
                for(int d=0;d<3;d++){
                    var cards=new List<CardDef>();
                    void Add(K k,int n,int e,int h){
                        int count=d==0?n:d==1?e:h;if(count==0)return;
                        int dmg=(kind==3?30+3*d:kind==1?16+2*d:20+2*d);
                        cards.Add(new CardDef{Kind=k,Count=count,Move=Range(kind,k),
                            Mode=Power(k)==0?CardMode.Still:Charge(k)?CardMode.Ultimate:
                                k==K.Pursue?CardMode.Semi:CardMode.Zone,
                            Damage=(dmg*Power(k)+50)/100,DamageAbs=true});
                    }
                    Add(K.Pursue,kind==1?2:1,kind==1?2:1,kind==1?2:1);
                    Add(K.Hesitate,1,0,0);
                    if(kind==Frames.Breaker){
                        Add(K.MeatRam,1,2,2);Add(K.RatCharge,1,2,2);Add(K.LockOn,0,3,3);
                        Add(K.Sweep,1,1,1);Add(K.Haymaker,1,1,0);Add(K.MeatCrush,0,0,1);
                        Add(K.ShotgunBreach,1,1,1);
                    }else{
                        Add(K.LockOn,0,4,4);Add(K.RatCharge,1,1,0);Add(K.RatBurrow,0,0,1);
                        if(kind==Frames.Claw){
                            Add(K.Sweep,1,2,2);Add(K.Stab,1,1,1);Add(K.Haymaker,1,0,0);
                            Add(Repair,1,1,1);Add(K.ThiefTrip,0,1,1);
                        }else{
                            Add(K.Pounce,2,2,2);Add(K.RatAnkle,1,1,1);Add(K.RatFlank,0,1,1);
                        }
                    }
                    table[d]=new DeckDef{Deck=Deck(kind),BaseMove=kind==1?4:3,Base=K.Pursue,Cards=cards.ToArray()};
                }
            }
        }
        internal static DeckDef Table(Battle b,DeckKind id)=>Tables.TryGetValue(id,out var t)?t[(int)b.Difficulty]:null;
        internal static void Init(Battle b,Unit u,int kind){
            int d=(int)b.Difficulty;
            u.MaxHp=u.Hp=(kind==3?160:kind==1?60:70)*(5+d)/5;
            u.AttackDamage=kind==3?30+3*d:kind==1?16+2*d:20+2*d;
            u.AttackHit=(kind==3?75:kind==1?80:85)+5*d;
            u.AttackBleedChance=0;
            u.MoveCells=kind==1?4:3;
            u.Cards=new CardState{Deck=Deck(kind)};
            u.Cards.Pile=Pile(b,u);
        }
        static List<int> Pile(Battle b,Unit u)=>Table(b,u.Cards.Deck).Cards
            .Where(c=>c.Kind!=Repair||!Machines.Of(b,u).Repaired)
            .SelectMany(c=>Enumerable.Repeat((int)c.Kind,c.Count)).ToList();
        static Pos Delta(Pos from,Pos to)=>new Pos(Math.Sign(to.X-from.X),Math.Sign(to.Y-from.Y));
        static Pos At(Pos p,Pos d,int i)=>new Pos(p.X+d.X*i,p.Y+d.Y*i);
        static bool Free(Battle b,Pos p)=>b.Grid.Walkable(p)&&!b.IsOccupied(p)&&!b.ClosedDoorAt(p)&&!b.AlarmBlocks(p);
        static bool Axis(Pos x,Pos y)=>x.X==y.X||x.Y==y.Y;
        static int Gap(Pos x,Pos y)=>Math.Abs(x.X-y.X)+Math.Abs(x.Y-y.Y);
        static bool Near(Battle b,Pos x,Pos y)=>b.Grid.Adjacent(x,y)&&b.CanSee(x,y);
        static bool Open(Battle b,Pos p)=>b.Grid.InBounds(p)&&b.Grid.Get(p)!=Terrain.FullCover&&
            b.Grid.Get(p)!=Terrain.Void&&!b.ClosedDoorAt(p);
        static bool Partner(Unit v,Unit u,Battle b)=>v!=null&&v!=u&&!v.IsAlly&&!v.Down&&!v.Escaped&&
            v.StunTurns==0&&v.Hp>0&&Machines.Of(b,v)?.Armed==false&&Near(b,v.Pos,b.Player.Pos);
        static bool Breakable(Battle b,Pos p){
            if(!b.Grid.InBounds(p)||b.Grid.Get(p)!=Terrain.HalfCover||p==b.Entry||p==b.Exit||
               p==NorthPlan.Center||p==NorthPlan.Gate||b.Alarm?.Cell==p||Salvage.For(b)?.Job==p)return false;
            return !b.Containers.Any(x=>x.Pos==p)&&!b.Machines.Any(x=>x.Pos==p)&&
                !b.Doors.Any(x=>x.Pos==p)&&!b.Switches.Any(x=>x.Pos==p)&&b.UnitAt(p)==null&&b.BodyAt(p)==null;
        }

        // Search for a shortest route to contact, not the occupied target cell.
        // Unknown player positions cannot influence a clue or terminal preview.
        internal static int Route(Battle b,Unit u,Pos goal,bool contact,int cap,out Pos dest){
            var g=b.Grid;dest=u.Pos;
            if(contact?Near(b,u.Pos,goal):u.Pos==goal)return 0;
            int[] parent=new int[g.Count];
            int[] dist=g.Flood(u.Pos,p=>b.ClosedDoorAt(p)||b.AlarmBlocks(p)||
                (contact?b.IsOccupied(p):b.UnitAt(p)?.IsAlly==false),g.Count,parent);
            int pick=-1,best=int.MaxValue;
            for(int i=0;i<dist.Length;i++){
                if(dist[i]<=0||dist[i]>=best)continue;
                var at=g.At(i);
                if(contact?!Near(b,at,goal):at!=goal)continue;
                pick=i;best=dist[i];
            }
            if(pick<0)return -1;
            while(dist[pick]>cap)pick=parent[pick];
            dest=g.At(pick);return best;
        }
        static bool Row(Battle b,Pos foot,Pos target,out Pos center){
            foreach(var d in Axes){
                var p=foot+d;
                if(Open(b,p)&&((target.X-foot.X)*d.X+(target.Y-foot.Y)*d.Y)==1&&Near(b,foot,target)){
                    center=p;return true;
                }
            }
            center=foot;return false;
        }
        static bool CanArm(Battle b,Unit u,K k)=>!b.Units.Any(v=>v!=u&&!v.Down&&v.StunTurns<=0&&
            Machines.Of(b,v) is Machine m&&(m.Charging||m.Committed)&&
            (Heavy(k)?Heavy(m.Locked.Card):Charge(m.Locked.Card)));
        static bool Build(Battle b,Unit u,Machine m,K k,out Intent it,out int mate){
            var from=u.Pos;var p=b.Player.Pos;
            it=new Intent{Kind=IntentKind.Zone,Card=k,TargetId=b.Player.Id,From=from,Dest=from,PlanAt=p,HasPlanAt=true};
            mate=-1;
            if(m.Armed||u.Down||u.StunTurns>0||m.Heat>=2||m.Charging||u.Mood!=Mood.Hostile||
                !Table(b,Deck(m.Kind)).Cards.Any(c=>c.Kind==k))return false;
            bool sight=Calibration.Visible(b,u);
            bool pursuit=CorePursuit.Active(b)&&(k==K.Pursue||k==K.LockOn);
            if(pursuit){
                var foe=b.TargetFor(u);it.TargetId=foe.Id;p=it.PlanAt=foe.Pos;
            }else if(!sight){
                if(!m.HasClue||m.Clue==from||(k!=K.LockOn&&k!=K.ShotgunBreach))return false;
                p=it.PlanAt=m.Clue;
            }
            int max=b.SuppressedCells(u,HiveModifiers.Walk(b,u,Range(m.Kind,k),k==K.RatCharge));
            if(Charge(k)&&!CanArm(b,u,k))return false;
            switch(k){
                case K.Hesitate:case Repair:
                    it.PlanAt=from;it.Kind=IntentKind.Wait;
                    return k==K.Hesitate||(!m.Repaired&&u.Hp>0&&u.Hp*2<=u.MaxHp);
                case K.Sweep:return Row(b,from,p,out it.PlanAt);
                case K.Stab:it.PlanAt=from;return Near(b,from,p);
                case K.Haymaker:
                    if(Row(b,from,p,out it.PlanAt))return true;
                    if(max>0)foreach(var d in Axes){
                        var foot=from+d;
                        if(Free(b,foot)&&Open(b,foot+d)&&Near(b,foot,p)&&
                           (p.X-foot.X)*d.X+(p.Y-foot.Y)*d.Y==1){
                            it.Dest=foot;it.PlanAt=foot+d;return true;
                        }
                    }
                    return false;
                case K.MeatCrush:
                    foreach(var d in Axes)if(Open(b,from+d)&&Gap(from+d,p)<=1){
                        it.PlanAt=from+d;return true;
                    }
                    return false;
                case K.ShotgunBreach:
                    if(m.Breaches>(int)b.Difficulty)return false;
                    foreach(var d in Axes)if(Gap(from+d,p)<Gap(from,p)&&Breakable(b,from+d)){
                        it.PlanAt=from+d;return true;
                    }
                    return false;
                case K.RatCharge:case K.RatBurrow:case K.Pounce:{
                    int n=Gap(from,p);bool rush=k==K.RatCharge;
                    if(!Axis(from,p)||n<(rush&&m.Kind==Frames.Breaker?3:2)||n>(rush?max:max+1))return false;
                    int half=0;var dir=Delta(from,p);
                    for(int i=1;i<n;i++){
                        var at=At(from,dir,i);
                        if(k==K.RatBurrow&&i<n-1&&Breakable(b,at)){half++;continue;}
                        if(!Free(b,at))return false;
                    }
                    it.Dest=At(from,dir,n-1);
                    return k==K.RatBurrow?half==1:half==0;
                }
                case K.RatAnkle:if(pending(b.Player.HobbledRound))return false;break;
                case K.ThiefTrip:if(pending(b.Player.TrippedRound))return false;break;
                case K.RatFlank:
                    mate=b.Units.FirstOrDefault(v=>Partner(v,u,b))?.Id??-1;
                    if(mate<0)return false;break;
            }
            int steps=Route(b,u,p,sight||pursuit,max,out it.Dest);
            if(k==K.Pursue)it.Kind=IntentKind.Pursue;
            if(k==K.LockOn)return steps>=0;

            return steps>=0&&(k==K.Pursue||steps<=max);
            bool pending(int round)=>round>0&&round>=b.Round;
        }
        internal static bool Legal(Battle b,Unit u,Machine m,K k)=>Build(b,u,m,k,out _,out _);

        internal static int Budget(Battle b,Unit u,Machine m){
            int raw=m.Action==MachineAction.Advance?4:Range(m.Kind,m.Locked.Card);
            if(m.Action==MachineAction.Chase)return Math.Min(m.Limit,b.MoveOf(u));
            if(m.Action==MachineAction.Search)return b.MoveOf(u);
            if(m.Locked.Card==K.Haymaker&&m.Locked.Dest==m.Locked.From)return 0;
            return Math.Min(m.Limit,b.SuppressedCells(u,HiveModifiers.Walk(b,u,raw,m.Locked.Card==K.RatCharge)));
        }
        static bool Advance(Battle b,Unit u,Machine m,bool seen,out Pos target){
            bool core=CorePursuit.Active(b);
            target=core?b.TargetFor(u).Pos:seen?b.Player.Pos:m.HasClue?m.Clue:NorthPlan.Center;
            if(m.Kind!=Frames.Breaker||(!seen&&!m.HasClue&&!core))return false;
            if(Route(b,u,target,core||seen,4,out _)<4)return false;
            // At four or more steps to contact, only a straight charge can still hit.
            return !seen||!Legal(b,u,m,K.RatCharge)||
                (u.Cards.Pile.Count>0&&!u.Cards.Pile.Contains((int)K.RatCharge)&&
                 u.Cards.Pile.Any(id=>Legal(b,u,m,(K)id)));
        }
        static K Draw(Battle b,Unit u){
            var s=u.Cards;
            if(s.Pile.Count==0)s.Pile=Pile(b,u);
            var k=(K)ModReflect.Call(b,"DrawFrom",u,s);
            if(k!=K.None)return k;
            var keep=s.Pile;s.Pile=Pile(b,u);
            k=(K)ModReflect.Call(b,"DrawFrom",u,s);
            if(k==K.None)s.Pile=keep;
            return k;
        }
        internal static void Plan(Battle b,Unit u,Machine m,HashSet<int> claims,bool seen){
            var idle=new Intent{From=u.Pos,Dest=u.Pos,Kind=IntentKind.Wait,TargetId=b.Player.Id};
            if((m.Committed||m.Charging)&&Charge(m.Locked.Card)&&(u.Pos!=m.Origin||u.Cards.WindUp==0)){
                Calibration.Cancel(u,m);Calibration.Commit(b,u,m,idle,MachineAction.None);return;
            }
            if(m.Committed){
                if(m.Action==MachineAction.Card||m.Action==MachineAction.Advance)m.Limit=Budget(b,u,m);
                u.Intent=m.Locked;
                if(m.Action==MachineAction.Card&&m.Locked.Card!=K.None&&
                    (m.Locked.Card==K.RatCharge||m.Locked.Card==K.MeatRam||m.Locked.Card==K.Pursue||
                     m.Locked.Card==K.RatAnkle||m.Locked.Card==K.ThiefTrip||m.Locked.Card==K.RatFlank)){
                    var it=m.Locked;it.Dest=Landing(b,u,m);u.Intent=it;
                }
                claims?.Add(b.Grid.Index(u.Intent.Dest));return;
            }
            if(m.Charging){
                var release=m.Locked;release.Kind=IntentKind.Unleash;
                Calibration.Commit(b,u,m,release,MachineAction.Card);return;
            }
            if(m.Heat>=2){Calibration.Commit(b,u,m,idle,MachineAction.Cool);return;}
            if(Advance(b,u,m,seen,out var target)){
                m.Limit=b.SuppressedCells(u,HiveModifiers.Walk(b,u,4));
                idle.Kind=IntentKind.Investigate;idle.HasPlanAt=true;idle.PlanAt=target;
                idle.Dest=target;
                if(CorePursuit.Active(b))idle.Kind=IntentKind.Pursue;
                Calibration.Commit(b,u,m,idle,MachineAction.Advance);
                if(CorePursuit.Active(b))CorePursuit.Update(b,u,m);
                return;
            }
            // A previously sighted target can be pursued only as far as its last known cell.
            bool trail=!seen&&m.Lead==Cue.Sight&&!Near(b,u.Pos,m.Clue)&&u.Cards.Pile.Contains((int)K.LockOn)&&Legal(b,u,m,K.LockOn);
            if(!seen&&!trail&&!CorePursuit.Active(b)){
                Calibration.Search(b,u,m,claims);return;
            }
            var k=Draw(b,u);
            if(k==K.None||!Build(b,u,m,k,out var it2,out int mate)){Calibration.Search(b,u,m,claims);return;}
            m.Limit=b.SuppressedCells(u,HiveModifiers.Walk(b,u,Range(m.Kind,k),k==K.RatCharge));m.Partner=mate;m.Origin=u.Pos;
            if(k==Repair)m.RepairHp=u.Hp;
            if(Charge(k)){
                it2.Kind=IntentKind.WindUp;
                u.Cards.WindUp=(int)k;u.Cards.WindUpRound=b.Round;u.Cards.WindUpAt=it2.PlanAt;
            }
            u.Cards.Drawn=(int)k;u.Cards.DrawnRound=b.Round;
            if(it2.PlanAt!=u.Pos)u.Facing=DirUtil.Toward(u.Pos,it2.PlanAt,u.Facing);
            Calibration.Commit(b,u,m,it2,MachineAction.Card);
            if(Charge(k))u.Cards.WindUpCells=Area(b,u,m);
            claims?.Add(b.Grid.Index(it2.Dest));
        }

        static Pos Line(Battle b,Unit u,Intent it,int max,List<Pos> cells,out Unit hit){
            hit=null;Pos last=it.From,dir=Delta(it.From,it.PlanAt);
            for(int i=1;i<=max;i++){
                var at=At(it.From,dir,i);
                if(!b.Grid.Walkable(at)||b.ClosedDoorAt(at)||b.AlarmBlocks(at))break;
                var v=b.UnitAt(at);
                if(v!=null){if(!v.IsAlly)break;hit=v;if(cells==null)break;}
                cells?.Add(at);last=at;
            }
            return last;
        }
        internal static Pos Landing(Battle b,Unit u,Machine m){
            var it=m.Locked;int cap=Budget(b,u,m);
            if(CorePursuit.Active(b)&&CorePursuit.Mobile(m))return CorePursuit.Step(b,u,b.TargetFor(u).Pos,cap);
            if(it.Card==K.RatCharge)return Line(b,u,it,cap,null,out _);
            if(m.Action==MachineAction.Advance){
                Route(b,u,it.PlanAt,b.UnitAt(it.PlanAt)?.IsAlly==true&&Calibration.Visible(b,u),cap,out Pos at);
                return at;
            }
            return Tracking.Landing(b,u,it.Dest,cap);
        }
        internal static List<Pos> Area(Battle b,Unit u,Machine m){
            var it=m.Locked;var k=it.Card;var cells=new List<Pos>();
            var center=it.PlanAt;var f=it.Dest;
            void Add(Pos p){if(Open(b,p)&&!cells.Contains(p))cells.Add(p);}
            if(k==K.RatCharge)Line(b,u,it,Budget(b,u,m),cells,out _);
            else if(k==K.Sweep||k==K.Haymaker){
                var dir=Delta(f,center);
                if(Open(b,center))for(int i=-1;i<=1;i++){
                    var at=At(center,new Pos(dir.Y,-dir.X),i);
                    if(Near(b,f,at))Add(at);
                }
            }else if(k==K.MeatCrush){
                if(Open(b,center)){Add(center);foreach(var d in Axes)Add(center+d);}
            }else if(k==K.Stab){
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                    var at=it.From+new Pos(x,y);
                    if(Open(b,at)&&Near(b,it.From,at))Add(at);
                }
            }else if(k==K.ShotgunBreach||k==Repair)Add(center);
            else if(k==K.RatBurrow||k==K.Pounce){
                if(Gap(it.From,f)<=Budget(b,u,m))Add(center);
            }else if(Power(k)>0&&Near(b,Landing(b,u,m),center))Add(center);
            return cells;
        }
        // PlanAt is the original aim, not the only cell a pursuing claw can hit.
        // Both the move tooltip and the actual walk resolve the same new goal.
        static Pos ContactGoal(Battle b,Unit u,Machine m,int cap,Unit target,bool core,Pos? ordered){
            var it=m.Locked;
            if(core)return ordered??CorePursuit.Step(b,u,target.Pos,cap);
            var land=ordered??it.Dest;
            if(it.Card==K.LockOn){
                bool seen=Calibration.Visible(b,u);
                Route(b,u,seen?target.Pos:m.HasClue?m.Clue:it.PlanAt,seen,cap,out land);
            }else if(it.Card==K.Pursue){
                int cone=b.Cfg.CardConeMelee;
                if(!ordered.HasValue&&Calibration.Visible(b,u)&&Battle.InCone(it.From,it.PlanAt,target.Pos,cone))
                    Route(b,u,target.Pos,true,cap,out land);
                if(land!=it.From&&!Battle.InCone(it.From,it.PlanAt,land,cone))land=u.Pos;
            }
            return land;
        }
        internal static bool HitsAt(Battle b,Unit u,Machine m,Pos at){
            var it=m.Locked;var k=it.Card;
            if(Charge(k)&&(u.Cards.WindUp==0||u.Pos!=it.From||
                (it.Dest!=u.Pos&&(Budget(b,u,m)<1||!Free(b,it.Dest)))))return false;
            if(at!=b.Player.Pos||(k!=K.Pursue&&k!=K.LockOn&&k!=K.RatAnkle&&k!=K.ThiefTrip&&k!=K.RatFlank))
                return Area(b,u,m).Contains(at);
            if(!m.Committed||m.Acted==b.Round||b.Player.Down||(u.Pos!=it.From&&k!=K.LockOn))return false;
            bool core=CorePursuit.Active(b)&&(k==K.Pursue||k==K.LockOn);
            if(core&&b.TargetFor(u)!=b.Player)return false;
            var order=k==K.Pursue?MovementSelection.OrderFor(b,u):null;
            var ordered=order==null?(Pos?)null:MovementSelection.SelectLanding(b,u,order,null);
            int cap=Budget(b,u,m);
            var goal=ContactGoal(b,u,m,cap,b.Player,core,ordered);
            var land=b.PreviewEnemyWalk(u,goal,cap);
            if(!Near(b,land,at)||!b.Grid.Within(land,at,u.VisionCells-b.DarkLoss(u)+b.Conspicuous()))return false;
            return k!=K.RatFlank||(land==it.Dest&&Partner(b.Find(m.Partner),u,b));
        }
        static void Walk(Battle b,Unit u,Pos dest,int n){
            if(dest!=u.Pos&&n>0)ModReflect.Call(b,"EnemyMoveToward",u,dest,n);
        }
        static bool Active(Battle b,Unit u)=>!u.Down&&!b.IsOver&&u.StunTurns==0;
        static bool Strike(Battle b,Unit u,Unit v){
            if(v==null||v==u||v.Down||!Active(b,u))return false;
            return (bool)ModReflect.Call(b,"EnemyAttack",u,v,0,0);
        }
        static bool Execute(Battle b,Unit u,Machine m,Intent it){
            var k=it.Card;var p=b.Player;int cap=Budget(b,u,m);
            if(k==K.Hesitate){m.Heat=0;return true;}
            if(k==Repair){
                if(!m.Repaired&&u.Hp>=m.RepairHp){
                    int before=u.Hp;
                    u.Hp=Math.Min(u.MaxHp,u.Hp+(u.MaxHp*15+50)/100);m.Repaired=true;
                    if(u.Hp>before)HiveLog.Write(b,"[战斗] "+Frames.NameOf(b,u)+u.Id+"恢复 "+(u.Hp-before)+" 点生命。");
                }
                return true;
            }
            if(u.Pos!=it.From&&k!=K.LockOn)return false;
            if(Charge(k)){
                if(u.Cards.WindUp==0)return false;
                if(it.Kind==IntentKind.WindUp){m.Charging=true;return false;}
                if(it.Dest!=u.Pos){
                    if(cap<1||!Free(b,it.Dest))return false;
                    Walk(b,u,it.Dest,1);
                    if(u.Pos!=it.Dest||!Active(b,u))return false;
                }
            }
            if(Charge(k)||k==K.Sweep){
                var zone=Area(b,u,m);
                foreach(var v in b.Units.Where(v=>v!=u&&!v.Down&&zone.Contains(v.Pos)&&
                        (v.IsAlly||k==K.Sweep||k==K.MeatCrush)).ToArray())Strike(b,u,v);
                return true;
            }
            if(k==K.ShotgunBreach){
                if(!Breakable(b,it.PlanAt)||m.Breaches>(int)b.Difficulty)return false;
                ModReflect.Call(b,"BlastCover",u,it.PlanAt);m.Breaches++;
                Frames.RemovedCover(b,it.PlanAt);return true;
            }
            if(k==K.RatCharge||k==K.Pounce){
                bool rush=k==K.RatCharge;
                var dest=Line(b,u,it,rush?cap:Math.Min(cap,Gap(it.From,it.Dest)),null,out var hit);
                Walk(b,u,dest,cap);
                if(u.Pos==dest){
                    if(rush&&hit!=null)Strike(b,u,hit);
                    else if(!rush&&u.Pos==it.Dest&&p.Pos==it.PlanAt&&!p.Down)Strike(b,u,p);
                }
                return true;
            }
            if(k==K.RatBurrow){
                if(cap<Gap(it.From,it.Dest)||!Free(b,it.Dest))return false;
                var dir=Delta(it.From,it.Dest);int half=0;
                for(int i=1;i<Gap(it.From,it.Dest);i++){
                    var cell=At(it.From,dir,i);
                    if(Breakable(b,cell))half++;else if(!Free(b,cell))return false;
                }
                if(half!=1)return false;
                u.Pos=it.Dest;
                ModReflect.Call(b,"Emit",EventType.Moved,u.Id,0,Gap(it.From,it.Dest),it.From,it.Dest);
                ModReflect.Call(b,"AfterEnemyMove",u);
                if(p.Pos==it.PlanAt)Strike(b,u,p);
                return true;
            }
            bool core=CorePursuit.Active(b)&&(k==K.LockOn||k==K.Pursue);
            var target=core?b.TargetFor(u):p;
            var order=k==K.Pursue?MovementSelection.OrderFor(b,u):null;
            if(order!=null){
                order.StartedAt=u.Pos;
                order.UsedLanding=MovementSelection.SelectLanding(b,u,order,null);
            }
            Walk(b,u,ContactGoal(b,u,m,cap,target,core,order?.UsedLanding),cap);
            if(order!=null)order.ResolvedAt=u.Pos;
            if(core){
                if(Active(b,u)&&!target.Down&&Near(b,u.Pos,target.Pos)&&b.SeesAlly(u,target,true))Strike(b,u,target);
                return true;
            }
            if(!Active(b,u)||!Near(b,u.Pos,p.Pos)||!Calibration.Visible(b,u))return true;
            if(k==K.MeatRam&&(p.Pos!=it.PlanAt||u.Pos!=it.Dest))return true;
            if(k==K.RatFlank&&(u.Pos!=it.Dest||!Partner(b.Find(m.Partner),u,b)))return true;
            if(Strike(b,u,p)&&!p.Down){
                if(k==K.MeatRam)ModReflect.Call(b,"PushPlayer",u,p,false);
                if(k==K.RatAnkle&&p.HobbledRound<b.Round){
                    p.HobbledRound=b.Round+1;
                    ModReflect.Call(b,"Emit",EventType.Hobbled,u.Id,p.Id,1,u.Pos,p.Pos);
                }
                if(k==K.ThiefTrip&&p.TrippedRound<b.Round){
                    p.TrippedRound=b.Round+1;
                    ModReflect.Call(b,"Emit",EventType.HardCard,u.Id,p.Id,(int)k,u.Pos,p.Pos);
                }
            }
            return true;
        }
        internal static void Act(Battle b,Unit u,Machine m){
            if(!m.Committed||m.Acted==b.Round||!Active(b,u))return;
            if(m.Action!=MachineAction.Card&&m.Action!=MachineAction.Advance){Calibration.Act(b,u,m);return;}
            var it=m.Locked;u.Intent=it;m.Committed=false;m.Acted=b.Round;
            if(m.Action==MachineAction.Advance){
                var dest=Landing(b,u,m);
                Walk(b,u,dest,Budget(b,u,m));
            }
            else{
                if(Execute(b,u,m,it))m.Heat=Math.Min(2,m.Heat+Heat(it.Card));
                if(Charge(it.Card)&&(it.Kind==IntentKind.Unleash||!m.Charging))Calibration.Cancel(u,m);
            }
            m.Action=MachineAction.None;
        }
    }
}
