using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NightRun.Rules;
using HarmonyLib;

namespace NightRunRatDirector {
    internal sealed partial class Frames {
        // Only existing legal reinforcement slots may be reserved. The decision is
        // made once per wave and survives a blocked entry or room reconstruction.
        readonly List<(Pos Cell,int Round,bool Alarm)> arrivals=new List<(Pos,int,bool)>();
        static readonly ConditionalWeakTable<RoomMemory,int[]> WaveData=new ConditionalWeakTable<RoomMemory,int[]>();
        // A room can call one high-alert patrol and one physical alarm. Freeze
        // their evidence independently, even if every entrance is blocked.
        int patrolClue=-1,alarmClue=-1;
        internal static void MarkDispatch(Battle b,bool alarm){
            if(!Live.TryGetValue(b,out var f)||f.plan[0]!=Version)return;
            if(alarm){
                // A rung alarm reveals the location once to all responders.
                if(f.alarmClue<0)f.alarmClue=b.Grid.Index(b.Player.Pos);
            }else if(f.patrolClue<0)f.patrolClue=b.Grid.Index(Tracking.PatrolClue(b));
        }
        [HarmonyPatch(typeof(Battle),"AlertFull")]
        internal static class PeakBeforeReset {
            static bool Prepare() => !DirectorHost.UseLegacy;

            static void Prefix(Battle __instance)=>Observe(__instance);
        }
        [HarmonyPatch(typeof(Battle),"RaiseAlert")]
        internal static class PeakAfterAlert {
            static bool Prepare() => !DirectorHost.UseLegacy;

            static void Postfix(Battle __instance)=>Observe(__instance);
        }
        internal static bool ReservedEntry(Battle b,Pos p)=>Live.TryGetValue(b,out var f)&&f.arrivals.Any(a=>a.Cell==p);
        internal static bool Reserve(Battle b,Pos p,bool alarm){
            if(!Live.TryGetValue(b,out var f)||!Machines.Active(b))return false;
            int d=(int)b.Difficulty;
            // An alarm rung inside EndTurn is followed immediately by StartRound.
            // Keep one full player turn between the notice and the new unit.
            int due=b.Round+(alarm&&ModReflect.Get<int>(b,"_actingUnitId")>=0?2:1);
            if(f.peak<(d==0?16:d==1?12:10)||f.trackers>=(d==2?2:1)||f.arrivals.Any(a=>a.Round==due))return false;
            int roll=(int)(Roll(f.seed,f.plan[1],f.attempts++,5)%100),chance=40+20*d;
            if(roll>=chance)return false;
            f.trackers++;f.arrivals.Add((p,due,alarm));return true;
        }
        internal static string Notice(Battle b){
            if(!Live.TryGetValue(b,out var f)||f.arrivals.Count==0)return null;
            var a=f.arrivals[0];
            return "寻迹者 · "+ResponseLog.Cell(a.Cell)+(a.Round>b.Round?" 下回合入场":" 入口被占，等待入场");
        }
        internal static void Reinforce(Battle b,Unit u,int kind){
            if(!Live.TryGetValue(b,out var f))return;
            f.skins[u.Id]=Skin(kind,f.seed,f.plan[1],u.Id+16); Machines.Join(b,u,kind);
            var m=Machines.Of(b,u);if(m!=null)m.Reinforcement=true;
        }
        internal static void Arrive(Battle b){
            if(!Live.TryGetValue(b,out var f)||b.IsOver)return;
            foreach(var a in f.arrivals.ToArray()){
                if(b.Round<a.Round||!b.Grid.Walkable(a.Cell)||b.IsOccupied(a.Cell)||b.BodyAt(a.Cell)!=null)continue;
                f.arrivals.Remove(a);
                var u=Salvage.AddEnemy(b,a.Cell,a.Alarm);
                Reinforce(b,u,Tracker);
                var m=Machines.Of(b,u);m.Acted=b.Round;m.Arrival=true;
                if(f.plan[0]==Version){
                    int index=a.Alarm?f.alarmClue:f.patrolClue;
                    var clue=index>=0&&index<b.Grid.Count?b.Grid.At(index):b.Entry;
                    u.Mood=Mood.Hostile;
                    u.Facing=DirUtil.Toward(a.Cell,clue,u.Facing);
                    Tracking.Learn(m,clue,Cue.Dispatch);
                    m.Reacquiring=true;
                }else u.Facing=DirUtil.Toward(a.Cell,a.Alarm?b.Player.Pos:b.Entry,u.Facing);
                if(a.Alarm)b.AlarmArrivals++;
                HiveLog.Write(b,(a.Alarm?"[警报] ":"[战斗] ")+"寻迹者"+u.Id+" 入场，本回合不攻击。");
                var s=Salvage.For(b);if(s!=null)s.Last="寻迹者入场 · "+ResponseLog.Cell(a.Cell)+"，本回合不攻击";
            }
        }
        void SaveWave(Battle b,RoomMemory mem){
            var data=new List<int>{peak,attempts,trackers,arrivals.Count};
            if(plan[0]==Version)data.AddRange(new[]{patrolClue,alarmClue});
            foreach(var a in arrivals)data.AddRange(new[]{b.Grid.Index(a.Cell),Math.Max(0,a.Round-b.Round),a.Alarm?1:0});
            data.AddRange(opened.OrderBy(i=>i));
            WaveData.Remove(mem);WaveData.Add(mem,data.ToArray());
        }
        void RestoreWave(Battle b,RoomMemory mem){
            int i=plan[0]==Version?6:4;
            if(mem==null||!WaveData.TryGetValue(mem,out var a)||a.Length<i||a[3]<0||a[3]>2||a.Length<i+3*a[3])return;
            peak=a[0];attempts=a[1];trackers=a[2];
            if(plan[0]==Version){patrolClue=a[4];alarmClue=a[5];}
            for(int j=0;j<a[3];j++,i+=3)if(a[i]>=0&&a[i]<b.Grid.Count)
                arrivals.Add((b.Grid.At(a[i]),Math.Max(1,b.Round)+a[i+1],a[i+2]!=0));
            for(;i<a.Length;i++){
                int cell=a[i];if(cell<0||cell>=b.Grid.Count)continue;
                var at=b.Grid.At(cell);
                if(b.Grid.Get(at)==Terrain.HalfCover&&!b.Containers.Any(x=>x.Pos==at)&&!b.Doors.Any(x=>x.Pos==at)){
                    b.Grid.Set(at,Terrain.Floor);opened.Add(cell);
                }
            }
        }
        static void WaveCodec(RecVisitor v,RoomMemory mem){
            if(v.Reading){
                var a=v.IA("NRD0839",null);
                WaveData.Remove(mem);if(a!=null)WaveData.Add(mem,a);
            }else if(WaveData.TryGetValue(mem,out var data))v.IA("NRD0839",data);
        }
    }
}
