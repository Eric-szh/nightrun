using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class BattleView
    {



        private const float UnderRowH = 34f, UnderBtnH = 24f, UnderKindW = 98f, UnderLoadW = 54f;

        private static readonly RectTransform[] _underRow = new RectTransform[2];
        private static readonly TextMeshProUGUI[] _underCount = new TextMeshProUGUI[2];
        private static readonly UiButton[] _btnUnderKind = new UiButton[2], _btnUnderLoad = new UiButton[2];
        private static readonly AmmoKind?[] _underPick = new AmmoKind?[2];
        private static int _underMenuHand = -1;

        private static bool HasUnderRow(HeldItem held) { return held != null && held.Weapon != null && held.Weapon.CanUnder; }

        private static void BuildUnderRow(RectTransform side, int hand, float top)
        {
            float x = HandWordW - 2f, w = SideCol.W - x - 4f;
            RectTransform row = Ui.Rect(side, "under_" + hand, x, top, w, UnderRowH);
            Ui.Box(row, 0f, 0f, w, UnderRowH, Ui.PanelDark);
            Ui.Frame(row, 0f, 0f, w, UnderRowH, 2f, Ui.Cyan);
            Ui.Text(row, 8f, 0f, 40f, UnderRowH, 15f, TextAlignmentOptions.Left, Ui.Cyan, Loc.T("nightrun.battle.under_title")).enableWordWrapping = false;
            _underCount[hand] = Ui.Text(row, 50f, 0f, 36f, UnderRowH, 13f, TextAlignmentOptions.Left, Ui.Ink);
            float y = (UnderRowH - UnderBtnH) / 2f, lx = w - 6f - UnderLoadW;
            _btnUnderKind[hand] = Ui.Button(row, lx - 6f - UnderKindW, y, UnderKindW, UnderBtnH, "", 14f, () => ToggleUnderMenu(hand));
            _btnUnderLoad[hand] = Ui.Button(row, lx, y, UnderLoadW, UnderBtnH, Loc.T("nightrun.battle.under_load"), 14f, () => UnderLoadClick(hand));
            _btnUnderKind[hand].Label.enableWordWrapping = false;
            _btnUnderKind[hand].Label.enableAutoSizing = true;
            _btnUnderKind[hand].Label.fontSizeMin = 10f;
            _btnUnderKind[hand].Label.fontSizeMax = 14f;
            _btnUnderKind[hand].DevName = Loc.T("nightrun.battle.under_menu_title");
            _btnUnderLoad[hand].DevName = Loc.T("nightrun.battle.under_load");
            HoverTip(_btnUnderKind[hand], () => UnderKindTip(hand));
            HoverTip(_btnUnderLoad[hand], () => UnderLoadTip(hand));
            HoldWhilePlaying(_btnUnderKind[hand], _btnUnderLoad[hand]);
            row.gameObject.SetActive(false);
            _underRow[hand] = row;
            _underPick[hand] = null;
        }

        private static void HoverTip(UiButton b, Func<string> tip)
        {
            b.OnHover = on =>
            {
                if (RealInputBlocked) return;
                if (on) _btnTip = tip;
                else if (_btnTip == tip) _btnTip = null;
                Refresh(false);
            };
        }

        private static void MoveUnderRow(int h, float top)
        {
            if (_underRow[h] != null) _underRow[h].anchoredPosition = new Vector2(_underRow[h].anchoredPosition.x, -top);
        }


        private static AmmoKind UnderChoice(int hand)
        {
            AmmoKind? picked = _underPick[hand];
            if (picked.HasValue && _b.MyGrenades25Of(picked.Value) > 0) return picked.Value;
            AmmoKind kind;
            return _b.UnderReloadKind(hand, out kind) ? kind : _b.MyUnderKind(hand);
        }

        private static void DrawUnderRow(int h)
        {
            if (_underRow[h] == null) return;
            HeldItem held = GunOf(h);
            bool show = HasUnderRow(held);
            _underRow[h].gameObject.SetActive(show);
            if (!show) return;
            bool loaded = held.Weapon.UnderLoaded > 0;
            AmmoKind kind = loaded ? held.Weapon.UnderKind : UnderChoice(h);
            _underCount[h].text = Loc.T("nightrun.battle.under_count", held.Weapon.UnderLoaded);
            _btnUnderKind[h].Set(loaded ? GrenadeShort(kind) : Loc.T("nightrun.battle.ammo_row_label", GrenadeShort(kind), _b.MyGrenades25Of(kind)),
                !_b.IsOver && !loaded && _b.MyGrenades25 > 0, _menu != null && _underMenuHand == h);
            string why;
            _btnUnderLoad[h].Set(null, !_b.IsOver && CanDo(BattleAction.UnderReload(h, kind), out why), false);
        }

        private static string UnderKindTip(int hand)
        {
            HeldItem held = GunOf(hand);
            if (!HasUnderRow(held)) return Loc.T("nightrun.battle.no_gun_in_hand");
            return BtnTip(Loc.T("nightrun.battle.under_kind_tip", CostWord(0)), UnderWhy(held));
        }


        private static string UnderWhy(HeldItem held)
        {
            return held.Weapon.UnderLoaded > 0 ? Loc.T("nightrun.battle.under_loaded_tip", GrenadeShort(held.Weapon.UnderKind)) : _b.MyGrenades25 > 0 ? null : Loc.T("nightrun.battle.under_none_tip");
        }

        private static string UnderLoadTip(int hand)
        {
            HeldItem held = GunOf(hand);
            if (!HasUnderRow(held)) return UnderKindTip(hand);
            AmmoKind kind = UnderChoice(hand);
            int cost = _b.UnderReloadCost, have = _b.MyGrenades25Of(kind);
            string why = UnderWhy(held);
            if (why == null && PlayScreen.Asked.Quote(Mine(BattleAction.UnderReload(hand, kind))).ShortOfAp) why = Loc.T("nightrun.battle.reload_tip_short", ApLack(cost));
            return BtnTip(Loc.T("nightrun.battle.reload_tip_under", CostWord(cost), GrenadeShort(kind), have), why);
        }

        private static void UnderLoadClick(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (!HasUnderRow(GunOf(hand))) return;
            AmmoKind kind = UnderChoice(hand);
            string why;
            if (CanDo(BattleAction.UnderReload(hand, kind), out why)) { Do(BattleAction.UnderReload(hand, kind), ""); return; }
            _hint = UnderLoadTip(hand);
            Refresh(false);
        }


        private static void ToggleUnderMenu(int hand)
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (_menu != null && _underMenuHand == hand) { CloseMenu(); Refresh(false); return; }
            ClearPending();
            CloseMenu();
            HeldItem held = GunOf(hand);
            if (_sideRoot == null || !HasUnderRow(held)) return;
            if (held.Weapon.UnderLoaded > 0 || _b.MyGrenades25 <= 0) { _hint = UnderKindTip(hand); Refresh(false); return; }
            var rows = new List<AmmoMenuRow>();
            for (int k = 0; k < AmmoKeys.Count; k++)
            {
                AmmoKind kind = (AmmoKind)k;
                int have = _b.MyGrenades25Of(kind);
                rows.Add(new AmmoMenuRow
                {
                    Label = Loc.T("nightrun.battle.ammo_row_label", GrenadeShort(kind), have),
                    Usable = have > 0,
                    OnClick = () => PickUnder(hand, kind),
                });
            }
            ClickCatcher catcher;
            RectTransform layer = BuildAmmoMenu(_sideRoot, HandsBottom + 6f, Loc.T("nightrun.battle.under_menu_title"), rows, () => { CloseMenu(); Refresh(false); }, out catcher, out _ammoMenuBox);
            catcher.SkipPassThrough = go => _underMenuHand >= 0 && go.GetComponent<UiButton>() == _btnUnderKind[_underMenuHand];
            _menu = layer.gameObject;
            _menuRect = null;
            _underMenuHand = hand;
            _hint = "";
            Refresh(false);
        }

        private static void PickUnder(int hand, AmmoKind kind)
        {
            if (_b == null || _b.IsOver || _playing || _b.MyGrenades25Of(kind) <= 0) return;
            _underPick[hand] = kind;
            CloseMenu();
            Refresh(false);
        }


        internal static string DevUnderRow(int h)
        {
            if (_underRow[h] == null || !_underRow[h].gameObject.activeSelf) return "无";
            return System.Text.RegularExpressions.Regex.Replace(_underCount[h].text + " " + _btnUnderKind[h].Label.text, "<[^>]+>", "")
                + (_btnUnderKind[h].Usable ? " 弹种亮" : " 弹种暗") + (_btnUnderLoad[h].Usable ? " 装填亮" : " 装填暗");
        }


        internal static void DevUnderLoad(int h) { if (_playing) FinishPlayback(); UnderLoadClick(h); }
        internal static void DevUnderMenu(int h) { if (_playing) FinishPlayback(); ToggleUnderMenu(h); }
        internal static void DevUnderPick(int h, AmmoKind kind) { PickUnder(h, kind); }
    }
}
