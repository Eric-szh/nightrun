using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {







        private const string CellEnergyTag = "power_source_item_energy";
        private const string CellMaxEnergyTag = "power_source_item_max_energy";


        internal static bool IsCellItem(GameItem item)
        {
            return item != null && EnergyCells.IsCell(item.identifier) && item.IsTag("power_source_item") && Math.Max(1, item.unitCount) == 1;
        }


        internal static CellCharge ChargeOf(GameItem cell, RulesConfig cfg)
        {
            if (cell == null) return new CellCharge(0, 0, -1);
            int per = EnergyCells.PerShot(cell.identifier, cfg);
            int energy = Tag(cell, CellEnergyTag), max = Tag(cell, CellMaxEnergyTag);

            return new CellCharge(EnergyCells.Shots(energy, per), EnergyCells.Shots(max, per), EnergyCells.TypeOf(cell.identifier), energy, max, per);
        }


        internal static string VanillaItemName(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            try { return GameText.OrDefault("Item", "item_" + id + "_name", id); }
            catch (Exception) { return id; }
        }





        internal static string CellName(int type)
        {
            if (type < 0 || type >= EnergyCells.Count) return Loc.T("nightrun.battle.cell_none");
            string id = EnergyCells.Ids[type];
            try { return GameText.OrDefault("Item", "item_" + id + "_name", id); }
            catch (Exception) { return id; }
        }


        internal static GameItem CellIn(GameItem gun)
        {
            if (gun == null) return null;
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && EnergyCells.IsCell(child.identifier) && child.IsTag("power_source_item")) return child;
            return null;
        }





        internal static void FillCell(HandOption o, RulesConfig cfg)
        {
            if (o == null || o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.EatsCells || cfg == null) return;
            GameItem cell = CellIn(o.Item);
            CellCharge ch = ChargeOf(cell, cfg);
            o.CellItem = cell;
            bool zap = o.Held.Weapon.Zap != ZapKind.None;
            o.Held.Loaded = EnergyCells.UsesFor(ch, o.Held);
            o.Held.Cap = EnergyCells.CapFor(ch, o.Held);
            o.Held.CellType = ch.Type;
            o.Held.CellAt = ch;
            o.Held.CellAtLoaded = o.Held.Loaded;
            o.Held.Rounds = AmmoKind.Standard;
            o.CellShots = o.Held.Loaded;
            if (!zap) o.Detail = Loc.T("nightrun.tip.hand_gun", GunDamageText(o.Held.Weapon, cfg), Battle.ShownHit(cfg, o.Held.Weapon), o.Held.Cap);
            ProbeLog.Line((zap ? "[电击] " : "[能量枪] ") + o.Name + "：" + (cell == null ? "没插能量电池，" + (zap ? "没电" : "弹匣空着")
                : "插着 " + cell.identifier + "（电量 " + Tag(cell, CellEnergyTag) + "/" + Tag(cell, CellMaxEnergyTag) + "，每" + (zap ? "下 " : "发 ") + (EnergyCells.OwnUse(o.Held.Weapon) ? EnergyCells.UseOf(o.Held.Weapon) : EnergyCells.PerShot(cell.identifier, cfg)) + "）："
                  + (zap ? "电击 " : "弹匣 ") + o.Held.Loaded + "/" + o.Held.Cap));
        }





        internal static void RereadZapCells(Carried c)
        {
            if (c == null || c.Cfg == null) return;
            foreach (HandOption o in c.Options)
            {
                if (o.Held == null || o.Held.Weapon == null || o.Held.Weapon.Zap == ZapKind.None) continue;
                FillCell(o, c.Cfg);
            }
            c.Book.Cells(CellRules.RoomIn);
        }





        internal static void SettleCell(HandOption o, RulesConfig cfg)
        {
            if (o == null || o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.EatsCells || o.CellItem == null) return;
            int fired = o.CellShots - o.Held.Loaded;
            if (fired > 0) DrainCell(o.CellItem, fired, cfg, o.Name + " 战斗中落账", PerUse(o.Held.Weapon));
            o.CellShots = o.Held.Loaded;
        }





        internal static void SettleEnergy(Carried c, int hand, HeldItem now)
        {
            if (c == null || now == null) return;
            int at = hand == 0 ? c.Left : hand == 1 ? c.Right : -1;
            if (at < 0 || at >= c.Options.Count) return;
            HandOption o = c.Options[at];
            int left = EnergyCells.EnergyLeft(now);
            if (o.CellItem == null || left < 0) return;
            int before = Tag(o.CellItem, CellEnergyTag);
            if (before > left && !PowerHelper.DrawPowerSource(o.CellItem, before - left)) PowerHelper.SetPowerSourceAt(o.CellItem, left);
            o.CellShots = now.Loaded;
            ProbeLog.Line("[电击] " + o.Name + " 大功率电击落账：" + o.CellItem.identifier + " 电量 " + before + " → " + Tag(o.CellItem, CellEnergyTag));
        }





        internal static int RereadCellsInBattle(Carried c, HandOption o, CellRule how)
        {
            if (c == null || o == null || o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.EatsCells) return -1;
            SettleCell(o, c.Cfg);
            FillCell(o, c.Cfg);
            c.Book.Cells(how);
            return o.Held.Loaded;
        }


        private static void DrainCell(GameItem cell, int shots, RulesConfig cfg, string why) { DrainCell(cell, shots, cfg, why, -1); }


        private static void DrainCell(GameItem cell, int shots, RulesConfig cfg, string why, int per)
        {
            if (cell == null || shots <= 0 || cfg == null) return;
            if (per <= 0) per = EnergyCells.PerShot(cell.identifier, cfg);
            int amount = EnergyCells.Drain(shots, per);
            int before = Tag(cell, CellEnergyTag);
            if (!PowerHelper.DrawPowerSource(cell, amount)) PowerHelper.SetPowerSourceAt(cell, Math.Max(0, before - amount));
            ProbeLog.Line("[能量枪] " + why + "：" + cell.identifier + "（uniqueId " + cell.uniqueId + "）打出 " + shots + " 发，扣电 " + amount + "，电量 " + before + " → " + Tag(cell, CellEnergyTag));
        }





        internal static void SyncCells(Carried c)
        {
            if (c == null) return;
            foreach (HandOption o in c.Options)
            {
                if (o.CellItem == null || o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.EatsCells) continue;
                int fired = o.CellShots - o.Held.Loaded;
                if (fired > 0) DrainCell(o.CellItem, fired, c.Cfg, o.Name + " 出房间落账", PerUse(o.Held.Weapon));
                else if (fired < 0) ProbeLog.Line("!! [能量枪] " + o.Name + " 弹匣比上次落账时多了 " + (-fired) + " 发，没扣电");
                o.CellShots = o.Held.Loaded;
            }
        }











        internal static bool SwapCellItem(Carried c, int hand, int oldLoaded, HeldItem now, int pick)
        {

            SwappingCell = true;
            try { return SwapCellItemCore(c, hand, oldLoaded, now, pick); }
            finally { SwappingCell = false; }
        }







        internal static string CellNoRoom(Carried c, int hand, int pick)
        {
            GameItem fresh = c != null ? c.Book.CellAt(pick) : null;
            if (fresh == null) return null;
            int at = hand == 0 ? c.Left : hand == 1 ? c.Right : -1;
            if (at < 0 || at >= c.Options.Count) return null;
            HandOption o = c.Options[at];
            GameItem old = o.CellItem ?? CellIn(o.Item);
            if (!CellStuck(old, fresh)) return null;
            return Loc.T("nightrun.battle.cell_no_room", old.name);
        }




        internal static bool CellStuck(GameItem old, GameItem fresh)
        {
            if (old == null || fresh == null) return false;
            if (!DevCellShapeDiff && SameFootprint(old, fresh)) return false;
            if (HasRoomFor(old)) return false;
            ProbeLog.Line("[换电池] 换下的 " + old.identifier + " 没有地方放（和 " + fresh.identifier + " 占的格子不一样" + (DevCellShapeDiff ? "，开发当作不一样" : "") + "，背包、口袋、地面都放不下），不换");
            return true;
        }





        internal static bool TradeCells(GameItem holder, GameItem old, GameItem fresh, out string how)
        {
            bool was = SwappingCell;
            SwappingCell = true;
            try
            {
                if (old != null && SameFootprint(fresh, old) && GraphUtils.SwapItemsInPlace(fresh, old)) { how = "对调位置"; return CellIn(holder) == fresh; }
                if (old != null && !HasRoomFor(old))
                {

                    how = "!! 对调不成，旧电池也没地方放，留在原处（规则层已经换了，要进游戏核对）";
                    return false;
                }
                string where = old != null ? EjectCell(old) : "";
                how = old != null ? "旧电池退到" + where : "原来没插电池";
                GraphUtils.TryAcceptAll(holder, fresh, -1);
                return CellIn(holder) == fresh;
            }
            finally { SwappingCell = was; }
        }


        internal static bool DevCellShapeDiff;

        private static bool SameFootprint(GameItem a, GameItem b)
        {
            GridShape x = a.modifiedShape, y = b.modifiedShape;
            if (x == null || y == null || x.width != y.width || x.height != y.height) return false;
            for (int i = 0; i < x.width; i++)
                for (int j = 0; j < x.height; j++)
                    if ((x.GetLocal(i, j) != 0) != (y.GetLocal(i, j) != 0)) return false;
            return true;
        }


        private static bool HasRoomFor(GameItem cell)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || cell == null) return false;
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null && GraphUtils.CanAccept(pack, cell)) return true;
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (pocket != null && pocket.childItem == null && GraphUtils.CanAccept(pocket, cell)) return true;
            return e.afterhourInventory != null && GraphUtils.CanAccept(e.afterhourInventory, cell);
        }


        internal static string SwapOldNote;



        internal static bool SwappingCell;

        private static bool SwapCellItemCore(Carried c, int hand, int oldLoaded, HeldItem now, int pick)
        {
            if (c == null || now == null || now.Weapon == null || !now.Weapon.EatsCells) return false;
            int at = hand == 0 ? c.Left : hand == 1 ? c.Right : -1;
            if (at < 0 || at >= c.Options.Count) { ProbeLog.Line("!! [能量枪] 换电池：手 " + hand + " 上没有登记的枪"); return false; }
            HandOption o = c.Options[at];
            GameItem gun = o.Item;
            GameItem old = o.CellItem ?? CellIn(gun);
            if (old != null && o.CellItem != null) DrainCell(old, o.CellShots - oldLoaded, c.Cfg, o.Name + " 换弹前落账", PerUse(now.Weapon));
            GameItem fresh = c.Book.TakeCell(pick);
            if (fresh == null) { ProbeLog.Line("!! [能量枪] 换电池：规则层换了，备用电池里没有第 " + pick + " 块（共 " + c.Book.Spare.Count + " 块）"); return false; }
            string how;
            bool ok = TradeCells(gun, old, fresh, out how);


            SwapOldNote = null;
            if (old != null && EmporiumEntry.Instance != null && old.parentInventory == EmporiumEntry.Instance.afterhourInventory)
                SwapOldNote = Loc.T("nightrun.log.cell_grounded", old.name);
            if (old != null && oldLoaded > 0 && CellIn(gun) != old) c.Book.AddCell(old);
            o.CellItem = ok ? fresh : CellIn(gun);
            o.CellShots = now.Loaded;
            ProbeLog.Line((ok ? "" : "!! ") + "[能量枪] " + o.Name + " 换电池（" + how + "）：装上 " + fresh.identifier + "（uniqueId " + fresh.uniqueId + "，" + now.Loaded + "/" + now.Cap + " 发）"
                + (old != null ? "，退出 " + old.identifier + "（uniqueId " + old.uniqueId + "，还够 " + oldLoaded + " 发" + (oldLoaded > 0 ? "，放回备用" : "，不再算备弹") + "）" : "")
                + (ok ? "" : "；新电池没进枪的弹匣槽"));
            return ok;
        }






        internal static string UndoCellIn(HandOption o, GameItem fresh)
        {
            if (o == null || o.Item == null || fresh == null) return "没有枪或电池";
            SwappingCell = true;
            try
            {
                GameItem old = o.CellItem;
                if (old != null && old != fresh && ItemPlaces.Is(PlaceRules.CellTakenOut, old) && GraphUtils.SwapItemsInPlace(fresh, old) && CellIn(o.Item) == old) return "和原来那块对调回去";
                string where = CellIn(o.Item) == fresh ? EjectCell(fresh) : "（已不在枪里）";
                string back = "";
                if (old != null && old != fresh && CellIn(o.Item) == null)
                {
                    GraphUtils.TryAcceptAll(o.Item, old, -1);
                    back = CellIn(o.Item) == old ? "，原来那块插回" : "，!! 原来那块没插回";
                }
                return "新电池退到" + where + back;
            }
            finally { SwappingCell = false; }
        }


        private static int PerUse(WeaponSpec w) { return EnergyCells.OwnUse(w) ? EnergyCells.UseOf(w) : -1; }


        private static string EjectCell(GameItem cell)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || cell == null) return "（没有店）";
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null && GraphUtils.TryAcceptAll(pack, cell, -1) <= 0 && ItemPlaces.Is(PlaceRules.CellTakenOut, cell)) return "背包";
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (pocket != null && pocket.childItem == null) { pocket.TryAcceptAll(cell); if (pocket.childItem == cell) return "口袋"; }
            return PutOnGround(cell, "nightrun.cell") > 0 ? "地面" : "地面放不下，已销毁";
        }

    }
}
