using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class RouteMap
    {
        private const float PassBadgeW = 30f;


        private static string SecurityTitle(Route route, RouteNode n)
        {
            return n.Id == GateTrip.SecurityRoomOf(route) ? Loc.T("nightrun.security.route_title") : null;
        }


        private static string SecurityLine(Route route, RouteNode n)
        {
            if (!GateTrip.On(route) || n.Id != GateTrip.SecurityRoomOf(route)) return null;
            int s = UpperSecurity.CardState(route);
            return s == 1 ? Loc.T("nightrun.security.route_card_here") : s == 2 ? Loc.T("nightrun.security.route_card_taken") : null;
        }


        private static readonly string[] ShieldArt =
        {
            "kkkkkkkkkkk",
            "kYYYYYYYYYk",
            "kYYYYrYYYYk",
            "kYYYrrrYYYk",
            "kYrrrrrrrYk",
            "kYYrrrrrYYk",
            "kYYrrYrrYYk",
            "kyYYYYYYYyk",
            ".kyYYYYYyk.",
            "..kyYYYyk..",
            "...kyYyk...",
            "....kkk....",
        };


        private static readonly string[] PassArt =
        {
            "kkkkkkk",
            "krrrrrk",
            "krrkrrk",
            "kwwwwwk",
            "kwyywwk",
            "kwyywwk",
            "kwwwwwk",
            "kwgggwk",
            "kkkkkkk",
        };


        internal static int DevCaptainBadges;
        internal static int DevCaptainLocks;
        internal static string DevPassBadge = "";

        private static void Pixels(RectTransform root, string[] art, float x0, float y0, float px, System.Func<char, Color> color)
        {
            for (int y = 0; y < art.Length; y++)
            {
                string row = art[y];
                for (int x = 0; x < row.Length; )
                {
                    char ch = row[x];
                    int run = 1;
                    while (x + run < row.Length && row[x + run] == ch) run++;
                    if (ch != '.') Ui.Box(root, x0 + x * px, y0 + y * px, run * px, px, color(ch));
                    x += run;
                }
            }
        }


        private static void CaptainBadge(RectTransform root, Route route, int j, Vector2 c, List<Taken> taken)
        {
            int from = root.childCount;
            const float px = 2f;
            float x0 = Mathf.Round(c.x + RingR - 9f), y0 = Mathf.Round(c.y - RingR - 13f);
            Pixels(root, ShieldArt, x0, y0, px,
                ch => ch == 'k' ? Outline : ch == 'r' ? Ui.Bad : ch == 'y' ? (Color)new Color32(168, 124, 36, 255) : (Color)new Color32(232, 190, 78, 255));
            Rect all = Grow(new Rect(x0, y0, ShieldArt[0].Length * px, ShieldArt.Length * px), 5f);

            Image hit = Ui.Box(root, all.x, all.y, all.width, c.y - RingR - 1f - all.y, new Color(1f, 1f, 1f, 0f));
            hit.raycastTarget = true;
            System.Action<bool> hover = on => ShowTip(on, on ? RunSession.ExitTip(route, j) : null, all, CardTipW);
            hit.gameObject.AddComponent<RowHover>().OnHover = hover;
            _devBadgeHover = hover;
            taken.Add(new Taken(all, CaptainWeight));
            KeepOnTop(root, from);
            DevCaptainBadges++;
        }

        private static System.Action<bool> _devBadgeHover;


        private const float CaptainWeight = 20f;
        private static readonly List<Transform> _captainTop = new List<Transform>();

        private static void KeepOnTop(RectTransform root, int from)
        {
            for (int k = from; k < root.childCount; k++) _captainTop.Add(root.GetChild(k));
        }


        private static void RaiseCaptainMarks()
        {
            foreach (Transform t in _captainTop) if (t != null) t.SetAsLastSibling();
            _captainTop.Clear();
        }


        internal static string DevHoverCaptainBadge()
        {
            if (_devBadgeHover == null) return null;
            _devTip = null;
            _devBadgeHover(true);
            return _devTip;
        }


        private static void PassBadge(RectTransform root, Route route, Rect card)
        {
            int s = UpperSecurity.CardState(route);
            DevPassBadge = s == 2 ? "没画" : s == 1 ? "亮" : "暗";
            if (s == 2) return;
            float dim = s == 1 ? 1f : 0.55f;
            const float px = 2f;
            Pixels(root, PassArt, Mathf.Round(card.xMax - PassArt[0].Length * px - 7f), Mathf.Round(card.y + (CardHead - PassArt.Length * px) / 2f), px, ch =>
            {
                Color k = ch == 'k' ? Outline : ch == 'r' ? Ui.Bad : ch == 'y' ? (Color)new Color32(232, 190, 78, 255) : ch == 'g' ? (Color)new Color32(112, 106, 118, 255) : (Color)new Color32(226, 220, 206, 255);
                return ch == 'k' ? k : new Color(k.r * dim, k.g * dim, k.b * dim, 1f);
            });
        }


        private static void CaptainLock(RectTransform root, Route route, int j, Vector2 c, bool across, Rect gap, List<Taken> taken)
        {
            int from = root.childCount;
            string word = Loc.T("nightrun.security.route_hard");
            float tw = Mathf.Ceil(Ui.TextW(word, 16f)) + 14f, th = 26f;

            Rect r = across ? new Rect(c.x - tw / 2f, gap.yMin - 16f - th, tw, th) : new Rect(gap.xMax + 16f, c.y - th / 2f, tw, th);
            Ui.Box(root, r.x, r.y, r.width, r.height, Ui.MapBg);
            Ui.Frame(root, r.x, r.y, r.width, r.height, 2f, Ui.Bad);
            T(root, r.x, r.y, r.width, r.height, 16f, TextAlignmentOptions.Center, Ui.Bad, word);
            taken.Add(new Taken(Grow(r, 4f), CaptainWeight));
            Rect all = Union(Grow(gap, 6f), r);
            Image hit = Ui.Box(root, all.x, all.y, all.width, all.height, new Color(1f, 1f, 1f, 0f));
            hit.raycastTarget = true;
            hit.gameObject.AddComponent<RowHover>().OnHover = on => ShowTip(on, on ? RunSession.CaptainTip(route, j) : null, all, CardTipW);
            KeepOnTop(root, from);
            DevCaptainLocks++;
        }
    }
}
