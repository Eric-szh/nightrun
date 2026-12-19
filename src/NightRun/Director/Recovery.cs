using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Model identity belongs to the room and unit. Equipment is never a model discriminator.
    internal static class Recovery {
        internal static int Size(int model)=>model==Frames.Breaker?2:model==Frames.Tracker||model==Frames.Calibrator?1:0;
        internal static bool Short(Battle b,Unit t){
            var m=Machines.Of(b,t);
            return m!=null&&m.Shorted&&!m.Stripped&&t.Down&&t.Hp==0&&!t.Escaped&&t.Body==BodyState.Unconscious;
        }
        internal static bool Candidate(Battle b,Unit t){
            if(b==null||b.IsOver||b.Player==null||b.Player.Down||!ClawLooks.Eligible(t)||t.Escaped||
               !ReferenceEquals(b.Find(t.Id),t)||Machines.Of(b,t)?.Stripped==true)return false;
            var m=Machines.Of(b,t);
            // Pre-frame trial recordings have only the original unarmed claw.
            if(m?.Armed==true)return false;
            if(m==null && (!HiveSite.Is(b)||t.Gun?.Weapon?.IsGun==true||Frames.Model(b,t)!=Frames.Claw))return false;
            if(t.Down){if(!Short(b,t))return false;}
            else if(t.Body!=BodyState.Up||t.Hp<=0||!ReferenceEquals(b.UnitAt(t.Pos),t))return false;
            return b.CanSee(b.Player.Pos,t.Pos);
        }
        internal static bool Ready(Battle b,Unit t){
            if(!Candidate(b,t)||!StripTrial.InReach(b.Player.Pos,t.Pos))return false;
            var m=Machines.Of(b,t);
            return t.Down ? m.RetryRound!=b.Round : StripTrial.Controlled(t)&&m?.Restun!=true;
        }
        internal static Unit At(Battle b,Pos p){
            var unit=b.UnitAt(p);
            if(unit!=null&&Candidate(b,unit)&&StripTrial.Controlled(unit))return unit;
            foreach(var u in b.Units)if(u.Pos==p&&Short(b,u))return u;
            return unit;
        }
        internal static void Fail(Battle b,Unit t){
            var m=Machines.Of(b,t);
            if(m==null)return;
            MachineSelfDestruct.Arm(b,t,m);
        }
        internal static void Stop(Battle b,Unit t,Machine m){
            if(t.Id==b.AlarmRunnerId)b.AlarmRunnerId=-1;
            t.Intent=default;t.ShoutOwed=false;t.StunTurns=0;t.ShockStunned=false;
            t.Bleeding=false;t.BleedLeft=t.BleedOutLeft=0;
            if(t.Cards!=null)t.Cards.WindUp=0;
            m.Charging=m.Committed=m.Restun=false;m.Action=MachineAction.None;m.Locked=default;
        }
    }
    // Extend only an actually applied stun. Damage, resistance and protection stay native.
    [HarmonyPatch(typeof(Battle),"ApplyShock")]
    internal static class MachineShock {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0){
            if(__0==null||__0.Hp<=0||__0.Down||!__0.ShockStunned||__0.StunTurns<=0||
               (__0.StunFreeRound>0&&__0.StunFreeRound==__instance.Round)||Machines.Of(__instance,__0)==null)return;
            __0.StunTurns=Math.Max(2,__0.StunTurns);
            __0.Intent=new Intent{Kind=IntentKind.Stunned};
        }
    }
    // HurtCore reports actual health loss after absorption. Never use a historical stun flag.
    [HarmonyPatch(typeof(Battle),"HurtCore")]
    internal static class ShortCircuit {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle __instance,Unit __1,WeaponClass __3,bool __7,out int __state){
            __state=(__3==WeaponClass.Shock||__7)&&__1!=null&&!__1.Down&&__1.Body==BodyState.Up&&
                Machines.Of(__instance,__1)!=null?__1.Hp:0;
        }
        static void Postfix(Battle __instance,int __0,Unit __1,int __state,bool __result){
            if(!__result||__state<=0||__0<__state||!__1.Down||__1.Hp!=0||__1.Body==BodyState.Dead||__1.Escaped)return;
            var m=Machines.Of(__instance,__1);
            if(m==null||m.Stripped||m.Armed)return;
            __1.Body=BodyState.Unconscious;m.Shorted=true;
            Recovery.Stop(__instance,__1,m);
            if(ResponseLog.Active?.Room==__instance)ResponseLog.Active.Status.Add(
                Frames.NameOf(__instance,__1)+__1.Id+" 短路瘫痪 · "+ResponseLog.Cell(__1.Pos)+"，相邻右键可拆解。");
        }
    }

    // A negative roll is final too. Native GunDrops still supplies remaining magazines.
    [HarmonyPatch(typeof(Battle),"RollGunLeft")]
    internal static class MachineRoll {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,out Machine __state){
            __state=Machines.Of(__instance,__0);
            if(__state?.Cal!=true||__0.Gun?.Weapon==null||__0.Body!=BodyState.Up){__state=null;return true;}
            if(!__state.Rolled)return true;
            __0.LeavesGun=__state.Kept;__state=null;return false;
        }
        static void Postfix(Unit __0,Machine __state){
            if(__state!=null){__state.Rolled=true;__state.Kept=__0.LeavesGun;}
        }
    }
    [HarmonyPatch("NightRun.RunSession","OpenCapture",MethodType.Normal)]
    internal static class MachineCapture {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Capture == null);

        [ThreadStatic] internal static Battle Active;
        static bool Prefix(Battle __0,out Battle __state){
            __state=Active;
            Active=null;
            if(!Machines.Active(__0))return true;
            if(HiveStrip.Playback!=0||Practice.Is(__0))return false;
            Active=__0;
            return true;
        }
        static void Finalizer(Battle __state){Active=__state;}
        internal static void Filter(Battle b,List<GunDrop> drops){
            if(!Machines.Active(b))return;
            bool commit=ReferenceEquals(Active,b)&&HiveStrip.Playback==0&&!Practice.Is(b);
            for(int i=drops.Count-1;i>=0;i--){
                var d=drops[i];var m=Machines.Of(b,b.Find(d.UnitId));
                if(m?.Cal!=true)continue;
                if(!m.Rolled||m.Offered||m.Returned){drops.RemoveAt(i);continue;}
                if(commit)m.Offered=true;
            }
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.GunDrops))]
    internal static class MachineDrops {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,List<GunDrop> __result)=>MachineCapture.Filter(__instance,__result);
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.CasingCarriers))]
    internal static class ReturnedCases {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,List<int> __result){
            if(Machines.Active(__instance))__result.RemoveAll(id=>Machines.Of(__instance,__instance.Find(id))?.Returned==true);
        }
    }
}
