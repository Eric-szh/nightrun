using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using K=NightRun.Rules.CardKind;

namespace NightRunRatDirector {
    internal static class MachineTip {
        internal static string Name(K k){
            switch(k){
                case K.SeekFire:return "寻找射界";
                case K.Volley:return "定点连射";
                case K.Spray:return "扫射";
                case K.PinShot:return "定点校准";
                case K.Hesitate:return "神经迟滞";
                case K.GunSuppress:return "压制射击";
                case K.GunCross:return "交叉射击";
                case K.GunHeadshot:return "过载校准";
                case K.GunFlash:return "闪光干扰";
                default:return CloseCombat.Name(k);
            }
        }
        internal static string Action(Machine m){
            switch(m.Action){
                case MachineAction.Chase:return "中枢追击 · 接近目标，本次只移动";
                case MachineAction.Advance:return "重型推进 · 只移动，不攻击，不耗牌";
                case MachineAction.Cool:return "强制散热 · 热量 2/2 → 0/2，本次不移动、不攻击、不消耗牌";
                case MachineAction.Search:return "搜索 · 调查 "+ResponseLog.Cell(m.Locked.Dest)+"，热量 "+m.Heat+"/2";
                case MachineAction.Clear:return "排除故障 · 本次不攻击";
                case MachineAction.Reload:return "换弹 · 本次不攻击";
                case MachineAction.Emergency:return "应急近战 · 接近后相邻攻击";
                default:return "";
            }
        }
        static string Detail(Battle b,Unit u,Machine m){
            string walk="最多移动 "+b.SuppressedCells(u,HiveModifiers.Walk(b,u,2))+" 格。";
            switch(u.Intent.Card){
                case K.SeekFire:return walk+"获得射界后攻击 1 次。";
                case K.Volley:return "锁定九格，目标仍在范围内且可见时判定 2 次。";
                case K.Spray:return "锁定 90° 扇区，最远 6 格。最多 3 个目标，各判定 1 次，可误伤。";
                case K.PinShot:return "锁定单格，离开该格可避开。";
                case K.Hesitate:return "停顿一次并清空热量。";
                case K.GunSuppress:return walk+"下回合开始仍可见时扣 1 行动点，无需命中。";
                case K.GunCross:return walk+"搭档 #"+m.Partner+" 失去交叉射界时按普通掩体结算。";
                case K.GunHeadshot:return "锁定单格，伤害 125%。移出该格可避开。";
                case K.GunFlash:return "标记区内扣 2 行动点，与压制取最大值。每战限一次。";
                default:return Action(m);
            }
        }
        internal static string Body(Battle b,Unit u,Machine m){
            var k=u.Intent.Card;
            if(!m.Cal)return CombatTip.Text(b,u,m);
            var when=u.Intent.Kind==IntentKind.WindUp?" · 蓄力":u.Intent.Kind==IntentKind.Unleash?" · 释放":"";
            string effect=k==K.Hesitate?"清热":"积热 "+Calibration.Heat(k);
            return "<b>"+Name(k)+when+"</b>\n"+Detail(b,u,m)+"\n热量 "+m.Heat+"/2 · "+effect+
                "\n余弹 "+(u.Gun?.Loaded??0)+" · 备用 "+u.SpareMags+" · 余牌 "+u.Cards.Pile.Count;
        }
    }
    internal static class CalBody {
        internal static bool Allow(Unit u,Battle battle,ref string result){
            var m=Machines.Of(battle,u);if(m==null)return true;
            result=MachineTip.Body(battle,u,m);return false;
        }
    }
    internal static class CalHead {
        internal static void After(Unit u,Battle battle,ref string tag){
            if(Machines.Of(battle,u)!=null&&u.Intent.Card!=K.None)tag=MachineTip.Name(u.Intent.Card);
        }
    }
    internal static class CalStateTip {
        internal static bool Allow(Unit u,Battle battle,ref string result){
            var m=Machines.Of(battle,u);
            if(m!=null&&CoreDefense.Paused(battle)&&!u.Down&&u.StunTurns<=0){result="中枢准备期间待机，第一波抵达后开始追击";return false;}
            if(m==null||!m.Committed||u.StunTurns>0||u.Intent.Kind!=m.Locked.Kind||u.Intent.Card!=K.None)return true;
            string s=MachineTip.Action(m);if(s=="")return true;
            if(m.Action==MachineAction.Advance||m.Action==MachineAction.Chase)s+="，最多 "+CloseCombat.Budget(battle,u,m)+" 格，预计到 "+ResponseLog.Cell(CloseCombat.Landing(battle,u,m));
            result=s;return false;
        }
    }
    internal static class CalArea {
        internal static bool Allow(Battle battle,Unit u,ref List<Pos> result){
            var m=Machines.Of(battle,u);
            if(m==null||u.Intent.Kind!=IntentKind.Zone)return true;
            if(!m.Cal){result=CloseCombat.Area(battle,u,m);return false;}
            result=Calibration.Area(battle,u,u.Intent);return false;
        }
    }
    internal static class CalHit {
        internal static bool Allow(Battle battle,Unit sourceU,Pos at,ref bool result){
            var m=Machines.Of(battle,sourceU);if(m==null)return true;
            // The intent card still shows the telegraphed area. The move
            // tooltip asks only about attacks during the current enemy turn.
            if(sourceU.Intent.Kind==IntentKind.WindUp){result=false;return false;}
            if(!m.Cal){
                result=!sourceU.Down&&sourceU.StunTurns==0&&sourceU.Intent.Card!=K.None&&
                    sourceU.Intent.Card!=CloseCombat.Repair&&sourceU.Intent.Card!=K.ShotgunBreach&&
                    CloseCombat.HitsAt(battle,sourceU,m,at);return false;
            }
            var u=sourceU;var b=battle;var it=u.Intent;var k=it.Card;result=false;
            if(u.Down||u.StunTurns>0||k==K.None||k==K.Hesitate)return false;
            if(k==K.GunFlash){result=b.FlashReaches(it.PlanAt,at);return false;}
            if(!Calibration.Ready(u))return false;
            if(Calibration.Walk(k)){
                var stand=b.SeekStand(u,at,out bool fires);result=fires&&b.CanSee(stand,at);
            }else if(Calibration.Charge(k)){
                result=it.From==u.Pos&&u.Cards.WindUpCells?.Contains(at)==true&&b.CanSee(u.Pos,at);
            }else result=b.ZoneCells(u).Contains(at)&&b.CanSee(u.Pos,at);
            return false;
        }
    }
    internal static class CalPreview {
        internal static void After(Battle battle,Unit u,Pos playerAt,ref ShotPreview result){
            if(Machines.Of(battle,u)?.Cal!=true)return;
            var k=u.Intent.Card;
            if(!battle.CardHitsAt(u,playerAt)||k==K.GunFlash){
                result.Shots=result.Chance=result.Damage=result.HpDamage=0;return;
            }
            result.Shots=k==K.Volley?2:1;
            if(result.Recoil!=null&&result.Recoil.Length!=result.Shots){
                var r=result.Recoil;Array.Resize(ref r,result.Shots);result.Recoil=r;
            }
        }
    }
}
