using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {




        public static bool CanEquip(GameItem it)
        {
            if (it == null) return false;
            string id = it.identifier;
            return IsGunItem(it) || IsMeleeItem(it) || id == Abilities.FlashlightId || id == Abilities.RiotShieldId || GearWindow.IsArmorId(id) || IsUtilityItem(it);
        }


        public const int ShelfWeapon = 0, ShelfArmor = 1, ShelfUtility = 2, ShelfAmmo = 3, ShelfSupply = 4, ShelfKinds = 5;







        public static int ShelfCategory(GameItem it)
        {
            if (it == null) return -1;
            string id = it.identifier;
            if (IsGunItem(it) || IsMeleeItem(it) || id == Abilities.RiotShieldId) return ShelfWeapon;
            if (GearWindow.IsArmorId(id)) return ShelfArmor;
            int key;
            if (AmmoKeyOf(it, out key))
            {
                int left, max;
                return RoundsLeft(it, out left, out max) && left <= 0 ? -1 : ShelfAmmo;
            }
            if (id == Abilities.FlashlightId || IsUtilityItem(it)) return ShelfUtility;
            if (IsSupply(it)) return ShelfSupply;
            return -1;
        }


        public static bool IsSupply(GameItem it)
        {
            if (it == null) return false;
            ItemKind k;
            if (Consumables.TryGetValue(it.identifier, out k)) return !FertilizedRoe(it);
            if (ModThrow(it, out k)) return true;
            return Provisions.IsFood(it) || Provisions.IsDrinkable(it);
        }


        public static bool IsMedical(GameItem it)
        {
            if (it == null) return false;
            ItemKind k;
            if (!Consumables.TryGetValue(it.identifier, out k) || FertilizedRoe(it)) return false;
            return k != ItemKind.Flashbang && k != ItemKind.Smoke && k != ItemKind.ZeroChew;
        }





        public static bool InsideGear(GameItem it)
        {
            GameInventory inv = it != null ? it.parentInventory : null;
            for (int depth = 0; inv != null && depth < 12; depth++)
            {
                GameItem up = inv.GetParentItem();
                if (up == null) return false;

                if (GearWindow.HasMedGrid(up)) { inv = up.parentInventory; continue; }
                if (CanEquip(up) || IsGunItem(up) || up.IsTag("WEAPON_MOD_TAG")) return true;
                inv = up.parentInventory;
            }
            return false;
        }










        public static bool LockedShut(GameItem box)
        {
            if (box == null) return false;


            try { if (AmmoBoxHelper.IsAmmoBox(box)) return false; }
            catch (Exception) { }
            try
            {
                if (box.IsTag("LOCKED_CONTAINER_TAG"))
                {
                    TagState t = box.GetTagReadonly("LOCK_STATUS");



                    PixelWindow cw = box.contentWindow;
                    if (t != null && t.GetBool() && (cw == null || cw.isLocked)) return true;
                }
            }
            catch (Exception) { }
            try
            {
                PixelWindow w = box.contentWindow;
                if (w != null && w.isLocked && box.IsTag("LOCK_TYPE")) return true;
            }
            catch (Exception) { }
            return false;
        }





        public static bool BehindLock(GameItem it)
        {
            GameInventory inv = it != null ? it.parentInventory : null;
            for (int depth = 0; inv != null && depth < 12; depth++)
            {
                GameItem up = inv.GetParentItem();
                if (up == null) return false;
                if (LockedShut(up)) return true;
                inv = up.parentInventory;
            }
            return false;
        }





        public static List<GameItem> CarriedUsable()
        {
            List<GameItem> items = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (items == null) return null;
            var usable = new List<GameItem>();
            foreach (GameItem it in items) if (it != null && !BehindLock(it)) usable.Add(it);
            return usable;
        }












        public static List<string> MissingKit(bool needs, bool junk = false)
        {
            var lines = new List<string>();
            if (!CarriesGear()) lines.Add(Loc.T("nightrun.board.missing_gear"));
            HashSet<GameItem> body = HomeReturn.CarriedNow();
            var cals = new HashSet<int>();
            bool food = false, water = false, med = false, hasJunk = false;
            bool cellForGun = false, cellForZap = false;
            RulesConfig cfg = RunSession.Config;
            foreach (GameItem it in body)
            {
                if (it == null || BehindLock(it)) continue;
                if (IsCellItem(it))
                {
                    if (!InGun(it))
                    {
                        CellCharge ch = ChargeOf(it, cfg);
                        if (ch.Shots > 0) cellForGun = true;
                        if (ch.Energy >= Math.Max(1, cfg.ShockCellPerHit)) cellForZap = true;
                    }
                    continue;
                }
                int key;
                if (AmmoKeyOf(it, out key) && !InsideGear(it))
                {
                    int left, max;
                    if (!(RoundsLeft(it, out left, out max) && left <= 0)) cals.Add(AmmoKeys.Caliber(key));
                    continue;
                }
                if (!food && Provisions.IsFood(it)) food = true;
                if (!water && Provisions.IsDrinkable(it)) water = true;
                if (!med && IsMedical(it)) med = true;
                if (!hasJunk && Abilities.IsJunk(it.identifier)) hasJunk = true;
            }
            var seen = new HashSet<GameItem>();
            foreach (GameItem g in GearWindow.Items())
            {
                if (g == null || !seen.Add(g)) continue;
                if (g.identifier == "tazer" || g.identifier == "stun_gun")
                {
                    if (!cellForZap) lines.Add(Loc.T("nightrun.board.missing_cell", g.name));
                    continue;
                }
                if (!IsGunItem(g)) continue;
                int cal = CaliberOf(g);
                if (Calibers.EatsCells(cal))
                {
                    if (!cellForGun) lines.Add(Loc.T("nightrun.board.missing_cell", g.name));
                    continue;
                }
                if (cal <= 0 || Calibers.EatsCells(cal) || cals.Contains(cal)) continue;

                string ammoName = StockCaliber(cal) ? null : AmmoNamesOf(cal);
                if (ammoName == "") continue;
                lines.Add(Loc.T("nightrun.board.missing_ammo", g.name.TrimEnd('。'), ammoName ?? CaliberName(cal)));
            }
            if (needs && !food) lines.Add(Loc.T("nightrun.board.missing_food"));
            if (needs && !water) lines.Add(Loc.T("nightrun.board.missing_water"));
            if (!med) lines.Add(Loc.T("nightrun.board.missing_medical"));

            if (junk && !hasJunk) lines.Add(Loc.T("nightrun.term.item_junk"));
            return lines;
        }





        public static bool CarriesGear()
        {
            if (GearWindow.Items().Count > 0) return true;
            foreach (GameItem it in HomeReturn.CarriedNow())
                if (it != null && !BehindLock(it) && CanEquip(it)) return true;
            return false;
        }


        private static bool StockCaliber(int cal) { return cal == 22 || cal == 10 || cal == 45 || cal == 12 || cal == 762; }


        public static string CaliberName(int cal)
        {
            if (cal == 762) return Loc.T("nightrun.item.caliber_762");
            string key = cal == 22 ? "mech_caliber_22sr" : cal == 10 ? "mech_caliber_10mm" : cal == 45 ? "mech_caliber_45afp" : cal == 12 ? "mech_caliber_12gauge" : null;
            if (key != null)
            {
                string s = null;
                try { s = GameText.Mechanic(key); } catch (Exception) { }
                if (!string.IsNullOrEmpty(s) && s != key) return s;
            }
            return Loc.T("nightrun.board.missing_caliber", cal);
        }


        public static bool OnGround(GameItem it) { return WhereSlot(it) == 6; }


        public static GameItem DevStoreGive(string id, out string why)
        {
            why = "";
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null) { why = id + " 生成失败（SpawnItem 返回 null）"; return null; }
            ModHelper.MoveItemToInventory(item);
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || store.invElement == null || !store.invElement.childItems.Contains(item))
            {
                why = id + " 放不进店里的主库存（满了？）";
                return null;
            }
            ProbeLog.Line("[开发] 往店里主库存放了一件 " + id + "（" + item.name + "）");
            return item;
        }


        public static GameItem DevGiveInto(GameItem container, string id, out string why)
        {
            why = "";
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null) { why = id + " 生成失败（SpawnItem 返回 null）"; return null; }
            GraphUtils.TryAcceptAll(container, item, -1);
            if (item.parentInventory == null || item.parentInventory.GetParentItem() != container) { why = id + " 放不进 " + container.identifier + " 里面"; return null; }
            ProbeLog.Line("[开发] 往 " + container.identifier + " 里面放了一件 " + id + "（" + item.name + "）");
            return item;
        }
    }
}
