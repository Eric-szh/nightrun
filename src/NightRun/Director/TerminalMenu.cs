using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // The native left-click path visits CartelClick just before containers and
    // locks, after handling targeting, right-click movement and an existing menu.
    [HarmonyPatch("NightRun.BattleView","CartelClick",MethodType.Normal)]
    internal static class TerminalMenu {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static CoreDefense At(Battle b,Pos p){
            var c=NorthPlan.Center;
            if(p.Y!=c.Y-1||Math.Abs(p.X-c.X)>1||b==null||b.IsOver)return null;
            return CoreDefense.For(b);
        }

        static bool Current(Battle b){
            if(b.IsOver||HiveStrip.Playback!=0||HiveFlash.Pending(b)||HiveStrip.Context?.StorageOpen==true||
               !ReferenceEquals(b,ModReflect.GetStatic<Battle>(NightRunTypes.View,"_b"))||
               ModReflect.GetStatic<bool>(NightRunTypes.View,"_playing")||
               ModReflect.GetStatic<bool>(NightRunTypes.View,"_introOn"))return false;
            return Practice.Is(b)||(Practice.Current==null&&
                ReferenceEquals(b,ModReflect.GetStatic<Battle>(NightRunTypes.Session,"Current")));
        }

        static void Postfix(Battle ____b,Pos __0,ref bool __result){
            if(__result)return;
            var core=At(____b,__0);
            if(core==null||!Current(____b))return;
            __result=true;
            if(!Director.CanInsert(____b,core))return;
            core.Last="";
            bool confirmed=false;
            void Insert(){
                if(confirmed||!Current(____b))return;
                confirmed=true;
                Director.CoreUse(____b,core);
            }
            ModReflect.CallStatic(NightRunTypes.View,"OpenMenu",__0,
                "中央终端 · "+____b.Cfg.CostOther+" 行动点",
                "装入指挥芯片 ×1",(Action)Insert,null,null,-1,false);
        }
    }

    [HarmonyPatch("NightRun.BattleView","CartelInfo",MethodType.Normal)]
    internal static class TerminalTip {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle ____b,Pos __0,ref string __result){
            if(__result!=null)return;
            var core=TerminalMenu.At(____b,__0);
            if(core==null)return;
            __result="<b>中央终端</b>\n"+(core.Elapsed<0?
                "站在 L09，左键点击终端装入指挥芯片 ×1。\n消耗 "+____b.Cfg.CostOther+" 行动点，启动后有 1 回合准备。":
                "指挥芯片已装入。"+core.Status);
        }
    }
}
