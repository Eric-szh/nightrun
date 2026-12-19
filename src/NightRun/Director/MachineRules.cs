using System;
using System.Linq;
using System.Collections.Generic;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    // Immediate and deferred injury calls converge here, after damage settles.
    internal static class MachineCallOut {
        internal static bool Allow(Battle battle,Unit t)=>
            Machines.Of(battle,t)==null||(!MachineSelfDestruct.Armed(battle,t)&&!t.Down&&t.Body==BodyState.Up);
    }

    // The optional 'except' argument is supplied only for Warn, Shout and the
    // deferred Shout check. Other noises retain the vanilla preview distance.
    internal static class SignalCheck {
        internal static int Radius(Battle b)=>Math.Max(0,b.Cfg.ShoutRadius)*3;
        internal static bool Allow(Battle battle,Pos source,Unit except,ref bool result){
            var b=battle;
            if(Machines.Of(b,except)==null)return true;
            int radius=b.HoodRadius(source,Radius(b));
            result=radius>0&&b.Units.Any(u=>u!=except&&!u.IsAlly&&!u.Down&&!u.Pest&&u.Mood==Mood.Unaware&&b.Hears(source,radius,u.Pos));
            return false;
        }
    }
    internal static class MachineSound {
        internal static void Before(Battle battle,ref int radius,int kind,Unit except,out List<Unit> state){
            state=null;
            if(!Machines.Active(battle))return;
            if((kind==NoiseKind.Warn||kind==NoiseKind.Shout)&&Machines.Of(battle,except)!=null)radius=SignalCheck.Radius(battle);
            state=battle.Units.Where(u=>u.Mood==Mood.Unaware&&!u.Down&&Machines.Of(battle,u)!=null).ToList();
        }
        internal static void After(Battle battle,Pos source,int radius,int kind,Unit except,int actingAllyId,List<Unit> state){
            Tracking.Hear(battle,source,radius,kind,except,actingAllyId,state);
        }
    }
    internal static class Awake {
        internal static void After(Battle battle,Unit u){
            var m=Machines.Of(battle,u);
            if(m==null||u.Mood!=Mood.Hostile)return;
            m.Alerted=true;
            if(Calibration.Visible(battle,u))Tracking.Learn(m,battle.Player.Pos,Cue.Sight);
        }
    }
    internal static class NoRetreatCards {
internal static bool Allow(Battle battle,Unit u)=>Machines.Of(battle,u)==null;}
    internal static class NoRetreat {
internal static bool Allow(Battle battle,Unit u)=>Machines.Of(battle,u)==null;}
    internal static class AlarmDuty {
        internal static bool Allow(Battle battle,Unit u,ref bool result){
            var m=Machines.Of(battle,u);
            // Finish investigating the dispatch before volunteering to pull
            // an alarm. Fresh sight or another report restores normal duties.
            if(m==null||(!m.Armed&&u.StunTurns<=0&&!m.Arrival&&!(m.Lead==Cue.Dispatch&&m.Sweep==0)))return true;
            result=false;return false;
        }
    }
    internal static class CalDeck {
        internal static bool Allow(Battle battle,Unit u,ref bool butt,ref DeckKind result){
            var m=Machines.Of(battle,u);
            if(m==null)return true;
            butt=false;result=m.Cal?Calibration.Deck:CloseCombat.Deck(m.Kind);return false;
        }
    }
    internal static class CalDef {
        internal static bool Allow(Battle battle,DeckKind k,ref DeckDef result){
            if(k!=Calibration.Deck){
                var deck=CloseCombat.Table(battle,k);
                if(deck==null)return true;
                result=deck;return false;
            }
            result=Calibration.Decks[(int)battle.Difficulty];return false;
        }
    }
    internal static class MachineLegal {
        internal static bool Allow(Battle battle,Unit u,K k,ref bool result){
            var m=Machines.Of(battle,u);
            if(m==null)return true;
            if(m.Armed||m.Arrival){result=false;return false;}
            // Avoid spending first contact on a voluntary idle card if this
            // pile still contains a legal attack. Do not burn the idle copy.
            if(m.Reacquiring&&k==K.Hesitate&&u.Cards?.Pile!=null){
                foreach(var id in u.Cards.Pile){
                    var alternative=(K)id;
                    if(alternative!=K.Hesitate&&!Tracking.LootCard(alternative)&&
                       battle.CardDefOf(u.Cards.Deck,alternative)?.Attacks==true&&battle.CanDraw(u,alternative)){
                        result=false;return false;
                    }
                }
            }
            result=m.Cal?Calibration.Legal(battle,u,m,k):CloseCombat.Legal(battle,u,m,k);return false;
        }
    }
    internal static class MachinePlan {
        internal static bool Allow(Battle battle,Unit sourceU,HashSet<int> claimed){
            if(MachineSelfDestruct.Armed(battle,sourceU)||CoreDefense.Paused(battle)&&!sourceU.IsAlly){
                sourceU.Intent=new Intent{Kind=sourceU.StunTurns>0?IntentKind.Stunned:IntentKind.Wait,From=sourceU.Pos,Dest=sourceU.Pos};
                return false;
            }
            var b=battle;var u=sourceU;var m=Machines.Of(b,u);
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
            if(m.Cal)Calibration.Plan(b,u,m,claimed);
            else CloseCombat.Plan(b,u,m,claimed,seen);return false;
        }
        internal static void After(Battle battle,Unit u){
            var m=Machines.Of(battle,u);
            if(m==null||m.Armed)return;
            // A pursuit card spent outside sight is still an approach, not first contact.
            if(CorePursuit.Active(battle)&&CorePursuit.Mobile(m)&&!Calibration.Visible(battle,u))
                m.Reacquiring=true;
            else if(u.Intent.Card!=K.None)m.Reacquiring=false;
        }
    }
    internal static class MachineAct {
        internal static bool Allow(Battle battle,Unit sourceU){
            if(MachineSelfDestruct.Armed(battle,sourceU)||CoreDefense.Paused(battle)&&!sourceU.IsAlly)return false;
            var b=battle;var u=sourceU;var m=Machines.Of(b,u);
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
    internal static class MachineCard {
        internal static bool Allow(Battle battle,Unit u){
            if(MachineSelfDestruct.Armed(battle,u)||CoreDefense.Paused(battle)&&!u.IsAlly)return false;
            var m=Machines.Of(battle,u);
            if(m==null)return true;
            if(m.Cal)Calibration.Act(battle,u,m);
            else CloseCombat.Act(battle,u,m);
            return false;
        }
    }
    internal static class CalInterrupted {
        internal static void Before(Battle battle,Unit u){
            var m=Machines.Of(battle,u);
            if(m==null||!(m.Cal?Calibration.Charge(m.Locked.Card):CloseCombat.Charge(m.Locked.Card)))return;
            m.Charging=m.Committed=false;m.Action=MachineAction.None;
        }
    }
    internal static class CalibrationTarget {
        internal static bool Allow(Unit enemy,ref Unit result){
            if(Calibration.Shooter==null||!ReferenceEquals(Calibration.Shooter,enemy))return true;
            result=Calibration.Victim;return false;
        }
    }
    internal static class CalibrationShot {
        internal static void After(Unit u,ref ShotLine result){
            if(!ReferenceEquals(Calibration.Shooter,u)||u==null)return;
            Calibration.Fired=true;
            if(u.Intent.Card==K.Spray)result.OnlyTarget=true;
        }
    }
    internal static class CalibrationCross {
        internal static void After(Battle battle,Unit shooter,Pos stand,Pos at,ref bool result){
            if(!result)return;
            var m=Machines.Of(battle,shooter);
            if(m?.Cal==true)result=battle.CrossPartner(shooter,stand,at)?.Id==m.Partner;
        }
    }
    internal static class CalPower {
        internal static void After(Battle battle,Unit u,ref int result){
            if(u?.Intent.Card==K.GunHeadshot&&Machines.Of(battle,u)?.Cal==true)result=125;
        }
    }
    internal static class CalAim {
        internal static void After(Battle battle,Unit u,WeaponSpec w,ref int result){
            if(Machines.Of(battle,u)?.Cal==true)
                result+=u.AttackHit-w.HitPct-(HiveModifiers.Native(battle)?0:battle.EnemyHitBonus);
        }
    }
    internal static class CalDamage {
        internal static void After(Battle battle,Unit shooter,WeaponSpec w,int distance,ref DamageCalc result){
            if(Machines.Of(battle,shooter)?.Cal!=true)return;
            int basis=battle.BaseDamage(w,distance);
            if(basis<=0||battle.EnemyDamagePct<=0)return;
            result=result.Pct((int)Math.Round(10000d*shooter.AttackDamage/(basis*(HiveModifiers.Native(battle)?100:battle.EnemyDamagePct))));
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
    internal static class CalPreviewLoss {
        internal static void After(Battle battle,ref int suppress,ref int flash){
            if(Machines.Active(battle))CalLoss.Collect(battle,battle.Round+1,false,out suppress,out flash);
        }
    }
    internal static class CalResolveLoss {
        internal static void Before(Battle battle,Unit p){
            if(Machines.Active(battle)&&ReferenceEquals(battle.Player,p))
                CalLoss.Collect(battle,battle.Round,true,out _,out _);
        }
    }
}
