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












        public static List<string> MissingKit(bool needs, SiteBring bring = null)
        {
            var lines = new List<string>();
            if (!CarriesGear()) lines.Add(Loc.T("nightrun.board.missing_gear"));

            PlaceQuery<GameItem> cell = ItemPlaces.Ask(PlaceRules.MissCell), ammo = ItemPlaces.Ask(PlaceRules.MissAmmo);
            var cals = new HashSet<int>();
            bool food = false, water = false, med = false, brought = bring == null || bring.Ids.Length == 0;
            var cells = new List<CellCharge>();
            bool cellForZap = false;
            RulesConfig cfg = RunSession.Config;
            foreach (GameItem it in ItemPlaces.List(PlaceRules.MissOther))
            {
                if (IsCellItem(it))
                {
                    if (cell.Is(it) && !AllyGear.PowersOne(it))
                    {
                        CellCharge ch = ChargeOf(it, cfg);
                        cells.Add(ch);
                        if (ch.Energy >= Math.Max(1, cfg.ShockCellPerHit)) cellForZap = true;
                    }
                    continue;
                }
                int key;
                if (AmmoKeyOf(it, out key) && ammo.Is(it))
                {
                    int left, max;
                    if (!(RoundsLeft(it, out left, out max) && left <= 0)) cals.Add(AmmoKeys.Caliber(key));
                    continue;
                }
                if (!food && Provisions.IsFood(it)) food = true;
                if (!water && Provisions.IsDrinkable(it)) water = true;
                if (!med && IsMedical(it)) med = true;
                if (!brought && bring.Wants(it.identifier)) brought = true;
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
                WeaponSpec w = GunSpec(g, cfg);
                if (w != null ? w.Cell : Calibers.EatsCells(cal))
                {
                    HeldItem held = w != null ? HeldItem.Of(w) : null;
                    if (!cells.Exists(ch => EnergyCells.UsesFor(ch, held) > 0)) lines.Add(Loc.T("nightrun.board.missing_cell", g.name));
                    continue;
                }
                if (cal <= 0 || cals.Contains(cal)) continue;

                string ammoName = StockCaliber(cal) ? null : AmmoNamesOf(cal);
                if (ammoName == "") continue;
                lines.Add(Loc.T("nightrun.board.missing_ammo", g.name.TrimEnd('。'), ammoName ?? CaliberName(cal)));
            }
            if (needs && !food) lines.Add(Loc.T("nightrun.board.missing_food"));
            if (needs && !water) lines.Add(Loc.T("nightrun.board.missing_water"));
            if (!med) lines.Add(Loc.T("nightrun.board.missing_medical"));

            if (!brought) lines.Add(Loc.T(bring.BoardKey));
            return lines;
        }





        public static bool CarriesGear()
        {
            if (GearWindow.Items().Count > 0) return true;
            return ItemPlaces.Ask(PlaceRules.AnyGear).First(CanEquip) != null;
        }


        private static bool StockCaliber(int cal) { return AmmoDefs.Stock(cal, AmmoKind.Standard) != null; }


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
