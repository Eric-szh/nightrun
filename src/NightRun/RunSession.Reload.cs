using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class RunSession
    {






        internal static string Cat(string a, string b)
        {
            if (string.IsNullOrEmpty(a)) return b ?? "";
            if (string.IsNullOrEmpty(b)) return a;
            return Loc.T("nightrun.run.join2", a, b);
        }




        private static bool ServiceGunBetweenRooms(GameItem item)
        {
            if (_route == null || _state == null || Fighting) return false;
            int h = _carried.HandHolding(item);
            if (h < 0)
            {
                _note = Loc.T("nightrun.run.gun_not_in_hand");
                ShowRoute();
                return false;
            }
            return ServiceHandBetweenRooms(h, "双击 " + item.identifier);
        }


        private static int CellPickFor(HeldItem held, bool pick, int type)
        {
            return held != null && held.Weapon != null && held.Weapon.EatsCells && _state != null ? EnergyCells.Choose(_state.Cells, held, pick, type) : -1;
        }






        private static string SettleReload(int h, HeldItem held, int oldLoaded, int cellAt, int stockBefore, AmmoKind oldKind)
        {
            if (held != null && held.Weapon != null && held.Weapon.EatsCells)
            {
                GameBridge.SwapOldNote = null;
                ProbeLog.Try("换电池", () => GameBridge.SwapCellItem(_carried, h, oldLoaded, held, cellAt));

                return Cat(Loc.T("nightrun.run.reloaded_cell"), GameBridge.SwapOldNote);
            }
            int used = stockBefore - AmmoHave(held, held.Rounds);
            ProbeLog.Try("扣弹药", () => GameBridge.ConsumeAmmo(_carried, AmmoKeys.Key(held.Weapon.Caliber, held.Rounds), used));
            string back = null;
            if (held.Rounds != oldKind && oldLoaded > 0)
                ProbeLog.Try("换下的子弹放回", () => back = GameBridge.ReturnRounds(_carried, AmmoKeys.Key(held.Weapon.Caliber, oldKind), oldLoaded, DropRounds));
            return Cat(held.Rounds == AmmoKind.Standard ? Loc.T("nightrun.run.reloaded") : Loc.T("nightrun.run.reloaded_kind", AmmoKeys.Name(held.Rounds)), back);
        }


        internal static void DropRounds(int key, int n)
        {
            AddAmmo(Fighting ? _battle.Player.Ammo : _state != null ? _state.Ammo : null, key, -n);
        }





        private static bool ServiceHandBetweenRooms(int h, string from)
        {
            if (_route == null || _state == null || Fighting) return false;
            HeldItem held = _state.Hand(h);
            string why;
            bool ok;
            if (_state.ClearJam(h, false, out why))
            {
                ok = true;
                _note = Loc.T("nightrun.run.jam_cleared");
            }
            else
            {
                AmmoKind kind = Reloading.Pick(held, _state.Ammo);
                int oldLoaded = held != null ? held.Loaded : 0;
                AmmoKind oldKind = held != null ? held.Rounds : AmmoKind.Standard;
                int cellAt = CellPickFor(held, false, -1), stockBefore = StockBefore(held, kind);

                string noRoom = cellAt >= 0 ? GameBridge.CellNoRoom(_carried, h, cellAt) : null;
                if (noRoom != null) { _note = noRoom; ShowRoute(); return false; }
                ok = _state.Reload(h, false, kind, false, out why);
                if (ok) _note = SettleReload(h, held, oldLoaded, cellAt, stockBefore, oldKind);
                else _note = why == "weapon" ? Loc.T("nightrun.run.no_gun")
                           : held != null && held.Weapon != null && held.Weapon.EatsCells ? Loc.T("nightrun.run.service_none_cell") : Loc.T("nightrun.run.service_none");
            }
            if (ok) _carried.StoreHands(_state);
            ProbeLog.Line("[路线] " + from + "：" + (h == 0 ? "左手" : "右手") + " " + _note);
            ShowRoute();
            return ok;
        }





        public static string DevRouteDoubleClickGun(int h)
        {
            GameItem item = GearWindow.ItemIn(h);
            if (item != null && item.onActivateSlotItemFunc != null && _carried != null && _carried.HandHolding(item) == h)
            {
                item.onActivateSlotItemFunc(item, null, null);
                ProbeLog.Line("[开发] 路线图上双击了" + (h == 0 ? "左手" : "右手") + "的 " + item.identifier + "（物品自己的双击回调）：" + _note);
                return "双击了格子里的 " + item.identifier;
            }
            ServiceHandBetweenRooms(h, "双击（开发，格子里没有原版物品）");
            return "格子里没有原版物品，直接调 ServiceHandBetweenRooms";
        }







        private static void AssignGoods()
        {
            if (_route == null) return;
            ProbeLog.Try("定每间房的货", () => RoomGoods.Assign(_route, n => TablesOf(_location), _rng));
            PlanBoxes();
        }





        private static void AssignAlarms()
        {
            if (_route == null) return;
            ulong seed = _rng.NextU64();
            ProbeLog.Try("定每间房的警报", () => Alarms.Assign(_route, Cfg, new Rng(seed)));
            foreach (RouteNode n in _route.Nodes)
                if (n.Alarm != null) ProbeLog.Line("[警报] #" + n.Id + " " + KindName(n) + " 装有报警器，在 " + n.Alarm.Cell);
        }


        public static bool? DevCutterOverride;



        private static bool HasWire() { return HasCarried("wire") || HasCarried("wire_spool"); }

        private static bool HasCutter()
        {
            if (DevCutterOverride.HasValue) return DevCutterOverride.Value;
            return HasCarried(Alarms.WireCutterId);
        }






        private static string LightCarried()
        {
            if (HasCarried(Rules.Rubble.Flashlight)) return Loc.T("nightrun.run.light_flashlight");
            var all = new List<GameItem>();
            List<GameItem> items = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (items != null) all.AddRange(items);
            all.AddRange(GearWindow.Items());
            foreach (GameItem item in all) if (item != null && GameBridge.HasTacticalLight(item)) return Loc.T("nightrun.run.light_tactical");
            return null;
        }



        private static int _ammoHand = -1;

        private static string FreeWord() { return Loc.T("nightrun.battle.cost_free"); }

        private static int AmmoHave(HeldItem held, AmmoKind kind)
        {
            int n;
            return _state != null && _state.Ammo != null && _state.Ammo.TryGetValue(AmmoKeys.Key(held.Weapon.Caliber, kind), out n) ? Math.Max(0, n) : 0;
        }


        private static int StockBefore(HeldItem held, AmmoKind kind)
        {
            return held != null && held.Weapon != null && held.Weapon.IsGun ? AmmoHave(held, kind) : 0;
        }


        private static bool HasOtherRoundsBetween(int h)
        {
            HeldItem held = _state != null ? _state.Hand(h) : null;
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return false;
            if (held.Weapon.Cell) return BattleView.HasOtherCells(held, _state.Cells);
            for (int k = 0; k < AmmoKeys.Count; k++)
                if ((AmmoKind)k != held.Rounds && AmmoHave(held, (AmmoKind)k) > 0) return true;
            return false;
        }


        private static string ReloadBtnTip(int h)
        {
            HeldItem held = _state.Hand(h);
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return Loc.T("nightrun.battle.no_gun_in_hand");
            if (held.Jammed) return Loc.T("nightrun.run.clear_jam_tip", FreeWord());
            string why;
            if (held.Weapon.Cell)
            {
                _state.Reload(h, false, AmmoKind.Standard, true, out why);
                return BattleView.CellReloadTip(why, FreeWord(), 0);
            }
            if (!_state.Reload(h, false, Reloading.Pick(held, _state.Ammo), true, out why))
                return why == "full" ? Loc.T("nightrun.battle.reload_tip_full", FreeWord())
                     : why == "noammo" ? Loc.T("nightrun.battle.reload_tip_noammo", FreeWord())
                     : Loc.T("nightrun.battle.reload_tip", FreeWord());

            if (held.Loaded > 0 && Reloading.Pick(held, _state.Ammo) != held.Rounds) return Loc.TN("nightrun.battle.reload_tip_waste", held.Loaded, FreeWord(), held.Loaded);
            return Loc.T("nightrun.battle.reload_tip", FreeWord());
        }

        private static string AmmoBtnTip(int h)
        {
            HeldItem held = _state.Hand(h);
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return Loc.T("nightrun.battle.no_gun_in_hand");
            if (held.Weapon.Cell) return HasOtherRoundsBetween(h) ? Loc.T("nightrun.battle.cell_tip", FreeWord()) : Loc.T("nightrun.battle.no_other_cell");
            if (!HasOtherRoundsBetween(h)) return Loc.T("nightrun.battle.no_other_ammo");
            return Loc.T("nightrun.battle.ammo_tip", FreeWord());
        }


        private static string KindWhy(int h, AmmoKind kind)
        {
            HeldItem held = _state.Hand(h);
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return Loc.T("nightrun.battle.no_gun_in_hand");
            string why;
            if (_state.Reload(h, true, kind, true, out why)) return null;
            if (AmmoHave(held, kind) <= 0) return Loc.T("nightrun.battle.no_ammo_kind", AmmoKeys.Name(kind));
            if (held.Rounds == kind && held.Full) return Loc.T("nightrun.battle.ammo_already", AmmoKeys.Name(kind));
            return Loc.T("nightrun.battle.reload_fail");
        }

        private static void ToggleAmmoPanel(int h)
        {
            if (_route == null || _state == null || Fighting) return;
            if (_ammoHand == h) _ammoHand = -1;
            else if (_state.Hand(h) == null || _state.Hand(h).Weapon == null || !_state.Hand(h).Weapon.IsGun) _note = Loc.T("nightrun.run.no_gun");
            else if (!HasOtherRoundsBetween(h)) _note = Loc.T(_state.Hand(h).Weapon.Cell ? "nightrun.battle.no_other_cell" : "nightrun.battle.no_other_ammo");
            else { _ammoHand = h; ProbeLog.Line("[路线] 换子弹面板：" + (h == 0 ? "左手" : "右手")); }
            ShowRoute();
        }


        private static void PickKind(int h, AmmoKind kind)
        {
            if (_route == null || _state == null || Fighting) return;
            string why = KindWhy(h, kind);
            if (why != null) { _note = why; ShowRoute(); return; }
            HeldItem held = _state.Hand(h);
            int oldLoaded = held != null ? held.Loaded : 0, stockBefore = StockBefore(held, kind);
            AmmoKind oldKind = held != null ? held.Rounds : AmmoKind.Standard;
            if (!_state.Reload(h, true, kind, false, out why)) { _note = Loc.T("nightrun.battle.reload_fail"); ShowRoute(); return; }
            _note = SettleReload(h, held, oldLoaded, -1, stockBefore, oldKind);
            _carried.StoreHands(_state);
            _ammoHand = -1;
            ProbeLog.Line("[路线] 换子弹：" + (h == 0 ? "左手" : "右手") + " " + _note);
            ShowRoute();
        }





        private static RouteAmmoMenu AmmoMenuSpec()
        {
            int h = _ammoHand;
            HeldItem held = _state.Hand(h);
            if (held != null && held.Weapon != null && held.Weapon.Cell) return CellMenuSpec(h, held);
            Action close = () => { _ammoHand = -1; ShowRoute(); };
            var m = new RouteAmmoMenu { Title = Loc.T("nightrun.battle.ammo_menu_title", FreeWord()), Hand = h, OnClose = close };
            for (int k = 0; k < AmmoKeys.Count; k++)
            {
                AmmoKind kind = (AmmoKind)k;
                int have;
                if (!_state.Ammo.TryGetValue(AmmoKeys.Key(held.Weapon.Caliber, kind), out have) && kind != held.Rounds) continue;
                string why = KindWhy(h, kind);
                m.Rows.Add(new BattleView.AmmoMenuRow
                {
                    Label = Loc.T("nightrun.battle.ammo_row_label", AmmoKeys.Name(kind), AmmoHave(held, kind)),
                    Usable = why == null,
                    OnClick = () => ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("路线图换子弹 " + kind, () => PickKind(h, kind)); ProbeLog.Flush(); }),
                });
                m.RowTips.Add(why);
            }
            return m;
        }


        public static string DevAmmoPanelRows()
        {
            if (_ammoHand < 0 || _state == null) return "";
            HeldItem held = _state.Hand(_ammoHand);
            var parts = new List<string>();
            for (int k = 0; k < AmmoKeys.Count; k++)
            {
                int have;
                if (!_state.Ammo.TryGetValue(AmmoKeys.Key(held.Weapon.Caliber, (AmmoKind)k), out have) && (AmmoKind)k != held.Rounds) continue;
                parts.Add(Loc.T("nightrun.battle.ammo_row_label", AmmoKeys.Name((AmmoKind)k), AmmoHave(held, (AmmoKind)k)) + (KindWhy(_ammoHand, (AmmoKind)k) == null ? " 亮" : " 暗"));
            }
            return string.Join("　", parts.ToArray());
        }


        public static void DevToggleAmmoPanel(int h) { ToggleAmmoPanel(h); }


        public static bool DevPickKind(AmmoKind kind) { if (_ammoHand < 0) return false; PickKind(_ammoHand, kind); return true; }


        public static void DevHandReloadBtn(int h) { ServiceHandBetweenRooms(h, "换弹按钮（开发）"); }






        private static string GunLine(HeldItem held)
        {
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return "";
            string damage = GameBridge.GunDamageText(held.Weapon, Config);
            if (held.Weapon.Cell)
            {

                int cells = BattleView.SpareCells(_state != null ? _state.Cells : null);
                string type = BattleView.CellShort(held.Cap > 0 ? held.CellType : -1);
                return held.Jammed ? Loc.T("nightrun.run.gun_line_cell_jam", held.Loaded, held.Capacity, type, cells, damage)
                                   : Loc.T("nightrun.run.gun_line_cell", held.Loaded, held.Capacity, type, cells, damage);
            }
            int spare = AmmoKeys.Total(_state != null ? _state.Ammo : null, held.Weapon.Caliber);

            return held.Jammed
                ? Loc.T("nightrun.run.gun_line_jam", held.Loaded, held.Weapon.Magazine, BattleView.AmmoShort(held.Rounds), spare, damage)
                : Loc.T("nightrun.run.gun_line", held.Loaded, held.Weapon.Magazine, BattleView.AmmoShort(held.Rounds), spare, damage);
        }


        public static string DevHandLine(int hand)
        {
            int index = _carried == null ? -1 : hand == 0 ? _carried.Left : _carried.Right;
            if (index < 0) return "";
            HandOption o = _carried.Options[index];
            return o.IsGun ? GunLine(o.Held) : o.Detail;
        }


        public static string DevHandStatus(int hand)
        {
            if (_carried == null || _state == null) return "";
            int index = hand == 0 ? _carried.Left : _carried.Right;
            if (index < 0) return TwoHands.Blocked(new[] { _state.Left, _state.Right }, hand) ? "双手持握" : "空";
            return _carried.Options[index].Name;
        }


        public static GameItem DevOneHandItem()
        {
            if (_carried == null) return null;
            for (int i = 0; i < _carried.Options.Count; i++)
            {
                HandOption o = _carried.Options[i];
                if (o.Item != null && i != _carried.Right && !TwoHands.Of(o.Held)) return o.Item;
            }
            return null;
        }


        public static void DevShowRoute() { if (_route != null && _state != null && !Fighting) ShowRoute(); }


        public static string DevNote { get { return _note; } }
    }
}
