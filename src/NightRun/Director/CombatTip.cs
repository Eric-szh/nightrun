using System;
using System.Linq;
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
    internal static class TrackerSlow {
        internal static void Before(Battle battle,Unit u,out int state){
            state=0;
            if(!Machines.Active(battle)||u!=battle.Player||u.HobbledRound<=0||
               u.HobbledRound!=battle.Round||u.WalkedRound!=battle.Round)return;
            state=u.HobbledRound;u.HobbledRound=0;
        }
        internal static void Restore(Unit u,int state){if(state>0)u.HobbledRound=state;}
    }
    internal static class TrackerSlowIcon {
        internal static void After(Battle battle,ref bool result){
            if(result&&Machines.Active(battle)&&battle.Player.WalkedRound==battle.Round)result=false;
        }
    }
    internal static class InterruptRepair {
        internal static void After(Battle battle,Unit t){
            var m=Machines.Of(battle,t);
            if(m!=null&&m.Committed&&m.Locked.Card==CloseCombat.Repair&&t.Hp<m.RepairHp)m.RepairHp=int.MaxValue;
        }
    }
    internal static class MachineDefinition {
        internal static bool Allow(Battle battle,DeckKind sourceDeck,K k,ref CardDef result){
            var deck=CloseCombat.Table(battle,sourceDeck);
            if(deck==null)return true;
            result=deck.Cards.FirstOrDefault(c=>c.Kind==k);return false;
        }
    }
    internal static class MachineBudget {
        internal static bool Allow(Battle battle,Unit u,CardDef c,ref int result){
            var m=Machines.Of(battle,u);
            if(m==null||m.Cal||c==null)return true;
            result=m.Committed&&m.Locked.Card==c.Kind?CloseCombat.Budget(battle,u,m):battle.SuppressedCells(u,HiveModifiers.Walk(battle,u,c.Move,c.Kind==K.RatCharge));
            return false;
        }
    }
    internal static class MachinePower {
        internal static void After(Battle battle,Unit u,int damageBonus,ref DamageCalc result){
            if(Machines.Of(battle,u)?.Cal==false&&battle.CurrentCard(u) is CardDef card&&card.Damage>0)
                result=DamageCalc.Of(card.Damage+damageBonus).Pct(HiveModifiers.Native(battle)?battle.EnemyDamagePct:100).Pct(BodyParts.DamageKept(battle.Cfg,u));
        }
    }
    internal static class MachineHit {
        // Since 0.3.5 both the displayed chance and the two-roll attack use
        // EnemyMeleeOdds. Patch their shared calculation exactly once.

        internal static void Before(Battle battle,Unit u,ref int hitBonus,Unit target){
            if(!HiveModifiers.Native(battle)&&Machines.Of(battle,u)?.Cal==false&&target?.IsAlly!=false)hitBonus-=battle.EnemyHitBonus;
        }
    }
}
