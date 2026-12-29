using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.BoardPiece>;
    using static NightRun.Rules.FieldRead;





    public sealed class BoardKind
    {

        public static readonly BoardKind Turret = new BoardKind("turret", TurretParts.TurretId, TurretParts.GridW, TurretParts.GridH);
        private static readonly BoardKind[] All = { Turret };
        internal static BoardKind Of(string id) { return Array.Find(All, b => b.Id == id); }


        public const int MostPiece = 5;

        public readonly string Id, Item;
        public readonly int W, H;
        private BoardKind(string id, string item, int w, int h) { Id = id; Item = item; W = w; H = h; }

        public bool Base(Pos c) { return c.X >= 0 && c.Y >= 0 && c.X < W && c.Y < H; }
        private bool Room(Pos c) { return c.X >= -MostPiece && c.Y >= -MostPiece && c.X < W + MostPiece && c.Y < H + MostPiece; }


        private HashSet<Pos> Taken(List<BoardPlaced> on)
        {
            var l = new HashSet<Pos>();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) l.Add(new Pos(x, y));
            if (on != null) foreach (BoardPlaced p in on) l.UnionWith(p.Cells);
            return l;
        }


        public Pos Origin(List<BoardPlaced> on)
        {
            int x = 0, y = 0;
            foreach (BoardPlaced p in on) foreach (Pos c in p.Cells) { x = Math.Max(x, -c.X); y = Math.Max(y, -c.Y); }
            return new Pos(x, y);
        }


        public List<Pos> Cells(List<BoardPlaced> on)
        {
            Pos at = Origin(on);
            var l = new List<Pos>();
            foreach (Pos c in Taken(on)) l.Add(new Pos(c.X + at.X, c.Y + at.Y));
            return l;
        }


        public bool Fits(List<BoardPlaced> on, Pos[] cells)
        {
            HashSet<Pos> all = Taken(on), joined = Taken(null);
            foreach (Pos c in cells) if (!Room(c) || all.Contains(c)) return false;
            List<Pos[]> left = on.ConvertAll(p => p.Cells);
            left.Add(cells);
            while (left.Count > 0)
            {
                int i = left.FindIndex(p => Array.Exists(p, c => joined.Contains(new Pos(c.X - 1, c.Y)) || joined.Contains(new Pos(c.X + 1, c.Y)) || joined.Contains(new Pos(c.X, c.Y - 1)) || joined.Contains(new Pos(c.X, c.Y + 1))));
                if (i < 0) return false;
                joined.UnionWith(left[i]);
                left.RemoveAt(i);
            }
            return true;
        }


        public static string Shape(List<Pos> cells, out int width)
        {
            Pos size = BoardPiece.Span(cells);
            int w = size.X;
            var s = new char[w * size.Y];
            for (int i = 0; i < s.Length; i++) s[i] = cells.Contains(new Pos(i % w, i / w)) ? '0' : '1';
            width = w;
            return new string(s);
        }


        public BoardPiece[] Pieces() { return Array.FindAll(ModRegistry.Now.BoardPieces, p => p.Board == this); }

        public BoardPiece Piece(string id) { return Array.Find(Pieces(), p => p.Id == id); }
    }


    public sealed class BoardPlaced
    {
        public readonly string Id;

        public readonly Pos[] Cells;
        public BoardPlaced(string id, Pos[] cells) { Id = id; Cells = cells; }


        public static string Write(List<BoardPlaced> on)
        {
            return string.Join("|", on.ConvertAll(p => p.Id + "@" + string.Join(" ", Array.ConvertAll(p.Cells, c => c.X + "," + c.Y))).ToArray());
        }


        public static List<BoardPlaced> Read(string tag)
        {
            var l = new List<BoardPlaced>();
            foreach (string one in (tag ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int at = one.LastIndexOf('@');
                var cells = new List<Pos>();
                foreach (string c in one.Substring(at + 1).Split(' '))
                {
                    string[] xy = c.Split(',');
                    int x, y;
                    if (xy.Length == 2 && int.TryParse(xy[0], out x) && int.TryParse(xy[1], out y)) cells.Add(new Pos(x, y));
                }
                if (at > 0 && cells.Count > 0) l.Add(new BoardPlaced(one.Substring(0, at), cells.ToArray()));
            }
            return l;
        }
    }


    public sealed class BoardPiece
    {
        internal readonly string Source, Name;
        public string Id { get { return Source + ":" + Name; } }
        internal string What { get { return Source + " 的扩展 " + Name; } }
        internal BoardKind Board;

        public string Text;

        public Pos[] Cells;


        public static Pos Span(IEnumerable<Pos> cells)
        {
            int w = 0, h = 0;
            foreach (Pos c in cells) { w = Math.Max(w, c.X + 1); h = Math.Max(h, c.Y + 1); }
            return new Pos(w, h);
        }


        public static Pos[] Turned(Pos[] cells) { return Corner(Array.ConvertAll(cells, c => new Pos(-c.Y, c.X))); }

        public static Pos[] Flipped(Pos[] cells) { return Corner(Array.ConvertAll(cells, c => new Pos(-c.X, c.Y))); }

        public static Pos[] Corner(Pos[] cells)
        {
            int x = int.MaxValue, y = int.MaxValue;
            foreach (Pos c in cells) { x = Math.Min(x, c.X); y = Math.Min(y, c.Y); }
            return Array.ConvertAll(cells, c => new Pos(c.X - x, c.Y - y));
        }

        private BoardPiece(string source, string name) { Source = source; Name = name; }


        private static readonly FieldTable<BoardPiece> Table = new FieldTable<BoardPiece>(
            Must("board", "哪一种盘；turret 是炮塔的零件盘，原来 3×3", "Which board; turret is the turret's part board: 3x3 at first", (d, v) => (d.Board = BoardKind.Of(v as string)) == null ? "没有这种盘，只有 turret" : null),
            Must("name", "名字，字表键", "Name, a localization key", (d, v) => Text(v, s => d.Text = s)),
            Must("cells", "什么形状：一串 { x, y }，1 到 5 格，从 0 数起，不用连着；接在哪、怎么转由玩家定", "Its shape: a list of 1 to 5 { x, y } counted from 0, not necessarily connected; the player decides where it goes and how it is turned", (d, v) => Shape(d, v)));

        private static string Shape(BoardPiece d, object v)
        {
            var many = v is string || v is IDictionary ? null : v as IEnumerable;
            var l = new List<Pos>();
            if (many != null)
                foreach (object o in many)
                {
                    int x = -1, y = -1;
                    string bad = TurretPartFields.Ints(o, new[] { "x", "y" }, (k, n) => { if (k == "x") x = n; else y = n; });
                    if (bad != null || x < 0 || y < 0) return "一格要写成 { x, y }";
                    var c = new Pos(x, y);
                    if (!l.Contains(c)) l.Add(c);
                }
            if (l.Count == 0 || l.Count > BoardKind.MostPiece) return "要一串 { x, y }，1 到 " + BoardKind.MostPiece + " 格";
            d.Cells = Corner(l.ToArray());
            return null;
        }

        internal static Dictionary<string, string> Help() { return Table.Help(); }


        internal static BoardPiece Read(string source, string name, Row row)
        {
            var d = new BoardPiece(source, name);
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }
    }
}
