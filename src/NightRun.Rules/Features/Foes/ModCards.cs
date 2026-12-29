using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.CardFields.Draft>;
    using static NightRun.Rules.FieldRead;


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
        internal sealed class Draft
        {
            public readonly ModCard Card = new ModCard();
            public CardLeave Leave;
            public readonly List<string> Bad = new List<string>(), Notes = new List<string>();
            public bool Aimed;
            public FieldLog Log;
            public void Drop(string at, string why) { Log.Drop(at, why); }
        }

        private static readonly string[] Aims = { "chase", "square", "cone", "line", "ring" };
        private static readonly CardAim[] AimKinds = { CardAim.Chase, CardAim.Square, CardAim.Cone, CardAim.Line, CardAim.Ring };

        private static readonly FieldTable<Draft> Table = new FieldTable<Draft>(
            Must("source", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v, at) => { }),
            Must("name", "卡名，字表键", "Card name, a localization key", (d, v) => Text(v, s => d.Card.NameKey = s, false)),
            Must("desc", "指着头顶图标时小卡上的那句说明，字表键", "The line on the card shown when you point at his icon, a localization key", (d, v) => Text(v, s => d.Card.DescKey = s, false)),
            Must("aim", "打哪里：chase 走过来打一下；square 你亮牌时站的那格为中心一块；cone 朝你一个扇形；line 朝你一条直线；ring 他身边一圈。后四种的格子亮牌时定死", "What it hits: chase walks up and hits once; square is centred on the cell you stood on when the card was shown; cone and line point at you; ring is around him. The last four lock their cells when shown", (d, v) =>
            {
                return Pick(v, Aims, AimKinds, x => { d.Card.Aim = x; d.Aimed = true; });
            }),
            Num("reach", "几格远，1 到 12；除了 chase 都要写", "Range in cells, 1 to 12; required for everything except chase", 1, 12, (d, n) => d.Card.Reach = n),
            Num("size", "square 从中心往外几格，0 到 3，不写是 1", "square: cells out from the centre, 0 to 3, default 1", 0, 3, (d, n) => d.Card.Size = n),
            Num("angle", "cone 左右各几度，15 到 90，不写是 30", "cone: degrees to each side, 15 to 90, default 30", 15, 90, (d, n) => d.Card.HalfDeg = n),
            Flag("windup", "写 true：亮出来蓄一回合，下回合才打；chase 不能写", "true: shown and charged for a turn, lands on the next; not for chase", (d, b) => d.Card.WindUp = b),
            Flag("strike", "写 false：不直接打人，只留下 leave、只叫你的 card_played 函数；chase 不能写", "false: does not hit, only leaves its area and calls your card_played function; not for chase", (d, b) => d.Card.Strike = b),
            Num("bleed", "打中流血的几率，百分数；不写照他自己的", "Chance that a hit causes bleeding, in percent; defaults to his own", 0, 100, (d, n) => d.Card.Bleed = n),
            Num("pain", "打中另加几点疼，0 到 99，护甲挡不掉，穿重甲的减半", "Extra pain on a hit, 0 to 99; armor does not stop it, but heavy armor halves it", 0, 99, (d, n) => d.Card.Pain = n),
            Flag("push", "写 true：打中把你推开一格", "true: a hit pushes you back one cell", (d, b) => d.Card.Push = b),
            Opt("leave", "在地上留一片，里面写什么另有一张表；chase 只留在打中的人脚下", "Leaves an area on the ground, its own fields are listed separately; chase leaves it only under whoever it hits", ReadLeave));

        private static readonly FieldTable<Draft> Leaves = new FieldTable<Draft>(
            Num("rounds", "留几个回合末，1 到 10，必填", "How many round ends it lasts, 1 to 10, required", 1, 10, (d, n) => d.Leave.Rounds = n),
            Num("damage", "走进一格、回合末站在上面，各掉几点血，0 到 99", "HP lost for each cell you step into, and again at the end of a round spent on it, 0 to 99", 0, 99, (d, n) => d.Leave.Damage = n),
            Num("pain", "同时加几点疼，0 到 99", "Pain added at the same times, 0 to 99", 0, 99, (d, n) => d.Leave.Pain = n),
            Opt("name", "叫什么，字表键，必填", "Its name, a localization key, required", (d, v) => Text(v, s => d.Leave.NameKey = s, false)),
            Opt("color", "地上的颜色，写成 \"#7FBF3F\"", "Colour on the ground, as \"#7FBF3F\"", (d, v) =>
            {
                int rgb = GroundKind.Rgb(v as string);
                if (rgb < 0) return "要写成 #7FBF3F 这样";
                d.Leave.Color = rgb;
                return null;
            }));

        private static AuthorField<Draft> Num(string name, string zh, string en, int min, int max, Action<Draft, int> put)
        {
            return Opt(name, zh, en, (d, v, at) => d.Log.Int(at, v, min, max, n => put(d, n)));
        }


        public static Dictionary<string, string> Help()
        {
            Dictionary<string, string> d = Table.Help();
            Leaves.Tell(d, "leave.");
            return d;
        }


        internal static ModCard Read(string id, Dictionary<string, object> row, List<string> bad, List<string> notes)
        {
            var d = new Draft();
            ModCard c = d.Card;
            c.Id = id;
            object src;
            c.Source = row.TryGetValue("source", out src) ? src as string : null;
            d.Log = FieldLog.List(c.Source, d.Bad, d.Notes);
            Table.Read(d, row, d.Log);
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

        private static void ReadLeave(Draft d, object v, string at)
        {
            var row = v as Dictionary<string, object>;
            if (row == null) { d.Drop(at, "要一张表" + FieldLog.Got(v)); return; }
            var l = d.Leave = new CardLeave();
            FieldLog log = FieldLog.List(d.Card.Source, d.Bad, d.Notes);
            log.Nulls = true;
            log.Unknown = (where, x) => where + "：没有这一项，不管它";
            Leaves.Read(d, row, log, "leave.");
            if (l.Rounds == 0 || l.NameKey == null || l.Damage == 0 && l.Pain == 0) d.Drop(at, "rounds、name 都要写，damage、pain 至少一样大于 0"); else d.Card.Leave = l;
        }
    }
}
