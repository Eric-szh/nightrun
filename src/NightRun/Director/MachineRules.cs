using System;
using System.Linq;
using System.Collections.Generic;
using NightRun.Rules;
using HarmonyLib;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    // Immediate and deferred injury calls converge here, after damage settles.
    [HarmonyPatch(typeof(Battle),"CallOut")]
    internal static class MachineCallOut {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0)=>
            Machines.Of(__instance,__0)==null||(!MachineSelfDestruct.Armed(__instance,__0)&&!__0.Down&&__0.Body==BodyState.Up);
    }

    // The optional 'except' argument is supplied only for Warn, Shout and the
    // deferred Shout check. Other noises retain the vanilla preview distance.
    [HarmonyPatch(typeof(Battle),nameof(Battle.AnyoneCalmNear))]
    internal static class SignalCheck {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static int Radius(Battle b)=>Math.Max(0,b.Cfg.ShoutRadius)*3;
        static bool Prefix(Battle __instance,Pos __0,Unit __1,ref bool __result){
            var b=__instance;
            if(Machines.Of(b,__1)==null)return true;
            int radius=b.HoodRadius(__0,Radius(b));
            __result=radius>0&&b.Units.Any(u=>u!=__1&&!u.IsAlly&&!u.Down&&!u.Pest&&u.Mood==Mood.Unaware&&b.Hears(__0,radius,u.Pos));
            return false;
        }
    }
    [HarmonyPatch(typeof(Battle),"Sound")]
    internal static class MachineSound {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle __instance,ref int __1,int __2,Unit __4,out List<Unit> __state){
            __state=null;
            if(!Machines.Active(__instance))return;
            if((__2==NoiseKind.Warn||__2==NoiseKind.Shout)&&Machines.Of(__instance,__4)!=null)__1=SignalCheck.Radius(__instance);
            __state=__instance.Units.Where(u=>u.Mood==Mood.Unaware&&!u.Down&&Machines.Of(__instance,u)!=null).ToList();
        }
        static void Postfix(Battle __instance,Pos __0,int __1,int __2,Unit __4,int ____actingAllyId,List<Unit> __state){
            Tracking.Hear(__instance,__0,__1,__2,__4,____actingAllyId,__state);
        }
    }
    [HarmonyPatch(typeof(Battle),"BecomeHostile")]
    internal static class Awake {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0){
            var m=Machines.Of(__instance,__0);
            if(m==null||__0.Mood!=Mood.Hostile)return;
            m.Alerted=true;
            if(Calibration.Visible(__instance,__0))Tracking.Learn(m,__instance.Player.Pos,Cue.Sight);
        }
    }
    [HarmonyPatch(typeof(Battle),"AddFlee")]
    internal static class NoRetreatCards {
        static bool Prepare() => !DirectorHost.UseLegacy;
static bool Prefix(Battle __instance,Unit __0)=>Machines.Of(__instance,__0)==null;}
    [HarmonyPatch(typeof(Battle),"Flee")]
    internal static class NoRetreat {
        static bool Prepare() => !DirectorHost.UseLegacy;
static bool Prefix(Battle __instance,Unit __0)=>Machines.Of(__instance,__0)==null;}
    [HarmonyPatch(typeof(Battle),"MayRunForAlarm")]
    internal static class AlarmDuty {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,ref bool __result){
            var m=Machines.Of(__instance,__0);
            // Finish investigating the dispatch before volunteering to pull
            // an alarm. Fresh sight or another report restores normal duties.
            if(m==null||(!m.Armed&&__0.StunTurns<=0&&!m.Arrival&&!(m.Lead==Cue.Dispatch&&m.Sweep==0)))return true;
            __result=false;return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.DeckFor))]
    internal static class CalDeck {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,ref bool __1,ref DeckKind __result){
            var m=Machines.Of(__instance,__0);
            if(m==null)return true;
            __1=false;__result=m.Cal?Calibration.Deck:CloseCombat.Deck(m.Kind);return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.DeckDefOf))]
    internal static class CalDef {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,DeckKind __0,ref DeckDef __result){
            if(__0!=Calibration.Deck){
                var deck=CloseCombat.Table(__instance,__0);
                if(deck==null)return true;
                __result=deck;return false;
            }
            __result=Calibration.Decks[(int)__instance.Difficulty];return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.CanDraw))]
    internal static class MachineLegal {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,K __1,ref bool __result){
            var m=Machines.Of(__instance,__0);
            if(m==null)return true;
            if(m.Armed||m.Arrival){__result=false;return false;}
            // Avoid spending first contact on a voluntary idle card if this
            // pile still contains a legal attack. Do not burn the idle copy.
            if(m.Reacquiring&&__1==K.Hesitate&&__0.Cards?.Pile!=null){
                foreach(var id in __0.Cards.Pile){
                    var alternative=(K)id;
                    if(alternative!=K.Hesitate&&!Tracking.LootCard(alternative)&&
                       __instance.CardDefOf(__0.Cards.Deck,alternative)?.Attacks==true&&__instance.CanDraw(__0,alternative)){
                        __result=false;return false;
                    }
                }
            }
            __result=m.Cal?Calibration.Legal(__instance,__0,m,__1):CloseCombat.Legal(__instance,__0,m,__1);return false;
        }
    }
    [HarmonyPatch(typeof(ResidentBrain),nameof(ResidentBrain.Plan))]
    internal static class MachinePlan {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __0,Unit __1,HashSet<int> __2){
            if(MachineSelfDestruct.Armed(__0,__1)||CoreDefense.Paused(__0)&&!__1.IsAlly){
                __1.Intent=new Intent{Kind=__1.StunTurns>0?IntentKind.Stunned:IntentKind.Wait,From=__1.Pos,Dest=__1.Pos};
                return false;
            }
            var b=__0;var u=__1;var m=Machines.Of(b,u);
            if(m==null)return true;
            Machines.Normalize(u);
            if(m.Alerted)u.Mood=Mood.Hostile;
            if(m.Arrival&&m.Acted==b.Round){
                u.Intent=new Intent{Kind=IntentKind.Wait,From=u.Pos,Dest=u.Pos};return false;
            }
            m.Arrival=false;
            if(u.Mood!=Mood.Hostile)return true;
            m.Alerted=true;
            if(u.StunTurns>0||u.Down){u.Intent=new Intent{Kind=IntentKind.Stunned};return false;}
            bool seen=Calibration.Visible(b,u);
            if(CorePursuit.Active(b))CorePursuit.Prepare(b,u,m);
            else{
                if(seen)Tracking.Learn(m,b.Player.Pos,Cue.Sight);
                Tracking.ReplaceSearch(m,seen);
            }
            if(m.Cal)Calibration.Plan(b,u,m,__2);
            else CloseCombat.Plan(b,u,m,__2,seen);return false;
        }
        static void Postfix(Battle __0,Unit __1){
            var m=Machines.Of(__0,__1);
            if(m==null||m.Armed)return;
            // A pursuit card spent outside sight is still an approach, not first contact.
            if(CorePursuit.Active(__0)&&CorePursuit.Mobile(m)&&!Calibration.Visible(__0,__1))
                m.Reacquiring=true;
            else if(__1.Intent.Card!=K.None)m.Reacquiring=false;
        }
    }
    [HarmonyPatch(typeof(ResidentBrain),nameof(ResidentBrain.Act))]
    internal static class MachineAct {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __0,Unit __1){
            if(MachineSelfDestruct.Armed(__0,__1)||CoreDefense.Paused(__0)&&!__1.IsAlly)return false;
            var b=__0;var u=__1;var m=Machines.Of(b,u);
            if(m==null)return true;
            Machines.Normalize(u);
            if(m.Alerted)u.Mood=Mood.Hostile;
            if(u.Mood!=Mood.Hostile)return true;
            m.Alerted=true;
            if(u.Down||u.StunTurns>0||m.Arrival)return false;
            bool seen=Calibration.Visible(b,u);
            if(CorePursuit.Active(b)){
                if(m.Committed&&CorePursuit.Mobile(m))CorePursuit.Update(b,u,m);
            }else if(seen)Tracking.Learn(m,b.Player.Pos,Cue.Sight);
            if(m.Cal)Calibration.Act(b,u,m);
            else CloseCombat.Act(b,u,m);
            return false;
        }
    }
    [HarmonyPatch(typeof(Battle),"ActCard")]
    internal static class MachineCard {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0){
            if(MachineSelfDestruct.Armed(__instance,__0)||CoreDefense.Paused(__instance)&&!__0.IsAlly)return false;
            var m=Machines.Of(__instance,__0);
            if(m==null)return true;
            if(m.Cal)Calibration.Act(__instance,__0,m);
            else CloseCombat.Act(__instance,__0,m);
            return false;
        }
    }
    [HarmonyPatch(typeof(Battle),"BreakWindUp")]
    internal static class CalInterrupted {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle __instance,Unit __0){
            var m=Machines.Of(__instance,__0);
            if(m==null||!(m.Cal?Calibration.Charge(m.Locked.Card):CloseCombat.Charge(m.Locked.Card)))return;
            m.Charging=m.Committed=false;m.Action=MachineAction.None;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.TargetFor))]
    internal static class CalibrationTarget {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Unit __0,ref Unit __result){
            if(Calibration.Shooter==null||!ReferenceEquals(Calibration.Shooter,__0))return true;
            __result=Calibration.Victim;return false;
        }
    }
    [HarmonyPatch(typeof(Battle),"EnemyLine")]
    internal static class CalibrationShot {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Unit __0,ref ShotLine __result){
            if(!ReferenceEquals(Calibration.Shooter,__0)||__0==null)return;
            Calibration.Fired=true;
            if(__0.Intent.Card==K.Spray)__result.OnlyTarget=true;
        }
    }
    [HarmonyPatch(typeof(Battle),"CrossIgnoresBoxes")]
    internal static class CalibrationCross {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,Pos __1,Pos __2,ref bool __result){
            if(!__result)return;
            var m=Machines.Of(__instance,__0);
            if(m?.Cal==true)__result=__instance.CrossPartner(__0,__1,__2)?.Id==m.Partner;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.HardShotPct))]
    internal static class CalPower {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,ref int __result){
            if(__0?.Intent.Card==K.GunHeadshot&&Machines.Of(__instance,__0)?.Cal==true)__result=125;
        }
    }
    [HarmonyPatch(typeof(Battle),"EnemyM")]
    internal static class CalAim {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,WeaponSpec __1,ref int __result){
            if(Machines.Of(__instance,__0)?.Cal==true)
                __result+=__0.AttackHit-__1.HitPct-(HiveModifiers.Native(__instance)?0:__instance.EnemyHitBonus);
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.EnemyGunRaw),new Type[]{typeof(Unit),typeof(WeaponSpec),typeof(int)})]
    internal static class CalDamage {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,WeaponSpec __1,int __2,ref DamageCalc __result){
            if(Machines.Of(__instance,__0)?.Cal!=true)return;
            int basis=__instance.BaseDamage(__1,__2);
            if(basis<=0||__instance.EnemyDamagePct<=0)return;
            __result=__result.Pct((int)Math.Round(10000d*__0.AttackDamage/(basis*(HiveModifiers.Native(__instance)?100:__instance.EnemyDamagePct))));
        }
    }

    // Keep exactly one valid mark for the native turn-start resolver. Other sources
    // keep their native effects. A flash survives its source, suppression requires LOS.
    internal static class CalLoss {
        internal static void Collect(Battle b,int round,bool apply,out int suppress,out int flash){
            suppress=flash=0;CardState s=null,f=null;
            foreach(var u in b.Units){
                var c=u.Cards;if(c==null||u.IsAlly)continue;
                bool cal=Machines.Of(b,u)?.Cal==true;
                if(c.SuppressRound==round){
                    if(!u.Down&&b.CanSee(u.Pos,b.Player.Pos)){
                        if(cal)s=c;else suppress=Battle.SuppressApLoss;
                    }
                    if(cal&&apply)c.SuppressRound=0;
                }
                if(c.FlashRound==round){
                    if(cal)f=c;else flash=Battle.FlashApLoss;
                    if(cal&&apply)c.FlashRound=0;
                }
            }
            if(f!=null){flash+=Battle.FlashApLoss;if(apply)f.FlashRound=round;}
            else if(s!=null){suppress+=Battle.SuppressApLoss;if(apply)s.SuppressRound=round;}
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.PendingApLoss))]
    internal static class CalPreviewLoss {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,ref int __0,ref int __1){
            if(Machines.Active(__instance))CalLoss.Collect(__instance,__instance.Round+1,false,out __0,out __1);
        }
    }
    [HarmonyPatch(typeof(Battle),"HardGunRoundStart")]
    internal static class CalResolveLoss {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle __instance,Unit __0){
            if(Machines.Active(__instance)&&ReferenceEquals(__instance.Player,__0))
                CalLoss.Collect(__instance,__instance.Round,true,out _,out _);
        }
    }
}


