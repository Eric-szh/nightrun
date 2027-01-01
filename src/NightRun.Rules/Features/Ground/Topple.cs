using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;





    internal sealed class Topple
    {

        public int Cells = 2, Pain, Stun, Ap = 1;

        public bool Hit = true;

        public string Into = GroundKinds.CoverId;

        public string IntoWide = null;

        public string[] IntoTall = null;


        internal static Topple Shelf(Battle b) { return new Topple { Pain = b.Cfg.ShelfTipPain, Stun = b.Cfg.ShelfTipStun, Ap = b.Cfg.CostOther, Hit = false }; }


        internal void ShelfFacing(Pos d)
        {
            string way = d.X > 0 ? "e" : d.X < 0 ? "w" : d.Y > 0 ? "s" : "n";
            Into = "nightrun:shelf_fallen_" + way;
            IntoWide = d.X != 0 ? "nightrun:shelf_wide_" + way : null;
            IntoTall = d.Y != 0 ? new[] { "nightrun:shelf_up_" + way, "nightrun:shelf_low_" + way } : null;
        }
    }


    public static class ToppleRules
    {

        internal static Topple ToppleAt(this Battle b, Pos c)
        {
            if (b.IsShelf(c)) return Topple.Shelf(b);
            PoolsState.Pool? on = PoolsState.Thing(b, c);
            return on != null ? on.Value.Kind.Topple : null;
        }

        private static bool CanFallOn(Battle b, Pos c)
        {
            if (!b.Grid.InBounds(c)) return false;
            Terrain t = b.Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void) return false;
            PoolsState.Pool? on = t == Terrain.HalfCover ? PoolsState.Thing(b, c) : null;
            return on == null || !on.Value.Kind.Solid;
        }





        public static bool TipCells(this Battle b, Pos stand, Pos c, out List<Pos> cells)
        {
            cells = new List<Pos>();
            Topple t = b.ToppleAt(c);
            var d = new Pos(c.X - stand.X, c.Y - stand.Y);
            if (t == null || Math.Abs(d.X) + Math.Abs(d.Y) != 1) return false;
            Pos at = c + d;
            for (int i = 0; i < t.Cells && CanFallOn(b, at); i++, at = at + d) cells.Add(at);
            return cells.Count > 0;
        }


        internal static void TipDown(this Battle b, Unit by, Pos c, List<Pos> cells)
        {
            if (by.IsAlly) Packs.Stir(b);
            Topple t = b.ToppleAt(c);
            PoolsState.Pool? thing = null;
            bool shelf = b.IsShelf(c);
            if (shelf) { t.ShelfFacing(new Pos(cells[0].X - c.X, cells[0].Y - c.Y)); b.ShelfGone(c); thing = GroundPlay.Fresh(GroundKinds.Find(b, t.Into)); }
            else thing = b.TakeToppled(c);
            List<Unit> hit = b.TipHits(cells);

            if (shelf && thing != null) b.LayToppled(thing.Value, t, cells);
            b.Emit(EventType.ShelfTipped, by.Id, hit.Count, hit.Count, c, cells[0]);
            if (thing != null && !shelf) b.NameGround(thing.Value.KindId);
            foreach (Unit v in hit) b.ResolveAttack(AttackSpecs.Shelf(b, by, v, t));
            if (thing != null && !shelf) { b.LayToppled(thing.Value, t, cells); b.Tape?.Retake(b); }
            b.MakeNoise(4, c, NoiseKind.Thud, b.AnyoneCalmNear(c));
            if (by.IsAlly) foreach (Unit v in hit) if (!v.IsAlly && !v.Down) b.OnPlayerAttacked(v, by);
        }


        internal static List<Unit> TipHits(this Battle b, List<Pos> cells)
        {
            var hit = new List<Unit>();
            foreach (Pos c in cells) { Unit v = b.UnitAt(c); if (v != null && !v.Down && !hit.Contains(v)) hit.Add(v); }
            return hit;
        }


        internal static Pos PushedFrom(Pos from, Pos c)
        {
            int dx = c.X - from.X, dy = c.Y - from.Y;
            return Math.Abs(dx) >= Math.Abs(dy) ? new Pos(c.X - Math.Sign(dx), c.Y) : new Pos(c.X, c.Y - Math.Sign(dy));
        }
    }
}
