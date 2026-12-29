using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{








    internal static partial class BattleView
    {

        private static string HaulIcon { get { return Art.Get("nr_icon_haul") != null ? "nr_icon_haul" : "nr_icon_move"; } }

        private static readonly Color HaulLine = new Color(0.95f, 0.85f, 0.30f, 0.85f);


        internal static readonly Dictionary<int, string> DevHaulDrawn = new Dictionary<int, string>();

        internal static string DevWaylayPreview = "";


        internal static string CrateName(string id)
        {
            switch (id)
            {
                case "loot_crate_evidence": return Loc.T("nightrun.battle.crate_evidence");
                case "loot_crate_medical": return Loc.T("nightrun.battle.crate_medical");
                case "loot_crate_engineering": return Loc.T("nightrun.battle.crate_engineering");
                case "loot_crate_security": return Loc.T("nightrun.battle.crate_security");
                case "loot_crate_service": return Loc.T("nightrun.battle.crate_service");
            }
            return null;
        }


        private static string HaulTipLines(Unit u)
        {
            int n = _b.CarrierTurnsLeft(u);
            return Loc.T("nightrun.battle.intent_haul_title") + "\n"
                + (n > 0 ? Loc.TN("nightrun.battle.tip_haul", n, n) : Loc.T("nightrun.battle.tip_haul_stuck")) + "\n";
        }

        private sealed class HaulMark
        {
            public Unit U;
            public List<Pos> Path;
            public int Turns;
        }


        private static List<HaulMark> HaulMarks(System.Text.StringBuilder sig)
        {
            var list = new List<HaulMark>();
            DevHaulDrawn.Clear();
            if (_b == null || !_b.HasBackDoor) return list;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || u.Intent.Kind != IntentKind.Haul || !IntentShown(u)) continue;
                List<Pos> path = _b.CarrierPath(u);
                var m = new HaulMark { U = u, Path = path, Turns = _b.CarrierTurnsLeft(u) };
                list.Add(m);
                sig.Append("|h").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append(':').Append(path == null ? -1 : path.Count).Append(':').Append(m.Turns);
            }
            return list;
        }


        private static void DrawHaulMarks(List<HaulMark> marks)
        {
            foreach (HaulMark m in marks)
            {
                string tag;
                if (m.Path != null && m.Path.Count > 0)
                {
                    Vector2 prev = Center(m.U.Pos);
                    foreach (Pos c in m.Path) { Vector2 next = Center(c); Dashed(prev, next, 3f, HaulLine); prev = next; }
                    CellFrame(_b.BackDoor, HaulLine, 2f);
                    tag = m.Turns > 0 ? Loc.TN("nightrun.battle.haul_tag", m.Turns, m.Turns) : "";
                }
                else tag = Loc.T("nightrun.battle.tip_haul_stuck");

                Vector2 at = Center(m.U.Pos) + new Vector2(0f, _cell * 0.62f);
                if (m.U.Pos.Y >= _b.Grid.H - 1) at = Center(m.U.Pos) - new Vector2(0f, _cell * 1.05f);
                if (tag != "") ShotTag(at, tag, Ui.Warn);
                DevHaulDrawn[m.U.Id] = (m.Path == null ? "走不通" : m.Path.Count + " 格到后门 " + _b.BackDoor) + "，牌子 '" + tag + "'";
            }
        }


        private static void DrawBackDoor(float px, float py)
        {
            if (!Sprite(_objectLayer, "nr_door", px, py, false)) Block(px, py, 0f, 0.45f, ColDoor);
            float h = Mathf.Round(_cell * 0.26f);
            float y = py + _cell - h - 2f;
            Ui.Box(_objectLayer, px + _cell * 0.14f, y, _cell * 0.72f, h, new Color(0.08f, 0.06f, 0.07f, 0.80f));
            Ui.Text(_objectLayer, px, y, _cell, h, Mathf.Round(_cell * 0.18f), TextAlignmentOptions.Center, Ui.Warn, Loc.T("nightrun.battle.back_door")).enableWordWrapping = false;
        }





        private static void TakenLines(WalkPreview w, List<KeyValuePair<string, Color>> lines)
        {
            DevWaylayPreview = "";
            if (w.TakenRows.Count == 0) return;
            var parts = new List<System.Func<string>>();
            var cells = new HashSet<Pos>();
            var sb = new System.Text.StringBuilder();
            var pools = new Dictionary<string, int>();
            foreach (TakenRow r in w.TakenRows)
            {
                PoolsState.Pool? pool = r.Pool ? PoolsState.On(_b, r.At) ?? PoolsState.Thing(_b, r.At) : null;
                if (pool != null)
                {
                    string name = GroundName(pool.Value);
                    int hp;
                    pools.TryGetValue(name, out hp);
                    pools[name] = hp + r.ToHp;
                    continue;
                }
                string who = r.ById >= 0 ? Name(r.ById) : Loc.T("nightrun.battle.mp_taken_trap");
                TakenRow row = r;

                parts.Add(() => row.ToHp > 0 ? Shown.T("nightrun.battle.mp_taken_hit", who, Shown.A(ShownItem.Hit, row.Pct, tag: "taken", on: row.ById), Shown.A(ShownItem.Damage, row.ToHp, tag: "taken"))
                                             : Shown.T("nightrun.battle.name_pct", who, Shown.A(ShownItem.Hit, row.Pct, tag: "taken", on: row.ById)));
                cells.Add(r.At);
                sb.Append(r.At).Append('#').Append(r.ById).Append(' ');
            }
            foreach (KeyValuePair<string, int> p in pools)
                lines.Add(new KeyValuePair<string, Color>(p.Value > 0 ? Loc.T("nightrun.battle.mp_pool", p.Key, p.Value) : Loc.T("nightrun.battle.mp_pool_bare", p.Key), Ui.Bad));
            if (parts.Count == 0) return;
            string line = Loc.T("nightrun.battle.mp_taken", Join(parts));
            lines.Add(new KeyValuePair<string, Color>(line, Ui.Bad));
            float inset = Mathf.Round(_cell * 0.10f);
            foreach (Pos c in cells)
            {
                float x0 = _ox + c.X * _cell, y0 = _oy + c.Y * _cell;
                Ui.Frame(_aimLayer, x0 + inset, y0 + inset, _cell - 2f * inset, _cell - 2f * inset, 3f, PursueHit);
                Ui.Text(_aimLayer, x0 + inset + 4f, y0 + inset + 1f, _cell - 2f * inset - 6f, _cell * 0.3f, Mathf.Round(_cell * 0.18f),
                    TextAlignmentOptions.TopLeft, PursueHit, Loc.T("nightrun.battle.waylay_cell")).enableWordWrapping = false;
            }
            DevWaylayPreview = sb.ToString().Trim() + " | " + line;
        }





        private static void ChargeWaylayRow(Pos cell, int targetId, List<string> rows)
        {
            DevChargeWaylay = "";
            if (_b == null || _b.IsOver) return;
            string line = WaylayMarks(_b.WaylayPreviewTo(cell, _b.ChargeCellsOf(_b.Player), targetId), out int n);
            if (line != null) rows.Add("<color=#" + ColorUtility.ToHtmlStringRGB(Ui.Bad) + ">" + line + "</color>");
            DevChargeWaylay = DevWaylayPreview;
            DevWaylayPreview = "";
        }


        internal static string DevChargeWaylay = "";


        private static string WaylayMarks(List<WaylayHit> hits, out int n)
        {
            n = hits.Count;
            DevWaylayPreview = "";
            if (hits.Count == 0) return null;
            var who = new List<string>();
            var cells = new HashSet<Pos>();
            foreach (WaylayHit h in hits) { string nm = Name(h.UnitId); if (!who.Contains(nm)) who.Add(nm); cells.Add(h.Cell); }
            string line = Loc.TN("nightrun.battle.mp_waylay", hits.Count, Shown.Put(ShownItem.Count, hits.Count, tag: "waylay"), Join(who));
            float inset = Mathf.Round(_cell * 0.10f);
            foreach (Pos c in cells)
            {
                float x0 = _ox + c.X * _cell, y0 = _oy + c.Y * _cell;
                Ui.Frame(_aimLayer, x0 + inset, y0 + inset, _cell - 2f * inset, _cell - 2f * inset, 3f, PursueHit);
                Ui.Text(_aimLayer, x0 + inset + 4f, y0 + inset + 1f, _cell - 2f * inset - 6f, _cell * 0.3f, Mathf.Round(_cell * 0.18f),
                    TextAlignmentOptions.TopLeft, PursueHit, Loc.T("nightrun.battle.waylay_cell")).enableWordWrapping = false;
            }
            var sb = new System.Text.StringBuilder();
            foreach (WaylayHit h in hits) sb.Append(h.Cell).Append('#').Append(h.UnitId).Append(' ');
            DevWaylayPreview = sb.ToString().Trim() + " | " + line;
            return line;
        }




        private static bool DroppedCrateAt(Pos c, out DroppedCrate crate)
        {
            crate = default(DroppedCrate);
            if (_b == null) return false;
            foreach (DroppedCrate d in _b.DroppedCrates)
            {
                if (d.Cell != c) continue;
                crate = d;
                return true;
            }
            return false;
        }





        private static void DrawDroppedCrate(Pos c, float px, float py)
        {
            DroppedCrate d;
            if (!DroppedCrateAt(c, out d)) return;
            if (CrateName(d.Id) == null) { DrawLying(FlyIcon(d.Id), px, py); return; }
            const string key = "nr_crate";
            if (Art.Get(key) != null) ShadowFor(key, px, py);
            if (!Sprite(_objectLayer, key, px, py, false)) Block(px, py, 0.12f, 0.30f, ColCrateTop);
            DevCratesDrawn.Add(c);
        }


        internal static readonly HashSet<Pos> DevCratesDrawn = new HashSet<Pos>();


        private static string DroppedCrateTip(Pos c)
        {
            DroppedCrate d;
            if (!DroppedCrateAt(c, out d)) return null;
            return Loc.T("nightrun.battle.tip_dropped_crate", CrateName(d.Id) ?? ModItems.NameOf(d.Id) ?? GameBridge.VanillaItemName(d.Id) ?? Loc.T("nightrun.battle.crate_any"));
        }
    }
}
