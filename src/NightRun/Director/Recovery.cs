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
    internal static class MachineShock {
        internal static void After(Battle battle,Unit t){
            if(t==null||t.Hp<=0||t.Down||!t.ShockStunned||t.StunTurns<=0||
               (t.StunFreeRound>0&&t.StunFreeRound==battle.Round)||Machines.Of(battle,t)==null)return;
            t.StunTurns=Math.Max(2,t.StunTurns);
            t.Intent=new Intent{Kind=IntentKind.Stunned};
        }
    }
    // HurtCore reports actual health loss after absorption. Never use a historical stun flag.
    internal static class ShortCircuit {
        internal static void Before(Battle battle,Unit t,WeaponClass cls,bool zap,out int state){
            state=(cls==WeaponClass.Shock||zap)&&t!=null&&!t.Down&&t.Body==BodyState.Up&&
                Machines.Of(battle,t)!=null?t.Hp:0;
        }
        internal static void After(Battle battle,int toHp,Unit t,int state,bool result){
            if(!result||state<=0||toHp<state||!t.Down||t.Hp!=0||t.Body==BodyState.Dead||t.Escaped)return;
            var m=Machines.Of(battle,t);
            if(m==null||m.Stripped||m.Armed)return;
            t.Body=BodyState.Unconscious;m.Shorted=true;
            Recovery.Stop(battle,t,m);
            if(ResponseLog.Active?.Room==battle)ResponseLog.Active.Status.Add(
                Frames.NameOf(battle,t)+t.Id+" 短路瘫痪 · "+ResponseLog.Cell(t.Pos)+"，相邻右键可拆解。");
        }
    }

    // A negative roll is final too. Native GunDrops still supplies remaining magazines.
    internal static class MachineRoll {
        internal static bool Allow(Battle battle,Unit t,out Machine state){
            state=Machines.Of(battle,t);
            if(state?.Cal!=true||t.Gun?.Weapon==null||t.Body!=BodyState.Up){state=null;return true;}
            if(!state.Rolled)return true;
            t.LeavesGun=state.Kept;state=null;return false;
        }
        internal static void After(Unit t,Machine state){
            if(state!=null){state.Rolled=true;state.Kept=t.LeavesGun;}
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
    internal static class MachineDrops {
        internal static void After(Battle battle,List<GunDrop> result)=>MachineCapture.Filter(battle,result);
    }
    internal static class ReturnedCases {
        internal static void After(Battle battle,List<int> result){
            if(Machines.Active(battle))result.RemoveAll(id=>Machines.Of(battle,battle.Find(id))?.Returned==true);
        }
    }
}
