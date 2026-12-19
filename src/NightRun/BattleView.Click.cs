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




        private static GameObject _menu;

        private static Rect? _menuRect;





        private static int _menuAttackId = -1;


        private static Unit MenuAttackTarget()
        {
            if (_menu == null || _menuAttackId < 0 || _b == null) return null;
            foreach (Unit u in _b.Units) if (u.Id == _menuAttackId && !u.IsAlly && (!u.Down || u.Captive)) return u;
            return null;
        }

        private static void CloseMenu()
        {
            if (_menu != null) UnityEngine.Object.Destroy(_menu);
            _menu = null;
            _menuRect = null;
            _menuAttackId = -1;

            if (_ammoMenuHand >= 0) _btnTip = null;
            _ammoMenuHand = -1;
        }






        internal static bool CloseMenuForOtherClick(GameObject clicked)
        {
            if (_menu == null || clicked == null) return false;
            if (clicked.transform.IsChildOf(_menu.transform)) return false;
            if (OnAttackPartCard(clicked)) return false;
            if (_ammoMenuHand >= 0 && clicked.GetComponent<UiButton>() == _btnHandAmmo[_ammoMenuHand]) return false;
            bool needRefresh = _menuAttackId >= 0 || _ammoMenuHand >= 0;
            CloseMenu();
            return needRefresh;
        }

        internal static void RefreshAfterMenuClose() { Refresh(false); }


        private static bool OnAttackPartCard(GameObject hit) { return _menuAttackId >= 0 && hit.GetComponentInParent<PartCardHit>() != null; }


        private static float MenuTextUnits(string s)
        {
            float u = 0f;
            foreach (char ch in s) u += ch < 0x2E80 ? 0.6f : 1f;
            return u;
        }


        private static void OpenMenu(Pos at, string title, string label1, Action act1, string label2, Action act2, int attackId = -1, bool attackDim = false)
        {
            var labels = new List<string> { label1 };
            var acts = new List<Action> { act1 };
            if (label2 != null) { labels.Add(label2); acts.Add(act2); }
            OpenMenuList(at, title, labels, acts, attackId, attackDim);
        }

        private static void OpenMenuList(Pos at, string title, List<string> labels, List<Action> acts, int attackId = -1, bool attackDim = false)
        {
            CloseMenu();
            if (_menuLayer == null) return;
            _menuAttackId = attackId;
            const float rowH = 38f, pad = 6f, titleH = 26f, titleSize = 15f;


            float w = Mathf.Max(150f, Mathf.Ceil(MenuTextUnits(title) * titleSize) + 24f);
            foreach (string label in new List<string>(labels) { Loc.T("nightrun.common.cancel") })
                if (label != null) w = Mathf.Max(w, Mathf.Ceil(MenuTextUnits(label) * 18f) + 2f * pad + 24f);
            int rows = labels.Count + 1;
            float h = titleH + rows * (rowH + pad) + pad;

            var keep = KeepScene();
            Keep(keep, at, WHovered);
            Keep(keep, new Pos(at.X, at.Y - 1), WHovered);
            float x, y;
            PlaceBox(at, w, h, keep, out x, out y);
            RectTransform box = Ui.Rect(_menuLayer, "menu", x, y, w, h);
            _menu = box.gameObject;
            _menuRect = new Rect(x - 2f, y - 2f, w + 4f, h + 4f);

            Image catcher = Ui.Box(box, -3000f - x, -3000f - y, CanvasW + 6000f, CanvasH + 6000f, new Color(0f, 0f, 0f, 0f), true);
            ClickCatcher outside = catcher.gameObject.AddComponent<ClickCatcher>();
            outside.OnClick = () => { bool atk = _menuAttackId >= 0; CloseMenu(); if (atk) Refresh(false); };
            outside.KeepOpen = OnAttackPartCard;
            Ui.Box(box, -2f, -2f, w + 4f, h + 4f, Ui.Cyan, true);
            Ui.Box(box, 0f, 0f, w, h, Ui.Panel, true);
            Ui.Text(box, 8f, 2f, w - 12f, titleH, titleSize, TextAlignmentOptions.Left, Ui.Dim, title).enableWordWrapping = false;
            float ry = titleH;


            for (int k = 0; k < labels.Count; k++)
            {
                bool dim = attackDim && attackId >= 0 && k == labels.Count - 1;
                Action act = acts[k];
                UiButton b = Ui.Button(box, pad, ry, w - 2f * pad, rowH, labels[k], 18f, () => { if (dim) { NoAp(); return; } CloseMenu(); act(); });
                if (dim) b.Set(null, false, false);
                ry += rowH + pad;
            }
            Ui.Button(box, pad, ry, w - 2f * pad, rowH, Loc.T("nightrun.common.cancel"), 18f, () => { bool atk = _menuAttackId >= 0; CloseMenu(); if (atk) Refresh(false); });
            _hint = "";
            Refresh(false);
        }





        private static string StillLook(Unit u)
        {
            if (!u.HasNextFacing || u.NextFacing == u.Facing) return Loc.T("nightrun.battle.still_look_none");
            return u.NextFacing == Dir.Left ? Loc.T("nightrun.battle.still_look_left") : u.NextFacing == Dir.Right ? Loc.T("nightrun.battle.still_look_right")
                 : u.NextFacing == Dir.Up ? Loc.T("nightrun.battle.still_look_up") : Loc.T("nightrun.battle.still_look_down");
        }


        private static string NextMoveText(Unit u)
        {
            if (_b != null && _b.Examining(u.Id)) return InvestigateText(u);
            if (u.Patrol == null) return StillLook(u);
            Pos np; Dir nf;
            NextVisionOf(u, out np, out nf);
            return np == u.Pos ? Loc.T("nightrun.battle.patrol_stay") : Loc.T("nightrun.battle.patrol_move");
        }


        private static Unit HoveredWatcher()
        {
            if (_b == null || _hoverX < 0 || _hoverY < 0) return null;
            Unit u = _b.UnitAt(new Pos(_hoverX, _hoverY));
            return u != null && !u.IsAlly && !u.Down && (u.Mood == Mood.Unaware || u.Mood == Mood.Pacified || u.Mood == Mood.Challenging) ? u : null;
        }


        private static string _nextKey;
        private static readonly Dictionary<int, List<Pos>> _nextCells = new Dictionary<int, List<Pos>>();
        private static readonly Dictionary<int, Pos> _nextPos = new Dictionary<int, Pos>();
        private static readonly Dictionary<int, Dir> _nextDir = new Dictionary<int, Dir>();

        private static List<Pos> NextVisionOf(Unit u, out Pos pos, out Dir facing)
        {
            var key = new System.Text.StringBuilder();
            key.Append(_b.GetHashCode()).Append('#').Append(_b.Round);
            foreach (Unit x in _b.Units)
                key.Append('|').Append(x.Id).Append(x.Pos.X).Append(',').Append(x.Pos.Y).Append((int)x.Facing).Append((int)x.Mood)
                   .Append(x.Down ? 'd' : 'u').Append(x.ZapDazed ? 'z' : '-').Append(x.HasNextFacing ? (int)x.NextFacing : 9).Append(x.PatrolIndex)
                   .Append('t').Append((int)x.Trait).Append(x.TraitRound).Append(x.TraitPath != null ? x.TraitPath.Count : -1);
            foreach (Door d in _b.Doors) key.Append(d.Open ? 'o' : 'c');

            key.Append("|i").Append(_b.InvestigatorId).Append(_b.InvestigateFixed).Append(_b.InvestigateIdx).Append(_b.InvestigateStage);
            foreach (LookWalk w in _b.CasingWalks) key.Append("|c").Append(w.UnitId).Append(':').Append(w.Idx).Append(',').Append(w.Stage);
            string now = key.ToString();
            if (now != _nextKey)
            {
                _nextKey = now;
                _nextCells.Clear(); _nextPos.Clear(); _nextDir.Clear();
                foreach (Unit x in _b.Units)
                {
                    Pos np; Dir nf;
                    _nextCells[x.Id] = _b.NextVision(x, out np, out nf);
                    _nextPos[x.Id] = np; _nextDir[x.Id] = nf;
                }
            }
            List<Pos> cells;
            if (!_nextCells.TryGetValue(u.Id, out cells)) { pos = u.Pos; facing = u.Facing; return null; }
            pos = _nextPos[u.Id]; facing = _nextDir[u.Id];
            return cells;
        }


        private static string ReloadCostText()
        {
            if (_b == null) return "";
            HeldItem gun = null;
            for (int k = 0; k < _b.MyHandCount && gun == null; k++)
            {
                int h = (Mathf.Max(_hand, 0) + k) % _b.MyHandCount;
                HeldItem it = _b.MyHand(h);
                if (it != null && it.Weapon != null && it.Weapon.IsGun) gun = it;
            }
            if (gun == null) return Loc.T("nightrun.battle.no_gun_held");
            int cost = _b.ReloadCostOf(gun.Weapon);
            return cost > 0 ? Loc.T("nightrun.battle.reload_cost_text", cost) : Loc.T("nightrun.battle.reload_cost_text_free");
        }






        private static void ClickCardDoor(Door d, Pos p)
        {
            if (d.CardDept == KeyCards.PassDept)
            {

                if (_b.MyKeys(KeyCards.PassCard) <= 0) { _hint = Loc.T("nightrun.security.door_locked"); Refresh(false); return; }
                Do(BattleAction.Swipe(d.Id, KeyCards.PassCard), Loc.T("nightrun.battle.swipe_fail"));
                return;
            }
            if (d.CardDept == KeyCards.AnyDept)
            {

                int plain = _b.MyHasGateCard ? KeyCards.GateCard : FirstKey(0);
                int hack = _b.MyHasGateCard ? -1 : FirstKey(KeyCards.HackedBase);
                int gateId = d.Id;
                string gateFail = Loc.T("nightrun.battle.swipe_fail");
                if (plain < 0 && hack < 0) { _hint = Loc.T("nightrun.gate.swipe_need_any"); Refresh(false); return; }
                if (plain >= 0 && hack >= 0)
                    OpenMenu(p, Loc.T("nightrun.battle.menu_card_door"),
                        Loc.T("nightrun.keycard.short." + plain), () => { Do(BattleAction.Swipe(gateId, plain), gateFail); },
                        Loc.T("nightrun.keycard.short." + hack), () => { Do(BattleAction.Swipe(gateId, hack), gateFail); });
                else Do(BattleAction.Swipe(gateId, plain >= 0 ? plain : hack), gateFail);
                return;
            }

            var labels = new List<string>();
            var acts = new List<Action>();
            int id = d.Id;
            string fail = Loc.T("nightrun.battle.swipe_fail");
            foreach (int c in new[] { d.CardDept, 0, KeyCards.HackedBase + d.CardDept, KeyCards.HackedBase })
            {
                if (_b.MyKeys(c) <= 0) continue;
                int card = c;
                labels.Add(Loc.T("nightrun.keycard.short." + card));
                acts.Add(() => { Do(BattleAction.Swipe(id, card), fail); });
            }
            if (acts.Count == 0) { _hint = Loc.T("nightrun.battle.swipe_need_card", Loc.T("nightrun.keycard." + d.CardDept)); Refresh(false); return; }
            if (acts.Count == 1) acts[0]();
            else OpenMenuList(p, Loc.T("nightrun.battle.menu_card_door"), labels, acts);
        }


        private static int FirstKey(int @base)
        {
            for (int c = 1; c < KeyCards.Count; c++) if (_b.MyKeys(@base + c) > 0) return @base + c;
            return _b.MyKeys(@base) > 0 ? @base : -1;
        }

        private static string TakeCardFailKey() { return _b.CaptainCardRoom ? "nightrun.security.take_card_fail" : "nightrun.gate.take_card_fail"; }


        private static void ClickShelf(Pos p)
        {
            string why;
            if (!CanDo(BattleAction.TipShelfAt(p), out why)) { _hint = Loc.T("nightrun.battle.tip_shelf_fail", _b.Cfg.CostOther); Refresh(false); return; }
            OpenMenu(p, Loc.T("nightrun.battle.menu_shelf"), Loc.T("nightrun.battle.btn_tip_shelf"), () => { Do(BattleAction.TipShelfAt(p), Loc.T("nightrun.battle.tip_shelf_fail", _b.Cfg.CostOther)); }, null, null);
        }

        private static void ClickLock(Door d, Pos p)
        {
            if (NRD.DirectorHost.Native)
            {
                if (!NRD.CoreClick.Allow(_b, d)) return;
                if (!NRD.VaultMenu.Allow(_b, d, p)) return;
            }
            bool wire = _b.HasWire, bar = _b.HasCrowbar;
            if (!wire && !bar)
            {
                _hint = Loc.T("nightrun.battle.lock_need_tool");
                Refresh(false);
                return;
            }
            int id = d.Id;
            RulesConfig cfg = _b.Cfg;
            Action useWire = () => { Do(BattleAction.Unlock(id, false), Loc.T("nightrun.battle.unlock_fail_cost", cfg.LockWireCost * cfg.CostOther)); };
            Action useBar = () => { Do(BattleAction.Unlock(id, true), Loc.T("nightrun.battle.unlock_fail_cost", cfg.LockCrowbarCost * cfg.CostOther)); };
            string title = Loc.T("nightrun.battle.menu_locked_door");
            if (wire && bar) OpenMenu(p, title, Loc.T("nightrun.battle.tool_wire"), useWire, Loc.T("nightrun.battle.tool_crowbar"), useBar);
            else if (wire) OpenMenu(p, title, Loc.T("nightrun.battle.tool_wire"), useWire, null, null);
            else OpenMenu(p, title, Loc.T("nightrun.battle.tool_crowbar"), useBar, null, null);
        }





        private static void ClickAlarm(Pos p)
        {
            RulesConfig cfg = _b.Cfg;
            if (_b.Alarm.State == AlarmState.Cut) { _hint = Loc.T("nightrun.battle.alarm_already_cut"); Refresh(false); return; }
            if (_b.Alarm.State == AlarmState.Rung) { _hint = Loc.T("nightrun.battle.alarm_already_rung"); Refresh(false); return; }
            if (!_b.HasWireCutter) { _hint = Loc.T("nightrun.battle.alarm_need_cutter"); Refresh(false); return; }
            OpenMenu(p, Loc.T("nightrun.battle.menu_alarm"), Loc.T("nightrun.battle.menu_cut"), () => { Do(BattleAction.CutAlarm(), Loc.T("nightrun.battle.alarm_cut_fail", cfg.AlarmCutCost * cfg.CostOther)); }, null, null);
        }


        private static string AlarmInfo()
        {
            RulesConfig cfg = _b.Cfg;

            if (_b.Alarm.State == AlarmState.Cut) return Loc.T("nightrun.battle.alarm_info_cut");
            if (_b.Alarm.State == AlarmState.Rung) return Loc.T("nightrun.battle.alarm_info_rung");
            if (_b.SiteAlerted) return Loc.T("nightrun.battle.alarm_info_alerted");
            return _b.HasWireCutter ? Loc.T("nightrun.battle.alarm_info_cutter", cfg.AlarmCutCost * cfg.CostOther) : Loc.T("nightrun.battle.alarm_info_no_cutter");
        }

        internal static void OnCellClick(int x, int y, bool right = false)
        {
            if (NRD.DirectorHost.Native)
            {
                if (!NRD.StripMenu.Allow(
                    x, y, right, _b, _playing,
                    _introOn, _menu, _pendTargetId, _throwKind, _laserPick,
                    _trapMode)) return;
            }
            if (_b == null || _b.IsOver || _playing) return;
            FlushHover();
            ProbeLog.Try("记格子点击", () => LogCellClick(x, y, right));

            if (_menu != null) { bool atk = _menuAttackId >= 0; CloseMenu(); if (atk) Refresh(false); return; }

            if (_throwKind != null)
            {
                if (right) { ClearPending(); _hint = Loc.T("nightrun.battle.throw_cancelled"); Refresh(false); return; }
                ThrowAt(new Pos(x, y));
                return;
            }

            if (_laserPick)
            {
                if (right) { ClearPending(); _hint = Loc.T("nightrun.battle.cancelled"); Refresh(false); return; }
                LaserAt(new Pos(x, y));
                return;
            }

            if (_trapMode != 0)
            {
                if (right) { ClearPending(); _hint = Loc.T("nightrun.battle.cancelled"); Refresh(false); return; }
                TrapClick(new Pos(x, y));
                return;
            }

            if (FanOn()) { FanClick(x, y, right); return; }

            if (right && _pendTargetId >= 0)
            {
                ClearPending();
                _hint = Loc.T("nightrun.battle.cancelled");
                Refresh(false);
                return;
            }

            if (right && _endArmed) _endArmed = false;
            Pos p = new Pos(x, y);
            Unit u = _b.UnitAt(p);

            if (!right && u == null && ChargeCellClick(p)) return;
            if (u != null && !u.IsAlly)
            {

                if (!right && _pendTargetId == u.Id && u.Mood != Mood.Hostile && !u.Pest)
                {
                    ClearPending();
                    Attack(u);
                    return;
                }




                if (u.Mood != Mood.Hostile && !u.Pest)
                {
                    Unit who = u;
                    Action attack = () =>
                    {
                        if (_targetId == who.Id) _targetId = -1;

                        int ch;
                        if (WouldCharge(who))
                        {
                            ClearPending();
                            _pendTargetId = who.Id;
                            _pendMenuId = who.Id;
                            if (ChargeTarget(out ch) == who)
                            {
                                _hint = Loc.T("nightrun.battle.charge_picked", Name(who.Id), KeyBinds.Name(KeyBinds.Confirm));
                                Refresh(false);
                                return;
                            }
                            ClearPending();
                        }
                        Attack(who);
                    };

                    if (!_b.AcceptsGift(u))
                    {
                        OpenMenu(p, Name(u.Id), Loc.T("nightrun.battle.menu_attack"), attack, null, null, u.Id, AttackBlockedByAp(u));
                        if (_b.Masked && u.Mood != Mood.Hostile) { _hint = Loc.T("nightrun.rep.hint_masked_no_trade"); Refresh(false); }
                        return;
                    }
                    bool unaware = u.Mood == Mood.Unaware;
                    OpenMenu(p, Name(u.Id),
                        Loc.T("nightrun.battle.menu_give"), () =>
                        {
                            _targetId = who.Id;
                            bool cartel = who.Def.IsCartel;
                            _hint = cartel ? (unaware ? Loc.T("nightrun.cartel.give_picked_cartel_unaware", Name(who.Id)) : Loc.T("nightrun.cartel.give_picked_cartel", Name(who.Id)))
                                : unaware ? Loc.T("nightrun.battle.give_picked_unaware", Name(who.Id)) : Loc.T("nightrun.battle.give_picked", Name(who.Id));
                            Refresh(false);
                        },
                        Loc.T("nightrun.battle.menu_attack"), attack, u.Id, AttackBlockedByAp(u));
                    return;
                }
                if (right) return;
                if (_targetId == u.Id) _targetId = -1;

                if (ShotgunHandNow()) { if (BandHandNow()) EnterBand(u.Pos); else EnterFan(u.Pos); return; }
                if (_pendTargetId == u.Id)
                {
                    ClearPending();
                    Attack(u);
                    return;
                }
                ClearPending();
                _pendTargetId = u.Id;
                _hint = SelectHint(u, Loc.T("nightrun.battle.select_ready"));
                Refresh(false);
                return;
            }
            if (right)
            {
                Unit down = _b.BodyAt(p);
                if (down == null || down.Body != BodyState.Bleeding)
                {

                    if (u == null) PickMove(p);
                    return;
                }
            }

            if (u != null && !right && !_pendMove && _pendTargetId < 0 && !_moveMode && _targetId < 0 && _b.GateCardAt(p))
            {
                Unit on = _b.BodyAt(p);
                if (on == null || on.Body != BodyState.Bleeding)
                {
                    Do(BattleAction.TakeGateCard(), Loc.T(TakeCardFailKey()));
                    return;
                }
            }

            Unit under = u != null && !_pendMove && _pendTargetId < 0 && !_moveMode && _targetId < 0 ? _b.BodyAt(p) : null;
            if (u != null && (under == null || under.Body != BodyState.Bleeding))
            {

                if (_pendMove || _pendTargetId >= 0 || _moveMode)
                {
                    ClearPending();
                    _hint = Loc.T("nightrun.battle.cancelled");
                    Refresh(false);
                    return;
                }

                if (_targetId >= 0)
                {
                    _targetId = -1;
                    _hint = Loc.T("nightrun.battle.untarget");
                    Refresh(false);
                }
                return;
            }

            Unit lying = _b.BodyAt(p);
            if (_b.GateCardAt(p) && (lying == null || lying.Body != BodyState.Bleeding))
            {
                Do(BattleAction.TakeGateCard(), Loc.T(TakeCardFailKey()));
                return;
            }
            if (lying != null && lying.Body == BodyState.Bleeding)
            {
                Unit who = lying;


                string moveWhy;
                bool canMove = p != _b.Player.Pos && CanDo(BattleAction.Move(p), out moveWhy);
                Pos to = p;
                bool card = _b.GateCardAt(p);
                OpenMenu(p, Loc.TN("nightrun.battle.menu_bleeding", lying.BleedOutLeft, Name(lying.Id), lying.BleedOutLeft),
                    Loc.T("nightrun.battle.menu_bandage"), () =>
                    {
                        _targetId = who.Id;
                        _hint = Loc.T("nightrun.battle.bandage_picked", Name(who.Id));
                        Refresh(false);
                    },
                    card ? Loc.T(_b.CaptainCardRoom ? "nightrun.security.menu_take_card" : "nightrun.gate.menu_take_card") : canMove ? Loc.T("nightrun.battle.btn_move") : null,
                    card ? (Action)(() => Do(BattleAction.TakeGateCard(), Loc.T(TakeCardFailKey())))
                        : canMove ? (Action)(() => { ClearPending(); Do(BattleAction.Move(to), MoveRangeFail()); }) : null);
                return;
            }

            if (CartelClick(p)) return;
            foreach (Container c in _b.Containers)
            {
                if (c.Pos != p) continue;


                if (LootWindow.IsOpen && LootWindow.Box == c.Id) { LootWindow.Focus(); return; }
                if (c.CardLocked && !_b.MyHasGateCard) { _hint = Loc.T("nightrun.security.prize_locked"); Refresh(false); return; }

                Do(BattleAction.Search(c.Id), c.Emptied ? Loc.T(c.Remains ? "nightrun.remains.search_empty" : "nightrun.battle.search_empty")
                    : Loc.T(c.Remains ? "nightrun.remains.search_fail" : "nightrun.battle.search_fail"));
                return;
            }
            foreach (Door d in _b.Doors)
            {
                if (d.Pos != p || d.Open) continue;
                if (d.CardDept > 0) { ClickCardDoor(d, p); return; }
                if (d.Locked) { ClickLock(d, p); return; }
                Do(BattleAction.OpenDoor(d.Id), Loc.T("nightrun.battle.open_door_fail"));
                return;
            }
            if (_b.Alarm != null && _b.Alarm.Cell == p) { ClickAlarm(p); return; }
            if (_b.IsShelf(p)) { ClickShelf(p); return; }

            if (_moveMode) { PickMove(p); return; }
            bool had = _pendMove || _pendTargetId >= 0;
            ClearPending();
            _hint = had ? Loc.T("nightrun.battle.cancelled") : Loc.T("nightrun.battle.move_right_hint");
            Refresh(false);
        }





        private static string SelectHint(Unit t, string ready)
        {
            return Loc.T("nightrun.battle.select_hint", Name(t.Id), AttackBlocked(t) ?? ready);
        }





        private static string AimTip()
        {
            WeaponSpec aw = _b.AimGun(_hand);
            if (aw != null && !aw.IsGun)
                return Loc.T("nightrun.battle.aim_tip_melee", _b.AimCost(_hand), _b.AimStaminaCost, _b.AimHitTextOf(aw, 1), _b.AimDamageTextOf(aw, 1), KeyBinds.Name(KeyBinds.Aim));

            string hitMul = Battle.AimHitMulText(_b.Cfg, 1), dmgMul = Battle.AimDamageMulText(_b.Cfg, 1);
            int over = Weapons.OverflowPct(_b.Cfg, aw), cost = _b.AimCost(_hand), st = _b.AimStaminaCost;
            string key = KeyBinds.Name(KeyBinds.Aim);
            string tip = over > 0
                ? (cost > 0 ? Loc.T("nightrun.battle.aim_tip_cost", cost, st, hitMul, dmgMul, over, key) : Loc.T("nightrun.battle.aim_tip_free", st, hitMul, dmgMul, over, key))
                : (cost > 0 ? Loc.T("nightrun.battle.aim_tip_cost_nover", cost, st, hitMul, dmgMul, key) : Loc.T("nightrun.battle.aim_tip_free_nover", st, hitMul, dmgMul, key));
            return tip
                + (_b.AimMaxLayers > 1 ? Loc.T("nightrun.skill.aim_tip_layers", _b.AimMaxLayers, hitMul, dmgMul) : "");
        }




        private static string AimDamageRow(int stacks, string dmgMul)
        {
            return stacks > 1 || _b.AimMaxLayers > 1 ? Loc.TN("nightrun.skill.row_aim_damage", stacks, stacks, dmgMul) : Loc.T("nightrun.skill.row_aim_damage_once", dmgMul);
        }


        private static string AimFailText()
        {
            string why;
            CanDo(BattleAction.Aim(_hand), out why);
            if (why == "stackmax") return Loc.TN("nightrun.skill.why_aim_stackmax", _b.AimMaxLayers, _b.AimMaxLayers);

            if (why == "stamina") return Loc.T("nightrun.skill.why_stamina", Loc.T("nightrun.battle.btn_aim"), _b.AimStaminaCost, _b.MyStaminaLack(_b.AimStaminaCost));
            return _b.AimCost(_hand) > 0 ? Loc.T("nightrun.battle.aim_fail_cost", _b.AimCost(_hand)) : Loc.T("nightrun.battle.aim_fail");
        }


        private static string AimFailKeyText()
        {
            string why;
            CanDo(BattleAction.Aim(_hand), out why);
            return why == "stamina" ? AimFailText() : Loc.T("nightrun.battle.aim_fail_key");
        }


        private static string AttackBlocked(Unit t)
        {
            Unit p = _b.Player;
            int gun = GunHand();
            int melee = MeleeHand();
            string why;
            int zg = ZapGunHand();
            if (zg >= 0) return ZapBlockedWhy(t, zg);
            if (gun >= 0)
            {
                if (CanDo(BattleAction.Shoot(gun, t.Id), out why)) return null;
                if (why == "gunshy") return Loc.T("nightrun.perk.gunshy_why");
                if (p.Hands[gun].Jammed) return Loc.T("nightrun.battle.attack_jammed");
                if (p.Hands[gun].Loaded <= 0) return Loc.T("nightrun.battle.attack_mag_empty");
                if (p.Hands[gun].NeedsBolt) return Loc.T("nightrun.battle.attack_needs_bolt");
                if (why == "bipod") return Loc.T("nightrun.skill.why_bipod");
                if (why == "stamina") return Loc.T("nightrun.battle.need_stamina", _b.ShotStamina(gun));
                if (PourBlockedText(why) != null) return PourBlockedText(why);
                if (!_b.CanShoot(p, p.Pos, t.Pos)) return Loc.T("nightrun.battle.attack_no_sight");
                return Loc.T("nightrun.battle.attack_shoot_ap", _b.ShotCost(p.Hands[gun].Weapon));
            }
            if (_b.MyMeleeReaches(melee, t))
                return CanDo(BattleAction.Melee(melee, t.Id), out why) ? null : MeleeFailText(melee, why);
            foreach (Pos step in _b.Grid.Steps)
                if (CanDo(BattleAction.Charge(melee, t.Id, t.Pos + step), out why)) return null;
            return MeleeNoCell(melee) ? Loc.T("nightrun.battle.attack_no_cell") : Loc.T("nightrun.battle.attack_charge_fail");
        }


        private static int ZapGunHand()
        {
            WeaponSpec w = _b.WeaponInHand(_hand);
            return w != null && w.Zap == ZapKind.StunGun ? _hand : -1;
        }


        private static string ZapBlockedWhy(Unit t, int hand)
        {
            string why;
            if (CanDo(BattleAction.Zap(hand, t.Id), out why)) return null;
            HeldItem held = _b.MyHand(hand);
            ZapOdds o = _b.PreviewZap(hand, t);
            if (held == null || held.Loaded <= 0) return Loc.T("nightrun.battle.attack_no_cell");
            if (!o.InRange) return Loc.T("nightrun.battle.attack_zap_range", held.Weapon.RangeMax);
            if (!o.Visible) return Loc.T("nightrun.battle.attack_no_sight");
            return Loc.T("nightrun.battle.attack_zap_ap", _b.Cfg.CostAttack);
        }


        private static bool MeleeNoCell(int hand)
        {
            WeaponSpec w = _b.WeaponInHand(hand);
            return w != null && w.Zap == ZapKind.Tazer && !Battle.ZapCharged(_b.MyHand(hand));
        }



        private static string PourBlockedText(string why)
        {
            return why == "pour_not_walked" ? Loc.T("nightrun.battle.pour_not_walked") : why == "pour_used" ? Loc.T("nightrun.battle.pour_used") : null;
        }

        private static string MeleeFailText(int hand, string why)
        {
            if (why == "nocell") return Loc.T("nightrun.battle.attack_no_cell");

            if (why == "reach") return Loc.T("nightrun.battle.attack_melee_reach");
            if (why == "twohand") return Loc.T("nightrun.battle.attack_melee_twohand");
            if (why == "target") return Loc.T("nightrun.battle.attack_melee_target");
            if (why == "stamina") return Loc.T("nightrun.battle.need_stamina", _b.MeleeCost(_b.WeaponInHand(hand)));
            if (why != null && why != "ap") return Loc.T("nightrun.battle.attack_melee_fail");
            int cost = _b.MeleeCost(_b.WeaponInHand(hand));
            return cost == 2 ? Loc.T("nightrun.battle.attack_melee_ap") : Loc.T("nightrun.battle.attack_melee_ap_n", cost);
        }










        private static bool AttackBlockedByAp(Unit t)
        {
            Unit p = _b.Player;
            int gun = GunHand();
            string why;
            int zg = ZapGunHand();
            if (zg >= 0)
            {

                if (CanDo(BattleAction.Zap(zg, t.Id), out why)) return false;
                ZapOdds o = _b.PreviewZap(zg, t);
                return p.Hands[zg].Loaded > 0 && o.InRange && o.Visible;
            }
            if (gun >= 0)
            {
                if (CanDo(BattleAction.Shoot(gun, t.Id), out why)) return false;
                if (why == "stamina" || why == "gunshy") return false;
                if (p.Hands[gun].Jammed || p.Hands[gun].Loaded <= 0 || why == "bolt" || why == "bipod" || why == "band" || PourBlockedText(why) != null) return false;
                return _b.CanShoot(p, p.Pos, t.Pos);
            }
            if (_b.MyMeleeReaches(MeleeHand(), t)) return !CanDo(BattleAction.Melee(MeleeHand(), t.Id), out why);
            return false;
        }

        private static void Attack(Unit t)
        {
            ProbeLog.Try("槽里的电池变了就重读", () => RunSession.ResyncHandCells());
            Unit p = _b.Player;
            int gun = GunHand();
            int melee = MeleeHand();
            string why;
            int zg = ZapGunHand();
            if (zg >= 0)
            {

                if (CanDo(BattleAction.Zap(zg, t.Id), out why)) { Do(BattleAction.Zap(zg, t.Id), ""); return; }
                _hint = OrEndTurn(ZapBlockedWhy(t, zg));
                _pendTargetId = t.Id;
                Refresh(false);
                return;
            }
            if (gun >= 0)
            {
                if (CanDo(BattleAction.Shoot(gun, t.Id), out why)) { Do(BattleAction.Shoot(gun, t.Id), ""); return; }
                if (why == "gunshy") _hint = Loc.T("nightrun.perk.gunshy_why");
                else if (p.Hands[gun].Jammed) _hint = Loc.T("nightrun.battle.attack_jammed");
                else if (p.Hands[gun].Loaded <= 0) _hint = Loc.T("nightrun.battle.attack_mag_empty");
                else if (p.Hands[gun].NeedsBolt) _hint = Loc.T("nightrun.battle.attack_needs_bolt");
                else if (why == "band") { EnterBand(t.Pos); return; }
                else if (why == "bipod") _hint = Loc.T("nightrun.skill.why_bipod");
                else if (why == "stamina") _hint = Loc.T("nightrun.battle.need_stamina", _b.ShotStamina(gun));
                else if (PourBlockedText(why) != null) _hint = PourBlockedText(why);
                else if (!_b.CanShoot(p, p.Pos, t.Pos)) _hint = Loc.T("nightrun.battle.attack_no_sight");
                else _hint = OrEndTurn(Loc.T("nightrun.battle.attack_shoot_ap", _b.ShotCost(p.Hands[gun].Weapon)));

                _pendTargetId = t.Id;
                Refresh(false);
                return;
            }

            if (_b.MyMeleeReaches(melee, t))
            {
                string mwhy;
                CanDo(BattleAction.Melee(melee, t.Id), out mwhy);
                string fail = MeleeFailText(melee, mwhy);
                Do(BattleAction.Melee(melee, t.Id), mwhy == "ap" ? OrEndTurn(fail) : fail);
                return;
            }
            if (MeleeNoCell(melee)) { _hint = Loc.T("nightrun.battle.attack_no_cell"); Refresh(false); return; }

            {
                bool cok;
                BattleAction a = NearestCharge(melee, t, out cok);
                if (cok) { Do(a, ""); return; }
            }
            if (_b.MyApShort(_b.Cfg.CostCharge)) NoAp();
            _hint = OrEndTurn(Loc.T("nightrun.battle.attack_charge_fail"));
            Refresh(false);
        }





        private static string OrEndTurn(string fail)
        {
            return _b != null && _b.Player != null && _b.MyAp <= 0 ? Loc.T("nightrun.battle.ap_out_end", KeyBinds.Name(KeyBinds.EndTurn)) : fail;
        }





        internal static bool UseItem(ItemKind kind)
        {
            if (_b == null || _b.IsOver) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(kind))) return false;
            Unit p = _b.Player;
            bool noAp = p.AP < _b.Cfg.CostOther;
            bool noMedAp = p.AP < _b.FirstAidCost(p, _b.Cfg.CostOther);

            Unit t = Target();
            if (ItemKinds.Thrown(kind)) { BeginThrow(kind, null); return false; }

            if (kind == ItemKind.Food || kind == ItemKind.Water || kind == ItemKind.ZeroChew && t != null && !t.Down)
            {


                string no = (t == null || t.Down) && p.Needs == null ? Loc.T("nightrun.run.food_in_room")
                          : t == null || t.Down ? Loc.T("nightrun.battle.give_no_target")
                          : !_b.Grid.Adjacent(p.Pos, t.Pos) ? Loc.T("nightrun.battle.give_too_far")
                          : !_b.AcceptsGift(t) ? Loc.T("nightrun.battle.give_refused")
                          : noAp ? Loc.T("nightrun.battle.give_ap") : null;

                if (no != null) { _hint = no; ProbeLog.Line("[战斗] 双击" + ItemKinds.Name(kind) + "：按给予处理，没给成：" + no); Refresh(false); return false; }
                bool gave = Do(BattleAction.Give(t.Id, kind), Loc.T("nightrun.battle.give_fail"));
                if (gave) _targetId = -1;
                return gave;
            }


            if (ItemKinds.BetweenRoomsOnly(kind))
            {
                _hint = Loc.T("nightrun.battle.between_rooms_only", ItemKinds.Name(kind));
                Refresh(false);
                return false;
            }


            if (ItemKinds.Rescues(kind) && t != null && t.Body == BodyState.Bleeding)
            {
                string no = p.Pos != t.Pos && !_b.Grid.Adjacent(p.Pos, t.Pos) ? Loc.T("nightrun.battle.rescue_too_far")
                          : noMedAp ? Loc.T("nightrun.battle.bandage_ap") : null;
                if (no != null) { _hint = no; Refresh(false); return false; }
                bool saved = Do(BattleAction.Rescue(t.Id, kind), Loc.T("nightrun.battle.rescue_fail"));
                if (saved) _targetId = -1;
                return saved;
            }
            string why;
            if (kind == ItemKind.Caffeine)
                return Do(BattleAction.Use(kind), CanDo(BattleAction.Use(kind), out why) || why != "again"
                    ? Loc.T("nightrun.battle.caffeine_fail") : Loc.T("nightrun.battle.caffeine_again"));

            if (kind == ItemKind.ZeroChew)
            {
                CanDo(BattleAction.Use(kind), out why);
                return Do(BattleAction.Use(kind), why == "ap" ? Loc.T("nightrun.battle.zerochew_ap", _b.Cfg.CostOther)
                    : why == "off" ? Loc.T("nightrun.battle.zerochew_off")
                    : why == "already" && p.Needs != null ? Loc.TN("nightrun.battle.zerochew_full", p.Needs.AppetiteRooms, p.Needs.AppetiteRooms)
                    : Loc.T("nightrun.battle.zerochew_fail"));
            }
            if (kind == ItemKind.Naloxone)
            {
                CanDo(BattleAction.Use(kind), out why);
                return Do(BattleAction.Use(kind), why == "ap" ? Loc.T("nightrun.battle.naloxone_ap", _b.Cfg.NaloxoneCost) : Loc.T("nightrun.run.no_naloxone"));
            }
            return Do(BattleAction.Use(kind), noMedAp
                ? Loc.T("nightrun.battle.bandage_ap")
                : Loc.T("nightrun.battle.bandage_unneeded"));
        }


        private static string NeedsParts()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            if (_b.MyHasNeeds)
                foreach (KeyValuePair<string, int> st in _b.MyNeedStates())
                    if (st.Value > 0) sb.Append(Loc.T("nightrun.battle.needs_part", st.Key, st.Value));

            if (_b.MyDrankThisRoom) sb.Append(Loc.T("nightrun.battle.needs_part_alcohol", _b.MyBoozeHit));
            return sb.ToString();
        }


        private static string DoseName(int kind) { return (ItemKind)kind == ItemKind.Liquid && _doseName != "" ? _doseName : ItemKinds.Name((ItemKind)kind); }





        internal static bool GiftPending()
        {
            if (_b == null || _b.IsOver) return false;
            Unit t = Target();
            return t != null && !t.Down;
        }


        private static string _doseName = "";

        private static string _drinkName = "";





        internal static bool Ingest(Dose d, string name)
        {
            if (_b == null || _b.IsOver) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", name)) return false;
            _doseName = name ?? "";
            string why;
            BattleAction a = BattleAction.Ingest(d);
            CanDo(a, out why);
            string fail = why == "between" ? Loc.T("nightrun.battle.between_rooms_only", _doseName)
                        : why == "again" ? Loc.T("nightrun.battle.caffeine_again")
                        : why == "ap" ? Loc.T("nightrun.battle.use_ap", _b.Cfg.SubstanceCost)
                        : why == "full" ? Loc.T("nightrun.battle.water_full")
                        : Loc.T("nightrun.battle.use_fail");
            return Do(a, fail);
        }










        private static bool RefuseWhilePlaying(string key, string what)
        {
            if (!_playing) return false;
            string text = Loc.T(key);
            if (_hintText != null) _hintText.text = text;
            ProbeLog.Line("[战斗] 动画播放中双击 " + what + "：不用，提示行写“" + text + "”");
            return true;
        }

        internal static bool Consume(BattleAction a, string drinkName = null)
        {
            if (_b == null || _b.IsOver) return false;
            if (RefuseWhilePlaying(a.Type == ActionType.Eat ? "nightrun.battle.busy_eat" : "nightrun.battle.busy_drink", a.Type == ActionType.Eat ? "食物" : "水")) return false;

            _drinkName = drinkName ?? "";
            string why;
            CanDo(a, out why);
            bool eat = a.Type == ActionType.Eat;
            string fail = why == "ap" ? (eat ? Loc.T("nightrun.battle.eat_ap", _b.Cfg.CostOther) : Loc.T("nightrun.battle.drink_ap", _b.Cfg.CostOther))
                        : why == "full" ? (eat ? Loc.T("nightrun.battle.fed_full") : Loc.T("nightrun.battle.water_full"))
                        : why == "empty" ? Loc.T("nightrun.battle.container_empty")
                        : eat ? Loc.T("nightrun.battle.eat_fail") : Loc.T("nightrun.battle.drink_fail");
            return Do(a, fail);
        }
    }
}
