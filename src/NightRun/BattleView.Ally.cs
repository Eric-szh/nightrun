using System.Collections.Generic;
using System.Text;
using TMPro;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static partial class BattleView
    {

        private static bool AllyHit(BattleEvent e)
        {
            return Battle.IsComrade(_b.Find(e.UnitId), _b.Find(e.TargetId));
        }


        private static bool IsMate(Unit u) { return u != null && u.IsAlly && u.Id != Battle.HeroId; }




        private static string AllyName(Unit u)
        {
            AllyDef d = AllyRules.Of(_b, u);
            return Loc.T(d != null ? d.NameKey : "nightrun.battle.unit_ally");
        }


        private sealed class AllyLook { public string Picture, Tag; public List<string> Rows; }
        private static readonly Dictionary<int, AllyLook> _allyLook = new Dictionary<int, AllyLook>();
        private static int _allyLookFor = -1;
        private static Battle _allyLookOn;


        private static void AllyLooksClear() { _allyLook.Clear(); }

        private static AllyLook LookOf(Unit u)
        {
            if (_allyLookFor != PlayScreen.Version || _allyLookOn != _b) { AllyLooksClear(); _allyLookFor = PlayScreen.Version; _allyLookOn = _b; }
            AllyLook l;
            if (_allyLook.TryGetValue(u.Id, out l)) return l;
            l = new AllyLook { Rows = new List<string>() };
            AllyDef d = AllyRules.Of(_b, u);
            if (d != null)
            {

                l.Picture = AllyArt(d, AllyRules.Picture(_b, u)) ?? AllyArt(d, d.Icon);
                AllyText head = AllyRules.Head(_b, u);
                if (head != null) l.Tag = Loc.T(head.Key, head.Args);
                AllyText plan = AllyRules.Plan(u);
                if (plan != null) l.Tag = Loc.T(plan.Key, plan.Args) + (string.IsNullOrEmpty(l.Tag) ? "" : "　" + l.Tag);
                foreach (AllyText t in AllyRules.Tip(_b, u)) l.Rows.Add(Loc.T(t.Key, t.Args));
                string traits = RatPackItem.CountText(_b.Guns.Mods.Traits, t => RatTraitBattle.CountOf(_b, u, t));
                if (traits != null) l.Rows.Add(traits);
            }
            return _allyLook[u.Id] = l;
        }




        private static int PinnedLeft(Unit u) { PinnedState s = u.State<PinnedState>(); return s != null ? s.Left : 0; }

        private static string StruggleText(Unit u) { return Loc.TN("nightrun.battle.intent_struggle", PinnedLeft(u), PinnedLeft(u)); }


        private static void PinnedFeet(RectTransform obj, Unit u, float px, float py)
        {
            PinnedState s = u.State<PinnedState>();
            if (s == null || s.By.Count == 0) return;
            AllyDef d = AllyRules.Of(_b, _b.Find(s.By[0]));
            string key = (d != null ? AllyArt(d, d.PinPicture) : null) ?? "nr_pinned_feet";
            Sprite(obj, key, px, py, false, NativeScale(key));
        }

        private static string AllyArt(AllyDef d, string key)
        {
            if (key == null) return null;
            Sprite s = Art.Get(key);
            if (_picturesTold.Add(key))
            {
                if (s == null) ProbeLog.Line("[友方登记] " + d.Id + "：没有 " + key + " 这张图");
                else if (s.rect.width > 288f || s.rect.height > 354f) ProbeLog.Line("[友方登记] " + d.Id + "：图 " + key + " 是 " + s.rect.width + "×" + s.rect.height + "，超过 288×354，会盖住旁边的格子");
            }
            return s != null ? key : null;
        }


        private static int MateNo(Unit u)
        {
            int n = 0;
            foreach (Unit o in _b.Units)
            {
                if (IsMate(o)) n++;
                if (o == u) break;
            }
            return n;
        }


        private static string AllyDesc(Unit u)
        {
            AllyDef d = AllyRules.Of(_b, u);
            AllyText t = AllyRules.Desc(_b, u);
            return t != null ? ModText.Of(d.Source, t) : null;
        }


        private static string AllyPicture(Unit u) { return LookOf(u).Picture; }


        private static List<string> AllyRows(Unit u) { return new List<string>(LookOf(u).Rows); }


        private static string MateDownWord(Unit u)
        {
            AllyDef d = AllyRules.Of(_b, u);
            AllyText t = AllyRules.DownHead(_b, u);
            return t != null ? ModText.Of(d.Source, t) : null;
        }


        private static string AllyTag(Unit u) { return LookOf(u).Tag; }


        private static Unit MateAt(Pos c)
        {
            foreach (Unit u in _b.Units) if (IsMate(u) && !u.Down && u.Pos == c) return u;
            return null;
        }


        private static string AllyTip(Unit u)
        {
            var rows = new List<string> { TwoEnds(Sized(Bold(Name(u.Id)), 18), Lb(Loc.T("nightrun.battle.et_hp")) + Sized(Bold(u.Hp + "/" + u.MaxHp), 15)) };
            string desc = AllyDesc(u);
            if (desc != null) rows.Add(Small(desc));
            if (u != _b.Player && SquadAt(u.Pos) == u) rows.Add(Lb(Loc.T("nightrun.battle.tip_control")));
            AllyPack pack = AllyItems.PackOf(_b, u);
            var more = new List<string>();
            if (pack != null) more.AddRange(TurretItem.TreeRows(pack.Item, pack.Marks));
            more.AddRange(AllyRows(u));
            foreach (StatusEntry e in StatusList.Ours(_b, u))
            {
                if (e.Key == "chase" || e.Key == "cold" && !u.FeelsPain) continue;

                string line = e.Tip.Split('\n')[0];
                more.Add(line.StartsWith(e.Name, System.StringComparison.Ordinal) ? Lb(e.Name) + line.Substring(e.Name.Length) : Lb(e.Name) + " " + line);
            }
            if (more.Count > 0) { rows.Add(Rule); rows.AddRange(more); }
            return TableTip + string.Join("\n", rows.ToArray());
        }




        private static string OursSig()
        {
            var sb = new StringBuilder();
            foreach (Unit u in _b.Units) if (u.IsAlly) sb.Append(u.Id).Append(u.Down ? 'x' : '@').Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append(';');
            return sb.Append(AimSig()).ToString();
        }


        private static bool OursAt(Pos c)
        {
            foreach (Unit u in _b.Units) if (u.IsAlly && u.Pos == c && (!u.Down || u.Id == Battle.HeroId)) return true;
            return false;
        }


        private static Pos TargetPos(Unit u) { return _b.TargetFor(u).Pos; }




        private static Unit VerdictOn(Unit u)
        {
            Unit t = _b.TargetFor(u), you = _b.Hero;
            return t == you || !AlsoReaches(u, you) ? t : you;
        }


        private static bool AlsoReaches(Unit u, Unit o)
        {
            CardDef c = _b.CurrentCard(u);
            if (c == null || o.Down || FollowsYou(c)) return false;
            switch (u.Intent.Kind)
            {
                case IntentKind.TipShelf: case IntentKind.Sweep: return _b.IntentCells(u).Contains(o.Pos);
                case IntentKind.WindUp: case IntentKind.Unleash: case IntentKind.Zone: case IntentKind.Charge: case IntentKind.Throw:
                    return CardReaches(u, c, o);
            }
            return false;
        }


        private static void AddAlsoReached(Unit u, HashSet<Pos> cells)
        {
            Unit t = _b.TargetFor(u);
            foreach (Unit o in _b.Units) if (o.IsAlly && o != t && AlsoReaches(u, o)) cells.Add(o.Pos);
        }


        private static List<string> AlsoYou(Unit u, List<string> rows)
        {
            if (rows.Count > 0 && VerdictOn(u) != _b.TargetFor(u)) rows.Add(Red(Loc.T("nightrun.card.tip_hits")));
            return rows;
        }


        private static string Whom(Unit t, string key)
        {
            return IsMate(t) ? Loc.T(key + "_ally", Name(t.Id)) : Loc.T(key);
        }


        private static string Whom(Unit t, string key, params object[] args)
        {
            if (!IsMate(t)) return Loc.T(key, args);
            var all = new List<object>(args) { Name(t.Id) };
            return Loc.T(key + "_ally", all.ToArray());
        }


        private static string MateLine(BattleEvent e, string line)
        {
            if (string.IsNullOrEmpty(line) || e.Type == EventType.Pierced || !IsMate(_b.Find(e.UnitId))) return line;
            string who = Name(e.UnitId);
            return line.Contains(who) ? line : Loc.T("nightrun.log.dosed", who, line);
        }




        private static WeaponSpec ShooterGun(int id)
        {
            Unit u = _b.Find(id);
            if (u == null) return null;
            if (u == _b.Player) return ShotGun();
            return u.IsAlly ? MateGun(u, _reactGunHand) : u.Gun != null ? u.Gun.Weapon : null;
        }


        private static WeaponSpec MateGun(Unit u, int hand)
        {
            foreach (int h in new[] { hand, 1, 0 })
            {
                WeaponSpec w = h >= 0 ? _b.WeaponInHand(u, h) : null;
                if (w != null && w.IsGun) return w;
            }
            return u.Gun != null ? u.Gun.Weapon : null;
        }


        private static WeaponClass StrikerClass(int id, int hand)
        {
            Unit u = _b.Find(id);
            if (u == null || u == _b.Player) return PlayerMeleeClass(hand);
            return FigureActs.MeleeClass(h => _b.WeaponInHand(u, h), int.MaxValue, hand, 1, 0);
        }




        private static void DrawMateBars(RectTransform over, Unit u, HeadRow.Stack s)
        {
            DrawArmorBar(over, u, s.Armor);
            HpUi hp = DrawHpBar(over, u, s.Bar);
            hp.Fill.color = MeHpColor(Mathf.Max(0, ShownHp(u)) * 100 / Mathf.Max(1, u.MaxHp));
            AskSquad();
            int most;
            if (SquadOn && (most = ApBarOf(u.Id)) > 0) DrawApPips(over, s.Bar.X, s.Bar.Y + s.Bar.H + 1f, s.Bar.W, 4f, u.AP, most);
            string tag = AllyTag(u);
            if (string.IsNullOrEmpty(tag)) return;
            Ui.Box(over, s.Acts.X, s.Acts.Y, s.Acts.W, s.Acts.H, HdPlate);
            TextMeshProUGUI t = HdText(over, s.Acts.X, s.Acts.Y, s.Acts.W, s.Acts.H, ActFont * HdK, TextAlignmentOptions.Center, Color.white, tag.Replace('\n', ' '));
            t.enableAutoSizing = true;
            t.fontSizeMin = 11f * HdK; t.fontSizeMax = ActFont * HdK;
            t.overflowMode = TextOverflowModes.Ellipsis;
        }


        private static Color MeHpColor(int hp)
        {
            return hp <= 30 ? MachineryStyle.PROGRESS_FILL_DANGER : hp <= 60 ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL;
        }

#if !NR_RELEASE

        internal static string DevNameOf(int id) { return Name(id); }

        internal static string DevLineOf(BattleEvent e) { return MateLine(e, Describe(e)); }

        internal static string DevAllyPicture(Unit u) { return AllyPicture(u) ?? ""; }
        internal static string DevAllyTag(Unit u) { return AllyTag(u) ?? ""; }
        internal static string DevMeHpText { get { return _meHp.Num != null ? _meHp.Num.text : ""; } }
#endif
    }
}
