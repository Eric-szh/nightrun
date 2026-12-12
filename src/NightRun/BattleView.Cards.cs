using System.Collections.Generic;
using System.Text;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{











    internal static partial class BattleView
    {



        private static readonly Color TintCardReach = new Color(0.80f, 0.20f, 0.18f, 0.36f);
        private static readonly Color TintCardRing = TintCardReach;
        private static readonly Color CardMoveEdge = new Color(1f, 0.30f, 0.26f, 0.95f);
        private static readonly Color TintWindUp = new Color(0.46f, 0.06f, 0.08f, 0.46f);
        private static readonly Color WindUpStripe = new Color(0.86f, 0.18f, 0.16f, 0.80f);
        private static readonly Color ConeEdge = new Color(0.95f, 0.85f, 0.30f, 0.85f);


        internal static readonly Dictionary<int, string> DevCardDrawn = new Dictionary<int, string>();
        internal static int DevTintReach, DevTintRing, DevTintWindUp, DevTintThreat;


        internal static string CardName(CardKind k) { return Loc.T(CardKeyPrefix + CardTables.IdOf(k)); }
        private const string CardKeyPrefix = "nightrun.card.";


        private static bool CardChase(Unit u)
        {
            IntentKind k = u.Intent.Kind;
            return u.Intent.Card != CardKind.None && (k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Snatch);
        }


        private static bool IntentFocused(Unit u)
        {
            if (u.Id == _pendTargetId) return true;
            if (IntroLineOn(u)) return true;
            return _hoverX >= 0 && u.Pos.X == _hoverX && u.Pos.Y == _hoverY;
        }


        private static bool GunMoves(Unit u, out Pos stand)
        {
            stand = u.Pos;
            if (u.Intent.Kind != IntentKind.Reposition || u.Intent.Card == CardKind.None) return false;
            bool fires;
            stand = _b.SeekStand(u, _b.Player.Pos, out fires);
            return stand != u.Pos;
        }




        private static void CardTints(HashSet<Pos> reach, HashSet<Pos> ring, HashSet<Pos> windup)
        {
            if (_b == null || _b.IsOver || _playing) return;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || u.Intent.Card == CardKind.None || !IntentShown(u)) continue;
                if (CardChase(u))
                {
                    List<Pos> r = _b.CardReach(u), t = _b.CardThreat(u);

                    if (IntentFocused(u))
                    {
                        foreach (Pos c in r) if (IntroCellOn(u, c)) reach.Add(c);
                        var inner = new HashSet<Pos>(r);
                        foreach (Pos c in t) if (!inner.Contains(c) && IntroCellOn(u, c)) ring.Add(c);
                    }
                    else foreach (Pos c in t) reach.Add(c);
                }
                else if (u.Intent.Kind == IntentKind.Reposition)
                {
                    Pos st;
                    if (GunMoves(u, out st)) foreach (Pos c in _b.CardReach(u)) if (IntroCellOn(u, c)) reach.Add(c);
                }
                else if (u.Intent.Kind == IntentKind.WindUp || u.Intent.Kind == IntentKind.Unleash)
                    foreach (Pos c in _b.WindUpCells(u)) if (IntroCellOn(u, c)) windup.Add(c);
            }
        }


        private sealed class CardMark
        {
            public Unit U;
            public bool Cone; public Pos From, Toward; public int Half;
            public bool Frame; public Pos Landing; public bool Reaches;
            public HashSet<Pos> Move;
            public bool Flee; public Pos FleeStep, FleeDoor;
            public List<Pos> WindUp, Zone;
            public bool AimLine;
            public bool PinLine; public Pos PinAt;
        }

        private static List<CardMark> CardMarks(Unit p, StringBuilder sig)
        {
            var list = new List<CardMark>();
            DevCardDrawn.Clear();
            if (_b == null || _b.IsOver || _playing) return list;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || !IntentShown(u)) continue;
                IntentKind k = u.Intent.Kind;
                var m = new CardMark { U = u };
                bool any = false;
                if (u.Intent.Card != CardKind.None && k != IntentKind.Flee)
                {
                    Pos st;
                    bool coneOk = k != IntentKind.Reposition || GunMoves(u, out st);
                    if (coneOk && _b.CardCone(u, out m.From, out m.Toward, out m.Half) && m.From != m.Toward) { m.Cone = true; any = true; }
                }
                bool focused = IntentFocused(u);
                if (CardChase(u) && focused)
                {
                    m.Landing = _b.CardLanding(u, p.Pos, out m.Reaches);
                    if (u.Intent.Kind == IntentKind.Snatch) m.Reaches = m.Reaches && _b.StealTarget() >= 0;
                    else m.Reaches = m.Reaches && (_b.CardDamage(u) > 0 || HardTakes(u));
                    m.Frame = IntroCellOn(u, m.Landing); any |= m.Frame;
                    m.Move = new HashSet<Pos>();
                    foreach (Pos c in _b.CardReach(u)) if (IntroCellOn(u, c)) m.Move.Add(c);
                    any |= m.Move.Count > 0;
                }
                else if (k == IntentKind.Pursue && u.Intent.Card == CardKind.None && focused)
                {

                    m.Landing = _b.PursuePreview(u, out m.Reaches);
                    m.Frame = IntroCellOn(u, m.Landing); any |= m.Frame;
                }
                if (k == IntentKind.Flee) { m.Flee = true; m.FleeStep = _b.FleeStep(u); m.FleeDoor = _b.FleeDoor(u); any = true; }
                if (k == IntentKind.WindUp || k == IntentKind.Unleash)
                {
                    m.WindUp = _b.WindUpCells(u);
                    if (m.WindUp.Count > 0) any = true;
                }
                if (k == IntentKind.WindUp && u.Intent.Card == CardKind.GunHeadshot) { m.AimLine = true; any = true; }
                if (k == IntentKind.Zone && u.Intent.Card == CardKind.PinShot && u.Cards != null) { m.PinLine = true; m.PinAt = u.Cards.PinAt; any = true; }
                if (k == IntentKind.Zone)
                {
                    m.Zone = _b.ZoneCells(u);
                    if (m.Zone.Count > 0) any = true;
                }
                if (!any) continue;
                list.Add(m);
                if (m.Frame && !DevPursuersDrawn.Contains(u.Id)) DevPursuersDrawn.Add(u.Id);
                sig.Append("|k").Append(u.Id).Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append((int)k).Append(':').Append((int)u.Intent.Card)
                   .Append(m.Cone ? "c" + m.Half + m.Toward.X + "," + m.Toward.Y : "")
                   .Append(m.Frame ? "f" + m.Landing.X + "," + m.Landing.Y + m.Reaches : "")
                   .Append(m.Move != null ? "m" + m.Move.Count : "")
                   .Append(m.Flee ? "e" + m.FleeStep.X + "," + m.FleeStep.Y + ">" + m.FleeDoor.X + "," + m.FleeDoor.Y : "")
                   .Append(m.WindUp != null ? "w" + m.WindUp.Count : "")
                   .Append(m.Zone != null ? "z" + m.Zone.Count : "")
                   .Append(m.AimLine ? "a" + p.Pos.X + "," + p.Pos.Y : "")
                   .Append(m.PinLine ? "p" + m.PinAt.X + "," + m.PinAt.Y : "");
                DevCardDrawn[u.Id] = "卡 " + u.Intent.Card + " 意图 " + k + (m.Cone ? " 锥 " + m.Half + "° 朝 " + m.Toward : " 无锥")
                    + (m.Frame ? " 红框 " + m.Landing + (m.Reaches ? " 亮" : " 暗") : "") + (m.Flee ? " 逃到 " + m.FleeStep + " 奔 " + m.FleeDoor : "")
                    + (m.WindUp != null ? " 深红 " + m.WindUp.Count + " 格" : "");
            }
            return list;
        }


        private static bool DrawCardMarks(List<CardMark> marks, Unit p)
        {
            bool bite = false;

            var zone = new HashSet<Pos>();

            foreach (CardMark m in marks) if (m.Zone != null && IntroFrac(m.U) >= 1f) foreach (Pos c in m.Zone) zone.Add(c);
            foreach (CardMark m in marks)
            {
                if (m.WindUp != null) foreach (Pos c in m.WindUp) if (!zone.Contains(c) && IntroCellOn(m.U, c)) Stripes(c);
            }
            if (zone.Count > 0) Outline(zone, PursueHit, 3f);
            foreach (CardMark m in marks)
            {
                float grow = IntroFrac(m.U);
                if (m.Cone) ConeEdges(m.From, m.Toward, m.Half, IntroConeLen(m.U));
                if (m.AimLine) Dashed(Center(m.U.Pos), Vector2.Lerp(Center(m.U.Pos), Center(p.Pos), grow), 3f, PursueHit);
                if (m.PinLine) Dashed(Center(m.U.Pos), Vector2.Lerp(Center(m.U.Pos), Center(m.PinAt), grow), 3f, PursueHit);
                if (m.Flee)
                {
                    Dashed(Center(m.U.Pos), Vector2.Lerp(Center(m.U.Pos), Center(m.FleeDoor), grow), 3f, PursueMiss);
                    if (m.FleeStep != m.U.Pos && grow >= 1f) CellFrame(m.FleeStep, PursueMiss, 2f);
                }
                if (m.Move != null && m.Move.Count > 0) Outline(m.Move, CardMoveEdge, 3f);
                if (m.Frame)
                {
                    CellFrame(m.Landing, m.Reaches ? PursueHit : PursueMiss, 3f);
                    bite |= m.Reaches;
                }
            }
            if (bite) CellFrame(p.Pos, PursueHit, 3f);
            return bite;
        }


        private static void Stripes(Pos c)
        {
            float x0 = _ox + c.X * _cell, y0 = _oy + c.Y * _cell;
            for (int i = 1; i <= 3; i++)
            {
                float t = _cell * i / 3f;

                Ui.Line(_rangeLayer, x0 + 2f, y0 + t - 2f, x0 + t - 2f, y0 + 2f, 2f, WindUpStripe);
                if (i < 3) Ui.Line(_rangeLayer, x0 + t + 2f, y0 + _cell - 2f, x0 + _cell - 2f, y0 + t + 2f, 2f, WindUpStripe);
            }
        }


        private static void ConeEdges(Pos from, Pos toward, int half, float maxLen = float.MaxValue)
        {
            Vector2 o = Center(from);
            Vector2 d = (Center(toward) - o).normalized;
            float len = Mathf.Min(maxLen, (_b.Grid.W + _b.Grid.H) * _cell);
            if (len < 1f) return;
            var box = new Rect(_ox, _oy, _b.Grid.W * _cell, _b.Grid.H * _cell);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * half * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                Vector2 v = new Vector2(d.x * ca - d.y * sa, d.x * sa + d.y * ca);
                Vector2 e = o + v * len;
                float t0, t1;
                if (!Clip(o, e, box, out t0, out t1)) continue;
                Vector2 a0 = o + (e - o) * t0, a1 = o + (e - o) * t1;
                Ui.Line(_rangeLayer, a0.x, a0.y, a1.x, a1.y, 2f, ConeEdge);
            }
        }


        private static bool Clip(Vector2 a, Vector2 b, Rect r, out float t0, out float t1)
        {
            t0 = 0f; t1 = 1f;
            float dx = b.x - a.x, dy = b.y - a.y;
            float[] pp = { -dx, dx, -dy, dy };
            float[] q = { a.x - r.xMin, r.xMax - a.x, a.y - r.yMin, r.yMax - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(pp[i]) < 1e-6f) { if (q[i] < 0f) return false; continue; }
                float t = q[i] / pp[i];
                if (pp[i] < 0f) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
            }
            return t1 > t0;
        }







        private static bool CardHead(Unit u, ref string icon, ref string icon2, ref string num, ref Color color, ref string tag)
        {
            CardDef c = _b != null ? _b.CurrentCard(u) : null;
            if (c == null) return false;
            string walk = Loc.T("nightrun.card.head_move", _b.CardMove(u));
            tag = CardName(c.Kind);
            icon2 = null; num = "";
            if (HardHead(u, c, ref icon, ref icon2, ref num, ref color)) return true;
            if (HardGunHead(u, c, walk, ref icon, ref icon2, ref num, ref color)) return true;
            if (NormalHead(u, c, walk, ref icon, ref icon2, ref num)) return true;
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue:
                case IntentKind.LockOn:
                    icon = "nr_icon_pursue"; num = walk;
                    icon2 = EffectIcon(c);
                    return true;
                case IntentKind.Snatch: icon = "nr_icon_snatch"; num = walk; return true;
                case IntentKind.Reposition:
                    if (c.Kind == CardKind.SteadyFire) icon = "nr_icon_fire";
                    else { icon = "nr_icon_move"; icon2 = "nr_icon_fire"; }
                    num = walk;
                    return true;
                case IntentKind.Zone:
                    if (c.Kind == CardKind.ScavJunk) { icon = "nr_icon_junk"; icon2 = "nr_icon_fire"; }
                    else icon = "nr_icon_fire";
                    return true;
                case IntentKind.WindUp:
                case IntentKind.Unleash:
                    icon = UltimateIcon(c.Kind); color = Ui.Bad;
                    if (u.Intent.Kind == IntentKind.WindUp) num = Loc.T("nightrun.card.head_next");
                    return true;
                case IntentKind.Flee: icon = "nr_icon_move"; color = Ui.Bad; num = walk; return true;
                case IntentKind.Truce: icon = "nr_icon_trade"; return true;
                case IntentKind.Shutter: icon = "nr_icon_switch"; num = walk; return true;

                case IntentKind.Lever: icon = Art.Get("nr_icon_lever") != null ? "nr_icon_lever" : "nr_icon_switch"; num = Loc.T("nightrun.card.head_next"); return true;
                case IntentKind.Charge: icon = "nr_icon_charge"; return true;
                case IntentKind.Sweep: icon = "nr_icon_sweep"; return true;
            }
            return false;
        }


        private static float NumWidth(string s, float font)
        {
            float w = 0f;
            foreach (char ch in s) w += ch > 255 ? font : font * 0.58f;
            return Mathf.Ceil(w);
        }


        private static string EffectIcon(CardDef c)
        {
            if ((c.Fx & CardFx.Hobble) != 0) return "nr_icon_hobble";
            if ((c.Fx & CardFx.Push) != 0) return "nr_icon_push";
            if ((c.Fx & CardFx.Guard) != 0) return "nr_icon_guard";
            if ((c.Fx & CardFx.Rally) != 0) return "nr_icon_rally";
            if ((c.Fx & CardFx.Bleed) != 0) return "nr_icon_bleed";
            return null;
        }


        private static string UltimateIcon(CardKind k)
        {
            switch (k)
            {
                case CardKind.Stab: case CardKind.Haymaker: return "nr_icon_stab";
                case CardKind.Spray: case CardKind.ShotgunDouble: return "nr_icon_fire";
                case CardKind.MeatCrush: return "nr_icon_devour";
                case CardKind.CartelDrug: case CardKind.CartelGunDrug: case CardKind.CartelBinge: return "nr_icon_pill";
                case CardKind.GunHeadshot: case CardKind.ShotgunSlug: return "nr_icon_fire";
            }
            return "nr_icon_pursue";
        }




        internal static string CardStats(Unit u)
        {
            CardDef c = _b.CurrentCard(u);
            if (c == null) return "";
            var parts = new List<string>();
            IntentKind k = u.Intent.Kind;
            if (k == IntentKind.WindUp) parts.Add(Loc.T("nightrun.card.next_round"));
            bool walks = k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Snatch || k == IntentKind.Reposition || k == IntentKind.Flee || k == IntentKind.Shutter
                || ((k == IntentKind.WindUp || k == IntentKind.Unleash) && c.Move > 0) || c.Kind == CardKind.Pounce;
            int mv = _b.CardMove(u);
            if (walks && mv > 0) parts.Add(Loc.T("nightrun.card.move", mv));
            int dmg = _b.CardShownDamage(u);
            if (dmg > 0) parts.Add(Loc.T("nightrun.card.damage", dmg));
            bool lob = c.IsGun && Armed(u) && _b.PreviewEnemyShot(u).Grenade;
            if (!lob && c.Shots > 0) parts.Add(Loc.TN("nightrun.card.shots", c.Shots, c.Shots));
            if (!lob && c.HitBonus != 0) parts.Add(Loc.T("nightrun.card.hit", (c.HitBonus > 0 ? "+" : "") + c.HitBonus));
            string name = CardName(c.Kind);
            return parts.Count == 0 ? name : Loc.T("nightrun.card.line", name, string.Join(Loc.T("nightrun.card.sep"), parts.ToArray()));
        }

        private static string Gray(string s) { return "<color=" + TipGray + ">" + s + "</color>"; }
        private static string Red(string s) { return "<color=#D14742>" + s + "</color>"; }





        private static string CardTip(Unit u)
        {
            CardDef c = _b.CurrentCard(u);
            if (c == null) return "";
            Unit p = _b.Player;
            string s = CardStats(u) + "\n";
            IntentKind k = u.Intent.Kind;
            string hardTip = HardTip(u, c) ?? NormalTip(u, c);
            if (hardTip != null) k = IntentKind.None;
            switch (k)
            {
                case IntentKind.None: s += hardTip; break;
                case IntentKind.WindUp:
                    if (FollowsYou(c)) s += Red(Loc.T(c.Kind == CardKind.GunHeadshot ? "nightrun.card.tip_follow_one" : "nightrun.card.tip_follow")) + "\n";
                    else s += (_b.WindUpCells(u).Contains(p.Pos) ? Red(Loc.T("nightrun.card.tip_next_hits")) : Gray(Loc.T("nightrun.card.tip_next_safe"))) + "\n";
                    break;
                case IntentKind.Snatch:
                {
                    int item = _b.StealTarget();
                    bool reaches;
                    _b.CardLanding(u, p.Pos, out reaches);
                    if (item >= 0) s += (reaches ? Red(Loc.T("nightrun.card.tip_steal", ItemKinds.Name((ItemKind)item))) : Gray(Loc.T("nightrun.card.tip_steal", ItemKinds.Name((ItemKind)item)))) + "\n";
                    s += (reaches && item >= 0 ? Red(Loc.T("nightrun.card.tip_steal_reach")) : Gray(Loc.T("nightrun.card.tip_safe"))) + "\n";
                    break;
                }
                case IntentKind.Flee: s += Gray(FleeTip(u)) + "\n"; break;
                case IntentKind.Truce: s += Gray(Loc.T("nightrun.card.tip_truce")) + "\n"; break;
                case IntentKind.Shutter: s += Gray(Loc.T("nightrun.card.tip_still")) + "\n"; break;
                case IntentKind.Lever: s += Loc.T("nightrun.card.tip_lever") + "\n" + Gray(Loc.T("nightrun.card.tip_still")) + "\n"; break;
                default:
                    s += (_b.CardHitsYou(u) ? Red(Loc.T("nightrun.card.tip_hits")) : Gray(Loc.T("nightrun.card.tip_safe"))) + "\n";
                    break;
            }
            if (k == IntentKind.LockOn || ((k == IntentKind.WindUp || k == IntentKind.Unleash) && (c.Kind == CardKind.MeatCrush || c.Kind == CardKind.CartelDrug || (c.Kind == CardKind.CartelBinge && !c.IsGun))))
                s += TipNote(Loc.T("nightrun.card.tip_no_cone"));
            bool gun = c.IsGun && Armed(u);
            if (gun && k != IntentKind.WindUp) s += EnemyShotLine(u);
            else if (!c.IsGun && c.Damage > 0 && (k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Sweep || k == IntentKind.Charge
                || k == IntentKind.WindUp || k == IntentKind.Unleash || k == IntentKind.Zone))
                s += EnemyMeleeLine(u, k == IntentKind.Charge);
            s += HardTipExtra(u, c);
            if (_b.IsShielded(u)) s += Lb(Loc.T("nightrun.card.tip_guard_label")) + Loc.T("nightrun.card.tip_guard", _b.Cfg.CardGuardCut) + "\n";
            if (_b.IsNumb(u)) s += Lb(Loc.T("nightrun.card.tip_numb_label")) + Loc.T("nightrun.card.tip_numb", _b.Cfg.CardNumbCut) + "\n";
            return s;
        }







        private const char CardTipMark = '\u0001';

        private static string CardHeadTip(Unit u) { return CardTipMark + u.Id.ToString(); }

        private const string CardCyanHex = "#8ABFBB";





        internal static List<string> CardTags(Unit u, CardDef c)
        {
            var t = new List<string>();
            if (c.IsGun && Armed(u)) t.Add(Loc.T("nightrun.card.tag_gun"));
            else if (c.Kind == CardKind.ScavJunk || c.Kind == CardKind.GunFlash || c.Kind == CardKind.CartelPowder) t.Add(Loc.T("nightrun.card.tag_throw"));
            else if (c.Attacks && _b.CardDamage(u) > 0) t.Add(Loc.T("nightrun.card.tag_melee"));
            if (c.Mode == CardMode.Semi || c.Mode == CardMode.Lock) t.Add(Loc.T("nightrun.card.tag_smart"));
            if (c.Mode == CardMode.Sweep || c.Mode == CardMode.Charge || c.Mode == CardMode.Zone) t.Add(Loc.T("nightrun.card.tag_zone"));
            if (c.Mode == CardMode.Ultimate) t.Add(Loc.T("nightrun.card.tag_windup"));
            return t;
        }





        internal static string CardNumbers(Unit u, CardDef c)
        {
            var parts = new List<string>();
            IntentKind k = u.Intent.Kind;
            if (k == IntentKind.WindUp) parts.Add(Loc.T("nightrun.card.next_round"));
            bool walks = k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Snatch || k == IntentKind.Reposition || k == IntentKind.Flee || k == IntentKind.Shutter
                || ((k == IntentKind.WindUp || k == IntentKind.Unleash) && c.Move > 0) || c.Kind == CardKind.Pounce;
            int mv = _b.CardMove(u);
            if (walks && mv > 0) parts.Add(Loc.T("nightrun.card.move", mv));
            bool grenade = false;
            if (c.IsGun && Armed(u))
            {
                ShotPreview v = _b.PreviewEnemyShot(u);
                grenade = v.Grenade;
                if (grenade) parts.Add(v.Chance > 0 ? Loc.T("nightrun.card.damage_grenade", v.Damage) : Loc.T("nightrun.card.grenade_miss"));
                else
                {
                    int n = c.Shots > 0 ? c.Shots : Mathf.Max(1, v.Shots);
                    if (n > 1) { parts.Add(Loc.TN("nightrun.card.shots", n, n)); parts.Add(Loc.T("nightrun.card.per_shot", v.Damage)); }
                    else parts.Add(Loc.T("nightrun.card.damage", v.Damage));
                }
            }
            else
            {
                int dmg = _b.CardShownDamage(u);
                if (dmg > 0) parts.Add(Loc.T("nightrun.card.damage", dmg));
            }
            if (!grenade && c.HitBonus != 0) parts.Add(Loc.T("nightrun.card.hit", (c.HitBonus > 0 ? "+" : "") + c.HitBonus));
            return string.Join(Loc.T("nightrun.card.sep"), parts.ToArray());
        }


        private static string FleeTip(Unit u)
        {
            return Loc.T(_b.HasExit && _b.FleeDoor(u) == _b.Exit ? "nightrun.card.tip_flee_exit" : "nightrun.card.tip_flee");
        }


        private static string BlastText(Unit u)
        {
            return Loc.T("nightrun.card.fx_blast", GunGrowth.ConeShownDeg(_b.Cfg, u.Gun.Weapon), u.Gun.Weapon.RangeMax);
        }


        internal static List<string> CardEffects(Unit u, CardDef c)
        {
            var f = new List<string>();
            RulesConfig cfg = _b.Cfg;
            switch (c.Kind)
            {
                case CardKind.Sweep: case CardKind.CartelSweep: f.Add(Loc.T("nightrun.card.fx_sweep")); break;
                case CardKind.RatCharge: case CardKind.MeatCharge: f.Add(Loc.T("nightrun.card.fx_charge")); break;
                case CardKind.Spray: f.Add(Loc.T("nightrun.card.fx_spray", cfg.CardSprayHalf * 2, cfg.CardSprayCells)); break;

                case CardKind.ShotgunBlast: f.Add(BlastText(u)); break;
                case CardKind.ShotgunDouble:
                    f.Add(BlastText(u));
                    f.Add(Loc.T("nightrun.card.fx_double", Mathf.Max(1, c.Shots)));
                    break;
                case CardKind.Stab: f.Add(Loc.TN("nightrun.card.fx_stab", cfg.CardStabRings, cfg.CardStabRings)); break;
                case CardKind.CartelShutter: f.Add(Loc.T("nightrun.card.fx_shutter")); break;
                case CardKind.CartelLever: f.Add(Loc.T("nightrun.card.fx_lever")); break;
                case CardKind.ScavTruce: f.Add(Loc.T("nightrun.card.tip_truce")); break;
                case CardKind.Flee: f.Add(FleeTip(u)); break;
                case CardKind.CartelGunDrug: f.Add(Loc.T("nightrun.card.tip_follow")); break;
                case CardKind.Snatch:
                {
                    int item = _b.StealTarget();
                    if (item >= 0) f.Add(Loc.T("nightrun.card.tip_steal", ItemKinds.Name((ItemKind)item)));
                    break;
                }
            }
            HardEffects(u, c, f);
            HardGunEffects(u, c, f);
            NormalEffects(u, c, f);
            if (c.Opens > 1) f.Add(c.StepBetween > 0 ? Loc.T("nightrun.card.fx_run_gun", c.StepBetween) : Loc.T("nightrun.card.fx_opens", c.Opens));
            if (c.Mode == CardMode.Lock || c.Kind == CardKind.MeatCrush || c.Kind == CardKind.CartelDrug || (c.Kind == CardKind.CartelBinge && !c.IsGun)) f.Add(Loc.T("nightrun.card.tip_no_cone"));
            if ((c.Fx & CardFx.Push) != 0) f.Add((c.Fx & CardFx.Crash) != 0 ? Loc.T("nightrun.card.fx_pry", cfg.PryCrashPain) : Loc.T("nightrun.card.fx_push"));
            if ((c.Fx & CardFx.Hobble) != 0) f.Add(Loc.T("nightrun.card.fx_hobble", cfg.CardHobbleCells));
            if ((c.Fx & CardFx.Guard) != 0) f.Add(Loc.T("nightrun.card.fx_guard", cfg.CardGuardCut));
            if ((c.Fx & CardFx.Rally) != 0) f.Add(Loc.T("nightrun.card.fx_rally"));
            if ((c.Fx & CardFx.Numb) != 0) f.Add(Loc.T("nightrun.card.fx_numb", cfg.CardNumbRounds, cfg.CardNumbCut));
            if ((c.Fx & CardFx.Bleed) != 0) f.Add(Loc.T("nightrun.card.fx_bleed"));
            return f;
        }


        private static string CardVerdict(Unit u, CardDef c)
        {
            Unit p = _b.Player;
            switch (u.Intent.Kind)
            {
                case IntentKind.WindUp:
                    if (FollowsYou(c)) return "";
                    return _b.WindUpCells(u).Contains(p.Pos) ? Red(Loc.T("nightrun.card.tip_next_hits")) : Gray(Loc.T("nightrun.card.tip_next_safe"));
                case IntentKind.Snatch:
                {
                    bool reaches;
                    _b.CardLanding(u, p.Pos, out reaches);
                    return reaches && _b.StealTarget() >= 0 ? Red(Loc.T("nightrun.card.tip_steal_reach")) : Gray(Loc.T("nightrun.card.tip_safe"));
                }
                case IntentKind.Flee: case IntentKind.Truce: case IntentKind.Shutter: case IntentKind.Lever: case IntentKind.Call: return "";
                case IntentKind.Wait: if (c.Kind == CardKind.Hesitate) return ""; break;
            }
            return _b.CardHitsYou(u) ? Red(Loc.T("nightrun.card.tip_hits")) : Gray(Loc.T("nightrun.card.tip_safe"));
        }






        private static bool CardTipBox(string tip, float cx, float top)
        {
            if (string.IsNullOrEmpty(tip) || tip[0] != CardTipMark) return false;
            Unit u = null;
            int id;
            if (_b != null && int.TryParse(tip.Substring(1), out id))
                foreach (Unit v in _b.Units) if (v.Id == id) { u = v; break; }
            CardDef c = u != null ? _b.CurrentCard(u) : null;
            if (c == null) { DevStatusTip = null; return true; }
            Rect r;
            CardBox(_tipLayer, u, c, cx, top, false, 0f, out r);
            return true;
        }





        private static void CardBox(RectTransform layer, Unit u, CardDef c, float cx, float top, bool below, float belowY, out Rect drawn)
        {
            RectTransform _tipLayer = layer;
            string icon = null, icon2 = null, num = "", tag = "";
            Color col = Ui.Warn;
            CardHead(u, ref icon, ref icon2, ref num, ref col, ref tag);

            const float w = 300f, pad = 8f, size = 14f, box = 66f, gap = 8f, line2 = 6f;
            string body = "<b><size=17>" + CardName(c.Kind) + "</size></b>";
            List<string> tags = CardTags(u, c);
            if (tags.Count > 0) body += "  <color=" + CardCyanHex + ">" + string.Join(" ", tags.ToArray()) + "</color>";
            string nums = CardNumbers(u, c);
            if (nums != "") body += "\n<color=" + CardCyanHex + ">" + nums + "</color>";
            foreach (string f in CardEffects(u, c)) body += "\n" + f;
            string verdict = CardVerdict(u, c);

            float tx = pad + box + gap, tw = w - tx - pad;
            string shown = TipBox.NoBreak(body);
            TextMeshProUGUI right = Ui.Text(_tipLayer, 0f, 0f, tw, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, shown);
            float rh = Ui.WrapH(right, shown, tw);
            TextMeshProUGUI low = null;
            float lh = 0f;
            if (verdict != "")
            {
                low = Ui.Text(_tipLayer, 0f, 0f, w - 2f * pad, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, verdict);
                lh = Mathf.Ceil(low.GetPreferredValues(verdict, w - 2f * pad, 0f).y);
            }
            float upper = Mathf.Max(rh, box);
            float h = pad + upper + (low != null ? line2 + lh : 0f) + pad;
            float x = Mathf.Clamp(cx - w / 2f, VLeft + 2f, VLeft + AreaW - w - 2f);
            float y = top - h - 4f;
            if (below) { if (belowY + h <= VBar - 2f || y < VTop + 2f) y = belowY; }
            else if (y < VTop + 2f) y = top + Mathf.Round(_cell * 0.30f) + 4f;
            drawn = new Rect(x, y, w, h);
            Ui.Box(_tipLayer, x, y, w, h, Ui.Panel);
            Ui.Frame(_tipLayer, x, y, w, h, 2f, Ui.Cyan);

            Ui.Box(_tipLayer, x + pad, y + pad, box, box, Ui.PanelDark);
            Ui.Frame(_tipLayer, x + pad, y + pad, box, box, 1f, Ui.CyanDim);
            Sprite s1 = icon != null ? Art.Get(icon) : null, s2 = icon2 != null ? Art.Get(icon2) : null;
            if (s1 != null && s2 == null) Ui.Box(_tipLayer, x + pad + 3f, y + pad + 3f, box - 6f, box - 6f, col).sprite = s1;
            else if (s1 != null)
            {
                Ui.Box(_tipLayer, x + pad + 2f, y + pad + 2f, 44f, 44f, col).sprite = s1;
                Ui.Box(_tipLayer, x + pad + box - 32f, y + pad + box - 32f, 30f, 30f, col).sprite = s2;
            }
            RectTransform rt = right.rectTransform;
            rt.SetAsLastSibling();
            rt.anchoredPosition = new Vector2(x + tx, -(y + pad - 2f));
            rt.sizeDelta = new Vector2(tw, rh + 4f);
            if (low != null)
            {
                RectTransform lt = low.rectTransform;
                lt.SetAsLastSibling();
                lt.anchoredPosition = new Vector2(x + pad, -(y + pad + upper + line2 - 2f));
                lt.sizeDelta = new Vector2(w - 2f * pad, lh + 4f);
            }
            DevStatusTip = (body + (verdict != "" ? "\n" + verdict : "")).Replace("<nobr>", "").Replace("</nobr>", "");
            DevCardTipIcons = (icon ?? "") + (icon2 != null ? "+" + icon2 : "");
        }


        internal static string DevCardTipIcons { get; private set; }


        private static string CardThreatName(Battle sim, Unit su, string name)
        {
            CardDef c = sim.CurrentCard(su);
            string card = c != null ? CardName(c.Kind) : "";
            if (c != null && c.IsGun && Armed(su))
            {
                ShotPreview ev = sim.PreviewEnemyShot(su);
                if (ev.Visible && ev.Loaded && !ev.Jammed)
                {
                    if (ev.Grenade) { if (ev.Chance > 0) card = Loc.T("nightrun.battle.name_grenade", card); }
                    else card = Loc.T("nightrun.battle.name_pct", card, ev.Chance);
                }
            }
            return Loc.T("nightrun.card.mp_threat", name, card);
        }


        private static bool CardAttacks(Unit u)
        {
            IntentKind k = u.Intent.Kind;
            return u.Intent.Card != CardKind.None && (k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Sweep || k == IntentKind.Charge
                || k == IntentKind.Zone || k == IntentKind.Reposition || k == IntentKind.Unleash);
        }
    }
}
