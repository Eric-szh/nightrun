using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    internal static partial class RouteMap
    {

        internal static readonly List<string> DevChasers = new List<string>();


        private static readonly HashSet<int> _chaseClickable = new HashSet<int>();


        private static string ChaseTip(Route route, int id)
        {
            string tip = null;
            foreach (ChaserSquad s in GateTrip.SquadsOf(route))
            {
                if (s.Delay > 0 || s.Fight || s.At != id) continue;
                string line = Loc.T(s.Fast ? "nightrun.chase.tag_tip_fast" : "nightrun.chase.tag_tip_slow", s.Men.Count);
                tip = tip == null ? line : tip + "\n" + line;
            }
            return tip;
        }

        private static void DrawChasers(RectTransform root, Route route)
        {
            DevChasers.Clear();
            if (route == null || GateTrip.SquadsOf(route).Count == 0) return;
            var perStation = new Dictionary<int, int>();
            foreach (ChaserSquad s in GateTrip.SquadsOf(route))
            {
                if (s.Delay > 0 || s.Fight || s.At < 0 || s.At >= route.Nodes.Count) continue;
                int k;
                perStation.TryGetValue(s.At, out k);
                perStation[s.At] = k + 1;
                Vector2 c = Map(Center(route.Nodes[s.At]));
                string text = Loc.T(s.Fast ? "nightrun.chase.tag_tip_fast" : "nightrun.chase.tag_tip_slow", s.Men.Count);
                float off = k * 12f + (s.At == RouteNet.HereRoom(route) ? 22f : 0f);
                Vector2 at = new Vector2(Even(c.x + off), Even(c.y + off));
                Ui.Disc(root, at.x, at.y, DotR + DotEdge, Outline);
                Ui.Disc(root, at.x, at.y, DotR, Ui.Bad);
                Ui.Box(root, at.x - 6f, at.y - 8f, 4f, 4f, Ui.Ring);
                if (!_chaseClickable.Contains(s.At))
                {
                    float r = DotR + DotEdge;
                    var area = new Rect(at.x - r, at.y - r, 2f * r, 2f * r);
                    Image hit = Ui.Box(root, area.x, area.y, area.width, area.height, new Color(0f, 0f, 0f, 0f), true);
                    string tip = ChaseTip(route, s.At);
                    hit.gameObject.AddComponent<RowHover>().OnHover = on => ShowTip(on, tip, area);
                }
                DevChasers.Add("#" + s.Id + " 站 " + s.At + " " + text + " 点 " + Mathf.Round(at.x) + "," + Mathf.Round(at.y));
            }
        }
    }
}
