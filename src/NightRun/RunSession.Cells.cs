using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        private static string CellKindWhy(int h, int type)
        {
            HeldItem held = _state.Hand(h);
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return Loc.T("nightrun.battle.no_gun_in_hand");
            string why;
            if (_state.ReloadCell(h, true, type, true, out why)) return null;
            if (EnergyCells.CountOf(_state.Cells, type) <= 0) return Loc.T("nightrun.battle.no_ammo_kind", GameBridge.CellName(type));
            if (held.CellType == type && held.Full) return Loc.T("nightrun.battle.cell_already", GameBridge.CellName(type));
            return Loc.T("nightrun.battle.reload_fail");
        }

        private static RouteAmmoMenu CellMenuSpec(int h, HeldItem held)
        {
            Action close = () => { _ammoHand = -1; ShowRoute(); };
            var m = new RouteAmmoMenu { Title = Loc.T("nightrun.battle.cell_menu_title", FreeWord()), Hand = h, OnClose = close };
            foreach (int t in BattleView.CellTypesListed(held, _state.Cells))
            {
                int type = t;
                string why = CellKindWhy(h, type);
                m.Rows.Add(new BattleView.AmmoMenuRow
                {
                    Label = Loc.T("nightrun.battle.ammo_row_label", GameBridge.CellName(type), EnergyCells.CountOf(_state.Cells, type)),
                    Usable = why == null,
                    OnClick = () => ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("路线图换电池 " + type, () => PickCellBetween(h, type)); ProbeLog.Flush(); }),
                });
                m.RowTips.Add(why);
            }
            return m;
        }


        private static void PickCellBetween(int h, int type)
        {
            if (_route == null || _state == null || Fighting) return;
            ResyncRouteCells();
            string why = CellKindWhy(h, type);
            if (why != null) { _note = why; ShowRoute(); return; }
            HeldItem held = _state.Hand(h);
            int oldLoaded = held != null ? held.Loaded : 0;
            int cellAt = CellPickFor(held, true, type);

            string noRoom = cellAt >= 0 ? GameBridge.CellNoRoom(_carried, h, cellAt) : null;
            if (noRoom != null) { _note = noRoom; ShowRoute(); return; }
            if (!_state.ReloadCell(h, true, type, false, out why)) { _note = Loc.T("nightrun.battle.reload_fail"); ShowRoute(); return; }
            _note = SettleReload(h, held, oldLoaded, cellAt, 0, held.Rounds);
            _carried.StoreHands(_state);
            _ammoHand = -1;
            ProbeLog.Line("[路线] 换电池：" + (h == 0 ? "左手" : "右手") + " " + GameBridge.CellName(type) + " " + _note);
            ShowRoute();
        }
    }
}
