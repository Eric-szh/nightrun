using System;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed partial class Salvage
    {
        // Resolve members of the declared NightRun dependency only when spawning.
        static int AllocateId(Battle battle){
            int id=ModReflect.Get<int>(battle,"_nextId");
            ModReflect.Set(battle,"_nextId",id+1);
            return id;
        }
        static void Toughen(Battle b,Unit unit)=>ModReflect.Call(b,"Toughen",unit);
        static void Announce(Battle b,Unit u,Pos p)=>
            ModReflect.Call(b,"Emit",EventType.Reinforced,u.Id,0,0,p,p);
        internal Pos[] Picks(Battle b,bool alarm,int count){
            var d=Walk(b);
            var choices=Map.Posts.Where(p=>!Frames.ReservedEntry(b,p)&&b.Grid.Walkable(p)&&!b.IsOccupied(p)&&b.BodyAt(p)==null&&d[b.Grid.Index(p)]>0);
            if(!alarm)return choices.OrderByDescending(p=>d[b.Grid.Index(p)]).Take(count).ToArray();
            var pool=choices.ToArray();
            uint r=unchecked(salt^(uint)b.Round*2246822519u);
            for(int i=pool.Length-1;i>0;i--){
                r=unchecked(1664525u*r+1013904223u);
                int j=(int)((r>>8)%(i+1));
                var temp=pool[i];pool[i]=pool[j];pool[j]=temp;
            }
            return pool.Take(count).ToArray();
        }
        Pos PatrolEnd(Battle b,Pos start){
            var d=b.Grid.Flood(start,p=>b.AlarmBlocks(p)||Distance(p,b.Entry)<=4||Distance(p,b.Exit)<=4,9999,null);
            return Enumerable.Range(0,b.Grid.Count).Where(i=>d[i]>=3&&d[i]<=7)
                .Select(i=>b.Grid.At(i)).Where(p=>!Map.Posts.Contains(p)&&!b.IsOccupied(p))
                .OrderBy(p=>Distance(p,new Pos(b.Grid.W/2,b.Grid.H/2))).DefaultIfEmpty(start).First();
        }
        internal static Unit AddEnemy(Battle b,Pos p,bool alarm){
            var u=Enemies.Thief(AllocateId(b),p,b.Cfg);
            Toughen(b,u);
            u.Mood=alarm?Mood.Hostile:Mood.Unaware;
            u.Post=p;
            b.Units.Add(u);
            Announce(b,u,p);
            return u;
        }
        internal int Spawn(Battle b,int count,bool alarm){
            Frames.Observe(b);
            Frames.MarkDispatch(b,alarm);
            var picks=Picks(b,alarm,count);
            int before=b.Units.Count;
            foreach(var p in picks){
                if(p==picks[0]&&Frames.Reserve(b,p,alarm))continue;
                var u=AddEnemy(b,p,alarm);
                Frames.Reinforce(b,u,Frames.Claw);
                var end=alarm?b.Player.Pos:Machines.Active(b)?p:PatrolEnd(b,p);
                u.Facing=DirUtil.Toward(p,end,u.Facing);
                if(!alarm&&end!=p){
                    u.Patrol=new[]{p,end};u.PatrolIndex=1;u.Trait=Trait.Patrol;
                }
                if(alarm)b.AlarmArrivals++;
            }
            // A reserved tracker counts towards the quota but is not in the room yet.
            int entered=b.Units.Count-before;
            if(entered>0)HiveLog.Write(b,(alarm?"[警报] 增援抵达 ":"[战斗] 巡逻入场 ")+entered+" 人");
            return picks.Length;
        }
    }
    [HarmonyPatch(typeof(Battle),"SpawnReinforcements")]
    internal static class DistrictAlarm {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,int __0){
            var s=Salvage.For(__instance);
            if(s==null||!__instance.AlarmRungHere)return true;
            s.Sent=true;s.Due=0;
            s.Missing=__0-s.Spawn(__instance,__0,true);
            s.Last="警报响起 · 增援已出动";
            return false;
        }
    }
}
