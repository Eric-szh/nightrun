using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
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
    [HarmonyPatch("NightRun.BattleView","CardBody")]
    [HarmonyPatch(new Type[]{typeof(Unit),typeof(CardDef)})]
    internal static class CalBody {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Unit __0,Battle ____b,ref string __result){
            var m=Machines.Of(____b,__0);if(m==null)return true;
            __result=MachineTip.Body(____b,__0,m);return false;
        }
    }
    [HarmonyPatch("NightRun.BattleView","CardHead")]
    internal static class CalHead {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Unit __0,Battle ____b,ref string __5){
            if(Machines.Of(____b,__0)!=null&&__0.Intent.Card!=K.None)__5=MachineTip.Name(__0.Intent.Card);
        }
    }
    [HarmonyPatch("NightRun.BattleView","HeadTip")]
    internal static class CalStateTip {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Unit __0,Battle ____b,ref string __result){
            var m=Machines.Of(____b,__0);
            if(m!=null&&CoreDefense.Paused(____b)&&!__0.Down&&__0.StunTurns<=0){__result="中枢准备期间待机，第一波抵达后开始追击";return false;}
            if(m==null||!m.Committed||__0.StunTurns>0||__0.Intent.Kind!=m.Locked.Kind||__0.Intent.Card!=K.None)return true;
            string s=MachineTip.Action(m);if(s=="")return true;
            if(m.Action==MachineAction.Advance||m.Action==MachineAction.Chase)s+="，最多 "+CloseCombat.Budget(____b,__0,m)+" 格，预计到 "+ResponseLog.Cell(CloseCombat.Landing(____b,__0,m));
            __result=s;return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.ZoneCells))]
    internal static class CalArea {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,ref List<Pos> __result){
            var m=Machines.Of(__instance,__0);
            if(m==null||__0.Intent.Kind!=IntentKind.Zone)return true;
            if(!m.Cal){__result=CloseCombat.Area(__instance,__0,m);return false;}
            __result=Calibration.Area(__instance,__0,__0.Intent);return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.CardHitsAt))]
    internal static class CalHit {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,Pos __1,ref bool __result){
            var m=Machines.Of(__instance,__0);if(m==null)return true;
            if(!m.Cal){
                __result=!__0.Down&&__0.StunTurns==0&&__0.Intent.Card!=K.None&&
                    __0.Intent.Card!=CloseCombat.Repair&&__0.Intent.Card!=K.ShotgunBreach&&
                    CloseCombat.Area(__instance,__0,m).Contains(__1);return false;
            }
            var u=__0;var b=__instance;var it=u.Intent;var k=it.Card;__result=false;
            if(u.Down||u.StunTurns>0||k==K.None||k==K.Hesitate)return false;
            if(k==K.GunFlash){__result=b.FlashReaches(it.PlanAt,__1);return false;}
            if(!Calibration.Ready(u))return false;
            if(Calibration.Walk(k)){
                var stand=b.SeekStand(u,__1,out bool fires);__result=fires&&b.CanSee(stand,__1);
            }else if(Calibration.Charge(k)){
                __result=it.From==u.Pos&&u.Cards.WindUpCells?.Contains(__1)==true&&b.CanSee(u.Pos,__1);
            }else __result=b.ZoneCells(u).Contains(__1)&&b.CanSee(u.Pos,__1);
            return false;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.PreviewEnemyShot),new Type[]{typeof(Unit),typeof(Pos)})]
    internal static class CalPreview {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,Pos __1,ref ShotPreview __result){
            if(Machines.Of(__instance,__0)?.Cal!=true)return;
            var k=__0.Intent.Card;
            if(!__instance.CardHitsAt(__0,__1)||k==K.GunFlash){
                __result.Shots=__result.Chance=__result.Damage=__result.HpDamage=0;return;
            }
            __result.Shots=k==K.Volley?2:1;
            if(__result.Recoil!=null&&__result.Recoil.Length!=__result.Shots){
                var r=__result.Recoil;Array.Resize(ref r,__result.Shots);__result.Recoil=r;
            }
        }
    }
}


