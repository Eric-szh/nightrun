using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed partial class Salvage
    {
        static readonly ConditionalWeakTable<Battle,Salvage> Live=new ConditionalWeakTable<Battle,Salvage>();
        internal static Salvage For(Battle b)=>b!=null && Live.TryGetValue(b,out var s)?s:null;
        internal readonly Station Map;
        internal readonly Pos Job;
        internal readonly int DoorId;
        
        readonly uint salt;
        internal bool Found, Helped, Sent;
        internal int Due,Missing,Chassis=-1;
        internal string Last="";
        // Action parameters are encoded by NightRun's own Search recorder.
        internal const int Survey=810, Rescue=811, Repair=812;
        Salvage(Station m,ulong seed,int door,RoomMemory memory) {
            Map=m; DoorId=door;
            salt=unchecked(((uint)seed^(uint)(seed>>32))*2654435761u+1013904223u);
            // RunSession rolls a new combat seed on each entry. Keep the
            // original rescue location and outstanding arrivals for this node.
            if(memory!=null){
                Sent=true; // legacy room, do not roll another patrol
                if(Returns.TryGetValue(memory,out var state)&&state[0]==Station.Index(m)){
                    salt=unchecked((uint)state[1]);Sent=state[2]!=0;Missing=state[3];Due=state[4];Chassis=state[5];
                }
            }
            Job=m.Pool[salt%5];
        }
        internal static void Attach(Battle b,Station m,ulong seed,RoomMemory memory,int door) {
            var s=new Salvage(m,seed,door,memory);
            // The dock's western patrol uses the native thief deck and path, with the old damaged-body trait.
            if(m==Station.All[1]){
                // Do not apply the dock's original penalty to a different unit
                // that has since moved onto the western patrol's starting cell.
                bool restored=memory!=null&&Returns.TryGetValue(memory,out _);
                var west=b.Units.FirstOrDefault(u=>!u.IsAlly&&u.Def==EnemyDefs.Thief&&
                    (restored?u.Id==s.Chassis:u.Pos==new Pos(5,6)));
                if(west!=null){
                    s.Chassis=west.Id;west.FeelsPain=false;
                    west.MaxHp=Math.Max(1,(west.MaxHp*85+50)/100);
                    west.Hp=Math.Min(west.MaxHp,west.Hp);
                }
            }
            Live.Add(b,s);
            s.EnterVault(b,memory);
        }
        static int Distance(Pos a,Pos b)=>Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
        static int[] Walk(Battle b)=>b.Grid.Flood(b.Player.Pos,p=>b.AlarmBlocks(p),9999,null);
        internal void Discover(Battle b,int radius)=>CheckSight(b,radius,b.Player.Pos);
        internal void CheckSight(Battle b,int radius,Pos origin){
            if(!Found&&!Helped&&b.CanSee(origin,Job)){
                Found=true;Last="发现求救者 · "+Map.Job+"，靠近后包扎获得"+Map.Dept+"卡";
                HiveLog.Write(b,"[战斗] 发现受伤的拾荒者。");
            }
        }
        internal void Round(Battle b) {
            if(b.IsOver)return;
            Frames.Observe(b);
            Frames.Arrive(b);
            if(Missing>0)Missing-=Spawn(b,Missing,true);
            if(Sent||b.AlarmRungHere||b.SiteAlerted||b.Cleared||b.Difficulty==RunDifficulty.Normal)return;
            bool quick=HiveModifiers.Has(b,HiveRates.Quick);
            if(Due==0 && b.AlertLevel*5>=b.Cfg.AlertBarMax*(quick?2:3)){
                Frames.MarkDispatch(b,false);
                Due=b.Round+(quick?1+(int)((salt>>12)%2):2+(int)((salt>>12)%3));
                Last="警觉升高 · 附近出现脚步声";
            }
            if(Due==0||b.Round<Due)return;
            int count=b.Difficulty==RunDifficulty.Master?2:1;
            int made=Spawn(b,count,false);
            if(made>0){Sent=true;Last="巡逻入场 · "+made+" 人";}
        }
    }

    [HarmonyPatch(typeof(Battle),nameof(Battle.Clone))]
    internal static class CopySalvage {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Battle __result)=>Copy(__instance,__result);
        static void Copy(Battle b,Battle copy){Salvage.Copy(b,copy);CoreDefense.Copy(b,copy);}
    }
    internal sealed partial class Salvage {
        internal static void Copy(Battle b,Battle result){
            var s=For(b);
            if(s==null || result==null || For(result)!=null)return;
            var copy=(Salvage)s.MemberwiseClone();
            copy.discoveryShown=true;
            copy.SetRescueNotice(null);
            copy.Patient=s.Patient?.Clone();
            Live.Add(result,copy);
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.Apply))]
    internal static class SeeSalvage {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,bool __result) {
            if(__result&&!__instance.IsOver)Salvage.For(__instance)?.Discover(__instance,2);
        }
    }
    [HarmonyPatch(typeof(Battle),"DoSearch")]
    internal static class SearchSalvage {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,int __1,bool __2,ref string __3,ref bool __result){
            if(__1>=HiveStrip.Base && __1<HiveStrip.Base+100000 && HiveSite.Is(__instance)){
                __result=HiveStrip.Search(__instance,__0,__1-HiveStrip.Base,__2,out __3);
                return false;
            }
            if(__1==StripTrial.FinishId && Practice.Is(__instance)){
                __result=Practice.Current.Strip.Commit(Practice.Current,__0,__2,out __3);
                return false;
            }
            var core=CoreDefense.For(__instance);
            if(core!=null)return core.Search(__instance,__0,__1,__2,ref __3,ref __result);
            var s=Salvage.For(__instance);if(s==null)return true;
            if(s.HasVault && __1==s.DoorId && (!s.Gate(__instance).Open || !s.Map.Inside(__0.Pos))){
                __3="locked"; __result=false; return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(Battle),"AlertStartOfTurn")]
    internal static class TickSalvage {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance){Salvage.For(__instance)?.Round(__instance);CoreDefense.For(__instance)?.Tick(__instance);}
    }
}
