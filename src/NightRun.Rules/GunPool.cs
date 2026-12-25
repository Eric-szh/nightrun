using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    public sealed partial class Battle
    {
        private ulong _gunSeed;


        public ulong GunSeedFor(int unitId) { return Placements.Mix(_gunSeed, (ulong)(uint)unitId + 1UL); }
    }


    public enum ModSlot { Stock, Rail, Barrel, Magazine, Under, Special }





    public sealed class GunModDef
    {
        public string Id;
        public ModSlot Slot;
        public string[] Guns;
        public int[] Pct;
        public int[] Flat;
        public int Suppress;
        public string Group;

        public bool External { get { return Slot != ModSlot.Special; } }
    }


    public sealed class VanillaGun
    {
        public string Id;
        public int Caliber;
        public int[] Base;
        public ModSlot[] Slots;

        public string ClassMark, FitsAs;

        public string[] Allowed;
    }






    public static class GunMods
    {
        public const int Fp = 0, Acc = 1, Rec = 2, Rel = 3, Ergo = 4, Style = 5;

        internal static readonly ModSlot[] AllSlots = { ModSlot.Stock, ModSlot.Rail, ModSlot.Barrel, ModSlot.Magazine, ModSlot.Under, ModSlot.Special };


        public static VanillaGun[] Guns { get { return _guns ?? (_guns = Measured()); } }
        private static VanillaGun[] _guns;
        private static VanillaGun[] Measured()
        {
            var l = new List<VanillaGun>();
            GunTable t = GunRegistry.Basic(null);
            foreach (string id in t.Order) if (t.BaseOf(id) != null && GunScoreTable.Of(id) != null) l.Add(t.BaseOf(id));
            return l.ToArray();
        }

        private static readonly string[] Pistols = { "printed_gun", "handmade_pistol", "heavy_handmade_pistol", "glock_receiver" };
        private static readonly string[] Ten = { "heavy_handmade_pistol", "glock_receiver" };
        private static readonly string[] TwentyTwo = { "printed_gun", "handmade_pistol", "stinger_smg" };
        private static readonly string[] Smg = { "smg" };
        private static readonly string[] SmgShotgun = { "smg", "shotgun" };

        private static readonly string[] SmgMags = { "smg", "decker_smg" };
        private static readonly string[] Smgs = { "smg", "decker_smg", "stinger_smg" };
        private static readonly string[] Grips = { "smg", "shotgun", "double_barrel_shotgun", "decker_smg", "stinger_smg" };
        private static readonly string[] Double = { "double_barrel_shotgun" };


        private static GunModDef M(string id, ModSlot slot, string[] guns, int sup, int pfp, int pst, int prel, int prec, int perg, int pacc, int ffp, int fst, int frel, int frec, int ferg, int facc, string group = null)
        {
            return new GunModDef
            {
                Id = id, Slot = slot, Guns = guns, Suppress = sup, Group = group,
                Pct = new[] { pfp, pacc, prec, prel, perg, pst }, Flat = new[] { ffp, facc, frec, frel, ferg, fst }
            };
        }


        public static readonly GunModDef[] Table =
        {
            M("rds", ModSlot.Rail, null, 0, 0, 20, 0, 0, 0, 25, 0, 5, 0, 0, 0, 10),
            M("rds_makeshift", ModSlot.Rail, null, 0, 0, -5, -15, 0, 0, 15, 0, -2, -5, 0, 0, 5),

            M(GunParts.VariableScopeId, ModSlot.Rail, null, 0, 0, 30, 0, 0, -20, 40, 0, 10, 0, 0, -10, 20),
            M("scope_compact", ModSlot.Rail, null, 0, 0, 25, 0, 0, -10, 30, 0, 8, 0, 0, -5, 15),
            M("sight_ar_reflex", ModSlot.Rail, null, 0, 0, 30, 0, 0, 0, 30, 0, 15, 0, 0, 0, 15),
            M("silencer", ModSlot.Barrel, null, 2, 0, 25, 0, 15, -5, 0, 0, 8, 0, 5, -2, 0),
            M("silencer2", ModSlot.Barrel, null, 2, 0, 40, 0, 25, -10, 0, 0, 12, 0, 8, -3, 0),
            M("silencer_makeshift", ModSlot.Barrel, null, 1, 0, -50, -35, 10, -30, 0, 0, -15, -10, 3, -9, 0),
            M("compensator", ModSlot.Barrel, null, 0, 0, 10, 0, 30, -5, 0, 0, 3, 0, 9, -2, 0),
            M("mag_10mm", ModSlot.Magazine, Ten, 0, 10, 0, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0),
            M("mag_10mm_high", ModSlot.Magazine, Ten, 0, 20, 10, 0, 0, -10, 0, 6, 3, 0, 0, -3, 0),
            M("mag_10mm_ext", ModSlot.Magazine, Ten, 0, 40, 20, 0, 0, -15, 0, 12, 6, 0, 0, -5, 0),
            M("mag_22", ModSlot.Magazine, TwentyTwo, 0, 15, 0, 0, 0, 0, 0, 5, 0, 0, 0, 0, 0),
            M("mag_22_high", ModSlot.Magazine, TwentyTwo, 0, 30, 10, 0, 0, -10, 0, 9, 3, 0, 0, -3, 0),
            M("mag_22_ext", ModSlot.Magazine, TwentyTwo, 0, 60, 20, 0, 0, -20, 0, 18, 6, 0, 0, -6, 0),
            M("mag_10mm_smg", ModSlot.Magazine, SmgMags, 0, 12, 0, 0, 0, 0, 0, 4, 0, 0, 0, 0, 0),
            M("mag_10mm_smg_high", ModSlot.Magazine, SmgMags, 0, 25, 10, 0, 0, -10, 0, 8, 3, 0, 0, -3, 0),
            M("mag_10mm_smg_box", ModSlot.Magazine, SmgMags, 0, 75, 20, -15, 0, -20, 0, 20, 6, -5, 0, -6, 0),
            M("laser", ModSlot.Under, null, 0, 0, 20, 0, 0, 20, 0, 0, 6, 0, 0, 6, 0),
            M("laser2", ModSlot.Under, null, 0, 0, 25, 0, 0, 25, 10, 0, 8, 0, 0, 8, 3),
            M("laser_toy", ModSlot.Under, null, 0, 0, -10, -15, 0, 15, 0, 0, -3, -5, 0, 5, 0),
            M("bipod", ModSlot.Under, Smgs, 0, 0, 0, 0, 40, -20, 0, 0, 0, 0, 12, -6, 0),
            M("gl", ModSlot.Under, Smg, 0, 75, 30, 0, 25, -75, 0, 20, 9, 0, 8, -20, 0),
            M("grip", ModSlot.Under, Grips, 0, 0, 15, 0, 15, 15, 0, 0, 5, 0, 5, 5, 0),
            M("grip_express", ModSlot.Under, Grips, 0, 0, 15, 0, 10, 20, 0, 0, 5, 0, 3, 7, 0),
            M("stock", ModSlot.Stock, SmgShotgun, 0, 0, 20, 0, 50, -30, 0, 0, 6, 0, 15, -9, 0),
            M("short_stock", ModSlot.Stock, SmgShotgun, 0, 0, 20, 0, 20, 10, 0, 0, 6, 0, 6, 3, 0),

            M("double_barrel_stock", ModSlot.Stock, Double, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 35, 40, 0),
            M(GunParts.PistolGripId, ModSlot.Stock, Double, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 25, 50, 0),
            M("internal_springs", ModSlot.Special, null, 0, 0, 0, 25, 0, 0, 0, 0, 0, 10, 0, 0, 0, "internal_springs"),
            M("internal_springs_improved", ModSlot.Special, null, 0, 0, 0, 12, 0, 0, 0, 0, 0, 5, 0, 0, 0, "internal_springs"),
            M("trigger_group", ModSlot.Special, null, 0, 0, 0, 0, 0, 25, 0, 0, 0, 0, 0, 8, 0),
            M("match_barrel", ModSlot.Special, null, 0, 0, 0, 0, 0, 0, 35, 0, 0, 0, 0, 0, 10),
            M("pistol_switch", ModSlot.Special, Pistols, 0, 90, 0, -25, -90, 0, 0, 25, 0, -8, -25, 0, 0),
            M("ammo_display", ModSlot.Special, null, 0, 0, 30, 15, 0, 15, 0, 0, 9, 5, 0, 5, 0),
            M("grip_gel", ModSlot.Special, null, 0, 0, 0, 0, 0, 30, 0, 0, 0, 0, 0, 9, 0),
        };


        public const int SpecialSlots = 3;


        public static int Repairability(string gunId)
        {
            switch (gunId)
            {
                case "printed_gun": case "handmade_pistol": return 100;
                case "double_barrel_shotgun": return 85;
                case "stinger_smg": return 75;
                case "decker_smg": return 70;
                case "heavy_handmade_pistol": return 80;
                case "glock_receiver": return 65;
                case "revolver": return 60;
                case "smg": return 40;
                case "shotgun": return 35;
                default:
                    OwnGunDef own = OwnGuns.Find(gunId);
                    return own != null ? own.Repairability : 0;
            }
        }


        public static VanillaGun Gun(string id) { return GunRegistry.Basic(null).BaseOf(id); }

        public static GunModDef Find(string id) { foreach (GunModDef m in Table) if (m.Id == id) return m; return null; }


        public static bool Fits(VanillaGun g, GunModDef m)
        {
            if (g == null || m == null || Array.IndexOf(g.Slots, m.Slot) < 0) return false;
            if (g.Allowed != null) return Array.IndexOf(g.Allowed, m.Id) >= 0;
            return m.Guns == null || Array.IndexOf(m.Guns, g.FitsAs ?? g.Id) >= 0;
        }


        public static bool Legal(string gunId, string[] mods) { return Legal(Gun(gunId), mods); }

        public static bool Legal(VanillaGun g, string[] mods)
        {
            if (g == null) return false;
            if (mods == null) return true;
            var slots = new int[6];
            var seen = new HashSet<string>();
            var groups = new HashSet<string>();
            foreach (string id in mods)
            {
                GunModDef m = Find(id);
                if (!Fits(g, m) || !seen.Add(id)) return false;
                if (m.Group != null && !groups.Add(m.Group)) return false;
                int n = ++slots[(int)m.Slot];
                if (n > (m.Slot == ModSlot.Special ? SpecialSlots : 1)) return false;
            }
            return true;
        }


        public static int[] Stats(string gunId, string[] mods, int condPct = 0) { return Stats(Gun(gunId), mods, condPct); }

        public static int[] Stats(VanillaGun g, string[] mods, int condPct = 0)
        {
            if (g == null) return null;
            var pct = new int[6];
            var flat = new int[6];
            if (mods != null)
                foreach (string id in mods)
                {
                    GunModDef m = Find(id);
                    if (m == null) continue;
                    for (int k = 0; k < 6; k++) { pct[k] += m.Pct[k]; flat[k] += m.Flat[k]; }
                }
            var s = new int[6];
            for (int k = 0; k < 6; k++) s[k] = g.Base[k] * (100 + condPct + pct[k]) / 100 + flat[k];
            return s;
        }





        public static WeaponSpec Spec(string gunId, string[] mods, RulesConfig c, GunTable table = null)
        {
            if (table == null) table = GunRegistry.For(c);
            return Spec(table.BaseOf(gunId), mods, c, table);
        }

        public static WeaponSpec Spec(VanillaGun g, string[] mods, RulesConfig c, GunTable table = null)
        {
            if (g == null) return null;
            int[] s = Stats(g, mods);
            int external = 0, sup = 0;
            MagInfo mag = null;
            bool redDot = false, gel = false, owl = false, laser = false, toy = false;
            bool grip = mods != null && Array.IndexOf(mods, GunParts.PistolGripId) >= 0;
            if (mods != null)
                foreach (string id in mods)
                {
                    GunModDef m = Find(id);
                    if (m == null) continue;
                    if (m.External) external++;
                    if (m.Suppress > sup) sup = m.Suppress;
                    if (m.Slot == ModSlot.Magazine) mag = new MagInfo { Id = m.Id, FirepowerPct = m.Pct[Fp] };
                    if (Abilities.IsWatchSight(id)) redDot = true;
                    if (id == Abilities.GripGelId) gel = true;
                    if (id == Abilities.NightOwlId) owl = true;
                    if (id == Abilities.LaserId) laser = true;
                    if (id == Abilities.LaserToyId) toy = true;
                }

            bool gl = mods != null && Array.IndexOf(mods, Abilities.UnderGlId) >= 0;
            if (gl) s[Fp] = Stats(g, Array.FindAll(mods, m => m != Abilities.UnderGlId))[Fp];
            WeaponSpec w = Weapons.Gun(g.Id, g.Caliber, s[Fp], s[Acc], s[Rec], s[Rel], s[Ergo], c, 0, external, sup, new GunTraits { Style = s[Style], Mag = mag, ClassMark = g.ClassMark, PistolGrip = grip }, table ?? GunRegistry.For(c));
            w.Parts = mods == null ? GunPart.None : GunParts.Of(id => Array.IndexOf(mods, id) >= 0);
            w.RedDot = redDot; w.GripGel = gel; w.NightOwl = owl; w.LaserOnGun = laser; w.LaserPointer = toy;
            w.UnderGL = gl;
            return w;
        }









        public static int PrintedBase(int baseStat, int vanillaBase, RulesConfig c)
        {
            if (vanillaBase <= 0 || baseStat <= vanillaBase || c.PrintFalloffPct <= 0) return baseStat;
            long more = baseStat - vanillaBase;
            if (100L * more <= (long)c.PrintTailFromPct * vanillaBase || c.PrintTailPct <= 0)
            {
                long den = 100L * vanillaBase + c.PrintFalloffPct * more;
                return vanillaBase + (int)((100L * vanillaBase * more + den / 2) / den);
            }
            double x = (double)more / vanillaBase, k = c.PrintFalloffPct / 100.0, x0 = c.PrintTailFromPct / 100.0, a = c.PrintTailPct / 100.0;
            double s = 1 / ((1 + k * x0) * (1 + k * x0)), d = x - x0;
            double s1 = s * c.PrintTailFastPct / 100.0, span = c.PrintTailFastSpanPct / 100.0;
            double y = x0 / (1 + k * x0) + (span > 0 ? s1 * span * (1 - 1 / (1 + d / span)) : 0) + a * Math.Log(1 + d * (s - s1) / a);
            return vanillaBase + (int)Math.Floor(vanillaBase * y + 0.5);
        }








        public static int NightStat(int current, int baseStat, int vanillaBase, int sumPct, int sumFlat, int dropPct, int dropFlat, RulesConfig c)
        {
            int eff = PrintedBase(baseStat, vanillaBase, c);
            if (eff == baseStat && dropPct == 0 && dropFlat == 0) return current;
            foreach (int cond in new[] { 0, 15, -15, 30, -30 })
                if (baseStat * (100 + cond + sumPct) / 100 + sumFlat == current)
                    return eff * (100 + cond + sumPct - dropPct) / 100 + sumFlat - dropFlat;
            return current - (baseStat - eff) * (100 + sumPct) / 100 - eff * dropPct / 100 - dropFlat;
        }





        public static List<string[]> Combos(string gunId, int maxMods) { return Combos(Gun(gunId), maxMods); }

        public static List<string[]> Combos(VanillaGun g, int maxMods)
        {
            var list = new List<string[]>();
            if (g == null) return list;
            var fits = new List<string>();
            foreach (GunModDef m in Table) if (Fits(g, m)) fits.Add(m.Id);
            Subsets(g, fits, 0, new List<string>(), Math.Max(0, maxMods), list);
            return list;
        }

        private static void Subsets(VanillaGun g, List<string> all, int from, List<string> cur, int max, List<string[]> outList)
        {
            outList.Add(cur.ToArray());
            if (cur.Count >= max) return;
            for (int i = from; i < all.Count; i++)
            {
                cur.Add(all[i]);
                if (Legal(g, cur.ToArray())) Subsets(g, all, i + 1, cur, max, outList);
                cur.RemoveAt(cur.Count - 1);
            }
        }
    }


    public sealed class GunCandidate
    {
        public string GunId;
        public string[] Mods;
        public double Score;
        public int Tier;
        public bool Bare;
        public WeaponSpec BareSpec;
        public string Pool;
    }


    public sealed class GunPick
    {
        public string GunId;
        public string[] Mods;
        public WeaponSpec Weapon;
        public double Score;
        public int Tier;
        public bool Bare;
    }


    public enum GunUser { Other, Merc, Cartel }














    public sealed class GunPool
    {

        public const string Tier1Gun = "heavy_handmade_pistol", Tier2Gun = "glock_receiver", Tier3Gun = "smg";

        public readonly List<GunCandidate> Candidates = new List<GunCandidate>();

        public double[] Bounds = new double[3];

        public readonly VanillaGun[] PoolGuns;
        private readonly RulesConfig _cfg;
        private readonly GunTable _table;
        private readonly BareList _bare;


        private static volatile BareList _now = BareList.None;
        internal static BareList Bare { get { return _now; } }


        public static void SetBareGuns(IEnumerable<WeaponSpec> guns) { _now = new BareList(guns, _now.Missing); }


        public static void SetMissing(IEnumerable<string> ids)
        {
            var next = new BareList(null, ids);
            if (string.Join("\n", next.Missing) != string.Join("\n", _now.Missing)) _now = new BareList(_now.Guns, next.Missing);
        }


        public static List<WeaponSpec> BareGuns { get { return new List<WeaponSpec>(_now.Guns); } }

        private static GunPool _cached;
        private static string _cachedPrint, _cachedTable;
        private static BareList _cachedBare;



        private static readonly object Gate = GunScores.Gate;


        private List<GunCandidate>[,] _byGunTier;
        private readonly List<GunCandidate> _bareC = new List<GunCandidate>();

        public bool HasBare { get; private set; }

        public readonly List<GunCandidate> MgCandidates = new List<GunCandidate>();

        private GunPool(RulesConfig c, GunTable table, BareList bare)
        {
            _cfg = c; _table = table; _bare = bare;
            var l = new List<VanillaGun>();
            foreach (string id in table.Order)
                if (table.BaseOf(id) != null && table.EnemyPoolOf(id) != "none" && Array.IndexOf(bare.Missing, id) < 0) l.Add(table.BaseOf(id));
            PoolGuns = l.ToArray();
        }


        public static GunPool For(RulesConfig c) { if (c == null) c = Placements.Default; return For(c, GunRegistry.For(c), _now); }




        public static GunPool For(RulesConfig c, GunTable table, BareList bare)
        {
            lock (Gate)
            {
                string print = GunScores.Print(c);
                if (_cached != null && _cachedPrint == print && _cachedTable == table.Key && ReferenceEquals(_cachedBare, bare)) return _cached;
                var pool = new GunPool(c, table, bare);
                pool.Build();
                _cached = pool;
                _cachedPrint = print;
                _cachedTable = table.Key;
                _cachedBare = bare;
                return pool;
            }
        }


        public static void ClearCaches()
        {
            lock (Gate) { GunScores.Clear(); _cached = null; _cachedPrint = null; _cachedTable = null; _cachedBare = null; }
        }


        public static int CachedScores { get { return GunScores.Cached; } }


        public static double Score(WeaponSpec w, RulesConfig c) { return GunScores.Of(w, GunRegistry.For(c), c); }


        private double Raw(WeaponSpec w) { return GunScores.Of(w, _table, _cfg); }



        public double ScoreOf(WeaponSpec w)
        {
            double s = Raw(w);
            return s > 0 || _table.IsBasic || w.EatsCells ? s : GunScores.Of(w, GunRegistry.Basic(_cfg), _cfg);
        }


        public static double BareScore(string gunId, RulesConfig c)
        {
            GunTable basic = GunRegistry.Basic(c);
            return GunScores.Of(GunMods.Spec(gunId, new string[0], c, basic), basic, c);
        }

        private WeaponSpec SpecOf(GunCandidate x) { return x.Bare ? x.BareSpec : GunMods.Spec(x.GunId, x.Mods, _cfg, _table); }


        public GunPick Take(GunCandidate x)
        {
            return new GunPick { GunId = x.GunId, Mods = x.Bare ? new string[0] : (string[])x.Mods.Clone(), Weapon = x.Bare ? x.BareSpec.Clone() : SpecOf(x), Score = x.Score, Tier = x.Tier, Bare = x.Bare };
        }


        public GunKind KindOf(GunCandidate x) { return SpecOf(x).Kind; }


        public int TierOf(double score)
        {
            if (score >= Bounds[2]) return 3;
            if (score >= Bounds[1]) return 2;
            if (score >= Bounds[0]) return 1;
            return 0;
        }

        private void Build()
        {
            Bounds[0] = BareScore(Tier1Gun, _cfg);
            Bounds[1] = BareScore(Tier2Gun, _cfg);
            Bounds[2] = BareScore(Tier3Gun, _cfg);
            if (_cfg.EnemyForeignGuns) foreach (WeaponSpec w in _bare.Guns)
            {
                string who = _table.EnemyPoolOf(w.Id);
                if (_table.BaseOf(w.Id) != null || who == "none") continue;
                double s = Raw(w);
                if (s <= 0) continue;
                (w.Kind == GunKind.Mg ? MgCandidates : _bareC).Add(new GunCandidate { GunId = w.Id, Mods = new string[0], Score = s, Tier = TierOf(s), Bare = true, BareSpec = w, Pool = who });
                HasBare = true;
            }
            BuildCombos();
        }





        private void BuildCombos()
        {
            int ng = PoolGuns.Length;
            _byGunTier = new List<GunCandidate>[ng, 4];
            for (int i = 0; i < ng; i++)
            {
                for (int t = 0; t < 4; t++) _byGunTier[i, t] = new List<GunCandidate>();
                VanillaGun g = PoolGuns[i];
                string who = _table.EnemyPoolOf(g.Id);
                foreach (string[] mods in GunMods.Combos(g, _cfg.EnemyGunMaxMods))
                {
                    WeaponSpec spec = GunMods.Spec(g, mods, _cfg, _table);
                    double s = Raw(spec);
                    if (s <= 0) continue;
                    var x = new GunCandidate { GunId = g.Id, Mods = mods, Score = s, Tier = TierOf(s), Pool = who };
                    if (spec.Kind == GunKind.Mg) { MgCandidates.Add(x); continue; }
                    if (!UpgradeOnly(x)) _byGunTier[i, x.Tier].Add(x);
                    Candidates.Add(x);
                }
            }
            Candidates.AddRange(_bareC);
            if (Candidates.Count == 0) return;
            MinScore = double.MaxValue; MaxScore = double.MinValue;
            foreach (GunCandidate x in Candidates) { if (x.Score < MinScore) MinScore = x.Score; if (x.Score > MaxScore) MaxScore = x.Score; }
        }


        public List<GunCandidate> InTier(int tier)
        {
            var list = new List<GunCandidate>();
            foreach (GunCandidate x in Candidates) if (x.Tier == tier) list.Add(x);
            return list;
        }


        public int VanillaGunsIn(int tier)
        {
            int n = 0;
            for (int i = 0; i < PoolGuns.Length; i++) if (_byGunTier[i, tier].Count > 0) n++;
            return n;
        }


        public int CountIn(int tier, int gunIndex) { return _byGunTier[gunIndex, tier].Count; }





        public double[] GunWeights(int tier)
        {
            int ng = PoolGuns.Length;
            var w = new double[ng];
            double t = Math.Max(1, _cfg.GunPoolTempPct) / 100.0, sum = 0;
            for (int i = 0; i < ng; i++)
            {
                int n = _byGunTier[i, tier].Count;
                w[i] = n > 0 ? Math.Exp(Math.Log(n) / t) : 0;
                sum += w[i];
            }
            if (sum > 0) for (int i = 0; i < ng; i++) w[i] /= sum;
            return w;
        }


        private static bool UpgradeOnly(GunCandidate x) { return SignatureGuns.Of(x.GunId, null) != null; }


        public List<GunCandidate> BareIn(int tier)
        {
            var list = new List<GunCandidate>();
            foreach (GunCandidate x in _bareC) if (x.Tier == tier && !UpgradeOnly(x)) list.Add(x);
            return list;
        }


        public double BarePct(int tier)
        {
            int bare = BareIn(tier).Count, based = VanillaGunsIn(tier);
            if (bare == 0) return 0;
            if (based == 0) return 100;
            return Math.Min(Math.Max(0, _cfg.GunPoolForeignMaxPct), 100.0 * bare / (bare + based));
        }




        public GunPick Pick(int tier, ulong seed)
        {
            if (tier < 0 || tier > 3) return null;
            var rng = new Rng(Placements.Mix(seed, 0x47554E504F4FUL));
            List<GunCandidate> bare = BareIn(tier);
            var guns = new List<int>();
            for (int i = 0; i < PoolGuns.Length; i++) if (_byGunTier[i, tier].Count > 0) guns.Add(i);
            if (bare.Count == 0 && guns.Count == 0) return null;
            int fp = (int)Math.Round(BarePct(tier) * 10);
            if (bare.Count > 0 && (guns.Count == 0 || rng.Permille(fp)))
            {
                return Take(bare[rng.Next(bare.Count)]);
            }

            double[] w = GunWeights(tier);
            double roll = rng.Next(1000000) / 1000000.0, acc = 0;
            int gi = guns[guns.Count - 1];
            foreach (int i in guns) { acc += w[i]; if (roll < acc) { gi = i; break; } }
            List<GunCandidate> mine = _byGunTier[gi, tier];
            return Take(mine[rng.Next(mine.Count)]);
        }




        public double MinScore, MaxScore;


        public double Mid(int tier)
        {
            tier = Math.Max(0, Math.Min(3, tier));
            double lo = tier == 0 ? MinScore : Bounds[tier - 1], hi = tier == 3 ? MaxScore : Bounds[tier];
            return (lo + hi) / 2;
        }





        public void Window(int startTier, int level, out double lo, out double hi)
        {
            int half = Math.Max(0, Math.Min(3, startTier)) * 2 + Math.Max(0, level);
            if (half >= 6) half = 6;
            int t = half / 2;
            if (half % 2 == 0)
            {
                lo = t == 0 ? double.MinValue : Bounds[t - 1];
                hi = t == 3 ? double.MaxValue : Bounds[t];
            }
            else
            {
                lo = Mid(t);
                hi = Mid(t + 1);
            }
        }


        private bool OneHanded(GunCandidate x) { return !SpecOf(x).TwoHanded; }


        private static bool Allowed(string pool, GunUser user) { return user == GunUser.Cartel || pool != "cartel" && (user == GunUser.Merc || pool != "cartel_mercs"); }



        public List<GunCandidate> InWindow(double lo, double hi, bool oneHanded, GunUser user, bool upgraded = false, bool mg = false)
        {
            var list = new List<GunCandidate>();
            for (int pass = 0; pass < (mg ? 2 : 1); pass++)
                foreach (GunCandidate x in pass == 0 ? Candidates : MgCandidates)
                    if (x.Score >= lo && x.Score < hi && (!oneHanded || OneHanded(x)) && Allowed(x.Pool, user)
                        && (upgraded || !UpgradeOnly(x))) list.Add(x);
            return list;
        }










        public GunPick PickUp(int startTier, int level, ulong seed, bool oneHanded = false, double floor = double.MinValue, bool own = false, bool mg = false)
        {
            bool floored = floor > double.MinValue;
            if (level <= 0 && !oneHanded && !floored && own && !mg) return Pick(startTier, seed);
            GunUser user = own ? GunUser.Cartel : GunUser.Other;
            double lo, hi;
            Window(startTier, level, out lo, out hi);
            List<GunCandidate> all = InWindow(Math.Max(lo, floor), hi, oneHanded, user, level > 0, mg);
            for (int back = level - 1; !floored && all.Count == 0 && back >= 0; back--) { Window(startTier, back, out lo, out hi); all = InWindow(lo, hi, oneHanded, user, level > 0, mg); }
            if (all.Count == 0) return null;
            var rng = new Rng(Placements.Mix(seed, 0x47554E504F4FUL));
            var bare = new List<GunCandidate>();
            int ng = PoolGuns.Length;
            var byGun = new List<GunCandidate>[ng];
            for (int i = 0; i < ng; i++) byGun[i] = new List<GunCandidate>();
            foreach (GunCandidate x in all)
            {
                if (x.Bare) { bare.Add(x); continue; }
                for (int i = 0; i < ng; i++) if (PoolGuns[i].Id == x.GunId) { byGun[i].Add(x); break; }
            }
            var guns = new List<int>();
            for (int i = 0; i < ng; i++) if (byGun[i].Count > 0) guns.Add(i);
            double fpct = bare.Count == 0 ? 0 : guns.Count == 0 ? 100 : Math.Min(Math.Max(0, _cfg.GunPoolForeignMaxPct), 100.0 * bare.Count / (bare.Count + guns.Count));
            if (bare.Count > 0 && (guns.Count == 0 || rng.Permille((int)Math.Round(fpct * 10))))
            {
                return Take(bare[rng.Next(bare.Count)]);
            }
            double t = Math.Max(1, _cfg.GunPoolTempPct) / 100.0, sum = 0;
            var w = new double[ng];
            foreach (int i in guns) { w[i] = Math.Exp(Math.Log(byGun[i].Count) / t); sum += w[i]; }
            double roll = rng.Next(1000000) / 1000000.0 * sum, acc = 0;
            int gi = guns[guns.Count - 1];
            foreach (int i in guns) { acc += w[i]; if (roll < acc) { gi = i; break; } }
            return Take(byGun[gi][rng.Next(byGun[gi].Count)]);
        }
    }
}
