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


        internal static Topple Shelf(Battle b) { return new Topple { Pain = b.Cfg.ShelfTipPain, Stun = b.Cfg.ShelfTipStun, Ap = b.Cfg.CostOther, Hit = false, Into = null }; }


        internal static Topple Read(string source, Row row, Action<string> say)
        {
            var t = new Topple();
            foreach (KeyValuePair<string, object> kv in row)
            {
                int? n = ModRegistry.Whole(kv.Value);
                bool ok = n != null;
                switch (kv.Key)
                {
                    case "cells": if (ok) t.Cells = ModRegistry.Keep(n.Value, 1, 3, "topple.cells", say); break;
                    case "pain": if (ok) t.Pain = ModRegistry.Keep(n.Value, 0, 100, "topple.pain", say); break;
                    case "stun": if (ok) t.Stun = ModRegistry.Keep(n.Value, 0, 3, "topple.stun", say); break;
                    case "ap": if (ok) t.Ap = ModRegistry.Keep(n.Value, 0, 9, "topple.ap", say); break;
                    case "hit": ok = kv.Value is bool; if (ok) t.Hit = (bool)kv.Value; break;
                    case "into": ok = kv.Value is string; if (ok) t.Into = GroundKinds.FullId(source, (string)kv.Value); break;
                    case "into_wide": ok = kv.Value is string; if (ok) t.IntoWide = GroundKinds.FullId(source, (string)kv.Value); break;
                    default: say("topple 没有 " + kv.Key + " 这一栏，不看它"); ok = true; break;
                }
                if (!ok) say("topple." + kv.Key + " 写错了，当没写");
            }
            return t;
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
            if (t.Into == null) b.ShelfDown(c); else thing = b.TakeToppled(c);
            List<Unit> hit = b.TipHits(cells);
            b.Emit(EventType.ShelfTipped, by.Id, hit.Count, hit.Count, c, cells[0]);
            if (thing != null) b.NameGround(thing.Value.KindId);
            foreach (Unit v in hit) b.ResolveAttack(AttackSpecs.Shelf(b, by, v, t));
            if (thing != null) b.LayToppled(thing.Value, t, cells);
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
