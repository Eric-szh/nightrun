using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{












    internal static partial class BattleView
    {

        private const float IntroSlot = 2.0f;
        private const int IntroMaxSlots = 6;
        private const float IntroPop = 0.25f;
        private const float IntroRead = 0.75f;
        private const float IntroSpread = 0.50f;
        private const float IntroHold = 0.35f;
        private const float IntroTail = 0.35f;
        private const float IntroDimAlpha = 0.50f;
        private const float IntroMarkPop = 0.18f;


        private sealed class IntroPlanOf
        {
            public Unit U;
            public Pos Origin;
            public float MaxR = 1f;
            public int MarkStep = -1;
            public float MarkT;
            public bool Marked;
        }


        private sealed class IntroTile
        {
            public RectTransform Rt; public Image Img;
            public Vector2 Home;
            public Color Col;
            public float Delay;
            public int Rank;
        }


        private sealed class IntroGrow { public RectTransform Rt; }

        private const float IntroFall = 0.24f;
        private const float IntroFallHeight = 0.9f;
        private static readonly List<IntroTile> _introTiles = new List<IntroTile>();
        private static readonly List<IntroGrow> _introGrows = new List<IntroGrow>();
        private static bool _introFalling;

        private static bool _introOn;
        private static bool _introGo;
        private static bool _introAuto;
        private static TextMeshProUGUI _introHint;
        private static float _introT;
        private static readonly List<List<int>> _introGroups = new List<List<int>>();
        private static int _introN;
        private static int _introUnits;
        private static float _introSlotLen, _introEnd;
        private static int _introIdx;
        private static int _introHeads;
        private static readonly Dictionary<int, IntroPlanOf> _introCur = new Dictionary<int, IntroPlanOf>();
        private static int _introStep = -1, _introSteps = 1;
        private static bool _introYouMarked;
        private static bool _introHasCard;
        private static Vector2 _introCardPivot;
        private static RectTransform _introShield, _introDim, _introCardBox, _introFx;
        private static readonly List<Image> _introDimImgs = new List<Image>();
        private static readonly List<KeyValuePair<RectTransform, float>> _introPops = new List<KeyValuePair<RectTransform, float>>();


        internal static int DevIntroCount, DevIntroLastN, DevIntroSlots, DevIntroMarks, DevIntroCards, DevIntroTiles;

        internal static bool DevIntroForce;


        internal static void DevIntro(bool skip)
        {
            DevIntroForce = true;
            IntroDrop();
            StartIntro();
            DevIntroForce = false;
            if (skip) EndIntro(false);
        }


        internal static void DevIntroWait() { DevIntro(false); _introAuto = false; }

        internal static void DevIntroClick() { IntroClick(); }
        internal static int DevIntroIdx { get { return _introIdx; } }
        internal static bool DevIntroGo { get { return _introGo; } }

        internal static string DevIntroLine()
        {
            return "on=" + (_introOn ? 1 : 0) + ",t=" + _introT.ToString("0.00") + ",n=" + _introUnits + ",slots=" + DevIntroSlots + ",idx=" + _introIdx + ",heads=" + _introHeads
                + ",step=" + _introStep + "/" + _introSteps + ",cards=" + DevIntroCards + ",tiles=" + DevIntroTiles + ",marks=" + DevIntroMarks + ",end=" + _introEnd.ToString("0.00") + ",count=" + DevIntroCount;
        }

        internal static bool IntroOn { get { return _introOn; } }

        internal static bool DevIntroLayersBack
        {
            get { return _tintLayer != null && _rangeLayer != null && _objectLayer != null && _tintLayer.GetSiblingIndex() < _rangeLayer.GetSiblingIndex() && _rangeLayer.GetSiblingIndex() < _objectLayer.GetSiblingIndex(); }
        }


        private static bool IntroHeadHidden(Unit u)
        {
            if (!_introOn) return false;
            for (int i = 0; i < _introGroups.Count; i++)
                if (_introGroups[i].Contains(u.Id)) return i >= _introHeads;
            return false;
        }


        private static bool IntroLineOn(Unit u)
        {
            return _introOn && _introStep >= 0 && _introCur.ContainsKey(u.Id);
        }


        private static bool IntroCellOn(Unit u, Pos c)
        {
            IntroPlanOf p;
            if (!_introOn || !_introCur.TryGetValue(u.Id, out p)) return true;
            if (_introStep < 0) return false;
            return IntroDist(p.Origin, c) <= p.MaxR * _introStep / _introSteps + 0.01f;
        }


        private static bool IntroBareCell(Pos c)
        {
            if (!_introOn || _b == null) return false;
            if (OursAt(c)) return true;
            foreach (IntroPlanOf p in _introCur.Values) if (p.U.Pos == c) return true;
            return false;
        }


        private static float IntroFrac(Unit u)
        {
            if (!_introOn || !_introCur.ContainsKey(u.Id)) return 1f;
            return _introStep < 0 ? 0f : (float)_introStep / _introSteps;
        }


        private static float IntroConeLen(Unit u)
        {
            IntroPlanOf p;
            if (!_introOn || !_introCur.TryGetValue(u.Id, out p)) return float.MaxValue;
            if (_introStep >= _introSteps) return float.MaxValue;
            return Mathf.Max(0f, p.MaxR * _introStep / _introSteps + 0.5f) * _cell;
        }


        private static string IntroSig() { return _introOn ? _introIdx + ":" + _introStep : "-"; }

        private static float IntroDist(Pos a, Pos b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Unit IntroUnit(int id)
        {
            foreach (Unit v in _b.Units) if (v.Id == id) return v;
            return null;
        }


        private static readonly System.Action CardsAfterPaint = () =>
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (Redrawing) NextFrame(CardsAfterPaint); else ShowAllCards();
        };

        private static void StartIntro()
        {
            _introOn = false;
            if (_b == null || _b.IsOver || _playing || _holder == null || _view == null || _pan == null || _panFree == null) return;
            if (_b.Objective == RoomObjective.Sneak) return;
            if (RealInputBlocked && !DevIntroForce) return;
            if (!ModSettings.IntroStep && !DevIntroForce) { NextFrame(CardsAfterPaint); return; }
            _introGroups.Clear(); _introCur.Clear();
            Pos me = _b.Hero.Pos;
            var list = new List<Unit>();
            foreach (Unit u in _b.Units)
                if (!u.IsAlly && !u.Down && u.Mood != Mood.Pacified && u.Mood != Mood.Waiting && u.Intent.Kind != IntentKind.None)
                    list.Add(u);
            if (list.Count == 0) return;

            list.Sort((a, b) =>
            {
                int c = IntroDist(a.Pos, me).CompareTo(IntroDist(b.Pos, me));
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });

            foreach (Unit u in list) _introGroups.Add(new List<int> { u.Id });
            _introUnits = list.Count;
            _introN = Mathf.Min(_introGroups.Count, IntroMaxSlots);
            _introSlotLen = IntroSlot;
            _introAuto = RealInputBlocked;
            _introEnd = _introSlotLen * _introN + IntroTail;
            _introT = 0f; _introIdx = -1; _introHeads = 0; _introStep = -1; _introSteps = 1;
            _introOn = true;
            DevIntroCount++; DevIntroLastN = list.Count; DevIntroSlots = _introN; DevIntroMarks = 0; DevIntroCards = 0; DevIntroTiles = 0;

            _introShield = Ui.Rect(_view, "intro_shield", -400f, -400f, AreaW + 800f, AreaH + 1200f);
            Image bg = Ui.Box(_introShield, 0f, 0f, AreaW + 800f, AreaH + 1200f, new Color(0f, 0f, 0f, 0.001f));
            bg.raycastTarget = true;
            _introHint = Ui.Text(_view, 0f, AreaH - 44f, AreaW, 28f, 16f, TextAlignmentOptions.Center, Ui.Dim, Loc.T("nightrun.battle.intro_hint"));
            _introHint.raycastTarget = false;

            _introDim = Ui.Rect(_pan, "intro_dim", 0f, 0f, CanvasW, CanvasH);
            _introDim.SetSiblingIndex(_aimLayer.GetSiblingIndex());
            _tintLayer.SetSiblingIndex(_aimLayer.GetSiblingIndex() - 1);
            _rangeLayer.SetSiblingIndex(_aimLayer.GetSiblingIndex() - 1);
            _introFx = Ui.Rect(_pan, "intro_fx", 0f, 0f, CanvasW, CanvasH);
            _introFx.SetSiblingIndex(_aimLayer.GetSiblingIndex());
            _introCardBox = Ui.Rect(_panFree, "intro_card", 0f, 0f, CanvasW, CanvasH);
            ProbeLog.Line("[开场] " + list.Count + " 个敌人，分 " + _introGroups.Count + " 段（逐段放 " + _introN + " 段，每段 " + _introSlotLen.ToString("0.00") + " 秒），约 " + _introEnd.ToString("0.0") + " 秒");
            IntroBeginSlot(0);
        }


        private static void IntroBeginSlot(int idx)
        {
            _introIdx = idx;
            _introGo = false;
            _introStep = -1; _introSteps = 1; _introYouMarked = false; _introHasCard = false; _introFalling = false;
            _introCur.Clear();
            if (_introCardBox != null) Clear(_introCardBox);
            if (_introFx != null) Clear(_introFx);
            _introTiles.Clear(); _introGrows.Clear(); _introPops.Clear();
            if (idx < _introN)
            {
                _introHeads = idx;
                foreach (int id in _introGroups[idx])
                {
                    Unit u = IntroUnit(id);
                    if (u == null || u.Down) continue;
                    IntroPlanOf p = IntroPlan(u);
                    _introCur[id] = p;
                }
            }
            else _introHeads = _introGroups.Count;
            IntroBuildDim();
            if (_introCur.Count > 0)
            {
                IntroBuildCard();
                PlayVanilla("回合", "click_vintage");
            }
            Refresh(true);
        }


        private static Pos IntroMarkAt(Unit u)
        {
            bool reaches;
            return _b.CardLanding(u, TargetPos(u), out reaches);
        }


        private static IntroPlanOf IntroPlan(Unit u)
        {
            var p = new IntroPlanOf { U = u, Origin = u.Pos };
            if (_b.AttackBroken(u) && _b.IntentHarms(u)) return p;
            IntentKind k = u.Intent.Kind;
            var cells = new List<Pos>();
            if (CardChase(u))
            {
                cells.AddRange(_b.CardReach(u));
                cells.AddRange(_b.CardThreat(u));
                cells.Add(IntroMarkAt(u));
                p.MarkStep = 0;
            }
            else if (k == IntentKind.Reposition)
            {
                Pos st;
                if (GunMoves(u, out st)) { cells.AddRange(_b.CardReach(u)); cells.Add(st); }
            }
            else if (k == IntentKind.WindUp || k == IntentKind.Unleash) cells.AddRange(_b.WindUpCells(u));
            if (k == IntentKind.Sweep || k == IntentKind.Charge || k == IntentKind.Zone || k == IntentKind.Throw)
            {
                List<Pos> zone = _b.IntentCells(u);
                cells.AddRange(zone);
                if ((k == IntentKind.Zone || k == IntentKind.Throw) && zone.Count > 0)
                {

                    float sx = 0f, sy = 0f;
                    foreach (Pos c in zone) { sx += c.X; sy += c.Y; }
                    p.Origin = new Pos(Mathf.RoundToInt(sx / zone.Count), Mathf.RoundToInt(sy / zone.Count));
                }
            }
            foreach (Pos c in cells) p.MaxR = Mathf.Max(p.MaxR, IntroDist(p.Origin, c));
            return p;
        }


        private static void IntroBuildDim()
        {
            if (_introDim == null) return;
            Clear(_introDim);
            _introDimImgs.Clear();
            var holes = new List<Rect>();
            if (_introCur.Count > 0)
            {
                var at = new List<Pos> { _b.Hero.Pos };
                foreach (IntroPlanOf p in _introCur.Values) { at.Add(p.U.Pos); if (!at.Contains(TargetPos(p.U))) at.Add(TargetPos(p.U)); }
                foreach (Pos c in at)
                    holes.Add(new Rect(_ox + c.X * _cell, _oy + c.Y * _cell - Mathf.Round(_cell * 0.45f), _cell, _cell + Mathf.Round(_cell * 0.45f)));
            }
            const float far = 4000f;
            var ys = new List<float> { -far, CanvasH + far };
            foreach (Rect h in holes) { ys.Add(h.yMin); ys.Add(h.yMax); }
            ys.Sort();
            var col = new Color(0.04f, 0.03f, 0.06f, 0f);
            for (int i = 0; i + 1 < ys.Count; i++)
            {
                float y0 = ys[i], y1 = ys[i + 1];
                if (y1 - y0 < 0.5f) continue;

                var cuts = new List<Rect>();
                foreach (Rect h in holes) if (h.yMin < y1 - 0.25f && h.yMax > y0 + 0.25f) cuts.Add(h);
                cuts.Sort((a, b) => a.xMin.CompareTo(b.xMin));
                float x = -far;
                foreach (Rect h in cuts)
                {
                    if (h.xMin > x + 0.5f) _introDimImgs.Add(Ui.Box(_introDim, x, y0, h.xMin - x, y1 - y0, col));
                    x = Mathf.Max(x, h.xMax);
                }
                if (CanvasW + far > x + 0.5f) _introDimImgs.Add(Ui.Box(_introDim, x, y0, CanvasW + far - x, y1 - y0, col));
            }
            IntroApplyDim();
        }

        private static void IntroApplyDim()
        {

            float a = Mathf.Clamp01(_introT / 0.2f);
            float tailStart = _introSlotLen * _introN;
            if (_introT > tailStart) a = Mathf.Clamp01(1f - (_introT - tailStart) / IntroTail);
            foreach (Image im in _introDimImgs)
                if (im != null) { Color c = im.color; c.a = IntroDimAlpha * a; im.color = c; }
        }





        private static void IntroBuildCard()
        {
            if (_introCardBox == null) return;
            Unit u = null;
            foreach (int id in _introGroups[_introIdx])
            {
                IntroPlanOf p;
                if (!_introCur.TryGetValue(id, out p) || _b.CurrentCard(p.U) == null) continue;
                if (u == null) u = p.U;
                else if (!_b.CardHitsYou(u) && _b.CardHitsYou(p.U)) u = p.U;
            }
            if (u == null) return;
            CardDef c = _b.CurrentCard(u);
            float cx = On(_ox + u.Pos.X * _cell + _cell / 2f);
            float top = On(_oy + u.Pos.Y * _cell) - Mathf.Round(OnCell * 0.40f);
            float foot = On(_oy + (u.Pos.Y + 1) * _cell) + 6f;
            bool below = TargetPos(u).Y <= u.Pos.Y;
            Rect r;
            CardBox(_introCardBox, u, c, cx, top, below, foot, out r);
            _introHasCard = true;
            DevIntroCards++;

            _introCardPivot = new Vector2(Mathf.Clamp(cx, r.xMin, r.xMax), r.yMin >= top ? r.yMin : r.yMax);
            IntroScaleCard(0.3f);
        }


        private static void IntroScaleCard(float s)
        {
            if (_introCardBox == null) return;
            _introCardBox.localScale = new Vector3(s, s, 1f);
            _introCardBox.anchoredPosition = new Vector2((1f - s) * _introCardPivot.x, -(1f - s) * _introCardPivot.y);
        }


        private static void IntroPopMark(Pos c)
        {
            if (_introFx == null) return;
            RectTransform rt = Ui.Rect(_introFx, "intro_mark", 0f, 0f, _cell, _cell);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(_ox + c.X * _cell + _cell / 2f, -(_oy + c.Y * _cell + _cell / 2f));
            Ui.Frame(rt, 0f, 0f, _cell, _cell, 3f, PursueHit);
            rt.localScale = new Vector3(1.9f, 1.9f, 1f);
            _introPops.Add(new KeyValuePair<RectTransform, float>(rt, 0f));
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }


        internal static void IntroTick(float dt)
        {
            if (!_introOn) return;
            if (_b == null || _b.IsOver || _playing || _holder == null || _introDim == null || _introCardBox == null) { EndIntro(false); return; }
            _introT += dt;

            if (!_introAuto && !_introGo && _introIdx >= 0 && _introIdx < _introN)
            {
                float stop = IntroStopAt();
                if (_introT > stop) _introT = stop;
            }

            for (int i = _introPops.Count - 1; i >= 0; i--)
            {
                RectTransform rt = _introPops[i].Key;
                float t = _introPops[i].Value + dt;
                if (rt == null || t >= IntroMarkPop) { if (rt != null) rt.localScale = Vector3.one; _introPops.RemoveAt(i); continue; }
                float s = Mathf.Lerp(1.9f, 1f, t / IntroMarkPop);
                rt.localScale = new Vector3(s, s, 1f);
                _introPops[i] = new KeyValuePair<RectTransform, float>(rt, t);
            }
            if (_introT >= _introEnd) { EndIntro(true); return; }
            int idx = Mathf.Min(_introN, Mathf.FloorToInt(_introT / _introSlotLen));
            if (idx != _introIdx) IntroBeginSlot(idx);
            IntroApplyDim();
            if (idx >= _introN) return;

            float k = _introSlotLen / IntroSlot;
            float local = _introT - idx * _introSlotLen;
            float pop = IntroPop * k, read = IntroRead * k, spread = IntroSpread * k, hold = IntroHold * k;
            if (!_introHasCard) { pop = 0f; read *= 0.5f; }
            float spreadAt = pop + read, shrinkAt = spreadAt + spread + hold;
            if (_introHasCard)
            {
                if (local < pop) IntroScaleCard(Mathf.LerpUnclamped(0.3f, 1f, EaseOutBack(local / pop)));
                else if (local < shrinkAt) IntroScaleCard(1f);
                else IntroScaleCard(Mathf.Lerp(1f, 0.05f, (local - shrinkAt) / Mathf.Max(0.01f, _introSlotLen - shrinkAt)));
            }
            if (local < spreadAt) return;
            float st = local - spreadAt;
            bool any = false;
            if (st < spread)
            {

                if (!_introFalling) { _introFalling = true; IntroBuildFall(spread); }
                float fall = Mathf.Min(IntroFall, spread * 0.6f);
                foreach (IntroTile t in _introTiles) IntroMoveTile(t, (st - t.Delay) / fall);
                float g = Mathf.Clamp01(st / spread);
                g = 1f - (1f - g) * (1f - g);
                foreach (IntroGrow l in _introGrows) if (l.Rt != null) l.Rt.localScale = new Vector3(g, 1f, 1f);
                foreach (IntroPlanOf p in _introCur.Values)
                {
                    if (p.Marked || p.MarkStep < 0 || st < p.MarkT) continue;
                    p.Marked = true;
                    IntroPopMark(IntroMarkAt(p.U));
                    any = true;
                }
            }
            else if (_introStep < 0)
            {

                _introStep = _introSteps;
                foreach (IntroTile t in _introTiles) if (t.Rt != null) UnityEngine.Object.Destroy(t.Rt.gameObject);
                foreach (IntroGrow l in _introGrows) if (l.Rt != null) UnityEngine.Object.Destroy(l.Rt.gameObject);
                _introTiles.Clear(); _introGrows.Clear();
                DrawTints(_b.Player);
                foreach (IntroPlanOf p in _introCur.Values)
                    if (!p.Marked && p.MarkStep >= 0) { p.Marked = true; IntroPopMark(IntroMarkAt(p.U)); any = true; }
                if (!_introYouMarked && DevYouFramed) { _introYouMarked = true; IntroPopMark(_b.Hero.Pos); any = true; }
            }
            if (any) { DevIntroMarks++; PlayVanilla("弹壳落地", "tiny_metal_drop"); }
        }


        private static void IntroMoveTile(IntroTile t, float x)
        {
            if (t.Rt == null) return;
            if (x <= 0f) { t.Img.enabled = false; return; }
            t.Img.enabled = true;
            x = Mathf.Clamp01(x);
            float e = x * x;
            Vector2 at = t.Home;
            t.Rt.anchoredPosition = new Vector2(at.x, at.y + (1f - e) * IntroFallHeight * _cell);
            float s = Mathf.Lerp(0.45f, 1f, e);
            t.Rt.localScale = new Vector3(s, s, 1f);

            float settle = Mathf.Clamp01((x - 0.8f) / 0.2f);
            float a = Mathf.Lerp(Mathf.Min(1f, x * 4f) * 0.9f, t.Col.a, settle);
            t.Img.color = new Color(t.Col.r, t.Col.g, t.Col.b, a);
        }


        private static void IntroBuildFall(float spread)
        {
            if (_introFx == null) return;
            float fall = Mathf.Min(IntroFall, spread * 0.6f);
            var cells = new Dictionary<Pos, IntroTile>();
            foreach (IntroPlanOf p in _introCur.Values)
            {
                Unit u = p.U;
                if (_b.AttackBroken(u) && _b.IntentHarms(u)) continue;
                IntentKind k = u.Intent.Kind;

                if (u.Intent.Card != CardKind.None && CardChase(u))
                {
                    List<Pos> r = _b.CardReach(u);
                    var inner = new HashSet<Pos>(r);
                    foreach (Pos c in r) IntroAddTile(cells, p, c, TintCardReach, 2, spread, fall);
                    foreach (Pos c in _b.CardThreat(u)) if (!inner.Contains(c)) IntroAddTile(cells, p, c, TintCardRing, 1, spread, fall);
                }
                else if (u.Intent.Card != CardKind.None && k == IntentKind.Reposition)
                {
                    Pos st;
                    if (GunMoves(u, out st)) foreach (Pos c in _b.CardReach(u)) IntroAddTile(cells, p, c, TintCardReach, 2, spread, fall);
                }
                else if (u.Intent.Card != CardKind.None && (k == IntentKind.WindUp || k == IntentKind.Unleash))
                    foreach (Pos c in _b.WindUpCells(u)) IntroAddTile(cells, p, c, TintWindUp, 3, spread, fall);
                if (k == IntentKind.Sweep || k == IntentKind.Charge || k == IntentKind.Zone || k == IntentKind.Throw)
                    foreach (Pos c in _b.IntentCells(u)) IntroAddTile(cells, p, c, TintThreat, 4, spread, fall);
                if (p.MarkStep >= 0) p.MarkT = IntroDist(p.Origin, IntroMarkAt(u)) / p.MaxR * (spread - fall) + fall;


                Pos from, toward, st2;
                int half;
                if (u.Intent.Card != CardKind.None && k != IntentKind.Flee && (k != IntentKind.Reposition || GunMoves(u, out st2))
                    && _b.CardCone(u, out from, out toward, out half) && from != toward)
                {
                    Vector2 o = Center(from);
                    Vector2 d = (Center(toward) - o).normalized;
                    float len = (_b.Grid.W + _b.Grid.H) * _cell;
                    var box = new Rect(_ox, _oy, _b.Grid.W * _cell, _b.Grid.H * _cell);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float a = s * half * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        Vector2 e = o + new Vector2(d.x * ca - d.y * sa, d.x * sa + d.y * ca) * len;
                        float t0, t1;
                        if (!Clip(o, e, box, out t0, out t1)) continue;
                        IntroAddGrow(o + (e - o) * t0, o + (e - o) * t1, 2f, ConeEdge);
                    }
                }

                if (u.Intent.Ranged && Battle.GunHasRounds(u))
                {
                    ShotPreview v = _b.PreviewEnemyShot(u);
                    Vector2 a = Chest(v.From), b = Chest(v.Visible ? TargetPos(u) : v.BlockedAt);
                    if (v.Visible) b -= (b - a).normalized * _cell * 0.30f;
                    IntroAddGrow(a, b, v.Visible ? 3f : 2f, Battle.ShotReady(v) ? PursueHit : PursueMiss);
                }
            }
            DevIntroTiles += cells.Count;
        }

        private static void IntroAddTile(Dictionary<Pos, IntroTile> cells, IntroPlanOf p, Pos c, Color col, int rank, float spread, float fall)
        {
            if (IntroBareCell(c) || _b.Grid.Get(c) != Terrain.Floor) return;
            float delay = Mathf.Clamp01(IntroDist(p.Origin, c) / p.MaxR) * (spread - fall);
            IntroTile t;
            if (cells.TryGetValue(c, out t))
            {

                t.Delay = Mathf.Min(t.Delay, delay);
                if (rank > t.Rank) { t.Rank = rank; t.Col = col; }
                return;
            }
            RectTransform rt = Ui.Rect(_introFx, "intro_tile", 0f, 0f, _cell, _cell);
            rt.pivot = new Vector2(0.5f, 0.5f);
            Vector2 home = new Vector2(_ox + c.X * _cell + _cell / 2f, -(_oy + c.Y * _cell + _cell / 2f));
            rt.anchoredPosition = home;
            Image img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.enabled = false;
            t = new IntroTile { Rt = rt, Img = img, Home = home, Col = col, Delay = delay, Rank = rank };
            cells[c] = t;
            _introTiles.Add(t);
        }

        private static void IntroAddGrow(Vector2 a, Vector2 b, float thick, Color col)
        {
            if ((b - a).sqrMagnitude < 1f) return;
            Image img = Ui.Line(_introFx, a.x, a.y, b.x, b.y, thick, col);
            img.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            _introGrows.Add(new IntroGrow { Rt = img.rectTransform });
        }


        private static float IntroStopAt()
        {
            float pop = _introHasCard ? IntroPop : 0f, read = _introHasCard ? IntroRead : IntroRead * 0.5f;
            return _introIdx * _introSlotLen + pop + read + IntroSpread + IntroHold;
        }


        internal static void IntroKeys()
        {
            if (!_introOn) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { MarkEscAte(); EndIntro(false); return; }
            if (Input.GetMouseButtonDown(1)) { EndIntro(false); return; }
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) IntroClick();
        }

        private static void IntroClick()
        {
            if (!_introOn || _introIdx < 0 || _introIdx >= _introN) return;
            float stop = IntroStopAt();
            if (_introT < stop - 0.001f) _introT = stop;
            else _introGo = true;
        }


        internal static void EndIntro(bool played)
        {
            if (!_introOn) return;
            IntroDrop();
            ProbeLog.Line("[开场] " + (played ? "放完" : "跳过") + "，用了 " + _introT.ToString("0.0") + " 秒，出了 " + DevIntroCards + " 张卡、扣了 " + DevIntroMarks + " 次红框");
            Refresh(true);
            if (!_playing && _b != null && !_b.IsOver) Banner(true);
        }


        private static void IntroDrop()
        {
            _introOn = false;
            _introCur.Clear(); _introStep = -1;
            if (_introShield != null) UnityEngine.Object.Destroy(_introShield.gameObject);
            if (_introDim != null) UnityEngine.Object.Destroy(_introDim.gameObject);
            if (_introFx != null) UnityEngine.Object.Destroy(_introFx.gameObject);
            if (_introCardBox != null) UnityEngine.Object.Destroy(_introCardBox.gameObject);
            if (_introHint != null) UnityEngine.Object.Destroy(_introHint.gameObject);
            _introHint = null;
            _introShield = null; _introDim = null; _introFx = null; _introCardBox = null;
            _introDimImgs.Clear(); _introPops.Clear(); _introTiles.Clear(); _introGrows.Clear();
            if (_rangeLayer != null && _tintLayer != null && _objectLayer != null && _rangeLayer.GetSiblingIndex() > _objectLayer.GetSiblingIndex())
            {
                _rangeLayer.SetSiblingIndex(_objectLayer.GetSiblingIndex());
                _tintLayer.SetSiblingIndex(_rangeLayer.GetSiblingIndex());
            }
            _rangeSig = null;
        }
    }

    internal class IntroShield : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData e) { }
    }
}
