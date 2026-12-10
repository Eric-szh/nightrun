using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal static class RoundsMerge
    {
        internal sealed class Rule : DragRule
        {
            public override string Tag { get { return "并子弹弹壳"; } }
            public override bool IsDragged(GameItem dragged) { return Kind(dragged); }
            public override bool IsTarget(GameItem target) { return Kind(target); }
            public override bool Can(GameItem dragged, GameItem target) { return CanMerge(dragged, target); }
            public override bool Do(GameItem dragged, GameItem target) { return Merge(dragged, target); }
            public override string Why(GameItem dragged, GameItem target) { return WhyNot(dragged, target); }

            public override bool Expected(GameItem dragged, GameItem target) { return dragged != null && target != null && dragged.identifier != target.identifier; }

            public override string Refusal(GameItem dragged, GameItem target)
            {
                if (dragged == null || target == null || dragged.identifier != target.identifier) return null;
                if (Rounds(target) >= Per) return Loc.T("nightrun.tip.drag_merge_full", DragRules.Name(target));
                return null;
            }
        }

        private static int Per { get { return GameBridge.RoundsPerItem; } }


        private static bool Kind(GameItem it)
        {
            if (it == null) return false;
            if (it.identifier == Abilities.CasingId) return true;
            int key;
            return it.IsTag("AMMUNITION") && GameBridge.AmmoKeyOf(it, out key);
        }

        private static int Rounds(GameItem it)
        {
            return it.identifier == Abilities.CasingId ? GameBridge.CasingRounds(it) : GameBridge.AmmoRounds(it);
        }

        private static void SetRounds(GameItem it, int n)
        {
            if (it.identifier == Abilities.CasingId) GameBridge.SetCasingRounds(it, n);
            else GameBridge.SetAmmoRounds(it, n);
        }


        private static bool SameRegistration(GameItem a, GameItem b)
        {
            if (!RunSession.Active) return true;
            Carried c = RunSession.DevCarriedNow;
            return GameBridge.IsRegistered(c, a) == GameBridge.IsRegistered(c, b);
        }

        public static bool CanMerge(GameItem dragged, GameItem target)
        {
            if (dragged == null || target == null || dragged == target) return false;
            if (dragged.identifier != target.identifier || !Kind(dragged)) return false;
            if (Math.Max(1, dragged.unitCount) > 1 || Math.Max(1, target.unitCount) > 1) return false;
            if (Rounds(dragged) <= 0 || Rounds(target) <= 0 || Rounds(target) >= Per) return false;
            return SameRegistration(dragged, target);
        }

        public static string WhyNot(GameItem dragged, GameItem target)
        {
            if (dragged == null || target == null) return "没有拖的或目标";
            if (dragged.identifier != target.identifier) return "不是同一种（" + dragged.identifier + " 拖到 " + target.identifier + "）";
            if (Math.Max(1, dragged.unitCount) > 1 || Math.Max(1, target.unitCount) > 1) return "是一叠、不是单件（" + dragged.unitCount + "、" + target.unitCount + "）";
            if (Rounds(target) >= Per) return "目标已经满了（" + Rounds(target) + " 发）";
            if (!SameRegistration(dragged, target)) return "夜行途中两件一件算备弹、一件不算";
            return "原因不明（拖的 " + Rounds(dragged) + " 发，目标 " + Rounds(target) + " 发）";
        }


        public static bool Merge(GameItem dragged, GameItem target)
        {
            if (!CanMerge(dragged, target)) return false;
            if (!GeneralHelper.IsItemEffectivelyOwned(dragged) || !GeneralHelper.IsItemEffectivelyOwned(target)) return false;
            int d = Rounds(dragged), t = Rounds(target), move = Math.Min(d, Per - t);
            SetRounds(target, t + move);
            string id = dragged.identifier;
            if (d - move <= 0)
            {
                if (RunSession.Active) ProbeLog.Try("并子弹：从登记里拿掉", () => GameBridge.ForgetAmmoStack(RunSession.DevCarriedNow, dragged));
                dragged.Destroy();
            }
            else SetRounds(dragged, d - move);
            ProbeLog.Line("[并子弹弹壳] " + id + "：拖的 " + d + " 发、目标 " + t + " 发 → 目标 " + (t + move) + " 发，拖的" + (d - move > 0 ? "剩 " + (d - move) + " 发" : "倒空销毁")
                + (RunSession.Active ? "，夜行途中" : "，在店里"));
            return true;
        }
    }
}
