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




#if !NR_RELEASE
        internal static string DevShotLinkClick() { return ShotReports.DevClickLast(); }
        internal static string DevShotReportText() { return ShotReports.DevText(); }
#endif

        private static class ShotReports
        {
            private const float W = 430f, Pad = 14f, RowH = 25f, Size = 15f;
            private const int MaxLinks = 400, MaxShots = 10;
            private static readonly List<ShotReport> _links = new List<ShotReport>();

            private static readonly List<List<string>> _hitRows = new List<List<string>>();
            private static readonly Dictionary<ShotVolley, string> _aimNote = new Dictionary<ShotVolley, string>();
            private static ShotVolley _lastAlly;
            private static int _base;
            private static RectTransform _side, _panel;
            private static TextMeshProUGUI _text;
            private static int _open = -1;

            public static void Attach(RectTransform side, TextMeshProUGUI log)
            {
                _side = side; _text = log; _panel = null; _open = -1;
                log.raycastTarget = true;
                log.gameObject.AddComponent<LogLinks>();
            }

            public static void Reset()
            {
                _links.Clear(); _hitRows.Clear(); _aimNote.Clear();
                _lastAlly = null; _base = 0;
                Close();
            }


            public static string LinkFor(BattleEvent e)
            {
                ShotReport r = e.Report;
                if (e.Type == EventType.AimKept)
                {
                    if (_lastAlly != null && _lastAlly.ShooterId == e.UnitId)
                        _aimNote[_lastAlly] = Loc.T(e.Amount > 0 ? "nightrun.report.aim_kept_kill" : "nightrun.report.aim_kept_alive");
                    return "";
                }
                if (r == null) return "";
                if (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss || e.Type == EventType.ZapHit || e.Type == EventType.ZapMiss) _lastAlly = r.Volley;
                if (_links.Count >= MaxLinks) { _links.RemoveAt(0); _hitRows.RemoveAt(0); _base++; }
                _links.Add(r);
                _hitRows.Add(HitRows(r));
                return " <link=\"nrshot:" + (_base + _links.Count - 1) + "\"><color=#8ABFBB><u>" + Loc.T("nightrun.report.link") + "</u></color></link>";
            }


            public static string Plain(string line)
            {
                int i = line == null ? -1 : line.IndexOf(" <link=\"nrshot:", StringComparison.Ordinal);
                if (i < 0) return line;
                int j = line.IndexOf("</link>", i, StringComparison.Ordinal);
                return j < 0 ? line : line.Remove(i, j + 7 - i);
            }

            public static void Click(string id)
            {
                int n;
                if (id == null || !id.StartsWith("nrshot:") || !int.TryParse(id.Substring(7), out n)) return;
                if (n == _open) { Close(); return; }
                Show(n);
            }

            public static void Close()
            {
                if (_panel != null) UnityEngine.Object.Destroy(_panel.gameObject);
                _panel = null; _open = -1;
            }

            private static List<string> HitRows(ShotReport r)
            {
                var rows = new List<string>();
                if (r.Zap != null) return ZapRows(r.Zap);
                if (!r.HasCalc || r.Gone) return rows;
                ShotPreview v = r.Calc;
                Unit shooter = _b.Find(r.Volley.ShooterId);
                if (shooter != null && shooter.IsAlly)
                {
                    var cells = new List<string>();
                    CalcRows(cells, ShotCalc(v, false));
                    rows.AddRange(cells);
                    if (r.Switch > 0) rows.Add(TableRow(Loc.T("nightrun.report.switch", r.Switch)));
#if !NR_RELEASE
                    if (r.Volley.Kind != VolleyKind.Pellets) DevRowsMatch("射击报告（你）", rows, r.P);
#endif
                    return rows;
                }
                var t = new RowTake(v.Rows);
                int wound = t.Take("wound");
                t.Take("kick"); t.Take("mag");
                rows.Add(Loc.T("nightrun.battle.et_gun_base") + Cell + v.Base);
                Add(rows, Loc.T("nightrun.battle.et_range", v.Distance), -wound - v.RangePenalty);
                bool you = IsYou(r.TargetId);
                Add(rows, Loc.T(v.CornerCover ? "nightrun.battle.et_corner" : you ? "nightrun.battle.et_your_cover" : "nightrun.report.their_cover"), -v.CoverPenalty);
                Add(rows, Loc.T("nightrun.battle.et_card"), t.Take("card"));
                Add(rows, Loc.T("nightrun.battle.et_fierce"), t.Take("fierce"));
                Add(rows, Loc.T("nightrun.battle.et_recoil"), -v.RecoilNow);
                Add(rows, Loc.T("nightrun.battle.et_their_pain"), t.Take("pain"));
                Add(rows, Loc.T("nightrun.battle.et_their_head"), wound);
                Add(rows, Loc.T("nightrun.battle.et_their_dazzle"), t.Take("dazzle"));
                Add(rows, Loc.T("nightrun.battle.et_your_luck"), t.Take("luck.them"));
                if (you) Add(rows, Loc.T("nightrun.battle.et_your_armor"), t.Take(StatLines.TheirArmorRow));
                foreach (KeyValuePair<string, int> x in t.Rest()) Add(rows, ModText.Row(x.Key), x.Value);
                Add(rows, FoeLimitName(v), Battle.FoeShotLimit(v));
#if !NR_RELEASE
                DevRowsMatch("射击报告（敌人）", rows, r.P);
#endif
                return rows;
            }


            private static List<string> ZapRows(ZapOdds z)
            {
                var rows = new List<string>();
                rows.Add(Loc.T("nightrun.report.zap_base") + Cell + z.Base);
                Add(rows, Loc.T("nightrun.report.their_cover"), -z.Cover);
                var t = new RowTake(z.Rows);
                Add(rows, Loc.T("nightrun.report.zap_pain"), t.Take("pain"));
                Add(rows, Loc.T("nightrun.report.zap_caffeine"), t.Take("caffeine"));
                Add(rows, Loc.T("nightrun.report.zap_ash"), t.Take("ash"));
                Add(rows, Loc.T("nightrun.report.zap_needs"), t.Take("needs"));
                Add(rows, Loc.T("nightrun.report.zap_daze"), t.Take("daze"));
                Add(rows, Loc.T("nightrun.report.zap_dazzle"), t.Take("dazzle"));
                Add(rows, Loc.T("nightrun.battle.et_your_luck"), t.Take("luck"));
                Add(rows, Loc.T("nightrun.report.zap_smoke"), t.Take("smoke"));
                foreach (KeyValuePair<string, int> x in t.Rest()) Add(rows, ModText.Row(x.Key), x.Value);
                return rows;
            }

            private static void Add(List<string> rows, string name, int v)
            {
                if (v != 0) rows.Add(name + Cell + (v > 0 ? "+" : "-") + Math.Abs(v));
            }

            private static List<string> DamageRows(ShotReport r)
            {
                var rows = new List<string>();
                if (!r.Hurt) return rows;
                rows.Add((r.Volley.Kind == VolleyKind.Pellets ? Loc.TN("nightrun.report.pellet_base", r.PelletHits, r.PelletHits) : Loc.T("nightrun.report.base")) + Cell + r.Base);
                if (r.Layers > 0) rows.Add(Loc.T("nightrun.report.aim") + Cell + "×" + _b.AimDamageTextOf(null, r.Layers));
                if (r.Overflow > 0) rows.Add(Loc.T("nightrun.report.overflow") + Cell + "+" + _b.OverflowBonusPct(r.Volley.Gun, r.Overflow) + "%");
                if (r.OverPenCut > 0) rows.Add(Loc.T("nightrun.report.overpen") + Cell + "-" + r.OverPenCut + "%");
                if (r.AmmoPct != 100) rows.Add(AmmoKeys.Name(r.Volley.Rounds) + Cell + "×" + r.AmmoPct + "%");
                if (r.Mul > 1) rows.Add(Loc.T("nightrun.report.sneak") + Cell + "×" + r.Mul);
                if (r.PartPct != 100) rows.Add(Loc.T("nightrun.report.part", Loc.T(BodyParts.Of(r.On).NameKey)) + Cell + "×" + r.PartPct + "%");
                if (r.HardPct != 100) rows.Add((OursShot(r) ? ModeName(FireModeDef.Of(r.Volley.Mode)) : Loc.T("nightrun.report.hard")) + Cell + "×" + r.HardPct + "%");
                if (r.CritPct != 100) rows.Add(Loc.T("nightrun.report.crit", GunPanel.Pct1(r.CritPermille)) + Cell + "×" + r.CritPct + "%");
                else if (r.CritPermille > 0) rows.Add(Loc.T("nightrun.report.crit", GunPanel.Pct1(r.CritPermille)) + Cell + Loc.T("nightrun.report.crit_no"));

                if (r.Rows != null)
                    foreach (KeyValuePair<string, int> x in new RowTake(r.Rows.FindAll(l => l.Row != null && l.Row[0] == '@')).Rest()) Add(rows, ModText.Row(x.Key), x.Value);
                rows.Add(Loc.T("nightrun.report.raw") + Cell + r.Raw);
                if (r.Blocked > 0) rows.Add(Loc.T("nightrun.report.armor") + Cell + "-" + r.Blocked);
                if (r.TempSoak > 0) rows.Add(Loc.T("nightrun.report.temp") + Cell + "-" + r.TempSoak);
                rows.Add(Loc.T("nightrun.report.hp") + Cell + Loc.T("nightrun.report.hp_change", r.HpBefore, Math.Max(0, r.HpAfter), Math.Max(0, r.HpBefore - r.HpAfter)));
                if (r.Down) rows.Add(Loc.T("nightrun.report.down"));
                return rows;
            }


            private static bool OursShot(ShotReport r) { Unit u = _b.Find(r.Volley.ShooterId); return u != null && u.IsAlly; }

            private static string ResultOf(ShotReport r)
            {
                if (r.Volley.Kind == VolleyKind.Pellets)
                {
                    if (r.PelletHits <= 0) return Loc.T("nightrun.report.zap_miss");
                    int lost = Math.Max(0, r.HpBefore - r.HpAfter);
                    return r.ShieldId >= 0 ? Loc.T("nightrun.report.shielded", Name(r.ShieldId), lost) : Loc.TN("nightrun.report.pellet_hit", r.PelletHits, r.PelletHits, lost);
                }
                if (r.NoOne) return Loc.T("nightrun.report.no_one");
                if (r.Zap != null && r.Outcome != ShotOutcome.Hit) return Loc.T("nightrun.report.zap_miss");
                if (r.Gone && r.VictimId < 0) return Loc.T("nightrun.report.gone");
                if (r.ShieldId >= 0) return Loc.T("nightrun.report.shielded", Name(r.ShieldId), r.HpBefore - r.HpAfter);
                switch (r.Outcome)
                {
                    case ShotOutcome.Hit:
                        return r.On != BodyPart.None ? Loc.T("nightrun.report.hit_part", Loc.T(BodyParts.Of(r.On).NameKey), Math.Max(0, r.HpBefore - r.HpAfter)) : Loc.T("nightrun.report.hit", Math.Max(0, r.HpBefore - r.HpAfter));
                    case ShotOutcome.Blocked: return r.VictimId >= 0 ? Loc.T("nightrun.report.blocked", Name(r.VictimId)) : Loc.T("nightrun.report.pass");
                    case ShotOutcome.BlockedCover: return r.BlockerId >= 0 ? Loc.T("nightrun.report.blocked_cover", Name(r.BlockerId)) : Loc.T("nightrun.report.cover");
                }
                string s = Loc.T(r.Outcome == ShotOutcome.Cover ? "nightrun.report.cover" : r.Outcome == ShotOutcome.Dodge ? "nightrun.report.dodge" : "nightrun.report.pass");
                return r.VictimId >= 0 ? Loc.T("nightrun.report.stray", s, Name(r.VictimId)) : s;
            }

            private static void Show(int n)
            {
                int k = n - _base;
                if (k < 0 || k >= _links.Count || _side == null) return;
                Close();
                _open = n;
                ShotReport cur = _links[k];
                ShotVolley vol = cur.Volley;
                RectTransform p = Ui.Rect(_side, "shot_report", -W - 10f, 0f, W, 100f);
                _panel = p;
                Image bg = Ui.Box(p, 0f, 0f, W, 100f, Ui.Panel, true);
                Ui.Box(p, 4f, 4f, W - 8f, 34f, Ui.TitleBar);
                Label(p, Pad, 8f, W - 60f, Loc.T("nightrun.report.title"), 16f, Ui.TitleInk);
                Ui.Button(p, W - 38f, 6f, 30f, 30f, "×", 18f, Close);
                float y = 48f;
                int aimedId = vol.TargetId < 0 && vol.Shots.Count > 0 ? vol.Shots[0].TargetId : vol.TargetId;
                Label(p, Pad, y, W - 2f * Pad, Loc.T("nightrun.report.who", Name(vol.ShooterId), Name(aimedId)), 17f, Ui.Ink);
                y += RowH + 2f;
                string gun = vol.Gun != null ? GunName(vol.Gun) : "";
                string sub = vol.Kind == VolleyKind.Zap ? Loc.T("nightrun.report.sub_zap", vol.Round, gun)
                    : Loc.T("nightrun.report.sub", vol.Round, gun, KindName(vol), AmmoKeys.Name(vol.Rounds));
                bool pellets = vol.Kind == VolleyKind.Pellets && vol.Pellets != null;
                y += Label(p, Pad, y, W - 2f * Pad, sub, 14f, Ui.Dim) + 8f;

                int at = Math.Max(0, vol.Shots.IndexOf(cur));
                int from = Math.Max(0, Math.Min(at - MaxShots / 2, vol.Shots.Count - MaxShots));
                for (int i = from; i < vol.Shots.Count && i < from + MaxShots; i++)
                {
                    ShotReport r = vol.Shots[i];
                    int link = _links.IndexOf(r);
                    bool open = r == cur;
                    float top = y;
                    Image row = Ui.Box(p, 6f, y, W - 12f, 30f, open ? Ui.PanelLight : Ui.PanelDark, true);

                    string onto = !pellets && !r.NoOne && r.TargetId != vol.TargetId ? "→ " + Name(r.TargetId) + "  " : "";
                    string head = pellets ? Name(r.TargetId) : Loc.T("nightrun.report.shot", r.Index + 1);
                    float h = Label(p, Pad, y + 4f, W - 2f * Pad, (open ? "▼ " : "＋ ") + head + "  " + onto + ResultOf(r), Size, open ? Ui.Ink : Ui.Dim);
                    h = Math.Max(30f, h + 8f);
                    row.rectTransform.sizeDelta = new Vector2(W - 12f, h);
                    y += h;
                    if (link >= 0 && !open)
                    {
                        int go = _base + link;
                        var hit = Ui.Rect(p, "go", 6f, top, W - 12f, h);
                        Image img = hit.gameObject.AddComponent<Image>();
                        img.color = new Color(0f, 0f, 0f, 0f);
                        img.raycastTarget = true;
                        UiButton b = hit.gameObject.AddComponent<UiButton>();
                        b.OnClick = () => Show(go);
                    }
                    if (!open)
                    {
                        if (!r.Gone && !r.NoOne && !pellets)
                        {
                            Bar(p, y + 1f, 4f, r, false); y += 9f;
                            if (r.DodgeRoll >= 0) { DodgeBar(p, y, 4f, r, false); y += 8f; }
                        }
                        else y += 3f;
                        continue;
                    }
                    y += 6f;
                    List<string> hits = link >= 0 ? _hitRows[link] : new List<string>();
                    if (pellets) y = Pellets(p, y, r);
                    else if (!r.Gone && !r.NoOne)
                    {

                        y = Head(p, y, Loc.T("nightrun.report.sec_hit"));
                        foreach (string s in hits) y = Row(p, y, s);
                        y = Row(p, y, Loc.T("nightrun.report.first") + Cell + r.P + "%", true);
                        y += 4f;
                        Bar(p, y, 16f, r, true);
                        y += 16f + 30f;
                        if (r.DodgeRoll >= 0)
                        {
                            y = Head(p, y, Loc.T("nightrun.battle.sec_dodge"));
                            y = Row(p, y, Loc.T("nightrun.report.dodge_sum") + Cell + r.DodgePct + "%", true);
                            y += 4f;
                            DodgeBar(p, y, 16f, r, true);
                            y += 16f + 30f;
                        }
                        string final = r.DodgePct > 0
                            ? r.P + "% × " + (100 - r.DodgePct) + "% = " + HitOdds.Both(r.P, r.DodgePct) + "%" : r.P + "%";
                        y = Row(p, y, Loc.T("nightrun.report.final") + Cell + final, true) + 6f;
                    }
                    List<string> dmg = DamageRows(r);
                    if (dmg.Count > 0)
                    {
                        y = Head(p, y, Loc.T("nightrun.report.sec_damage"));
                        foreach (string s in dmg) y = Row(p, y, s);
                    }
                    y += 8f;
                }
                string note;
                if (_aimNote.TryGetValue(vol, out note))
                {
                    y = Head(p, y + 2f, Loc.T("nightrun.report.sec_aim"));
                    y += Label(p, Pad, y, W - 2f * Pad, note, Size, Ui.Ink);
                }
                y += 12f;
                p.sizeDelta = new Vector2(W, y);
                bg.rectTransform.sizeDelta = new Vector2(W, y);

                float lift = Math.Max(0f, y - InfoH);
                p.anchoredPosition = new Vector2(-W - 10f, lift);
                Ui.Frame(p, 0f, 0f, W, y, 2f, Ui.Cyan);
                p.SetAsLastSibling();
            }

            private static readonly Color PelletOther = new Color(0.33f, 0.52f, 0.74f);





            private static float Pellets(Transform p, float y, ShotReport r)
            {
                PelletShot s = r.Volley.Pellets;
                int n = s.EndX.Length;
                y = Head(p, y, Loc.TN("nightrun.report.sec_pellets", n, n));
                double x0 = s.OX, x1 = s.OX, y0 = s.OY, y1 = s.OY;
                Action<double, double> take = (cx, cy) => { x0 = Math.Min(x0, cx); x1 = Math.Max(x1, cx); y0 = Math.Min(y0, cy); y1 = Math.Max(y1, cy); };
                take(s.Shooter.X, s.Shooter.Y);
                foreach (Pos q in s.PeopleAt) take(q.X, q.Y);
                for (int i = 0; i < n; i++) take(s.EndX[i], s.EndY[i]);
                int left = Math.Max(0, (int)Math.Round(x0)), right = Math.Min(_b.Grid.W - 1, (int)Math.Round(x1));
                int top = Math.Max(0, (int)Math.Round(y0)), bottom = Math.Min(_b.Grid.H - 1, (int)Math.Round(y1));
                int cols = right - left + 1, rowsN = bottom - top + 1;
                float w = W - 2f * Pad, cs = Math.Min(40f, Math.Min((w - 8f) / cols, 232f / rowsN));
                float h = rowsN * cs + 8f, gx = Pad + (w - cols * cs) / 2f, gy = y + 4f;
                Ui.Box(p, Pad, y, w, h, Ui.PanelDark);
                Ui.Frame(p, Pad, y, w, h, 1f, Ui.CyanDim);
                for (int cy = top; cy <= bottom; cy++)
                    for (int cx = left; cx <= right; cx++)
                    {
                        Terrain t = _b.Grid.Get(new Pos(cx, cy));
                        Color c = t == Terrain.Floor ? new Color(1f, 1f, 1f, 0.05f) : t == Terrain.HalfCover ? new Color(0.48f, 0.38f, 0.27f) : t == Terrain.FullCover ? new Color(0.40f, 0.36f, 0.45f) : new Color(0f, 0f, 0f, 0f);
                        Ui.Box(p, gx + (cx - left) * cs + 1f, gy + (cy - top) * cs + 1f, cs - 2f, cs - 2f, c);
                    }
                int mine = 0, stuck = 0, none = 0;
                var others = new Dictionary<int, int>();
                float ox = gx + ((float)s.OX - left + 0.5f) * cs, oy = gy + ((float)s.OY - top + 0.5f) * cs;
                for (int i = 0; i < n; i++)
                {
                    Color c;
                    int v = s.Victim[i];
                    if (v == r.TargetId) { c = Ui.Good; mine++; }
                    else if (v >= 0) { c = PelletOther; int m; others.TryGetValue(v, out m); others[v] = m + 1; }
                    else if (s.Stuck[i]) { c = Ui.Accent; stuck++; }
                    else { c = Ui.Off; none++; }
                    float ex = gx + ((float)s.EndX[i] - left + 0.5f) * cs, ey = gy + ((float)s.EndY[i] - top + 0.5f) * cs;
                    ex = Math.Max(Pad + 3f, Math.Min(Pad + w - 3f, ex));
                    ey = Math.Max(y + 3f, Math.Min(y + h - 3f, ey));
                    Stroke(p, ox, oy, ex, ey, c);
                    Ui.Box(p, ex - 3f, ey - 3f, 6f, 6f, c);
                }
                float d = Math.Max(14f, cs * 0.6f);
                Person(p, gx, gy, cs, d, left, top, s.Shooter, s.ShooterId);
                for (int i = 0; i < s.PeopleIds.Length; i++) Person(p, gx, gy, cs, d, left, top, s.PeopleAt[i], s.PeopleIds[i]);
                y += h + 6f;
                var parts = new List<string>();
                if (mine > 0) parts.Add("<color=#5CB870>■ " + Loc.T("nightrun.report.pellet_on", Name(r.TargetId), mine) + "</color>");
                foreach (KeyValuePair<int, int> kv in others) parts.Add("<color=#6E9BD0>■ " + Loc.T("nightrun.report.pellet_on", Name(kv.Key), kv.Value) + "</color>");
                if (stuck > 0) parts.Add("<color=#DB854D>■ " + Loc.T("nightrun.report.z_cover", stuck) + "</color>");
                if (none > 0) parts.Add("<color=#9A938C>■ " + Loc.T("nightrun.report.pellet_none", none) + "</color>");
                y += Label(p, Pad, y, w, string.Join("   ", parts.ToArray()), 13f, Ui.Dim);
                return y + 10f;
            }

            private static void Stroke(Transform p, float ax, float ay, float bx, float by, Color c)
            {
                float dx = bx - ax, dy = by - ay, len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 1f) return;

                Image img = Ui.Box(p, ax, ay - 1f, len, 2f, c);
                RectTransform rt = img.rectTransform;
                Vector2 size = rt.sizeDelta, at = rt.anchoredPosition;
                Vector2 pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = at + Vector2.Scale(pivot - rt.pivot, size);
                rt.pivot = pivot;
                rt.localRotation = Quaternion.Euler(0f, 0f, -(float)(Math.Atan2(dy, dx) * 180.0 / Math.PI));
            }

            private static void Person(Transform p, float gx, float gy, float cs, float d, int left, int top, Pos at, int id)
            {
                float x = gx + (at.X - left + 0.5f) * cs - d / 2f, y = gy + (at.Y - top + 0.5f) * cs - d / 2f;
                Unit u = _b.Find(id);
                bool ally = u != null && u.IsAlly;
                Ui.Box(p, x, y, d, d, ally ? new Color(0.85f, 0.75f, 0.42f) : new Color(0.82f, 0.38f, 0.31f));
                string name = Name(id);
                if (string.IsNullOrEmpty(name)) return;
                char last = name[name.Length - 1];
                string mark = IsYou(id) || !char.IsDigit(last) ? name.Substring(0, 1) : last.ToString();
                TextMeshProUGUI t = Ui.Text(p, x, y, d, d, Math.Min(15f, d * 0.6f), TextAlignmentOptions.Center, Ui.PanelDark, mark);
                t.enableWordWrapping = false;
            }

            private static string KindName(ShotVolley vol)
            {
                switch (vol.Kind)
                {
                    case VolleyKind.Pellets: int n = vol.Pellets != null ? vol.Pellets.EndX.Length : 0; return Loc.TN("nightrun.report.sec_pellets", n, n);
                    case VolleyKind.Runaway: return Loc.T("nightrun.report.kind_runaway");
                    case VolleyKind.Spray: return Loc.T("nightrun.report.kind_spray");
                    case VolleyKind.Slug: return Loc.T("nightrun.report.kind_slug");
                }
                return ModeName(FireModeDef.Of(vol.Mode));
            }

            private static float Label(Transform p, float x, float y, float w, string s, float size, Color c)
            {
                TextMeshProUGUI t = Ui.Text(p, x, y, w, RowH, size, TextAlignmentOptions.TopLeft, c, s);
                float h = t.GetPreferredValues(s, w, 0f).y;
                t.rectTransform.sizeDelta = new Vector2(w, h);
                return h;
            }

            private static float Head(Transform p, float y, string s)
            {
                Label(p, Pad, y, W - 2f * Pad, s, 14f, Ui.Cyan);
                Ui.Box(p, Pad, y + 21f, W - 2f * Pad, 1f, Ui.CyanDim);
                return y + 27f;
            }

            private static float Row(Transform p, float y, string s, bool strong = false)
            {
                int i = s.IndexOf(Cell);
                string name = i < 0 ? s : s.Substring(0, i);
                string val = i < 0 ? "" : s.Substring(i + 1);
                float h = Label(p, Pad, y, W - 2f * Pad - (i < 0 ? 0f : val.Length > 14 ? 200f : 118f), name, Size, strong ? Ui.Ink : Ui.Dim);
                if (i >= 0)
                {
                    TextMeshProUGUI t = Ui.Text(p, Pad, y, W - 2f * Pad, RowH, Size, TextAlignmentOptions.TopRight, Ui.Ink, s.Substring(i + 1));
                    t.enableWordWrapping = false;
                }
                return y + Math.Max(RowH - 3f, h + 3f);
            }


            private static void Bar(Transform p, float y, float h, ShotReport r, bool big)
            {
                float x0 = Pad, w = W - 2f * Pad;
                int a = Clamp100(r.P), b = Clamp100(r.P + r.Cover);
                Seg(p, x0, y, w, h, 0, a, Ui.Good);
                Seg(p, x0, y, w, h, a, b, Ui.Accent);
                Seg(p, x0, y, w, h, b, 100, Ui.Off);
                Needle(p, y, h, r.Roll, big);
                if (!big) return;
                var parts = new List<string>();
                if (a > 0) parts.Add("<color=#5CB870>" + Loc.T("nightrun.report.z_first", a) + "</color>");
                if (b > a) parts.Add("<color=#DB854D>" + Loc.T("nightrun.report.z_cover", b - a) + "</color>");
                if (b < 100) parts.Add("<color=#9A938C>" + Loc.T(r.Zap != null ? "nightrun.report.z_miss" : "nightrun.report.z_pass", 100 - b) + "</color>");
                Caption(p, y, h, parts, r.Roll);
            }


            private static void DodgeBar(Transform p, float y, float h, ShotReport r, bool big)
            {
                float x0 = Pad, w = W - 2f * Pad;
                int g = Clamp100(r.DodgePct);
                Seg(p, x0, y, w, h, 0, g, new Color(0.33f, 0.52f, 0.74f));
                Seg(p, x0, y, w, h, g, 100, Ui.Good);
                Needle(p, y, h, r.DodgeRoll, big);
                if (!big) return;
                var parts = new List<string>();
                if (g > 0) parts.Add("<color=#6E9BD0>" + Loc.T("nightrun.report.z_dodge", g) + "</color>");
                if (g < 100) parts.Add("<color=#5CB870>" + Loc.T("nightrun.report.z_hit", 100 - g) + "</color>");
                Caption(p, y, h, parts, r.DodgeRoll);
            }

            private static void Needle(Transform p, float y, float h, int roll, bool big)
            {
                float nx = Pad + (W - 2f * Pad) * (Clamp100(roll) + 0.5f) / 100f;
                Ui.Box(p, nx - 1.5f, y - (big ? 3f : 1f), 3f, h + (big ? 6f : 2f), Color.white);
            }

            private static void Caption(Transform p, float y, float h, List<string> parts, int roll)
            {
                float x0 = Pad, w = W - 2f * Pad;
                Label(p, x0, y + h + 4f, w - 80f, string.Join("  ", parts.ToArray()), 13f, Ui.Dim);
                TextMeshProUGUI t = Ui.Text(p, x0, y + h + 4f, w, RowH, 13f, TextAlignmentOptions.TopRight, Ui.Ink, Loc.T("nightrun.report.rolled", roll));
                t.enableWordWrapping = false;
            }

            private static int Clamp100(int v) { return Math.Max(0, Math.Min(100, v)); }

            private static void Seg(Transform p, float x0, float y, float w, float h, int from, int to, Color color)
            {
                if (to <= from) return;
                Ui.Box(p, x0 + w * from / 100f, y, w * (to - from) / 100f, h, color);
            }

#if !NR_RELEASE

            public static string DevClickLast()
            {
                if (_text == null || EventSystem.current == null) return "没有记录框";
                _text.ForceMeshUpdate();
                TMP_TextInfo info = _text.textInfo;
                if (info.linkCount == 0) return "记录里没有详情";
                TMP_CharacterInfo ch = info.characterInfo[info.linkInfo[info.linkCount - 1].linkTextfirstCharacterIndex];
                Canvas c = _text.canvas;
                Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
                Vector2 pos = RectTransformUtility.WorldToScreenPoint(cam, _text.transform.TransformPoint((ch.bottomLeft + ch.topRight) / 2f));
                var ped = new PointerEventData(EventSystem.current) { position = pos, button = PointerEventData.InputButton.Left };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(ped, hits);
                if (hits.Count == 0) return "详情那里什么都没打到";
                GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                if (handler == null) return "详情那里最上面的 " + hits[0].gameObject.name + " 不接点击";
                ped.pointerCurrentRaycast = ped.pointerPressRaycast = hits[0];
                _devPointer = true;
                try { ExecuteEvents.Execute(handler, ped, ExecuteEvents.pointerClickHandler); }
                finally { _devPointer = false; }
                return "点了 " + handler.name;
            }


            public static string DevText()
            {
                if (_panel == null) return null;
                var sb = new System.Text.StringBuilder();
                foreach (TextMeshProUGUI t in _panel.GetComponentsInChildren<TextMeshProUGUI>()) sb.Append(t.text).Append(" | ");
                return sb.ToString();
            }
#endif

            private sealed class LogLinks : MonoBehaviour, IPointerClickHandler
            {
                public void OnPointerClick(PointerEventData e)
                {
                    if (_text == null || BlockClick("记录")) return;
                    int i = TMP_TextUtilities.FindIntersectingLink(_text, e.position, e.pressEventCamera);
                    if (i < 0) return;
                    string id = _text.textInfo.linkInfo[i].GetLinkID();
                    ProbeLog.Try("记录·详情", () => Click(id));
                }
            }
        }
    }
}
