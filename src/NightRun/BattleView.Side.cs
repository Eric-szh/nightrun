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



        private static int ShownHp(Unit u)
        {
            int h;
            return _playing && _visHp.TryGetValue(u.Id, out h) ? h : u.Hp;
        }



        private static int ShownTemp(Unit u)
        {
            int t;
            return _playing && _visTemp.TryGetValue(u.Id, out t) ? t : Battle.ArmorTempOf(u);
        }

        private static void DrawSide(Unit p)
        {
            int hp = ShownHp(p), temp = ShownTemp(p);

            SetHpBar(_hpBar, hp, temp, hp <= 30 ? MachineryStyle.PROGRESS_FILL_DANGER : hp <= 60 ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL);
            _hpText.text = temp > 0 ? hp + " +" + temp : hp + "/" + p.MaxHp;
            if (_arBar != null)
            {
                int ar;
                if (!(_playing && _visAr.TryGetValue(p.Id, out ar))) ar = _b.MyArmorDur;
                SetBar(_arBar, ar, Ui.Cyan);
                _arText.text = ar + "/" + _b.MyArmorMax;
            }
            bool extra = p.AP > _b.Cfg.ActionPoints;
            SetBar(_apBar, p.AP, extra ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL);
            if (_apExtra != null) _apExtra.text = extra ? "<b>+" + (p.AP - _b.Cfg.ActionPoints) + "</b>" : "";
            MeBarSet(p);


            SideCol.SetRows(new[] { _fedBar, _waterBar, _painBar, _stamBar }, new[] { _fedText, _waterText, _painText, _stamText }, p.Needs, p.Pain, p.Stamina, _b.Cfg, _b.StaminaCap);
            LayoutHandRows();
            DrawChips();



            if (TwoHands.Blocked(p.Hands, _hand)) _hand = 1 - _hand;
            for (int h = 0; h < 2; h++)
                if (_btnHand[h] != null)
                {
                    bool held2 = TwoHands.Blocked(p.Hands, h);

                    _btnHand[h].Set(held2 ? Loc.T("nightrun.battle.hand_two", TwoHandGunName())
                                          : HandText(h, h == 0 ? _carried.LeftName : _carried.RightName),
                        !held2, h == _hand);
                    if (_handWord[h] != null) _handWord[h].color = _btnHand[h].Label.color;
                }
            DrawHandButtons();
        }









        internal static string CritLine(int permille, int style, int composure)
        {
            return Loc.T("nightrun.battle.row_crit", GunPanel.Pct1(permille), style, composure, (_b.Cfg.CritDamagePct / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        }


        private static bool ShowsCrit(ShotPreview v) { return v.CritStyle > 0 && !v.CritImmune; }


        internal static string CareTierName(int care, RulesConfig cfg)
        {
            CareTier t = Weapons.TierOf(care, cfg);
            return Loc.T(t == CareTier.Clean ? "nightrun.battle.care_clean" : t == CareTier.Fouled ? "nightrun.battle.care_fouled" : "nightrun.battle.care_heavy");
        }

        internal static string JamLine(HeldItem held, int jam)
        {
            string rate = (jam / 10f).ToString("0.#");
            string s = held != null && held.Weapon != null && held.Weapon.IsGun
                ? Loc.T("nightrun.battle.jam_rate_care", rate, Weapons.CarePercent(held.Weapon.Care), CareTierName(held.Weapon.Care, _b != null ? _b.Cfg : RunSession.Config))
                : Loc.T("nightrun.battle.jam_rate", rate);

            if (held != null && held.Weapon != null && held.Weapon.RevolverFeed) return Loc.T("nightrun.battle.jam_misfire", s);

            return held != null && held.Weapon != null && held.Weapon.Runaway ? Loc.T("nightrun.battle.jam_runaway", s) : s;
        }


        internal static string DevHoverInfo { get { return _b == null ? "" : (PlainTip(HoverInfo()) ?? ""); } }


        internal static string DevMovePreviewText { get; private set; }





        internal static string DevLayerOrder(out bool ok)
        {
            ok = false;
            if (_pan == null) return "没有地图";
            var names = new List<string>();
            for (int i = 0; i < _pan.childCount; i++) names.Add(_pan.GetChild(i).name);
            int obj = _objectLayer.GetSiblingIndex(), top = _topLayer.GetSiblingIndex(), tag = _tagLayer.GetSiblingIndex(), range = _rangeLayer.GetSiblingIndex(),
                status = _statusLayer.GetSiblingIndex(), fx = _fxLayer.GetSiblingIndex(), box = _boxLayer.GetSiblingIndex(), aim = _aimLayer.GetSiblingIndex();
            ok = range < obj && obj < top && top < aim && aim < tag && tag < status && status < fx && fx < box && box == _pan.childCount - 1;
            return string.Join(" < ", names.ToArray());
        }


        internal static string DevTagsOver(Pos c, out float area)
        {
            area = 0f;
            Rect cell = new Rect(_ox + c.X * _cell, _oy + c.Y * _cell, _cell, _cell);
            int n = 0;
            foreach (Rect r in _tagRects)
            {
                float o = Overlap(r, cell);
                if (o > 0f) { n++; area += o; }
            }
            return "牌子 " + _tagRects.Count + " 块，压在 " + c + " 上的 " + n + " 块（" + Mathf.Round(area) + " 平方像素）";
        }





        private static string FireTip()
        {
            if (GrenadeHandNow()) return Loc.T("nightrun.battle.fire_tip_grenade", _b.Cfg.CostAttack, _b.Cfg.GrenadeDamageCenter, _b.Cfg.GrenadeDamageEdge);
            if (BandBlocksFire()) return Loc.T("nightrun.battle.band_walked");
            if (BandHandNow()) return BandHint();
            if (ShotgunHandNow()) return Loc.T("nightrun.battle.fire_tip_fan", _b.ShotCost(_b.WeaponInHand(GunHand())));
            int gun = GunHand();
            if (BoltBlocksFire()) return Loc.T("nightrun.battle.attack_needs_bolt");
            if (PendingTarget() == null)
                return Loc.T("nightrun.battle.fire_tip", KeyBinds.Name(KeyBinds.CycleTarget), KeyBinds.Name(KeyBinds.Confirm),
                    gun >= 0 ? _b.ShotCost(_b.WeaponInHand(gun)) : _b.MeleeCost(_b.WeaponInHand(MeleeHand())));
            return gun >= 0 ? Loc.T("nightrun.battle.fire_confirm_jam", JamLine(_b.MyHand(gun), _b.JamChance(_b.MyHand(gun).Weapon)))
                            : Loc.T("nightrun.battle.fire_confirm");
        }


        internal static string DevFireTip { get { return _b == null ? "" : FireTip(); } }

        private static string HandText(int h, string name)
        {
            HeldItem held = _b.MyHand(h);
            if (held == null) return Loc.T("nightrun.battle.hand_empty", _b.WeaponInHand(-1).Damage);
            if (held.Weapon == null) return name;
            if (held.Weapon.Zap != ZapKind.None) return CellHandText(name, held, _b.MyCells);
            if (!held.Weapon.IsGun) return Loc.T("nightrun.battle.hand_melee", name, held.Weapon.Damage);
            if (held.Weapon.Cell) return CellHandText(name, held, _b.MyCells);


            int spare = _b.MySpareTotal(held.Weapon.Caliber);
            if (held.Weapon.CanUnder)
            {
                string kind = held.Weapon.UnderLoaded > 0 ? GrenadeShort(held.Weapon.UnderKind) : "";
                string full = Loc.T("nightrun.battle.hand_under_name", name, held.Weapon.UnderLoaded, kind);
                if (_btnHand[h] != null && _btnHand[h].Label != null)
                {
                    TextMeshProUGUI lab = _btnHand[h].Label;
                    float avail = _handW - HandWordW - HandBtnW - 6f - ((held.Weapon.HasModes ? 1 : 0) + (held.Weapon.BoltCost > 0 ? 1 : 0)) * (HandModeW + 2f);
                    bool auto = lab.enableAutoSizing; float fs = lab.fontSize;
                    lab.enableAutoSizing = false; lab.fontSize = lab.fontSizeMin;
                    string cut = name;
                    while (cut.Length > 1 && lab.GetPreferredValues(Loc.T("nightrun.battle.hand_under_name", cut, held.Weapon.UnderLoaded, kind), 10000f, 0f).x > avail - 14f)
                        cut = cut.Substring(0, cut.Length - 1);
                    lab.enableAutoSizing = auto; lab.fontSize = fs;
                    if (cut.Length < name.Length) full = Loc.T("nightrun.battle.hand_under_name", cut.TrimEnd() + "…", held.Weapon.UnderLoaded, kind);
                }
                name = full;
            }
            return held.Jammed ? Loc.T("nightrun.battle.hand_gun_jammed", name, held.Loaded, held.Weapon.Magazine, AmmoShort(held.Rounds), spare)
                               : Loc.T("nightrun.battle.hand_gun", name, held.Loaded, held.Weapon.Magazine, AmmoShort(held.Rounds), spare);
        }


        internal static string DevHandText(int h)
        {
            if (_btnHand[h] == null || _btnHand[h].Label == null) return "";

            string word = _handWord[h] != null ? _handWord[h].text + "　" : "";
            return System.Text.RegularExpressions.Regex.Replace(word + _btnHand[h].Label.text, "<[^>]+>", "").Replace("\n", " / ");
        }


        internal static string DevHandButtons(int h)
        {
            if (_btnHandReload[h] == null || !_btnHandReload[h].gameObject.activeSelf) return "无";
            UiButton r = _btnHandReload[h], a = _btnHandAmmo[h];
            bool jamIcon = r.Icon != null && r.Icon.sprite != null && r.Icon.sprite == Art.Get("nr_icon_reload_jam_s");
            return "换弹 " + (r.Usable ? "亮" : "暗") + (jamIcon ? " 带!" : "") + "，换子弹 " + (a.Usable ? "亮" : "暗") + (a.Primary ? " 开着" : "");
        }


        internal static void DevHoverHandButton(int h, int which)
        {
            if (_b == null) return;
            int hand = h;
            _btnTip = which == 0 ? (Func<string>)(() => HandReloadTip(hand)) : () => HandAmmoTip(hand);
            Refresh(false);
        }


        internal static string DevHintLine
        {
            get { return _hintText == null ? "" : System.Text.RegularExpressions.Regex.Replace(_hintText.text, "<[^>]+>", ""); }
        }


        internal static void DevHandReload(int h) { if (_playing) FinishPlayback(); HandReload(h); }

        internal static void DevSwitchMode(int hand) { if (_playing) FinishPlayback(); SwitchModeClick(hand); }

        internal static string DevHandMode(int h) { return _btnHandMode[h] == null || !_btnHandMode[h].gameObject.activeSelf ? "无" : _btnHandMode[h].Label.text.Replace("\n", ""); }


        internal static void DevToggleAmmoMenu(int h) { if (_playing) FinishPlayback(); ToggleAmmoMenu(h); }


        internal static string DevAmmoMenuRows
        {
            get
            {
                if (_menu == null || _ammoMenuHand < 0) return "";
                var parts = new List<string>();
                HeldItem held = GunOf(_ammoMenuHand);
                foreach (AmmoKind k in AmmoKindsListed(_ammoMenuHand))
                    parts.Add(AmmoKeys.Name(k) + " ×" + AmmoCount(held, k) + (AmmoRowWhy(_ammoMenuHand, k) == null ? " 亮" : " 暗"));
                return string.Join("，", parts.ToArray());
            }
        }


        internal static string DevAmmoMenuRect
        {
            get
            {
                if (_menu == null || _ammoMenuHand < 0 || _ammoMenuBox == null) return "没开";
                Vector2 p = _ammoMenuBox.anchoredPosition, s = _ammoMenuBox.sizeDelta;
                float x0 = p.x - 2f, x1 = p.x + s.x + 2f, y0 = -p.y - 2f, y1 = -p.y + s.y + 2f;
                bool inside = x0 >= 0f && x1 <= InfoW && y0 >= 0f && y1 <= InfoH;
                return (inside ? "在右栏里：" : "出了右栏：") + "x " + Mathf.Round(x0) + "–" + Mathf.Round(x1) + "，y " + Mathf.Round(y0) + "–" + Mathf.Round(y1) + "（右栏 " + InfoW + "×" + InfoH + "，两只手底 " + HandsBottom + "）";
            }
        }


        internal static string DevSideHandsLayout
        {
            get
            {
                float head = _logHead != null ? -_logHead.rectTransform.anchoredPosition.y : -1f;
                return "右栏：条底 " + SideCol.RowsBottomOf(_sideNeeds) + "，疼痛行 y " + (SideCol.RowsTop + (_sideNeeds ? 2 : 0) * SideCol.RowH) + "，左手块 y " + HandsTop + "–" + (HandsTop + HandRowH) + "，右手块 y " + (HandsTop + HandRowH + HandGap) + "–" + HandsBottom
                     + "，状态小块从 " + ChipsTopB + "，小块底 " + Mathf.Round(_chipsBottom) + "，'记录'标题 y " + Mathf.Round(head) + "；" + DevLogFit;
            }
        }


        internal static bool DevPickAmmo(AmmoKind kind)
        {
            if (_menu == null || _ammoMenuHand < 0) return false;
            PickAmmo(_ammoMenuHand, kind);
            return true;
        }
    }
}
