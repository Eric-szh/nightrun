using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed partial class PonderScene
    {
        internal static readonly Color Armor = new Color(0.435f, 0.776f, 0.839f);
        private static readonly Color Dark = new Color(0.106f, 0.090f, 0.129f, 0.95f),
            Orange = new Color(0.827f, 0.604f, 0.388f), Green = new Color(0.525f, 0.812f, 0.384f), Shade = new Color(0.094f, 0.075f, 0.122f, 0.96f);
        private const float Settle = 0.45f;
        private const string Here = "you";

        private readonly PonderFilm _film;
        private readonly PonderPaint _p;
        private readonly int _zoom;
        private readonly float _cell, _left, _bottom;
        private readonly int _x0, _y1;
        private readonly bool _accuracy, _bar, _controls, _tires, _vitals;
        private PonderSnap _snap;
        private RectTransform _over;
        private readonly Rect Floor;
        private readonly bool _stacked;
        private readonly Dictionary<string, Rect> _spots = new Dictionary<string, Rect>();
        private readonly List<Rect> _solid = new List<Rect>();
        private float _t;


        private readonly Dictionary<string, KeyValuePair<RectTransform, Rect>> _handParts = new Dictionary<string, KeyValuePair<RectTransform, Rect>>();

        internal PonderScene(PonderFilm film, PonderPaint paint)
        {
            _film = film; _p = paint;
            int x0 = int.MaxValue, x1 = 0, y0 = int.MaxValue, y1 = 0;
            foreach (List<PonderBody> track in film.Bodies.Values)
                foreach (PonderBody b in track)
                {
                    Pos at = b.Spot;
                    x0 = Math.Min(x0, at.X); x1 = Math.Max(x1, at.X); y0 = Math.Min(y0, at.Y); y1 = Math.Max(y1, at.Y);
                }

            var also = new List<Pos>();
            foreach (PonderStep s in film.Show.Def.Steps)
            {
                if (s.Cell != null) also.Add(s.Cell.Value);
                if (s.Cell2 != null) also.Add(s.Cell2.Value);
            }
            foreach (KeyValuePair<float, List<Pos>> lit in film.Tiles) if (lit.Value != null) also.AddRange(lit.Value);
            foreach (Pos at in also) { x0 = Math.Min(x0, at.X); x1 = Math.Max(x1, at.X); y0 = Math.Min(y0, at.Y); y1 = Math.Max(y1, at.Y); }
            _zoom = y1 - y0 >= 2 ? 2 : y0 == y1 && x1 - x0 <= 3 ? 4 : 3;
            _stacked = y1 > y0;

            Floor = _stacked ? new Rect(160f, 120f, 960f, 442f) : new Rect(160f, 186f, 960f, 376f);
            _accuracy = Array.Exists(film.Show.Def.Steps, s => s.At == PonderDef.You + ".accuracy");
            _bar = film.Presses.Exists(p => Array.IndexOf(PonderFilm.Bar, p.Where) >= 0) || Array.Exists(film.Show.Def.Steps, s => s.At != null && Array.IndexOf(PonderFilm.Bar, s.At) >= 0);
            int stamina = film.Show.Start.Find(Battle.HeroId).Stamina;
            _controls = film.Presses.Exists(p => Array.IndexOf(PonderFilm.Controls, p.Where) >= 0) || Array.Exists(film.Show.Def.Steps, s => Array.IndexOf(PonderFilm.Controls, s.At ?? "") >= 0);
            _tires = film.Hands.Exists(h => h.In.Find(Battle.HeroId).Stamina < stamina);
            PonderSide you = film.Show.Def.Hero;
            _vitals = you.Fed != null || you.Water != null || you.Pain != null;
            _cell = 48f * _zoom;
            _x0 = x0; _y1 = y1;
            _left = 640f - (x1 - x0 + 1) * _cell / 2f;
            _bottom = 540f;
            PlanDrop();
        }

        private float FeetX(Pos p) { return _left + (p.X - _x0 + 0.5f) * _cell; }
        private float FeetY(Pos p) { return _bottom - (_y1 - p.Y) * _cell; }

        internal static float Ease(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u) * (1f - u); }

        internal void Draw(float t)
        {
            _drop = t;
            _t = t = Math.Max(0f, t);
            _spots.Clear();
            _solid.Clear();
            _heads.Clear();
            float focus = _film.Focus == null ? 0f : Mathf.Clamp01((t - _film.Focus.Value) / PonderFilm.FocusTime);
            if (_film.Focus != null && focus < 1f) Screen(1f - focus);
            _p.Alpha = _film.Focus == null ? 1f : focus;
            _snap = _film.Snaps.FindLast(s => s.At <= t);
            Ground();
            if (_drop < 0f)
            {
                Doors();
                foreach (KeyValuePair<string, int> who in Names()) Body(who.Key, who.Value);
                _p.Alpha = 1f;
                return;
            }
            Scars();
            Overlay();
            Lit();
            foreach (KeyValuePair<string, int> who in Names()) Body(who.Key, who.Value);
            foreach (KeyValuePair<string, int> who in Names()) Head(who.Key, who.Value);
            Over();
            _p.Alpha = 1f;
            Alert();
            foreach (PonderBand band in _film.Bands) if (band.On(t)) Band(band);
            foreach (PonderPack k in _film.Packs) if (k.On(t)) Pack(k);
            if (_film.AmmoCard) AmmoCard();
            if (_accuracy) AccuracyCard();
            if (_bar) Bar();
            if (_controls) Controls();
            Fx();
            foreach (PonderBullet b in _film.Bullets) if (b.On(t)) Number(b);
            if (_film.Focus != null && _vitals) Vitals(focus);
            else if (_film.Focus != null) Hand(focus);
            foreach (PonderLine c in _film.Counts)
            {
                if (!c.On(t)) continue;
                _p.Text(new Rect(490f, 286f, 300f, 34f), 26f, TextAlignmentOptions.Center, Ui.Warn, c.Text);
                _heads.Add(new Rect(590f, 286f, 100f, 34f));
            }
            for (int i = 0; i < _film.Floats.Count; i++) if (_film.Floats[i].On(t)) Float(_film.Floats[i], i);
            foreach (PonderCue c in _film.Turns) if (c.On(t)) Turn(c);
            foreach (PonderLine g in _film.Glows) if (g.On(t)) Glow(g);
            Pointer();
            foreach (PonderLine l in _film.Lines) if (l.On(t)) Say(l);
        }


        private List<KeyValuePair<string, int>> Names()
        {
            var l = new List<KeyValuePair<string, int>>(_film.Show.Ids);
            l.RemoveAll(k => Body(k.Value) == null);
            l.Sort((a, b) => { PonderBody p = Body(a.Value), q = Body(b.Value); int y = p.Down != q.Down ? q.Down.CompareTo(p.Down) : p.Spot.Y.CompareTo(q.Spot.Y); return y != 0 ? y : a.Value.CompareTo(b.Value); });
            return l;
        }

        private PonderBody Body(int id) { List<PonderBody> l; return _film.Bodies.TryGetValue(id, out l) ? l.FindLast(b => b.At <= _t) : null; }



        private void Ground()
        {
            _p.Box(Floor.x - 3f, Floor.y - 3f, Floor.width + 6f, Floor.height + 6f, new Color(0.23f, 0.22f, 0.27f));
            _p.Box(Floor, new Color(0.10f, 0.09f, 0.125f));
            Grid grid = Hand().In.Grid;
            int across = Mathf.CeilToInt(Floor.width / _cell) + 1;
            var cells = new List<Pos>();
            for (int y = _y1 - 3; y <= _y1 + 1; y++)
                for (int x = _x0 - across; x <= _x0 + across + 6; x++) cells.Add(new Pos(x, y));
            foreach (Pos at in cells)
            {
                Pos p = at;
                Block("tile:" + p.X + "," + p.Y, "", p, 0f, TileAt(p), (w, px, py) => BattleView.PonderFloor(w, p.X, p.Y, px, py, _cell));
            }
            Battle now = _snap.In;

            foreach (Pos at in cells)
            {
                Pos p = at;
                Container box = now.Containers.Find(k => k.Pos == p);
                if (box != null)
                {
                    Block("prop:" + p.X + "," + p.Y, "crate" + box.Searched + box.Emptied, p, _cell * 0.5f, ThingAt(p), (w, px, py) => BattleView.PonderCrate(w, now, box, px, py, _cell));
                    continue;
                }
                if (now.Alarm != null && now.Alarm.Cell == p)
                {
                    Block("prop:" + p.X + "," + p.Y, "alarm" + now.Alarm.State, p, _cell * 0.5f, ThingAt(p), (w, px, py) => BattleView.PonderAlarm(w, now, px, py, _cell));
                    continue;
                }
                if (!grid.InBounds(p) || grid.Walkable(p)) continue;
                bool wall = grid.Get(p) != Terrain.HalfCover;
                Block("prop:" + p.X + "," + p.Y, wall ? "wall" : "cover", p, _cell * 0.5f, ThingAt(p), (w, px, py) => BattleView.PonderProp(w, wall, px, py, _cell));
            }
            _p.Box(Floor.x, Floor.yMax - 18f, Floor.width, 18f, new Color(0.10f, 0.09f, 0.125f));
        }


        private void Block(string key, string state, Pos p, float above, float at, Action<RectTransform, float, float> lay)
        {
            Rect c = Cell(p);
            Rect seen = Rect.MinMaxRect(Mathf.Max(c.x, Floor.x), Mathf.Max(c.y - above, Floor.y), Mathf.Min(c.xMax, Floor.xMax), Mathf.Min(c.yMax, Floor.yMax));
            if (seen.width <= 0f || seen.height <= 0f) return;
            float keep = _p.Alpha, lift;
            if (Fallen(at, out lift))
                _p.Group(key, state, seen.x, seen.y - lift, 1f, root =>
                {
                    RectTransform w = Ui.Rect(root, "window", 0f, 0f, seen.width, seen.height);
                    w.gameObject.AddComponent<RectMask2D>();
                    lay(w, c.x - seen.x, c.y - seen.y);
                });
            _p.Alpha = keep;
        }


        private void Doors()
        {
            Battle start = _film.Show.Start;
            foreach (Door d in start.Doors)
            {
                Door door = d;
                float keep = _p.Alpha, lift;
                if (Fallen(ThingAt(door.Pos), out lift))
                    _p.Group("door:" + door.Id, "", Ox, Oy - lift, 1f, root => BattleView.PonderDoor(root, start, door, _cell));
                _p.Alpha = keep;
            }
        }

        private string SnapKey { get { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_snap.In) + "|" + _snap.Aim.Key + "|" + _cell; } }


        private void Overlay()
        {
            _p.Group("overlay", SnapKey, 0f, 0f, 1f, root =>
            {
                RectTransform ground = Clipped(root, "ground");
                _over = Ui.Rect(root, "over", 0f, 0f, 0f, 0f);
                _boxes = BattleView.PonderOverlay(ground, _over, _snap.In, _cell, Ox, Oy, _snap.Aim);
            });
        }

        private void Over()
        {
            _p.Group("overlay:top", SnapKey, 0f, 0f, 1f, root => { _over.SetParent(root, false); });
            if (_boxes.Menu != null) { Spot("menu", _boxes.Menu.Value); _solid.Add(_boxes.Menu.Value); }
            for (int i = 0; _boxes.Rows != null && i < _boxes.Rows.Count; i++) Spot("menu." + (i + 1), _boxes.Rows[i]);
            if (_boxes.Badge != null) _solid.Add(_boxes.Badge.Value);
            if (_boxes.Preview != null) _solid.Add(_boxes.Preview.Value);
        }

        private BattleView.PonderBoxes _boxes;

        private void Alert()
        {
            bool full = _film.Show.Beats.Exists(b => b.Acts.Exists(a => a.After == _snap.In && a.Events.Exists(e => e.Type == NightRun.Rules.EventType.AlertSpotted)));
            if (!full && !_snap.In.AlertShown) return;
            var at = new Rect(380f, _stacked ? 128f : Floor.y - 36f, 520f, 30f);
            Rect drawn = new Rect();
            _p.Group("alert", _snap.In.AlertLevel + "|" + _snap.In.AlertSoft + "|" + _snap.In.AlertTier + "|" + _snap.In.AlertClock + "|" + full, 0f, 0f, 1f, root => drawn = BattleView.PonderAlert(root, _snap.In, full, 640f, at.y));
            if (drawn.width > 0f) _alert = drawn;
            Spot("alert", _alert);
            _solid.Add(_alert);
        }

        private Rect _alert;


        private void Lit()
        {
            int i = _film.Tiles.FindLastIndex(x => x.Key <= _t);
            if (i < 0 || _film.Tiles[i].Value == null) return;
            foreach (Pos p in _film.Tiles[i].Value)
            {
                Rect r = Cell(p);
                if (r.xMax > Floor.xMax || r.x < Floor.x) continue;
                _p.Box(Grow(r, -3f), BattleView.PonderTileTint);
                _p.Frame(Grow(r, -3f), 2f, Ui.CyanDim);
            }
        }

        private Rect Cell(Pos p) { return new Rect(FeetX(p) - _cell / 2f, FeetY(p) - _cell, _cell, _cell); }


        private void Head(string name, int id)
        {
            PonderBody now = Body(id);
            if (!now.On) return;
            Vector2 feet = Shown(id);
            float top = id == Battle.HeroId ? feet.y - 61f * _zoom - 6f : BarRows(now, feet).Top - 4f;
            Unit u = now.Who;
            if (u.Down && u.Body != BodyState.Bleeding) return;
            string state = BattleView.PonderMarkState(now.In, u);
            List<KeyValuePair<string, Rect>> spots;
            if (!_marks.TryGetValue(id, out spots) || _markState[id] != state) spots = null;
            List<KeyValuePair<string, Rect>> built = null;
            _p.Group("marks:" + id, state, feet.x, top, 1f, root => built = BattleView.PonderMarkRow(root, now.In, u, _zoom == 2 ? 1f : 1.3f));
            if (built != null) { _marks[id] = spots = built; _markState[id] = state; }
            if (spots != null && spots.Count > 0)
            {
                foreach (KeyValuePair<string, Rect> s in spots)
                {
                    var r = new Rect(feet.x + s.Value.x, top + s.Value.y, s.Value.width, s.Value.height);
                    if (s.Key == "nr_icon_pain") Spot(name + ".pain", r);
                    if (s.Key == "") { Spot(name + ".state", r); _solid.Add(r); _heads.Add(r); top = r.y - 4f; }
                }
            }
            if (id != Battle.HeroId) Acts(name, id, feet.x, ref top);
            int i = _film.Tags.FindLastIndex(x => x.Key <= _t);
            if (i < 0 || _film.Tags[i].Value == null || _film.Tags[i].Value.Value.Who != id) return;
            PonderTag tag = _film.Tags[i].Value.Value;
            var plate = new Rect(feet.x - 86f, top - 50f, 172f, 50f);
            _p.Group("tag", tag.Hit + "|" + tag.Damage + "|" + tag.Melee, plate.x, plate.y, 1f, root => BattleView.PonderBadge(root, plate.width, plate.height, tag));
            Spot(name + ".tag", plate);
            _solid.Add(plate);
            _heads.Add(plate);
        }


        private void Acts(string name, int id, float x, ref float top)
        {
            Unit u = _snap.In.Units.Find(v => v.Id == id);
            if (u == null || u.Down) return;
            Rect built = new Rect();
            _p.Group("acts:" + id, SnapKey, x, top, 1f, root => built = BattleView.PonderActs(root, _snap.In, u, _cell, 0f, 0f, _snap.Aim));
            if (built.width > 0f || !_acts.ContainsKey(id) || _actsState[id] != SnapKey) { _acts[id] = built; _actsState[id] = SnapKey; }
            Rect r = _acts[id];
            if (r.width <= 0f) return;
            var on = new Rect(x + r.x, top + r.y, r.width, r.height);
            Spot(name + ".intent", on);
            _solid.Add(on);
            _heads.Add(on);
            top = on.y - 4f;
        }

        private readonly Dictionary<int, Rect> _acts = new Dictionary<int, Rect>();
        private readonly Dictionary<int, string> _actsState = new Dictionary<int, string>();

        private readonly Dictionary<int, List<KeyValuePair<string, Rect>>> _marks = new Dictionary<int, List<KeyValuePair<string, Rect>>>();
        private readonly Dictionary<int, string> _markState = new Dictionary<int, string>();


        private Vector2 Shown(int id)
        {
            List<PonderBody> track = _film.Bodies[id];
            int i = track.FindLastIndex(b => b.At <= _t);
            while (i > 0 && track[i].Spot == track[i - 1].Spot && track[i - 1].On) i--;
            PonderBody now = track[i], was = i > 0 ? track[i - 1] : null;
            var feet = new Vector2(FeetX(now.Spot), FeetY(now.Spot));
            if (was == null || !was.On) return feet;
            float u = (_t - now.At) / (now.Walk > 0f ? now.Walk : 0.5f);
            return Vector2.Lerp(new Vector2(FeetX(was.Spot), FeetY(was.Spot)), feet, now.Walk > 0f ? Mathf.Clamp01(u) : Ease(u));
        }

        private void Body(string name, int id)
        {
            List<PonderBody> track = _film.Bodies[id];
            int i = track.FindLastIndex(b => b.At <= _t);
            PonderBody now = track[i], was = i > 0 ? track[i - 1] : null;
            float since = _t - now.At;

            float show = now.On ? (was == null ? (now.At <= 0f ? 1f : since / 0.35f) : was.On ? 1f : since / 0.35f) : 1f - since / 0.3f;
            if (show <= 0f) return;
            float keep = _p.Alpha, lift;
            if (!Fallen(PersonAt(id), out lift)) return;
            _p.Alpha *= Mathf.Clamp01(show);
            Vector2 feet = Shown(id);
            bool hero = id == Battle.HeroId;
            Ghosts(id);
            Drawn d = FigureAt(id);

            if (hero && d.Figure == null && _film.Bobs.Exists(b => b.On(_t))) feet.y += Mathf.Round(Mathf.Sin((_t - _film.Bobs.FindLast(b => b.On(_t)).At) * 12.6f)) * _zoom;
            Vector2 stood = feet + Nudge(id, d.Figure) + Dodged(id) + new Vector2(0f, -lift);
            _p.Group("who:" + id, d.Look, stood.x, stood.y, 1f, root =>
            {
                d.Build(root);
                _skins[id] = new List<Image>(root.GetComponentsInChildren<Image>()).ConvertAll(img => new KeyValuePair<Image, Color>(img, img.color));
            });
            Redden(id);
            if (_drop < 0f) { _p.Alpha = keep; return; }
            float tall = (now.Down ? 26f : 59f) * _zoom, wide = (now.Down ? 50f : 34f) * _zoom;
            var at = new Rect(feet.x - wide / 2f, feet.y - tall, wide, tall);
            _spots[name] = at;
            _solid.Add(at);
            Unit live = _snap.In.Units.Find(v => v.Id == id);
            if (live != null && live.Mood != Mood.Hostile && !hero && now.On)
                _p.Group("face:" + id, live.Facing + "|" + _cell, feet.x, feet.y, 1f, root => BattleView.PonderFacing(root, _snap.In, live, _cell, -_cell / 2f, -_cell));
            if (!hero) Vitals(name, now, was, since, feet);
            _p.Alpha = keep;
        }


        private struct Drawn { internal string Look; internal FigureLook Figure; internal Action<RectTransform> Build; }

        private Drawn FigureAt(int id)
        {
            List<PonderBody> track = _film.Bodies[id];
            int i = track.FindLastIndex(b => b.At <= _t);
            PonderBody now = track[i];
            bool left = PonderFilm.FacesLeft(id, now.Spot, Body(Battle.HeroId).Spot);
            Unit drawn = now.Down && !now.Who.Down ? FallenOf(track, i) : now.Who;
            Unit posed = Standing(id, drawn);
            FigureLook figure = LookOf(posed);
            PonderPose pose = Pose(id, figure, now.Down, left);
            FigurePosture posture = figure != null && !now.Down ? BattleView.PonderPosture(now.In, posed, _cell) : default(FigurePosture);
            return new Drawn
            {
                Look = (now.Down ? "倒" : "站") + (left ? "左" : "右") + Held(posed) + "|" + pose.Key + posture.Key + "|" + _cell, Figure = figure,
                Build = root => BattleView.PonderFigure(root, now.In, pose.Motion != null ? posed : drawn, figure, pose, posture, -_cell / 2f, -_cell, _cell, left),
            };
        }


        private static Unit FallenOf(List<PonderBody> track, int from) { return track.Find(b => b.At >= track[from].At && b.Who.Down).Who; }

        internal static string Held(Unit u) { return string.Join("+", Array.ConvertAll(u.Hands ?? new HeldItem[0], h => h != null && h.Weapon != null ? h.Weapon.Id : "")) + (u.Gun != null && u.Gun.Weapon != null ? u.Gun.Weapon.Id : "") + u.ThrewDown; }




        private HeadRow.Stack BarRows(PonderBody b, Vector2 feet)
        {
            return HeadRow.Of(feet.x - _cell / 2f, _cell, feet.y - 61f * _zoom, b.DurMax > 0, HeadRow.BarH, false, false, float.MinValue);
        }

        private readonly Dictionary<int, BattleView.PonderBars> _barsOf = new Dictionary<int, BattleView.PonderBars>();

        private void Vitals(string name, PonderBody b, PonderBody was, float since, Vector2 feet)
        {
            if (b.DurMax == 0 && b.Who.Down) return;
            float u = Ease(since / Settle);
            Func<Func<PonderBody, double>, float> num = of => was == null || !was.On ? (float)of(b) : Mathf.Lerp((float)of(was), (float)of(b), u);
            int hp = Mathf.RoundToInt(num(x => x.Hp)), temp = Mathf.RoundToInt(num(x => x.Temp)), id = b.Who.Id;
            HeadRow.Stack at = BarRows(b, feet);
            HeadRow.Stack local = BarRows(b, Vector2.zero);
            _p.Group("bars:" + id, b.Max + "|" + temp + "|" + b.DurMax + "|" + _cell, feet.x, feet.y, 1f, root => _barsOf[id] = new BattleView.PonderBars(root, _cell, local, b.Max, temp));
            _barsOf[id].Put(hp, temp, b.Max, num(x => x.Guard), num(x => x.Dur), b.DurMax, num(x => x.Eff));
            var life = new Rect(at.Bar.X, at.Bar.Y, at.Bar.W, at.Bar.H);
            Spot(name + ".hp", life);
            _heads.Add(life);
            if (b.DurMax == 0) { _solid.Add(life); return; }
            float k = _cell / HeadRow.Design;
            HeadRow.Box a = at.Armor;
            Rect guard, dur, eff;
            BattleView.ArmorParts(a, k, out guard, out dur, out eff);
            Spot(name + ".guard", guard);
            Spot(name + ".dur", dur);
            Spot(name + ".eff", eff);
            var card = Rect.MinMaxRect(a.X, a.Y, a.X + a.W, life.yMax);
            _solid.Add(card);
            _heads.Add(new Rect(a.X, a.Y, a.W, a.H));
            _spots[name + ".card"] = card;
            if (_film.Bullets.Exists(x => x.On(_t) && x.Foe == id && _t < x.Go) || Spoken(name + ".armor")) Piece(name, b, feet);
        }


        private void Piece(string name, PonderBody b, Vector2 feet)
        {
            PonderBullet shot = _film.Bullets.FindLast(x => x.Foe == b.Who.Id && x.On(_t));
            var at = new Rect(feet.x - 37f * _zoom, feet.y - 43f * _zoom, 25f * _zoom, 25f * _zoom);
            Sprite pic = BattleView.FlyIcon(b.Who.Kit.Pieces[0].Id);
            _p.Plate(at, Dark, Armor);
            if (pic != null) _p.Picture(new Rect(at.x + 8f, at.y + 8f, at.width - 16f, at.height - 16f), pic, Color.white);
            bool less = shot != null && shot.Pierce > 0;
            var row = new Rect(at.x - 14f, at.yMax + 4f, at.width + 28f, 26f);
            Cut(row, Loc.T("nightrun.ponder.guard"), Num((float)b.Guard), less ? Num((float)shot.GuardUsed) : null);
            row.y += 28f;
            Cut(row, Loc.T("nightrun.ponder.eff"), Num((float)b.Eff) + "%", less ? Num((float)shot.EffUsed) + "%" : null);
            var all = Rect.MinMaxRect(row.x, at.y, row.xMax, row.yMax);
            Spot(name + ".armor", at);
            _solid.Add(all);
        }

        private void Cut(Rect r, string word, string full, string used)
        {
            _p.Plate(r, Dark, Ui.CyanDim, 1f);
            _p.Text(new Rect(r.x + 6f, r.y, r.width - 12f, r.height), 15f, TextAlignmentOptions.Left, Ui.Dim, word);
            _p.Text(new Rect(r.x + 6f, r.y, r.width - 12f, r.height), 16f, TextAlignmentOptions.Right, used != null ? Ui.Warn : Armor, used != null ? full + "→" + used : full);
        }

        private static string Num(float n) { return n.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture); }

        private bool Spoken(string where) { return _film.Lines.Exists(l => l.On(_t) && l.Where == where); }

        private void Spot(string name, Rect r) { _spots[name] = r; }



        private Vector2 Feet(int id) { return Shown(id); }

        private HeldItem Gun() { return Hand().In.Find(Battle.HeroId).Hands[PonderMoves.GunHand]; }
        private PonderHand Hand() { return _film.Hands.FindLast(h => h.At <= _t); }

        private void AmmoCard()
        {
            HeldItem gun = Gun();
            Vector2 f = Feet(Battle.HeroId);
            var r = new Rect(f.x - 118f, f.y + 28f, 236f, 46f);
            _p.Plate(r, Dark, Ui.CyanDim);
            _p.Picture(new Rect(r.x + 8f, r.y + 5f, 40f, 36f), Art.Get(HandBlock.AmmoIcon), Color.white);
            _p.Text(new Rect(r.x + 54f, r.y, 126f, r.height), 17f, TextAlignmentOptions.Left, Ui.Ink, AmmoKeys.Name(gun.Rounds));
            _p.Text(new Rect(r.x + 170f, r.y, 58f, r.height), 20f, TextAlignmentOptions.Right, Ui.Warn, gun.Weapon.Damage.ToString());
            Spot(Here + ".ammo", r);
            _solid.Add(r);
        }

        private void AccuracyCard()
        {
            HeldItem gun = Gun();
            Vector2 f = Feet(Battle.HeroId);
            var r = new Rect(f.x - 90f, f.y + 28f, 180f, 36f);
            _p.Plate(r, Dark, Ui.CyanDim);
            _p.Text(new Rect(r.x + 10f, r.y, 120f, r.height), 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.dod_accuracy"));
            _p.Text(new Rect(r.x + 110f, r.y, 60f, r.height), 20f, TextAlignmentOptions.Right, Ui.Warn, gun.Weapon.ConeAccuracy.ToString());
            Spot(Here + ".accuracy", r);
            _solid.Add(r);
        }


        private void Bar()
        {
            Battle b = Hand().In;
            Unit you = b.Find(Battle.HeroId);
            bool charge = b.ChargeBarred == null && b.Units.Exists(u => !u.IsAlly && !u.Down && b.ChargeActions(PonderMoves.GunHand, u).Count > 0);
            string refused;

            bool[] usable = { true, charge, b.CanApply(BattleAction.Aim(PonderMoves.GunHand), out refused) };
            string[] icons = { "nr_icon_fire", "nr_icon_act_charge", "nr_icon_aim" };
            string[] words = { "nightrun.battle.btn_attack", "nightrun.battle.btn_charge", "nightrun.battle.btn_aim" };
            float w = BattleView.PonderBarW, h = BattleView.PonderBarH, x = 640f - (3f * w + 16f) / 2f;
            for (int i = 0; i < PonderFilm.Bar.Length; i++)
            {
                var r = new Rect(x + i * (w + 8f), 572f, w, h);
                string where = PonderFilm.Bar[i], icon = icons[i], word = words[i];
                bool can = usable[i], down = _film.Presses.Exists(p => p.Where == where && _t >= p.Down && _t < p.End);
                _p.Group(where, can + "|" + down, r.x, r.y, 1f, root => BattleView.PonderBarButton(root, w, h, icon, word, can, down));
                Spot(where, r);
                _solid.Add(r);
            }
        }


        private void Controls()
        {
            Battle b = _snap.In;
            string[] icons = { "nr_icon_move", "nr_icon_undo", "nr_icon_intent", "nr_icon_end" };
            string[] words = { "nightrun.battle.btn_move", "nightrun.battle.btn_undo", "nightrun.battle.btn_intent", "nightrun.battle.btn_end" };
            bool[] usable = { true, b.CanUndoMove, true, true };
            float w = BattleView.PonderBarW, h = BattleView.PonderBarH, x = (_bar ? 880f : 640f - (4f * w + 24f) / 2f);
            for (int i = 0; i < PonderFilm.Controls.Length; i++)
            {
                var r = new Rect(x + i * (w + 8f), 572f, w, h);
                string where = PonderFilm.Controls[i], icon = icons[i], word = words[i];
                bool can = usable[i], down = i == 2 && _snap.Aim.Intents || _film.Presses.Exists(p => p.Where == where && _t >= p.Down && _t < p.End);
                _p.Group(where, can + "|" + down, r.x, r.y, 1f, root => BattleView.PonderBarButton(root, w, h, icon, word, can, down));
                Spot(where, r);
                _solid.Add(r);
            }
        }


        private void Pack(PonderPack k)
        {
            var r = new Rect(Floor.x + 16f, Floor.yMax - 118f, 4f * 76f + 16f, 92f);
            _p.Plate(r, Dark, Ui.CyanDim);
            for (int i = 0; i < 4; i++) _p.Plate(new Rect(r.x + 8f + i * 76f, r.y + 10f, 72f, 72f), Ui.PanelDark, Ui.CyanDim, 1f);
            var cell = new Rect(r.x + 8f, r.y + 10f, 72f, 72f);
            Sprite pic = BattleView.FlyIcon(k.What == "food" ? "processed_meat" : k.What == "water" ? "bottled_water" : "bandage_item");
            if (pic != null) _p.Picture(Grow(cell, -6f), pic, Color.white);
            Spot("pack", cell);
            _solid.Add(r);
        }


        private void Band(PonderBand band)
        {
            Vector2 a = Cell(band.From).center, z = Cell(band.Till).center;
            var c = new Color(1f, 1f, 1f, 0.9f);
            _p.Line(a, z, 2f, c);
            _p.Box(a.x - 4f, a.y - 4f, 8f, 8f, c);
            _p.Box(z.x - 4f, z.y - 4f, 8f, 8f, c);
        }

        private void Turn(PonderCue c)
        {
            var r = new Rect(500f, 392f, 280f, 52f);
            float keep = _p.Alpha;
            _p.Alpha *= Mathf.Clamp01((_t - c.At) / 0.15f) * Mathf.Clamp01((c.End - _t) / 0.2f);
            _p.Plate(r, Shade, Ui.Cyan);
            _p.Text(r, 24f, TextAlignmentOptions.Center, Ui.Ink, Loc.T("nightrun.ponder.next_turn"));
            _p.Alpha = keep;
        }



        private static readonly Rect Whole = new Rect(106f, 104f, 1136f, 510f);
        private const float Small = 0.6f, Big = 1.444f;


        private void Screen(float alpha)
        {
            _p.Alpha = alpha;
            _p.Plate(Whole, Ui.WinBg, Ui.CyanDim);
            _p.Plate(new Rect(Whole.x + 12f, Whole.y + 12f, 890f, Whole.height - 24f), Ui.PanelDark, Ui.CyanDim, 1f);
            _p.Plate(new Rect(Whole.xMax - 216f, Whole.y + 12f, 204f, Whole.height - 24f), Ui.PanelDark, Ui.CyanDim, 1f);
            for (int i = 0; i < 4; i++) _p.Box(Whole.xMax - 204f, Whole.y + 164f + i * 34f, 180f, 20f, Ui.Panel);
            for (int i = 0; i < 8; i++) _p.Box(Whole.x + 210f + i * 62f, Whole.yMax - 66f, 50f, 40f, Ui.Panel);
        }


        private void Vitals(float focus)
        {
            Battle b = Hand().In;
            Unit p = b.Find(Battle.HeroId);
            List<StatusEntry> list = BattleView.PonderStatus(b);
            string state = (p.Needs == null ? "" : p.Needs.Fed + "|" + p.Needs.Water) + "|" + p.Pain + "|" + p.Stamina + "|" + StatusList.Sig(list);
            Zoomed("vitals", state, focus, new Vector2(480f, _stacked ? 10f : 40f), 1f, side => BuildVitals(side, b, p, list));
        }


        private Vector2 Zoomed(string name, string state, float focus, Vector2 big, float scale, Action<RectTransform> build)
        {
            float u = focus * focus * (3f - 2f * focus);
            var small = new Vector2(Whole.xMax - 210f, Whole.y + 36f);
            Vector2 at = Vector2.Lerp(small, big, u);
            _p.Group(name, state, at.x, at.y, Mathf.Lerp(Small, scale, u), build);
            foreach (KeyValuePair<string, KeyValuePair<RectTransform, Rect>> part in _handParts) _spots[part.Key] = _p.Where(part.Value.Key, part.Value.Value);
            _solid.Add(_spots[name]);
            _solid.Add(_spots[name]);
            return at;
        }

        private void BuildVitals(RectTransform side, Battle b, Unit p, List<StatusEntry> list)
        {
            _handParts.Clear();
            BattleView.Bar[] bars;
            TextMeshProUGUI[] nums;
            SideCol.Rows(side, SideCol.W, p.Needs != null, b.Cfg, out bars, out nums);
            SideCol.SetRows(bars, nums, p.Needs, p.Pain, Mathf.Min(p.Stamina, b.StaminaCap), b.Cfg, b.StaminaCap);
            float top = SideCol.RowsBottomOf(p.Needs != null) + 8f;
            var chips = Ui.Rect(side, "chips", SideCol.Pad, top, SideCol.W, 1f);
            var tips = Ui.Rect(side, "tips", 0f, 0f, SideCol.W, 1f);
            float h = StatusChips.Draw(chips, SideCol.W - 2f * SideCol.Pad, list, tips, SideCol.Pad, top, SideCol.W, 400f, new List<ChipHover>());
            string[] names = { "fed", "water", "pain", "stamina" };
            for (int r = p.Needs != null ? 0 : 2; r < names.Length; r++) _handParts[names[r]] = Part(side, SideCol.RowY(r, p.Needs != null) - 4f, SideCol.RowH);
            _handParts["chips"] = Part(side, top - 4f, Mathf.Max(h, 24f) + 4f);
            _handParts["vitals"] = Part(side, SideCol.RowsTop - 6f, top + h - SideCol.RowsTop + 10f);
        }


        private static KeyValuePair<RectTransform, Rect> Part(RectTransform side, float top, float h)
        {
            return new KeyValuePair<RectTransform, Rect>(side, new Rect(0f, -top - h, SideCol.W, h));
        }

        private void Hand(float focus)
        {
            PonderHand hand = Hand();
            Battle b = hand.In;
            HeldItem gun = b.Find(Battle.HeroId).Hands[PonderMoves.GunHand];
            PonderPress press = _film.Presses.Find(x => _t >= x.Down && _t < x.End);
            bool menu = _film.Menus.Exists(m => m.On(_t));
            RecoilPreview kick = b.PreviewRecoil(PonderMoves.GunHand);
            if (hand.Kick >= 0) kick.Now = hand.Kick;
            bool cells = gun != null && KickCells.Has(gun.Weapon);
            int used = cells ? b.KickNow(b.Find(Battle.HeroId), gun) : 0;
            bool cock = gun != null && gun.Weapon.BoltCost > 0 && b.CanApply(BattleAction.Bolt(PonderMoves.GunHand), out _);
            string down = press != null ? press.Where : null, state = used + "|" + (gun == null ? "" : gun.Weapon.Id + "|" + hand.Loaded + "|" + gun.Rounds + "|" + gun.Jammed + "|" + gun.Weapon.ModeNow + "|" + b.MySpareTotal(gun.Weapon.Caliber)) + "|" + kick.Has + kick.Now + "|" + down + "|" + menu + cock;
            var big = new Vector2(560f, _stacked ? 30f : 72f);
            Vector2 at = Zoomed("hand", state, focus, big, Big, side => Build(side, b, gun, hand.Loaded, kick, down, menu, cock));
            if (menu) _solid.Add(_spots["menu:"]);
            if (focus < 1f) { _p.Frame(Grow(_spots["hand"], 5f), 3f, Pulse()); return; }
            int ap = b.Find(Battle.HeroId).AP, all = b.Cfg.ActionPoints;
            var card = new Rect(at.x - 62f - all * 27f - 24f, at.y + 6f, 62f + all * 27f, 32f);
            _p.Plate(card, Dark, Ui.CyanDim);
            _p.Text(new Rect(card.x + 8f, card.y, 54f, card.height), 16f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.hud_ap"));
            for (int i = 0; i < all; i++) _p.Box(card.x + 60f + i * 27f, card.y + 9f, 24f, 14f, i < ap ? Green : new Color(0.17f, 0.20f, 0.14f));
            Spot("ap", card);
            _solid.Add(card);
            if (!_tires) return;
            var tired = new Rect(card.x, card.yMax + 4f, card.width, 30f);
            _p.Plate(tired, Dark, Ui.CyanDim);
            Spot("stamina", tired);
            _solid.Add(tired);
            _p.Text(new Rect(tired.x + 8f, tired.y, tired.width - 16f, tired.height), 16f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.squad.act_stamina", b.Find(Battle.HeroId).Stamina));
        }

        private static readonly Regex Gap = new Regex("　|  ");


        private void Build(RectTransform side, Battle b, HeldItem gun, int loaded, RecoilPreview kick, string down, bool menu, bool cock)
        {
            _handParts.Clear();
            TextMeshProUGUI word;
            UiButton block = BattleView.MakeHandBlock(side, 0f, 1, null, out word);
            bool shoots = gun != null && gun.Weapon.IsGun, modes = shoots && gun.Weapon.HasModes, bolt = shoots && gun.Weapon.BoltCost > 0;
            string text = Loc.T("nightrun.battle.hand_empty", b.WeaponInHand(-1).Damage);
            if (gun != null)
            {
                HeldItem shown = gun.Clone();
                shown.Loaded = loaded;
                text = HandBlock.Text(shoots ? GameBridge.GunName(gun.Weapon.Id, b.Guns.Table) : GameBridge.VanillaItemName(gun.Weapon.Id), shown, b.MySpareTotal, b.MyCells, gun.Jammed);
            }
            block.Set(text, true, true);
            word.color = block.Label.color;
            BattleView.LayoutHandBlock(block, shoots, SideCol.W, (modes ? 1 : 0) + (bolt ? 1 : 0));
            Part("hand", (RectTransform)block.transform);
            Words(block.Label);
            float tall = BattleView.HandRowH;
            if (gun != null && KickCells.Has(gun.Weapon))
            {
                tall += HandBlock.KickRowH;
                HandBlock.SetHeight(block, 0f, tall);
                RectTransform row = HandBlock.CellsRow(block, SideCol.W, b.KickCapOf(gun.Weapon), b.KickNow(b.Find(Battle.HeroId), gun), 0);

                var last = (RectTransform)row.GetChild(row.childCount - 1);
                row.sizeDelta = new Vector2(last.anchoredPosition.x + last.sizeDelta.x, row.sizeDelta.y);
                Part("hand.recoil", row);
            }
            else if (kick.Has)
            {
                tall += HandBlock.KickRowH;
                HandBlock.SetHeight(block, 0f, tall);
                Part("hand.recoil", HandBlock.RecoilRow(block, SideCol.W, kick, false, out text));
            }
            Part("hand", (RectTransform)block.transform);
            if (!shoots) return;
            float x = HandBlock.IconX(SideCol.W);
            Small3("reload", BattleView.MakeHandIconButton(side, x, 0f, HandBlock.ReloadIcon(gun.Jammed), HandBlock.ReloadIconW, Loc.T("nightrun.battle.btn_reload"), null), down);
            Small3("ammo", BattleView.MakeHandIconButton(side, x, BattleView.HandBtnStep, HandBlock.AmmoIcon, HandBlock.AmmoIconW, Loc.T("nightrun.battle.ammo_type"), null), down);
            if (modes)
            {
                UiButton mode = BattleView.MakeModeButton(side, HandBlock.ModeX(SideCol.W), 0f, null);
                BattleView.ShowMode(mode, gun.Weapon, true);
                Small3("mode", mode, down);
                Part("hand.mode", (RectTransform)mode.transform);
            }
            if (bolt)
            {
                UiButton pull = BattleView.MakeBoltButton(side, HandBlock.ModeX(SideCol.W) - (modes ? BattleView.HandModeW + 2f : 0f), 0f, null);
                pull.Set(null, cock, down == "button:bolt");
                Part("button:bolt", (RectTransform)pull.transform);
            }
            if (menu) Menu(side, b, gun, tall, down);
        }

        private void Small3(string name, UiButton b, string down)
        {
            b.Set(null, true, down == "button:" + name);
            Part("button:" + name, (RectTransform)b.transform);
        }

        private void Menu(RectTransform side, Battle b, HeldItem gun, float tall, string down)
        {
            var rows = new List<BattleView.AmmoMenuRow>();
            var names = new List<string>();
            foreach (AmmoKind kind in HandBlock.AmmoListed(gun, k => b.MyCarriesRounds(gun.Weapon.Caliber, k)))
            {
                int have = b.MySpareRounds(gun.Weapon.Caliber, kind);
                rows.Add(new BattleView.AmmoMenuRow { Label = HandBlock.AmmoRow(kind, have), Usable = have > 0 });
                names.Add("menu:" + ModStats.RoundNames[(int)kind]);
            }
            ClickCatcher nobody;
            RectTransform box;
            BattleView.BuildAmmoMenu(side, tall + 6f, Loc.T("nightrun.battle.ammo_menu_title", BattleView.CostWord(b.ReloadCostOf(gun.Weapon))), rows, null, out nobody, out box);
            Part("menu:", box);
            for (int i = 0; i < rows.Count; i++)
            {
                Part(names[i], rows[i].Rect);
                if (names[i] == down) rows[i].Rect.GetComponent<UiButton>().Set(null, true, true);
            }
        }

        private void Part(string name, RectTransform t) { _handParts[name] = new KeyValuePair<RectTransform, Rect>(t, t.rect); }


        private void Words(TextMeshProUGUI lab)
        {
            string[] names = { "hand.mag", "hand.ammo", "hand.spare" };
            lab.ForceMeshUpdate();
            string text = lab.GetParsedText();
            int at = text.IndexOf('\n') + 1;
            _handParts["hand.name"] = at > 1 ? Span(lab, 0, at - 2) : _handParts["hand"];
            string[] words = Gap.Split(text.Substring(at));
            for (int i = 0; i < names.Length; i++)
            {
                if (words.Length != names.Length) { _handParts[names[i]] = _handParts["hand"]; continue; }
                int from = text.IndexOf(words[i], at, StringComparison.Ordinal), to = from + words[i].Length - 1;
                _handParts[names[i]] = Span(lab, from, to);
                at = to + 1;
            }
        }


        private static KeyValuePair<RectTransform, Rect> Span(TextMeshProUGUI lab, int from, int to)
        {
            TMP_CharacterInfo a = lab.textInfo.characterInfo[from], z = lab.textInfo.characterInfo[to];
            return new KeyValuePair<RectTransform, Rect>(lab.rectTransform, Rect.MinMaxRect(a.bottomLeft.x - 2f, a.descender, z.topRight.x + 2f, a.ascender));
        }



        private static Sprite _arrow;

        private static Sprite Arrow()
        {
            if (_arrow != null) return _arrow;
            string[] rows = { "#...........", "##..........", "#o#.........", "#oo#........", "#ooo#.......", "#oooo#......", "#ooooo#.....", "#oooooo#....", "#ooooooo#...", "#oooooooo#..", "#ooooo#####.", "#oo#oo#.....", "#o#.#oo#....", "##..#oo#....", "#....#oo#...", ".....#oo#...", "......##...." };
            var tex = new Texture2D(12, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 12; x++) tex.SetPixel(x, rows.Length - 1 - y, rows[y][x] == '#' ? Color.black : rows[y][x] == 'o' ? Ui.Ink : Color.clear);
            tex.Apply();
            return _arrow = Sprite.Create(tex, new Rect(0f, 0f, 12f, rows.Length), new Vector2(0f, 1f), 1f);
        }


        private Vector2 Target(PonderPress p) { Rect r; return Spotted(p.Where, out r) ? r.center : _seen.TryGetValue(p.Where, out r) ? r.center : new Vector2(640f, 360f); }

        private bool Spotted(string where, out Rect r)
        {
            if (!where.StartsWith("cell:")) return _spots.TryGetValue(where, out r);
            string[] at = where.Substring("cell:".Length).Split(',');
            r = Cell(new Pos(int.Parse(at[0]), int.Parse(at[1])));
            return true;
        }
        private readonly Dictionary<string, Rect> _seen = new Dictionary<string, Rect>();

        private void Pointer()
        {
            int i = _film.Presses.FindLastIndex(p => p.At <= _t);
            if (i < 0) return;
            PonderPress now = _film.Presses[i], next = i + 1 < _film.Presses.Count ? _film.Presses[i + 1] : null, was = i > 0 ? _film.Presses[i - 1] : null;
            bool open = _film.Menus.Exists(m => m.On(_t));
            if (_t > now.End + 0.35f && !open) return;
            Rect here;
            if (Spotted(now.Where, out here)) _seen[now.Where] = here;
            Vector2 to = Target(now), from = was != null && was.End + 0.5f > now.At || was != null && open ? Target(was) : to + new Vector2(-190f, 230f);
            Vector2 at = Vector2.Lerp(from, to, Ease((_t - now.At) / PonderFilm.Slide));
            bool down = _t >= now.Down && _t < now.End;
            float prompt = Mathf.Clamp01((_t - now.At - PonderFilm.Slide) / 0.15f) * Mathf.Clamp01((now.End + 0.2f - _t) / 0.2f);
            if (prompt > 0f) Prompt(to, now.Key, down, prompt, now.Right);
            float k = down ? 1.8f : 2.2f;
            _p.Box(at.x, at.y, 12f * k, 17f * k, Color.white, Arrow());
        }


        private void Prompt(Vector2 to, string key, bool down, float alpha, bool right)
        {
            float keep = _p.Alpha, cap = key != null ? Mathf.Max(34f, Ui.TextW(key, 19f) + 16f) : 0f, w = key != null ? 78f + cap : 52f;
            _p.Alpha *= alpha;
            var r = new Rect(Mathf.Min(1250f - w, to.x + 34f), to.y + 30f, w, 60f);
            _p.Plate(r, Shade, Ui.Cyan);
            var body = new Rect(r.x + 14f, r.y + 9f, 26f, 42f);
            _p.Plate(body, Ui.PanelLight, Ui.Ink);
            _p.Box(body.x + (right ? 14f : 2f), body.y + 2f, 10f, 15f, down ? Ui.Warn : new Color(0.66f, 0.56f, 0.24f));
            _p.Box(body.x + 12f, body.y, 2f, 18f, Ui.Ink);
            _p.Box(body.x, body.y + 17f, 26f, 2f, Ui.Ink);
            if (key != null)
            {
                _p.Text(new Rect(r.x + 44f, r.y, 20f, r.height), 18f, TextAlignmentOptions.Center, Ui.Dim, "/");
                var c = new Rect(r.x + 66f, r.y + 13f, cap, 34f);
                _p.Plate(c, down ? Ui.Warn : Ui.PanelLight, Ui.Ink);
                _p.Text(c, 19f, TextAlignmentOptions.Center, down ? Ui.PanelDark : Ui.Ink, key);
            }
            _p.Alpha = keep;
        }



        private Color Pulse() { Color c = Ui.Warn; c.a = 0.55f + 0.45f * Mathf.Sin(_t * 7f); return c; }

        private static Rect Grow(Rect r, float by) { return new Rect(r.x - by, r.y - by, r.width + 2f * by, r.height + 2f * by); }

        private void Glow(PonderLine g) { Rect? at = Place(g.Where, null); if (at != null) _p.Frame(Grow(at.Value, 5f), 3f, Pulse()); }


        private Rect? Place(string where, Pos? cell)
        {

            if (cell != null) return Grow(new Rect(FeetX(cell.Value) - _cell / 2f, FeetY(cell.Value) - _cell, _cell, _cell), -_cell * 0.2f);
            if (where == null) return null;
            Rect r;
            if (_spots.TryGetValue(where, out r)) return r;
            string part;
            int id = _film.Person(where, out part);
            if (id >= 0 && _spots.TryGetValue(where.Substring(0, where.Length - part.Length).TrimEnd('.'), out r)) return r;
            return _handParts.Count > 0 && _spots.TryGetValue("hand", out r) ? r : (Rect?)null;
        }

        private void Say(PonderLine l)
        {
            Rect? to = Place(l.Where, l.Cell);
            float alpha = Mathf.Clamp01((_t - l.At) / 0.25f) * Mathf.Clamp01((l.End - _t) / 0.2f);
            _p.Alpha = alpha;
            if (l.Rows != null) Compare(l.Rows);
            const float size = 21f;
            if (l.Box == null)
            {
                float wide, narrow;
                Rect a = Find(Fit(l.Text, size, 430f), to, out wide), b = Find(Fit(l.Text, size, 290f), to, out narrow);
                l.Box = narrow + 80f < wide ? b : a;
            }
            Rect box = l.Box.Value;
            if (to != null)
            {
                Vector2 a, z;
                Leader(box, to.Value, out a, out z);
                _p.Line(a, z, 3f, Ui.Ring);
                _p.Box(z.x - 4f, z.y - 4f, 8f, 8f, Ui.Ring);
            }
            _p.Plate(box, Shade, Ui.Cyan);
            _p.Text(new Rect(box.x + 16f, box.y + 10f, box.width - 30f, box.height - 20f), size, TextAlignmentOptions.TopLeft, Ui.Ink, l.Text, true);
            _p.Alpha = 1f;
        }


        private static void Leader(Rect box, Rect to, out Vector2 a, out Vector2 z)
        {
            bool body = to.height > 110f;
            float inX = to.width * 0.3f, inY = to.height * 0.25f;
            z = new Vector2(Mathf.Clamp(box.center.x, to.x + inX, to.xMax - inX), Mathf.Clamp(box.center.y, to.y + inY, to.yMax - inY));
            if (!body)
            {
                if (box.y >= to.yMax) z.y = to.yMax;
                else if (box.yMax <= to.y) z.y = to.y;
                else z.x = box.center.x < to.center.x ? to.x : to.xMax;
            }
            a = new Vector2(Mathf.Clamp(z.x, box.x + 12f, box.xMax - 12f), Mathf.Clamp(z.y, box.y + 8f, box.yMax - 8f));
            if (a.y > box.y + 8f && a.y < box.yMax - 8f) a.x = z.x < box.center.x ? box.x : box.xMax;
            else a.y = z.y < box.center.y ? box.y : box.yMax;
        }

        private Vector2 Fit(string text, float size, float max)
        {
            Vector2 need = _p.Measure(text, size, max);

            float low = 0f, wide = Mathf.Min(need.x, max);
            while (wide - low > 2f)
            {
                float mid = (low + wide) / 2f;
                if (_p.Measure(text, size, mid).y > need.y) low = mid; else wide = mid;
            }
            return new Vector2(Mathf.Ceil(wide) + 34f, Mathf.Ceil(need.y) + 22f);
        }


        private Rect Find(Vector2 size, Rect? to, out float least)
        {
            var best = new Rect(640f - size.x / 2f, 120f, size.x, size.y);
            least = float.MaxValue;
            for (float y = 88f; y + size.y <= 624f; y += 12f)
                for (float x = Floor.x; x + size.x <= Floor.xMax; x += 16f)
                {
                    var r = new Rect(x, y, size.x, size.y);
                    float cost = y < 110f && x < 420f ? 4000f : 0f;
                    cost += Mathf.Max(0f, r.yMax - Floor.yMax) * 10f;
                    foreach (Rect s in _solid) cost += Overlap(Grow(r, 10f), s) * 4f;
                    if (to == null) cost += Mathf.Abs(r.center.x - 640f) + Mathf.Abs(r.center.y - 180f);
                    else
                    {
                        Vector2 a, z;
                        Leader(r, to.Value, out a, out z);
                        cost += Overlap(Grow(r, 10f), to.Value) * 4f + Mathf.Abs((a - z).magnitude - 70f) * 2f + (z - r.center).magnitude * 0.2f;
                        foreach (Rect s in _solid)
                            for (int k = 1; k < 8; k++)
                            {
                                Vector2 p = Vector2.Lerp(a, z, k / 8f);
                                if (s.Contains(p) && !to.Value.Contains(p)) cost += s.Overlaps(to.Value) ? 60f : 150f;
                            }
                    }
                    if (cost < least) { least = cost; best = r; }
                }
            return best;
        }

        private static float Overlap(Rect a, Rect b)
        {
            return Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.x, b.x)) * Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.y, b.y));
        }


        private void Compare(List<KeyValuePair<string, int>> rows)
        {
            float word = 0f;
            int most = 1;
            foreach (KeyValuePair<string, int> r in rows) { word = Mathf.Max(word, Ui.TextW(r.Key, 17f)); most = Math.Max(most, r.Value); }
            float step = Mathf.Min(26f, 330f / most), w = word + most * step + 90f;
            var box = new Rect(230f, 112f, w, rows.Count * 36f + 18f);
            _p.Plate(box, Dark, Ui.CyanDim);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = box.y + 10f + i * 36f;
                _p.Text(new Rect(box.x + 14f, y, word + 10f, 32f), 17f, TextAlignmentOptions.Left, Ui.Ink, rows[i].Key);
                for (int n = 0; n < rows[i].Value; n++) _p.Box(box.x + word + 32f + n * step, y + 7f, step - 5f, 18f, i == 0 ? Orange : Green);
                _p.Text(new Rect(box.x + word + 32f + rows[i].Value * step + 6f, y, 44f, 32f), 19f, TextAlignmentOptions.Left, i == 0 ? Orange : Green, rows[i].Value.ToString());
            }
            _solid.Add(box);
        }
    }
}
