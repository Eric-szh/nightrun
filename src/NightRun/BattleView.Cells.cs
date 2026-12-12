using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class BattleView
    {

        internal static int SpareCells(List<CellCharge> cells) { return cells == null ? 0 : cells.Count; }





        internal static string CellHandText(string name, HeldItem held, List<CellCharge> cells)
        {
            string type = CellShort(held.Cap > 0 ? held.CellType : -1);

            if (held.Weapon != null && held.Weapon.Zap != ZapKind.None)
            {
                int spare = 0;
                if (cells != null) foreach (CellCharge c in cells) if (EnergyCells.UsesFor(c, held) > 0) spare++;
                return Loc.T("nightrun.battle.hand_zap", name, held.Loaded, held.Capacity, type, spare);
            }
            return held.Jammed ? Loc.T("nightrun.battle.hand_gun_cell_jammed", name, held.Loaded, held.Capacity, type, SpareCells(cells))
                               : Loc.T("nightrun.battle.hand_gun_cell", name, held.Loaded, held.Capacity, type, SpareCells(cells));
        }






        internal static string CellShort(int type)
        {
            if (type < 0 || type >= EnergyCells.Count) return Loc.T("nightrun.battle.cell_none");
            switch (EnergyCells.Ids[type])
            {
                case "energy_credit_ext": return Loc.T("nightrun.battle.cell_short_energy_credit_ext");
                case "energy_credit_breeder": return Loc.T("nightrun.battle.cell_short_energy_credit_breeder");
                case "energy_credit_dis": return Loc.T("nightrun.battle.cell_short_energy_credit_dis");
                default: return Loc.T("nightrun.battle.cell_short_energy_credit");
            }
        }





        internal static float DevHandFontSize(int h, string text = null)
        {
            if (_btnHand == null || _btnHand[h] == null || _btnHand[h].Label == null) return -1f;
            TMPro.TextMeshProUGUI lab = _btnHand[h].Label;
            if (text == null) { lab.ForceMeshUpdate(); return lab.fontSize; }
            string was = lab.text;
            lab.text = text;
            lab.ForceMeshUpdate();
            float size = lab.fontSize;
            lab.text = was;
            lab.ForceMeshUpdate();
            return size;
        }


        internal static string AmmoShort(AmmoKind k)
        {
            switch (k)
            {
                case AmmoKind.Piercing: return Loc.T("nightrun.term.ammo_short_piercing");
                case AmmoKind.NonLethal: return Loc.T("nightrun.term.ammo_short_nonlethal");
                case AmmoKind.Airburst: return Loc.T("nightrun.term.ammo_short_airburst");
                default: return Loc.T("nightrun.term.ammo_short_standard");
            }
        }


        internal static string GrenadeShort(AmmoKind k)
        {
            switch (k)
            {
                case AmmoKind.Piercing: return Loc.T("nightrun.term.grenade_short_piercing");
                case AmmoKind.NonLethal: return Loc.T("nightrun.term.grenade_short_nonlethal");
                case AmmoKind.Airburst: return Loc.T("nightrun.term.grenade_short_airburst");
                default: return Loc.T("nightrun.term.grenade_short_standard");
            }
        }


        internal static string CellReloadTip(string why, string costWord, int lack)
        {
            return why == "full" ? Loc.T("nightrun.battle.reload_tip_cell_full", costWord)
                 : why == "noammo" ? Loc.T("nightrun.battle.reload_tip_cell_noammo", costWord)
                 : why == "ap" ? Loc.T("nightrun.battle.reload_tip_cell_short", costWord, lack)
                 : Loc.T("nightrun.battle.reload_tip_cell", costWord);
        }


        internal static bool HasOtherCells(HeldItem held, List<CellCharge> cells)
        {
            int now = held != null && held.Cap > 0 ? held.CellType : -1;
            for (int t = 0; t < EnergyCells.Count; t++) if (t != now && EnergyCells.CountUsable(cells, t, held) > 0) return true;
            return false;
        }


        internal static List<int> CellTypesListed(HeldItem held, List<CellCharge> cells)
        {
            var list = new List<int>();
            int now = held != null && held.Cap > 0 ? held.CellType : -1;
            for (int t = 0; t < EnergyCells.Count; t++) if (t == now || EnergyCells.CountUsable(cells, t, held) > 0) list.Add(t);
            return list;
        }


        private static string CellRowWhy(int hand, int type)
        {
            HeldItem held = GunOf(hand);
            if (held == null) return Loc.T("nightrun.battle.no_gun_in_hand");
            string why;
            if (CanDo(BattleAction.ReloadCell(hand, type), out why)) return null;
            if (EnergyCells.CountUsable(_b.MyCells, type, held) <= 0) return Loc.T("nightrun.battle.no_ammo_kind", GameBridge.CellName(type));
            if (held.CellType == type && held.Full) return Loc.T("nightrun.battle.cell_already", GameBridge.CellName(type));
            if (why == "ap") return Loc.T("nightrun.battle.reload_ap", _b.ReloadCostOf(held.Weapon), _b.MyApLack(_b.ReloadCostOf(held.Weapon)));
            return Loc.T("nightrun.battle.reload_fail");
        }


        private static string CellRowTip(int hand, int type)
        {
            string why = CellRowWhy(hand, type);
            if (why != null) return why;
            HeldItem held = GunOf(hand);
            int at = EnergyCells.Choose(_b.MyCells, held, true, type);
            int shots = at >= 0 ? EnergyCells.UsesFor(_b.MyCells[at], held) : 0;
            return Loc.TN("nightrun.battle.cell_row", shots, GameBridge.CellName(type), CostWord(_b.ReloadCostOf(held.Weapon)), shots);
        }


        private static void OpenCellMenu(int hand)
        {
            CloseMenu();
            HeldItem held = GunOf(hand);
            if (_sideRoot == null || held == null) return;
            List<int> types = CellTypesListed(held, _b.MyCells);
            string title = Loc.T("nightrun.battle.cell_menu_title", CostWord(_b.ReloadCostOf(held.Weapon)));
            var rows = new List<AmmoMenuRow>();
            foreach (int t in types)
            {
                int type = t;
                Func<string> tip = () => CellRowTip(hand, type);
                rows.Add(new AmmoMenuRow
                {
                    Label = Loc.T("nightrun.battle.ammo_row_label", GameBridge.CellName(type), EnergyCells.CountUsable(_b.MyCells, type, held)),
                    Usable = CellRowWhy(hand, type) == null,
                    OnClick = () => PickCellType(hand, type),
                    OnHover = on =>
                    {
                        if (RealInputBlocked) return;
                        if (on) _btnTip = tip;
                        else if (_btnTip == tip) _btnTip = null;
                        Refresh(false);
                    },
                });
            }
            ClickCatcher catcher;
            UnityEngine.RectTransform layer = BuildAmmoMenu(_sideRoot, HandsBottom + 6f, title, rows, () => { CloseMenu(); Refresh(false); }, out catcher, out _ammoMenuBox);
            catcher.SkipPassThrough = go => _ammoMenuHand >= 0 && go.GetComponent<UiButton>() == _btnHandAmmo[_ammoMenuHand];
            _menu = layer.gameObject;
            _menuRect = null;
            _ammoMenuHand = hand;
            _hint = "";
            ProbeLog.Line("[战斗] 换电池菜单：" + (hand == 0 ? "左手" : "右手") + "，" + types.Count + " 种");
            Refresh(false);
        }


        internal static string DevCellMenuRows
        {
            get
            {
                if (_menu == null || _ammoMenuHand < 0 || _b == null) return "";
                HeldItem held = GunOf(_ammoMenuHand);
                if (held == null || held.Weapon == null || !held.Weapon.EatsCells) return "";
                var parts = new List<string>();
                foreach (int t in CellTypesListed(held, _b.MyCells))
                    parts.Add(GameBridge.CellName(t) + " ×" + EnergyCells.CountOf(_b.MyCells, t) + (CellRowWhy(_ammoMenuHand, t) == null ? " 亮" : " 暗"));
                return string.Join("，", parts.ToArray());
            }
        }


        internal static bool DevPickCell(int type)
        {
            if (_menu == null || _ammoMenuHand < 0) return false;
            PickCellType(_ammoMenuHand, type);
            return true;
        }


        private static void PickCellType(int hand, int type)
        {
            if (_b == null || _b.IsOver || _playing) return;
            string why = CellRowWhy(hand, type);
            if (why != null) { _hint = why; Refresh(false); return; }
            Do(BattleAction.ReloadCell(hand, type), Loc.T("nightrun.battle.reload_fail"));
        }
    }
}
