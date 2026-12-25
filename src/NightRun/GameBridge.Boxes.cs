using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class GameBridge
    {
        private static readonly Dictionary<string, KeyValuePair<string, int>> _itemInfo = new Dictionary<string, KeyValuePair<string, int>>();





        internal static long BaseValueWithout(GameItem it, List<GameItem> without)
        {
            long v = (long)it.GetBaseValue();
            if (it.IsTag("IGNORE_CHILD_VALUE")) return v;
            foreach (GameItem x in without) v -= InsideValue(x);
            return Math.Max(0, v);
        }


        internal static long InsideValue(GameItem x) { return x == null || x.IsTag("ITEM_BEHIND_LOCK_TAG") ? 0 : x.GetCurrentValue(false, false, false, false, 0); }


        internal static bool PricesInside(GameItem it) { return it != null && !it.IsTag("IGNORE_CHILD_VALUE"); }




        public static KeyValuePair<string, int> ItemInfo(string id)
        {
            KeyValuePair<string, int> v;
            if (id == null) return new KeyValuePair<string, int>("", 0);
            if (_itemInfo.TryGetValue(id, out v)) return v;
            v = new KeyValuePair<string, int>(id, 0);
            try
            {


                GameItem it = id.StartsWith("nightrun.", StringComparison.Ordinal) ? SpawnById(id) : SpawnPlain(id);
                if (it != null)
                {
                    v = new KeyValuePair<string, int>(it.name, (int)it.GetBaseValue());
                    it.Destroy();
                }
            }
            catch (Exception e) { ProbeLog.Line("[箱子] 查 " + id + " 的名字出错：" + e.GetType().Name + ": " + e.Message); }
            _itemInfo[id] = v;
            return v;
        }


        public static string RollOriginalId(string table)
        {
            try { return ModHelper.RollLootTable(table); }
            catch (Exception e) { ProbeLog.Line("[箱子] 原版表 " + table + " 抽不出来：" + e.GetType().Name + ": " + e.Message); return null; }
        }






        internal static bool CanBeHeld(GameItem item)
        {
            return item != null && (IsGunItem(item) || IsMeleeItem(item) || item.identifier == Abilities.FlashlightId || item.identifier == Abilities.RiotShieldId);
        }


        internal static bool NeedsTwoHands(GameItem item, RulesConfig cfg)
        {
            if (item == null) return false;
            WeaponSpec w = null;
            WeaponClass cls;
            if (IsGunItem(item)) w = GunSpec(item, cfg);
            else if (TryMeleeClass(item, out cls)) w = OreUse.ReadSpec(item, cfg);
            return w != null && w.TwoHanded;
        }



        public static HandOption RegisterHandLoot(Carried c, Rules.Loadout state, GameItem item, RulesConfig cfg, bool byHand = false)
        {
            if (c == null || item == null || c.OptionOf(item) >= 0) return null;
            string id = item.identifier;
            HandOption o = null;
            WeaponClass cls;
            if (IsGunItem(item))
            {
                WeaponSpec w = GunSpec(item, cfg);
                if (w == null) return null;
                HeldItem held = HeldItem.Of(w);
                if (byHand && !w.EatsCells) held.Loaded = Math.Min(held.Loaded, GunSpec(item, cfg, null, true).Magazine);
                held.Rounds = AmmoKeys.Initial(state != null ? state.Ammo : null, w.Caliber);
                o = new HandOption { Item = item, Name = item.name, Held = held, CareAtStart = w.Care, Detail = GunDetail(w) };
                FillCell(o, cfg);
                if (_gunUse != null && _gunActive != null) HookGun(item, _gunUse, _gunActive);
            }
            else if (TryMeleeClass(item, out cls))
            {
                WeaponSpec w = OreUse.MeleeSpec(item, cfg);
                o = new HandOption { Item = item, Name = item.name, Held = HeldItem.Of(w), Detail = MeleeDetail(w) };
                FillCell(o, cfg);
            }
            else if (id == Abilities.FlashlightId)
                o = new HandOption { Item = item, Name = item.name, Held = HeldItem.Flashlight(), Detail = Loc.T("nightrun.tip.hand_light") };
            else if (id == Abilities.RiotShieldId)
                o = new HandOption { Item = item, Name = item.name, Held = HeldItem.Shield(), Detail = Loc.T("nightrun.tip.hand_shield") };
            if (o != null) c.Options.Add(o);


            if (o != null && o.Held != null && o.Held.Weapon != null && o.Held.Weapon.EatsCells) c.Book.Cells(CellRules.HandKnown);
            return o;
        }
    }
}
