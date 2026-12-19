using System;
using System.Linq;
using System.Runtime.CompilerServices;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed class Station
    {
        internal readonly string Job,Dept,Card,Supply;
        internal readonly Pos Door,Chest,Bell;
        internal readonly Pos[] Pool,Posts;
        readonly int x,y,x2,y2;
        Station(string job,string dept,string code,Pos door,Pos chest,Pos bell,Pos[] pool,Pos[] posts,int a,int b,int c,int d){
            Job=job;Dept=dept;Card=code+"_keycard";Supply="crypto_module_"+code;
            Door=door;Chest=chest;Bell=bell;Pool=pool;Posts=posts;x=a;y=b;x2=c;y2=d;
        }
        internal bool Inside(Pos p)=>p.X>=x&&p.X<=x2&&p.Y>=y&&p.Y<=y2;
        // The old rotor has one more northern row. All vault, rescue and
        // reinforcement coordinates must follow the recorded board.
        static Station Rotor(int offset) {
            Pos P(int x,int y)=>new Pos(x,y+offset);
            return new Station("移开检修车救人","工程","eng",P(18,13),P(21,13),P(9,5),
                new[]{P(6,10),P(2,3),P(12,5),P(10,11),P(19,6)},
                new[]{P(1,3),P(21,2),P(7,14),P(16,14)},19,13+offset,21,14+offset);
        }
        static readonly Station OldRotor=Rotor(1);
        internal static int Index(Station m)=>m==OldRotor?4:Array.IndexOf(All,m);
        internal static readonly Station[] All={
            new Station("解救维修工","工程","eng",new Pos(20,3),new Pos(21,1),new Pos(12,8),new Pos[]{new Pos(6,10),new Pos(2,3),new Pos(13,5),new Pos(18,7),new Pos(13,12)},new Pos[]{new Pos(6,1),new Pos(16,1),new Pos(9,15),new Pos(21,15)},19,1,21,2),
            new Station("营救拾荒者","治安","sec",new Pos(16,12),new Pos(19,12),new Pos(8,6),new Pos[]{new Pos(10,11),new Pos(3,4),new Pos(6,8),new Pos(12,5),new Pos(16,9)},new Pos[]{new Pos(1,2),new Pos(14,1),new Pos(19,6),new Pos(11,13)},17,12,19,13),
            new Station("救援受伤拾荒者","治安","sec",new Pos(20,3),new Pos(21,1),new Pos(12,7),new Pos[]{new Pos(4,8),new Pos(5,5),new Pos(9,7),new Pos(15,12),new Pos(12,1)},new Pos[]{new Pos(1,1),new Pos(18,1),new Pos(2,15),new Pos(19,15)},20,1,21,2),
            new Station("打开冷柜救人","医疗","med",new Pos(16,15),new Pos(19,14),new Pos(10,9),new Pos[]{new Pos(4,4),new Pos(6,13),new Pos(11,4),new Pos(15,8),new Pos(14,14)},new Pos[]{new Pos(2,1),new Pos(19,2),new Pos(7,15),new Pos(19,11)},17,14,19,15),
            Rotor(0),
            new Station("寻找机柜后的幸存者","工程","eng",new Pos(10,3),new Pos(11,1),new Pos(1,6),new Pos[]{new Pos(6,5),new Pos(2,9),new Pos(12,7),new Pos(17,9),new Pos(10,12)},new Pos[]{new Pos(1,1),new Pos(14,1),new Pos(19,8),new Pos(7,13)},10,1,11,2),
        };
        // Mode is copied at departure. Legacy mode is also used by the original regression suite.
        internal static int Mode=1;
        sealed class Visit { internal int Mode; internal Visit(int m){Mode=m;} }
        static readonly ConditionalWeakTable<Route,Visit> Trips=new ConditionalWeakTable<Route,Visit>();
        static readonly ConditionalWeakTable<RoomSetup,RouteNode> Owners=new ConditionalWeakTable<RoomSetup,RouteNode>();
        internal static void Assign(Route r) {
            int m=Trips.GetValue(r,route=>{
                if(HivePatrol.Departing==null&&!HiveLoot.Trips.TryGetValue(r,out _))return new Visit(Mode);
                var rules=HiveRates.ForRoute(r).Profile;
                Frames.Begin(r,rules);
                return new Visit(rules.Alarm?0:1);
            }).Mode;
            if(m!=0)return;
            foreach(var n in r.Nodes)
                if(n.Id>=0 && n.Id<All.Length && n.Alarm==null)
                    n.Alarm=new RoomAlarm{Cell=All[n.Id].Bell,State=AlarmState.Armed};
        }
        internal static void Setup(Route r,RouteNode n,RoomSetup rs) {
            HiveModifiers.Prepare(r,rs);
            if(n.Id<0 || n.Id>=All.Length || HiveDistrict.Find(n)==null)return;
            Assign(r);
            // Migrate only known legacy route cells, never recorded RoomSetup data. Keep cut/rung states on a revisit.
            if(n.Alarm!=null && ((n.Id==1 && n.Alarm.Cell==new Pos(10,8)) ||
                                 (n.Id==4 && (n.Alarm.Cell==new Pos(11,6)||n.Alarm.Cell==new Pos(9,6))) ||
                                 (n.Id==5 && n.Alarm.Cell==new Pos(11,4))))
                n.Alarm.Cell=All[n.Id].Bell;
            rs.Alarm=n.Alarm?.Clone();
            Owners.Remove(rs);Owners.Add(rs,n);
        }
        internal static bool HasSupply(RouteNode n,int id,Station m)=>n?.Boxes!=null && id>=0 && n.Boxes.Count>id && (HiveLoot.Nodes.TryGetValue(n,out var plan)
                ? plan.Rules.Boxes.Any(x=>x.Gate&&x.Node==n.Id&&x.Slot==id&&Station.All[n.Id]==m)
                  && n.Boxes[id].Any(item=>!item.Foreign&&!string.IsNullOrEmpty(item.Id))
                : n.Boxes[id].Any(item=>item.Id==m.Supply));
        internal static void Register(Battle b,RoomSetup rs,ulong seed) {
            if(rs?.SiteId!=HiveSite.Id||rs.Map==null)return;
            int k=Array.FindIndex(HiveDistrict.Stops,x=>HivePatrol.Matches(x,rs.Map));
            if(k<0)return;
            if(k==6){CoreDefense.Attach(b,rs.Memory);return;}
            var def=k==4&&rs.Map.Length==17?OldRotor:All[k];
            var box=b.Containers.FirstOrDefault(c=>c.Pos==def.Chest);
            if(box==null)return;
            if(Owners.TryGetValue(rs,out var node) && !HiveLoot.Nodes.TryGetValue(node,out _) && !HiveLoot.Legacy.TryGetValue(node,out _) && node.Boxes!=null && rs.Memory==null && node.Boxes.Count>box.Id){
                node.Boxes[box.Id]=new System.Collections.Generic.List<BoxItem>{
                    new BoxItem{Id=def.Supply,Units=1,Tier=1}};
            }
            Salvage.Attach(b,def,seed,rs.Memory,box.Id);
        }
    }
}
