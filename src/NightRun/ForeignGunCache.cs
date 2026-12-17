using System;
using System.Collections.Generic;
using System.Text;
using NightRun.Rules;

namespace NightRun
{






    internal sealed class ForeignGunCache
    {
        public const string FileName = "foreign_gun_cache.txt";
        private const string Head = "nightrun-guns\t3";
        private const string Tail = "end";

        public sealed class Gun
        {
            public string Id, Name;
            public int Caliber, Size, Attachments, Suppressed, Flags, Repairability;
            public int[] Stats = new int[6];
            public GunTraits Traits = new GunTraits();

            private const int Light = 1, Dot = 2, Gel = 4, Owl = 8, Laser = 16, Toy = 32, Under = 64, PartShift = 8, SpecialShift = 24;


            public static int FlagsOf(WeaponSpec w)
            {
                return (w.TacticalLight ? Light : 0) | (w.RedDot ? Dot : 0) | (w.GripGel ? Gel : 0) | (w.NightOwl ? Owl : 0)
                    | (w.LaserOnGun ? Laser : 0) | (w.LaserPointer ? Toy : 0) | (w.UnderGL ? Under : 0) | ((int)w.Parts << PartShift) | ((int)w.Special << SpecialShift);
            }


            public WeaponSpec Build(RulesConfig cfg)
            {

                SignatureGunDef signature = SignatureGuns.Of(Id, null);
                int[] s = signature != null ? signature.Stats : Stats;
                GunTraits traits = Traits;
                if (signature != null) { traits = Traits.Copy(); traits.Style = s[GunMods.Style]; }
                WeaponSpec w = Weapons.Gun(Id, Caliber, s[GunMods.Fp], s[GunMods.Acc], s[GunMods.Rec], s[GunMods.Rel], s[GunMods.Ergo],
                    cfg, Size, Attachments, Suppressed, traits);
                w.TacticalLight = (Flags & Light) != 0;
                w.RedDot = (Flags & Dot) != 0;
                w.GripGel = (Flags & Gel) != 0;
                w.NightOwl = (Flags & Owl) != 0;
                w.LaserOnGun = (Flags & Laser) != 0;
                w.LaserPointer = (Flags & Toy) != 0;
                w.UnderGL = (Flags & Under) != 0;
                w.Parts = (GunPart)((Flags >> PartShift) & 0xFFFF);
                w.Special |= (GunSpecial)(Flags >> SpecialShift);
                w.Repairability = Repairability;
                return w;
            }
        }


        public sealed class AmmoName
        {
            public int Caliber;
            public bool Standard;
            public string Id, Name;
        }


        public string Sig = "";

        public readonly List<AmmoName> AmmoNames = new List<AmmoName>();
        public readonly List<Gun> Guns = new List<Gun>();
        public readonly Dictionary<int, string> Ammo = new Dictionary<int, string>();
        public readonly Dictionary<int, CaliberStats> Declared = new Dictionary<int, CaliberStats>();
        public readonly Dictionary<int, int> DeclaredAs = new Dictionary<int, int>();

        private static bool _warned;

        private static void Warn(string what, Exception e)
        {
            if (_warned) return;
            _warned = true;
            ProbeLog.Line("!! [枪池] " + what + "出错，当没有存过：" + e.GetType().Name + ": " + e.Message);
        }


        public static ForeignGunCache Read()
        {
            try
            {
                string text = ReadText();
                if (string.IsNullOrEmpty(text)) return null;
                ForeignGunCache c = Parse(text);
                if (c == null) ProbeLog.Line("[枪池] 存下的认枪结果读不懂，不用它");
                return c;
            }
            catch (Exception e) { Warn("读存下的认枪结果", e); return null; }
        }

        internal static string ReadText() { return ModHelper.ReadModDataFileText(NightRunMod.Id, FileName); }

        internal static void WriteText(string text)
        {
            try { ModHelper.WriteModDataFileText(NightRunMod.Id, FileName, text ?? ""); }
            catch (Exception e) { Warn("写认枪结果", e); }
        }


        public bool SaveIfChanged()
        {
            string text = Format();
            try { if (ReadText() == text) return false; }
            catch (Exception e) { Warn("读存下的认枪结果", e); }
            WriteText(text);
            return true;
        }

        private string Format()
        {
            var sb = new StringBuilder();
            sb.Append(Head).Append('\n');
            if (!string.IsNullOrEmpty(Sig)) Row(sb, "V", Sig);
            foreach (Gun g in Guns)
            {
                GunTraits t = g.Traits;
                MagInfo m = t.Mag;
                Row(sb, "G", g.Id, g.Name, N(g.Caliber), N(g.Size), N(g.Attachments), N(g.Suppressed), N(g.Flags), N(g.Repairability),
                    N(g.Stats[0]), N(g.Stats[1]), N(g.Stats[2]), N(g.Stats[3]), N(g.Stats[4]), N(g.Stats[5]),
                    t.ClassMark, t.LongMark ? "1" : "0", N(t.BareLength), N(t.CaliberAs), Four(t.Declared),
                    m != null ? "1" : "0", m != null ? m.Id : "", m != null ? N(m.Tag) : "0", m != null ? N(m.FirepowerPct) : "0", m != null ? m.Text : "", t.RevolverMark ? "1" : "", N(t.BarrelMark));
            }
            var cals = new List<int>(Ammo.Keys);
            cals.Sort();
            foreach (int cal in cals) Row(sb, "A", N(cal), Ammo[cal]);
            foreach (AmmoName a in AmmoNames) Row(sb, "N", N(a.Caliber), a.Standard ? "1" : "0", a.Id, a.Name);
            cals = new List<int>(Declared.Keys);
            cals.Sort();
            foreach (int cal in cals) Row(sb, "C", N(cal), Four(Declared[cal]));
            cals = new List<int>(DeclaredAs.Keys);
            cals.Sort();
            foreach (int cal in cals) Row(sb, "S", N(cal), N(DeclaredAs[cal]));
            sb.Append(Tail).Append('\n');
            return sb.ToString();
        }

        private static ForeignGunCache Parse(string text)
        {
            string[] lines = text.Replace("\r", "").TrimEnd('\n').Split('\n');
            if (lines.Length < 2 || lines[0] != Head || lines[lines.Length - 1] != Tail) return null;
            var c = new ForeignGunCache();
            for (int i = 1; i < lines.Length - 1; i++)
            {
                string[] f = lines[i].Split('\t');
                for (int k = 0; k < f.Length; k++) f[k] = Unescape(f[k]);
                if (f[0] == "G")
                {
                    if (f.Length != 27 || f[1].Length == 0) return null;
                    var g = new Gun
                    {
                        Id = f[1], Name = f[2], Caliber = int.Parse(f[3]), Size = int.Parse(f[4]), Attachments = int.Parse(f[5]),
                        Suppressed = int.Parse(f[6]), Flags = int.Parse(f[7]), Repairability = int.Parse(f[8]),
                    };
                    for (int k = 0; k < 6; k++) g.Stats[k] = int.Parse(f[9 + k]);
                    GunTraits t = g.Traits;
                    t.ClassMark = f[15].Length > 0 ? f[15] : null;
                    t.LongMark = f[16] == "1";
                    t.RevolverMark = f[25] == "1";
                    t.BarrelMark = int.Parse(f[26]);
                    t.BareLength = int.Parse(f[17]);
                    t.CaliberAs = int.Parse(f[18]);
                    t.Declared = ParseFour(f[19]);
                    t.Style = g.Stats[GunMods.Style];
                    if (f[20] == "1") t.Mag = new MagInfo { Id = f[21], Tag = int.Parse(f[22]), FirepowerPct = int.Parse(f[23]), Text = f[24].Length > 0 ? f[24] : null };
                    c.Guns.Add(g);
                }
                else if (f[0] == "V" && f.Length == 2) c.Sig = f[1];
                else if (f[0] == "A" && f.Length == 3) c.Ammo[int.Parse(f[1])] = f[2];
                else if (f[0] == "N" && f.Length == 5) c.AmmoNames.Add(new AmmoName { Caliber = int.Parse(f[1]), Standard = f[2] == "1", Id = f[3], Name = f[4] });
                else if (f[0] == "C" && f.Length == 3) { CaliberStats s = ParseFour(f[2]); if (s == null) return null; c.Declared[int.Parse(f[1])] = s; }
                else if (f[0] == "S" && f.Length == 3) c.DeclaredAs[int.Parse(f[1])] = int.Parse(f[2]);
                else return null;
            }
            return c;
        }


        private static void Row(StringBuilder sb, params string[] cols)
        {
            for (int i = 0; i < cols.Length; i++)
            {
                if (i > 0) sb.Append('\t');
                sb.Append(Escape(cols[i]));
            }
            sb.Append('\n');
        }

        private static string N(int v) { return v.ToString(); }

        private static string Four(CaliberStats s) { return s == null ? "" : s.Damage + "," + s.Noise + "," + s.RangeMax + "," + s.FalloffPerCell; }

        private static CaliberStats ParseFour(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] p = text.Split(',');
            return new CaliberStats { Damage = int.Parse(p[0]), Noise = int.Parse(p[1]), RangeMax = int.Parse(p[2]), FalloffPerCell = int.Parse(p[3]) };
        }


        private static string Escape(string s)
        {
            return s == null ? "" : s.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("\r", "\\r");
        }

        private static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
                char n = s[++i];
                sb.Append(n == 't' ? '\t' : n == 'n' ? '\n' : n == 'r' ? '\r' : n);
            }
            return sb.ToString();
        }
    }
}
