using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{

    public enum CardAim { Chase, Square, Cone, Line, Ring }


    public sealed class CardLeave
    {
        public int Rounds, Damage, Pain;
        public string NameKey;

        public int Color = 0x7FBF3F;
    }


    public sealed class ModCard
    {
        public string Id, Source, Print, NameKey, DescKey;
        public CardKind Kind;
        public CardAim Aim;
        public int Reach, Size = 1, HalfDeg = 30, Pain;

        public bool WindUp;

        public bool Strike = true;
        public bool Push;
        public int? Bleed;
        public CardLeave Leave;

        internal FoeCard Row;


        public bool Shaped { get { return Aim != CardAim.Chase; } }

        internal void Bind(CardKind kind)
        {
            Kind = kind;
            Row = new FoeCard(Id, kind)
            {
                MoveBy = Shaped ? (int?)null : 0, DamageBy = Strike ? 0 : (int?)null,
                Basis = new CardDef { Kind = kind, Mode = WindUp ? CardMode.Ultimate : Shaped ? CardMode.Zone : CardMode.Semi, Fx = Push ? CardFx.Push : CardFx.None, OnePoint = !Shaped }
            };
        }


        public List<Pos> Cells(Battle b, Pos from, Pos at)
        {
            var list = new List<Pos>();
            if (Aim == CardAim.Line)
            {
                double dx = at.X - from.X, dy = at.Y - from.Y, len = Math.Max(Math.Abs(dx), Math.Abs(dy));
                for (int i = 1; len > 0 && i <= Reach; i++)
                {
                    var c = new Pos(from.X + (int)Math.Round(dx * i / len, MidpointRounding.AwayFromZero), from.Y + (int)Math.Round(dy * i / len, MidpointRounding.AwayFromZero));
                    if (!b.Grid.Walkable(c) || !b.Grid.LineOfSight(from, c, b.ClosedDoorAt)) break;
                    list.Add(c);
                }
                return list;
            }
            Pos center = Aim == CardAim.Square ? at : from;
            int r = Aim == CardAim.Square ? Size : Reach;
            for (int y = center.Y - r; y <= center.Y + r; y++)
                for (int x = center.X - r; x <= center.X + r; x++)
                {
                    var c = new Pos(x, y);
                    if (c == from || !b.Grid.Walkable(c) || b.ClosedDoorAt(c)) continue;
                    if (Aim == CardAim.Cone && !Battle.InCone(from, at, c, HalfDeg)) continue;
                    if (c == center || b.Grid.LineOfSight(center, c, b.ClosedDoorAt)) list.Add(c);
                }
            return list;
        }
    }


    public static class ModCards
    {
        public const int First = 1000;
        private static Dictionary<CardKind, ModCard> _now = new Dictionary<CardKind, ModCard>();
        private static readonly Dictionary<string, CardKind> _kinds = new Dictionary<string, CardKind>(StringComparer.Ordinal);

        internal static CardKind KindFor(string id)
        {
            CardKind k;
            if (!_kinds.TryGetValue(id, out k)) _kinds[id] = k = (CardKind)(First + _kinds.Count);
            return k;
        }


        public static ModCard Of(CardKind k)
        {
            ModCard c;
            return (int)k >= First && _now.TryGetValue(k, out c) ? c : null;
        }

        public static ModCard ById(string id)
        {
            CardKind k;
            return id != null && _kinds.TryGetValue(id, out k) ? Of(k) : null;
        }

        internal static void Replace(IEnumerable<ModCard> cards)
        {
            var d = new Dictionary<CardKind, ModCard>();
            foreach (ModCard c in cards) d[c.Kind] = c;
            _now = d;
        }
    }


    public static class CardFields
    {
        private sealed class Field { public string Name, Zh, En; public bool Must; public Action<Draft, object> Read; }
        private sealed class Draft
        {
            public readonly ModCard Card = new ModCard();
            public readonly List<string> Bad = new List<string>(), Notes = new List<string>();
            public bool Aimed, WroteWindUp, WroteStrike;
            public void Drop(string f, string why) { Notes.Add(f + "：" + why + "，这一栏不算"); }
        }

        private static readonly string[] Aims = { "chase", "square", "cone", "line", "ring" };

        private static readonly Field[] All =
        {
            Must("source", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v) => { }),
            Must("name", "卡名，字表键", "Card name, a localization key", (d, v) => Text(d, "name", v, true, s => d.Card.NameKey = s)),
            Must("desc", "指着头顶图标时小卡上的那句说明，字表键", "The line on the card shown when you point at his icon, a localization key", (d, v) => Text(d, "desc", v, true, s => d.Card.DescKey = s)),
            Must("aim", "打哪里：chase 走过来打一下；square 你亮牌时站的那格为中心一块；cone 朝你一个扇形；line 朝你一条直线；ring 他身边一圈。后四种的格子亮牌时定死", "What it hits: chase walks up and hits once; square is centred on the cell you stood on when the card was shown; cone and line point at you; ring is around him. The last four lock their cells when shown", (d, v) =>
            {
                int i = v is string ? Array.IndexOf(Aims, (string)v) : -1;
                if (i < 0) d.Bad.Add("aim：只收 " + string.Join("、", Aims) + "，给的是 " + SiteFields.Show(v)); else { d.Card.Aim = (CardAim)i; d.Aimed = true; }
            }),
            Opt("reach", "几格远，1 到 12；除了 chase 都要写", "Range in cells, 1 to 12; required for everything except chase", (d, v) => Int(d, "reach", v, 1, 12, n => d.Card.Reach = n)),
            Opt("size", "square 从中心往外几格，0 到 3，不写是 1", "square: cells out from the centre, 0 to 3, default 1", (d, v) => Int(d, "size", v, 0, 3, n => d.Card.Size = n)),
            Opt("angle", "cone 左右各几度，15 到 90，不写是 30", "cone: degrees to each side, 15 to 90, default 30", (d, v) => Int(d, "angle", v, 15, 90, n => d.Card.HalfDeg = n)),
            Opt("windup", "写 true：亮出来蓄一回合，下回合才打；chase 不能写", "true: shown and charged for a turn, lands on the next; not for chase", (d, v) => Flag(d, "windup", v, b => d.Card.WindUp = b)),
            Opt("strike", "写 false：不直接打人，只留下 leave、只叫你的 card_played 函数；chase 不能写", "false: does not hit, only leaves its area and calls your card_played function; not for chase", (d, v) => Flag(d, "strike", v, b => d.Card.Strike = b)),
            Opt("bleed", "打中流血的几率，百分数；不写照他自己的", "Chance that a hit causes bleeding, in percent; defaults to his own", (d, v) => Int(d, "bleed", v, 0, 100, n => d.Card.Bleed = n)),
            Opt("pain", "打中另加几点疼，0 到 99，护甲挡不掉，穿重甲的减半", "Extra pain on a hit, 0 to 99; armor does not stop it, but heavy armor halves it", (d, v) => Int(d, "pain", v, 0, 99, n => d.Card.Pain = n)),
            Opt("push", "写 true：打中把你推开一格", "true: a hit pushes you back one cell", (d, v) => Flag(d, "push", v, b => d.Card.Push = b)),
            Opt("leave", "在地上留一片，里面写什么另有一张表；chase 只留在打中的人脚下", "Leaves an area on the ground, its own fields are listed separately; chase leaves it only under whoever it hits", ReadLeave),
        };

        private static readonly Field[] Leaves =
        {
            Opt("rounds", "留几个回合末，1 到 10，必填", "How many round ends it lasts, 1 to 10, required", null),
            Opt("damage", "走进一格、回合末站在上面，各掉几点血，0 到 99", "HP lost for each cell you step into, and again at the end of a round spent on it, 0 to 99", null),
            Opt("pain", "同时加几点疼，0 到 99", "Pain added at the same times, 0 to 99", null),
            Opt("name", "叫什么，字表键，必填", "Its name, a localization key, required", null),
            Opt("color", "地上的颜色，写成 \"#7FBF3F\"", "Colour on the ground, as \"#7FBF3F\"", null),
        };

        private static Field Must(string n, string zh, string en, Action<Draft, object> r) { return new Field { Name = n, Zh = zh, En = en, Must = true, Read = r }; }
        private static Field Opt(string n, string zh, string en, Action<Draft, object> r) { return new Field { Name = n, Zh = zh, En = en, Read = r }; }


        public static Dictionary<string, string> Help()
        {
            var d = new Dictionary<string, string>();
            foreach (Field f in All) d[f.Name] = (f.Must ? "（必填）" : "") + f.Zh + " | " + (f.Must ? "(required) " : "") + f.En;
            foreach (Field f in Leaves) d["leave." + f.Name] = f.Zh + " | " + f.En;
            return d;
        }


        internal static ModCard Read(string id, Dictionary<string, object> row, List<string> bad, List<string> notes)
        {
            var d = new Draft();
            ModCard c = d.Card;
            c.Id = id;
            foreach (string k in row.Keys) if (Array.Find(All, x => x.Name == k) == null) d.Notes.Add(k + "：没有这一栏，不管它");
            foreach (Field x in All)
            {
                object v;
                if (row.TryGetValue(x.Name, out v) && v != null) x.Read(d, v);
                else if (x.Must) d.Bad.Add(x.Name + "：必填，没写");
            }
            object src;
            c.Source = row.TryGetValue("source", out src) ? src as string : null;
            if (d.Aimed && c.Shaped && c.Reach == 0) d.Bad.Add("reach：" + Aims[(int)c.Aim] + " 要写几格远，1 到 12");
            if (d.Aimed && !c.Shaped)
            {
                if (c.WindUp) { d.Drop("windup", "chase 不能蓄力"); c.WindUp = false; }
                if (!c.Strike) { d.Drop("strike", "chase 一定打人"); c.Strike = true; }
            }
            if (!c.Strike)
            {
                if (c.Pain > 0 || c.Push || c.Bleed != null) d.Notes.Add("pain、push、bleed：strike 是 false，打不中人，写了没用");
                c.Pain = 0; c.Push = false; c.Bleed = null;
                if (c.Leave == null) d.Notes.Add("strike 是 false、又没有 leave：除了你的 card_played 函数，这张卡什么都不做");
            }
            bad.AddRange(d.Bad);
            notes.AddRange(d.Notes);
            if (d.Bad.Count > 0) return null;
            c.Bind(ModCards.KindFor(id));
            var sb = new StringBuilder();
            SiteFields.Print(sb, row);
            c.Print = sb.ToString();
            return c;
        }

        private static void ReadLeave(Draft d, object v)
        {
            var row = v as Dictionary<string, object>;
            if (row == null) { d.Drop("leave", "要一张表，给的是 " + SiteFields.Show(v)); return; }
            var l = new CardLeave();
            foreach (KeyValuePair<string, object> kv in row)
                switch (kv.Key)
                {
                    case "rounds": Int(d, "leave.rounds", kv.Value, 1, 10, n => l.Rounds = n); break;
                    case "damage": Int(d, "leave.damage", kv.Value, 0, 99, n => l.Damage = n); break;
                    case "pain": Int(d, "leave.pain", kv.Value, 0, 99, n => l.Pain = n); break;
                    case "name": Text(d, "leave.name", kv.Value, false, s => l.NameKey = s); break;
                    case "color":
                    {
                        var s = kv.Value as string;
                        int rgb;
                        if (s != null && s.Length == 7 && s[0] == '#' && int.TryParse(s.Substring(1), System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out rgb)) l.Color = rgb;
                        else d.Drop("leave.color", "要写成 #7FBF3F 这样，给的是 " + SiteFields.Show(kv.Value));
                        break;
                    }
                    default: d.Notes.Add("leave." + kv.Key + "：没有这一项，不管它"); break;
                }
            if (l.Rounds == 0 || l.NameKey == null || l.Damage == 0 && l.Pain == 0) d.Drop("leave", "rounds、name 都要写，damage、pain 至少一样大于 0"); else d.Card.Leave = l;
        }

        private static void Text(Draft d, string f, object v, bool must, Action<string> put)
        {
            var s = v as string;
            if (s != null && s.Trim().Length > 0) { put(s); return; }
            string why = "要一个不空的字符串，给的是 " + SiteFields.Show(v);
            if (must) d.Bad.Add(f + "：" + why); else d.Drop(f, why);
        }

        private static void Flag(Draft d, string f, object v, Action<bool> put) { if (v is bool) put((bool)v); else d.Drop(f, "要 true 或 false，给的是 " + SiteFields.Show(v)); }

        private static void Int(Draft d, string f, object v, int min, int max, Action<int> put)
        {
            if (!(v is int) && !(v is long)) { d.Drop(f, "要整数，给的是 " + SiteFields.Show(v)); return; }
            long n = v is int ? (int)v : (long)v;
            if (n < min || n > max) { d.Drop(f, "要 " + min + " 到 " + max + "，给的是 " + n); return; }
            put((int)n);
        }
    }
}
