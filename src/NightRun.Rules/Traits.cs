using System;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{




    public enum Trait { None, Patrol, Look, Wander, Erratic,

        Watch, Check }


    [Flags]
    public enum TraitMask { None = 0, Patrol = 1, Look = 2, Wander = 4, Erratic = 8 }


    public enum ErraticKind { Vertical, Horizontal, Turn }


    public sealed class PersonSpot
    {
        public Pos Pos;
        public Dir Facing = Dir.Left;
        public TraitMask Can;
        public int[] Patrol;
    }





    public sealed class PersonSlots
    {
        public Pos Origin;
        public PersonSpot[] Spots;
    }


    public sealed class PlacedPerson
    {
        public Pos Origin;
        public Pos Pos;
        public Dir Facing;
        public Trait Trait;
        public int[] Patrol;
        public ErraticKind Erratic;

        public int Spot;


        public Pos Watch;
        public Dir Away;
        public int Phase;

        public int[] Loop;
        public Pos[] Checks;
    }





    public sealed class ChainMember
    {
        public Pos Origin, Pos;
        public Dir Facing = Dir.Left;
        public Trait Trait = Trait.Look;
        public Pos Watch;
        public Dir Away;
        public int[] Loop;
        public Pos[] Checks;


        public static ChainMember Post(int ox, int oy, int x, int y, Dir f)
        { return new ChainMember { Origin = new Pos(ox, oy), Pos = new Pos(x, y), Facing = f, Trait = Trait.Look }; }


        public static ChainMember Watcher(int ox, int oy, int x, int y, int wx, int wy, Dir away)
        { return new ChainMember { Origin = new Pos(ox, oy), Pos = new Pos(x, y), Trait = Trait.Watch, Watch = new Pos(wx, wy), Away = away }; }


        public static ChainMember Checker(int ox, int oy, int x, int y, int[] loop, params Pos[] checks)
        { return new ChainMember { Origin = new Pos(ox, oy), Pos = new Pos(x, y), Trait = Trait.Check, Loop = loop, Checks = checks }; }
    }


    public sealed class ChainBatch
    {
        public ChainMember[] Members;
        public ChainBatch(params ChainMember[] members) { Members = members; }

        public ChainMember Of(Pos origin)
        {
            foreach (ChainMember m in Members) if (m.Origin == origin) return m;
            return null;
        }




        public static Pos[] LoopCells(int[] loop)
        {
            if (loop == null || loop.Length < 4) return null;
            var cells = new List<Pos>();
            int n = loop.Length / 2;
            for (int i = 0; i < n; i++)
            {
                Pos a = new Pos(loop[2 * i], loop[2 * i + 1]);
                Pos b = new Pos(loop[2 * ((i + 1) % n)], loop[2 * ((i + 1) % n) + 1]);
                if (a.X != b.X && a.Y != b.Y) return null;
                int dx = Math.Sign(b.X - a.X), dy = Math.Sign(b.Y - a.Y);
                for (Pos c = a; c != b; c = new Pos(c.X + dx, c.Y + dy)) cells.Add(c);
            }
            return cells.ToArray();
        }
    }






    public sealed class RoomPlacement
    {
        public PlacedPerson[] People;

        public int Batch = -1;


        public string Key
        {
            get
            {
                var sb = new StringBuilder();
                if (Batch >= 0) sb.Append('b').Append(Batch).Append(';');
                if (People != null)
                    foreach (PlacedPerson p in People)
                        sb.Append(p.Pos.X).Append(',').Append(p.Pos.Y).Append(',').Append((int)p.Facing).Append(',').Append((int)p.Trait)
                          .Append(p.Trait == Trait.Erratic ? "," + (int)p.Erratic : "").Append(p.Trait == Trait.Watch ? ",p" + p.Phase : "").Append(';');
                return sb.ToString();
            }
        }


        private static PlacedPerson FromMember(Pos origin, ChainMember m, int phase)
        {
            return new PlacedPerson
            {
                Origin = origin, Pos = m.Pos, Facing = m.Facing, Trait = m.Trait, Spot = -1,
                Watch = m.Watch, Away = m.Away, Phase = m.Trait == Trait.Watch ? phase : 0, Loop = m.Loop, Checks = m.Checks
            };
        }


        public static int WatchCycle(RulesConfig c) { return Math.Max(1, c.WatchLookRounds + c.WatchAwayRounds); }


        public int ErraticCount
        {
            get { int n = 0; if (People != null) foreach (PlacedPerson p in People) if (p.Trait == Trait.Erratic) n++; return n; }
        }







        public static RoomPlacement Roll(RoomLayout layout, ulong seed, RulesConfig c, int erraticPerson = -1, ErraticKind erraticKind = ErraticKind.Vertical)
        {
            if (layout == null || layout.People == null || layout.People.Length == 0) return null;
            var rng = new Rng(seed);
            var list = new PlacedPerson[layout.People.Length];

            int bi = -1;
            ChainBatch batch = null;
            if (layout.Chains != null && layout.Chains.Length > 0) { bi = rng.Next(layout.Chains.Length); batch = layout.Chains[bi]; }
            for (int i = 0; i < layout.People.Length; i++)
            {
                PersonSlots who = layout.People[i];
                ChainMember m = batch == null ? null : batch.Of(who.Origin);
                if (m != null) { list[i] = FromMember(who.Origin, m, m.Trait == Trait.Watch ? rng.Next(WatchCycle(c)) : 0); continue; }
                if (i == erraticPerson)
                {
                    var ok = new List<int>();
                    for (int k = 0; k < who.Spots.Length; k++) if ((who.Spots[k].Can & TraitMask.Erratic) != 0) ok.Add(k);
                    if (ok.Count > 0)
                    {
                        int pick = ok[rng.Next(ok.Count)];
                        PersonSpot s = who.Spots[pick];
                        list[i] = new PlacedPerson { Origin = who.Origin, Pos = s.Pos, Facing = s.Facing, Trait = Trait.Erratic, Erratic = erraticKind, Spot = pick };
                        continue;
                    }
                }
                int si = rng.Next(who.Spots.Length);
                PersonSpot spot = who.Spots[si];
                list[i] = new PlacedPerson { Origin = who.Origin, Pos = spot.Pos, Facing = spot.Facing, Trait = PickTrait(spot, c, rng), Spot = si };
                if (list[i].Trait == Trait.Patrol) list[i].Patrol = spot.Patrol;
            }
            return new RoomPlacement { People = list, Batch = bi };
        }





        public static RoomPlacement WithBatch(RoomLayout layout, int batch, int[] phases = null)
        {
            if (layout == null || layout.People == null || layout.Chains == null || batch < 0 || batch >= layout.Chains.Length) return Fixed(layout, null);
            RoomPlacement pl = Fixed(layout, null);
            ChainBatch b = layout.Chains[batch];
            for (int i = 0; i < pl.People.Length; i++)
            {
                ChainMember m = b.Of(pl.People[i].Origin);
                if (m == null) continue;
                int k = Array.IndexOf(b.Members, m);
                pl.People[i] = FromMember(pl.People[i].Origin, m, phases != null && k < phases.Length ? phases[k] : 0);
            }
            pl.Batch = batch;
            return pl;
        }


        private static Trait PickTrait(PersonSpot s, RulesConfig c, Rng rng)
        {
            int wp = (s.Can & TraitMask.Patrol) != 0 && s.Patrol != null ? Math.Max(0, c.TraitWeightPatrol) : 0;
            int wl = (s.Can & TraitMask.Look) != 0 ? Math.Max(0, c.TraitWeightLook) : 0;
            int ww = (s.Can & TraitMask.Wander) != 0 ? Math.Max(0, c.TraitWeightWander) : 0;
            int total = wp + wl + ww;
            if (total <= 0) return (s.Can & TraitMask.Look) != 0 ? Trait.Look : Trait.None;
            int r = rng.Next(total);
            if (r < wp) return Trait.Patrol;
            if (r < wp + wl) return Trait.Look;
            return Trait.Wander;
        }


        public static RoomPlacement Fixed(RoomLayout layout, int[] spots, Trait[] traits = null, ErraticKind erratic = ErraticKind.Vertical)
        {
            if (layout == null || layout.People == null) return null;
            var list = new PlacedPerson[layout.People.Length];
            for (int i = 0; i < list.Length; i++)
            {
                PersonSlots who = layout.People[i];
                int si = spots == null || i >= spots.Length ? 0 : Math.Max(0, Math.Min(who.Spots.Length - 1, spots[i]));
                PersonSpot s = who.Spots[si];
                Trait t = traits != null && i < traits.Length && traits[i] != Trait.None ? traits[i]
                    : (s.Can & TraitMask.Patrol) != 0 && s.Patrol != null ? Trait.Patrol : (s.Can & TraitMask.Look) != 0 ? Trait.Look : Trait.None;
                list[i] = new PlacedPerson { Origin = who.Origin, Pos = s.Pos, Facing = s.Facing, Trait = t, Patrol = t == Trait.Patrol ? s.Patrol : null, Erratic = erratic, Spot = si };
            }
            return new RoomPlacement { People = list };
        }
    }






    public static class Placements
    {
        public static void Assign(Route route, string siteId, ulong tripSeed, RulesConfig c)
        {
            if (route == null) return;
            if (c == null) c = Default;
            var trip = new Rng(Mix(tripSeed, 0xE77A71CUL));
            int eNode = -1, ePerson = -1;
            ErraticKind eKind = ErraticKind.Vertical;
            SiteDef site = Sites.ById(siteId);
            int erratic = site != null ? site.ErraticPct.Of(c) : 0;
            if (erratic > 0 && trip.Percent(erratic))
            {
                var cands = new List<KeyValuePair<int, int>>();
                foreach (RouteNode n in route.Nodes)
                {
                    if (n.Layout == null || n.Layout.People == null) continue;
                    for (int i = 0; i < n.Layout.People.Length; i++)
                        foreach (PersonSpot s in n.Layout.People[i].Spots)
                            if ((s.Can & TraitMask.Erratic) != 0) { cands.Add(new KeyValuePair<int, int>(n.Id, i)); break; }
                }
                if (cands.Count > 0)
                {
                    var pick = cands[trip.Next(cands.Count)];
                    eNode = pick.Key; ePerson = pick.Value;
                    eKind = (ErraticKind)trip.Next(3);
                }
            }
            foreach (RouteNode n in route.Nodes)
            {
                n.PlaceSeed = Mix(tripSeed, (ulong)(n.Id + 1));
                n.Placement = RoomPlacement.Roll(n.Layout, n.PlaceSeed, c, n.Id == eNode ? ePerson : -1, eKind);
            }
        }


        public static readonly RulesConfig Default = new RulesConfig();

        public static ulong Mix(ulong a, ulong b)
        {
            unchecked
            {
                ulong z = a ^ (b * 0x9E3779B97F4A7C15UL) ^ 0xD1B54A32D192ED03UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }



        internal const TraitMask P = TraitMask.Patrol, L = TraitMask.Look, W = TraitMask.Wander, E = TraitMask.Erratic, N = TraitMask.None;


        internal static PersonSlots Who(int x, int y, TraitMask can, params PersonSpot[] alts)
        {
            var spots = new PersonSpot[alts.Length + 1];
            spots[0] = new PersonSpot { Pos = new Pos(x, y), Facing = Dir.Left, Can = can };
            for (int i = 0; i < alts.Length; i++) spots[i + 1] = alts[i];
            return new PersonSlots { Origin = new Pos(x, y), Spots = spots };
        }


        internal static PersonSpot At(int x, int y, Dir f, TraitMask can, int toX = -1, int toY = -1)
        {
            return new PersonSpot { Pos = new Pos(x, y), Facing = f, Can = can, Patrol = toX < 0 ? null : new[] { x, y, toX, toY } };
        }
    }
}
