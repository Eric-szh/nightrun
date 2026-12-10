using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{










    internal static partial class BattleView
    {

        private static readonly Color TintErraticStand = new Color(0.86f, 0.36f, 0.62f, 0.46f);
        private static readonly Color TintErraticSee = new Color(0.93f, 0.60f, 0.80f, 0.20f);
        private static readonly Color WanderQuestion = new Color(0.70f, 0.70f, 0.74f, 0.92f);

        private static readonly Color WanderEdge = new Color(0.16f, 0.13f, 0.20f, 0.85f);
        private const float WanderEdgePx = 1.5f;


        private static readonly Dictionary<int, HeadRow.Box> _barAt = new Dictionary<int, HeadRow.Box>();




        private static string TraitIconName(Trait t)
        {
            switch (t)
            {
                case Trait.Patrol: return "nr_icon_trait_patrol";
                case Trait.Look: return "nr_icon_trait_look";
                case Trait.Wander: return "nr_icon_trait_wander";
                case Trait.Erratic: return "nr_icon_trait_erratic";
                case Trait.Watch: return "nr_icon_trait_watch";
                case Trait.Check: return "nr_icon_trait_check";
                default: return null;
            }
        }





        private static void DrawTraitIcon(RectTransform over, Unit u, float px, float top, string key)
        {
            float isz = Mathf.Round(_cell * 0.30f);
            var intent = new HeadRow.Box(Mathf.Round(px + (_cell - isz) / 2f), Mathf.Round(top - isz - 3f), isz, isz);
            Sprite s = Art.Get(key);

            float ap = _cell / 48f;
            float w = Mathf.Round((s != null ? s.rect.width : 13f) * ap), h = Mathf.Round((s != null ? s.rect.height : 13f) * ap);
            var obstacles = new List<HeadRow.Box>();
            foreach (KeyValuePair<int, HeadRow.Box> kv in _barAt) if (kv.Key != u.Id) obstacles.Add(kv.Value);
            foreach (HeadIcon hi in _headIcons) if (hi.Cell != u.Pos) obstacles.Add(new HeadRow.Box(hi.X, hi.Y, hi.Size, hi.Size));
            float mapL = Mathf.Max(VLeft + 2f, _ox), mapR = Mathf.Min(VLeft + AreaW - 2f, _ox + _b.Grid.W * _cell);
            HeadRow.Box at = HeadRow.TraitSpot(intent, w, h, 2f, obstacles, mapL, mapR);
            Image img = Ui.Box(over, at.X, at.Y, at.W, at.H, s != null ? Color.white : new Color(0.11f, 0.09f, 0.13f, 0.94f));
            if (s != null) img.sprite = s;
            _headIcons.Add(new HeadIcon { X = at.X, Y = at.Y, Size = Mathf.Max(at.W, at.H), Cell = u.Pos, Tip = TraitLine(u) });
            _devTrait[u.Id] = new KeyValuePair<string, Rect>(s != null ? key : key + "（图没装上）", new Rect(at.X, at.Y, at.W, at.H));
            _devTraitIntent[u.Id] = new Rect(intent.X, intent.Y, intent.W, intent.H);
        }

        private static void TraitIconsClear()
        {
            _devTrait.Clear();
            _devTraitIntent.Clear();
        }




        private static string TraitLine(Unit u)
        {
            if (_b == null || u == null || u.Mood != Mood.Unaware) return null;
            bool inv = _b.Examining(u.Id);
            switch (_b.TraitOf(u))
            {
                case Trait.Patrol: return Loc.T("nightrun.battle.trait_patrol");
                case Trait.Look: return Loc.T("nightrun.battle.trait_look");
                case Trait.Wander:
                    {
                        List<Pos> path = inv ? null : _b.WanderPath(u);
                        if (path == null) return Loc.T("nightrun.battle.trait_wander_idle");
                        return path.Count == 0 ? Loc.T("nightrun.battle.trait_wander_stay") : Loc.T("nightrun.battle.trait_wander");
                    }
                case Trait.Erratic: return inv ? Loc.T("nightrun.battle.trait_erratic_away") : Loc.T("nightrun.battle.trait_erratic");
                case Trait.Watch: return WatchTraitLine(u);
                case Trait.Check: return CheckTraitLine(u);
                default: return null;
            }
        }

        private static string TraitTail(Unit u)
        {
            string t = TraitLine(u);
            return t == null ? "" : "\n" + t;
        }


        private static string UnawareLine(Unit u)
        {
            Trait t = _b.TraitOf(u);
            if ((t == Trait.Wander || t == Trait.Erratic || t == Trait.Check) && !_b.Examining(u.Id)) return Loc.T("nightrun.battle.mood_unaware_plain");
            return Loc.T("nightrun.battle.mood_unaware", NextMoveText(u));
        }



        private struct WanderMark
        {
            public int Id;
            public List<Pos> Line;
            public Pos Question;
            public bool Corner;
        }


        private static List<WanderMark> WanderMarks(System.Text.StringBuilder sig)
        {
            var list = new List<WanderMark>();
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware || !IntentShown(u)) continue;
                List<Pos> path = _b.WanderPath(u);
                if (path == null || path.Count == 0) continue;
                var line = new List<Pos> { u.Pos };
                line.AddRange(path);
                Pos dest = path[path.Count - 1], prev = line[line.Count - 2];
                var beyond = new Pos(dest.X + (dest.X - prev.X), dest.Y + (dest.Y - prev.Y));
                bool corner = !_b.Grid.Walkable(beyond) || _b.UnitAt(beyond) != null;
                list.Add(new WanderMark { Id = u.Id, Line = line, Question = corner ? dest : beyond, Corner = corner });
                sig.Append("|w").Append(u.Id);
                foreach (Pos c in line) sig.Append(c.X).Append(',').Append(c.Y).Append(';');
                sig.Append(corner ? 'c' : 'b');
            }
            return list;
        }


        private static void DrawWander(List<WanderMark> marks)
        {
            DevWander.Clear();
            foreach (WanderMark m in marks)
            {


                Color col = NextVisionCol;
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? WanderEdge : col;
                    float t = pass == 0 ? 3f + 2f * WanderEdgePx : 3f;
                    for (int i = 1; i < m.Line.Count; i++)
                    {
                        Vector2 a = Center(m.Line[i - 1]), b = Center(m.Line[i]);
                        if (i == m.Line.Count - 1)
                        {
                            Vector2 dir = (b - a).normalized;
                            Vector2 tip = b - dir * (_cell * 0.30f);
                            Dashed(a, tip, t, c);
                            Vector2 side = new Vector2(-dir.y, dir.x), back = tip - dir * (_cell * 0.18f);
                            Ui.Line(_rangeLayer, tip.x, tip.y, back.x + side.x * _cell * 0.11f, back.y + side.y * _cell * 0.11f, t, c);
                            Ui.Line(_rangeLayer, tip.x, tip.y, back.x - side.x * _cell * 0.11f, back.y - side.y * _cell * 0.11f, t, c);
                        }
                        else Dashed(a, b, t, c);
                    }
                    DashedCellFrame(m.Line[m.Line.Count - 1], t, c);
                }

                float size = Mathf.Round(_cell * (m.Corner ? 0.26f : 0.36f));
                float qx = m.Corner ? _ox + (m.Question.X + 1) * _cell - size - 3f : _ox + m.Question.X * _cell + (_cell - size) / 2f;
                float qy = m.Corner ? _oy + m.Question.Y * _cell + 3f : _oy + m.Question.Y * _cell + (_cell - size) / 2f;
                Sprite q = Art.Get("nr_icon_question");
                Image img = Ui.Box(_tagLayer, Mathf.Round(qx), Mathf.Round(qy), size, size, q != null ? WanderQuestion : new Color(0f, 0f, 0f, 0f));
                if (q != null) img.sprite = q;
                else Ui.Text(_tagLayer, Mathf.Round(qx), Mathf.Round(qy), size, size, size * 0.9f, TextAlignmentOptions.Center, WanderQuestion, "?");
                DevWander.Add(new DevWanderMark { Id = m.Id, Line = new List<Pos>(m.Line), Question = m.Question, Corner = m.Corner });
            }
        }


        private static void DashedCellFrame(Pos c, float t, Color color)
        {
            float inset = Mathf.Round(_cell * 0.10f);
            float x0 = _ox + c.X * _cell + inset, y0 = _oy + c.Y * _cell + inset, x1 = _ox + (c.X + 1) * _cell - inset, y1 = _oy + (c.Y + 1) * _cell - inset;
            var tl = new Vector2(x0, y0); var tr = new Vector2(x1, y0); var br = new Vector2(x1, y1); var bl = new Vector2(x0, y1);
            Dashed(tl, tr, t, color);
            Dashed(br, bl, t, color);
            Dashed(tr, br, t, color);
            Dashed(bl, tl, t, color);
        }



        private static string _erKey;
        private static readonly Dictionary<int, List<Pos>> _erSee = new Dictionary<int, List<Pos>>();





        private static void ErraticShown(out HashSet<Pos> stand, out HashSet<Pos> see)
        {
            stand = new HashSet<Pos>();
            see = new HashSet<Pos>();
            DevErraticIds.Clear();
            if (_b == null || _b.IsOver || _playing) return;
            var key = new System.Text.StringBuilder();
            key.Append(_b.GetHashCode()).Append('#').Append(_b.Round).Append('p').Append(_b.Player.Pos.X).Append(',').Append(_b.Player.Pos.Y);
            foreach (Door d in _b.Doors) key.Append(d.Open ? 'o' : 'c');
            foreach (Unit u in _b.Units)
                if (u.Trait == Trait.Erratic) key.Append('|').Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append((int)u.Facing).Append((int)u.ErraticKind)
                   .Append(u.ErraticCells != null ? u.ErraticCells.Length : -1);
            string now = key.ToString();
            if (now != _erKey) { _erKey = now; _erSee.Clear(); }
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || u.Mood != Mood.Unaware || _b.Examining(u.Id) || !IntentShown(u)) continue;
                List<Pos> range = _b.ErraticRange(u);
                if (range == null) continue;
                List<Pos> cells;
                if (!_erSee.TryGetValue(u.Id, out cells)) { cells = _b.ErraticVision(u) ?? new List<Pos>(); _erSee[u.Id] = cells; }
                foreach (Pos c in range) stand.Add(c);
                foreach (Pos c in cells) see.Add(c);
                DevErraticIds.Add(u.Id);
            }
        }



        private static readonly Dictionary<int, KeyValuePair<string, Rect>> _devTrait = new Dictionary<int, KeyValuePair<string, Rect>>();
        private static readonly Dictionary<int, Rect> _devTraitIntent = new Dictionary<int, Rect>();

        internal struct DevWanderMark { public int Id; public List<Pos> Line; public Pos Question; public bool Corner; }

        internal static readonly List<DevWanderMark> DevWander = new List<DevWanderMark>();

        internal static readonly List<int> DevErraticIds = new List<int>();


        internal static string DevTraitIcon(Unit u)
        {
            KeyValuePair<string, Rect> kv;
            return u != null && _devTrait.TryGetValue(u.Id, out kv) ? kv.Key : "";
        }


        internal static Rect? DevTraitRect(Unit u)
        {
            KeyValuePair<string, Rect> kv;
            return u != null && _devTrait.TryGetValue(u.Id, out kv) ? kv.Value : (Rect?)null;
        }


        internal static Rect? DevTraitIntentRect(Unit u)
        {
            Rect r;
            return u != null && _devTraitIntent.TryGetValue(u.Id, out r) ? r : (Rect?)null;
        }


        internal static Rect? DevBarRect(Unit u)
        {
            HeadRow.Box b;
            return u != null && _barAt.TryGetValue(u.Id, out b) ? new Rect(b.X, b.Y, b.W, b.H) : (Rect?)null;
        }


        internal static Rect? DevBodyRect(Unit u)
        {
            HeadRow.Box b;
            if (u == null || !_headBody.TryGetValue(u.Id, out b)) return null;
            Pos at = PosOf(u.Id);
            return new Rect(_ox + at.X * _cell + b.X, _oy + at.Y * _cell + b.Y, b.W, b.H);
        }


        internal static List<Rect> DevStatusRects() { return new List<Rect>(_statusRects); }


        internal static int DevErraticTinted(bool stand)
        {
            if (_tints == null) return 0;
            Color want = stand ? TintErraticStand : TintErraticSee;
            int n = 0;
            foreach (Image t in _tints) if (t != null && t.color == want) n++;
            return n;
        }


        internal static bool DevTintIs(Pos c, bool stand)
        {
            if (_tints == null || !_b.Grid.InBounds(c) || _tints[c.X, c.Y] == null) return false;
            return _tints[c.X, c.Y].color == (stand ? TintErraticStand : TintErraticSee);
        }


        internal static string DevTraitLine(Unit u) { return TraitLine(u) ?? ""; }
    }
}
