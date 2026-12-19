using System;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    internal static class CombatTip {
        internal static string Text(Battle b,Unit u,Machine m){
            var it=m.Locked;var k=it.Card;
            int n=CloseCombat.Budget(b,u,m);
            string detail;
            switch(k){
                case K.RatCharge:detail="直线威胁 "+n+" 格，遇阻即停，冲空不补打";break;
                case K.MeatRam:
                    var p=it.PlanAt;
                    detail="最多 "+n+" 格，攻击 "+ResponseLog.Cell(p)+"，预计推至 "+
                        ResponseLog.Cell(new Pos(p.X+Math.Sign(p.X-it.Dest.X),p.Y+Math.Sign(p.Y-it.Dest.Y)));break;
                case K.Haymaker:detail="落脚 "+ResponseLog.Cell(it.Dest)+"，前排重砸，受阻取消";break;
                case K.MeatCrush:detail="以 "+ResponseLog.Cell(it.PlanAt)+" 为中心震击十字，波及友机";break;
                case K.Sweep:detail="正面横排，波及友机";break;
                case K.Stab:detail="周围八格，离开范围可避开";break;
                case K.ShotgunBreach:detail="拆除 "+ResponseLog.Cell(it.PlanAt)+" 的半掩体，剩 "+(1+(int)b.Difficulty-m.Breaches)+" 次";break;
                case CloseCombat.Repair:detail="回复 15% 生命，受伤中断";break;
                case K.Hesitate:detail="原地清热";break;
                case K.RatAnkle:detail="最多 "+n+" 格，命中后下回合首次移动少 1 格";break;
                case K.ThiefTrip:detail="最多 "+n+" 格，命中后下回合禁止冲刺";break;
                case K.RatFlank:detail="与 #"+m.Partner+" 夹击，落点 "+ResponseLog.Cell(it.Dest);break;
                case K.RatBurrow:case K.Pounce:detail="最多 "+n+" 格，落点 "+ResponseLog.Cell(it.Dest)+"，攻击 "+ResponseLog.Cell(it.PlanAt);break;
                default:detail="最多移动 "+n+" 格，贴身后攻击一次";break;
            }
            var stage=it.Kind==IntentKind.WindUp?" · 蓄力":it.Kind==IntentKind.Unleash?" · 释放":"";
            return "<b>"+CloseCombat.Name(k)+stage+"</b>\n"+detail+"\n热量 "+m.Heat+"/2 · 余牌 "+u.Cards.Pile.Count;
        }
    }
    // Native movement undo already restores WalkedRound. Only the first move pays.
    [HarmonyPatch(typeof(Battle),nameof(Battle.MoveCellsOf))]
    internal static class TrackerSlow {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle __instance,Unit __0,out int __state){
            __state=0;
            if(!Machines.Active(__instance)||__0!=__instance.Player||__0.HobbledRound<=0||
               __0.HobbledRound!=__instance.Round||__0.WalkedRound!=__instance.Round)return;
            __state=__0.HobbledRound;__0.HobbledRound=0;
        }
        static void Finalizer(Unit __0,int __state){if(__state>0)__0.HobbledRound=__state;}
    }
    [HarmonyPatch(typeof(Battle),"get_Hobbled")]
    internal static class TrackerSlowIcon {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,ref bool __result){
            if(__result&&Machines.Active(__instance)&&__instance.Player.WalkedRound==__instance.Round)__result=false;
        }
    }
    [HarmonyPatch(typeof(Battle),"AfterHpLoss")]
    internal static class InterruptRepair {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0){
            var m=Machines.Of(__instance,__0);
            if(m!=null&&m.Committed&&m.Locked.Card==CloseCombat.Repair&&__0.Hp<m.RepairHp)m.RepairHp=int.MaxValue;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.CardDefOf))]
    internal static class MachineDefinition {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,DeckKind __0,K __1,ref CardDef __result){
            var deck=CloseCombat.Table(__instance,__0);
            if(deck==null)return true;
            __result=deck.Cards.FirstOrDefault(c=>c.Kind==__1);return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.CardMove),new[]{typeof(Unit),typeof(CardDef)})]
    internal static class MachineBudget {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,CardDef __1,ref int __result){
            var m=Machines.Of(__instance,__0);
            if(m==null||m.Cal||__1==null)return true;
            __result=m.Committed&&m.Locked.Card==__1.Kind?CloseCombat.Budget(__instance,__0,m):__instance.SuppressedCells(__0,HiveModifiers.Walk(__instance,__0,__1.Move,__1.Kind==K.RatCharge));
            return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.EnemyMeleeRaw))]
    internal static class MachinePower {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,int __1,ref DamageCalc __result){
            if(Machines.Of(__instance,__0)?.Cal==false&&__instance.CurrentCard(__0) is CardDef card&&card.Damage>0)
                __result=DamageCalc.Of(card.Damage+__1).Pct(HiveModifiers.Native(__instance)?__instance.EnemyDamagePct:100).Pct(BodyParts.DamageKept(__instance.Cfg,__0));
        }
    }
    [HarmonyPatch]
    internal static class MachineHit {
        static bool Prepare() => !DirectorHost.UseLegacy;

        // Since 0.3.5 both the displayed chance and the two-roll attack use
        // EnemyMeleeOdds. Patch their shared calculation exactly once.
        static System.Reflection.MethodBase TargetMethod(){
            var signature=new[]{typeof(Unit),typeof(int),typeof(Unit)};
            return AccessTools.DeclaredMethod(typeof(Battle),"EnemyMeleeOdds",signature)
                ?? AccessTools.DeclaredMethod(typeof(Battle),nameof(Battle.EnemyMeleeChance),signature);
        }
        static void Prefix(Battle __instance,Unit __0,ref int __1,Unit __2){
            if(!HiveModifiers.Native(__instance)&&Machines.Of(__instance,__0)?.Cal==false&&__2?.IsAlly!=false)__1-=__instance.EnemyHitBonus;
        }
    }
}
