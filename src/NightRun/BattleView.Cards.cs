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
        internal static int DevTintReach, DevTintRing, DevTintWindUp, DevTintThreat, DevLandShown;


        internal static string CardName(CardKind k) { ModCard m = ModCards.Of(k); return m != null ? Loc.T(m.NameKey) : Loc.T(CardKeyPrefix + CardTables.IdOf(k)); }

        internal static string CardName(Unit u, CardKind k)
        {
            string theirs = u != null && u.Def.Theirs != null ? u.Def.Theirs.CardName(k) : null;
            return theirs != null ? Loc.T(theirs) : CardName(k);
        }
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
            stand = _b.SeekStand(u, TargetPos(u), out fires);
            return stand != u.Pos;
        }




        private static void CardTints(HashSet<Pos> reach, HashSet<Pos> ring, HashSet<Pos> windup)
        {
            if (_b == null || _b.IsOver || _playing) return;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || u.Intent.Card == CardKind.None || !IntentShown(u) || _b.AttackBroken(u)) continue;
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
            public Pos To;
            public bool Cone; public Pos From, Toward; public int Half;
            public bool Frame; public Pos Landing; public bool Reaches;
            public HashSet<Pos> Move;
            public bool Flee; public Pos FleeStep, FleeDoor;
            public List<Pos> WindUp, Zone;
            public bool AimLine;
            public bool PinLine; public Pos PinAt;
            public bool Smoke; public Pos SmokeAt;
        }

        private static List<CardMark> CardMarks(StringBuilder sig)
        {
            var list = new List<CardMark>();
            DevCardDrawn.Clear();
            if (_b == null || _b.IsOver || _playing) return list;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down || !IntentShown(u)) continue;
                IntentKind k = u.Intent.Kind;
                var m = new CardMark { U = u, To = TargetPos(u) };
                bool any = false, broken = _b.AttackBroken(u) && _b.IntentHarms(u);
                if (broken)
                {

                    List<Pos> way = _b.SnipePath(u);
                    if (way.Count > 0) { m.Flee = any = true; m.FleeStep = m.FleeDoor = way[way.Count - 1]; }
                    k = IntentKind.None;
                }
                if (!broken && u.Intent.Card != CardKind.None && k != IntentKind.Flee)
                {
                    Pos st;
                    bool coneOk = k != IntentKind.Reposition || GunMoves(u, out st);
                    if (coneOk && _b.CardCone(u, out m.From, out m.Toward, out m.Half) && m.From != m.Toward) { m.Cone = true; any = true; }
                }
                bool focused = IntentFocused(u);
                if (!broken && CardChase(u) && focused)
                {
                    m.Landing = _b.CardLanding(u, m.To, out m.Reaches);
                    if (u.Intent.Kind == IntentKind.Snatch) m.Reaches = m.Reaches && _b.StealTarget(_b.TargetFor(u)) >= 0;
                    else m.Reaches = m.Reaches && (_b.CardSwings(u) || HardTakes(u));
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
                if (u.Intent.Card == CardKind.Walk && u.Intent.Dest != u.Pos) { m.Flee = true; m.FleeStep = m.FleeDoor = u.Intent.Dest; any = true; }
                if (k == IntentKind.WindUp || k == IntentKind.Unleash)
                {
                    m.WindUp = _b.WindUpCells(u);
                    if (m.WindUp.Count > 0) any = true;
                }
                if (k == IntentKind.WindUp && u.Intent.Card == CardKind.GunHeadshot) { m.AimLine = true; any = true; }
                if (k == IntentKind.Zone && u.Intent.Card == CardKind.PinShot && u.Cards != null) { m.PinLine = true; m.PinAt = u.Cards.PinAt; any = true; }
                if (k == IntentKind.Zone && u.Intent.Card == CardKind.MercSmoke && u.Cards != null) { m.Smoke = true; m.SmokeAt = u.Cards.WindUpAt; any = true; }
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
                   .Append(m.AimLine ? "a" + m.To.X + "," + m.To.Y : "")
                   .Append(m.PinLine ? "p" + m.PinAt.X + "," + m.PinAt.Y : "")
                   .Append(m.Smoke ? "s" + m.SmokeAt.X + "," + m.SmokeAt.Y : "");
                DevCardDrawn[u.Id] = "卡 " + u.Intent.Card + " 意图 " + k + (m.Cone ? " 锥 " + m.Half + "° 朝 " + m.Toward : " 无锥")
                    + (m.Frame ? " 红框 " + m.Landing + (m.Reaches ? " 亮" : " 暗") : "") + (m.Flee ? " 逃到 " + m.FleeStep + " 奔 " + m.FleeDoor : "")
                    + (m.WindUp != null ? " 深红 " + m.WindUp.Count + " 格" : "")
                    + (m.Smoke ? " 烟落点 " + m.SmokeAt + " 盖 " + m.Zone.Count + " 格" : "");
            }
            return list;
        }


        private static bool DrawCardMarks(List<CardMark> marks)
        {
            var bitten = new HashSet<Pos>();

            var zone = new HashSet<Pos>();

            foreach (CardMark m in marks) if (m.Zone != null && IntroFrac(m.U) >= 1f) foreach (Pos c in m.Zone) zone.Add(c);
            foreach (CardMark m in marks)
            {
                if (m.WindUp != null) foreach (Pos c in m.WindUp) if (!zone.Contains(c) && IntroCellOn(m.U, c)) Stripes(c);
            }
            if (zone.Count > 0) Outline(_rangeLayer, zone, PursueHit, 3f);
            foreach (CardMark m in marks)
            {
                float grow = IntroFrac(m.U);
                if (m.Cone) ConeEdges(m.From, m.Toward, m.Half, IntroConeLen(m.U));
                if (m.AimLine) Dashed(Center(m.U.Pos), Vector2.Lerp(Center(m.U.Pos), Center(m.To), grow), 3f, PursueHit);
                if (m.PinLine) Dashed(Center(m.U.Pos), Vector2.Lerp(Center(m.U.Pos), Center(m.PinAt), grow), 3f, PursueHit);
                if (m.Smoke)
                {
                    Dashed(Center(m.U.Pos), Vector2.Lerp(Center(m.U.Pos), Center(m.SmokeAt), grow), 3f, PursueHit);
                    if (grow >= 1f) { CellFrame(m.SmokeAt, PursueHit, 2f); ShotTag(Center(m.SmokeAt), Loc.T("nightrun.card.tag_smoke_at"), Ui.Bad); }
                }
                if (m.Flee)
                {
                    Dashed(Center(m.U.Pos), Vector2.Lerp(Center(m.U.Pos), Center(m.FleeDoor), grow), 3f, PursueMiss);
                    if (m.FleeStep != m.U.Pos && grow >= 1f) CellFrame(m.FleeStep, PursueMiss, 2f);
                }
                if (m.Move != null && m.Move.Count > 0) Outline(_rangeLayer, m.Move, CardMoveEdge, 3f);
                if (m.Frame)
                {
                    CellFrame(m.Landing, m.Reaches ? PursueHit : PursueMiss, 3f);
                    if (m.Reaches) bitten.Add(m.To);
                }
            }
            foreach (Pos c in bitten) CellFrame(c, PursueHit, 3f);
            return bitten.Contains(_b.Hero.Pos);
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
            tag = CardName(u, c.Kind);
            icon2 = null; num = "";
            if (c.Kind == CardKind.CaptainReckon) { icon = "nr_icon_fire"; return true; }
            if (HardHead(u, c, ref icon, ref icon2, ref num, ref color)) return true;
            if (HardGunHead(u, c, ref icon, ref icon2, ref num, ref color)) return true;
            if (NormalHead(u, c, ref icon, ref icon2, ref num)) return true;
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue:
                case IntentKind.LockOn:
                    icon = "nr_icon_pursue";
                    icon2 = EffectIcon(c);
                    return true;
                case IntentKind.Snatch: icon = "nr_icon_snatch"; return true;
                case IntentKind.Reposition:
                    if (c.Kind == CardKind.SteadyFire) icon = "nr_icon_fire";
                    else { icon = "nr_icon_move"; icon2 = "nr_icon_fire"; }
                    return true;
                case IntentKind.Zone:
                    if (c.Kind == CardKind.ScavJunk) { icon = "nr_icon_junk"; icon2 = "nr_icon_fire"; }
                    else if (ModCards.Of(c.Kind) != null) icon = ModCardIcon(c);
                    else if (c.Kind == CardKind.GrenadeShot) icon = "nr_icon_grenade";
                    else icon = "nr_icon_fire";
                    return true;
                case IntentKind.WindUp:
                case IntentKind.Unleash:
                    icon = ModCards.Of(c.Kind) != null ? ModCardIcon(c) : UltimateIcon(c.Kind); color = Ui.Bad;
                    if (u.Intent.Kind == IntentKind.WindUp) num = Loc.T("nightrun.card.head_next");
                    return true;
                case IntentKind.Flee: icon = "nr_icon_move"; color = Ui.Bad; return true;
                case IntentKind.Truce: icon = "nr_icon_trade"; return true;
                case IntentKind.Shutter: icon = "nr_icon_switch"; return true;

                case IntentKind.Lever: icon = Art.Get("nr_icon_lever") != null ? "nr_icon_lever" : "nr_icon_switch"; num = Loc.T("nightrun.card.head_next"); return true;

                case IntentKind.OpenDoor: icon = "nr_icon_switch"; return true;
                case IntentKind.Push: icon = "nr_icon_move"; num = "+" + _b.Cfg.LedgerPushCells; return true;
                case IntentKind.Charge: icon = "nr_icon_charge"; return true;
                case IntentKind.Sweep: icon = "nr_icon_sweep"; return true;

                case IntentKind.Relocate: icon = "nr_icon_move"; return true;
                case IntentKind.TipShelf: icon = "nr_icon_move"; icon2 = "nr_icon_charge"; color = Ui.Bad; return true;
            }
            return false;
        }


        private static float NumWidth(string s, float font)
        {
            float w = 0f;



            foreach (char ch in s) w += ch == '×' ? font * 0.85f : ch > 255 && !(ch >= 0x400 && ch <= 0x52F) ? font * 1.06f : font * 0.62f;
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




        private static bool CardWalks(Unit u, CardDef c)
        {
            IntentKind k = u.Intent.Kind;
            return k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Snatch || k == IntentKind.Reposition || k == IntentKind.Flee || k == IntentKind.Shutter
                || (c != null && (((k == IntentKind.WindUp || k == IntentKind.Unleash) && c.Move > 0) || c.Kind == CardKind.Pounce))
                || (c != null && c.Kind == CardKind.GrenadeShot && GrenadeWalks(u));
        }

        private static bool GrenadeWalks(Unit u)
        {
            bool fires;
            return _b.SeekGrenade(u, TargetPos(u), out fires) != u.Pos;
        }





        private const char CardTipMark = '\u0001';

        private static string CardHeadTip(Unit u) { return CardTipMark + u.Id.ToString(); }

        private const string CardCyanHex = "#8ABFBB";





        internal static List<string> CardTags(Unit u, CardDef c)
        {
            var t = new List<string>();
            if (c.IsGun && Battle.GunHasRounds(u)) t.Add(Loc.T("nightrun.card.tag_gun"));
            else if (c.Kind == CardKind.ScavJunk || c.Kind == CardKind.GunFlash || c.Kind == CardKind.CartelPowder) t.Add(Loc.T("nightrun.card.tag_throw"));
            else if (ModCards.Of(c.Kind) != null && ModCards.Of(c.Kind).Shaped) { if (c.Mode != CardMode.Zone) t.Add(Loc.T("nightrun.card.tag_zone")); }
            else if (c.Attacks && (_b.CardDamage(u) > 0 || u.Def.Theirs != null && c.Damage > 0)) t.Add(Loc.T("nightrun.card.tag_melee"));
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
            int mv = _b.CardMove(u);
            if (CardWalks(u, c) && mv > 0) parts.Add(Loc.T("nightrun.card.move", mv));
            int blow = parts.Count;
            bool grenade = false;
            if (c.IsGun && Battle.GunHasRounds(u))
            {
                ShotPreview v = _b.PreviewEnemyShot(u);
                grenade = v.Grenade;
                int n, dmg = _b.EnemyShotShown(u, c, out n);
                if (grenade) parts.Add(v.Chance <= 0 ? Loc.T("nightrun.card.grenade_miss")
                    : c.Kind == CardKind.GrenadeShot ? Loc.T("nightrun.card.damage", dmg) : Loc.T("nightrun.card.damage_grenade", dmg));
                else if (n > 1) { parts.Add(Loc.TN("nightrun.card.shots", n, n)); parts.Add(Loc.T("nightrun.card.per_shot", dmg)); }
                else parts.Add(Loc.T("nightrun.card.damage", dmg));
            }
            else
            {
                int dmg = _b.CardShownDamage(u);
                if (dmg > 0) parts.Add(Loc.T("nightrun.card.damage", dmg));
            }
            if (!grenade && c.HitBonus != 0) parts.Add(Loc.T("nightrun.card.hit", (c.HitBonus > 0 ? "+" : "") + c.HitBonus));
            if (_b.AttackBroken(u)) for (int i = blow; i < parts.Count; i++) parts[i] = Struck(parts[i]);

            for (int i = 0; i < parts.Count; i++) parts[i] = "<nobr>" + parts[i] + "</nobr>";
            return string.Join(Loc.T("nightrun.card.sep"), parts.ToArray());
        }


        private static string FleeTip(Unit u)
        {
            return Loc.T(_b.HasExit && _b.FleeDoor(u) == _b.Exit ? "nightrun.card.tip_flee_exit" : "nightrun.card.tip_flee");
        }


        private static string Now(Unit u, string key) { return u.Intent.Kind == IntentKind.Unleash ? key + "_now" : key; }


        private static string StabText(Unit t, int rings)
        {
            return IsMate(t) ? Whom(t, "nightrun.card.fx_stab", rings) : Loc.TN("nightrun.card.fx_stab", rings, rings);
        }


        private static string BlastText(Unit u)
        {
            return Whom(_b.TargetFor(u), "nightrun.card.fx_blast", _b.ConeShownDegOf(u.Gun.Weapon), u.Gun.Weapon.RangeMax);
        }


        internal static List<string> CardEffects(Unit u, CardDef c)
        {
            var f = new List<string>();
            RulesConfig cfg = _b.Cfg;
            Unit to = _b.TargetFor(u);
            switch (c.Kind)
            {
                case CardKind.Sweep: case CardKind.CartelSweep: f.Add(Loc.T("nightrun.card.fx_sweep")); break;
                case CardKind.RatCharge: case CardKind.MeatCharge: f.Add(Loc.T("nightrun.card.fx_charge")); break;
                case CardKind.GrenadeShot: f.Add(Loc.T("nightrun.card.fx_grenade", _b.CardGrenadeSide)); break;
                case CardKind.Spray: f.Add(Whom(to, "nightrun.card.fx_spray", _b.CardSprayDeg, cfg.CardSprayCells)); break;

                case CardKind.ShotgunBlast: f.Add(BlastText(u)); break;
                case CardKind.ShotgunDouble:
                    f.Add(BlastText(u));
                    f.Add(Loc.T("nightrun.card.fx_double", Mathf.Max(1, c.Shots)));
                    break;
                case CardKind.Stab: f.Add(StabText(to, cfg.CardStabRings)); break;
                case CardKind.CartelShutter: f.Add(Loc.T("nightrun.card.fx_shutter")); break;
                case CardKind.CartelLever: f.Add(Loc.T("nightrun.card.fx_lever")); break;
                case CardKind.CartelOpen: f.Add(Loc.T("nightrun.card.fx_open")); break;
                case CardKind.Relocate: f.Add(Loc.T("nightrun.card.fx_relocate", cfg.RelocateCells)); break;
                case CardKind.Walk: f.Add(Loc.T("nightrun.card.fx_walk")); break;
                case CardKind.CaptainReckon: f.Add(Whom(to, "nightrun.card.fx_reckon")); f.Add(Whom(to, "nightrun.card.fx_reckon_void")); break;
                case CardKind.ShelfTip: f.Add(Whom(to, "nightrun.card.fx_shelf_tip", cfg.ShelfTipPain, _b.ShelfTipStunTurns)); break;
                case CardKind.CartelPush: f.Add(Loc.T("nightrun.card.fx_push_order", cfg.LedgerPushCells)); break;
                case CardKind.ScavTruce: f.Add(Loc.T("nightrun.card.tip_truce")); break;
                case CardKind.Flee: f.Add(FleeTip(u)); break;
                case CardKind.CartelGunDrug: f.Add(Whom(to, Now(u, "nightrun.card.tip_follow"))); break;
                case CardKind.Snatch:
                {
                    int item = _b.StealTarget(_b.TargetFor(u));
                    if (item >= 0) f.Add(Loc.T("nightrun.card.tip_steal", ItemKinds.Name((ItemKind)item)));
                    break;
                }
            }
            ModCardEffects(c, f);
            HardEffects(u, c, f);
            HardGunEffects(u, c, f);
            NormalEffects(u, c, f);
            if (c.Opens > 1) f.Add(c.StepBetween > 0 ? Loc.T("nightrun.card.fx_run_gun", c.StepBetween) : Loc.T("nightrun.card.fx_opens", c.Opens));
            if (c.Mode == CardMode.Lock || c.Kind == CardKind.MeatCrush || c.Kind == CardKind.CartelDrug || (c.Kind == CardKind.CartelBinge && !c.IsGun)) f.Add(Loc.T("nightrun.card.tip_no_cone"));
            if ((c.Fx & CardFx.Push) != 0) f.Add((c.Fx & CardFx.Crash) != 0 ? Whom(to, "nightrun.card.fx_pry", cfg.PryCrashPain) : Whom(to, "nightrun.card.fx_push"));
            if ((c.Fx & CardFx.Hobble) != 0) f.Add(Whom(to, "nightrun.card.fx_hobble", cfg.CardHobbleCells));
            if ((c.Fx & CardFx.Guard) != 0) f.Add(Loc.T("nightrun.card.fx_guard", cfg.CardGuardCut));
            if ((c.Fx & CardFx.Rally) != 0) f.Add(Loc.T("nightrun.card.fx_rally"));
            if ((c.Fx & CardFx.Numb) != 0) f.Add(Loc.T("nightrun.card.fx_numb", cfg.CardNumbRounds, cfg.CardNumbCut));
            if ((c.Fx & CardFx.Bleed) != 0) f.Add(Loc.T("nightrun.card.fx_bleed"));
            return f;
        }


        private static bool CardReaches(Unit u, CardDef c) { return CardReaches(u, c, _b.TargetFor(u)); }


        private static bool CardReaches(Unit u, CardDef c, Unit t)
        {
            switch (u.Intent.Kind)
            {
                case IntentKind.WindUp: return FollowsYou(c) || _b.WindUpCells(u).Contains(t.Pos);
                case IntentKind.Snatch:
                {
                    bool reaches;
                    _b.CardLanding(u, t.Pos, out reaches);
                    return reaches && _b.StealTarget(t) >= 0;
                }
            }
            return _b.CardHitsAt(u, t.Pos);
        }


        private static string CardVerdict(Unit u, CardDef c)
        {
            string s = CardReachText(u, c), why = AimWhy(u);
            return s == "" || why == null ? s : s + "\n" + Gray(why);
        }

        private static string CardReachText(Unit u, CardDef c)
        {
            if (_b.AttackBroken(u) && _b.IntentHarms(u)) return Gray(Loc.T("nightrun.card.attack_broken"));
            Unit t = VerdictOn(u);
            bool reach = CardReaches(u, c, t);
            switch (u.Intent.Kind)
            {
                case IntentKind.WindUp:
                    if (FollowsYou(c)) return "";
                    return reach ? Red(Whom(t, "nightrun.card.tip_next_hits")) : Gray(Whom(t, "nightrun.card.tip_next_safe"));
                case IntentKind.Snatch: return reach ? Red(Whom(t, "nightrun.card.tip_steal_reach")) : Gray(Whom(t, "nightrun.card.tip_safe"));
                case IntentKind.Flee: case IntentKind.Truce: case IntentKind.Shutter: case IntentKind.Lever: case IntentKind.Call: case IntentKind.OpenDoor: case IntentKind.Push: case IntentKind.Relocate: return "";
                case IntentKind.TipShelf: return _b.IntentCells(u).Contains(t.Pos) ? Red(Whom(t, "nightrun.card.tip_hits")) : Gray(Whom(t, "nightrun.card.tip_safe"));
                case IntentKind.Wait: if (c.Kind == CardKind.Hesitate) return ""; break;
            }
            return reach ? Red(Whom(t, "nightrun.card.tip_hits")) : Gray(Whom(t, "nightrun.card.tip_safe"));
        }

        private static string Gray(string s) { return "<color=" + TipGray + ">" + s + "</color>"; }

        private static string Struck(string s) { return Gray("<s>" + s + "</s>"); }
        private static string Red(string s) { return "<color=#D14742>" + s + "</color>"; }


        private static string CardBody(Unit u, CardDef c)
        {
            string name = CardName(u, c.Kind);
            if (_b.TakesYourThings(u)) name = "<color=" + HdGrabNameHex + ">" + name + "</color>";
            string body = "<b><size=17>" + name + "</size></b>";
            List<string> tags = CardTags(u, c);
            if (tags.Count > 0) body += "  <color=" + CardCyanHex + ">" + string.Join(" ", tags.ToArray()) + "</color>";
            string nums = CardNumbers(u, c);
            if (nums != "") body += "\n<color=" + CardCyanHex + ">" + nums + "</color>";
            foreach (string f in CardEffects(u, c)) body += "\n" + f;
            return body;
        }


        internal static string DevCardText(Unit u)
        {
            CardDef c = _b == null || u == null ? null : _b.CurrentCard(u);
            return c == null ? "" : CardBody(u, c) + "\n" + CardVerdict(u, c);
        }






        private static bool CardTipBox(string tip, float cx, float top)
        {
            if (string.IsNullOrEmpty(tip) || tip[0] != CardTipMark) return false;
            using var was = PlayScreen.Before();
            Unit u = null;
            int id;
            if (_b != null && int.TryParse(tip.Substring(1), out id))
                foreach (Unit v in _b.Units) if (v.Id == id) { u = v; break; }
            Rect r;
            if (u != null && CaptainShows(u) && u.Intent.Card == CardKind.None) { CaptainBox(u, cx, top); return true; }
            CardDef c = u != null ? _b.CurrentCard(u) : null;
            if (c == null) { DevStatusTip = null; return true; }
            CardBox(_tipLayer, u, c, cx, top, false, 0f, out r);
            return true;
        }





        private static void CardBox(RectTransform layer, Unit u, CardDef c, float cx, float top, bool below, float belowY, out Rect drawn)
        {
            string icon = null, icon2 = null, num = "", tag = "";
            Color col = Ui.Warn;
            CardHead(u, ref icon, ref icon2, ref num, ref col, ref tag);
            bool grab = _b.TakesYourThings(u);
            if (grab) col = Color.white;
            string body = CardBody(u, c), verdict = CardVerdict(u, c);
            if (CaptainShows(u))
            {
                if (verdict != "") body += "\n" + verdict;
                verdict = string.Join("\n", CaptainCounterLines(u).ToArray());
            }
            SmallCard(layer, icon, icon2, col, grab, body, verdict, cx, top, below, belowY, out drawn);
        }


        private static void SmallCard(RectTransform _tipLayer, string icon, string icon2, Color col, bool grab, string body, string verdict, float cx, float top, bool below, float belowY, out Rect drawn)
        {
            const float w = 300f, pad = 8f, size = 14f, box = 66f, gap = 8f, line2 = 6f;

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
            else if (y < VTop + 2f) y = top + Mathf.Round(OnCell * 0.30f) + 4f;
            drawn = new Rect(x, y, w, h);
            Ui.Box(_tipLayer, x, y, w, h, Ui.Panel);
            Ui.Frame(_tipLayer, x, y, w, h, grab ? 4f : 2f, grab ? HdGrab : Ui.Cyan);

            Ui.Box(_tipLayer, x + pad, y + pad, box, box, grab ? HdGrab : Ui.PanelDark);
            Ui.Frame(_tipLayer, x + pad, y + pad, box, box, 1f, grab ? HdGrabEdge : Ui.CyanDim);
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


        private static string CardThreatLabel(Unit su, string name, ShotPreview? his, ShotTaken taken)
        {
            CardDef c = _b.CurrentCard(su);
            string card = c != null ? CardName(su, c.Kind) : "";
            if (c != null && c.IsGun && his.HasValue)
            {
                ShotPreview ev = his.Value;
                if (c.Kind != CardKind.GrenadeShot && Battle.ShotReady(ev))
                {
                    if (ev.Grenade) { if (ev.Chance > 0) card = Loc.T("nightrun.battle.name_grenade", card); }
                    else if (taken.All) card = Loc.T("nightrun.battle.name_taken", card, Name(taken.Id.Value));
                    else card = Shown.T("nightrun.battle.name_pct", card, Shown.A(ShownItem.Hit, ev.Chance, tag: "his", on: su.Id));
                }
            }
            return Loc.T("nightrun.card.mp_threat", name, card);
        }

    }
}
