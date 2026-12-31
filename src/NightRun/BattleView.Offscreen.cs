using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{




    internal static partial class BattleView
    {
        private const float EdgeBox = 44f, EdgeChevron = 22f, EdgeMargin = 6f;

        private static readonly SortedDictionary<int, string> _edgeWho = new SortedDictionary<int, string>();
        private static RectTransform _edgeRoot;
        private static string _edgeSig;
        private static readonly List<Rect> _edgeRects = new List<Rect>();


        private static bool OthersTurn { get { return _tailWait || _thought; } }

        private static string EdgeIcon(EventType t)
        {
            switch (t)
            {
                case EventType.Moved: return "nr_icon_move";
                case EventType.ShotHit: case EventType.ShotMiss: case EventType.EnemyShotHit: case EventType.EnemyShotMiss:
                case EventType.ShotgunBlast: case EventType.BandShot: return "nr_icon_fire";
                case EventType.MeleeHit: case EventType.MeleeMiss: case EventType.ZapHit: case EventType.ZapMiss:
                case EventType.EnemyHit: case EventType.EnemyMiss: case EventType.Stole: return "nr_icon_hit";
                case EventType.EnemyThrown: return "nr_icon_throw";
                case EventType.GrenadeBlast: return "nr_icon_grenade";
                case EventType.AlarmRun: case EventType.AlarmRung: return "nr_icon_alarm";
                default: return null;
            }
        }


        private static void MarkEdge(BattleEvent e)
        {
            string icon = IsAlert(e) ? "nr_icon_exclaim" : EdgeIcon(e.Type);
            if (icon != null) _edgeWho[e.UnitId] = icon;
        }

        private static void ClearEdges()
        {
            _edgeWho.Clear();
            EdgeTick();
        }

        private static bool InView(Vector2 p) { return p.x >= 0f && p.x <= AreaW && p.y >= 0f && p.y <= AreaH; }


        private static void EdgeTick()
        {
            List<int> drop = null;
            var at = new List<Rect>();
            var shown = new List<int>();
            var dirs = new List<string>();
            string sig = "";
            foreach (KeyValuePair<int, string> kv in _edgeWho)
            {
                Unit u = _b.Find(kv.Key);
                Vector2 p = u != null ? ViewOf(u.Pos) : Vector2.zero;
                if (u == null || FallenNow(kv.Key) || InView(p)) { (drop ?? (drop = new List<int>())).Add(kv.Key); continue; }
                string dir;
                Rect r = EdgeSpot(p, at, out dir);
                at.Add(r);
                shown.Add(kv.Key);
                dirs.Add(dir);
                sig += kv.Key + kv.Value + dir + Mathf.Round(r.x) + "," + Mathf.Round(r.y) + ";";
            }
            if (drop != null) foreach (int id in drop) _edgeWho.Remove(id);
            _edgeRects.Clear();
            _edgeRects.AddRange(at);
            if (sig == _edgeSig && (_edgeRoot != null || sig.Length == 0)) return;
            _edgeSig = sig;
            if (_edgeRoot == null)
            {
                if (sig.Length == 0 || _panFree == null) return;
                _edgeRoot = Ui.Rect((RectTransform)_panFree.parent, "offscreen", 0f, BoardY, AreaW, AreaH);
                _edgeRoot.SetSiblingIndex(_panFree.GetSiblingIndex());
            }
            Clear(_edgeRoot);
            for (int i = 0; i < shown.Count; i++) DrawEdge(shown[i], _edgeWho[shown[i]], at[i], dirs[i]);
        }


        private static IEnumerable<Rect> EdgeRectsOnMap()
        {
            foreach (Rect r in _edgeRects) yield return new Rect(r.x + VLeft, r.y + VTop, r.width, r.height);
        }




        private static Rect EdgeSpot(Vector2 p, List<Rect> taken, out string dir)
        {
            float outX = Mathf.Max(-p.x, p.x - AreaW), outY = Mathf.Max(-p.y, p.y - AreaH);
            bool side = outX >= outY;
            dir = side ? (p.x < 0f ? "l" : "r") : (p.y < 0f ? "u" : "d");
            float w = side ? EdgeBox + EdgeChevron : EdgeBox, h = side ? EdgeBox : EdgeBox + EdgeChevron;
            float x0 = EdgeMargin, x1 = AreaW - EdgeMargin - w, y0 = _padT + EdgeMargin, y1 = AreaH - _padB - EdgeMargin - h;
            var r = new Rect(Mathf.Clamp(p.x - w / 2f, x0, x1), Mathf.Clamp(p.y - h / 2f, y0, y1), w, h);
            if (dir == "l") r.x = x0; else if (dir == "r") r.x = x1; else if (dir == "u") r.y = y0; else r.y = y1;
            float step = (side ? h : w) + 4f, from = side ? r.y : r.x, lo = side ? y0 : x0, hi = side ? y1 : x1;
            for (int k = 1; k < 40 && taken.Exists(t => t.Overlaps(r)); k++)
            {
                float next = from + ((k & 1) != 0 ? 1f : -1f) * ((k + 1) / 2) * step;
                if (next < lo || next > hi) continue;
                if (side) r.y = next; else r.x = next;
            }
            return r;
        }

        private static void DrawEdge(int id, string icon, Rect r, string dir)
        {
            float bx = r.x + (dir == "l" ? EdgeChevron : 0f), by = r.y + (dir == "u" ? EdgeChevron : 0f);
            UiButton b = Ui.Button(_edgeRoot, bx, by, EdgeBox, EdgeBox, "", 16f, () => LookAt(id));
            b.DevName = "offscreen_" + id;
            Image img = Ui.Box(b.transform, 6f, 6f, EdgeBox - 12f, EdgeBox - 12f, Color.white);
            img.sprite = HdIcon(icon);
            img.preserveAspect = true;
            b.Icon = img;
            if (icon == "nr_icon_exclaim") b.IconOn = Ui.Warn;
            b.Apply();
            float cx = dir == "l" ? r.x : dir == "r" ? bx + EdgeBox : bx + (EdgeBox - EdgeChevron) / 2f;
            float cy = dir == "u" ? r.y : dir == "d" ? by + EdgeBox : by + (EdgeBox - EdgeChevron) / 2f;
            Image tip = Ui.Box(_edgeRoot, cx, cy, EdgeChevron, EdgeChevron, Ui.Cyan);
            tip.sprite = Art.Get("nr_icon_face_" + dir);
            tip.raycastTarget = false;
        }


        private static void LookAt(int id)
        {
            DropPush(true);
            SettleZoom();
            Vector2 p = CamOn(PosOf(id));
            _tpx = Mathf.Round(p.x);
            _tpy = Mathf.Round(p.y);
            Moved("点画面边上的箭头");
        }
    }
}
