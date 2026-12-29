namespace NightRun.Rules
{

    public enum GunKind { Pistol, Smg, Shotgun, Rifle, Sniper, Mg }





    public sealed class GunClassDef
    {

        internal static readonly string[] Names = System.Array.ConvertAll(System.Enum.GetNames(typeof(GunKind)), ModStats.Snake);
        public GunKind Kind;

        public string Name;

        public string NameKey;

        public string Mark;

        public int RangeDelta;

        public bool EnemyRepeats;

        public int[] Dodge;

        public int DodgeHitPer100Accuracy = 40;

        public int AimDodgeLess = 15;




        public int DodgeHalfAccuracy;
        private bool DodgeCurved(RulesConfig c, int accuracy) { return DodgeHalfAccuracy > 0 && accuracy > c.DodgeAccuracyBase; }

        public int DodgeLessAt(RulesConfig c, int accuracy) { return DodgeCurved(c, accuracy) ? 0 : accuracy * DodgeHitPer100Accuracy / 100 - c.DodgeAccuracyBase * DodgeHitPer100Accuracy / 100; }

        public int DodgeKeepAt(RulesConfig c, int accuracy) { return DodgeCurved(c, accuracy) ? 1000 * DodgeHalfAccuracy / (DodgeHalfAccuracy + accuracy - c.DodgeAccuracyBase) : 1000; }

        public int OverflowPct = 1;

        public bool OverflowUnaimed;




        public int OverflowAccGrow = -1;




        public int[] OverPenSixths = new int[0];
        public int DamageSixths(int cells)
        {
            int i = System.Math.Max(0, cells - 1);
            return i < OverPenSixths.Length ? OverPenSixths[i] : 6;
        }

        public int ArmorPierce;

        public int ArmorTearPct = 100;

        public int ShotCost = 2;
        public int SingleCost = 2;

        public FireMode[] Modes = { FireMode.Single, FireMode.Burst };

        public int SemiAutoFirepower;

        public int BoltCost = 1;

        public bool KicksBack;

        public int AimLostOnHurt;

        public bool Suppresses = true;

        public int BurstRecoilPct = 100;

        public int ReloadFixed;

        public int BareMagazine;

        public int BandShotsMult = 2, BandMinCells = 2, BandCellsPerLayer = 2;

        public int BaseShots = 1;

        public FirepowerTo Firepower;

        public int BasePellets;




        public int ConeMaxDeg, ConeMinDeg, ConeFullAcc, ConeAccPerDeg;

        public GunTier FireTier = GunTier.Mid, AccTier = GunTier.Mid, RecoilTier = GunTier.Mid, RelTier = GunTier.Mid, ErgoTier = GunTier.Mid, StyleTier = GunTier.Mid;

        public int FreeReloadStep;

        public bool TwoHanded;

        public bool Big;

        public int CurveCells = 12;

        public int WatchAp;

        public bool ErgoCheapensSkills;

        private static readonly GunClassDef[] Shipped = Table();

        public static GunClassDef Of(GunKind k) { return Shipped[(int)k]; }

        public GunClassDef Clone()
        {
            var d = (GunClassDef)MemberwiseClone();
            d.Dodge = (int[])Dodge.Clone();
            d.OverPenSixths = (int[])OverPenSixths.Clone();
            return d;
        }


        public static GunClassDef[] Table()
        {
            const GunTier Lo = GunTier.Low, ML = GunTier.MidLow, MH = GunTier.MidHigh, Hi = GunTier.High;
            return new[]
            {
                new GunClassDef { Kind = GunKind.Pistol, NameKey = "nightrun.tip.class_name_pistol", Name = "手枪", Mark = "pistol", EnemyRepeats = true, RangeDelta = -1, Dodge = new[] { 17, 5, 0, 0 }, FreeReloadStep = 15, ShotCost = 1, SingleCost = 1, Suppresses = false,
                    FireTier = Lo, RecoilTier = Lo, ErgoTier = Hi, StyleTier = Hi, ErgoCheapensSkills = true },
                new GunClassDef { Kind = GunKind.Smg, NameKey = "nightrun.tip.class_name_smg", Name = "冲锋枪", Mark = "smg", Dodge = new[] { 15, 10, 0, 0 }, OverflowPct = 0, BaseShots = 4, TwoHanded = true, Big = true,
                    Modes = new[] { FireMode.Single, FireMode.Burst, FireMode.Sweep },
                    FireTier = Hi, AccTier = Lo, RecoilTier = ML, ErgoTier = MH, StyleTier = ML },

                new GunClassDef { Kind = GunKind.Shotgun, NameKey = "nightrun.tip.class_name_shotgun", Name = "霰弹枪", Mark = "shotgun", KicksBack = true, Dodge = new[] { 25, 20, 5, 0 }, TwoHanded = true, Firepower = FirepowerTo.Pellets, Modes = new[] { FireMode.Burst },
                    BasePellets = 7, ConeMaxDeg = 30, ConeMinDeg = 8, ConeFullAcc = 30, ConeAccPerDeg = 5,
                    FireTier = MH, AccTier = ML, RelTier = MH, ErgoTier = ML, StyleTier = ML },
                new GunClassDef { Kind = GunKind.Rifle, NameKey = "nightrun.tip.class_name_rifle", Name = "步枪", Mark = "rifle", ArmorPierce = 5, ArmorTearPct = 150, RangeDelta = 0, Dodge = new[] { 45, 40, 20, 10 }, DodgeHitPer100Accuracy = 20, DodgeHalfAccuracy = 225,AimDodgeLess = 10, TwoHanded = true, Big = true, CurveCells = 16,
                    SingleCost = 1, Modes = new[] { FireMode.Single, FireMode.Triple, FireMode.Burst }, BurstRecoilPct = 50,
                    AccTier = Hi, RecoilTier = MH, ErgoTier = ML, StyleTier = ML },
                new GunClassDef { Kind = GunKind.Sniper, NameKey = "nightrun.tip.class_name_sniper", Name = "狙击枪", Mark = "sniper", KicksBack = true, ArmorPierce = 10, ArmorTearPct = 200, RangeDelta = 5, Dodge = new[] { 50, 45, 15, 10 }, DodgeHitPer100Accuracy = 20, DodgeHalfAccuracy = 250,OverflowPct = 4, OverflowUnaimed = true, OverflowAccGrow = 0, OverPenSixths = new[] { 2, 3, 4 }, TwoHanded = true, Big = true, CurveCells = 16, Firepower = FirepowerTo.Nothing, Modes = new[] { FireMode.Burst },
                    SemiAutoFirepower = 60, AimLostOnHurt = 1,
                    FireTier = ML, AccTier = Hi, RelTier = ML, ErgoTier = ML, StyleTier = MH, WatchAp = 1 },

                new GunClassDef { Kind = GunKind.Mg, NameKey = "nightrun.tip.class_name_mg", Name = "机枪", Mark = "mg", RangeDelta = 0, Dodge = new[] { 65, 65, 30, 15 }, DodgeHitPer100Accuracy = 20, DodgeHalfAccuracy = 250,AimDodgeLess = 10, TwoHanded = true, Big = true, CurveCells = 16,
                    Modes = new[] { FireMode.Single, FireMode.Burst, FireMode.Band }, ReloadFixed = 3, BareMagazine = 30,
                    FireTier = Hi, AccTier = Lo, RecoilTier = MH, RelTier = ML, ErgoTier = Lo, StyleTier = MH },
            };
        }
    }
}
