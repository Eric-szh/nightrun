using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class CoverFinds
    {

        public readonly List<int> Cells = new List<int>(), Rolls = new List<int>();
        public readonly List<List<BoxItem>> Goods = new List<List<BoxItem>>();

        internal List<int> Open;


        internal static List<int> CoverCells(RoomLayout layout)
        {
            var l = new List<int>();
            if (layout == null || layout.Map == null) return l;
            for (int y = 0; y < layout.Map.Length; y++)
                for (int x = 0; x < layout.Map[y].Length; x++)
                    if (layout.Map[y][x] == 'h') l.Add(y * layout.Map[y].Length + x);
            if (layout.Ground == null) return l;
            var second = new HashSet<Pos>();
            foreach (GroundSpot s in layout.Ground)
            {
                GroundKind k = GroundKinds.Find(ModRegistry.Now, s.Kind);
                if (k == null || k.Form != GroundForm.Cover || second.Contains(s.Pos)) continue;
                if (k.Width > 1) second.Add(new Pos(s.Pos.X + 1, s.Pos.Y));
                l.Add(s.Pos.Y * layout.Map[0].Length + s.Pos.X);
            }
            return l;
        }


        public int[] Enter(int pct)
        {
            if (Open == null)
            {
                Open = new List<int>();
                for (int i = 0; i < Rolls.Count; i++) if (Rolls[i] < pct) Open.Add(i);
            }
            return Open.ConvertAll(i => Cells[i]).ToArray();
        }


        public void Fill(RouteNode n, Battle b)
        {
            foreach (Container c in b.Containers)
            {
                if (!c.Cover) continue;
                if (n.Boxes == null) n.Boxes = new List<List<BoxItem>>();
                if (c.Id < n.Boxes.Count) continue;
                while (n.Boxes.Count < c.Id) n.Boxes.Add(new List<BoxItem>());
                n.Boxes.Add(Goods[Cells.IndexOf(c.At)].ConvertAll(x => x.Clone()));
            }
        }


        public static void Forget(RouteNode n, Battle b)
        {
            if (n.Boxes == null) return;
            foreach (Container c in b.Containers)
                if (c.Cover && c.Absent && c.Id < n.Boxes.Count) n.Boxes[c.Id].Clear();
        }
    }

    public sealed partial class Battle
    {

        public Container ContainerAt(Pos c)
        {
            foreach (Container k in Containers) if (!k.Cover && k.Pos == c) return k;
            foreach (Container k in Containers) if (k.Cover && !k.Emptied && CellsOf(k).Contains(c)) return k;
            return null;
        }


        public List<Pos> CellsOf(Container k) { return k.Cover ? PoolsState.Span(this, k.Pos) : new List<Pos> { k.Pos }; }


        private void RecallContainers(RoomMemory mem)
        {
            if (mem == null) return;
            foreach (Container c in Containers) if (mem.SearchedContainers.Contains(c.Id)) { c.Searched = true; c.CardLocked = false; }
            foreach (Container c in Containers) if (mem.EmptiedContainers.Contains(c.Id)) c.Emptied = true;
        }


        private void CoverSearchStart(int[] cells, RoomMemory mem)
        {
            if (cells == null) return;
            foreach (int at in cells)
            {
                Pos p = Grid.At(at);
                PoolsState.Pool? on = PoolsState.Thing(this, p);
                bool cover = on != null ? on.Value.Kind.Form == GroundForm.Cover : Grid.Get(p) == Terrain.HalfCover;
                if (Containers.Exists(k => k.Pos == p)) continue;
                Containers.Add(new Container { Id = Containers.Count, Pos = p, At = at, Cover = true });
                if (!cover) CoverGone(p);
            }
            RecallContainers(mem);
        }


        internal void CoverGone(Pos c)
        {
            foreach (Container k in Containers)
                if (k.Cover && k.Pos == c) { k.Pos = new Pos(-99, -99); k.Searched = k.Emptied = k.Absent = true; }
        }
    }
}
