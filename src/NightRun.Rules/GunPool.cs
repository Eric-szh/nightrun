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

        private static readonly ModSlot[] AllSlots = { ModSlot.Stock, ModSlot.Rail, ModSlot.Barrel, ModSlot.Magazine, ModSlot.Under, ModSlot.Special };


        private static VanillaGun G(string id, int cal, int fp, int st, int rel, int rec, int erg, int acc, params ModSlot[] slots)
        {
            return new VanillaGun { Id = id, Caliber = cal, Base = new[] { fp, acc, rec, rel, erg, st }, Slots = slots.Length == 0 ? AllSlots : slots };
        }


        public static readonly VanillaGun[] Guns =
        {
            G("printed_gun", 22, 15, 5, 15, 55, 40, 15),
            G("handmade_pistol", 22, 20, 15, 30, 65, 50, 30),
            G("heavy_handmade_pistol", 10, 30, 30, 34, 30, 40, 40),
            G("glock_receiver", 10, 30, 40, 42, 35, 50, 45),
            G("smg", 10, 65, 55, 65, 25, 60, 50),
            G("shotgun", 12, 85, 75, 75, 30, 45, 50),
            G("revolver", 45, 36, 50, 50, 38, 55, 52, ModSlot.Rail),

            G("double_barrel_shotgun", 12, 28, 35, 60, 0, 0, 20, ModSlot.Stock, ModSlot.Rail, ModSlot.Under, ModSlot.Special),
            G("decker_smg", 10, 60, 40, 40, 18, 50, 45, ModSlot.Rail, ModSlot.Barrel, ModSlot.Magazine, ModSlot.Under, ModSlot.Special),
            G("stinger_smg", 22, 30, 32, 36, 55, 48, 35, ModSlot.Rail, ModSlot.Barrel, ModSlot.Magazine, ModSlot.Under, ModSlot.Special),
        };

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


        public static VanillaGun Gun(string id)
        {
            foreach (VanillaGun g in Guns) if (g.Id == id) return g;
            foreach (VanillaGun g in Own) if (g.Id == id) return g;
            return null;
        }


        public static readonly VanillaGun[] Own = BuildOwn();

        private static VanillaGun[] BuildOwn()
        {
            var l = new List<VanillaGun>();
            foreach (OwnGunDef d in OwnGuns.All) if (d.EnemyPool) l.Add(OwnGuns.AsPoolGun(d));
            return l.ToArray();
        }


        public static bool Vanilla(string id) { foreach (VanillaGun g in Guns) if (g.Id == id) return true; return false; }


        public static VanillaGun[] PoolGuns(RulesConfig c)
        {
            if (c == null || !c.OwnGuns || Own.Length == 0) return Guns;
            var l = new List<VanillaGun>(Guns);
            l.AddRange(Own);
            return l.ToArray();
        }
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





        public static WeaponSpec Spec(string gunId, string[] mods, RulesConfig c) { return Spec(Gun(gunId), mods, c); }

        public static WeaponSpec Spec(VanillaGun g, string[] mods, RulesConfig c)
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
            WeaponSpec w = Weapons.Gun(g.Id, g.Caliber, s[Fp], s[Acc], s[Rec], s[Rel], s[Ergo], c, 0, external, sup, new GunTraits { Style = s[Style], Mag = mag, ClassMark = g.ClassMark, PistolGrip = grip });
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





        public static List<string[]> Combos(string gunId, int maxMods)
        {
            var list = new List<string[]>();
            VanillaGun g = Gun(gunId);
            if (g == null) return list;
            var fits = new List<string>();
            foreach (GunModDef m in Table) if (Fits(g, m)) fits.Add(m.Id);
            Subsets(gunId, fits, 0, new List<string>(), Math.Max(0, maxMods), list);
            return list;
        }

        private static void Subsets(string gunId, List<string> all, int from, List<string> cur, int max, List<string[]> outList)
        {
            outList.Add(cur.ToArray());
            if (cur.Count >= max) return;
            for (int i = from; i < all.Count; i++)
            {
                cur.Add(all[i]);
                if (Legal(gunId, cur.ToArray())) Subsets(gunId, all, i + 1, cur, max, outList);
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
        public bool Foreign;
        public WeaponSpec ForeignSpec;
    }


    public sealed class GunPick
    {
        public string GunId;
        public string[] Mods;
        public WeaponSpec Weapon;
        public double Score;
        public int Tier;
        public bool Foreign;
    }













    public sealed class GunPool
    {

        public const string Tier1Gun = "heavy_handmade_pistol", Tier2Gun = "glock_receiver", Tier3Gun = "smg";

        public readonly List<GunCandidate> Candidates = new List<GunCandidate>();

        public double[] Bounds = new double[3];

        public readonly VanillaGun[] PoolGuns;
        private readonly RulesConfig _cfg;


        private static readonly List<WeaponSpec> _foreign = new List<WeaponSpec>();
        private static int _foreignVersion;


        public static void SetForeign(IEnumerable<WeaponSpec> guns)
        {
            _foreign.Clear();
            if (guns != null)
                foreach (WeaponSpec w in guns)
                    if (w != null && w.IsGun && GunMods.Gun(w.Id) == null) _foreign.Add(w.Clone());
            _foreignVersion++;
        }


        public static List<WeaponSpec> Foreign { get { return new List<WeaponSpec>(_foreign); } }

        private static readonly Dictionary<string, double> _scores = new Dictionary<string, double>();
        private static string _scoreCfg;
        private static RulesConfig _lastCfg;
        private static string _lastPrint;
        private static GunPool _cached;
        private static string _cachedPrint;
        private static int _cachedVersion = -1;




        private static readonly object Gate = new object();


        private volatile bool _vanillaDone;
        private List<GunCandidate>[,] _byGunTier;
        private readonly List<GunCandidate> _foreignC = new List<GunCandidate>();

        public readonly List<GunCandidate> MgCandidates = new List<GunCandidate>();

        private GunPool(RulesConfig c) { _cfg = c; PoolGuns = GunMods.PoolGuns(c); }





        private static string Print(RulesConfig c)
        {
            lock (Gate) return PrintLocked(c);
        }

        private static string PrintLocked(RulesConfig c)
        {
            if (ReferenceEquals(c, _lastCfg) && _lastPrint != null) return _lastPrint;
            var sb = new System.Text.StringBuilder();
            foreach (System.Reflection.FieldInfo f in typeof(RulesConfig).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                Type t = f.FieldType;
                if (!t.IsPrimitive && !t.IsEnum && t != typeof(string)) continue;
                sb.Append(f.GetValue(c)).Append('|');
            }
            sb.Append(string.Join(",", c.GunScoreStartWeights)).Append('|');
            sb.Append(string.Join(",", c.GunTierPct)).Append('|').Append(string.Join(",", c.CritCapTierPct)).Append('|');
            foreach (GunClassDef d in c.GunClasses)
                foreach (System.Reflection.FieldInfo f in typeof(GunClassDef).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    object x = f.GetValue(d);
                    sb.Append(x is int[] ? string.Join(",", (int[])x) : Convert.ToString(x)).Append('|');
                }
            _lastCfg = c;
            _lastPrint = sb.ToString();
            return _lastPrint;
        }




        public static GunPool For(RulesConfig c)
        {
            if (c == null) c = Placements.Default;
            lock (Gate)
            {
                string print = Print(c);
                if (_cached != null && _cachedPrint == print && _cachedVersion == _foreignVersion) return _cached;
                var pool = new GunPool(c);
                pool.Build();
                _cached = pool;
                _cachedPrint = print;
                _cachedVersion = _foreignVersion;
                return pool;
            }
        }


        public static void ClearCaches()
        {
            lock (Gate)
            {
                _scores.Clear(); _scoreCfg = null; _lastCfg = null; _lastPrint = null;
                _cached = null; _cachedPrint = null; _cachedVersion = -1;
            }
        }


        public static int CachedScores { get { return _scores.Count; } }





        public static double Score(WeaponSpec w, RulesConfig c)
        {
            lock (Gate)
            {
                string print = Print(c);
                if (_scoreCfg != print) { _scores.Clear(); LoadTable(c); _scoreCfg = print; }
                string key = GunScore.FullKey(w);
                double s;
                if (!_scores.TryGetValue(key, out s))
                {

                    s = !GunMods.Vanilla(w.Id) ? GunScoreFormula.Score(w) : GunScore.Measure(w, c, c.GunScoreSel, c.GunScoreRuns);
                    _scores[key] = s;
                }
                return s;
            }
        }


        private static void LoadTable(RulesConfig c)
        {
            foreach (VanillaGun g in GunMods.Guns)
            {
                ushort[] t = GunScoreTable.Of(g.Id);
                List<string[]> combos = GunMods.Combos(g.Id, GunScoreTable.MaxMods);
                if (t == null || t.Length != combos.Count) continue;
                for (int i = 0; i < t.Length; i++) _scores[GunScore.FullKey(GunMods.Spec(g.Id, combos[i], c))] = t[i] / 10.0;
            }
            if (GunScoreTable.Boss > 0) _scores[GunScore.FullKey(Enemies.CampBossWeapon(c))] = GunScoreTable.Boss / 10.0;
        }


        public static double BareScore(string gunId, RulesConfig c) { return Score(GunMods.Spec(gunId, new string[0], c), c); }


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
            if (_cfg.EnemyForeignGuns) foreach (WeaponSpec w in Foreign)
            {
                double s = Score(w, _cfg);
                if (s <= 0) continue;
                (w.Kind == GunKind.Mg ? MgCandidates : _foreignC).Add(new GunCandidate { GunId = w.Id, Mods = new string[0], Score = s, Tier = TierOf(s), Foreign = true, ForeignSpec = w });
            }
        }





        public void EnsureVanilla()
        {
            if (_vanillaDone) return;
            lock (Gate) EnsureVanillaLocked();
        }

        private void EnsureVanillaLocked()
        {
            if (_vanillaDone) return;
            int ng = PoolGuns.Length;
            _byGunTier = new List<GunCandidate>[ng, 4];
            for (int i = 0; i < ng; i++)
            {
                for (int t = 0; t < 4; t++) _byGunTier[i, t] = new List<GunCandidate>();
                VanillaGun g = PoolGuns[i];
                foreach (string[] mods in GunMods.Combos(g.Id, _cfg.EnemyGunMaxMods))
                {
                    WeaponSpec spec = GunMods.Spec(g.Id, mods, _cfg);
                    double s = Score(spec, _cfg);
                    var x = new GunCandidate { GunId = g.Id, Mods = mods, Score = s, Tier = TierOf(s) };
                    if (spec.Kind == GunKind.Mg) { MgCandidates.Add(x); continue; }
                    _byGunTier[i, x.Tier].Add(x);
                    Candidates.Add(x);
                }
            }
            Candidates.AddRange(_foreignC);
            _vanillaDone = true;
        }


        public List<GunCandidate> InTier(int tier)
        {
            EnsureVanilla();
            var list = new List<GunCandidate>();
            foreach (GunCandidate x in Candidates) if (x.Tier == tier) list.Add(x);
            return list;
        }


        public int VanillaGunsIn(int tier)
        {
            EnsureVanilla();
            int n = 0;
            for (int i = 0; i < PoolGuns.Length; i++) if (_byGunTier[i, tier].Count > 0) n++;
            return n;
        }


        public int CountIn(int tier, int gunIndex) { EnsureVanilla(); return _byGunTier[gunIndex, tier].Count; }





        public double[] GunWeights(int tier)
        {
            EnsureVanilla();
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


        private static bool UpgradeOnly(GunCandidate x) { return x.Foreign && SignatureGuns.Of(x.GunId, null) != null; }


        public List<GunCandidate> ForeignIn(int tier)
        {
            var list = new List<GunCandidate>();
            foreach (GunCandidate x in _foreignC) if (x.Tier == tier && !UpgradeOnly(x)) list.Add(x);
            return list;
        }


        public double ForeignPct(int tier)
        {
            int foreign = ForeignIn(tier).Count, vanilla = VanillaGunsIn(tier);
            if (foreign == 0) return 0;
            if (vanilla == 0) return 100;
            return Math.Min(Math.Max(0, _cfg.GunPoolForeignMaxPct), 100.0 * foreign / (foreign + vanilla));
        }




        public GunPick Pick(int tier, ulong seed)
        {
            if (tier < 0 || tier > 3) return null;
            EnsureVanilla();
            var rng = new Rng(Placements.Mix(seed, 0x47554E504F4FUL));
            List<GunCandidate> foreign = ForeignIn(tier);
            var guns = new List<int>();
            for (int i = 0; i < PoolGuns.Length; i++) if (_byGunTier[i, tier].Count > 0) guns.Add(i);
            if (foreign.Count == 0 && guns.Count == 0) return null;
            int fp = (int)Math.Round(ForeignPct(tier) * 10);
            if (foreign.Count > 0 && (guns.Count == 0 || rng.Permille(fp)))
            {
                GunCandidate f = foreign[rng.Next(foreign.Count)];
                return new GunPick { GunId = f.GunId, Mods = new string[0], Weapon = f.ForeignSpec.Clone(), Score = f.Score, Tier = f.Tier, Foreign = true };
            }

            double[] w = GunWeights(tier);
            double roll = rng.Next(1000000) / 1000000.0, acc = 0;
            int gi = guns[guns.Count - 1];
            foreach (int i in guns) { acc += w[i]; if (roll < acc) { gi = i; break; } }
            List<GunCandidate> mine = _byGunTier[gi, tier];
            GunCandidate pick = mine[rng.Next(mine.Count)];
            return new GunPick { GunId = pick.GunId, Mods = (string[])pick.Mods.Clone(), Weapon = GunMods.Spec(pick.GunId, pick.Mods, _cfg), Score = pick.Score, Tier = pick.Tier, Foreign = false };
        }




        public double MinScore, MaxScore;

        private void EnsureRange()
        {
            EnsureVanilla();
            if (MaxScore > 0 || Candidates.Count == 0) return;
            MinScore = double.MaxValue; MaxScore = double.MinValue;
            foreach (GunCandidate x in Candidates) { if (x.Score < MinScore) MinScore = x.Score; if (x.Score > MaxScore) MaxScore = x.Score; }
        }


        public double Mid(int tier)
        {
            EnsureRange();
            tier = Math.Max(0, Math.Min(3, tier));
            double lo = tier == 0 ? MinScore : Bounds[tier - 1], hi = tier == 3 ? MaxScore : Bounds[tier];
            return (lo + hi) / 2;
        }





        public void Window(int startTier, int level, out double lo, out double hi)
        {
            EnsureRange();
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


        private bool OneHanded(GunCandidate x)
        {
            WeaponSpec w = x.Foreign ? x.ForeignSpec : GunMods.Spec(x.GunId, x.Mods, _cfg);
            return w != null && !w.TwoHanded;
        }



        public List<GunCandidate> InWindow(double lo, double hi, bool oneHanded, bool own = true, bool upgraded = false, bool mg = false)
        {
            EnsureVanilla();
            var list = new List<GunCandidate>();
            for (int pass = 0; pass < (mg ? 2 : 1); pass++)
                foreach (GunCandidate x in pass == 0 ? Candidates : MgCandidates)
                    if (x.Score >= lo && x.Score < hi && (!oneHanded || OneHanded(x)) && (own || pass == 1 || x.Foreign || GunMods.Vanilla(x.GunId))
                        && (upgraded || !UpgradeOnly(x))) list.Add(x);
            return list;
        }










        public GunPick PickUp(int startTier, int level, ulong seed, bool oneHanded = false, double floor = double.MinValue, bool own = false, bool mg = false)
        {
            bool floored = floor > double.MinValue;
            if (level <= 0 && !oneHanded && !floored && own && !mg) return Pick(startTier, seed);
            double lo, hi;
            Window(startTier, level, out lo, out hi);
            List<GunCandidate> all = InWindow(Math.Max(lo, floor), hi, oneHanded, own, level > 0, mg);
            for (int back = level - 1; !floored && all.Count == 0 && back >= 0; back--) { Window(startTier, back, out lo, out hi); all = InWindow(lo, hi, oneHanded, own, level > 0, mg); }
            if (all.Count == 0) return null;
            var rng = new Rng(Placements.Mix(seed, 0x47554E504F4FUL));
            var foreign = new List<GunCandidate>();
            int ng = PoolGuns.Length;
            var byGun = new List<GunCandidate>[ng];
            for (int i = 0; i < ng; i++) byGun[i] = new List<GunCandidate>();
            foreach (GunCandidate x in all)
            {
                if (x.Foreign) { foreign.Add(x); continue; }
                for (int i = 0; i < ng; i++) if (PoolGuns[i].Id == x.GunId) { byGun[i].Add(x); break; }
            }
            var guns = new List<int>();
            for (int i = 0; i < ng; i++) if (byGun[i].Count > 0) guns.Add(i);
            double fpct = foreign.Count == 0 ? 0 : guns.Count == 0 ? 100 : Math.Min(Math.Max(0, _cfg.GunPoolForeignMaxPct), 100.0 * foreign.Count / (foreign.Count + guns.Count));
            if (foreign.Count > 0 && (guns.Count == 0 || rng.Permille((int)Math.Round(fpct * 10))))
            {
                GunCandidate f = foreign[rng.Next(foreign.Count)];
                return new GunPick { GunId = f.GunId, Mods = new string[0], Weapon = f.ForeignSpec.Clone(), Score = f.Score, Tier = f.Tier, Foreign = true };
            }
            double t = Math.Max(1, _cfg.GunPoolTempPct) / 100.0, sum = 0;
            var w = new double[ng];
            foreach (int i in guns) { w[i] = Math.Exp(Math.Log(byGun[i].Count) / t); sum += w[i]; }
            double roll = rng.Next(1000000) / 1000000.0 * sum, acc = 0;
            int gi = guns[guns.Count - 1];
            foreach (int i in guns) { acc += w[i]; if (roll < acc) { gi = i; break; } }
            GunCandidate pick = byGun[gi][rng.Next(byGun[gi].Count)];
            return new GunPick { GunId = pick.GunId, Mods = (string[])pick.Mods.Clone(), Weapon = GunMods.Spec(pick.GunId, pick.Mods, _cfg), Score = pick.Score, Tier = pick.Tier, Foreign = false };
        }
    }
}
