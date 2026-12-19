using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // The deadline belongs to the battle, independent of stun, the AI schedule, and the UI.
    internal static class MachineSelfDestruct {
        internal static bool Armed(Battle b,Unit u)=>Machines.Of(b,u)?.Armed==true;
        internal static int Radius(Machine m)=>m.BreakerRadius==7||m.BreakerRadius==5
            ?m.BreakerRadius:Recovery.Size(m.Kind)+1;
        internal static int Power(int kind)=>kind==Frames.Breaker?200:kind==Frames.Claw?25:35;
        internal static int Damage(Machine m,int ring){
            int radius=Radius(m);
            if(ring<0||ring>radius)return 0;
            int inner=radius>=5?3:1, middle=radius==7?5:radius==5?4:2;
            int percent=ring<=inner?100:ring<=middle?70:40;
            return (Power(m.Kind)*percent+50)/100;
        }
        internal static void Arm(Battle b,Unit u,Machine m){
            if(b.IsOver||m.BlastRound!=0||m.Stripped||u.Escaped||!ReferenceEquals(b.Find(u.Id),u))return;
            m.BlastRound=b.Round+1;
            if(m.Kind==Frames.Breaker)m.BreakerRadius=5;
            m.BlastOrigin=u.Pos;
            m.Panel=null;
            m.RetryRound=-1;
            m.Partner=-1;
            Recovery.Stop(b,u,m);
            u.ZapDazed=false;
            if(!u.Down)u.Intent=new Intent{Kind=IntentKind.Wait,From=u.Pos,Dest=u.Pos};
            // A move undo must never rewind through an external inventory change.
            ModReflect.Set(b,"_undo",null);
        }
        internal static IEnumerable<Machine> Pending(Battle b){
            if(!Machines.Active(b))yield break;
            foreach(var u in b.Units){
                var m=Machines.Of(b,u);
                if(m?.Armed==true)yield return m;
            }
        }
        internal static List<Pos> Cells(Battle b,Machine m)=>
            b.ThrownBlastCells(m.BlastOrigin,Radius(m));

        // Use the same armour/guard and HP paths as enemy grenade hits. The machine's
        // fixed power already includes its tier, so don't apply EnemyDamagePct again.
        static class Impact {
            internal static readonly MethodInfo Incoming=AccessTools.Method(typeof(Battle),"Incoming",
                new[]{typeof(Unit),typeof(DamageCalc),typeof(ArmorStrike),typeof(int).MakeByRefType(),
                      typeof(int).MakeByRefType(),typeof(Unit)});
        }
        static void Strike(Battle b,Unit target,int damage){
            var strike=ArmorDefs.GrenadeStrike(false,b.Cfg);
            object[] args={target,DamageCalc.Of(damage),strike,0,0,null};
            int net=(int)Impact.Incoming.Invoke(b,args);
            if(target.IsAlly)b.Stats.EnemyHits++;
            ModReflect.Call(b,"Hurt",target,net,WeaponClass.Gun,false,(int)args[3],false,(int)args[4],false,false,strike);
        }
        static void Detonate(Battle b,Machine m){
            var source=b.Find(m.Id);
            var at=m.BlastOrigin;
            var area=Cells(b,m);
            var victims=b.Units.Where(u=>u!=source&&!u.Down&&!u.Escaped&&u.Hp>0&&area.Contains(u.Pos)).ToArray();
            m.BlastRound=-1;
            m.Shorted=false;
            HiveLog.Write(b,"[战斗] "+Frames.Label(m.Kind)+m.Id+" 自毁。");
            ModReflect.Call(b,"EmitBlast",m.Id,0,victims.Length,at,at,default(AmmoKind));
            if(source!=null){
                if(!source.Down){
                    source.LastHitByPlayer=false;
                    source.Hp=0;
                    ModReflect.Call(b,"AfterHpLoss",source);
                }
                source.Body=BodyState.Dead;
                Recovery.Stop(b,source,m);
            }
            foreach(var victim in victims){
                if(!victim.Down)Strike(b,victim,Damage(m,Battle.GrenadeRing(at,victim.Pos)));
            }
        }
        internal static void Resolve(Battle b){
            if(!Machines.Active(b)||b.IsOver)return;
            // Snapshot first. A blast may down another armed unit but never change its deadline.
            foreach(var m in Pending(b).Where(x=>x.BlastRound<=b.Round).OrderBy(x=>x.Id).ToArray())
                if(m.Armed)Detonate(b,m);
        }
    }

    [HarmonyPatch(typeof(Battle),"Settle")]
    internal static class MachineEndPhase {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance){
            if(!Machines.Active(__instance)||__instance.IsOver)return true;
            MachineSelfDestruct.Resolve(__instance);
            return !__instance.IsOver;
        }
    }

    [HarmonyPatch]
    internal static class MachineControlLock {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static IEnumerable<MethodBase> TargetMethods(){
            yield return AccessTools.Method(typeof(Battle),"FlashStun");
            yield return AccessTools.Method(typeof(Battle),"ApplyShock");
        }
        static bool Prefix(Battle __instance,Unit __0)=>!MachineSelfDestruct.Armed(__instance,__0);
    }

    [HarmonyPatch(typeof(Battle),"KnockBack")]
    internal static class MachineAnchor {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __1)=>!MachineSelfDestruct.Armed(__instance,__1);
    }
    [HarmonyPatch(typeof(Battle),"DoPry")]
    internal static class MachineNoPry {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,int __1,ref string __3,ref bool __result){
            if(!Machines.Active(__instance)||!MachineSelfDestruct.Armed(__instance,__instance.Find(__1)))return true;
            __3="target";__result=false;return false;
        }
    }

    // Skip *only* actor selection checks. Do not actually mark an armed unit down:
    // it still occupies its cell, can be hit, and has not yet paid out a kill.
    [HarmonyPatch]
    internal static class MachineSkipTurn {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static IEnumerable<MethodBase> TargetMethods(){
            foreach(string name in new[]{"StartRound","EndTurn","RushNewHostiles","CrossPartner"}){
                var method=AccessTools.Method(typeof(Battle),name);
                if(method!=null&&!method.IsStatic)yield return method;
            }
        }
        static bool Inactive(Unit unit,Battle b)=>unit.Down||MachineSelfDestruct.Armed(b,unit);
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
            var down=AccessTools.Field(typeof(Unit),nameof(Unit.Down));
            foreach(var op in instructions){
                if(!op.LoadsField(down)){yield return op;continue;}
                yield return CodeInstruction.LoadArgument(0).MoveLabelsFrom(op);
                yield return CodeInstruction.Call(typeof(MachineSkipTurn),nameof(Inactive));
            }
        }
    }
}
