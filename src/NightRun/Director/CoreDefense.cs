using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Simulation state, also used in clone and replay. Inventory is charged only by the live view.
    internal sealed class CoreDefense {
        internal const int Activate=814, Done=-821, Paid=-822, Started=-823, Arming=-824, Preparing=-825;
        internal const string Warning="敌人将在 1 回合后抵达";
        // 2 = remainder of the activation turn, 1 = one complete player turn.
        internal int Prep;
        internal static bool Paused(Battle b)=>For(b)?.Prep>0;
        internal string Status=>Prep==2?"中枢已启动 · 下一回合可恢复状态、布置防御":
            Prep==1?"准备回合 · "+Warning:
            Elapsed<0?"站到 L09（12列9行），左键点击终端 装入指挥芯片 ×1":
            Holding?"北门防守 · 第 "+(Elapsed+1)+" / "+Waves.Length+" 轮　守完自动开门":
            "南库已开 · 搜齐三箱，从 L16 撤离";
        internal const string Module="crypto_module_cmd";
        internal readonly int[][] Waves;
        internal int GateId,Elapsed=-1,LastRound,Pending;
        internal string Last="";
        internal bool Ready=>Elapsed>=Waves.Length;
        internal bool Holding=>Elapsed>=0&&!Ready;
        static readonly ConditionalWeakTable<Battle,CoreDefense> Live=new ConditionalWeakTable<Battle,CoreDefense>();
        internal static CoreDefense For(Battle b)=>b!=null&&Live.TryGetValue(b,out var s)?s:null;
        static void Announce(Battle b,string message){
            var batch=ResponseLog.Active;
            if(batch?.Room!=b)return;
            batch.Status.Add(message);
        }
        internal static void Copy(Battle b,Battle c){
            if(c!=null&&For(b) is CoreDefense s&&For(c)==null)Live.Add(c,(CoreDefense)s.MemberwiseClone());
        }
        CoreDefense(Battle b,RoomMemory mem){
            GateId=b.Doors.Single(d=>d.Pos==NorthPlan.Gate).Id;
            Waves=HiveModifiers.Waves(b);
            LastRound=b.Round;
            if(mem!=null){
                var f=mem.SearchedContainers;
                if(f.Contains(Started)){
                    Elapsed=0;
                    Prep=f.Contains(Arming)?2:f.Contains(Preparing)?1:0;
                    if(Prep>0)Last=Prep==2?Warning:"结束本回合后第一波抵达";
                    for(int i=0;i<=Waves.Length;i++)if(f.Contains(-840-i))Elapsed=i;
                    for(int i=0;i<6;i++)for(int j=1;j<=7;j++)if(f.Contains(-860-8*i-j))Pending+=j<<(i*4);
                }
                if(f.Contains(Done)||f.Contains(Paid))Elapsed=Waves.Length;
                if(Ready){Prep=Pending=0;Gate(b).Open=true;Gate(b).Locked=false;}
            }
        }
        internal Door Gate(Battle b)=>b.Doors[GateId];
        internal static void Attach(Battle b,RoomMemory mem){
            if(!Live.TryGetValue(b,out _))Live.Add(b,new CoreDefense(b,mem));
        }
        internal bool Search(Battle b,Unit actor,int id,bool dry,ref string why,ref bool result){
            if(id!=Activate){
                if(id>=0&&id<b.Containers.Count&&b.Containers[id].Marked&&
                    (!Ready||!Gate(b).Open||actor.Pos.Y<13||actor.Pos.X<8||actor.Pos.X>14)){
                    result=false;why="locked";return false;
                }
                return true;
            }
            result=false;why="target";
            if(actor!=b.Player||actor.Down||b.IsOver||Elapsed>=0)return false;
            if(actor.Pos!=NorthPlan.Center){why="reach";return false;}
            if(actor.AP<b.Cfg.CostOther){why="ap";return false;}
            result=true;why=null;
            if(!dry){
                actor.AP-=b.Cfg.CostOther;Elapsed=0;LastRound=b.Round;
                Prep=2;Last=Warning;
                Announce(b,"中枢已启动，下一回合准备。"+Warning+"。");
                foreach(var u in b.Units)if(!u.IsAlly&&u.Hp>0&&!u.Down&&!u.Surrendered&&!u.Escaped&&u.Def==EnemyDefs.Thief){
                    u.Mood=Mood.Hostile;u.Post=NorthPlan.Center;
                    if(u.StunTurns<=0)u.Intent=new Intent{Kind=IntentKind.Wait,From=u.Pos,Dest=u.Pos};
                }
            }
            return false;
        }
        internal void Tick(Battle b){
            if(!Holding||b.IsOver||b.Round<=LastRound)return;
            LastRound=b.Round;
            if(Prep>0){
                if(--Prep>0){Last="结束本回合后第一波抵达";Announce(b,Status);return;}
                // AlertStartOfTurn runs before the native planning pass.
                // Spawn here so the opening group gets exactly one normal plan.
                Wave(b);Announce(b,"防守开始 · "+Last);return;
            }
            Elapsed++;
            if(Ready){
                Pending=0;
                var gate=Gate(b);gate.Locked=false;gate.Open=true;
                Last="防守完成 · L13 南库门已自动开启";
                Announce(b,Last);
                ModReflect.Call(b,"Emit",EventType.DoorOpened,0,gate.Id,0,gate.Pos,gate.Pos);
                return;
            }
            Wave(b);
            // The first wave and the final gate already use Announce -> BattleView.LogLine.
            HiveLog.Write(b,"[战斗] "+Last);
        }
        void Wave(Battle b){
            foreach(int j in Waves[Elapsed])Pending+=1<<(4*j);
            int front=0,side=0;string guards="";
            for(int i=0;i<6;i++){
                if((Pending&(15<<(4*i)))==0)continue;
                var p=NorthPlan.Posts[i];
                if(!b.Grid.Walkable(p)||b.IsOccupied(p)||b.BodyAt(p)!=null)continue;
                // Reconstruct the oldest pending wave for this gate from the original schedule.
                int left=(Pending>>(4*i))&15;
                int round=Elapsed;
                while(round>0){
                    if(Array.IndexOf(Waves[round],i)>=0 && --left==0)break;
                    round--;
                }
                var u=Salvage.AddEnemy(b,p,true);
                Frames.Defense(b,u,round+1,i);
                if(Frames.Model(b,u)==Frames.Breaker)guards+=" · 破障者 "+ResponseLog.Cell(p);
                u.Post=NorthPlan.Center;
                u.Facing=DirUtil.Toward(p,NorthPlan.Center,u.Facing);
                Pending-=1<<(4*i);
                if(i<4)front++;else side++;
            }
            Last=(front+side==0?"本回合无新增敌人":"北门增援 "+front+" 人　两翼 "+side+" 人")+guards+(Pending!=0?" · 入口占用，顺延":"");
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.Remember))]
    internal static class RememberCore {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,RoomMemory __result){
            var s=CoreDefense.For(__instance);if(s==null||s.Elapsed<0)return;
            var f=__result.SearchedContainers;
            // Remember unions the previous room's searched set. Replace the
            // transient markers, otherwise a second visit can replay preparation
            // or reinstate an already dispatched wave. Never clear native IDs.
            f.Remove(CoreDefense.Arming);f.Remove(CoreDefense.Preparing);
            for(int i=0;i<=s.Waves.Length;i++)f.Remove(-840-i);
            for(int i=0;i<6;i++)for(int j=1;j<=7;j++)f.Remove(-860-8*i-j);
            f.Add(CoreDefense.Started);f.Add(-840-s.Elapsed);
            if(s.Prep>0)f.Add(s.Prep==2?CoreDefense.Arming:CoreDefense.Preparing);
            if(s.Ready)f.Add(CoreDefense.Done);
            if(s.Gate(__instance).Open)f.Add(CoreDefense.Paid);
            for(int i=0;i<6;i++){int count=(s.Pending>>(i*4))&15;if(count>0)f.Add(-860-8*i-count);}
        }
    }
    [HarmonyPatch(typeof(Battle),"DoLeave")]
    internal static class CoreLeave {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,ref bool __result,ref string __2){
            var s=CoreDefense.For(__instance);
            // The real route and its replays use NightRun's DoLeave. Walking
            // back to Entry does not award the room or complete the objective.
            if(s==null||!Practice.Is(__instance)||s.Ready&&s.Gate(__instance).Open&&__instance.ObjectiveDone&&__instance.Player.Pos==__instance.Exit)return true;
            __result=false;__2="target";return false;
        }
    }
    [HarmonyPatch(typeof(Battle),"DoOpenDoor")]
    internal static class CoreGate {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,int __1,ref bool __result,ref string __3){
            var s=CoreDefense.For(__instance);
            if(s==null||s.GateId!=__1)return true;
            __result=false;__3=s.Ready?"target":"locked";return false;
        }
    }
    [HarmonyPatch(typeof(Battle),"DoUnlock")]
    internal static class CoreLock {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,BattleAction __1,ref string __3,ref bool __result){
            if(CoreDefense.For(__instance)?.GateId!=__1.TargetId)return true;
            __result=false;__3="locked";return false;
        }
    }
}
