using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;





    internal static class GroundPlay
    {

        private const int MostCovers = 12, MostItems = 20, MostPatches = 60, MostGroundRounds = 99;


        private const int RoomsOwn = -1, Nobody = -2;


        internal static bool Halts(this Battle b, Unit u) { return u.Down || u.StunTurns > 0 || b.PainStuck(u); }


        internal static bool HasGroundItem(this Battle b, Pos c) { return PoolsState.Thing(b, c) != null; }




        private static string CannotLay(Battle b, GroundKind k, Pos c)
        {
            List<PoolsState.Pool> all = PoolsState.All(b), laid = all.FindAll(p => p.Owner != RoomsOwn);
            List<Pos> cells = k.CellsAt(c);
            if (cells.Exists(q => !CellFree(b, k.Form, q, all))) return "cell";
            if (k.Form == GroundForm.Patch) return laid.FindAll(p => p.Kind.Form == GroundForm.Patch && p.Pos != c).Count >= MostPatches ? "limit" : null;
            if (laid.FindAll(p => p.Kind.Form != GroundForm.Patch && p.Kind.Solid == k.Solid).Count >= (k.Solid ? MostCovers : MostItems)) return "limit";
            return k.Solid && (cells.Exists(q => OnBeat(b, q)) || BlocksWay(b, cells)) ? "blocked" : null;
        }

        private static bool CellFree(Battle b, GroundForm form, Pos c, List<PoolsState.Pool> all)
        {
            if (!b.Grid.InBounds(c) || !b.Grid.Walkable(c) || b.ClosedDoorAt(c) || b.AlarmBlocks(c)) return false;
            if (form == GroundForm.Patch) return true;

            return !(b.Units.Exists(u => !u.Escaped && u.Pos == c) || b.Doors.Exists(d => d.Pos == c) || b.Holes.Exists(o => o.Pos == c)
                || b.Doorway(c) || b.HasBackDoor && c == b.BackDoor
                || b.TrapAt(c) != null || b.FoeTrapAt(c) != null || all.Exists(p => p.Covers(c) && p.Kind.Form != GroundForm.Patch));
        }


        private static bool OnBeat(Battle b, Pos c)
        {
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                if (u.CheckLoop != null && Array.IndexOf(u.CheckLoop, c) >= 0) return true;
                for (int i = 0; u.Patrol != null && i < u.Patrol.Length; i++)
                {
                    Pos from = u.Patrol[i], to = u.Patrol[(i + 1) % u.Patrol.Length];
                    bool between = c.X >= Math.Min(from.X, to.X) && c.X <= Math.Max(from.X, to.X) && c.Y >= Math.Min(from.Y, to.Y) && c.Y <= Math.Max(from.Y, to.Y);
                    if (between && (from.X == to.X || from.Y == to.Y)) return true;
                }
            }
            return false;
        }


        private static bool BlocksWay(Battle b, List<Pos> cells)
        {
            if (cells.Count == 1) return BlocksWay(b, b.Grid, cells[0]);
            foreach (bool back in new[] { false, true })
            {
                var order = new List<Pos>(cells);
                if (back) order.Reverse();
                Grid g = b.Grid.Copy();
                bool shut = false;
                foreach (Pos c in order) { shut |= BlocksWay(b, g, c); g.Set(c, Terrain.HalfCover); }
                if (!shut) return false;
            }
            return true;
        }

        private static bool BlocksWay(Battle b, Grid g, Pos c)
        {
            var boxes = new List<Pos>();
            foreach (Container k in b.Containers) if (!k.Cover && b.Grid.InBounds(k.Pos)) boxes.Add(k.Pos);
            foreach (Machine m in b.Machines) boxes.Add(m.Pos);
            foreach (ShutterSwitch s in b.Switches) boxes.Add(s.Pos);
            string why;
            return !Alarms.KeepsPaths(g, c, q => b.Doors.Exists(d => d.Pos == q), boxes, g.Count, out why);
        }


        private static void SetTerrain(this Battle b, PoolsState.Pool p, Terrain t) { foreach (Pos c in p.Cells) b.SetTerrain(c, t); }


        internal static void SetTerrain(this Battle b, Pos c, Terrain t)
        {
            Grid g = b.Grid.Copy();
            g.Set(c, t);
            b.Grid = g;
        }


        internal static Dictionary<Pos, Terrain> GroundCovers(this Battle b)
        {
            var l = new Dictionary<Pos, Terrain>();
            foreach (PoolsState.Pool p in PoolsState.All(b)) if (p.Kind.Solid) foreach (Pos c in p.Cells) l[c] = p.Kind.Stands;
            return l;
        }


        internal static void GroundRelay(this Battle b, Dictionary<Pos, Terrain> was)
        {
            Dictionary<Pos, Terrain> now = b.GroundCovers();
            foreach (KeyValuePair<Pos, Terrain> c in was) if (!now.ContainsKey(c.Key) && b.Grid.Get(c.Key) == c.Value) b.SetTerrain(c.Key, Terrain.Floor);
            foreach (KeyValuePair<Pos, Terrain> c in now) if (b.Grid.Get(c.Key) != c.Value) b.SetTerrain(c.Key, c.Value);
        }



        private static Row NotLaid(string why) { return new Row(3) { { "ok", false }, { "why", why }, { "things", new Row[0] } }; }


        internal static Row LayGround(this Battle b, Row a, Unit who, string source)
        {
            if (b.IsOver) return NotLaid("over");
            object v;
            string id = a.TryGetValue("kind", out v) ? v as string : null;
            if (id != null) id = GroundKinds.FullId(source, id);
            GroundKind k = id == null || id == GroundKinds.CardPatch.Id ? null : GroundKinds.Find(b, id);
            if (k == null) { ModRegistry.Say(source, "lay 的 kind 没登记过：" + id); return NotLaid("kind"); }

            var cells = new List<Pos>();
            Pos c;
            if (a.TryGetValue("cells", out v) && v is IEnumerable)
            {
                foreach (object o in (IEnumerable)v) if (UnitCalls.RoomCell(b, o, out c)) cells.Add(c);
            }
            else if (UnitCalls.RoomCell(b, a.TryGetValue("cell", out v) ? v : a, out c)) cells.Add(c);

            Func<string, int, int, int, int> num = (key, none, lo, hi) => { object x; int? n = a.TryGetValue(key, out x) ? ModRegistry.Whole(x) : null; return n == null ? none : Math.Max(lo, Math.Min(hi, n.Value)); };
            var like = new PoolsState.Pool
            {
                KindId = k.Id, Kind = k, Source = source, Owner = who != null ? who.Id : Nobody,
                Left = num("rounds", 0, 1, MostGroundRounds), Damage = num("damage", k.Damage, 0, 9999), Pain = num("pain", k.Ache, 0, 9999), Radius = num("radius", k.Radius, 0, 2),
                Spare = a.TryGetValue("spare", out v) && GroundKind.SpareNo(v as string) > 0 ? GroundKind.SpareNo((string)v) : GroundKind.SpareNo(k.Spare),
                HpMax = k.Solid ? num("hp", k.Durability, 0, 9999) : 0,
                Leave = a.TryGetValue("leave", out v) && (v as string == "stay" || v as string == "gone") ? (v as string == "stay" ? 1 : 0) : (int)k.Leave,
                Look = a.TryGetValue("look", out v) ? v as string : null,
            };

            GroundKinds.HpRefused(k.Form, a.ContainsKey("hp"), why => ModRegistry.Say(source, why));

            var done = new List<Row>();
            string why = cells.Count == 0 ? "cell" : null;
            foreach (Pos at in cells)
            {
                string no = CannotLay(b, k, at);
                if (no != null) { why = why ?? no; continue; }
                PoolsState.Pool p0 = Put(b, like, at);
                EmitGround(b, EventType.GroundLaid, p0.Owner, p0);
                done.Add(new Row(3) { { "no", p0.No }, { "x", at.X }, { "y", at.Y } });
            }
            if (done.Count == 0) return NotLaid(why ?? "cell");
            b.NoUndo();
            return new Row(2) { { "ok", true }, { "things", done.ToArray() } };
        }


        private static PoolsState.Pool Put(Battle b, PoolsState.Pool like, Pos at)
        {
            List<PoolsState.Pool> all = PoolsState.All(b);

            if (like.Kind.Form != GroundForm.Item) all.RemoveAll(p => like.Kind.CellsAt(at).Contains(p.Pos) && p.Kind.Form == GroundForm.Patch);
            like.Pos = at;
            like.No = PoolsState.Issued(b) + 1;
            all.Add(like);
            PoolsState.Keep(b, all, like.No);
            if (like.Kind.Solid) b.SetTerrain(like, like.Kind.Stands);
            return like;
        }


        internal static PoolsState.Pool Fresh(GroundKind k)
        {
            return new PoolsState.Pool { KindId = k.Id, Kind = k, Source = k.Source, Owner = RoomsOwn, Damage = k.Damage, Pain = k.Ache, Radius = k.Radius, Spare = GroundKind.SpareNo(k.Spare), HpMax = k.Durability, Leave = (int)k.Leave };
        }


        internal static PoolsState.Pool TakeToppled(this Battle b, Pos c)
        {
            PoolsState.Pool p = PoolsState.Thing(b, c).Value;
            Remove(b, p);
            return p;
        }





        internal static void LayToppled(this Battle b, PoolsState.Pool was, Topple t, List<Pos> cells)
        {
            foreach (PoolsState.Pool p in ToppledPieces(b, was, t, cells)) { PoolsState.Pool piece = p; piece.Leave = was.Leave; Put(b, piece, p.Pos); }
            GroundCall(b, was.Kind.Gone, was, null, "toppled");
        }


        private static List<PoolsState.Pool> ToppledPieces(Battle b, PoolsState.Pool was, Topple t, List<Pos> cells)
        {
            var pieces = new List<PoolsState.Pool>();
            Battle trial = b.Clone(1);
            Func<GroundKind, Pos, bool> add = (k, at) =>
            {
                if (!CanToppleOnto(trial, k, at)) return false;
                Put(trial, Fresh(k), at);
                PoolsState.Pool p = Fresh(k);
                p.Pos = at;
                pieces.Add(p);
                return true;
            };
            GroundKind one = ToppledInto(b, was, "into", t.Into, 1), two = t.IntoWide != null ? ToppledInto(b, was, "into_wide", t.IntoWide, 2) : null;
            if (t.IntoTall != null && cells.Count == 2 && cells[0].X == cells[1].X)
            {
                GroundKind up = ToppledInto(b, was, "into_tall", t.IntoTall[0], 1), low = ToppledInto(b, was, "into_tall", t.IntoTall[1], 1);
                Pos top = cells[0].Y < cells[1].Y ? cells[0] : cells[1], bottom = cells[0].Y < cells[1].Y ? cells[1] : cells[0];
                Battle both = b.Clone(1);
                if (up != null && low != null && CanToppleOnto(both, up, top))
                {
                    Put(both, Fresh(up), top);
                    if (CanToppleOnto(both, low, bottom))
                    {
                        add(up, top);
                        add(low, bottom);
                        return pieces;
                    }
                }
            }
            for (int i = 0; i < cells.Count; i++)
            {
                bool pair = two != null && i + 1 < cells.Count && cells[i].Y == cells[i + 1].Y;
                if (pair && add(two, cells[i].X < cells[i + 1].X ? cells[i] : cells[i + 1])) i++;
                else if (one != null) add(one, cells[i]);
            }
            return pieces;
        }


        internal static List<PoolsState.Pool> ShelfPieces(this Battle b, Pos c, Pos d, List<Pos> cells)
        {
            Topple t = Topple.Shelf(b);
            t.ShelfFacing(d);
            Battle freed = b.Clone(1);
            freed.ShelfGone(c);
            return ToppledPieces(freed, default(PoolsState.Pool), t, cells);
        }


        private static GroundKind ToppledInto(Battle b, PoolsState.Pool was, string field, string id, int width)
        {
            GroundKind k = GroundKinds.Find(b, id);
            if (k != null && k.Width == width) return k;
            ModRegistry.Say(was.Source, "topple 的 " + field + (k == null ? " 没登记过：" : " 要占 " + width + " 格宽的：") + id);
            return null;
        }


        private static bool CanToppleOnto(Battle b, GroundKind k, Pos at)
        {
            string no = CannotLay(b, k, at);
            return no == null || no == "limit";
        }


        internal static Row CanLayGround(this Battle b, Row a, Unit who, string source)
        {
            Battle trial = b.Clone(1);
            Row r = trial.LayGround(a, who, source);
            var cells = new List<Row>();
            foreach (Row t in (Row[])r["things"])
                foreach (Pos c in PoolsState.Span(trial, new Pos((int)t["x"], (int)t["y"]))) cells.Add(new Row(2) { { "x", c.X }, { "y", c.Y } });
            var got = new Row(3) { { "ok", r["ok"] }, { "cells", cells.ToArray() } };
            object why;
            if (r.TryGetValue("why", out why)) got["why"] = why;
            return got;
        }


        internal static Row ListGround(this Battle b, string source)
        {
            var l = new List<Row>();
            foreach (PoolsState.Pool p in PoolsState.All(b))
                l.Add(new Row(8) { { "kind", p.KindId ?? GroundKinds.CardPatch.Id }, { "no", p.No }, { "x", p.Pos.X }, { "y", p.Pos.Y }, { "width", p.Kind.Width }, { "rounds", p.Left }, { "hp", p.Hp }, { "mine", p.Source == source } });
            return new Row(2) { { "ok", true }, { "things", l.ToArray() } };
        }


        internal static Row LiftGround(this Battle b, Row a, string source)
        {
            if (b.IsOver) return new Row(2) { { "ok", false }, { "why", "over" } };
            List<PoolsState.Pool> all = PoolsState.All(b);
            object v, n;
            PoolsState.Pool? hit = null;
            if (a.TryGetValue("thing", out v))
            {
                Row t = ModRegistry.Table(v);
                int? no = ModRegistry.Whole(t != null && t.TryGetValue("no", out n) ? n : v);
                foreach (PoolsState.Pool p in all) if (p.KindId != null && p.No == no) hit = p;
            }
            else
            {
                Pos c;
                if (UnitCalls.RoomCell(b, a.TryGetValue("cell", out v) ? v : a, out c))
                    foreach (PoolsState.Pool p in all) if (p.KindId != null && p.Covers(c) && (hit == null || p.Kind.Form != GroundForm.Patch)) hit = p;
            }
            if (hit == null) return new Row(2) { { "ok", false }, { "why", "thing" } };
            PoolsState.Pool h = hit.Value;
            if (h.Source != source) return new Row(2) { { "ok", false }, { "why", "owner" } };
            TakeGround(b, h, EventType.GroundLifted);
            b.NoUndo();
            GroundCall(b, h.Kind.Gone, h, null, "lifted");
            return new Row(3) { { "ok", true }, { "hp", h.Hp }, { "rounds", h.Left } };
        }


        private static void EmitGround(Battle b, EventType type, int unit, PoolsState.Pool p, int amount = -1)
        {
            b.Emit(type, unit >= 0 ? unit : Battle.RoomUnit, -1, amount >= 0 ? amount : p.No, p.Pos, p.Pos);
            b.NameGround(p.KindId);
        }


        internal static void NameGround(this Battle b, string kind)
        {
            if (!b.RecordEvents) return;
            BattleEvent e = b.Events[b.Events.Count - 1];
            e.Item = kind;
            b.Events[b.Events.Count - 1] = e;
        }

        private static void Remove(Battle b, PoolsState.Pool p)
        {
            List<PoolsState.Pool> all = PoolsState.All(b);
            all.RemoveAll(q => q.KindId != null && q.No == p.No);
            if (p.Kind.Form == GroundForm.Cover) b.CoverGone(p.Pos);
            PoolsState.Keep(b, all);
            if (p.Kind.Solid) b.SetTerrain(p, Terrain.Floor);
        }

        private static void TakeGround(Battle b, PoolsState.Pool p, EventType how)
        {
            Remove(b, p);
            EmitGround(b, how, p.Owner, p);
        }


        internal static bool GroundBroken(this Battle b, Pos c)
        {
            PoolsState.Pool? on = PoolsState.Thing(b, c);
            if (on == null || !on.Value.Kind.Solid) return false;
            TakeGround(b, on.Value, EventType.GroundGone);
            GroundCall(b, on.Value.Kind.Gone, on.Value, null, "broken");
            return true;
        }




        internal static PoolsState.Pool? Breakable(this Battle b, Pos c)
        {
            PoolsState.Pool? on = PoolsState.Thing(b, c);
            return on != null && on.Value.HpMax > 0 ? on : null;
        }



        internal static void CoverPinned(this Battle b, Pos c, int raw, int pct, Pos from)
        {
            PoolsState.Pool? on = raw > 0 ? b.Breakable(c) : null;
            if (on == null) return;
            List<PoolsState.Pool> all = PoolsState.All(b);
            int i = all.FindIndex(p => p.No == on.Value.No);
            PoolsState.Pool hit = all[i];
            hit.Pending += raw * pct;
            hit.From = from;
            all[i] = hit;
            PoolsState.Keep(b, all);
        }





        internal static List<PoolsState.Pool> CoverHold(this Battle b)
        {
            if (b.States.Get<PoolsState>() == null) return null;
            List<PoolsState.Pool> all = PoolsState.All(b);
            List<PoolsState.Pool> held = null;
            for (int i = 0; i < all.Count; i++)
            {
                PoolsState.Pool p = all[i];
                if (p.Pending <= 0) continue;
                if (held == null) held = new List<PoolsState.Pool>();
                held.Add(p);
                p.Pending = 0;
                all[i] = p;
            }
            if (held != null) PoolsState.Keep(b, all);
            return held;
        }


        internal static void CoverSettle(this Battle b, Unit by, List<PoolsState.Pool> held, bool heardAlready = false)
        {
            var fell = new List<KeyValuePair<Pos, int>>();
            if (b.States.Get<PoolsState>() == null) return;
            foreach (PoolsState.Pool was in PoolsState.All(b).FindAll(p => p.Pending > 0))
            {
                List<PoolsState.Pool> all = PoolsState.All(b);
                int i = all.FindIndex(p => p.No == was.No && p.Pos == was.Pos);
                if (i < 0) continue;
                PoolsState.Pool p0 = all[i];
                if (p0.Pending <= 0) continue;
                int dmg = Math.Max(1, p0.Pending / 100);
                p0.Pending = 0;
                p0.Hurt = Math.Min(p0.HpMax, p0.Hurt + dmg);
                all[i] = p0;
                PoolsState.Keep(b, all);
                EmitGround(b, EventType.GroundWorn, by != null ? by.Id : -1, p0, dmg);
                if (p0.Hp > 0) continue;
                if (p0.Kind.Topple != null) { b.KnockedOver(by, p0); continue; }
                b.GroundBroken(p0.Pos);
                fell.Add(new KeyValuePair<Pos, int>(p0.Pos, b.Cfg.ShutterPryRadius));
            }

            if (fell.Count > 0 && !heardAlready && !b.IsOver) b.QuietNoises(fell, NoiseKind.Thud, AlertSource.Bash);
            if (held == null) return;
            foreach (PoolsState.Pool h in held)
            {
                PoolsState.Pool? now = b.Breakable(h.Pos);
                if (now != null && now.Value.No == h.No) b.CoverPinned(h.Pos, h.Pending, 1, h.From);
            }
        }


        private static void KnockedOver(this Battle b, Unit by, PoolsState.Pool p)
        {
            List<Pos> cells;
            if (b.TipCells(ToppleRules.PushedFrom(p.From, p.Pos), p.Pos, out cells)) { b.TipDown(by, p.Pos, cells); return; }
            List<PoolsState.Pool> all = PoolsState.All(b);
            p.Hurt = 0;
            all[all.FindIndex(q => q.No == p.No)] = p;
            PoolsState.Keep(b, all);
        }


        internal static void CoverBlow(this Battle b, Unit by, Action hit, bool heardAlready = false)
        {
            var held = b.CoverHold();
            hit();
            b.CoverSettle(by, held, heardAlready);
        }


        internal static void CoversBlasted(this Battle b, Pos c, AmmoKind kind, int radius, Func<Pos, int, int> raw)
        {
            foreach (PoolsState.Pool p in PoolsState.All(b))
            {
                if (p.HpMax <= 0) continue;
                int most = 0, ring;
                foreach (Pos at in p.Cells) if (b.BlastReaches(kind, c, at, radius, out ring)) most = Math.Max(most, raw(at, ring));
                b.CoverPinned(p.Pos, most, 100, c);
            }
        }


        internal static void GroundEnded(this Battle b, PoolsState.Pool p, string why)
        {
            if (p.Kind.Solid) b.SetTerrain(p, Terrain.Floor);
            EmitGround(b, EventType.GroundGone, p.Owner, p);
            GroundCall(b, p.Kind.Gone, p, null, why);
        }







        internal static HashSet<Pos> HarmsKnownTo(this Battle b, Unit u)
        {
            if (b.FoeTraps.Count == 0 && b.States.Get<PoolsState>() == null) return null;
            List<Pos> all = PoolsState.All(b).FindAll(p => p.Kind.Avoid && p.Kind.Sides(u) && !p.Harmless(b, u) || u.IsAlly && p.Hurts(b, u)).ConvertAll(p => p.Pos);
            foreach (Trap t in b.FoeTraps) all.Add(t.Pos);
            return all.Count > 0 ? new HashSet<Pos>(all) : null;
        }

        internal static bool Shuns(this Battle b, Unit u) { return b.HarmsKnownTo(u) != null; }





        internal static HashSet<Pos> ShunnedBy(this Battle b, Unit u, params Pos[] to)
        {
            HashSet<Pos> harms = b.HarmsKnownTo(u);
            if (harms == null) return null;
            harms.Remove(u.Pos);
            List<Pos> way = b.Grid.LeastBad(u.Pos, c => Array.Exists(to, g => g == c || b.Grid.Adjacent(c, g)), q => b.ClosedDoorAt(q) || b.AlarmBlocks(q), harms, b.Grid.Count);
            if (way != null) harms.ExceptWith(way);
            return harms;
        }





        internal static Func<Pos, bool> WallsFor(this Battle b, Unit u, Func<Pos, bool> plain, params Pos[] to)
        {
            return Shunning(b, u, FearState.Walls(b, u, plain), to);
        }


        internal static Func<Pos, bool> WallsAt(this Battle b, Unit u, Pos you, Func<Pos, bool> plain)
        {
            return Shunning(b, u, FearState.Walls(b, u, plain, you), new Pos[0]);
        }

        private static Func<Pos, bool> Shunning(Battle b, Unit u, Func<Pos, bool> plain, Pos[] to)
        {
            if (!b.Shuns(u)) return plain;
            HashSet<Pos> shun = b.ShunnedBy(u, to.Length > 0 ? to : b.GoalsOf(u));
            return q => plain(q) || shun.Contains(q);
        }

        private static Pos[] GoalsOf(this Battle b, Unit u)
        {
            IntentKind k = u.Intent.Kind;
            return k == IntentKind.Flee ? b.WaysOut() : b.Alarm != null && (k == IntentKind.AlarmRun || k == IntentKind.AlarmPull) ? new[] { b.Alarm.Cell } : new[] { b.TargetFor(u).Pos };
        }




        internal static void GroundFromLayout(this Battle b, GroundSpot[] spots, bool solid)
        {
            if (spots == null) return;
            var second = new HashSet<Pos>();
            foreach (GroundSpot s in spots)
            {
                if (second.Contains(s.Pos)) continue;
                GroundKind k = GroundKinds.Find(b, s.Kind);
                if (k == null) { if (solid) ModRegistry.Say(s.Kind, "没登记过这种地上的东西，布局里的这一格不摆"); continue; }
                if (k.Solid != solid) continue;
                if (k.Width > 1)
                {
                    var next = new Pos(s.Pos.X + 1, s.Pos.Y);
                    if (!Array.Exists(spots, o => o.Pos == next && o.Kind == s.Kind)) { ModRegistry.Say(s.Kind, "布局里 (" + s.Pos.X + "," + s.Pos.Y + ") 这一格不摆：占两格的要左右连着写两个字"); continue; }
                    second.Add(next);
                }
                string no = CannotLay(b, k, s.Pos);
                if (no != null) { ModRegistry.Say(s.Kind, "布局里 (" + s.Pos.X + "," + s.Pos.Y + ") 这一格摆不下：" + no); continue; }
                PoolsState.Pool p = Fresh(k);
                p.Leave = (int)GroundLeave.Stay;
                Unit on = b.UnitAt(s.Pos);
                if (on == null || !p.Triggers(on)) Put(b, p, s.Pos);
            }
        }




        internal static void GroundStepped(this Battle b, BattleCtx c)
        {
            Unit u = c.U;
            if (u.Down || b.IsOver) return;
            bool calm = u.Mood == Mood.Unaware;
            c.Acted = true;
            StrodeState.Note(u);
            PoolsState.Burn(b, u, c.To);
            bool woke = calm && u.Mood != Mood.Unaware;
            if (!woke && !b.Halts(u) && !b.IsOver) return;
            if (b.Halts(u) && !u.Down) u.WaylayCut = b.Round;
            c.Cut = true;
        }


        internal static void PoolHurt(this Battle b, Unit t, PoolsState.Pool p)
        {
            Pos at = p.Pos;
            b.Emit(EventType.PoolBurn, t.Id, -1, (int)ModCards.KindFor(p.Card), at, at);
            if (p.Damage > 0) b.ResolveAttack(AttackSpecs.Pool(b, t, at, p.Damage, b.EnemyDamagePct));
            if (p.Pain > 0 && !t.Down && !b.IsOver) b.ResolveAttack(AttackSpecs.PoolPain(b, t, at, p.Pain));
        }





        internal static void GroundFire(this Battle b, Unit t, PoolsState.Pool p)
        {
            Unit by = p.Owner >= 0 ? b.Find(p.Owner) : null;
            bool nobody = p.Owner < 0 || t.IsAlly;
            if (by == null || !by.IsAlly || by.Down || by.Escaped) by = b.Hero;
            EmitGround(b, EventType.GroundHit, t.Id, p);
            if (p.Kind.Once) TakeGround(b, p, EventType.GroundGone);
            b._burstDepth++;
            try
            {
                if (p.Radius >= 0 && p.Damage > 0) b.Blast(by, p.Pos, p.Pos, p.Damage, p.Radius, UnitCalls.RoomNoise, GroundKind.SpareOf(p.Spare), null);
                else if (p.Damage > 0) b.ResolveAttack(nobody ? AttackSpecs.Pool(b, t, p.Pos, p.Damage, 100, p.Owner < 0 && !t.IsAlly && StrodeState.Here(t)) : AttackSpecs.AllyBeam(b, by, t, p.Pos, p.Damage, 100, 0));
                if ((p.Pain > 0 || p.Kind.Bleed) && !t.Down && !b.IsOver)
                {
                    b.ResolveAttack(AttackSpecs.PoolPain(b, t, p.Pos, p.Pain, p.Kind.Bleed));
                    if (!nobody) b.Provoke(t, by);
                }
            }
            finally { b._burstDepth--; }
            b.AnnounceClear();
            GroundCall(b, p.Kind.Enter, p, t, null);
            if (p.Kind.Once) GroundCall(b, p.Kind.Gone, p, null, "used");
        }


        private static void GroundCall(Battle b, Action<Row> fn, PoolsState.Pool p, Unit t, string why)
        {
            if (fn == null || b.Guns.IsOff(p.Kind)) return;
            new GroundCalls(b, p.Kind, t).Run(fn, p, why);
        }



        internal static void GroundRemember(this Battle b, RoomMemory m)
        {
            var l = new List<GroundStart>();
            foreach (PoolsState.Pool p in PoolsState.All(b))
                if (p.KindId != null && p.Leave == (int)GroundLeave.Stay)
                    l.Add(new GroundStart { Pos = p.Pos, Kind = p.KindId, Source = p.Source, Look = p.Look, No = p.No, Left = p.Left, Damage = p.Damage, Ache = p.Pain, Radius = p.Radius, Spare = p.Spare, HpMax = p.HpMax, Hurt = p.Hurt });
            m.Ground = l.Count > 0 ? l.ToArray() : null;
            m.GroundNo = m.Ground != null ? PoolsState.Issued(b) : 0;
        }


        internal static void GroundStartUp(this Battle b, RoomMemory mem)
        {
            if (mem == null) return;
            foreach (PoolsState.Pool p in PoolsState.All(b)) Remove(b, p);
            if (mem.Ground == null) return;
            foreach (GroundStart s in mem.Ground)
            {
                GroundKind k = GroundKinds.Find(b, s.Kind);
                if (k == null) { ModRegistry.Say(s.Kind, "没登记过这种地上的东西，不摆"); continue; }
                Pos? at = null;
                int best = int.MaxValue;
                for (int i = 0; i < b.Grid.Count; i++)
                {
                    Pos c = b.Grid.At(i);
                    int far = Math.Abs(c.X - s.Pos.X) + Math.Abs(c.Y - s.Pos.Y);
                    if (far >= best || CannotLay(b, k, c) != null) continue;
                    at = c;
                    best = far;
                }
                if (at == null) continue;
                List<PoolsState.Pool> all = PoolsState.All(b);
                var back = new PoolsState.Pool { Pos = at.Value, Kind = k, KindId = s.Kind, Source = s.Source, Look = s.Look, No = s.No, Left = s.Left, Damage = s.Damage, Pain = s.Ache, Radius = s.Radius, Spare = s.Spare, HpMax = s.HpMax, Hurt = s.Hurt, Leave = (int)GroundLeave.Stay, Owner = RoomsOwn };
                all.Add(back);
                PoolsState.Keep(b, all, mem.GroundNo);
                if (k.Solid) b.SetTerrain(back, k.Stands);
            }
        }


        internal static bool BlastSpares(this Battle b, string spare, Unit u) { return u.IsAlly && (spare == "ours" || spare == "hero" && b.IsYou(u)); }




        internal static int Blast(this Battle b, Unit by, Pos from, Pos c, int damage, int radius, int noise, string spare, HurtNote note)
        {
            bool calm = noise > 0 && b.AnyoneCalmNear(c);
            IActionHost host = b;
            List<Unit> up = host.StandCaptives();
            try
            {
                List<GrenadeHit> hits = b.ThrownTargets(null, c, damage, radius);
                hits.RemoveAll(h => h.U.Escaped || b.BlastSpares(spare, h.U));
                b.Emit(EventType.AllyBlast, by.Id, -1, hits.Count, from, c);
                if (b.RecordEvents)
                {
                    BattleEvent e = b.Events[b.Events.Count - 1];
                    e.Note = note;
                    e.Radius = radius;
                    b.Events[b.Events.Count - 1] = e;
                }
                b.ResolveAttack(AttackSpecs.Burst(by, c, hits));
                b.ShuttersCaughtByThrow(by, c, damage, radius);
                if (noise > 0 && !b.IsOver)
                {
                    b.Note(new ActEffect { What = "sound", UnitId = by.Id, Cell = c, Lo = noise, Hi = noise });
                    b.MakeNoise(noise, c, NoiseKind.Bang, calm);
                }
                return hits.Count;
            }
            finally { host.SeatCaptives(up); }
        }
    }

    internal abstract partial class UnitCalls
    {

        private void FillGround(Row ctx)
        {
            ctx["lay"] = Does(a => B.LayGround(a, Doer, Source));
            ctx["lift"] = Does(a => B.LiftGround(a, Source));
            ctx["ground"] = Act(a => B.ListGround(Source));
            ctx["can_lay"] = Act(a => B.CanLayGround(a, Doer, Source));
        }
    }


    internal sealed class GroundCalls : UnitCalls
    {
        private readonly GroundKind _k;
        private readonly Unit _u;

        internal GroundCalls(Battle b, GroundKind k, Unit u) : base(b) { _k = k; _u = u; }

        protected override string Source { get { return _k.Source; } }
        protected override string Whose { get { return _k.What; } }
        protected override Unit Doer { get { return _u; } }
        protected override int TellNo { get { return B.Guns.Mods.NoOf(_k); } }

        internal void Run(Action<Row> fn, PoolsState.Pool p, string why)
        {
            var ctx = new Row { { "cell", Cell(p.Pos) }, { "thing", new Row(4) { { "no", p.No }, { "kind", p.KindId }, { "x", p.Pos.X }, { "y", p.Pos.Y } } } };
            if (_u != null) ctx["who"] = ModFacts.Person(B.Guns.Mods, Source, _u, true);
            if (why != null) ctx["why"] = why;
            Fill(ctx);
            Exception thrown = Guard(() => fn(ctx));
            if (Stopped) Say("动作调得太多，停在这里");
            else if (thrown != null) B.Guns.Failed(_k, _k.What, thrown);
        }
    }
}
