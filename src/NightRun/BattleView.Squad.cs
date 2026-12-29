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
        private const float SlotW = 100f, SlotH = 105f, SlotGap = 5f, SquadEdge = 7f, SquadTitleH = 34f, SquadTitleW = 310f;

        private static RectTransform _squadRoot, _squadMarks, _allyRoot;
        private static string _squadSig, _allySig;
        private static float _padL, _padB;
        private static float _squadB, _upperPad;
        private static readonly List<int> _squad = new List<int>();
        private static readonly List<int> _apBars = new List<int>();
        private static readonly List<Image[]> _squadWarn = new List<Image[]>();
        private static int _squadFor = -1;
        private static Battle _squadOn;
        private static CanvasGroup _squadFade;


        private static bool SquadOn { get { return _squad.Count > 1; } }

        private static int ApBarOf(int id)
        {
            int i = _squad.IndexOf(id);
            return i < 0 ? 0 : _apBars[i];
        }

        private static IEnumerable<Unit> SquadUnits()
        {
            foreach (int id in _squad) { Unit u = _b.Find(id); if (u != null) yield return u; }
        }
        private static RectTransform _allySide;
        private static string _allySideSig;


        private static void DrawAllySide()
        {
            if (_allySide == null) return;
            Unit u = _b.Player;
            List<string> rows = Directing ? AllyRows(u) : null;
            float top = SideCol.HeadH + 6f, h = HandsBottom - top;
            string sig = rows == null ? "" : u.Id + "|" + h + "|" + string.Join("\n", rows.ToArray());
            if (sig == _allySideSig) return;
            _allySideSig = sig;
            Clear(_allySide);
            if (rows == null) return;
            Ui.Box(_allySide, 0f, top, InfoW, h, Ui.Panel).raycastTarget = true;
            Ui.Box(_allySide, 0f, top, InfoW, 34f, Ui.PanelLight);
            Ui.Text(_allySide, 8f, top + 3f, InfoW - 16f, 28f, 18f, TextAlignmentOptions.Center, Ui.Ink, Name(u.Id));
            const float pw = 96f, ph = 88f;
            float py = top + 44f;
            Ui.Box(_allySide, SideCol.Pad, py, pw, ph, Ui.Off);
            string key = AllyPicture(u);
            Sprite s = key != null ? Art.Get(key) : null;
            if (s != null)
            {
                float fit = Mathf.Min((pw - 8f) / s.rect.width, (ph - 8f) / s.rect.height), k = fit >= 1f ? Mathf.Floor(fit) : fit;
                float w = s.rect.width * k, sh = s.rect.height * k;
                Image img = Ui.Box(_allySide, SideCol.Pad + Mathf.Round((pw - w) / 2f), py + Mathf.Round((ph - sh) / 2f), w, sh, Color.white);
                img.sprite = s;
            }
            TextMeshProUGUI t = Ui.Text(_allySide, SideCol.Pad + pw + 10f, py, InfoW - pw - 2f * SideCol.Pad - 10f, top + h - py - 6f, 16f, TextAlignmentOptions.TopLeft, Ui.Ink,
                string.Join("\n", rows.ToArray()));
            t.enableAutoSizing = true;
            t.fontSizeMin = 12f; t.fontSizeMax = 16f;
        }


        private static bool Directing { get { return _b.Player.Id != Battle.HeroId; } }


        private static void AskSquad()
        {
            if (_squadFor == PlayScreen.Version && _squadOn == _b) return;
            _squadFor = PlayScreen.Version;
            _squadOn = _b;
            _squad.Clear();
            _apBars.Clear();
            bool mate = false;
            foreach (Unit u in _b.Units) if (IsMate(u) && !u.Down) { mate = true; break; }
            if (!mate) return;
            foreach (Unit u in AllyRules.Controllables(_b)) _squad.Add(u.Id);
            foreach (Unit u in SquadUnits()) _apBars.Add(AllyRules.ApBar(_b, u));
        }

        private static void DrawSquad()
        {
            if (_b == null || _squadRoot == null) return;
            AskSquad();
            DrawSquadMarks();
            var sig = new System.Text.StringBuilder();
            sig.Append(AreaH).Append('|').Append(_b.Player.Id).Append(_endArmed ? 'w' : '.');
            if (SquadOn) foreach (Unit u in SquadUnits()) sig.Append(u.Id).Append(',').Append(u.Hp).Append('/').Append(u.MaxHp).Append(',').Append(u.AP).Append('/').Append(ApBarOf(u.Id)).Append(';');
            else sig.Length = 0;
            if (sig.ToString() == _squadSig) return;
            _squadSig = sig.ToString();
            Clear(_squadRoot);
            _squadWarn.Clear();
            if (!SquadOn) { SetSquadPad(0f, 0f); return; }

            Rect bar = SquadRect().Value;
            float top = bar.yMax - SlotH;
            Unit held = _b.Player;
            float titleW = bar.width, titleY = bar.yMin;
            Ui.Box(_squadRoot, SquadEdge, titleY, titleW, SquadTitleH, Ui.PanelDark, true);
            Ui.Frame(_squadRoot, SquadEdge, titleY, titleW, SquadTitleH, 2f, Ui.Cyan);
            TextMeshProUGUI t = Ui.Text(_squadRoot, SquadEdge + 8f, titleY, titleW - 16f, SquadTitleH, 17f, TextAlignmentOptions.Left, Ui.Ink,
                Bold(Name(held.Id)) + "  " + Lb(Loc.T("nightrun.battle.hud_hp")) + " " + held.Hp + "/" + held.MaxHp + "  " + Lb(Loc.T("nightrun.battle.hud_ap")) + " " + held.AP + "/" + ApBarOf(held.Id));
            t.enableWordWrapping = false;
            t.enableAutoSizing = true;
            t.fontSizeMin = 11f; t.fontSizeMax = 17f;
            for (int i = 0; i < _squad.Count; i++) DrawSlot(_b.Find(_squad[i]), SquadEdge + i * (SlotW + SlotGap), top);
            SetSquadPad(SquadEdge + titleW, SquadEdge + bar.height);
        }


        private static Rect? SquadRect()
        {
            if (!SquadOn) return null;
            float w = Mathf.Max(SquadTitleW, _squad.Count * SlotW + (_squad.Count - 1) * SlotGap), h = SlotH + SlotGap + SquadTitleH;
            return new Rect(SquadEdge, BoardY + AreaH - SquadEdge - h, w, h);
        }

        private static void DrawSlot(Unit u, float x, float y)
        {
            bool held = u == _b.Player;
            int id = u.Id;
            UiButton b = Ui.Button(_squadRoot, x, y, SlotW, SlotH, "", 13f, () => TakeControl(id, "小队栏"));
            b.DevName = "squad_" + id;
            b.PrimaryBg = new Color(0.15f, 0.30f, 0.36f, 1f);
            if (!held) b.EdgeOn = Ui.RustDim;
            b.Set("", true, held);
            string key = u.Id == Battle.HeroId ? "nr_player" : AllyPicture(u);
            Sprite s = key != null ? Art.Get(key) : null;
            if (s != null)
            {

                float fit = Mathf.Min(72f / s.rect.width, 62f / s.rect.height), k = fit >= 1f ? Mathf.Floor(fit) : fit;
                float w = s.rect.width * k, h = s.rect.height * k;
                Image img = Ui.Box(b.transform, Mathf.Round((SlotW - w) / 2f), Mathf.Round(6f + (62f - h) / 2f), w, h, Color.white);
                img.sprite = s;
            }
            else Ui.Text(b.transform, 4f, 6f, SlotW - 8f, 62f, 16f, TextAlignmentOptions.Center, Ui.Ink, Name(u.Id));
            var root = (RectTransform)b.transform;
            float inner = SlotW - 12f;
            Ui.Box(root, 6f, 74f, inner, 10f, Ui.Off);
            Ui.Box(root, 6f, 74f, Mathf.Round(inner * Mathf.Clamp01(u.Hp / (float)Mathf.Max(1, u.MaxHp))), 10f, MeHpColor(u.Hp * 100 / Mathf.Max(1, u.MaxHp)));
            DrawApPips(root, 6f, 89f, inner, 9f, u.AP, ApBarOf(u.Id));
            if (!held && u.AP <= 0) b.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
            if (_endArmed && u.AP > 0) _squadWarn.Add(Ui.Frame(b.transform, 0f, 0f, SlotW, SlotH, 3f, Ui.Warn));
        }


        private static void DrawApPips(Transform parent, float x, float y, float w, float h, int ap, int max)
        {
            int n = Mathf.Max(1, max);
            if ((w - (n - 1) * 2f) / n < 2f)
            {
                Ui.Box(parent, x, y, w, h, Ui.Off);
                if (ap > 0) Ui.Box(parent, x, y, Mathf.Max(2f, Mathf.Round(w * Mathf.Clamp01(ap / (float)n))), h, MachineryStyle.PROGRESS_FILL);
                return;
            }
            Image[] pips = Ui.Pips(parent, x, y, n, (w - (n - 1) * 2f) / n, h, 2f);
            Ui.SetPips(pips, ap, MachineryStyle.PROGRESS_FILL);
        }


        private static bool SquadSpent()
        {
            if (SquadOn) foreach (Unit u in SquadUnits()) if (u.AP > 0) return false;
            return _b.SpentAll;
        }


        private static void DrawSquadMarks()
        {
            if (_squadMarks == null) return;
            Clear(_squadMarks);
            if (!SquadOn || !KeysReady()) return;

            if (!_introOn && _rangeLayer != null && _squadMarks.GetSiblingIndex() < _rangeLayer.GetSiblingIndex()) _squadMarks.SetSiblingIndex(_rangeLayer.GetSiblingIndex());
            foreach (Unit u in SquadUnits())
            {
                bool held = u == _b.Player;
                if (!held && (u.Pos.X != _hoverX || u.Pos.Y != _hoverY)) continue;
                var c = new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, held ? 1f : 0.45f);
                float x = _ox + u.Pos.X * _cell + 2f, y = _oy + u.Pos.Y * _cell + 2f, w = _cell - 4f, len = Mathf.Round(_cell * 0.22f), th = 3f;
                for (int i = 0; i < 4; i++)
                {
                    bool r = (i & 1) != 0, d = (i & 2) != 0;
                    Ui.Box(_squadMarks, r ? x + w - len : x, d ? y + w - th : y, len, th, c);
                    Ui.Box(_squadMarks, r ? x + w - th : x, d ? y + w - len : y, th, len, c);
                }
            }
        }


        private static void SetUpperRowPad(float down)
        {
            _upperPad = down;
            MenuOverBar(down > 0f);
            SetSquadPad(_padL, _squadB);
        }

        private static void SetSquadPad(float left, float squadDown)
        {
            _squadB = squadDown;
            float down = Math.Max(squadDown, _upperPad);
            if (left == _padL && down == _padB) return;
            _padL = left; _padB = down;
            float x = Mathf.Clamp(_px, -_padL, _pxMax), y = Mathf.Clamp(_py, 0f, _pyMax + _padB);
            _tpx = Mathf.Clamp(_tpx, -_padL, _pxMax);
            _tpy = Mathf.Clamp(_tpy, 0f, _pyMax + _padB);
            if (x == _px && y == _py) return;
            _px = x; _py = y;
            ApplyPan();
        }


        private static void SquadTick()
        {
            if (!SquadOn || _squadFade == null) return;
            bool covered = false;
            float top = BoardY + AreaH - _squadB;
            foreach (Unit u in _b.Units)
            {
                if (u.Down) continue;
                Pos p = PosOf(u.Id);
                float x = _ox + p.X * _cell - _px, y = _oy + p.Y * _cell - _py;
                if (x < _padL && y + _cell > top) { covered = true; break; }
            }
            float want = covered ? 0.35f : 1f;
            if (_squadFade.alpha != want) _squadFade.alpha = want;
            if (_squadWarn.Count == 0) return;
            bool lit = (int)(Time.unscaledTime * 3f) % 2 == 0;
            foreach (Image[] frame in _squadWarn) foreach (Image i in frame) if (i != null && i.enabled != lit) i.enabled = lit;
        }


        private static bool TakeControl(int id, string how)
        {
            if (RefuseWhilePlaying(BusyActKey, how)) return false;
            if (!KeysReady() || _thinking || _b.Player.Id == id) return false;
            CloseMenu();
            ClearPending();
            _targetId = -1;
            _hint = null;
            RoomRecorder r = RunSession.Rec;
            bool ok = r != null ? r.Select(_b, id) : AllyRules.Select(_b, id);
            if (!ok) return false;
            ProbeLog.Line("[战斗] 换人（" + how + "）：现在操控 " + Name(id));
            Refresh(true);
            return true;
        }


        private static void HeroFirst()
        {
            if (_b != null && !_b.IsOver && Directing) TakeControl(Battle.HeroId, "背包");
        }


        private static Unit SquadAt(Pos p)
        {
            if (!SquadOn) return null;
            foreach (Unit u in SquadUnits()) if (!u.Down && u.Pos == p) return u;
            return null;
        }






        private static bool SquadClick(Pos p, bool right)
        {
            Unit mine = right ? null : SquadAt(p);
            if (mine != null && mine != _b.Player && _throwKind == null && _trapMode != SkillPickPopper)
            {
                if (_actPick != null && ActClick(p)) return true;
                int id = mine.Id;
                Action take = () => TakeControl(id, "地图");
                var own = new MenuRows();
                own.Add(Loc.T("nightrun.squad.menu_control"), take);
                if (!ThingMenu(p, own, Name(id))) take();
                return true;
            }
            if (_actPick != null)
            {
                if (right) Cancel();
                else if (!ActClick(p)) { _hint = Loc.T("nightrun.squad.act_pick", ActName(_actPick)); Refresh(false); }
                return true;
            }
            if (!Directing) return false;
            if (!right && ThingMenu(p)) return true;
            if ((right || _moveMode) && _b.UnitAt(p) == null) { PickMove(p); return true; }
            if (_pendMove || _moveMode) { ClearPending(); _hint = Loc.T("nightrun.battle.cancelled"); Refresh(false); }
            return true;
        }



        private static ActDef _actPick;
        private static BattleAction? _actAt;

        private static long _actPack;
        private static ActionForecast _actFore;
        private static void ClearActPick() { _actPick = null; _actAt = null; _actPack = 0; TellHeads(null); }

        private static void TellHeads(ActionForecast f)
        {
            bool heads = _actFore != null && _actFore.Reshown.Count > 0 || f != null && f.Reshown.Count > 0;
            _actFore = f;
            if (!heads) return;
            RebuildSoon();
            if (!_playing) FlushRebuild();
        }


        private static Unit ActTold(int id)
        {
            if (_actFore == null || !_actAt.HasValue) return null;
            foreach (Unit u in _actFore.Reshown) if (u.Id == id) return u;
            return null;
        }


        private static void DrawAllyBar()
        {
            if (_allyRoot == null || _btnMove == null) return;
            bool mine = Directing;
            bool walks = !mine || _b.MoveCellsOf(_b.Player) > 0;
            _btnMove.gameObject.SetActive(walks);
            _btnFire.gameObject.SetActive(!mine);
            _btnCharge.gameObject.SetActive(!mine);
            _btnAim.gameObject.SetActive(!mine);
            _btnBreathe.gameObject.SetActive(!mine);
            if (_skillRoot != null) _skillRoot.gameObject.SetActive(!mine);
            List<ActDef> acts = mine ? ActRules.Buttons(_b, _b.Player) : null;
            List<ActSlot> slots = mine ? ActRules.Slots(acts, 0, _b) : null;
            int n = mine ? slots.Count + (walks ? 1 : 0) : 0;
            PlaceHint(mine ? 0 : _leaveSlots);
            SetUpperRowPad((mine ? n > BarRowMax : _heroTwoRows) ? BarRowStep : 0f);
            var sig = mine ? _b.Player.Id + ":" + walks : "";
            if (mine) foreach (ActDef d in acts) sig += "," + d.Id;
            if (sig != _allySig)
            {
                if (mine || !string.IsNullOrEmpty(_allySig)) _btnTip = null;
                _allySig = sig;
                ForgetSlotButtons(_allyRoot);
                Clear(_allyRoot);
                if (mine)
                {
                    UpperBack(_allyRoot, _barPermX - GroupEdge, SkillGroupW(BarRowMax), n, Ui.Cyan);
                    for (int i = 0; i < slots.Count; i++)
                        AddSlotButton(_allyRoot, BarSlot((walks ? 1 : 0) + i, _barPermX), BarIconW, slots[i]);
                }
            }
        }

        private static readonly List<KeyValuePair<ActDef, UiButton>> _actBtns = new List<KeyValuePair<ActDef, UiButton>>();

        private static UiButton AddActButton(RectTransform root, Vector2 at, float w, ActDef d)
        {
            UiButton b = IconButton(root, Mathf.Round(at.x), at.y, w, HandRowH, d.Icon ?? "", Loc.T(d.NameKey), () => PressAct(d), () => ActTip(d));
            int no = ActNo(d);
            if (no > 0) Ui.Text(b.transform, w - 20f, HandRowH - 21f, 16f, 18f, 14f, TMPro.TextAlignmentOptions.BottomRight, Ui.Ink, no.ToString()).name = ActNoName;
            _actBtns.Add(new KeyValuePair<ActDef, UiButton>(d, b));
            return b;
        }

        private const string ActNoName = "act_no";



        private static readonly List<KeyValuePair<ActSlot, UiButton>> _groupBtns = new List<KeyValuePair<ActSlot, UiButton>>();

        private static UiButton AddSlotButton(RectTransform root, Vector2 at, float w, ActSlot slot)
        {
            if (slot.Group == null) return AddActButton(root, at, w, slot.Acts[0]);
            string icon = slot.Icon;
            if (icon == null || Art.Get(icon) == null)
            {
                ProbeLog.Line("[模组] " + slot.Acts[0].Source + " 的按钮组 " + slot.Group + (icon == null ? " 没写 group_icon" : " 的图 " + icon + " 找不到") + "，用自带的图");
                icon = "nr_icon_skill";
            }
            UiButton b = null;
            b = IconButton(root, Mathf.Round(at.x), at.y, w, HandRowH, icon, Loc.T(slot.Group), () => PressGroup(slot, b), () => Loc.T(slot.Group));
            _groupBtns.Add(new KeyValuePair<ActSlot, UiButton>(slot, b));
            return b;
        }


        private static void ForgetSlotButtons(Transform root)
        {
            _actBtns.RemoveAll(kv => kv.Value == null || kv.Value.transform.parent == root);
            _groupBtns.RemoveAll(kv => kv.Value == null || kv.Value.transform.parent == root);
        }


        private static void PressGroup(ActSlot slot, UiButton button)
        {
            if (!KeysReady()) return;
            if (_menu != null && _menuFor == button) { CloseMenu(); Refresh(false); return; }
            if (slot.Acts.Contains(_actPick)) { Cancel(); return; }
            ClearPending();
            var rows = new MenuRows();
            foreach (ActDef one in slot.Acts)
            {
                ActDef d = one;
                rows.Add(ActMenuText(d), () => PressAct(d), !ActRules.Button(_b, _b.Player, d).Allowed, () => ActTip(d));
            }
            OpenMenuList(_b.Player.Pos, Loc.T(slot.Group), rows.Labels, rows.Acts, look: new MenuLook { Cols = 2, Above = button, Dim = rows.Dim, Tips = rows.Tips });
            _menuFor = button;
        }




        private static List<ActDef> ThingsAt(Pos p)
        {
            bool busy = _throwKind != null || _laserPick || _trapMode != 0 || FanOn() || _actPick != null || _moveMode && _b.Grid.Walkable(p);
            return busy ? new List<ActDef>() : ActRules.ThingButtons(_b, _b.Player, p);
        }


        private static ActionQuote ThingQuote(ActDef d, Pos p)
        {
            BattleAction a = BattleAction.Registered(d.Id, _b.Player.Id);
            a.Cell = p;
            return PlayScreen.Asked.Quote(a);
        }






        private static bool ThingMenu(Pos p, MenuRows own = null, string title = null, bool always = false, int attackId = -1, bool attackDim = false, int noApRow = -1)
        {
            List<ActDef> list = ThingsAt(p);
            if (list.Count == 0 && !always) return false;
            var rows = own ?? new MenuRows();
            if (list.Count > 0)
            {
                ProbeLog.Try("友方物品对账", () => AllyGear.Pull("点东西时"));
                ClearPending();
            }
            foreach (ActDef one in list)
            {
                ActDef d = one;
                BattleAction a = BattleAction.Registered(d.Id, _b.Player.Id);
                a.Cell = p;
                ActionQuote q = ThingQuote(d, p);
                rows.Add(q.Allowed ? ActMenuText(d, p) : ActName(d) + "　" + ActWhy(q), () => DoOnThing(d, a), !q.Allowed, () => ActTip(d, p, q));
            }
            OpenMenuList(p, title ?? ThingName(p, list[0]), rows.Labels, rows.Acts, attackId, attackDim, new MenuLook { Dim = rows.Dim, Tips = rows.Tips, NoApRow = noApRow });
            return true;
        }


        private sealed class MenuRows
        {
            public readonly List<string> Labels = new List<string>();
            public readonly List<Action> Acts = new List<Action>();
            public readonly List<bool> Dim = new List<bool>();
            public readonly List<Func<string>> Tips = new List<Func<string>>();
            public void Add(string label, Action act, bool dim = false, Func<string> tip = null) { Labels.Add(label); Acts.Add(act); Dim.Add(dim); Tips.Add(tip); }
        }

        private static string ApText(int ap) { return Loc.T("nightrun.squad.act_ap", ap); }


        private static string ActMenuText(ActDef d, Pos? at = null)
        {
            ActLabel l = ActRules.Label(_b, _b.Player, d, at);
            return l.Ap != null ? ActName(d) + "　" + ApText(l.Ap.Value) : ActName(d);
        }


        private static string ThingName(Pos p, ActDef d)
        {
            Dictionary<string, object> row = ActRules.ThingAt(_b, _b.Player, d, p);
            string kind = row == null ? "box" : (string)row["kind"];
            if (kind == "box") return Loc.T("nightrun.battle.box_title");
            if (kind == "unit") return Name((int)row["id"]);
            if (kind == "cell")
            {
                Terrain t = _b.Grid.Get(p);
                return Loc.T(t == Terrain.FullCover ? "nightrun.battle.menu_wall" : t == Terrain.HalfCover ? "nightrun.battle.menu_cover" : "nightrun.battle.menu_floor");
            }

            return kind == GroundKinds.CardPatch.Id ? GroundName(PoolsState.On(_b, p).Value) : GroundKindName(kind);
        }

        private static void DoOnThing(ActDef d, BattleAction a)
        {
            Action<long> go = pack => { BattleAction x = a; x.Pack = pack; Do(x, Loc.T("nightrun.skill.why_fail")); };
            WithPack(d, a.Cell, go);
        }


        private static void WithPack(ActDef d, Pos at, Action<long> go)
        {
            List<AllyPack> packs = ActRules.Packs(_b, d);
            if (packs.Count > 1) PickPack(d, packs, go, at);
            else go(0);
        }


        private static int ActNo(ActDef d)
        {
            int at = 0, all = 0;
            List<ActDef> acts = ActRules.Buttons(_b, _b.Player);
            if (!acts.Contains(d)) acts = ActRules.Buttons(_b, _b.Hero);
            foreach (ActDef o in acts)
            {
                if (o.NameKey != d.NameKey) continue;
                all++;
                if (o == d) at = all;
            }
            return all > 1 ? at : 0;
        }


        private static string ActName(ActDef d) { int no = ActNo(d); return no > 0 ? Loc.T(d.NameKey) + " " + no : Loc.T(d.NameKey); }


        private static void DrawActStates()
        {
            foreach (KeyValuePair<ActSlot, UiButton> kv in _groupBtns)
            {
                if (kv.Value == null || !kv.Value.gameObject.activeInHierarchy) continue;
                bool on = kv.Key.Acts.Contains(_actPick) || _menu != null && _menuFor == kv.Value;
                SetBtn(kv.Value, Loc.T(kv.Key.Group), on || kv.Key.Acts.Exists(d => ActRules.Button(_b, _b.Player, d).Allowed), on);
            }
            foreach (KeyValuePair<ActDef, UiButton> kv in _actBtns)
            {
                if (kv.Value == null || !kv.Value.gameObject.activeInHierarchy) continue;
                bool on = _actPick == kv.Key;
                bool can = on || ActRules.Button(_b, _b.Player, kv.Key).Allowed;
                SetBtn(kv.Value, Loc.T(kv.Key.NameKey), can, on);
                Transform no = kv.Value.transform.Find(ActNoName);
                if (no != null) no.GetComponent<TMPro.TextMeshProUGUI>().color = on ? Ui.PanelDark : can ? Ui.Ink : Ui.Dim;
            }
        }

        private static string ActWhy(ActionQuote q)
        {
            if (q.Says != null) return Loc.T(q.Says.Key, q.Says.Args);
            return WhyText.Of(q.Why, ActionType.Registered, q.Need);
        }


        private static string ActTip(ActDef d, Pos? at = null, ActionQuote? asked = null)
        {
            if (_b == null || _b.Player == null) return "";
            ActLabel l = ActRules.Label(_b, _b.Player, d, at);
            var small = new List<string>();
            if (l.Ap != null) small.Add(ApText(l.Ap.Value));
            if (l.Stamina > 0) small.Add(Loc.T("nightrun.squad.act_stamina", l.Stamina));
            if (l.Reach != null) small.Add(l.Reach.Value <= 1 ? Loc.T("nightrun.squad.act_near") : Loc.T("nightrun.squad.act_reach", l.Reach.Value));
            string head = small.Count == 0 ? ActName(d) : Loc.T("nightrun.squad.act_head", ActName(d), string.Join(Loc.T("nightrun.squad.act_sep"), small.ToArray()));
            ActionQuote q = asked ?? ActRules.Button(_b, _b.Player, d);
            return BtnTip(l.Desc != null ? Loc.T("nightrun.squad.act_line", head, Loc.T(l.Desc.Key, l.Desc.Args)) : head, q.Allowed ? null : ActWhy(q));
        }

        private static void PressAct(ActDef d)
        {
            if (!KeysReady()) return;
            if (_actPick == d) { Cancel(); return; }
            ActionQuote q = ActRules.Button(_b, _b.Player, d);
            if (!q.Allowed) { _hint = ActWhy(q); Refresh(false); return; }
            CloseMenu();
            ClearPending();
            WithPack(d, _b.Player.Pos, pack => StartAct(d, pack));
        }


        private static void PickPack(ActDef d, List<AllyPack> packs, Action<long> go, Pos at)
        {
            var labels = new List<string>();
            var acts = new List<Action>();
            var names = new List<string>();
            foreach (AllyPack p in packs)
            {
                AllyText small = AllyItems.Small(_b, p);
                names.Add(AllyGear.NameOf(p) + (small != null ? "　" + Loc.T(small.Key, small.Args) : ""));
            }
            for (int i = 0; i < packs.Count; i++)
            {
                AllyPack p = packs[i];
                long no = p.No;
                AllyText says;
                string why = AllyItems.Why(_b, p, out says), label = names[i];
                Unit u = names.IndexOf(label) != names.LastIndexOf(label) ? AllyItems.Shown(_b, p) : null;
                if (u != null) label += "　" + Loc.T("nightrun.squad.pack_hp", u.Hp, u.MaxHp);
                string bad = why == null ? null : says != null ? Loc.T(says.Key, says.Args) : WhyText.Of(why, ActionType.Registered, 0);
                labels.Add(bad == null ? label : label + "　" + bad);
                acts.Add(() => { if (bad == null) go(no); else { _hint = bad; Refresh(false); } });
            }
            OpenMenuList(at, ActName(d), labels, acts);
        }

        private static void StartAct(ActDef d, long pack)
        {
            ClearPending();
            _actPack = pack;
            if (d.Pick == ActPick.None) { BattleAction go = BattleAction.Registered(d.Id, _b.Player.Id); go.Pack = pack; _actPack = 0; Do(go, Loc.T("nightrun.skill.why_fail")); return; }
            _actPick = d;
            _hint = Loc.T("nightrun.squad.act_pick", ActName(d));
            Refresh(false);
        }


        private static bool ActOn(BattleAction a, Pos p)
        {
            if (_actPick.Pick != ActPick.Unit) return a.Cell == p;
            Unit t = _b.Find(a.TargetId);
            return t != null && t.Pos == p;
        }


        private static bool ActClick(Pos p)
        {
            foreach (BattleAction c in ActRules.Choices(_b, _b.Player, _actPick))
            {
                BattleAction a = c;
                a.Pack = _actPack;
                if (!ActOn(a, p)) continue;
                ProbeLog.Try("友方物品对账", () => AllyGear.Pull("选目标时"));
                ActionQuote q = PlayScreen.Asked.Quote(a);
                if (!q.Allowed) { _actAt = null; TellHeads(null); _hint = ActWhy(q); Refresh(false); return true; }
                if (_actAt.HasValue && ActOn(_actAt.Value, p)) return ActConfirm();
                _actAt = a;

                _hint = Loc.T("nightrun.squad.act_confirm", ActName(_actPick), q.Ap);
                ActionForecast f = PlayScreen.Asked.Forecast(a);
                if (!f.Quote.Allowed) { _actAt = null; TellHeads(null); _hint = ActWhy(f.Quote); Refresh(false); return true; }
                TellHeads(f);
                string hits = ActHits(f, _actPick.Pick == ActPick.Unit ? a.TargetId : -1);
                if (hits != "") _hint += "\n" + hits;
                else if (f.Chancy) _hint += " " + Loc.T("nightrun.squad.act_chancy");
                foreach (Unit u in f.Reshown) if (PinnedLeft(u) > 0) _hint += "\n" + Loc.TN("nightrun.squad.act_pins", PinnedLeft(u), Name(u.Id), PinnedLeft(u));
                if (f.Noticed.Count > 0) _hint += (hits != "" ? "　" : "\n") + Loc.T("nightrun.battle.mp_spotted", Names(f.Noticed));
                if (f.Looking.Count > 0) _hint += "\n" + Loc.T("nightrun.battle.mp_looking", Names(f.Looking));
                Refresh(false);
                return true;
            }
            return false;
        }


        private static string ActHits(ActionForecast f, int picked)
        {
            var who = new List<int>();
            foreach (HitForecast h in f.Hits) if (!who.Contains(h.OnId)) who.Add(h.OnId);
            var parts = new List<string>();
            foreach (int id in who)
            {
                int n = 0, lo = 100, hi = 0, dmg = 0;
                foreach (HitForecast h in f.Hits)
                {
                    if (h.OnId != id) continue;
                    int pct = (int)Math.Round(h.Odds * 100);
                    if (n++ == 0) dmg = h.Plain.Soak + h.Plain.ToHp;
                    lo = Math.Min(lo, pct); hi = Math.Max(hi, pct);
                }
                string odds = lo == hi ? lo + "%" : hi + "%~" + lo + "%", hurt = n > 1 ? dmg + "×" + n : dmg.ToString();
                parts.Add(who.Count == 1 && id == picked ? Loc.T("nightrun.squad.act_hit", odds, hurt) : Loc.T("nightrun.squad.act_hit_on", Name(id), odds, hurt));
            }
            return string.Join(Loc.T("nightrun.elite.sep"), parts.ToArray());
        }


        private static bool ActConfirm()
        {
            if (_actPick == null || !_actAt.HasValue) return false;
            BattleAction a = _actAt.Value;
            ClearPending();
            Do(a, Loc.T("nightrun.skill.why_fail"));
            return true;
        }

        private static string Names(List<int> ids)
        {
            var names = new List<string>();
            foreach (int id in ids) names.Add(Name(id));
            return Join(names);
        }


        private static void TintActPick()
        {
            if (_actPick == null) return;
            BattleAction? show = _actAt;
            foreach (BattleAction one in ActRules.Choices(_b, _b.Player, _actPick))
            {
                BattleAction a = one;
                a.Pack = _actPack;
                Pos at = a.Cell;
                if (_actPick.Pick == ActPick.Unit) at = _b.Find(a.TargetId).Pos;
                if (!_b.Grid.InBounds(at) || _tints[at.X, at.Y] == null) continue;
                _tints[at.X, at.Y].color = _actAt.HasValue && ActOn(_actAt.Value, at) ? TintTarget : TintPick;
                if (!show.HasValue && at.X == _hoverX && at.Y == _hoverY) show = a;
            }
            if (!show.HasValue) return;

            Color ring = TintActReach;
            foreach (Pos c in ActRules.Cells(_b, show.Value, true))
            {
                Image t = _tints[c.X, c.Y];
                if (t == null || !_b.Grid.Walkable(c) && _b.Grid.Get(c) != Terrain.HalfCover) continue;
                if (t.color.r == ring.r && t.color.g == ring.g) t.color = new Color(ring.r, ring.g, ring.b, Mathf.Min(0.45f, t.color.a + ring.a * 0.6f));
                else if (t.color.a == 0f) t.color = ring;
            }
            foreach (Pos c in ActRules.Cells(_b, show.Value)) if (_tints[c.X, c.Y] != null) _tints[c.X, c.Y].color = TintActHit;
        }

        private static readonly Color TintActHit = new Color(0.95f, 0.30f, 0.25f, 0.45f);
        private static readonly Color TintActReach = new Color(0.35f, 0.62f, 0.90f, 0.20f);

#if !NR_RELEASE

        internal static string DevSquadLine
        {
            get
            {
                if (_b == null) return "没开";
                return "栏 " + (SquadOn ? _squad.Count : 0) + " 格；操控 " + _b.Player.Id + "；余量 " + _padL + "," + _padB
                    + "；主角钮 " + (_btnFire != null && _btnFire.gameObject.activeSelf ? "开" : "关") + "；他的按钮 " + (Directing ? _actBtns.Count : 0)
                    + "；选目标 " + (_actPick == null ? "无" : _actPick.Id + (_actAt.HasValue ? " 已选" : "")) + "；等确认结束 " + (_endArmed ? "是" : "否")
                    + "；镜头挪开 " + (_px < 0f || _py > _pyMax ? "是" : "否");
            }
        }


        internal static bool DevActPress(string id)
        {
            foreach (KeyValuePair<ActDef, UiButton> kv in _actBtns) if (kv.Key.Id == id) { PressAct(kv.Key); return true; }
            foreach (KeyValuePair<ActSlot, UiButton> kv in _groupBtns) foreach (ActDef d in kv.Key.Acts) if (d.Id == id) { PressAct(d); return true; }
            return false;
        }

        internal static void DevCancel() { Cancel(); }


        internal static void DevSquadStale() { _squadOn = null; Refresh(true); }
#endif
    }
}
