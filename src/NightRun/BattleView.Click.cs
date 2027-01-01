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
            _menuFor = null;
            if (_btnTip != null && _menuTips.Contains(_btnTip)) _btnTip = null;
            _menuTips.Clear();

            if (_ammoMenuHand >= 0) _btnTip = null;
            _ammoMenuHand = -1;
        }


        private static void DropMenu()
        {
            bool redraw = MenuMarksScreen;
            CloseMenu();
            if (redraw) Refresh(false);
        }






        internal static bool CloseMenuForOtherClick(GameObject clicked)
        {
            if (_menu == null || clicked == null) return false;
            if (clicked.transform.IsChildOf(_menu.transform)) return false;
            if (OnAttackPartCard(clicked)) return false;
            if (_ammoMenuHand >= 0 && clicked.GetComponent<UiButton>() == _btnHandAmmo[_ammoMenuHand]) return false;
            if (IsMenuButton(clicked)) return false;
            bool needRefresh = MenuMarksScreen || _ammoMenuHand >= 0;
            CloseMenu();
            return needRefresh;
        }

        internal static void RefreshAfterMenuClose() { Refresh(false); }


        private static bool IsMenuButton(GameObject go) { return _menuFor != null && go.GetComponent<UiButton>() == _menuFor; }


        private static bool MenuMarksScreen { get { return _menuAttackId >= 0 || _menuFor != null; } }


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


        private sealed class MenuLook
        {
            public int Cols = 1;
            public UiButton Above;
            public List<bool> Dim;
            public List<Func<string>> Tips;
            public int NoApRow = -1;
        }

        private static UiButton _menuFor;
        private static readonly List<Func<string>> _menuTips = new List<Func<string>>();

        private static void OpenMenuList(Pos at, string title, List<string> labels, List<Action> acts, int attackId = -1, bool attackDim = false, MenuLook look = null)
        {
            CloseMenu();
            if (_menuLayer == null) return;
            _menuAttackId = attackId;
            DrawMenuList(at, title, labels, acts, attackId, attackDim, look);
            _hint = "";
            Refresh(false);
        }


        private static readonly List<Rect> _menuRows = new List<Rect>();


        private static void DrawMenuList(Pos at, string title, List<string> labels, List<Action> acts, int attackId = -1, bool attackDim = false, MenuLook look = null)
        {
            const float rowH = 38f, pad = 6f, titleH = 26f, titleSize = 15f;


            int cols = look != null ? look.Cols : 1;
            float cell = 0f;
            foreach (string label in new List<string>(labels) { Loc.T("nightrun.common.cancel") })
                if (label != null) cell = Mathf.Max(cell, Mathf.Ceil(MenuTextUnits(label) * 18f) + 24f);
            float w = Mathf.Max(Mathf.Max(150f, Mathf.Ceil(MenuTextUnits(title) * titleSize) + 24f), cols * cell + (cols + 1) * pad);
            int rows = (labels.Count + cols - 1) / cols + 1;
            float h = titleH + rows * (rowH + pad) + pad;
            float x, y;
            if (look != null && look.Above != null)
            {

                var corners = new Vector3[4];
                ((RectTransform)look.Above.transform).GetWorldCorners(corners);
                Vector3 top = _menuLayer.InverseTransformPoint(corners[1]);
                x = Mathf.Round(Mathf.Clamp(top.x - 2f, VLeft + 2f, VLeft + AreaW - w - 2f));
                y = Mathf.Round(Mathf.Max(VTop + 2f, -top.y - 6f - h));
            }
            else
            {

                var keep = KeepScene();
                Keep(keep, at, WHovered);
                Keep(keep, new Pos(at.X, at.Y - 1), WHovered);
                PlaceBox(at, w, h, keep, out x, out y);
            }
            RectTransform box = Ui.Rect(_menuLayer, "menu", x, y, w, h);
            _menu = box.gameObject;
            _menuRect = new Rect(x - 2f, y - 2f, w + 4f, h + 4f);

            Image catcher = Ui.Box(box, -3000f - x, -3000f - y, CanvasW + 6000f, CanvasH + 6000f, new Color(0f, 0f, 0f, 0f));
            Ui.Cover(catcher);
            ClickCatcher outside = catcher.gameObject.AddComponent<ClickCatcher>();
            outside.OnClick = DropMenu;

            outside.SkipPassThrough = IsMenuButton;
            outside.KeepOpen = OnAttackPartCard;
            Ui.Box(box, -2f, -2f, w + 4f, h + 4f, Ui.Cyan, true);
            Ui.Box(box, 0f, 0f, w, h, Ui.Panel, true);
            Ui.Text(box, 8f, 2f, w - 12f, titleH, titleSize, TextAlignmentOptions.Left, Ui.Dim, title).enableWordWrapping = false;
            float bw = (w - (cols + 1) * pad) / cols;
            _menuRows.Clear();


            for (int k = 0; k < labels.Count; k++)
            {
                bool noAp = attackDim && attackId >= 0 && k == (look != null && look.NoApRow >= 0 ? look.NoApRow : labels.Count - 1);
                bool dim = noAp || look != null && look.Dim != null && look.Dim[k];
                Action act = acts[k];
                UiButton b = Ui.Button(box, pad + k % cols * (bw + pad), titleH + k / cols * (rowH + pad), bw, rowH, labels[k], 18f,
                    () => { if (noAp) { NoAp(); return; } if (dim) return; CloseMenu(); act(); });
                if (dim) b.Set(null, false, false);
                _menuRows.Add(new Rect(x + pad + k % cols * (bw + pad), y + titleH + k / cols * (rowH + pad), bw, rowH));
                if (look != null && look.Tips != null && look.Tips[k] != null) { _menuTips.Add(look.Tips[k]); TipOnHover(b, look.Tips[k]); }
            }
            Ui.Button(box, pad, titleH + (rows - 1) * (rowH + pad), w - 2f * pad, rowH, Loc.T("nightrun.common.cancel"), 18f, DropMenu);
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
            key.Append(_b.GetHashCode()).Append('#').Append(_b.Round).Append("|e").Append(_b.Events.Count);
            foreach (Unit x in _b.Units)
                key.Append('|').Append(x.Id).Append(x.Pos.X).Append(',').Append(x.Pos.Y).Append((int)x.Facing).Append((int)x.Mood)
                   .Append(x.Down ? 'd' : 'u').Append(x.ZapDazed ? 'z' : '-').Append(x.HasNextFacing ? (int)x.NextFacing : 9).Append(x.PatrolIndex)
                   .Append('t').Append((int)x.Trait).Append(x.TraitRound).Append(x.TraitPath != null ? x.TraitPath.Count : -1);
            foreach (Door d in _b.Doors) key.Append(d.Open ? 'o' : 'c');

            key.Append("|i").Append(_b.InvestigatorId).Append(_b.InvestigateFixed).Append(_b.InvestigateIdx).Append(_b.InvestigateStage);
            foreach (LookWalk w in _b.CasingWalks) key.Append("|c").Append(w.UnitId).Append(':').Append(w.Idx).Append(',').Append(w.Stage).Append(',').Append(w.Stood);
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






        private static void ClickCardDoor(Door d, Pos p)
        {
            if (d.CardDept == KeyCards.PassDept)
            {

                if (KeyCards.PassMissing(_b, d)) { _hint = Loc.T("nightrun.security.door_locked"); Refresh(false); return; }
                Do(BattleAction.Swipe(d.Id, KeyCards.PassCard), SwipeFail(KeyCards.PassCard));
                return;
            }
            if (d.CardDept == KeyCards.AnyDept)
            {

                int plain = _b.MyHasGateCard ? KeyCards.GateCard : FirstKey(0);
                int hack = _b.MyHasGateCard ? -1 : FirstKey(KeyCards.HackedBase);
                int gateId = d.Id;
                if (plain < 0 && hack < 0) { _hint = Loc.T("nightrun.gate.swipe_need_any"); Refresh(false); return; }
                if (plain >= 0 && hack >= 0)
                    OpenMenu(p, Loc.T("nightrun.battle.menu_card_door"),
                        Loc.T("nightrun.keycard.short." + plain), () => { Do(BattleAction.Swipe(gateId, plain), SwipeFail(plain)); },
                        Loc.T("nightrun.keycard.short." + hack), () => { Do(BattleAction.Swipe(gateId, hack), SwipeFail(hack)); });
                else Do(BattleAction.Swipe(gateId, plain >= 0 ? plain : hack), SwipeFail(plain >= 0 ? plain : hack));
                return;
            }

            var labels = new List<string>();
            var acts = new List<Action>();
            int id = d.Id;
            foreach (int c in new[] { d.CardDept, 0, KeyCards.HackedBase + d.CardDept, KeyCards.HackedBase })
            {
                if (_b.MyKeys(c) <= 0) continue;
                int card = c;
                labels.Add(Loc.T("nightrun.keycard.short." + card));
                acts.Add(() => { Do(BattleAction.Swipe(id, card), SwipeFail(card)); });
            }
            if (acts.Count == 0) { _hint = Loc.T("nightrun.battle.swipe_need_card", Loc.T("nightrun.keycard." + d.CardDept)); Refresh(false); return; }
            if (acts.Count == 1) acts[0]();
            else OpenMenuList(p, Loc.T("nightrun.battle.menu_card_door"), labels, acts);
        }


        private static string SwipeFail(int card)
        {
            int ap = _b.SwipeCost(card);
            return ap > 0 ? Loc.T("nightrun.battle.swipe_fail", ap) : Loc.T("nightrun.battle.swipe_fail_free");
        }


        private static int FirstKey(int @base)
        {
            for (int c = 1; c < KeyCards.Count; c++) if (_b.MyKeys(@base + c) > 0) return @base + c;
            return _b.MyKeys(@base) > 0 ? @base : -1;
        }

        private static string TakeCardFailKey() { return _b.CaptainCardRoom ? "nightrun.security.take_card_fail" : "nightrun.gate.take_card_fail"; }





        private static void ClickTopple(Pos p, Topple t)
        {
            string fail = Loc.T("nightrun.battle.tip_shelf_fail", t.Ap), why;
            BattleAction push = BattleAction.TipShelfAt(p), shoot = BattleAction.ShootCover(GunHand(), p);
            var own = new MenuRows();
            if (CanDo(push, out why)) own.Add(Loc.T("nightrun.battle.btn_tip_shelf"), () => Do(push, fail));
            if (t.Hit && GunHand() >= 0 && CanDo(shoot, out why)) own.Add(Loc.T("nightrun.cartel.menu_shoot"), () => Do(shoot, RefusedText(shoot, true) ?? ""));
            if (ThingMenu(p, own, ToppleName(p), own.Labels.Count > 0)) return;
            _hint = fail;
            Refresh(false);
        }

        private static string ToppleName(Pos p) { return _b.IsShelf(p) ? Loc.T("nightrun.battle.menu_shelf") : GroundKindName(PoolsState.Thing(_b, p).Value.KindId); }

        private static void ClickLock(Door d, Pos p)
        {
            List<string> labels;
            List<Action> acts;
            LockChoices(d.Id, out labels, out acts);
            if (labels.Count == 0)
            {
                _hint = Loc.T("nightrun.battle.lock_need_tool");
                Refresh(false);
                return;
            }
            OpenMenuList(p, LockTitle(), labels, acts);
        }

        private static string LockTitle() { return Loc.T("nightrun.battle.menu_locked_door"); }


        private static void LockChoices(int id, out List<string> labels, out List<Action> acts)
        {
            labels = new List<string>();
            acts = new List<Action>();
            if (_b.HasWire)
            {
                labels.Add(Loc.T("nightrun.battle.tool_wire"));
                acts.Add(() => Do(BattleAction.Unlock(id, false), Loc.T("nightrun.battle.unlock_fail_cost", _b.LockOpenCost(false))));
            }
            if (_b.HasCrowbar)
            {
                labels.Add(Loc.T("nightrun.battle.tool_crowbar"));
                acts.Add(() => Do(BattleAction.Unlock(id, true), Loc.T("nightrun.battle.unlock_fail_cost", _b.LockOpenCost(true))));
            }
        }





        private static void ClickAlarm(Pos p)
        {
            if (_b.Alarm.State == AlarmState.Cut) { _hint = Loc.T("nightrun.battle.alarm_already_cut"); Refresh(false); return; }
            if (_b.Alarm.State == AlarmState.Rung) { _hint = Loc.T("nightrun.battle.alarm_already_rung"); Refresh(false); return; }
            if (!_b.HasWireCutter) { _hint = Loc.T("nightrun.battle.alarm_need_cutter"); Refresh(false); return; }
            OpenMenu(p, Loc.T("nightrun.battle.menu_alarm"), Loc.T("nightrun.battle.menu_cut"), () => { Do(BattleAction.CutAlarm(), Loc.T("nightrun.battle.alarm_cut_fail", _b.AlarmCutAp)); }, null, null);
        }


        private static string AlarmInfo()
        {

            if (_b.Alarm.State == AlarmState.Cut) return Loc.T("nightrun.battle.alarm_info_cut");
            if (_b.Alarm.State == AlarmState.Rung) return Loc.T("nightrun.battle.alarm_info_rung");
            if (_b.SiteAlerted) return Loc.T("nightrun.battle.alarm_info_alerted");
            return _b.HasWireCutter ? Loc.T("nightrun.battle.alarm_info_cutter", _b.AlarmCutAp) : Loc.T("nightrun.battle.alarm_info_no_cutter");
        }

        internal static void OnCellClick(int x, int y, bool right = false)
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (_swallowClick) { _swallowClick = false; return; }
            SettleZoom();
            ProbeLog.Try("记格子点击", () => LogCellClick(x, y, right));

            if (_menu != null) { DropMenu(); return; }
            if (SquadClick(new Pos(x, y), right)) return;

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

            if (!right && u == null && LandingClick(p)) return;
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

                    BattleAction say;
                    ActDef talk = TalkAt(p, out say);
                    if (!right && talk != null)
                    {
                        ClearPending();
                        DoOnThing(talk, say);
                        return;
                    }
                    Unit who = u;
                    Action attack = () => MenuAttack(who);
                    var own = new MenuRows();

                    if (!_b.AcceptsGift(u))
                    {
                        own.Add(Loc.T("nightrun.battle.menu_attack"), attack);
                        ThingMenu(p, own, Name(u.Id), true, u.Id, AttackBlockedByAp(u));
                        if (_b.Masked && u.Mood != Mood.Hostile) { _hint = Loc.T("nightrun.rep.hint_masked_no_trade"); Refresh(false); }
                        return;
                    }
                    bool unaware = u.Mood == Mood.Unaware;
                    own.Add(Loc.T("nightrun.battle.menu_give"), () =>
                        {
                            _targetId = who.Id;
                            bool cartel = who.Def.IsCartel;
                            _hint = cartel ? (unaware ? Loc.T("nightrun.cartel.give_picked_cartel_unaware", Name(who.Id), _b.ChoreCost) : Loc.T("nightrun.cartel.give_picked_cartel", Name(who.Id), _b.ChoreCost))
                                : unaware ? Loc.T("nightrun.battle.give_picked_unaware", Name(who.Id), _b.ChoreCost) : Loc.T("nightrun.battle.give_picked", Name(who.Id), _b.ChoreCost);
                            Refresh(false);
                        });
                    own.Add(Loc.T("nightrun.battle.menu_attack"), attack);
                    ThingMenu(p, own, Name(u.Id), true, u.Id, AttackBlockedByAp(u), 1);
                    return;
                }
                if (right) return;
                if (_targetId == u.Id) _targetId = -1;

                if (_pendTargetId != u.Id)
                {
                    Unit foe = u;
                    var own = new MenuRows();
                    own.Add(Loc.T("nightrun.battle.menu_attack"), () => { if (!ShotgunAim(foe)) MenuAttack(foe); });
                    if (ThingMenu(p, own, Name(u.Id), false, u.Id, AttackBlockedByAp(u), 0)) return;
                }

                if (ShotgunAim(u)) return;
                if (_pendTargetId == u.Id)
                {
                    ClearPending();
                    Attack(u);
                    return;
                }
                PickFoe(u, Loc.T("nightrun.battle.select_ready"));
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

                if (!right && !_pendMove && _pendTargetId < 0 && (u != _b.Player || _targetId < 0) && ThingMenu(p)) return;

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
                bool canMove = p != _b.Player.Pos && CanDo(MoveTo(p), out moveWhy);
                Pos to = p;
                bool card = _b.GateCardAt(p);
                var own = new MenuRows();
                own.Add(Loc.T("nightrun.battle.menu_bandage"), () =>
                    {
                        _targetId = who.Id;
                        _hint = Loc.T("nightrun.battle.bandage_picked", Name(who.Id), _b.MyFirstAidCost);
                        Refresh(false);
                    });
                if (card) own.Add(Loc.T(_b.CaptainCardRoom ? "nightrun.security.menu_take_card" : "nightrun.gate.menu_take_card"), () => Do(BattleAction.TakeGateCard(), Loc.T(TakeCardFailKey())));
                else if (canMove) own.Add(Loc.T("nightrun.battle.btn_move"), () => { BattleAction move = MoveTo(to); string fail = MoveFail(to); ClearPending(); Do(move, fail); });
                ThingMenu(p, own, Loc.TN("nightrun.battle.menu_bleeding", lying.BleedOutLeft, Name(lying.Id), lying.BleedOutLeft), true);
                return;
            }

            if (CartelClick(p)) return;
            foreach (Container c in _b.Containers)
            {
                if (c != _b.ContainerAt(p)) continue;


                if (LootWindow.IsOpen && LootWindow.Box == c.Id) { LootWindow.Focus(); return; }
                Container box = c;
                Action search = () =>
                {
                    if (box.CardLocked && !_b.MyHasGateCard) { _hint = Loc.T("nightrun.security.prize_locked"); Refresh(false); return; }

                    Do(BattleAction.Search(box.Id), box.Emptied ? Loc.T(box.Remains ? "nightrun.remains.search_empty" : "nightrun.battle.search_empty")
                        : Loc.T(box.Remains ? "nightrun.remains.search_fail" : box.Cover ? "nightrun.battle.cover_search_fail" : "nightrun.battle.search_fail", _b.ChoreCost));
                };
                if (StillLocked(box)) { ClickLocked(box, p, search); return; }
                var own = new MenuRows();
                own.Add(Loc.T("nightrun.battle.menu_search"), search);
                if (!ThingMenu(p, own)) search();
                return;
            }
            Topple falls = _b.ToppleAt(p);
            if (falls != null) { ClickTopple(p, falls); return; }
            if (ThingMenu(p)) return;
            foreach (Door d in _b.Doors)
            {
                if (d.Pos != p || d.Open) continue;
                if (d.CardDept > 0) { ClickCardDoor(d, p); return; }
                if (d.Locked) { ClickLock(d, p); return; }
            }
            if (PushDoor(p)) return;
            if (_b.Alarm != null && _b.Alarm.Cell == p) { ClickAlarm(p); return; }

            if (_moveMode) { PickMove(p); return; }
            bool had = _pendMove || _pendTargetId >= 0;
            ClearPending();
            _hint = had ? Loc.T("nightrun.battle.cancelled") : Loc.T("nightrun.battle.move_right_hint");
            Refresh(false);
        }


        private static bool PushDoor(Pos p)
        {
            foreach (Door d in _b.Doors)
                if (d.Pos == p && !d.Open && d.CardDept == 0 && !d.Locked && !d.Shutter)
                {
                    Do(BattleAction.OpenDoor(d.Id), Loc.T("nightrun.battle.open_door_fail", _b.ChoreCost));
                    return true;
                }
            return false;
        }


        private static void MenuPicks(Unit who)
        {
            ClearPending();
            _pendTargetId = who.Id;
            _pendMenuId = who.Id;
        }


        private static void MenuAttack(Unit who)
        {
            if (_targetId == who.Id) _targetId = -1;

            Func<Pos, BattleAction> to;
            if (WouldCharge(who))
            {
                MenuPicks(who);
                if (LandingTarget(out to) == who)
                {
                    _hint = Loc.T("nightrun.battle.charge_picked", Name(who.Id), KeyBinds.Name(KeyBinds.Confirm));
                    Refresh(false);
                    return;
                }
                ClearPending();
            }

            MenuPicks(who);
            StrikeAsk ask = FastNow ? null : AskStrike();
            if (ask != null)
            {
                if (PlanAttack(who).Way != AttackWay.Melee) { Refresh(false); return; }
                StrikeOnPlay(ask);
            }
            ClearPending();
            Attack(who);
        }


        private static bool ShotgunAim(Unit t)
        {
            if (!ShotgunHandNow()) return false;
            if (BandHandNow()) EnterBand(t.Pos); else EnterFan(t.Pos);
            return true;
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

            string hitMul = _b.AimHitTextOf(null, 1), dmgMul = _b.AimDamageTextOf(null, 1);
            int over = _b.OverflowPctOf(aw), cost = _b.AimCost(_hand), st = _b.AimStaminaCost;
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
            return AimWhy() ?? Loc.T("nightrun.battle.aim_fail");
        }


        private static string AimFailKeyText() { return AimFailText(); }


        private static string AttackBlocked(Unit t)
        {
            if (WayOf(t) != AttackWay.Charge) return RefusedText(StrikeAction(t), false);
            AttackPlan plan = PlanAttack(t);
            if (plan.Ok) return null;
            return MeleeNoCell(MeleeHand(), t) ? Loc.T("nightrun.battle.attack_no_cell") : Loc.T("nightrun.battle.attack_charge_fail");
        }


        private static int ZapGunHand()
        {
            WeaponSpec w = _b.WeaponInHand(_hand);
            return w != null && w.Zap == ZapKind.StunGun ? _hand : -1;
        }


        private static bool MeleeNoCell(int hand, Unit t)
        {
            return PlayScreen.Asked.Quote(Mine(BattleAction.Melee(hand, t.Id))).NoCell;
        }





        private static bool AttackBlockedByAp(Unit t)
        {
            return RefusedForAp(StrikeAction(t));
        }







        private static void Attack(Unit t)
        {
            ProbeLog.Try("槽里的电池变了就重读", () => RunSession.ResyncHandCells());
            AttackPlan plan = PlanAttack(t);
            switch (plan.Way)
            {
                case AttackWay.Zap:

                    if (plan.Ok) { Do(plan.Action, ""); return; }
                    _hint = RefusedText(plan.Action, true);
                    _pendTargetId = t.Id;
                    Refresh(false);
                    return;
                case AttackWay.Shoot:
                    if (plan.Ok) { Do(plan.Action, ""); return; }
                    if (plan.Band) { EnterBand(t.Pos); return; }
                    _hint = RefusedText(plan.Action, true);

                    _pendTargetId = t.Id;
                    Refresh(false);
                    return;
                case AttackWay.Melee:
                    Do(plan.Action, RefusedText(plan.Action, true) ?? "");
                    return;
            }
            if (plan.NoCell) { _hint = Loc.T("nightrun.battle.attack_no_cell"); Refresh(false); return; }
            if (plan.Ok) { Do(plan.Action, ""); return; }
            ActionQuote cq = PlayScreen.Asked.Quote(Mine(plan.Action));
            if (cq.ShortOfAp) NoAp();
            string cfail = ChargeCostWhy(cq.Why) ?? Loc.T("nightrun.battle.attack_charge_fail");
            _hint = cq.ShortOfAp ? OrEndTurn(cfail) : cfail;
            Refresh(false);
        }





        private static string OrEndTurn(string fail)
        {
            return _b != null && _b.Player != null && _b.MyAp <= 0 ? Loc.T("nightrun.battle.ap_out_end", KeyBinds.Name(KeyBinds.EndTurn)) : fail;
        }





        internal static bool UseItem(ItemKind kind)
        {
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(kind))) return false;
            HeroFirst();
            Unit p = _b.Hero;

            Unit t = Target();
            if (ItemKinds.Thrown(kind)) { BeginThrow(kind, null); return false; }

            if (kind == ItemKind.Food || kind == ItemKind.Water || kind == ItemKind.ZeroChew && t != null && !t.Down)
            {


                string no = (t == null || t.Down) && p.Needs == null ? Loc.T("nightrun.run.food_in_room")
                          : t == null || t.Down ? Loc.T("nightrun.battle.give_no_target")
                          : RefusedSay(WhySay.Give, BattleAction.Give(t.Id, kind), "nightrun.battle.give_fail");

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
                string no = RefusedSay(WhySay.Rescue, BattleAction.Rescue(t.Id, kind), "nightrun.battle.rescue_fail");
                if (no != null) { _hint = no; Refresh(false); return false; }
                bool saved = Do(BattleAction.Rescue(t.Id, kind), Loc.T("nightrun.battle.rescue_fail"));
                if (saved) _targetId = -1;
                return saved;
            }
            string why;
            if (kind == ItemKind.Caffeine)
                return Do(BattleAction.Use(kind), (CanDo(BattleAction.Use(kind), out why) ? null : WhyText.Say(WhySay.Caffeine, why))
                    ?? Loc.T("nightrun.battle.caffeine_fail"));

            if (kind == ItemKind.ZeroChew)
            {
                ActionQuote zq = PlayScreen.Asked.Quote(Mine(BattleAction.Use(kind)));
                why = zq.Why;
                return Do(BattleAction.Use(kind), WhyText.Say(WhySay.ZeroChew, why, zq.Need, p.Needs != null, (Func<int>)(() => p.Needs.AppetiteRooms))
                    ?? Loc.T("nightrun.battle.zerochew_fail"));
            }
            if (kind == ItemKind.Naloxone)
            {
                ActionQuote nq = PlayScreen.Asked.Quote(Mine(BattleAction.Use(kind)));
                why = nq.Why;
                return Do(BattleAction.Use(kind), WhyText.Say(WhySay.Naloxone, why, nq.Need) ?? Loc.T("nightrun.run.no_naloxone"));
            }
            ActionQuote uq = PlayScreen.Asked.Quote(Mine(BattleAction.Use(kind)));
            return Do(BattleAction.Use(kind), uq.ShortOfAp
                ? Loc.T("nightrun.battle.bandage_ap", uq.Need)
                : Loc.T("nightrun.battle.bandage_unneeded"));
        }


        private static string RefusedSay(WhySay where, BattleAction a, string fail)
        {
            ActionQuote q = PlayScreen.Asked.Quote(Mine(a));
            return q.Allowed ? null : WhyText.Say(where, q.Why, q.Need) ?? Loc.T(fail);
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
            if (!PlayScreen.Fighting) return false;
            Unit t = Target();
            return t != null && !t.Down;
        }


        private static string _doseName = "";

        private static string _drinkName = "";





        internal static bool Ingest(Dose d, string name)
        {
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", name)) return false;
            _doseName = name ?? "";
            string why;
            BattleAction a = BattleAction.Ingest(d);
            CanDo(a, out why);
            int need = PlayScreen.Asked.Quote(Mine(a)).Need;
            string fail = WhyText.Say(WhySay.Ingest, why, _doseName, need)
                        ?? Loc.T("nightrun.battle.use_fail");
            return Do(a, fail);
        }


        internal static bool ReadyForUseMenu(ItemKind kind, string name)
        {
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying(BusyKey(kind), name)) return false;
            CloseMenu();
            Refresh(false);
            return true;
        }










        private static bool RefuseWhilePlaying(string key, string what)
        {
            if (!_playing) return false;
            string text = Loc.T(key);
            if (_sayRoot != null) ShowSay(text);
            ProbeLog.Line("[战斗] 动画播放中要用 " + what + "：不办，提示行写“" + text + "”");
            return true;
        }


        private static string BusyKey(ItemKind? kind)
        {
            return kind == ItemKind.Food ? "nightrun.battle.busy_eat" : kind == ItemKind.Water ? "nightrun.battle.busy_drink" : "nightrun.battle.busy_use";
        }


        internal static bool RefuseSettling(ItemKind? kind, string what)
        {
            return RefuseWhilePlaying(BusyKey(kind), what);
        }

        internal static bool Consume(BattleAction a, string drinkName = null)
        {
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying(BusyKey(a.Type == ActionType.Eat ? ItemKind.Food : ItemKind.Water), a.Type == ActionType.Eat ? "食物" : "水")) return false;

            _drinkName = drinkName ?? "";
            string why;
            CanDo(a, out why);
            bool eat = a.Type == ActionType.Eat;
            int need = PlayScreen.Asked.Quote(Mine(a)).Need;
            string fail = WhyText.Say(WhySay.Consume, why, eat, need)
                        ?? (eat ? Loc.T("nightrun.battle.eat_fail") : Loc.T("nightrun.battle.drink_fail"));
            return Do(a, fail);
        }
    }
}
