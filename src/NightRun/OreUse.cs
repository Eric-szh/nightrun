using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{










    internal static class OreUse
    {
        public const string OreId = "rare_ore";

        public const string ReinforcedTag = "nightrun.reinforced";

        public const string HonedTag = "nightrun.honed";

        public static bool IsReinforced(GameItem item) { return item != null && item.IsTag(ReinforcedTag); }
        public static bool IsHoned(GameItem item) { return item != null && item.IsTag(HonedTag); }




        private static bool IsArmor(GameItem item)
        {
            return item != null && (ArmorDefs.IsLining(item.identifier) || item.identifier == Abilities.RatGuardId);
        }


        private static bool InShop { get { return !RunSession.Active; } }


        private static int UseOne(GameItem ore)
        {
            int have = Math.Max(1, ore.unitCount);
            if (have > 1) ore.SetUnitCount(have - 1);
            else ore.Destroy();
            return have;
        }

        internal sealed class ReinforceRule : DragRule
        {
            public override string Tag { get { return "加固"; } }
            public override bool IsDragged(GameItem dragged) { return dragged.identifier == OreId; }
            public override bool IsTarget(GameItem target) { return IsArmor(target); }
            public override bool Can(GameItem dragged, GameItem target) { return InShop && !IsReinforced(target); }
            public override bool Kept(GameItem target) { return IsReinforced(target); }

            public override bool Do(GameItem dragged, GameItem target)
            {
                RulesConfig cfg = RunSession.Config;
                int was = GameBridge.ArmorMax(target, cfg);
                int now = Math.Max(was + 1, (int)((long)was * cfg.ReinforceDurPct / 100));
                target.ModifyTag(GameBridge.ArmorMaxTag, t => t.Enable().SetInt(now));
                GameBridge.SetArmorNow(target, now);
                target.ModifyTag(ReinforcedTag, t => t.Enable());
                int have = UseOne(dragged);
                ProbeLog.Line("[加固] 稀有金属矿石加固" + target.identifier + "：满耐久 " + was + " → " + GameBridge.ArmorMax(target, cfg) + "，修满到 " + GameBridge.ArmorNow(target, cfg)
                    + "，矿石用掉一份（原有 " + have + " 份）");
                return true;
            }

            public override string Refusal(GameItem dragged, GameItem target)
            {
                if (!InShop) return Loc.T("nightrun.tip.drag_reinforce_shop", DragRules.Name(target));
                if (IsReinforced(target)) return Loc.T("nightrun.tip.drag_reinforce_done", DragRules.Name(target));
                return null;
            }

            public override string Why(GameItem dragged, GameItem target)
            {
                return !InShop ? "这时候不能加固（夜行途中，只在店里）" : IsReinforced(target) ? "已经加固过了" : "能加固";
            }
        }


        public static void ArmorTip(TipSink b, GameItem item)
        {
            if (b == null || !IsArmor(item) || !IsReinforced(item)) return;
            b.AddLine(Loc.T("nightrun.tip.reinforced"), keep: true);
        }




        private static bool IsHonable(GameItem item)
        {
            WeaponClass cls;
            return item != null && GameBridge.TryMeleeClass(item, out cls) && Weapons.Honable(cls);
        }


        internal static bool HoneFirst(GameItem knife) { return InShop && IsHonable(knife) && !IsHoned(knife); }

        internal sealed class HoneRule : DragRule
        {
            public override string Tag { get { return "磨刃"; } }
            public override bool IsDragged(GameItem dragged) { return dragged.identifier == OreId; }
            public override bool IsTarget(GameItem target) { return IsHonable(target); }
            public override bool Can(GameItem dragged, GameItem target) { return InShop && !IsHoned(target); }
            public override bool Kept(GameItem target) { return IsHoned(target); }

            public override bool Do(GameItem dragged, GameItem target)
            {
                target.ModifyTag(HonedTag, t => t.Enable());
                int have = UseOne(dragged);
                ProbeLog.Line("[磨刃] 稀有金属矿石磨了" + target.identifier + "（" + target.uniqueId + "），下一趟伤害 +" + RunSession.Config.HoneDamagePct + "%，矿石用掉一份（原有 " + have + " 份）");
                return true;
            }

            public override string Refusal(GameItem dragged, GameItem target)
            {
                if (!InShop) return Loc.T("nightrun.tip.drag_hone_shop", DragRules.Name(target));
                if (IsHoned(target)) return Loc.T("nightrun.tip.drag_hone_done", DragRules.Name(target));
                return null;
            }

            public override string Why(GameItem dragged, GameItem target)
            {
                return !InShop ? "这时候不能磨（夜行途中，只在店里）" : IsHoned(target) ? "已经磨利过了" : "能磨";
            }
        }


        public static void BladeTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            if (b == null || !IsHonable(item)) return;
            if (IsHoned(item)) { b.AddLine(Loc.T("nightrun.tip.honed", cfg.HoneDamagePct), keep: true); return; }
            if (!InShop) return;
            if (DragRules.Attach(item)) ProbeLog.Line("[磨刃] 提示框读到没套回调的 " + item.identifier + "，当场补上");
            b.AddLine(Loc.T("nightrun.tip.hone_hint"), color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
        }


        private static readonly List<GameItem> _carriedHoned = new List<GameItem>();


        public static void NoteCarried(string when)
        {
            int n = 0;
            foreach (GameItem it in ItemPlaces.Ask(PlaceRules.HonedOut).List(IsHoned))
                if (!_carriedHoned.Contains(it)) { _carriedHoned.Add(it); n++; }
            if (n > 0) ProbeLog.Line("[磨刃] " + when + "：身上磨过的刀 " + n + " 把，回店摘标签");
        }


        public static WeaponSpec MeleeSpec(GameItem item, WeaponClass cls, RulesConfig cfg) { return MeleeSpec(item, cfg); }


        public static WeaponSpec MeleeSpec(GameItem item, RulesConfig cfg)
        {
            WeaponSpec w = ReadSpec(item, cfg);
            if (w != null && w.Honed) ProbeLog.Line("[磨刃] " + item.identifier + "（" + item.uniqueId + "）是磨过的：伤害 " + GameBridge.MeleeWeapon(item, cfg).Damage + " → " + w.Damage);
            return w;
        }


        public static WeaponSpec ReadSpec(GameItem item, RulesConfig cfg)
        {
            WeaponSpec w = GameBridge.MeleeWeapon(item, cfg);
            if (w != null && IsHoned(item)) Weapons.Honed(w, cfg);
            return w;
        }


        public static void EndRun(bool departed)
        {
            if (departed)
                foreach (GameItem it in _carriedHoned)
                {
                    try
                    {
                        if (it == null || !IsHoned(it)) continue;
                        it.ModifyTag(HonedTag, t => t.Disable());
                        ProbeLog.Line("[磨刃] 回店，" + it.identifier + "（" + it.uniqueId + "）的刀钝了，标签摘掉");
                    }
                    catch (Exception e) { ProbeLog.Line("!! [磨刃] 摘标签出错：" + e.GetType().Name); }
                }
            _carriedHoned.Clear();
        }


        public static void Forget() { _carriedHoned.Clear(); }
    }
}
