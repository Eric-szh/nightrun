using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {



        private static void SelectHand(int hand)
        {
            if (_b == null || _b.IsOver) return;

            if (_b.MyHandBlocked(hand)) { _hint = TwoHandTip(); Refresh(false); return; }
            _hand = hand;
            _hint = "";
            Refresh(false);
        }





        private static void ServiceHand(int hand)
        {
            if (_b == null || _b.IsOver) return;
            string why;
            if (hand < 0)
            {
                foreach (int h in new[] { _hand, 1 - _hand })
                    if (CanDo(BattleAction.Reload(h), out why)) { Do(BattleAction.Reload(h), ""); return; }
                _hint = _b.MyAnyJammed ? Loc.T("nightrun.battle.jam_service_hint")
                            : Loc.T("nightrun.battle.reload_fail_any");
                Refresh(false);
                return;
            }

            if (_b.UnderReloadDue(hand) && CanDo(BattleAction.Reload(hand), out why)) { Do(BattleAction.Reload(hand), ""); return; }
            if (CanDo(BattleAction.ClearJam(hand), out why)) { Do(BattleAction.ClearJam(hand), ""); return; }
            if (CanDo(BattleAction.Reload(hand), out why)) { Do(BattleAction.Reload(hand), ""); return; }
            HeldItem it = _b.MyHand(hand);
            _hint = it == null || it.Weapon == null || !it.Weapon.IsGun ? Loc.T("nightrun.battle.no_gun_in_hand")
                  : _b.MyApShort(it.Jammed ? _b.ClearJamCost(it.Weapon) : _b.ReloadCostOf(it.Weapon))
                      ? Loc.T("nightrun.battle.ap_need", it.Jammed ? _b.ClearJamCost(it.Weapon) : _b.ReloadCostOf(it.Weapon))
                  : Loc.T("nightrun.battle.no_service_needed");
            Refresh(false);
        }


        private static string TwoHandGunName()
        {
            int h = _b == null ? -1 : _b.MyTwoHandHolder;
            string name = h < 0 || _carried == null ? null : h == 0 ? _carried.LeftName : _carried.RightName;
            return string.IsNullOrEmpty(name) ? Loc.T("nightrun.battle.this_weapon") : name;
        }


        private static string SmgHandTip(int hand)
        {
            HeldItem held = _b != null && hand >= 0 && hand < _b.MyHandCount ? _b.MyHand(hand) : null;
            if (held == null || held.Weapon == null || !held.Weapon.Smg) return null;
            return Loc.TN("nightrun.skill.hand_smg_tip", _b.Cfg.SuppressCellsPerLayer, _b.Cfg.SuppressCellsPerLayer);
        }


        private static string TwoHandTip()
        {
            return Loc.T("nightrun.battle.two_hand_tip", TwoHandGunName());
        }


        internal static int DevHand { get { return _hand; } }


        internal static string DevTwoHandTip { get { return _b == null ? "" : TwoHandTip(); } }

        private static readonly Func<string>[] _handTip = new Func<string>[2];


        internal static void DevHoverHand(int h)
        {
            if (_b == null || h < 0 || h > 1 || _handTip[h] == null) return;
            _btnTip = _handTip[h];
            Refresh(false);
        }


        internal static int DevClickHand(int h) { SelectHand(h); return _hand; }


        internal static void GearHint(string hint)
        {
            if (_b == null || _b.IsOver) return;
            Toast.Bad(hint);
        }


        internal static bool CanEquip(int hand, HeldItem held)
        {
            string why;
            if (_b == null || _b.IsOver) return false;
            if (CanDo(BattleAction.Equip(hand, held), out why)) return true;



            if (why == "twohand") GearHint(Loc.T("nightrun.battle.gear_two_hand", TwoHandGunName()));
            if (why == "ap")
            {
                GearHint(Loc.T("nightrun.battle.equip_ap", _b.EquipCost(held)));
            }
            return false;
        }





        internal static bool CanInsertCell(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return false;
            string why;
            if (CanDo(BattleAction.CellIn(hand), out why)) return true;
            if (why == "ap")
            {
                int cost = _b.ReloadCostIn(hand);
                GearHint(Loc.T("nightrun.battle.reload_ap", cost, _b.MyApLack(cost)));
            }
            return false;
        }


        internal static bool CanPayCellIn(int hand) { return CanInsertCell(hand); }





        internal static void PayCellIn(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (!RecApply(BattleAction.CellIn(hand))) { ProbeLog.Line("!! [电池] 插电池扣行动点没成（手 " + hand + "）"); return; }
            _hint = "";
            ProbeLog.Line("[电池] 插电池扣了换弹的行动点：手 " + hand + "，还剩 " + _b.MyAp + " 点");
            ModHelper.Delay(NightRunMod.Id, 0.01f, () => ProbeLog.Try("插电池后记录", () =>
            {
                if (_b == null || _playing) return;
                StartPlayback();
                if (!_playing) Refresh(false);
            }));
        }


        internal static void Equip(int hand, HeldItem held)
        {
            if (_b == null || _b.IsOver) return;
            int cost = _b.EquipCost(held);
            bool toolbox = held != null && _b.ToolboxFree(held);
            RecApply(BattleAction.Equip(hand, held));
            _hint = held == null ? "" : toolbox ? Loc.T("nightrun.skill.equip_done_toolbox") : Loc.T("nightrun.battle.equip_done", cost);
        }






        internal static string GunMenuLabel(GameItem item)
        {
            if (_b == null || _b.IsOver || _carried == null || item == null) return null;
            int hand = _carried.HandHolding(item);
            if (hand < 0) return null;
            HeldItem held = _b.MyHand(hand);
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return null;
            return held.Jammed ? Loc.T("nightrun.battle.clear_jam") : Loc.T("nightrun.battle.btn_reload");
        }





        internal static bool UseGun(GameItem item)
        {
            if (_b == null || _b.IsOver || _carried == null) return false;
            int hand = _carried.HandHolding(item);
            if (hand < 0)
            {
                _hint = Loc.T("nightrun.battle.gun_not_in_hand");
                Refresh(false);
                return false;
            }
            int before = _b.Events.Count;
            ServiceHand(hand);
            return _b != null && _b.Events.Count > before;
        }




        private static void HandReload(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return;
            ServiceHand(hand);
        }


        private static string CostWord(int cost) { return cost > 0 ? Loc.T("nightrun.battle.cost_ap", cost) : Loc.T("nightrun.battle.cost_free"); }


        private static int ApLack(int cost) { return _b.MyApLack(cost); }




        private static HeldItem GunOf(int hand)
        {
            if (_b == null || hand < 0 || hand >= _b.MyHandCount) return null;
            HeldItem held = _b.MyHand(hand);
            return held != null && held.Weapon != null && (held.Weapon.IsGun || held.Weapon.Zap != ZapKind.None) ? held : null;
        }


        internal static string DevBoltState(int h) { return _btnHandBolt[h] == null || !_btnHandBolt[h].gameObject.activeSelf ? "无" : _btnHandBolt[h].Usable ? "亮" : "暗"; }
        internal static bool DevFireUsable { get { return _btnFire != null && _btnFire.Usable; } }
        internal static bool DevFirePressed { get { return _btnFire != null && _btnFire.Primary; } }
        internal static void DevBoltClick(int h) { BoltClick(h); }

        private static void BoltClick(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return;
            string why;
            if (CanDo(BattleAction.Bolt(hand), out why)) { Do(BattleAction.Bolt(hand), ""); return; }
            if (why == "ap") { _hint = Loc.T("nightrun.battle.ap_need", _b.MyHand(hand).Weapon.BoltCost); Refresh(false); }
        }

        private static string BoltTip(int hand)
        {
            HeldItem held = GunOf(hand);
            return held == null ? null : Loc.T("nightrun.battle.bolt_tip", CostWord(held.Weapon.BoltCost));
        }


        private static bool BoltBlocksFire()
        {
            int gun = GunHand();
            return gun >= 0 && _b.MyHand(gun).NeedsBolt;
        }


        private static string HandReloadTip(int hand)
        {
            HeldItem held = GunOf(hand);
            if (held == null) return Loc.T("nightrun.battle.no_gun_in_hand");
            if (_b.UnderReloadDue(hand))
            {
                int uc = _b.UnderReloadCost;
                return _b.MyApShort(uc) ? Loc.T("nightrun.battle.reload_tip_under_short", CostWord(uc), _b.MyGrenades25, ApLack(uc))
                                         : Loc.T("nightrun.battle.reload_tip_under", CostWord(uc), _b.MyGrenades25);
            }
            if (held.Jammed)
            {
                int c = _b.ClearJamCost(held.Weapon);
                return _b.MyApShort(c) ? Loc.T("nightrun.battle.clear_jam_tip_short", CostWord(c), ApLack(c)) : Loc.T("nightrun.battle.clear_jam_tip", CostWord(c));
            }
            int cost = _b.ReloadCostOf(held.Weapon);
            if (held.Weapon.EatsCells)
            {
                string cwhy;
                CanDo(BattleAction.Reload(hand), out cwhy);
                return CellReloadTip(cwhy, CostWord(cost), ApLack(cost));
            }
            string why;
            if (!CanDo(BattleAction.Reload(hand), out why))
                return why == "full" ? Loc.T("nightrun.battle.reload_tip_full", CostWord(cost))
                     : why == "noammo" ? Loc.T("nightrun.battle.reload_tip_noammo", CostWord(cost))
                     : why == "ap" ? Loc.T("nightrun.battle.reload_tip_short", CostWord(cost), ApLack(cost))
                     : Loc.T("nightrun.battle.reload_tip", CostWord(cost));

            if (held.Loaded > 0 && _b.ReloadRounds(hand) != held.Rounds) return Loc.TN("nightrun.battle.reload_tip_waste", held.Loaded, CostWord(cost), held.Loaded);
            return Loc.T("nightrun.battle.reload_tip", CostWord(cost));
        }


        private static bool HasOtherRounds(int hand)
        {
            HeldItem held = GunOf(hand);
            if (held == null) return false;
            if (held.Weapon.EatsCells) return HasOtherCells(held, _b.MyCells);
            for (int k = 0; k < AmmoKeys.Count; k++)
                if ((AmmoKind)k != held.Rounds && _b.MySpareRounds(held.Weapon.Caliber, (AmmoKind)k) > 0) return true;
            return false;
        }


        private static string HandAmmoTip(int hand)
        {
            HeldItem held = GunOf(hand);
            if (held == null) return Loc.T("nightrun.battle.no_gun_in_hand");
            if (held.Weapon.EatsCells) return HasOtherRounds(hand) ? Loc.T("nightrun.battle.cell_tip", CostWord(_b.ReloadCostOf(held.Weapon))) : Loc.T("nightrun.battle.no_other_cell");
            if (!HasOtherRounds(hand)) return Loc.T("nightrun.battle.no_other_ammo");
            return Loc.T("nightrun.battle.ammo_tip", CostWord(_b.ReloadCostOf(held.Weapon)));
        }





        private static List<AmmoKind> AmmoKindsListed(int hand)
        {
            var list = new List<AmmoKind>();
            HeldItem held = GunOf(hand);
            if (held == null) return list;
            for (int k = 0; k < AmmoKeys.Count; k++)
                if (_b.MyCarriesRounds(held.Weapon.Caliber, (AmmoKind)k) || (AmmoKind)k == held.Rounds) list.Add((AmmoKind)k);
            return list;
        }

        private static int AmmoCount(HeldItem held, AmmoKind kind)
        {
            return held != null ? _b.MySpareRounds(held.Weapon.Caliber, kind) : 0;
        }





        private static string AmmoRowWhy(int hand, AmmoKind kind)
        {
            HeldItem held = GunOf(hand);
            if (held == null) return Loc.T("nightrun.battle.no_gun_in_hand");
            string why;
            if (CanDo(BattleAction.Reload(hand, kind), out why)) return null;
            if (AmmoCount(held, kind) <= 0) return Loc.T("nightrun.battle.no_ammo_kind", AmmoKeys.Name(kind));
            if (held.Rounds == kind && held.Full) return Loc.T("nightrun.battle.ammo_already", AmmoKeys.Name(kind));
            if (why == "ap") return Loc.T("nightrun.battle.reload_ap", _b.ReloadCostOf(held.Weapon), _b.MyApLack(_b.ReloadCostOf(held.Weapon)));
            return Loc.T("nightrun.battle.reload_fail");
        }


        private static string AmmoRowTip(int hand, AmmoKind kind)
        {
            string why = AmmoRowWhy(hand, kind);
            if (why != null) return why;
            HeldItem held = GunOf(hand);

            bool waste = held.Loaded > 0 && kind != held.Rounds;
            string name = AmmoKeys.Name(kind), cost = CostWord(_b.ReloadCostOf(held.Weapon));
            int dmg = kind == AmmoKind.Piercing ? _b.Cfg.ArmorPierceAp : _b.Cfg.NonLethalDamagePct, left = held.Loaded;
            if (kind == AmmoKind.Piercing)
                return waste ? Loc.TN("nightrun.battle.ammo_row_piercing_waste", left, name, cost, dmg, left) : Loc.T("nightrun.battle.ammo_row_piercing", name, cost, dmg, left);
            if (kind == AmmoKind.NonLethal)
                return waste ? Loc.TN("nightrun.battle.ammo_row_nonlethal_waste", left, name, cost, dmg, left) : Loc.T("nightrun.battle.ammo_row_nonlethal", name, cost, dmg, left);
            return waste ? Loc.TN("nightrun.battle.ammo_row_standard_waste", left, name, cost, dmg, left) : Loc.T("nightrun.battle.ammo_row_standard", name, cost, dmg, left);
        }


        private static void ToggleAmmoMenu(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (_menu != null && _ammoMenuHand == hand) { CloseMenu(); Refresh(false); return; }
            ClearPending();
            if (GunOf(hand) == null) { CloseMenu(); _hint = Loc.T("nightrun.battle.no_gun_in_hand"); Refresh(false); return; }
            bool cell = GunOf(hand).Weapon.EatsCells;
            if (!HasOtherRounds(hand)) { CloseMenu(); _hint = Loc.T(cell ? "nightrun.battle.no_other_cell" : "nightrun.battle.no_other_ammo"); Refresh(false); return; }
            if (cell) OpenCellMenu(hand);
            else OpenAmmoMenu(hand);
        }






        private static void OpenAmmoMenu(int hand)
        {
            CloseMenu();
            HeldItem held = GunOf(hand);
            if (_sideRoot == null || held == null) return;
            List<AmmoKind> kinds = AmmoKindsListed(hand);
            string title = Loc.T("nightrun.battle.ammo_menu_title", CostWord(_b.ReloadCostOf(held.Weapon)));
            var rows = new List<AmmoMenuRow>();
            foreach (AmmoKind k in kinds)
            {
                AmmoKind kind = k;
                Func<string> tip = () => AmmoRowTip(hand, kind);
                rows.Add(new AmmoMenuRow
                {
                    Label = Loc.T("nightrun.battle.ammo_row_label", AmmoKeys.Name(kind), AmmoCount(held, kind)),
                    Usable = AmmoRowWhy(hand, kind) == null,
                    OnClick = () => PickAmmo(hand, kind),
                    OnHover = on =>
                    {
                        if (RealInputBlocked) return;
                        if (on) _btnTip = tip;
                        else if (_btnTip == tip) _btnTip = null;
                        Refresh(false);
                    },
                });
            }
            ClickCatcher ammoCatcher;
            RectTransform layer = BuildAmmoMenu(_sideRoot, HandsBottom + 6f, title, rows, () => { CloseMenu(); Refresh(false); }, out ammoCatcher, out _ammoMenuBox);

            ammoCatcher.SkipPassThrough = go => _ammoMenuHand >= 0 && go.GetComponent<UiButton>() == _btnHandAmmo[_ammoMenuHand];
            _menu = layer.gameObject;
            _menuRect = null;
            _ammoMenuHand = hand;
            _hint = "";
            ProbeLog.Line("[战斗] 换子弹菜单：" + (hand == 0 ? "左手" : "右手") + "，" + kinds.Count + " 种");
            Refresh(false);
        }


        internal sealed class AmmoMenuRow
        {
            public string Label;
            public bool Usable = true;
            public Action OnClick;
            public Action<bool> OnHover;
            public RectTransform Rect;
        }






        internal static RectTransform BuildAmmoMenu(RectTransform side, float top, string title, List<AmmoMenuRow> rows, Action onClose, out ClickCatcher catcher, out RectTransform box)
        {
            const float rowH = 38f, pad = 6f, titleH = 26f, titleSize = 15f, labelSize = 18f;
            float infoW = SideCol.W, infoH = SideCol.H;
            float titleW = 0f;
            foreach (char ch in title) titleW += ch < 0x2E80 ? 0.6f : 1f;

            float rowTextW = 0f;
            foreach (AmmoMenuRow r in rows)
            {
                float lw = 0f;
                foreach (char ch in r.Label) lw += ch < 0x2E80 ? 0.6f : 1f;
                rowTextW = Mathf.Max(rowTextW, lw);
            }
            float w = Mathf.Min(infoW - 4f, Mathf.Max(200f, Mathf.Max(Mathf.Ceil(titleW * titleSize) + 24f, Mathf.Ceil(rowTextW * labelSize) + 2f * pad + 20f)));
            float h = titleH + (rows.Count + 1) * (rowH + pad) + pad;
            float x = Mathf.Round(infoW - 2f - w), y = Mathf.Round(top);

            RectTransform layer = Ui.Rect(side, "ammo_menu", 0f, 0f, infoW, infoH);
            layer.SetAsLastSibling();
            Image back = Ui.Box(layer, -3000f, -3000f, infoW + 6000f, infoH + 6000f, new Color(0f, 0f, 0f, 0f), true);
            catcher = back.gameObject.AddComponent<ClickCatcher>();
            catcher.OnClick = onClose;
            box = Ui.Rect(layer, "menu", x, y, w, h);
            Ui.Box(box, -2f, -2f, w + 4f, h + 4f, Ui.Cyan, true);
            Ui.Box(box, 0f, 0f, w, h, Ui.Panel, true);
            Ui.Text(box, 8f, 2f, w - 12f, titleH, titleSize, TextAlignmentOptions.Left, Ui.Dim, title).enableWordWrapping = false;
            float ry = titleH;
            foreach (AmmoMenuRow r in rows)
            {
                UiButton rb = Ui.Button(box, pad, ry, w - 2f * pad, rowH, r.Label, labelSize, r.OnClick);
                if (!r.Usable) rb.Set(null, false, false);
                rb.OnHover = r.OnHover;
                r.Rect = rb.GetComponent<RectTransform>();
                ry += rowH + pad;
            }
            Ui.Button(box, pad, ry, w - 2f * pad, rowH, Loc.T("nightrun.common.cancel"), labelSize, onClose);
            return layer;
        }


        private static void PickAmmo(int hand, AmmoKind kind)
        {
            if (_b == null || _b.IsOver || _playing) return;
            string why = AmmoRowWhy(hand, kind);
            if (why != null) { _hint = why; Refresh(false); return; }
            Do(BattleAction.Reload(hand, kind), Loc.T("nightrun.battle.reload_fail"));
        }


        private static void DrawHandButtons()
        {
            for (int h = 0; h < 2; h++)
            {
                if (_btnHand[h] == null || _btnHandReload[h] == null || _btnHandAmmo[h] == null) continue;
                HeldItem held = GunOf(h);
                bool gun = held != null;
                _btnHandReload[h].gameObject.SetActive(gun);
                _btnHandAmmo[h].gameObject.SetActive(gun);
                bool modeBtn = gun && held.Weapon.HasModes && _btnHandMode[h] != null;
                if (_btnHandMode[h] != null) _btnHandMode[h].gameObject.SetActive(modeBtn);
                bool boltBtn = gun && held.Weapon.BoltCost > 0;
                _btnHandBolt[h].gameObject.SetActive(boltBtn);
                LayoutHandBlock(_btnHand[h], gun, _handW, (modeBtn ? 1 : 0) + (boltBtn ? 1 : 0));
                DrawKickCells(h);
                if (boltBtn)
                {

                    RectTransform br = (RectTransform)_btnHandBolt[h].transform, rr = (RectTransform)_btnHandReload[h].transform;
                    br.anchoredPosition = new Vector2(rr.anchoredPosition.x - (modeBtn ? 2 : 1) * (HandModeW + 2f), br.anchoredPosition.y);
                    string bwhy;
                    _btnHandBolt[h].Set(null, !_b.IsOver && CanDo(BattleAction.Bolt(h), out bwhy), false);
                }
                if (modeBtn) _btnHandMode[h].Set(ModeLabel(held.Weapon), !_b.IsOver && (held.Weapon.Barrels == 0 || CanDo(BattleAction.SwitchMode(h), out _)), false);
                if (!gun) continue;
                string why;
                bool canReload = CanDo(BattleAction.ClearJam(h), out why) || CanDo(BattleAction.Reload(h), out why);
                if (_btnHandReload[h].Icon != null)
                {
                    Sprite s = Art.Get(held.Jammed && !_b.UnderReloadDue(h) ? "nr_icon_reload_jam_s" : "nr_icon_reload_s");
                    if (s != null) _btnHandReload[h].Icon.sprite = s;
                }
                _btnHandReload[h].Set(null, !_b.IsOver && canReload, false);
                _btnHandAmmo[h].Set(null, !_b.IsOver && HasOtherRounds(h), _menu != null && _ammoMenuHand == h);
            }
        }
    }
}
