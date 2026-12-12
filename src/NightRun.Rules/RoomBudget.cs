using System;
using System.Collections.Generic;
using System.Globalization;

namespace NightRun.Rules
{



    public sealed class BudgetSlot
    {
        public Pos Pos;
        public Dir Facing = Dir.Left;
        public TraitMask Can;
        public int[] Patrol;
        public bool Gun;
        public bool Melee = true;

        public override string ToString()
        {
            return Pos + (Gun ? "枪" : "") + (Melee ? "近" : "") + ((Can & TraitMask.Patrol) != 0 && Patrol != null ? "巡" : "");
        }
    }






    public interface IThreatCosts
    {

        bool Has(string key);

        double At(string key, int steps, bool cover, RulesConfig c);

        double GunAt(string body, WeaponSpec w, RulesConfig c, int steps, bool cover);

        double Crowd(int n, bool rats);
    }


    public sealed class TableThreatCosts : IThreatCosts
    {
        public bool Has(string key) { return key != null && ThreatCost.Has(key); }
        public double At(string key, int steps, bool cover, RulesConfig c) { return ThreatCost.At(key, steps, cover, c); }
        public double GunAt(string body, WeaponSpec w, RulesConfig c, int steps, bool cover) { return ThreatCost.GunAt(body, w, c, steps, cover); }
        public double Crowd(int n, bool rats) { return ThreatCost.Crowd(n, rats); }
    }






    public sealed class FakeThreatCosts : IThreatCosts
    {
        private static readonly Dictionary<string, double> Costs = new Dictionary<string, double>
        {
            { ThreatCost.ThiefPipe, 7 }, { ThreatCost.ThiefKnife, 8 }, { ThreatCost.Rat, 2 }, { ThreatCost.MeatRat, 12 },
            { ThreatCost.Scavenger, 7 }, { ThreatCost.RaiderPipe, 8 }, { ThreatCost.RaiderCrowbar, 8 }, { ThreatCost.RaiderHatchet, 9 },
            { ThreatCost.ThugPipe, 9 }, { ThreatCost.ThugKnife, 10 }, { ThreatCost.CartelMelee, 9 },
        };
        private static readonly Dictionary<string, double> Guns = new Dictionary<string, double>
        {
            { "printed_gun", 5 }, { "handmade_pistol", 8 }, { "heavy_handmade_pistol", 9 },
            { "glock_receiver", 13 }, { "revolver", 14 }, { "shotgun", 17 }, { "smg", 18 },
        };
        private static readonly double[] MeleeBand = { 1.3, 1.15, 1.0, 0.85, 0.75 };
        private static readonly double[] GunBand = { 0.9, 0.95, 1.0, 1.05, 1.1 };

        private static bool Gun(string key, out double cost)
        {
            cost = 0;
            int at = key == null ? -1 : key.IndexOf(':');
            return at > 0 && Guns.TryGetValue(key.Substring(at + 1), out cost);
        }

        public bool Has(string key) { double x; return key != null && (Costs.ContainsKey(key) || Gun(key, out x)); }

        public double At(string key, int steps, bool cover, RulesConfig c)
        {
            int band = 0;
            for (int i = 1; i < ThreatCost.Dists.Length; i++) if (Math.Abs(ThreatCost.Dists[i] - steps) < Math.Abs(ThreatCost.Dists[band] - steps)) band = i;
            double cost;
            if (Gun(key, out cost)) return cost * GunBand[band] * (cover ? 1.15 : 1.0);
            return Costs.TryGetValue(key, out cost) ? cost * MeleeBand[band] : 0;
        }

        public double GunAt(string body, WeaponSpec w, RulesConfig c, int steps, bool cover)
        {
            double bare = GunPool.BareScore(w.Id, c), mine = GunPool.Score(w, c);
            return At(ThreatCost.GunKey(body, w.Id), steps, cover, c) * (bare > 0 ? mine / bare : 1.0);
        }

        public double Crowd(int n, bool rats) { return ThreatCost.Crowd(n, rats); }
    }


    public sealed class BudgetRoll
    {
        public double Budget, Cost;
        public int People, Guns, Tries;
        public bool Fallback;
        public string Why = "";
    }








    public static class RoomBudget
    {

        public static IThreatCosts Costs = new TableThreatCosts();

        public const string PipeKey = ThreatCost.ThiefPipe, CleaverKey = ThreatCost.ThiefKnife, GunBody = ThreatCost.ThiefGun;




        public static bool On(string siteId, RulesConfig c)
        {
            if (c == null) return false;
            switch (siteId)
            {
                case Sites.DenId: return c.BudgetRoomsDen;
                case Sites.RatId: return c.BudgetRoomsRat;
                case Sites.ScavId: return c.BudgetRoomsScav;
                case Sites.CartelId: return c.BudgetRoomsCartel;
                default: return false;
            }
        }





        public static bool CanBudget(RoomLayout l, string siteId)
        {
            if (l == null) return false;
            if (l.Slots != null && l.Slots.Length > 0) return true;
            return siteId == Sites.RatId && CountOf(l.Map, "o") > 0;
        }


        private static int CountOf(string[] map, string chars)
        {
            int n = 0;
            foreach (string row in map) foreach (char ch in row) if (chars.IndexOf(ch) >= 0) n++;
            return n;
        }

        private static List<Pos> Cells(string[] map, char want)
        {
            var list = new List<Pos>();
            for (int y = 0; y < map.Length; y++)
                for (int x = 0; x < map[y].Length; x++)
                    if (map[y][x] == want) list.Add(new Pos(x, y));
            return list;
        }


        public static int BaseOf(string siteId, RulesConfig c)
        {
            switch (siteId)
            {
                case Sites.DenId: return c.BudgetBaseDen;
                case Sites.RatId: return c.BudgetBaseRat;
                case Sites.ScavId: return c.BudgetBaseScav;
                case Sites.CartelId: return c.BudgetBaseCartel;
                default: return 0;
            }
        }


        public static int DepthPct(RouteNode n, RulesConfig c)
        {
            if (n.Boss) return c.BudgetDepthBossPct;
            if (n.Core || n.Danger >= 3) return c.BudgetDepthCorePct;
            return n.Danger <= 1 ? c.BudgetDepthDanger1Pct : c.BudgetDepthDanger2Pct;
        }


        public static int DiffPct(RunDifficulty d, RulesConfig c)
        {
            return d == RunDifficulty.Master ? c.BudgetDiffMasterPct : d == RunDifficulty.Expert ? c.BudgetDiffExpertPct : c.BudgetDiffNormalPct;
        }


        public static double BudgetOf(RouteNode n, string siteId, RunDifficulty d, RulesConfig c)
        {
            return BaseOf(siteId, c) * DepthPct(n, c) / 100.0 * DiffPct(d, c) / 100.0;
        }









        public static void Assign(Route r, RunDifficulty difficulty, RulesConfig c)
        {
            if (r == null || c == null || !On(r.SiteId, c)) return;
            bool any = false;
            foreach (RouteNode n in r.Nodes)
            {
                if (!CanBudget(n.HandLayout ?? n.Layout, r.SiteId)) continue;
                if (n.HandLayout == null) n.HandLayout = n.Layout;
                RoomLayout made;
                string[] guns;
                BudgetRoll roll = Generate(n.HandLayout, n, r.SiteId, difficulty, n.PlaceSeed, c, out made, out guns);
                n.Budget = roll;
                n.Layout = roll.Fallback ? n.HandLayout : made;
                n.BudgetGuns = roll.Fallback ? null : guns;
                any = true;
            }
            if (any) Placements.Assign(r, r.SiteId, r.Seed, c);
        }




        private sealed class Pick
        {
            public BudgetSlot At;
            public string Key;
            public char Ch;
            public string Body;
            public string GunId;
            public string[] Mods;
            public WeaponSpec Weapon;
            public string Melee;
            public bool Fixed;
            public bool InHole;
        }


        private sealed class Kind
        {
            public string Key;
            public char Ch;
            public int Weight;
            public bool Gun;
            public string Melee;
        }


        private sealed class Roster
        {
            public readonly List<Kind> List = new List<Kind>();
            public readonly List<Pick> Fixed = new List<Pick>();
            public string GunBody = ThreatCost.ThiefGun;
            public int GunFromTier, GunToTier = 1;
            public int MaxPeople;
            public bool HalfGuns;
            public bool CoreGun;
            public bool NeedHench;
        }

        private static void Add(Roster r, string key, char ch, int weight, bool gun = false, string melee = null)
        {
            r.List.Add(new Kind { Key = key, Ch = ch, Weight = Math.Max(0, weight), Gun = gun, Melee = melee });
        }

        private static Pick FixedAt(Pos p, string key, char ch)
        {
            return new Pick { At = new BudgetSlot { Pos = p }, Key = key, Ch = ch, Fixed = true };
        }





        private static Roster RosterFor(RoomLayout hand, RouteNode n, string siteId, string[] bare, RulesConfig c)
        {
            var r = new Roster();
            if (!n.Boss)
            {
                Add(r, PipeKey, 't', c.BudgetDenPipeWeight);
                Add(r, CleaverKey, 'k', c.BudgetDenCleaverWeight);
                Add(r, GunBody, 'g', c.BudgetDenGunWeight, true);
                int things, cells;
                LayoutRules.Crowd(bare, out things, out cells);
                r.MaxPeople = Math.Max(0, cells / 5 - things);
                r.HalfGuns = true;
                r.CoreGun = n.Core;
                return r;
            }
            r.NeedHench = true;
            if (siteId == Sites.ScavId)
            {
                Add(r, ThreatCost.RaiderPipe, 'b', c.BudgetRaiderPipeWeight, false, "pipe_weapon");
                Add(r, ThreatCost.RaiderCrowbar, 'b', c.BudgetRaiderCrowbarWeight, false, "crowbar");
                Add(r, ThreatCost.RaiderHatchet, 'b', c.BudgetRaiderHatchetWeight, false, "hatchet");
                foreach (Pos p in Cells(hand.Map, 'B')) r.Fixed.Add(FixedAt(p, ThreatCost.CampBoss, 'B'));
                r.MaxPeople = r.Fixed.Count + CountOf(hand.Map, "b");
            }
            else if (siteId == Sites.DenId)
            {
                Add(r, ThreatCost.ThugPipe, 'T', c.BudgetThugPipeWeight);
                Add(r, ThreatCost.ThugKnife, 'K', c.BudgetThugKnifeWeight);
                r.MaxPeople = CountOf(hand.Map, "TK");
            }
            else if (siteId == Sites.CartelId)
            {
                r.GunBody = ThreatCost.CartelGun;
                r.GunFromTier = c.CartelGunTier;
                r.GunToTier = c.CartelGunTier;
                Add(r, ThreatCost.CartelMelee, Cartel.MeleeChar, c.BudgetCartelMeleeWeight);
                Add(r, ThreatCost.CartelGun, Cartel.GunChar, c.BudgetCartelGunWeight, true);
                foreach (Pos p in Cells(hand.Map, Ledger.BossChar)) r.Fixed.Add(FixedAt(p, ThreatCost.LedgerBoss, Ledger.BossChar));
                r.MaxPeople = r.Fixed.Count + CountOf(hand.Map, "" + Cartel.MeleeChar + Cartel.GunChar);
            }
            return r;
        }


        private static string DrawnChars(RouteNode n, string siteId)
        {
            if (siteId == Sites.RatId) return "r";
            if (!n.Boss) return "tkgG";
            if (siteId == Sites.ScavId) return "b";
            if (siteId == Sites.DenId) return "TK";
            if (siteId == Sites.CartelId) return "" + Cartel.MeleeChar + Cartel.GunChar;
            return "";
        }





        public static BudgetRoll Generate(RoomLayout hand, RouteNode n, string siteId, RunDifficulty d, ulong seed, RulesConfig c, out RoomLayout made, out string[] guns)
        {
            made = null; guns = null;
            var roll = new BudgetRoll { Budget = BudgetOf(n, siteId, d, c) };
            bool rats = siteId == Sites.RatId;
            string[] bare = Bare(hand.Map, DrawnChars(n, siteId));
            var info = new MapInfo(bare, c);
            int tries = Math.Max(1, c.BudgetTries);
            string why = "";
            int sneakLeft = SneakTotal;
            for (int t = 0; t < tries; t++)
            {
                if (n.Core && !rats && sneakLeft <= 0) { why = "找潜行路的局面数用完了（" + SneakTotal + " 种）"; break; }
                var rng = new Rng(Placements.Mix(seed, 0xB0D6E7000UL + (ulong)t));
                List<Pick> people;
                if (rats ? !DrawRats(hand, n, info, roll.Budget, rng, c, out people, out why)
                         : !Draw(RosterFor(hand, n, siteId, bare, c), hand, info, roll.Budget, rng, c, out people, out why)) continue;
                RoomLayout l = Build(hand, bare, people, !rats && !n.Boss);
                string[] g = GunLines(people);
                if (!Fits(l, g, n, siteId, seed, c, ref sneakLeft, out why)) continue;
                made = l; guns = g;
                roll.Cost = Price(people, info, rats);
                roll.People = people.Count;
                foreach (Pick p in people) if (p.GunId != null) roll.Guns++;
                roll.Tries = t + 1;
                return roll;
            }
            roll.Fallback = true;
            roll.Tries = tries;
            roll.Why = why;
            return roll;
        }





        private static bool Draw(Roster roster, RoomLayout hand, MapInfo info, double budget, Rng rng, RulesConfig c, out List<Pick> people, out string why)
        {
            people = new List<Pick>(roster.Fixed);
            why = "";
            BudgetSlot[] slots = hand.Slots;
            double lo = budget * c.BudgetLowPct / 100.0, hi = budget * c.BudgetHighPct / 100.0;
            if (roster.Fixed.Count > 0 && Price(people, info, false) > hi)
            {
                why = "固定的人就超过预算的 " + c.BudgetHighPct + "%（" + Math.Round(Price(people, info, false), 1) + " / " + Math.Round(budget, 1) + "）";
                return false;
            }
            if (roster.CoreGun)
            {
                GunPick gp = PickGun(1, 1, rng.NextU64(), c);
                if (gp != null && !Costs.Has(ThreatCost.GunKey(roster.GunBody, gp.GunId))) { why = "标价表里没有 " + ThreatCost.GunKey(roster.GunBody, gp.GunId); return false; }
                int s = gp == null ? -1 : RandomFree(slots, people, true, rng);
                if (s < 0) { why = "核心房放不下拿档 1 枪的"; return false; }
                people.Add(GunPickOf(slots[s], roster.GunBody, gp, true));
            }
            double cap = double.MaxValue;
            int swaps = 0;
            while (people.Count < roster.MaxPeople)
            {
                double now = Price(people, info, false);

                GunPick gp = PickGun(roster.GunFromTier, roster.GunToTier, rng.NextU64(), c);
                var fitKinds = new List<Kind>();
                var fitSlots = new Dictionary<Kind, List<int>>();
                bool anyOption = false;
                foreach (Kind k in roster.List)
                {
                    if (k.Weight <= 0) continue;
                    if (!Costs.Has(k.Gun ? (gp == null ? null : ThreatCost.GunKey(roster.GunBody, gp.GunId)) : k.Key)) continue;
                    if (k.Gun && (gp == null || roster.HalfGuns && Guns(people) + 1 > (people.Count + 2) / 2)) continue;
                    var ok = new List<int>();
                    for (int s = 0; s < slots.Length; s++)
                    {
                        if (!Free(slots, people, s) || (k.Gun ? !slots[s].Gun : !slots[s].Melee)) continue;
                        anyOption = true;
                        Pick p = k.Gun ? GunPickOf(slots[s], roster.GunBody, gp, false) : MeleePickOf(slots[s], k);
                        double one = Unit(p, info);
                        if (one >= cap) continue;
                        people.Add(p);
                        double next = Price(people, info, false);
                        people.RemoveAt(people.Count - 1);
                        if (next <= hi) ok.Add(s);
                    }
                    if (ok.Count > 0) { fitKinds.Add(k); fitSlots[k] = ok; }
                }
                if (fitKinds.Count == 0)
                {
                    if (now >= lo) return Hench(roster, people, out why);

                    int last = people.Count - 1;
                    if (!anyOption || last < 0 || people[last].Fixed || swaps >= 8) { why = "难度到不了预算的 " + c.BudgetLowPct + "%（" + Math.Round(now, 1) + " / " + Math.Round(budget, 1) + "）"; return false; }
                    cap = Unit(people[last], info);
                    people.RemoveAt(last);
                    swaps++;
                    continue;
                }
                cap = double.MaxValue;
                int total = 0;
                foreach (Kind k in fitKinds) total += k.Weight;
                int roll = rng.Next(total);
                Kind pick = fitKinds[fitKinds.Count - 1];
                foreach (Kind k in fitKinds) { if (roll < k.Weight) { pick = k; break; } roll -= k.Weight; }
                List<int> where = fitSlots[pick];
                int at = where[rng.Next(where.Count)];
                people.Add(pick.Gun ? GunPickOf(slots[at], roster.GunBody, gp, false) : MeleePickOf(slots[at], pick));
            }
            if (Price(people, info, false) >= lo) return Hench(roster, people, out why);
            why = "格子不够：放了 " + people.Count + " 个人，难度还不到预算的 " + c.BudgetLowPct + "%";
            return false;
        }

        private static bool Hench(Roster roster, List<Pick> people, out string why)
        {
            why = "";
            if (!roster.NeedHench || people.Count > roster.Fixed.Count) return true;
            why = "难关房一个手下都放不下";
            return false;
        }


        private const int MaxRats = 12;






        private static bool DrawRats(RoomLayout hand, RouteNode n, MapInfo info, double budget, Rng rng, RulesConfig c, out List<Pick> people, out string why)
        {
            people = new List<Pick>();
            why = "";
            double lo = budget * c.BudgetLowPct / 100.0, hi = budget * c.BudgetHighPct / 100.0;
            foreach (Pos p in Cells(hand.Map, 'R')) people.Add(FixedAt(p, ThreatCost.MeatRat, 'R'));
            if (people.Count > 0 && Price(people, info, true) > hi)
            {
                why = "固定的人就超过预算的 " + c.BudgetHighPct + "%（" + Math.Round(Price(people, info, true), 1) + " / " + Math.Round(budget, 1) + "）";
                return false;
            }
            List<Pos> open = Cells(hand.Map, 'r'), holes = Cells(hand.Map, 'o');
            for (int i = 0; i < open.Count; i++)
            {
                int j = i + rng.Next(open.Count - i);
                Pos t = open[i]; open[i] = open[j]; open[j] = t;
            }
            int max = n.Boss ? open.Count + hand.Reinforcements : MaxRats;
            int rats = 0;
            while (rats < max && (rats < open.Count || holes.Count > 0))
            {
                bool inHole = rats >= open.Count;
                Pos at = inHole ? holes[(rats - open.Count) % holes.Count] : open[rats];
                people.Add(new Pick { At = new BudgetSlot { Pos = at }, Key = ThreatCost.Rat, Ch = 'r', InHole = inHole });
                if (Price(people, info, true) > hi) { people.RemoveAt(people.Count - 1); break; }
                rats++;
            }
            if (rats > 0 && Price(people, info, true) >= lo) return true;
            why = "难度到不了预算的 " + c.BudgetLowPct + "%（" + rats + " 只，" + Math.Round(Price(people, info, true), 1) + " / " + Math.Round(budget, 1) + "，再加一只就超了）";
            return false;
        }

        private static int Guns(List<Pick> people) { int g = 0; foreach (Pick p in people) if (p.GunId != null) g++; return g; }


        private static bool Free(BudgetSlot[] slots, List<Pick> people, int s)
        {
            foreach (Pick p in people)
            {
                Pos a = p.At.Pos, b = slots[s].Pos;
                if (Math.Abs(a.X - b.X) <= 1 && Math.Abs(a.Y - b.Y) <= 1) return false;
            }
            return true;
        }

        private static int RandomFree(BudgetSlot[] slots, List<Pick> people, bool gun, Rng rng)
        {
            var ok = new List<int>();
            for (int s = 0; s < slots.Length; s++) if (Free(slots, people, s) && (gun ? slots[s].Gun : slots[s].Melee)) ok.Add(s);
            return ok.Count == 0 ? -1 : ok[rng.Next(ok.Count)];
        }

        private static Pick GunPickOf(BudgetSlot slot, string body, GunPick gp, bool fixedOne)
        {
            return new Pick
            {
                At = slot, Body = body, Key = ThreatCost.GunKey(body, gp.GunId), Ch = body == ThreatCost.CartelGun ? Cartel.GunChar : 'g',
                GunId = gp.GunId, Mods = (string[])gp.Mods.Clone(), Weapon = gp.Weapon, Fixed = fixedOne
            };
        }

        private static Pick MeleePickOf(BudgetSlot slot, Kind k)
        {
            return new Pick { At = slot, Key = k.Key, Ch = k.Ch, Melee = k.Melee };
        }





        public static GunPick PickGun(int fromTier, int toTier, ulong seed, RulesConfig c)
        {
            GunPool pool = GunPool.For(c);
            pool.EnsureVanilla();
            double lo = fromTier <= 0 ? double.MinValue : pool.Bounds[Math.Min(3, fromTier) - 1];
            double hi = toTier >= 3 ? double.MaxValue : pool.Bounds[Math.Max(0, toTier)];
            List<GunCandidate> all = pool.InWindow(lo, hi, false);
            int ng = pool.PoolGuns.Length;
            var byGun = new List<GunCandidate>[ng];
            for (int i = 0; i < ng; i++) byGun[i] = new List<GunCandidate>();
            foreach (GunCandidate x in all)
            {
                if (x.Foreign) continue;
                for (int i = 0; i < ng; i++) if (pool.PoolGuns[i].Id == x.GunId) { byGun[i].Add(x); break; }
            }
            var rng = new Rng(Placements.Mix(seed, 0x4255444745544755UL));
            double t = Math.Max(1, c.GunPoolTempPct) / 100.0, sum = 0;
            var w = new double[ng];
            int lastGun = -1;
            for (int i = 0; i < ng; i++) if (byGun[i].Count > 0) { w[i] = Math.Exp(Math.Log(byGun[i].Count) / t); sum += w[i]; lastGun = i; }
            if (lastGun < 0) return null;
            double roll = rng.Next(1000000) / 1000000.0 * sum, acc = 0;
            int gi = lastGun;
            for (int i = 0; i < ng; i++) { if (byGun[i].Count == 0) continue; acc += w[i]; if (roll < acc) { gi = i; break; } }
            GunCandidate pick = byGun[gi][rng.Next(byGun[gi].Count)];
            return new GunPick { GunId = pick.GunId, Mods = (string[])pick.Mods.Clone(), Weapon = GunMods.Spec(pick.GunId, pick.Mods, c), Score = pick.Score, Tier = pick.Tier };
        }




        private sealed class MapInfo
        {
            public readonly string[] Map;
            public readonly Grid Grid;
            public readonly Pos Entry;
            public readonly int[] Steps;

            public readonly RulesConfig Cfg;

            public MapInfo(string[] map, RulesConfig c)
            {
                Map = map;
                Cfg = c;
                int w = map[0].Length, h = map.Length;
                Grid = new Grid(w, h, c.Diagonal);
                var locked = new HashSet<Pos>();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Pos p = new Pos(x, y);
                        char ch = map[y][x];
                        if (ch == 'h' || ch == 'C' || ch == 'M') Grid.Set(p, Terrain.HalfCover);
                        else if (ch == '#' || ch == 'X' || ch == Cartel.SwitchChar) Grid.Set(p, Terrain.FullCover);
                        else if (ch == ' ') Grid.Set(p, Terrain.Void);
                        if (ch == 'L') locked.Add(p);
                        if (ch == 'P') Entry = p;
                    }
                Steps = Grid.Flood(Entry, p => locked.Contains(p), 999, null);
            }


            public void Place(Pos p, out int steps, out bool half)
            {
                steps = Steps[Grid.Index(p)];
                if (steps < 0) steps = 8;
                int dx = Math.Sign(Entry.X - p.X), dy = Math.Sign(Entry.Y - p.Y);
                half = Cover(new Pos(p.X + dx, p.Y)) || Cover(new Pos(p.X, p.Y + dy)) || Cover(new Pos(p.X + dx, p.Y + dy));
            }

            private bool Cover(Pos q) { return Grid.InBounds(q) && q != Entry && Grid.Get(q) == Terrain.HalfCover; }
        }


        private static double Unit(Pick p, MapInfo info)
        {
            return UnitAt(p.Key, p.Body, p.Weapon, p.At.Pos, info);
        }

        private static double UnitAt(string key, string body, WeaponSpec gun, Pos at, MapInfo info)
        {
            if (!Costs.Has(key)) return 0;
            int steps; bool half;
            info.Place(at, out steps, out half);
            return gun != null ? Costs.GunAt(body, gun, info.Cfg, steps, half) : Costs.At(key, steps, half, info.Cfg);
        }

        private static double Price(List<Pick> people, MapInfo info, bool rats)
        {
            double sum = 0;
            foreach (Pick p in people) sum += Unit(p, info);
            return sum * Costs.Crowd(people.Count, rats);
        }






        public static double PriceRoom(string[] map, RoomPlacement pl, string[] guns, int reinforcements, RulesConfig c, out int people, out int unpriced)
        {
            var info = new MapInfo(Bare(map, "tkgG"), c);
            var moved = new Dictionary<Pos, Pos>();
            if (pl != null && pl.People != null) foreach (PlacedPerson p in pl.People) moved[p.Origin] = p.Pos;
            double sum = 0;
            people = 0; unpriced = 0;
            bool rats = false;
            var holes = new List<Pos>();
            int raiders = 0;
            for (int y = 0; y < map.Length; y++)
                for (int x = 0; x < map[y].Length; x++)
                {
                    Pos o = new Pos(x, y);
                    char ch = map[y][x];
                    if (ch == 'o') holes.Add(o);
                    string key = KeyOf(ch);
                    if (key == null) continue;
                    WeaponSpec gun = null;
                    string body = null;
                    if (ch == 'g' || ch == 'G' || ch == Cartel.GunChar)
                    {
                        string[] mods;
                        string gunId = GunIdAt(guns, o, out mods) ?? (ch == 'g' ? "handmade_pistol" : "heavy_handmade_pistol");
                        body = ch == Cartel.GunChar ? ThreatCost.CartelGun : GunBody;
                        key = ThreatCost.GunKey(body, gunId);
                        gun = GunMods.Spec(gunId, mods ?? new string[0], c);
                    }
                    if (ch == 'b')
                    {
                        string[] none;
                        string weapon = GunIdAt(guns, o, out none) ?? Enemies.RaiderWeapons[raiders % Enemies.RaiderWeapons.Length];
                        raiders++;
                        key = weapon == "crowbar" ? ThreatCost.RaiderCrowbar : weapon == "hatchet" ? ThreatCost.RaiderHatchet : ThreatCost.RaiderPipe;
                    }
                    if (ch == 'r' || ch == 'R') rats = true;
                    Pos at;
                    if (!moved.TryGetValue(o, out at)) at = o;
                    if (!Costs.Has(key)) unpriced++;
                    sum += UnitAt(key, body, gun, at, info);
                    people++;
                }
            for (int i = 0; i < reinforcements && holes.Count > 0; i++)
            {
                sum += UnitAt(ThreatCost.Rat, null, null, holes[i % holes.Count], info);
                people++;
                rats = true;
            }
            return sum * Costs.Crowd(people, rats);
        }


        public static string KeyOf(char ch)
        {
            switch (ch)
            {
                case 't': return PipeKey;
                case 'k': return CleaverKey;
                case 'g': case 'G': return GunBody;
                case 'r': return ThreatCost.Rat;
                case 'R': return ThreatCost.MeatRat;
                case 's': return ThreatCost.Scavenger;
                case 'w': return ThreatCost.GunKey(ThreatCost.Scavenger, "handmade_pistol");
                case 'b': return ThreatCost.RaiderPipe;
                case 'B': return ThreatCost.CampBoss;
                case 'T': return ThreatCost.ThugPipe;
                case 'K': return ThreatCost.ThugKnife;
                case Ledger.BossChar: return ThreatCost.LedgerBoss;
                case Cartel.MeleeChar: return ThreatCost.CartelMelee;
                case Cartel.GunChar: return ThreatCost.CartelGun;
                default: return null;
            }
        }




        public static string[] Bare(string[] map, string chars)
        {
            var rows = new string[map.Length];
            for (int y = 0; y < map.Length; y++)
            {
                char[] row = map[y].ToCharArray();
                for (int x = 0; x < row.Length; x++) if (chars.IndexOf(row[x]) >= 0) row[x] = '.';
                rows[y] = new string(row);
            }
            return rows;
        }





        private static RoomLayout Build(RoomLayout hand, string[] bare, List<Pick> people, bool placed)
        {
            var rows = new char[bare.Length][];
            for (int y = 0; y < bare.Length; y++) rows[y] = bare[y].ToCharArray();

            var order = new List<Pick>(people);
            order.Sort((a, b) =>
            {
                Pos pa = a.At.Pos, pb = b.At.Pos;
                return pa.Y != pb.Y ? pa.Y.CompareTo(pb.Y) : pa.X.CompareTo(pb.X);
            });
            var slots = new List<PersonSlots>();
            var patrols = new List<int[]>();
            int inHoles = 0;
            bool rats = false;
            foreach (Pick p in order)
            {
                if (p.Key == ThreatCost.Rat) rats = true;
                if (p.InHole) { inHoles++; continue; }
                BudgetSlot s = p.At;
                rows[s.Pos.Y][s.Pos.X] = p.Ch;
                if (!placed) continue;
                bool gun = p.GunId != null;
                TraitMask can = gun ? TraitMask.Look : s.Can;
                int[] route = !gun && (s.Can & TraitMask.Patrol) != 0 ? s.Patrol : null;
                if (route == null) can &= ~TraitMask.Patrol;
                if (route != null) patrols.Add(route);
                slots.Add(new PersonSlots { Origin = s.Pos, Spots = new[] { new PersonSpot { Pos = s.Pos, Facing = s.Facing, Can = can, Patrol = route } } });
            }
            var map = new string[rows.Length];
            for (int y = 0; y < rows.Length; y++) map[y] = new string(rows[y]);
            var l = new RoomLayout(rats ? inHoles : hand.Reinforcements, patrols.Count == 0 ? null : patrols.ToArray(), map)
            {
                Private = hand.Private, Corridor = hand.Corridor, Switches = hand.Switches, Fold = hand.Fold
            };
            if (placed) l.People = slots.ToArray();
            return l;
        }





        private static string[] GunLines(List<Pick> people)
        {
            var lines = new List<string>();
            foreach (Pick p in people)
            {
                Pos q = p.At.Pos;
                if (p.Melee != null) lines.Add(q.X + "," + q.Y + "," + p.Melee);
                if (p.GunId == null) continue;
                lines.Add(q.X + "," + q.Y + "," + p.GunId + (p.Mods.Length > 0 ? "," + string.Join(",", p.Mods) : ""));
            }
            return lines.ToArray();
        }


        public static string GunIdAt(string[] guns, Pos p, out string[] mods)
        {
            mods = null;
            if (guns == null) return null;
            foreach (string line in guns)
            {
                string[] f = line.Split(',');
                if (f.Length < 3) continue;
                int x, y;
                if (!int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out x) || !int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out y)) continue;
                if (x != p.X || y != p.Y) continue;
                mods = new string[f.Length - 3];
                Array.Copy(f, 3, mods, 0, mods.Length);
                return f[2];
            }
            return null;
        }


        public static WeaponSpec GunAt(string[] guns, Pos p, RulesConfig c, out string[] mods)
        {
            string id = GunIdAt(guns, p, out mods);
            if (id == null || GunMods.Gun(id) == null) { mods = null; return null; }
            return GunMods.Spec(id, mods, c);
        }








        public static bool Fits(RoomLayout l, string[] guns, RouteNode n, string siteId, ulong seed, RulesConfig c, ref int sneakLeft, out string why)
        {
            why = "";
            bool den = siteId == Sites.DenId && !n.Boss;
            RoomObjective obj = RoomLayout.ObjectiveOf(n.Kind);
            var b = new Battle(new RoomSetup
            {
                Map = l.Map, Loadout = new Loadout(), Patrols = l.Patrols, Private = l.Private, Objective = obj,
                Placement = l.People == null ? null : RoomPlacement.Fixed(l, null), BudgetGuns = guns
            }, c, 1);
            if (!LayoutRules.PeopleStandWell(b, out why)) return false;

            if (l.Patrols != null)
                foreach (int[] r in l.Patrols)
                {
                    Pos far = new Pos(r[2], r[3]);
                    foreach (PersonSlots p in l.People)
                        if (p.Origin != new Pos(r[0], r[1]) && Math.Abs(p.Origin.X - far.X) <= 1 && Math.Abs(p.Origin.Y - far.Y) <= 1) { why = "巡逻路线 " + new Pos(r[0], r[1]) + "→" + far + " 的另一头挨着 " + p.Origin; return false; }
                }
            foreach (Unit u in b.Units)
            {
                if (!den || u.IsAlly || u.Gun == null) continue;
                if (!LayoutRules.GunnerCovered(b, u)) { why = "拿枪的 " + u.Pos + " 没蹲在半掩体后面朝入口"; return false; }
                if (!LayoutRules.FlankPath(b, u, out why)) { why = "拿枪的 " + u.Pos + "：" + why; return false; }
            }
            if (obj == RoomObjective.Fetch)
                foreach (Container x in b.Containers)
                    if (x.Marked && !LayoutRules.Reachable(b, x.Pos)) { why = "要拿的箱子 " + x.Pos + " 走不到"; return false; }
            if (n.Core && den)
            {
                int used;
                bool ok = SneakOk(l, guns, obj, seed, c, Math.Min(SneakStates, Math.Max(1, sneakLeft)), out used);
                sneakLeft -= used;
                if (!ok) { why = "核心房没给潜行留路"; return false; }
            }
            return true;
        }





        public static bool SneakOk(RoomLayout l, string[] guns, RoomObjective obj, ulong seed, RulesConfig c, int maxStates, out int used)
        {
            RulesConfig still = c.Clone();
            still.MaxRounds = 0;
            still.LookTurnChance = 0;
            still.Stealth = false;
            var lo = new Loadout { Left = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, still)), Worn = new[] { ArmorDefs.New(ArmorDefs.Lining, still) } };
            var b = new Battle(new RoomSetup
            {
                Map = l.Map, Loadout = lo, Patrols = l.Patrols, Private = l.Private, Objective = obj,
                Placement = RoomPlacement.Roll(l, seed, c), BudgetGuns = guns
            }, still, 1);
            return LayoutRules.SneakPath(b, SneakRounds, maxStates, out _, out used);
        }





        public const int SneakRounds = 30, SneakStates = 2000;


        public const int SneakTotal = 8000;







        internal static BudgetSlot[] SlotsOf(RoomLayout l, BudgetSlot[] extra)
        {
            var list = new List<BudgetSlot>();
            if (l.People != null)
                foreach (PersonSlots who in l.People)
                {
                    char ch = l.Map[who.Origin.Y][who.Origin.X];
                    bool gunMan = ch == 'g' || ch == 'G';
                    foreach (PersonSpot s in who.Spots)
                        Merge(list, new BudgetSlot { Pos = s.Pos, Facing = s.Facing, Can = s.Can, Patrol = s.Patrol, Gun = gunMan || CoveredLeft(l.Map, s.Pos, s.Facing), Melee = true });
                }
            if (extra != null) foreach (BudgetSlot s in extra) Merge(list, s);
            return list.ToArray();
        }

        private static void Merge(List<BudgetSlot> list, BudgetSlot s)
        {
            foreach (BudgetSlot o in list)
            {
                if (o.Pos != s.Pos) continue;
                o.Can |= s.Can;
                if (o.Patrol == null) o.Patrol = s.Patrol;
                o.Gun |= s.Gun;
                o.Melee |= s.Melee;
                return;
            }
            list.Add(s);
        }

        private static bool CoveredLeft(string[] map, Pos p, Dir f)
        {
            if (f != Dir.Left || p.X < 1) return false;
            char ch = map[p.Y][p.X - 1];
            return ch == 'h' || ch == 'C' || ch == 'M';
        }


        internal static BudgetSlot[] Spots(int flipRows, bool gun, params int[] xy)
        {
            var list = new BudgetSlot[xy.Length / 2];
            for (int i = 0; i < list.Length; i++)
                list[i] = Spot(xy[2 * i], flipRows > 0 ? flipRows - 1 - xy[2 * i + 1] : xy[2 * i + 1], Dir.Left, TraitMask.None, gun);
            return list;
        }


        internal static BudgetSlot Spot(int x, int y, Dir f, TraitMask can, bool gun = false, int toX = -1, int toY = -1)
        {
            return new BudgetSlot { Pos = new Pos(x, y), Facing = f, Can = can, Gun = gun, Melee = true, Patrol = toX < 0 ? null : new[] { x, y, toX, toY } };
        }
    }
}
