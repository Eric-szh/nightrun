namespace NightRun.Rules
{






    public sealed class RulesConfig
    {


        public bool Diagonal = false;


        public int ActionPoints = 3;
        public int CostAttack = 2;
        public int CostOther = 1;

        public int PourCost = 1, PourMinSpreadDeg = 15;

        public int CalibratedStepCells = 1;

        public int CostCharge = 2;
        public int ChargeStamina = 2;

        public int ChargeRunupCells = 4, ChargeRunupPct = 25;




        public int DisengageExtraAp = 1;

        public bool MeleeIgnoresEngage = true;


        public int MoveCells = 3;
        public int MoveCellsNoArmor = 4;
        public int MoveCellsHeavy = 2;
        public int ChargeCells = 5;
        public int ChargeCellsNoArmor = 6;

        public int ChargeCellsHeavy = 4;


        public int PlayerMaxHp = 100;



        public int SaltsHp = 10;

        public int BleedPerTurn = 10;




        public int BleedTurns = 3;
        public int LightInjuryBelow = 50;
        public int HeavyInjuryBelow = 20;






        public int MeleeHit = 85;









        public int AimHitMulPct = 120;
        public int AimDamageMulNum = 4;
        public int AimDamageMulDen = 3;




        public double StandHeight = 1.7;
        public double CrouchHeight = 1.25;
        public double BoxHeight = 0.8;
        public double BoxSize = 0.9;
        public double WallLean = 0.2;




        public double SightWallCore = 0.5;




        public bool PeekShots = true;

        public int HitMin = 5;

        public int HitMax = 95;

        public int YourHitMax = 100;


        public int DamageUnarmed = 10;
        public int DamageBlunt = 20;
        public int DamageBlade = 30;
        public int DamageHeavyBlade = 40;
        public int DamageShock = 10;
        public int BladeBleedChance = 30;










        public int DamageGlassShiv = 17;
        public int DamageBoxCutter = 20;
        public int DamageKitchenKnife = 28;
        public int DamageCleaver = 31;
        public int DamageCombatKnife = 36;
        public int DamageSkinningKnife = 34;
        public int DamagePipe = 20;
        public int DamageCrowbar = 26;
        public int DamageHatchet = 40;
        public int DamageMachete = 55;

        public int DamageWaylayKnife = 38;

        public int DamageRam = 24;
        public int RamDamagePerCell = 4;
        public int RamNoise = 4;





        public int DamageStunBaton = 28;
        public int DamageTazer = 0;
        public int DamageStunGun = 12;




        public int MeleeNimbleHit = 5;
        public int MeleeHeavyHit = -5;

        public int MeleeDodgeBase = 5;
        public int MeleeNimbleDodge = 5;
        public int MeleeHeavyDodge = -5;
        public int MeleeDodgeCraftPrice = 100;
        public int MeleeDodgeCraft = 5;

        public int DodgeCap = 90;
        public int DodgeFade = 5;

        public int MeleePierceBlade = 10;
        public int MeleePierceBlunt = 0;
        public int MeleeHeavyPierce = 25;

        public int MeleeTearBlade = 4;
        public int MeleeTearBlunt = 8;

        public int MeleeTearUnarmed = 2;
        public int MeleeHeavyTearPct = 150;

        public int MeleeLightPct = 60;
        public int MeleeLightPctNimble = 80;
        public int MeleeLightStamina = 1;

        public int MeleeLightAp = 1;

        public int MeleeKnockStamina = 1;

        public int MeleeDrawOneHand = 0;
        public int MeleeDrawTwoHand = 1;

        public int MeleeKnockCrashPain = 20;

        public int MeleeHeavyBladeLength = 7;
        public int MeleeTwoHandLength = 7;
        public int MeleeTwoHandWidth = 2;
        public int MeleeLongLength = 10;




        public int MeleeForeignBladeLow = 28, MeleeForeignBladeHigh = 36;
        public int MeleeForeignChopperLow = 40, MeleeForeignChopperHigh = 45;

        public int MeleeForeignTwoHandBladeLow = 50, MeleeForeignTwoHandBladeHigh = 55;
        public int MeleeForeignBluntLow = 20, MeleeForeignBluntHigh = 26;
        public int MeleeForeignHeavyBluntLow = 30, MeleeForeignHeavyBluntHigh = 36;
        public int MeleePriceLow = 45, MeleePriceHigh = 185;

        public int MeleeStyleHeavyBlunt = 50;

        public int[] MeleeConditionDamagePct = { 15, 5, -8, -15 };
        public int[] MeleeConditionDodge = { 5, 2, -3, -5 };




        public int MeleeCheapPriceMax = 45;
        public int MeleeSlotsCheap = 1;
        public int MeleeSlotsGood = 2;
        public int MeleeSlotsTop = 3;
        public int MeleeSlotsTwoHand = 2;




        public int MeleeModGripHit = 5;
        public int MeleeModFabricDodge = 5;
        public int MeleeModOrePierce = 25;
        public int MeleeModIngotDamagePct = 10, MeleeModIngotDodge = 5;
        public int MeleeModLightenLight = 10, MeleeModLightenPierce = 10;
        public int MeleeModSerrateBleed = 30;
        public int MeleeModWrapDamagePct = 10;
        public int MeleeModChiselTear = 4;
        public int MeleeModPolishStyle = 15;

        public int MeleeModQuickDraw = 1, MeleeModQuickHit = 10;
        public int MeleeModBlackSneakPct = 25, MeleeModBlackStyle = 10;
        public int MeleeModWearGelPct = 50;
        public int MeleeModHaftDodge = 10, MeleeModHaftHit = 5, MeleeModHaftLight = 10;



        public int Damage22 = 28;
        public int Damage10 = 38;
        public int Damage45 = 40;





        public int GunLowTierDamagePct = 90;




        public int RangeMax22 = 4;
        public int FalloffPerCell22 = 8;
        public int RangeMax10 = 5;
        public int FalloffPerCell10 = 6;
        public int RangeMax45 = 5;
        public int FalloffPerCell45 = 6;







        public int Damage762 = 50;
        public int Noise762 = 3;
        public int RangeMax762 = 8;
        public int FalloffPerCell762 = 3;

        public int Damage556 = 46, Noise556 = 3, RangeMax556 = 8, FalloffPerCell556 = 3;
        public int Damage545 = 44, Noise545 = 3, RangeMax545 = 8, FalloffPerCell545 = 3;
        public int Damage739 = 50, Noise739 = 3, RangeMax739 = 6, FalloffPerCell739 = 5;
        public int Damage939 = 44, Noise939 = 2, RangeMax939 = 4, FalloffPerCell939 = 7;

        public int DamagePdw = 28, NoisePdw = 2, RangeMaxPdw = 7, FalloffPerCellPdw = 4;
        public int DamageMagnum = 50, NoiseMagnum = 3, RangeMaxMagnum = 5, FalloffPerCellMagnum = 6;
        public int DamageHeavy = 80;
        public int NoiseHeavy = 4;
        public int RangeMaxHeavy = 10;
        public int FalloffPerCellHeavy = 2;
        public int DamageEnergy = 34;
        public int NoiseEnergy = 2;
        public int RangeMaxEnergy = 5;
        public int FalloffPerCellEnergy = 6;









        public int GrenadeDamageCenter = 90;
        public int GrenadeDamageEdge = 60;
        public int GrenadeDamageOuter = 30;
        public int GrenadeHeRadius = 2;
        public int GrenadeAirburstDamage = 80;
        public int GrenadePierceDamage = 90;
        public int GrenadePierceFrag = 22;




        public int GrenadeDodgeBonus = 20;
        public int GrenadeCoverDodgeBonus = 30;
        public int GrenadeDodgeMax = 90;
        public int GrenadeDodgeKeepPct = 50;




        public bool GrenadeScatter = true;
        public int GrenadeScatterSteps = 20;
        public int GrenadeRangeMax = 8;
        public int GrenadeNoise = 4;




        public int UnderGrenadeReloadCost = 1;




        public bool CartelBossUnderGrenade = true;
        public int CartelUnderGrenadeChance = 0;





        public int CellPerShot = 12;
        public int CellPerShotExt = 10;



        public int NonLethalDamagePct = 33;




        public int AmmoRoundsPerItem = 50;




        public int AmmoRounds22 = 20, AmmoRounds10 = 15, AmmoRounds45 = 12, AmmoRoundsRifle = 10, AmmoRoundsHeavy = 5, AmmoRounds12 = 8, AmmoRoundsGrenade = 2, AmmoRoundsFallback = 15;




        public int NonLethalPainBonus = 20;


        public int GunBaseHit = 55;



        public int[] GunTierPct = { 50, 75, 100, 125, 150 };

        public int GunShotStepFirst = 35;
        public int GunShotStepGrow = 14;

        public int AccStepFirst = 8;
        public int AccStepGrow = 1;
        public int AccStepHit = 4;

        public int PrintFalloffPct = 50;

        public int PrintTailFromPct = 200;

        public int PrintTailPct = 20;

        public int PrintTailFastPct = 80;

        public int PrintTailFastSpanPct = 1200;




        public int GunMagazineBase = 4;
        public int GunFirepowerPerMagazineStep = 10;





        public int BareMagazine22 = 6;
        public int BareMagazine10 = 5;
        public int BareMagazineSmg = 10;
        public int BareMagazine45 = 6;
        public int BareMagazineShotgun = 6;









        public int CritPermillePer10Style = 40;
        public int CritMaxPermille = 500;

        public int[] CritCapTierPct = { 100, 100, 100, 120, 140 };
        public int CritDamagePct = 200;




        public int ComposurePlayer = 10;
        public int ComposureScavenger = 5;
        public int ComposureThief = 10;
        public int ComposureDefault = 10;
        public int ComposureHurtLoss = 10;
        public int ComposureSevereLoss = 20;
        public int ComposureUnawareLoss = 15;

        public string[] CritImmuneKinds = { "rat", "mutant" };






        public int MeleeStyleCraftPct = 20;
        public int MeleeStyleShard = 15;
        public int MeleeStyleKitchen = 25;
        public int MeleeStyleTool = 30;
        public int MeleeStyleFighting = 40;
        public int MeleeStyleChopper = 50;
        public int MeleeStyleBlunt = 15;
        public int MeleeStyleShock = 30;










        public int RecoilWater22 = 10;
        public int RecoilWater10 = 18;
        public int RecoilWater45 = 22;
        public int RecoilWater12 = 22;

        public int RecoilWater762 = 48;
        public int RecoilWater556 = 32, RecoilWater545 = 29, RecoilWater739 = 42, RecoilWater939 = 36;
        public int RecoilWaterPdw = 14, RecoilWaterMagnum = 30;
        public int RecoilWaterHeavy = 45;
        public int RecoilWaterEnergy = 10;
        public int RecoilReleaseBasePermille = 100;
        public int RecoilReleasePermillePerPoint = 5;
        public int RecoilReleaseMinPermille = 50;
        public int RecoilReleaseMaxPermille = 900;
        public int RecoilSingleReleasePct = 150;

        public int KickControlPerCell = 10;
        public int KickWaterOne = 18, KickWaterTwo = 42;
        public int KickClearFired = 1;

        public int BarrelStamina = 1;
        public int BarrelNextCost = 1;

        public const int BarrelsPerReload = 2;
        public int GunStartMode = GunStartModeDefault;

        public static int GunStartModeDefault = 1;

        public bool EnemySingleShot = true;





        public int SweepMaxTargets = 3;
        public int SweepSwitchPenalty = 10;

        public int GunJamReliabilityZero = 70;

        public int GunJamPermillePerPoint = 2;




        public int StreakPct = 50;

        public int StreakDebtCap = 150;




        public int CareJamPermilleAtZero = 120;

        public int CareCleanFrom = 700;
        public int CareHeavyBelow = 300;

        public int CareFouledPct = 100;
        public int CareHeavyPct = 150;

        public int EnemyCareScavMin = 300, EnemyCareScavMax = 900;
        public int EnemyCareCartelMin = 600, EnemyCareCartelMax = 1000;

        public int CareLossPerShot = 8;

        public int CareReliabilityBase = 230;
        public int CareReliabilityPerPoint = 3;
        public int CareReliabilityMin100 = 25;
        public int CareReliabilityMax100 = 300;

        public int JamEjectBelowReliability = 35;
        public int JamEjectPerPoints = 10;
        public int JamEjectMax = 5;

        public int CareRepairabilityUnknown = 50;




        public int GunReloadBaseCost = 2;

        public int GunFreeReloadErgonomics = 70;





        public int GunLongMagazineOver = 12;
        public int GunLongMagazineStep = 12;
        public int GunReloadErgonomicsPerExtra = 5;
        public int GunSlowReloadErgonomics = 40;


        public int GunFreeAimErgonomics = 70;





        public int GunFreeAimStep = 15;



        public int StrayCells = 3;

        public int StrayHitPct = 25;
        public int StrayHitPctHurt = 35;
        public int StrayHitPctSevere = 45;

        public int BurstStrayCellHitPct = 100;





        public GunClassDef[] GunClasses = GunClassDef.Table();
        public GunClassDef Class(GunKind k) { return GunClasses[(int)k]; }



        public int OneHandRangeLess = 1;
        public int OneHandRecoilPct = 150;

        public int Damage12Near = 60;
        public int Damage12Mid = 40;
        public int Damage12Far = 20;

        public int ShotgunRangeMax = 4;
        public int ShotgunFalloffPerCell = 8;







        public double ShotgunMuzzle = 0.5;
        public int ShotgunPelletDamage = 15;
        public int ShotgunPainPelletLoss = 2;





        public int ShotgunCloseBonus1 = 5;
        public int ShotgunCloseBonus2 = 0;





        public int ShotgunMagazine = 6;
        public int ShotgunMagazineFirepower = 85;
        public int ShotgunMagazineMin = 2;




        public int TwoHandedGunLength = 7;

        public int ShotgunNoise = 4;


        public int PainMax = 100;
        public int PainDecay = 10;




        public int EnemyPainDecay = 0;

        public int PainHurtFrom = 30;



        public int PainSevereFrom = 70;




        public int SurrenderRange = 3;





        public int ArmorPainPct = 50;

        public int ArmorDurPerLayer = 100;




        public int ArmorProtScale = 15;
        public int ArmorEffScale = 15;

        public int ArmorEffCapPermille = 750;

        public int ArmorMediumAt = -4;

        public int ArmorMediumDodgeCut = 5;
        public int ArmorHeavyAt = -8;




        public int ArmorPierce45 = 5, ArmorPierceRifleAmmo = 10, ArmorPierceHeavy = 10;
        public int ArmorPierceAp = 50, ArmorPierceApShot = 60, ArmorPierceApGrenade = 100;





        public int ArmorTear22 = 2, ArmorTear10 = 4, ArmorTear45 = 5, ArmorTear12 = 1, ArmorTear762 = 10, ArmorTearMid = 8, ArmorTearHeavy = 15, ArmorTearGrenade = 10;
        public int ArmorTearApPct = 300;

        public int ArmorOverPenPct = 70;

        public string ArmoredPlateNormal = ArmorDefs.PlateStandard;
        public string[] ArmoredPlatesHard = { ArmorDefs.PlateSpecial, ArmorDefs.PlateHeavy };

        public int ArmorFixCost = 2;

        public int RatGuardDur = 167;

        public int RatGuardProt = 5;

        public int RatGuardTemp = 15;

        public int ArmorMediumTemp = 30;

        public int ReinforceDurPct = 200;

        public int HoneDamagePct = 20;





        public int DivvyJamPermille = 150;
        public int RunawayConeBase = 60;
        public int RunawayConePerRecoilPermille = 600;
        public int RunawayConeMin = 10;

        public int BossPrizeRepeatPct = 25;

        public int BossVestPct = 25;




        public bool OwnPrizes = true;




        public bool OwnGuns = true;




        public int SellerMercAmmo762Rolls = 4, SellerMercAmmo762Chance = 12, SellerMercAmmo762PRolls = 4, SellerMercAmmo762PChance = 10, SellerMercAmmo762NlRolls = 4, SellerMercAmmo762NlChance = 15;
        public int SellerMercOwnGunRolls = 1, SellerMercOwnGunChance = 10;




        public int SellerMercMagStdChance = 30, SellerMercMagHighChance = 20, SellerMercMagExtChance = 10, SellerMercMagDrumChance = 15;
        public int MgBeltPreloadPct = 20;





        public int ArmorCutPerPiece = 10;




        public bool FledCountsHalfKnockout = true;
        public int PainHurtHitPenalty = 10;
        public int PainSevereHitPenalty = 20;
        public int PainSevereApLoss = 1;
        public int PainOverflowRelief = 30;
        public int BluntPainMultiplier = 2;
        public int ShockPain = 30;




        public int ShockCellPerHit = 25;

        public int ShockCellPerHitBaton = 20;

        public int MeleeSlotsBaton = 1, MeleeSlotsBatonTop = 2;

        public int PowerShockAp = 2, PowerShockStamina = 2, PowerShockCellPct = 50, PowerShockStunTurns = 2;

        public int TazerAttackCost = 1;

        public int StunGunRange = 2;




        public int StunGunHit = 80;

        public int ShockCellSwapCost = 2;



        public int BasicBandageHeal = 10;

        public int HemoBandageTemp = 30;

        public int OintmentBandageRegen = 10;
        public int OintmentBandageTurns = 4;


        public int SkinGraftHeal = 40;

        public int MedicalRoeHeal = 70;

        public int CommonMedicalHeal = 60;

        public int RestrictedMedicalHeal { get { return PlayerMaxHp; } }


        public int BloodBagHeal = 60;

        public int SalveHeal = 40;
        public int SalveUses = 3;

        public int AlcoholPourPain = 40, AlcoholUses = 3;

        public int SurgeryHeal = 50, SurgeryCutPain = 40;




        public int CaffeineAp = 1;
        public int CaffeineCost = 0;
        public int CaffeineHitPenalty = 10;
        public int CaffeineCleanPurity = 90;



        public int ThrowCost = 1;

        public int ThrowRange = 6;

        public const int ModThrowRangeMax = 8, ModThrowApMax = 3, ModThrowStaminaMax = 3, ModThrowRadiusMax = 2;
        public const int ModThrowStunMax = 2, ModThrowSmokeMax = 5;
        public const int ModThrowDamageMin = 10, ModThrowDamageMax = 90, ModThrowDamageDefault = 60;


        public int FlashStunTurns = 2;

        public int FlashNoise = 3;

        public int SmokeRounds = 3;

        public int RestHeal = 20;

        public int RestBandage = 1;



        public int NeedsFromTier = 1;

        public int FedMax = 2000;
        public int FedStart = 800;
        public int FedPerRoom = 150;


        public int FedPerRound = 10;

        public int HungryBelow = 400;
        public int HungryHitPenalty = 10;
        public int StarvingHitPenalty = 20;
        public int StarvingApLoss = 1;




        public int ZeroChewRooms = 3;




        public int ZeroChewSlotFedPct = 50;
        public int ZeroChewSlotStaminaLoss = 1;

        public int WaterMax = 1500;
        public int WaterStart = 750;
        public int WaterPerRoom = 150;

        public int ThirstyBelow = 300;
        public int ThirstyHitPenalty = 10;
        public int DehydratedHitPenalty = 20;
        public int DehydratedHpPerRoom = 10;

        public int GhostSickChance = 50;







        public int SickMicrobeBp = 30;
        public int SickSureMicrobeBp = 60;
        public int ToxicHpLossBp = 160;
        public int ToxicPoisonBp = 400;

        public int ToxicMinMl = 5;
        public int SterileAlcoholBp = 2000;

        public int SickHitPenalty = 10;

        public int RustWaterGainPct = 50;
        public int RustHpLoss = 10;

        public int PoisonHpPerRoom = 10;

        public int PremiumWaterMl = 750;

        public int NeedsHpFloor = 10;



        public int SparingRooms = 3;
        public int SparingPct = 25;

        public int LuxuryPrice = 100;
        public int LuckRooms = 3;
        public int LuxuryLuck = 10;
        public int LuxurySwapPct = 10;

        public int DrinkMlPerCell = 187;
        public int StarPasteMl = 350;
        public int FruitMl = 100;

        public int ProteinHealKcal = 400;
        public int ProteinHealPer = 5;
        public int ProteinHealMin = 3;
        public int WarmPainRelief = 20;
        public int DeliciousPainRelief = 30;
        public int SaltyWater = 50;
        public int GreasyWater = 150;

        public int ChilledWaterPct = 150;
        public int FrozenStamina = 4;
        public int UnappetizingApMul = 2;

        public int MixSweetMl = 50;
        public int MixProteinMl = 70;
        public int MixFatMl = 50;
        public int ColdTemp = 10;
        public int HotTemp = 50;

        public int SynapseUlPerHabit = 1000;

        public int CharcoalUl = 20000;
        public int ImmuneSerumUl = 5000;
        public int SteroidUl = 5000;

        public int ImmuneSerumRooms = 3;
        public int SteroidRooms = 3;
        public int SteroidMaxHp = 10;
        public int SteroidHeal = 5;


        public int RatHp = 20;




        public int RatMoveCells = 4;
        public int RatBiteDamage = 10;
        public int RatBiteHit = 80;
        public int RatBleedChance = 20;

        public int RatMaxOnBoard = 4;





        public int RatMeatChance = 4;
        public int RatMeatPieces = 1;
        public string RatMeatId = "small_raw_meat";



        public int RatMeatPity = 10;

        public string MeatRatMeatId = "raw_meat";
        public int MeatRatMeatPieces = 1;







        public int[] RefCurveDays = { 7, 14, 21, 28, 42, 60, 90, 120, 160, 200, 300 };
        public int[] RefCurveDaily = { 387, 388, 477, 619, 934, 1641, 2023, 2297, 2609, 2878, 3433 };






        public int RefDayRatFrom = 7, RefDayRatTo = 14, TargetRatPct = 75;
        public int RefDayScavFrom = 7, RefDayScavTo = 21, TargetScavPct = 75;
        public int RefDayDenFrom = 28, RefDayDenTo = 42, TargetDenPct = 75;



        public int InsuranceUnlockCost = 350;
        public int UpperStorageUnlockCost = 1000;


        public int InsuranceValueDivisor = 12;
        public int InsuranceBaseFee = 10;

        public int InsuranceExpertPct = 70;
        public int InsuranceMasterPct = 50;



        public int VisionCells = 4;



        public int FlashSightCells = 8;

        public int VisionHeavyArmorBonus = 1;




        public int VisionLongGunBonus = 1;





        public int LongGunSize = 14;






        public int ChallengeTurns = 2;

        public int ChallengeSlack = 1;

        public int BleedOutTurns = 3;

        public int SneakMultiplier = 2;

        public int NoiseNear = 3;
        public int NoiseFar = 6;

        public int NoiseRadius(int noise) { return noise <= 0 ? 0 : noise == 1 ? NoiseNear : noise < 4 ? NoiseFar : 99; }







        public int NoiseThroughWallPct = 50;





        public int NoiseShowRadius = 10;




        public int ShoutRadius = 6;




        public bool ThiefWarns = true;


        public int LockWireCost = 1;
        public int LockWireChance = 50;

        public int LockCrowbarCost = 2;
        public int LockCrowbarNoise = 2;






        public int RubbleMinorChance = 35;
        public int RubbleMajorChance = 12;
        public int RubbleMinorDamage = 20;
        public int RubbleMajorDamage = 40;





        public int RubbleBreakCrowbar = 50;
        public int RubbleBreakWireCutter = 50;
        public int RubbleBreakWelder = 25;




        public int LookTurnChance = 50;

        public int PatrolCells = 2;





        public bool Stealth = true;

        public int AlertBarMax = 20;

        public int AlertSuspectAt = 10;

        public int AlertNearLo = 2, AlertNearHi = 6;

        public int AlertNearHeavyLo = 6, AlertNearHeavyHi = 10;

        public int AlertPassRadius = 2;
        public int AlertPassLo = 0, AlertPassHi = 2;

        public int AlertCrowbarLo = 4, AlertCrowbarHi = 8;

        public int AlertMissLo = 4, AlertMissHi = 8;

        public int AlertClockCalm = 1, AlertClockDowned = 2, AlertClockCombat = 3;

        public int AlertIdleEvery = 2;

        public int AlertDownedGrace = 3;

        public int AlertCalmRadius = 3;
        public int AlertSoftDecay = 2;

        public int InvestigateCells = 2;





        public int WanderCells = 2;

        public int ErraticReach = 3;

        public int ErraticCells = 2;

        public int ErraticDenTripPct = 50;




        public int TraitWeightPatrol = 1, TraitWeightLook = 1, TraitWeightWander = 1;





        public int WatchLookRounds = 2, WatchAwayRounds = 1;

        public int CheckCells = 2;

        public int ChainMissLo = 3, ChainMissHi = 5;

        public int ChainLoopMax = 12, ChainCheckMinRounds = 2;





        public int JunkHearRadius = 3;

        public int JunkAlertLo = 1, JunkAlertHi = 2, JunkAlertHiPct = 25;

        public int CasingPerThrow = 10, CasingHearRadius = 5;

        public int CasingAlert1Pct = 30, CasingAlert2Pct = 55;

        public int CasingBoxMin = 3, CasingBoxMax = 10, CasingGunmanMin = 1, CasingGunmanMax = 3;

        public int LaserCost = 1, LaserStamina = 2, LaserRange = 8;

        public int LaserAlert = 1;

        public int SmokeSeenLo = 2, SmokeSeenHi = 4;


        public int ScavHp = 50;
        public int ScavMoveCells = 3;
        public int ScavDamage = 10;
        public int ScavHit = 75;









        public int MeatRatHp = 100;
        public int MeatRatHpExpert = 50, MeatRatHpMaster = 150;
        public int MeatRatSlower = 1;




        public int MeatRatGrowHp = 60;
        public int MeatRatGrowBite = 10;
        public int MeatRatGrowMax = 3;

        public bool MeatRatGrowHeal = false;




        public int RaiderBossArmor = 1;


        public int CampBossHp = 80;
        public int CampBossHpExpert = 70, CampBossHpMaster = 150;

        public int RaiderHatchetBleedChance = 30;

        public int BossMeatMin = 1, BossMeatMax = 2, BossTraps = 1;

        public int BossCrowbarChance = 25, BossScannerChance = 25;


        public int RepKnockedOut = -5;
        public int RepRescued = -5;
        public int RepRescuedGood = -3;

        public int RepRobinGainPct = 150;

        public int RepRobinCalmPct = 200;

        public int GrudgeGunLevel = 2;

        public int RepKilled = -10;
        public int RepKilledCop = -15;
        public int RepBystanderKilledSecurity = -5;
        public int RepTargetLower = 2;
        public int RepTargetSecurity = 1;

        public int RepFloor = -80;




        public int RepTripMax = -15;





        public int RepTripGainMax = 15;




        public bool CartelNoRepLoss;




        public int RepLedgerCleared = 5;


        public int RepQuietLoss = 5;


        public int RepQuietLossCap()
        {
            return RepTripMax > 0 ? 0 : System.Math.Min(RepQuietLoss, -RepTripMax);
        }


        public int RepGainCap(string faction)
        {
            int g = RepTripGainMax < 0 ? 0 : RepTripGainMax;
            return faction == Factions.Security ? g / 3 : g;
        }



        public int RepCartelGloatPct = 50;




        public int RepNoWitnessPct = 50;

        public int RepMaskTargetPct = 50;

        public int HeadscarfDur = 34;

        public int HeadscarfWitnessDur = 7;

        public int HeadscarfHitDur = 7;





        public int RepTheftValuePer = 50;

        public int RepTheftMax = 8;




        public int RepTheftSeenMultiplier = 2;




        public int TheftHeatBonus = 25;


        public int AlertMax = 3;

        public int AlertDecayDays = 3;

        public int AlertLockDays = 3;


        public int CalmBaseCost = 100;


        public int MenluKnockoutPct = 4;
        public int MenluTargetBoxPct = 15;
        public int MenluBaseCost = 100;
        public int MenluStepPct = 150;
        public int MenluValue = 50;

        public int CalmStepPct = 150;

        public int CalmMarkupDecayDays = 3;

        public int CalmLockedPct = 200;






        public int AlertLootCutPercent = 25;






        public int[] LootTierBasis = { 6000, 3000, 900, 100 };








        public int[] LootTierBasisRat = { 4310, 1800, 990, 100 };

















        public int[] LootTierBasisDen = { 5800, 3800, 300, 100 };




        public int CoreHotRat = 1, CoreHotScav = 1, CoreHotDen = 2, CoreHotCartel = 1;



        public int BossHotRat = 1, BossHotScav = 1, BossHotDen = 2, BossHotCartel = 1;





        public int LootNormalTierPctRat = 75, LootNormalTierPctScav = 75, LootNormalTierPctDen = 85, LootNormalTierPctCartel = 80;

        public int CoreHotItems(string siteId) { return SiteRow(siteId).CoreHot; }
        public int BossHotItems(string siteId) { return SiteRow(siteId).BossHot; }
        public int LootNormalTierPct(string siteId) { return SiteRow(siteId).NormalTierPct; }






        public int DenBackpackChance = 3;







        public int LootJunkRat = 2800;
        public int LootJunkScav = 0;
        public int LootJunkDen = 0;

        public int LootJunk(string siteId) { return SiteRow(siteId).Junk; }


        public int[] TierBasis(string siteId) { return SiteRow(siteId).TierBasis; }




        public int[] LootTierBasisCartel = { 5000, 3200, 1500, 300 };




        public int LootAlertRarePct = 100;

        public int LootPityTrips = 6;

        public int LootLuckReset = 80;
        public int LootLuckStep = 10;
        public int LootLuckMax = 120;

        public int LootJackpotPerTrip = 1;




        public int LootRepeatPct = 50;
        public int LootBoxSameMax = 2;



        public int LuckLootPct = 100;

        public int LuckSavePerTrip = 1;

        public int NightBlindRange = 4, NightBlindPenalty = 20;

        public int ItchyPenaltyPct = 8;

        public int LuckBadEmptyPct = 100;

        public int LuckHitPer100 = 20;















        public int[] LootPerBoxRat = { 2, 2, 2 };
        public int[] LootPerBoxScav = { 3, 4, 4 };
        public int[] LootPerBoxDen = { 4, 5, 8 };

        public int[] LootPerBoxCartel = { 3, 4, 6 };





        public int BossBoxLessRat = 0, BossBoxLessScav = 0, BossBoxLessDen = 0, BossBoxLessCartel = 1;





        public sealed class SiteLootRow
        {
            public int[] TierBasis = { 6000, 3000, 900, 100 };
            public int Junk;
            public int CoreHot = 1, BossHot = 1, NormalTierPct = 75;

            public int RoomHot;

            public int[] PerBox = { 3, 4, 4 };
            public int BossBoxLess;
        }

        private readonly System.Collections.Generic.Dictionary<string, SiteLootRow> _extraSites = new System.Collections.Generic.Dictionary<string, SiteLootRow>();


        public void RegisterSite(string id, SiteLootRow row)
        {
            if (string.IsNullOrEmpty(id) || row == null) throw new System.ArgumentException("登记地点要给 id 和一行数");
            if (row.TierBasis == null || row.TierBasis.Length != 4 || row.PerBox == null || row.PerBox.Length != 3) throw new System.ArgumentException("地点 " + id + " 的几率要四个数、件数要三个数");
            _extraSites[id] = row;
        }


        public void EnsureSite(string id, SiteLootRow row)
        {
            if (!_extraSites.ContainsKey(id)) RegisterSite(id, row);
        }


        public SiteLootRow SiteRow(string siteId)
        {
            SiteLootRow r;
            if (siteId != null && _extraSites.TryGetValue(siteId, out r)) return r;
            if (siteId == Sites.RatId) return new SiteLootRow { TierBasis = LootTierBasisRat, Junk = LootJunkRat, CoreHot = CoreHotRat, BossHot = BossHotRat, NormalTierPct = LootNormalTierPctRat, PerBox = LootPerBoxRat, BossBoxLess = BossBoxLessRat };
            if (siteId == Sites.ScavId) return new SiteLootRow { TierBasis = LootTierBasis, Junk = LootJunkScav, CoreHot = CoreHotScav, BossHot = BossHotScav, NormalTierPct = LootNormalTierPctScav, PerBox = LootPerBoxScav, BossBoxLess = BossBoxLessScav };
            if (siteId == Sites.DenId) return new SiteLootRow { TierBasis = LootTierBasisDen, Junk = LootJunkDen, CoreHot = CoreHotDen, BossHot = BossHotDen, NormalTierPct = LootNormalTierPctDen, PerBox = LootPerBoxDen, BossBoxLess = BossBoxLessDen };
            if (siteId == Sites.CartelId) return new SiteLootRow { TierBasis = LootTierBasisCartel, Junk = 0, CoreHot = CoreHotCartel, BossHot = BossHotCartel, NormalTierPct = LootNormalTierPctCartel, PerBox = LootPerBoxCartel, BossBoxLess = BossBoxLessCartel };
            if (siteId == Sites.UpperId) return UpperStorage.SiteRow();
            SiteLootRow themed = RoomThemes.RowOfTable(siteId);
            if (themed != null) return themed;
            throw new System.ArgumentException("没登记的地点：" + (siteId ?? "（空）") + "（要先 RulesConfig.RegisterSite）");
        }


        public int LootPerBox(string siteId, bool marked, bool core)
        {
            int[] a = SiteRow(siteId).PerBox;
            return !marked ? a[0] : core ? a[2] : a[1];
        }





        public int ExitGoodsItems(string siteId) { return LootPerBox(siteId, false, false); }


        public int LootPerBossBox(string siteId)
        {
            int less = SiteRow(siteId).BossBoxLess;
            return System.Math.Max(1, LootPerBox(siteId, true, true) - less);
        }


        public int WoundLight = 2;
        public int WoundHeavy = 5;



        public int RatChargeCells = 6;
        public int RatChargeMinDist = 3;




        public bool RatDashAfterBite = true;


        public DeckDef[] Decks = CardTables.Default();

        public int CardConeMelee = 45, CardConeGun = 60;

        public int CardLockCount = 4, CardLockMove = 6, CardLockDamage = 15;

        public int CardJunkMin = 2, CardJunkMax = 5;

        public int CardSprayHalf = 45, CardSprayCells = 6, CardSprayNeed = 3;

        public int EnemyBandCells = 3;

        public int CardVolleyRadius = 1;

        public int CardGrenadeRadius = 1;

        public int CardStabRings = 2;

        public int CardNumbRounds = 3, CardNumbCut = 10;

        public int CardGuardCut = 10;

        public int CardFleeOnHalf = 2, CardFleeOnAlone = 1;

        public int CardHobbleCells = 1;




        public string CampBossGun = "heavy_handmade_pistol";
        public string[] CampBossGunMods = { "pistol_switch", "rds", "match_barrel" };

        public int CampBossShotDamage = 16;

        public int CampBossShotDamageExpert = 8, CampBossShotDamageMaster = 11;

        public int CartelHp = 70, CartelMoveCells = 3, CartelDamage = 20, CartelHit = 85;





        public int MercHp = 80, MercMoveCells = 3, MercDamage = 18, MercHit = 85, MercGunTierFrom = 1, MercGunTierTo = 2;



        public int MercGuardLen = 8;

        public int MercShotgunGuardLen = 4, MercShotgunGuardHalf = 35;

        public int MercWatchHalf = 30, MercWatchRange = 10, MercWatchSniperRange = 16;

        public int MercClearWide = 3, MercClearLen = 10, MercClearMinRounds = 3;

        public int MercSmokeMinDist = 5;

        public int MercGrabAp = 1, MercGrabHardAp = 2, MercCrippleExtraPain = 20;



        public int UseItemMove = 2;

        public int UseBandageHpPct = 50, UseBandageTemp = 30;

        public int UseOxymoPain = 30, UseOxymoCut = 50, UseOxymoRounds = 3;

        public int UseNudkaPain = 30, UseNudkaCut = 40, UseNudkaDamage = 10, UseNudkaHit = 10;

        public int UseEnergyDist = 5, UseEnergyRounds = 2, UseEnergyCells = 2;

        public int UseFlashRange = 6;





        public int CaptainHp = 150, CaptainHpNormal = 100, CaptainRounds = 6, CaptainSpareMags = 2;
        public int CaptainCardsNormal = 1, CaptainCardsExpert = 2, CaptainCardsMaster = 3;
        public int CaptainRushCells = 4, CaptainButtDamage = 15, CaptainButtPain = 30;





        public int ChaserRoomRounds = 4, RadioCallRounds = 4;






        public int ColdSteps = 2, ColdPain = 20, RelocatePain = 40, RelocateCells = 3, ShelfTipPain = 40, ShelfTipStun = 1;





#if NR_RELEASE
        public bool EnemyTiers = false;
#else
        public bool EnemyTiers = true;
#endif





        public int MercVeteranHp = 120, VeteranComposure = 10, VeteranPainPct = 75, VeteranPctNormal = 25, VeteranPctExpert = 50, VeteranPctMaster = 75;





        public int MercEliteHp = 150, EliteComposure = 20, ElitePainPct = 50, EliteShieldFrontPct = 50, EliteSwiftCells = 2, EliteLastStandPct = 50;






        public int GruntHpCamp = 20, GruntHpDenMelee = 25, GruntHpDenGun = 40, GruntHpUpperMelee = 30, GruntHpUpperGun = 45, GruntHpSwing = 5;






        public bool GruntRooms = true;
        public int GruntMediumFrom = 56, GruntLargeFrom = 96, GruntsSmall = 1, GruntsMedium = 2, GruntsLarge = 3, GruntsHardExtra = 1;




        public int MachineRoarRounds = 2, MachineQuietRounds = 2;

        public int MachineHoodRadius = 4;

        public int MachineHoodNoiseCut = 3;

        public int ShutterSwitchCost = 1, ShutterSwitchRadius = 1, ShutterLiftRadius = 4;

        public int ShutterPryCost = 2, ShutterPryChance = 50, ShutterPryRadius = 6;

        public int CartelGiftPurityMin = 70;

        public int CartelGiftsPerTrip = 2;

        public int CartelFoldExtraMin = 6, CartelFoldRatioPct = 150;



        public int ShutterOpenRounds = 2, ShutterClosedRounds = 2;


        public int LedgerBossHp = 80;
        public int LedgerBossHpExpert = 70, LedgerBossHpMaster = 150;

        public int LedgerNormalSoldiers = 2;

        public int DenNormalKnifeThugs = 1;

        public int NormalRoomEnemyHpPct = 100;

        public int NormalRoomEnemyDmgPct = 100;




        public int NormalFewerRat = 1, NormalFewerScav = 0, NormalFewerDen = 0, NormalFewerCartel = 1;

        public int NormalRoomFewer = -1;

        public int NormalRoomLockCount = 0;




        public bool NormalRoomEasyCards = true;




        public int CampNormalRaiders = 1;

        public int RatBossNormalRats = 2;

        public int LedgerLeverCards = 1;

        public int LedgerOpenCards = 1, LedgerPushCards = 1, LedgerPushCells = 2;

        public int LedgerSpawnPoints = 2, LedgerSpawnFirst = 4, LedgerSpawnEvery = 4, LedgerSpawnCap = 5, LedgerSpawnMax = 6;

        public int PillboxPerTurn = 1, PillboxDependMul = 2;

        public int FirstAidFreePerTurn = 1;

        public int ShieldProt = 15, ShieldEffPermille = 400, ShieldMoveCut = 1;




        public int HandHitNeural = 10, HandHitEmgPlus = 5, HandHitUnspecified = -5;
        public int HandMeleePct = 15, HandBladeDmg = 20, HandBladeBleed = 30;
        public int HandPainNeural = 20, HandPainEmgPlus = 10, HandPainUnspecified = 10;
        public int HandCut = 8, HandThornDmg = 5, HandThornBleed = 30;
        public int HandFocusNeural = 4, HandFocusEmgPlus = 2, HandFocusShots = 5, HandBrace = 1;

        public int HandShotDmg = 40, HandShotBleed = 30, HandShotCost = 1, HandShotHit = 95, HandShotRange = 4, HandShotFalloff = 10, HandShotMaxRange = 6;
        public int HandDamagedPct = 50;

        public int[] HandHitNeuralLv = { 13, 16, 20 }, HandMeleePctLv = { 20, 25, 30 }, HandBladeDmgLv = { 26, 32, 40 };
        public int[] HandPainNeuralLv = { 27, 34, 40 }, HandCutLv = { 10, 12, 14 }, HandThornDmgLv = { 8, 11, 15 };
        public int[] HandFocusNeuralLv = { 5, 6, 8 }, HandBraceHitLv = { 3, 6, 10 }, HandShotDmgLv = { 50, 60, 75 };

        public int ArmRepairCost = 2, ArmPortCost = 3, ArmNeuralCost = 6, ArmAddonCost = 6;
        public int[] ArmLevelCost = { 5, 2, 1 };

        public int CartelPurityMin = 70, CartelPurityMax = 80;





        public int[] ImmunivaxConditionWeights = { 3, 1, 1, 1 };

        public int TonightPackedGuards = 2, TonightPackedPct = 50, TonightPackedMax = 8;

        public int TonightHighVisionLoss = 1, TonightHighHp = 30;





        public int ChargeHitBonus = 15;
        public int ChargeDamageBonus = 10;




        public bool SweepFollows = true;




        public int ThiefHp = 70;
        public int ThiefMoveCells = 3;
        public int ThiefDamage = 20;
        public int ThiefHit = 85;

        public int ThiefKnifeDamage = 30;
        public int ThiefKnifeBleedChance = 30;



        public int CarrierHp = 40;

        public int CarrierMoveCells = 2;



        public int GunmanLoadedMin = 2;

        public int GunmanSpareMags = 1;

        public int GunmanButtDamage = 10;




        public int EnemyLowHitPct = 15;




        public int EnemyLowHitHoldPct = 75;





        public int GunDropChance = 33;





        public int GroundLossPct = 20;





        public int EquipLongGunCost = 2;











        public int ThiefBountyPerHead = 10;




        public int AlarmChanceScav = 30;

        public int AlarmChanceDen = 40;

        public int AlarmMinFromEntry = 5;




        public int AlarmMaxDetour = 2;



        public int RemainsLiningDur = 40;

        public int RemainsBandages = 2;

        public int RemainsMinFromEntry = 2;

        public int RemainsFromEntry = 3;

        public int AlarmCutCost = 1;

        public int AlarmReinforcements = 2;




        public int AlarmReinforcementsCore = 1;

        public int AlarmExtraPerRoom = 1;


        public int AlarmChance(string siteId)
        {
            if (siteId == Sites.ScavId) return AlarmChanceScav;
            if (siteId == Sites.DenId) return AlarmChanceDen;
            return 0;
        }



        public int SubstanceCost = 1;

        public int NaloxoneCost = 1;
        public int BlueBloodHealPerRoom = 15;


        public int AlcoholUlPerLayer = 150000;

        public int BeerLayers = 1, NudkaLayers = 2;

        public int AlcoholPainPerLayer = 20, AlcoholHitPerLayer = 5, AlcoholMeleePerLayer = 5;

        public int AlcoholSafeLayers = 2, CigaretteSafeLayers = 1;

        public int CigarettePainRelief = 10, CigaretteShotHit = 10;

        public int OxymoPainRelief = 50, OxymoLockRounds = 3;


        public int DreamDustUlPerLayer = 800, FantaUlPerLayer = 250, CaffeineUlPerLayer = 2250, NomoreUlPerLayer = 1800;

        public int DreamDustItemUl = 2000, FantaItemUl = 500, CaffeineItemUl = 5000, NomoreItemUl = 4000;

        public int DreamDustPainPerLayer = 40, DreamDustMoveBonus = 1, NomorePainPerLayer = 30, OxymoNumbCut = 10;

        public int DreamDustSafeLayers = 3, OxymoSafeLayers = 2, FantaSafeLayers = 1, CaffeineSafeLayers = 1;

        public int LayerRounds = 3;

        public int FantaHoldRounds = 2;

        public int OverdoseHpPerLayer = 10, MildPoisonHpPerRoom = 5;

        public int BeerLevel = 1, NudkaLevel = 4, CigaretteLevel = 3, DreamDustLevel = 1, OxymoLevel = 1, FantaLevel = 3;

        public int AlcoholUlPerLevel = 85000;

        public int CarbKcalPerMl = 6, FatKcalPer10Ml = 135;

        public int ToxicFrom = 750, LethalFrom = 1000;

        public int EuphoriaWeak = 750, EuphoriaMild = 1000, EuphoriaStrong = 1600, EuphoriaExtreme = 2200;





        public int DazeHitWeak = 5, DazeHitMild = 10, DazeHitStrong = 15, DazeHitExtreme = 20;



        public int SellerMercAmmo45Rolls = 4, SellerMercAmmo45Chance = 12;

        public int SellerGunsmithAmmo45Rolls = 4, SellerGunsmithAmmo45Chance = 50;

        public int SellerSecAmmo12Rolls = 2, SellerSecAmmo12Chance = 50;

        public int SellerSecOwnGunRolls = 1, SellerSecOwnGunChance = 10, SellerSecAmmo762Rolls = 2, SellerSecAmmo762Chance = 50;

        public int SellerGuaranteedAmmo = 2;

        public int DependenceMax = 10, DependenceNightly = 1;






        public int WatchCost = 2;



        public int PistolSkillErgo = 115;
        public int PistolSkillWatchAp = 1;

        public int WatchHitPenalty = 10;


        public int CompactStepCells = 1;

        public int SnipeStaminaExtra = 1;

        public int BucklerStepsPerKill = 1;

        public int PartHeadHitCost = 30;
        public int PartArmHitCost = 20;
        public int PartLegHitCost = 10;
        public int PartHeadDamagePct = 150;
        public int PartHeadAimLoss = 10;
        public int PartArmDamageLossPct = 10;
        public int PartLegCellLoss = 1;
        public int PartTierFirst = 20;
        public int PartTierStep = 10;

        public int RetaliateCost = 1;

        public int GunmanGrenadeChance = 15;

        public int GunmanGrenadeFlashPct = 50;

        public int EnemyFlashStunPlayer = 1;






        public int DazzleCost = 1;
        public int DazzleRange = 2;
        public int DazzleHitPenalty = 30;
        public int DazzleYourHitBonus = 20;

        public int TrapCost = 1;
        public int TrapTakeCost = 1;











        public int StaminaMax = 7;

        public int StaminaPerRoom = 3;

        public int BreatheAp = 1;
        public int BreatheGain = 3;
        public int BreatheGainWeak = 1;
        public int BreatheFed = 30;
        public int BreatheWater = 30;





        public bool RoomRegainCostsNeeds = true;
        public int RoomRegainFed = 30;
        public int RoomRegainWater = 30;

        public int StaminaEnergyDrink = 4;

        public int WatchStamina = 2;
        public int RetaliateStamina = 1;
        public int DazzleStamina = 1;




        public int AimStamina = 1;



        public int DualExtraAp = 1;

        public int VolleyBaseAp = 3;
        public int CqbBaseAp = 3;


        public int VolleyStamina = 2;
        public int VolleyHitPenalty = 0;

        public int TwinStrikeStamina = 3;
        public int TwinStrikeHitPenalty = 0;

        public int CqbStamina = 3;
        public int CqbShotBonus = 20;

        public int PryCost = 1;
        public int PryStamina = 2;
        public int PryCrashPain = 20;
        public int PryBumpPain = 10;
        public int PryCrashNoise = 1;

        public int LightVisionBonus = 2;



        public int EnergySlotStaminaMax = 4;




        public int GuardCost = 1;
        public int GuardStaminaPerHit = 2;
        public int GuardBlockPct = 67;






        public int SuppressCellsPerLayer = 1;
        public int SuppressMinCells = 1;
        public int GrazeFullMilli = 500;
        public int GrazeHalfMilli = 1000;





        public int BulletBodyHalfMilli = 280;
        public int BulletBodyEdgeMilli = 360;
        public int BulletMissMaxMilli = 1100;




        public int BallisticRefHitPct = 71;

        public int BallisticFlareDiv = 20;





        public int DodgeOneHandLess = 5;
        public int DodgeAccuracyBase = 50;
        public int AllyDodgePct = 50;

        public int PierceCells = 3;
        public int PierceHitPenalty = 20;

        public int RangedSneakMultiplier = 2;




        public int AimStackMax = 3;

        public int BipodRangeBonus = 2;



        public int GripGelStamina = 1;

        public int SpareMagReload = 1;
        public int SpareMagHitPenalty = 5;

        public int SprintCost = 1;
        public int SprintStamina = 2;
        public int SprintFreeMoves = 2;

        public int StockBurstPct = 50;



        public int TonightNonePct = 50;

        public int TonightCrowd = 2;

        public int TonightArmed = 2;

        public int TonightGunsSold = 1;

        public int TonightLynched = 2;

        public int TonightOut = 2;
        public int TonightReturnRound = 3;
        public int TonightReturnGap = 2;
        public int TonightCarried = 2;

        public int TonightTraders = 2;

        public int TonightReliefPeople = 1;

        public int TonightRats = 3;

        public int DarkVisionLoss = 1;
        public int DarkRangeLoss = 1;






        public int[] ChallengePoints = { 1, 2, 1, 1, 1, 1, 2, 1, 1, 1, 1, 3 };

        public int ChallengeCapStart = 3;

        public int ChallengeCapStep = 3;

        public int ChallengeCapOld = 10;

        public int ChallengeExtractFromPoints = 7;





        public int ChallengeExtraPctRat = 63;
        public int ChallengeExtraPctScav = 55;
        public int ChallengeExtraPctDen = 65;
        public int ChallengeExtraPctCartel = 80;

        public int ChallengeOddityFromPoints = 5;




        public int ChallengeSupplyCommonPct = 35;
        public int ChallengeSupplyGoodPct = 35;
        public int ChallengeOddityCommonPct = 3;
        public int ChallengeOddityGoodPct = 6;
        public int ChallengeOddityHotPct = 20;
        public int ChallengeOddityJackpotPct = 33;




        public int ChallengeRewardCap100 = 700;
        public int ChallengeRewardK100 = 700;

        public int ChallengeExtraPct(string siteId) { return System.Math.Max(0, siteId == Sites.RatId ? ChallengeExtraPctRat : siteId == Sites.DenId ? ChallengeExtraPctDen : siteId == Sites.CartelId ? ChallengeExtraPctCartel : ChallengeExtraPctScav); }
        public int ChallengeSupplyPct(LootTier t) { return t == LootTier.Common ? ChallengeSupplyCommonPct : t == LootTier.Good ? ChallengeSupplyGoodPct : 0; }
        public int ChallengeOddityPct(LootTier t) { return t == LootTier.Common ? ChallengeOddityCommonPct : t == LootTier.Good ? ChallengeOddityGoodPct : t == LootTier.Hot ? ChallengeOddityHotPct : ChallengeOddityJackpotPct; }

        public int ChallengeBoxCells = 80;

        public int ChallengeCrowd = 2;

        public int ChallengeArmed = 2;

        public int ChallengeHpPct = 20;

        public int ChallengeDamagePct = 10;

        public int ChallengeHitPct = 5;

        public int ChallengeArmored = 2;
        public int ChallengeArmorPieces = 1;

        public int ChallengeHealCutPct = 25;
        public int ChallengeHealCutMax = 75;

        public int ChallengeWoundPct = 20;

        public int ChallengeMoveBonus = 1;

        public string ChallengeKeys = "";



        public int NetTollFood = 50;
        public int NetTollWater = 70;




        public int AmbushBase = -250;
        public int AmbushFought = 60;
        public int AmbushShot = 15;
        public int AmbushAlarm = 150;
        public int AmbushAlert = 10;

        public int AmbushNearPct = 100;
        public int AmbushFarPct = 50;
        public int AmbushBeyondPct = 0;
        public int AmbushMinPct = 5;
        public int AmbushMaxPct = 60;

        public int AmbushStirPct = 15;
        public int AmbushDangerPct = 35;

        public int AmbushKindConst = 50;




        public int AmbushSneakMin = 2, AmbushSneakMax = 3;
        public int AmbushFightMin = 2, AmbushFightMax = 3;
        public int AmbushRatsMin = 2, AmbushRatsMax = 4;
        public int AmbushTalkMin = 1, AmbushTalkMax = 2;


        public int MaxRounds = 40;







        public int GunScoreSel = 60, GunScoreRuns = 30, GunScoreTurns = 6;

        public int[] GunScoreStartWeights = { 0, 147, 814, 1385, 847, 1533, 856, 441, 594, 400, 813, 1376, 563, 92, 0, 42, 0, 0, 41, 56, 0, 0, 0, 0 };
        public ulong GunScoreSeed = 0x5EED6E5UL;
        public int GunScoreComposure = 10;



        public int EnemyGunMaxMods = 2;




        public int GunPoolTempPct = 200;

        public int CartelGunTier = 1;

        public int GunPoolForeignMaxPct = 30;




        public bool EnemyForeignGuns = true;






        public bool BudgetRoomsDen = false, BudgetRoomsRat = false, BudgetRoomsScav = false, BudgetRoomsCartel = false;

        public int BudgetBaseDen = 46, BudgetBaseRat = 85, BudgetBaseScav = 30, BudgetBaseCartel = 21;

        public int BudgetFireRat = 35, BudgetFireScav = 35, BudgetFireDen = 60, BudgetFireCartel = 100;

        public int BudgetDepthDanger1Pct = 60, BudgetDepthDanger2Pct = 100, BudgetDepthCorePct = 150, BudgetDepthBossPct = 250;

        public int BudgetDiffNormalPct = 100, BudgetDiffExpertPct = 120, BudgetDiffMasterPct = 140;

        public int BudgetRaiderPipeWeight = 1, BudgetRaiderCrowbarWeight = 1, BudgetRaiderHatchetWeight = 1;
        public int BudgetThugPipeWeight = 1, BudgetThugKnifeWeight = 2;
        public int BudgetCartelMeleeWeight = 1, BudgetCartelGunWeight = 1;

        public int BudgetLowPct = 85, BudgetHighPct = 110;

        public int BudgetTries = 30;

        public int BudgetDenPipeWeight = 3, BudgetDenCleaverWeight = 3, BudgetDenGunWeight = 2;

        public RulesConfig Clone()
        {
            var c = (RulesConfig)MemberwiseClone();
            if (GunClasses != null) { c.GunClasses = new GunClassDef[GunClasses.Length]; for (int i = 0; i < GunClasses.Length; i++) c.GunClasses[i] = GunClasses[i].Clone(); }
            if (GunTierPct != null) c.GunTierPct = (int[])GunTierPct.Clone();
            if (CritCapTierPct != null) c.CritCapTierPct = (int[])CritCapTierPct.Clone();
            if (ChallengePoints != null) c.ChallengePoints = (int[])ChallengePoints.Clone();
            if (Decks != null) { c.Decks = new DeckDef[Decks.Length]; for (int i = 0; i < Decks.Length; i++) c.Decks[i] = Decks[i].Clone(); }
            return c;
        }
    }
}
