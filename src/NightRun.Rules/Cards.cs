using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public enum CardKind
    {
        None = 0,

        Pursue = 1, Rush = 2, Slash = 3, Sweep = 4, Snatch = 5, Stab = 6,

        LockOn = 7,

        SeekFire = 8, RunFire = 9, SteadyFire = 10, Volley = 11, Spray = 12,

        RatDart = 13, RatBite = 14, RatTear = 15, RatAnkle = 16, RatCharge = 17,

        MeatRam = 18, MeatGnaw = 19, MeatCharge = 20, MeatCrush = 21,

        ScavSwing = 22, ScavPry = 23, ScavGuard = 24, ScavJunk = 25, ScavTruce = 26,

        CartelPress = 27, CartelSmash = 28, CartelRally = 29, CartelSweep = 30, CartelShutter = 31, CartelDrug = 32, CartelGunDrug = 33,

        Flee = 34,

        Butt = 35,

        CartelLever = 36,

        ShotgunClose = 37, ShotgunRush = 38, ShotgunBlast = 39, ShotgunDouble = 40,

        RatFlank = 41, RatScreech = 42, RatBurrow = 43, RatSwarm = 44,
        MeatCall = 45,
        ThiefTrip = 46, ThiefAsh = 47, ThiefDisarm = 48, ThiefHamstring = 49,
        GunSuppress = 50, GunCross = 51, GunHeadshot = 52, GunFlash = 53,
        ShotgunBreach = 54, ShotgunSlug = 55,
        ScavTrap = 56, ScavPilfer = 57, ScavCall = 58,
        CartelPowder = 59, CartelInject = 60, CartelWeld = 61, CartelBinge = 62,

        Pounce = 63, Haymaker = 64, Hesitate = 65, PinShot = 66,
        DoubleTap = 67, RunGun = 68,

        GrenadeShot = 69,

        CartelOpen = 70, CartelPush = 71,
    }


    public enum CardMode
    {

        Semi,

        Lock,

        Sweep,

        Charge,

        Zone,

        Ultimate,

        Still,

        Flee,
    }


    [Flags]
    public enum CardFx
    {
        None = 0,

        Bleed = 1,

        Push = 2,

        Crash = 4,

        Hobble = 8,

        Guard = 16,

        Rally = 32,

        Steal = 64,

        Gun = 128,

        Numb = 256,


        Flank = 1 << 9,

        Trip = 1 << 10,

        Disarm = 1 << 11,

        Pilfer = 1 << 12,

        Call = 1 << 13,
    }


    public sealed class CardDef
    {
        public CardKind Kind;
        public CardMode Mode;

        public int Count;

        public int Move;

        public int Damage;

        public bool DamageAbs;

        public int HitBonus;

        public int Shots;




        public int Opens;

        public int OpenCount { get { return Opens > 1 ? Opens : 1; } }

        public int StepBetween;
        public CardFx Fx;

        public bool IsGun { get { return (Fx & CardFx.Gun) != 0; } }
        public bool Attacks { get { return Mode != CardMode.Still && Mode != CardMode.Flee && Kind != CardKind.Snatch; } }
        public CardDef Clone() { return (CardDef)MemberwiseClone(); }
    }


    public enum DeckKind
    {
        None = 0, ThiefPipe = 1, ThiefKnife = 2, Gunman = 3, Rat = 4, MeatRat = 5, Scav = 6, Raider = 7, ScavGun = 8, CampBoss = 9, CartelMelee = 10, CartelGun = 11,

        Shotgun = 12, CartelShotgun = 13,

        PistolGunman = 14, PistolScavGun = 15, PistolCampBoss = 16, PistolCartelGun = 17,
    }


    public enum DeckAim { Melee = 0, Gun = 1, Shotgun = 2 }


    public sealed class DeckDef
    {
        public DeckKind Deck;
        public DeckAim Aim;


        public int BaseMove, BaseDamage;

        public CardKind Base;
        public CardDef[] Cards;

        public DeckKind RepeatDeck;

        public bool AddsLocks;

        public int LockDamage;
        public DeckDef Clone()
        {
            var d = (DeckDef)MemberwiseClone();
            d.Cards = new CardDef[Cards.Length];
            for (int i = 0; i < Cards.Length; i++) d.Cards[i] = Cards[i].Clone();
            return d;
        }
    }





    public sealed class CardState
    {

        public DeckKind Deck;

        public bool Butt;

        public List<int> Pile = new List<int>();

        public int Flees;

        public bool FleeHalf, FleeAlone;

        public int Drawn;
        public int DrawnRound;

        public int WindUp;
        public int WindUpRound;
        public List<Pos> WindUpCells;

        public Pos WindUpAt;

        public int NumbUntil;

        public bool Shielded;

        public int RallyRound;


        public int SuppressRound, FlashRound, PowderFrom, PowderUntil;

        public Pos PinAt;

        public Pos GrenadeAt;
        public int GrenadeRound;

        public CardState Clone()
        {
            var s = (CardState)MemberwiseClone();
            s.Pile = new List<int>(Pile);
            if (WindUpCells != null) s.WindUpCells = new List<Pos>(WindUpCells);
            return s;
        }
    }


    public static class CardTables
    {
        private static CardDef C(CardKind k, CardMode m, int count, int move, int dmg, CardFx fx = CardFx.None, int hit = 0, int shots = 0, bool abs = false)
        {
            return new CardDef { Kind = k, Mode = m, Count = count, Move = move, Damage = dmg, Fx = fx, HitBonus = hit, Shots = shots, DamageAbs = abs };
        }

        private static CardDef DoubleTap(int count, int opens) { CardDef c = C(CardKind.DoubleTap, CardMode.Semi, count, 3, 0, CardFx.Gun); c.Opens = opens; return c; }
        private static CardDef RunGun(int opens) { CardDef c = C(CardKind.RunGun, CardMode.Semi, 1, 2, 0, CardFx.Gun); c.Opens = opens; c.StepBetween = 1; return c; }
        private static CardDef Pin(int opens) { CardDef c = C(CardKind.PinShot, CardMode.Zone, 1, 0, 0, CardFx.Gun); c.Opens = opens; return c; }


        public static DeckDef[] Default()
        {

            Func<int, int, DeckDef> thief = (baseDmg, sweep) => new DeckDef
            {
                Base = CardKind.Pursue, AddsLocks = true, LockDamage = 15, BaseMove = 3, BaseDamage = baseDmg,
                Cards = new[]
                {
                    C(CardKind.Pursue, CardMode.Semi, 1, 3, baseDmg),
                    C(CardKind.Rush, CardMode.Semi, 1, 4, baseDmg - 10),
                    C(CardKind.Slash, CardMode.Semi, 1, 3, baseDmg - 10, CardFx.Bleed),
                    C(CardKind.Sweep, CardMode.Sweep, 2, 0, sweep),
                    C(CardKind.Snatch, CardMode.Semi, 1, 3, 0, CardFx.Steal),
                    C(CardKind.Stab, CardMode.Ultimate, 1, 1, 30, CardFx.Bleed, abs: true),
                }
            };
            DeckDef pipe = thief(20, 20); pipe.Deck = DeckKind.ThiefPipe;
            DeckDef knife = thief(30, 25); knife.Deck = DeckKind.ThiefKnife;


            Func<DeckKind, bool, DeckDef> gun = (k, spray) =>
            {
                var cards = new List<CardDef>
                {
                    C(CardKind.SeekFire, CardMode.Semi, 1, 3, 0, CardFx.Gun),
                    C(CardKind.RunFire, CardMode.Semi, 1, 4, 0, CardFx.Gun, hit: -15),
                    C(CardKind.SteadyFire, CardMode.Semi, 1, 1, 0, CardFx.Gun, hit: 15),
                    C(CardKind.Volley, CardMode.Zone, 2, 0, 0, CardFx.Gun, hit: 15, shots: 2),
                };
                if (spray) cards.Add(C(CardKind.Spray, CardMode.Ultimate, 1, 0, 0, CardFx.Gun, shots: 3));
                return new DeckDef { Deck = k, Aim = DeckAim.Gun, Base = CardKind.SeekFire, Cards = cards.ToArray(), BaseMove = 3 };
            };
            DeckDef gunman = gun(DeckKind.Gunman, true);
            DeckDef scavGun = gun(DeckKind.ScavGun, false);
            DeckDef boss = gun(DeckKind.CampBoss, false);


            DeckDef rat = new DeckDef
            {
                Deck = DeckKind.Rat, Base = CardKind.RatBite, BaseMove = 4, BaseDamage = 10,
                Cards = new[]
                {
                    C(CardKind.RatDart, CardMode.Semi, 2, 5, 5),
                    C(CardKind.RatBite, CardMode.Semi, 1, 4, 10),
                    C(CardKind.RatTear, CardMode.Semi, 1, 3, 10, CardFx.Bleed),
                    C(CardKind.RatAnkle, CardMode.Semi, 1, 3, 5, CardFx.Hobble),
                    C(CardKind.RatCharge, CardMode.Charge, 1, 0, 10),
                }
            };

            DeckDef meat = new DeckDef
            {
                Deck = DeckKind.MeatRat, Base = CardKind.MeatRam, BaseMove = 3, BaseDamage = 10,
                Cards = new[]
                {
                    C(CardKind.MeatRam, CardMode.Semi, 2, 3, 10, CardFx.Push),
                    C(CardKind.MeatGnaw, CardMode.Semi, 1, 2, 20, CardFx.Bleed),
                    C(CardKind.MeatCharge, CardMode.Charge, 2, 0, 10),
                    C(CardKind.MeatCrush, CardMode.Ultimate, 1, 5, 20, CardFx.Bleed),
                }
            };

            DeckDef scav = new DeckDef
            {
                Deck = DeckKind.Scav, Base = CardKind.ScavSwing, AddsLocks = true, LockDamage = 8, BaseMove = 3, BaseDamage = 10,
                Cards = new[]
                {
                    C(CardKind.ScavSwing, CardMode.Semi, 2, 3, 10),
                    C(CardKind.ScavPry, CardMode.Semi, 1, 2, 10, CardFx.Push | CardFx.Crash),
                    C(CardKind.ScavGuard, CardMode.Semi, 1, 1, 5, CardFx.Guard),
                    C(CardKind.ScavJunk, CardMode.Zone, 2, 0, 10),
                    C(CardKind.ScavTruce, CardMode.Still, 1, 0, 0),
                }
            };

            DeckDef raider = new DeckDef
            {
                Deck = DeckKind.Raider, Base = CardKind.ScavSwing, AddsLocks = true, LockDamage = 8, BaseMove = 3, BaseDamage = 10,
                Cards = new[]
                {
                    C(CardKind.ScavSwing, CardMode.Semi, 3, 3, 10),
                    C(CardKind.ScavPry, CardMode.Semi, 1, 2, 10, CardFx.Push | CardFx.Crash),
                    C(CardKind.ScavGuard, CardMode.Semi, 1, 1, 5, CardFx.Guard),
                    C(CardKind.ScavJunk, CardMode.Zone, 2, 0, 10),
                }
            };

            DeckDef cartel = new DeckDef
            {
                Deck = DeckKind.CartelMelee, Base = CardKind.CartelPress, AddsLocks = true, LockDamage = 15, BaseMove = 3, BaseDamage = 20,
                Cards = new[]
                {
                    C(CardKind.CartelPress, CardMode.Semi, 2, 4, 10),
                    C(CardKind.CartelSmash, CardMode.Semi, 1, 2, 25),
                    C(CardKind.CartelRally, CardMode.Semi, 1, 3, 10, CardFx.Rally),
                    C(CardKind.CartelSweep, CardMode.Sweep, 1, 0, 30),
                    C(CardKind.CartelShutter, CardMode.Still, 1, 3, 0),
                    C(CardKind.CartelDrug, CardMode.Ultimate, 1, 3, 20, CardFx.Numb),
                }
            };

            DeckDef cartelGun = new DeckDef
            {
                Deck = DeckKind.CartelGun, Aim = DeckAim.Gun, Base = CardKind.SeekFire, BaseMove = 3,
                Cards = new[]
                {
                    C(CardKind.SeekFire, CardMode.Semi, 2, 3, 0, CardFx.Gun),
                    C(CardKind.RunFire, CardMode.Semi, 1, 4, 0, CardFx.Gun, hit: -15),
                    C(CardKind.SteadyFire, CardMode.Semi, 1, 1, 0, CardFx.Gun, hit: 15),
                    C(CardKind.Volley, CardMode.Zone, 1, 0, 0, CardFx.Gun, hit: 15, shots: 2),
                    C(CardKind.CartelShutter, CardMode.Still, 1, 3, 0),
                    C(CardKind.CartelGunDrug, CardMode.Ultimate, 1, 0, 0, CardFx.Gun | CardFx.Numb, shots: 2),
                }
            };

            Func<DeckKind, bool, DeckDef> shotgun = (k, cartelCards) =>
            {
                var cards = new List<CardDef>
                {
                    C(CardKind.ShotgunClose, CardMode.Semi, 2, 3, 0, CardFx.Gun),
                    C(CardKind.ShotgunRush, CardMode.Semi, 1, 4, 0, CardFx.Gun, hit: -15),
                    C(CardKind.ShotgunBlast, CardMode.Zone, 2, 0, 0, CardFx.Gun),
                    C(CardKind.ShotgunDouble, CardMode.Ultimate, 1, 0, 0, CardFx.Gun, shots: 2),
                };
                if (cartelCards)
                {

                    cards.Add(C(CardKind.CartelShutter, CardMode.Still, 1, 3, 0));
                    cards.Add(C(CardKind.CartelGunDrug, CardMode.Ultimate, 1, 0, 0, CardFx.Gun | CardFx.Numb, shots: 2));
                }
                return new DeckDef { Deck = k, Aim = DeckAim.Shotgun, Base = CardKind.ShotgunClose, Cards = cards.ToArray(), BaseMove = 3 };
            };
            DeckDef shotgunDeck = shotgun(DeckKind.Shotgun, false);
            DeckDef cartelShotgun = shotgun(DeckKind.CartelShotgun, true);


            Func<DeckDef, DeckKind, int, int, DeckDef> repeat = (host, k, opens, pinOpens) =>
            {
                var cards = new List<CardDef>
                {
                    DoubleTap(2, opens),
                    RunGun(opens),
                    C(CardKind.SteadyFire, CardMode.Semi, 1, 1, 0, CardFx.Gun, hit: 15),
                    Pin(pinOpens),
                    C(CardKind.Hesitate, CardMode.Still, 1, 0, 0),
                };
                foreach (CardDef c in host.Cards)
                    if (c.Mode == CardMode.Ultimate || c.Mode == CardMode.Still) cards.Add(c.Clone());
                host.RepeatDeck = k;
                return new DeckDef { Deck = k, Aim = host.Aim, Base = CardKind.DoubleTap, Cards = cards.ToArray(), BaseMove = host.BaseMove };
            };


            return new[] { pipe, knife, gunman, rat, meat, scav, raider, scavGun, boss, cartel, cartelGun, shotgunDeck, cartelShotgun,
                repeat(gunman, DeckKind.PistolGunman, 2, 2), repeat(scavGun, DeckKind.PistolScavGun, 2, 2), repeat(boss, DeckKind.PistolCampBoss, 1, 1), repeat(cartelGun, DeckKind.PistolCartelGun, 2, 1) };
        }


        public static CardDef Special(CardKind k, RulesConfig c, DeckDef deck)
        {
            switch (k)
            {
                case CardKind.Flee: return C(CardKind.Flee, CardMode.Flee, 0, 3, 0);
                case CardKind.Butt: return C(CardKind.Butt, CardMode.Semi, 0, 3, c.GunmanButtDamage, abs: true);
                case CardKind.LockOn: return C(CardKind.LockOn, CardMode.Lock, c.CardLockCount, c.CardLockMove, deck != null && deck.LockDamage > 0 ? deck.LockDamage : c.CardLockDamage, abs: true);
                case CardKind.CartelLever: return C(CardKind.CartelLever, CardMode.Still, c.LedgerLeverCards, 0, 0);
                case CardKind.CartelOpen: return C(CardKind.CartelOpen, CardMode.Still, c.LedgerOpenCards, 0, 0);
                case CardKind.CartelPush: return C(CardKind.CartelPush, CardMode.Still, c.LedgerPushCards, 0, 0);
                case CardKind.GrenadeShot: return C(CardKind.GrenadeShot, CardMode.Zone, 0, deck != null ? deck.BaseMove : 3, 0, CardFx.Gun);
            }
            return null;
        }


        public static string IdOf(CardKind k)
        {
            switch (k)
            {
                case CardKind.Pursue: return "pursue";
                case CardKind.Rush: return "rush";
                case CardKind.Slash: return "slash";
                case CardKind.Sweep: return "sweep";
                case CardKind.Snatch: return "snatch";
                case CardKind.Stab: return "stab";
                case CardKind.LockOn: return "lock";
                case CardKind.SeekFire: return "seek_fire";
                case CardKind.RunFire: return "run_fire";
                case CardKind.SteadyFire: return "steady_fire";
                case CardKind.Volley: return "volley";
                case CardKind.Spray: return "spray";
                case CardKind.RatDart: return "rat_dart";
                case CardKind.RatBite: return "rat_bite";
                case CardKind.RatTear: return "rat_tear";
                case CardKind.RatAnkle: return "rat_ankle";
                case CardKind.RatCharge: return "rat_charge";
                case CardKind.MeatRam: return "meat_ram";
                case CardKind.MeatGnaw: return "meat_gnaw";
                case CardKind.MeatCharge: return "meat_charge";
                case CardKind.MeatCrush: return "meat_crush";
                case CardKind.ScavSwing: return "scav_swing";
                case CardKind.ScavPry: return "scav_pry";
                case CardKind.ScavGuard: return "scav_guard";
                case CardKind.ScavJunk: return "scav_junk";
                case CardKind.ScavTruce: return "scav_truce";
                case CardKind.CartelPress: return "cartel_press";
                case CardKind.CartelSmash: return "cartel_smash";
                case CardKind.CartelRally: return "cartel_rally";
                case CardKind.CartelSweep: return "cartel_sweep";
                case CardKind.CartelShutter: return "cartel_shutter";
                case CardKind.CartelDrug: return "cartel_drug";
                case CardKind.CartelGunDrug: return "cartel_gun_drug";
                case CardKind.Flee: return "flee";
                case CardKind.Butt: return "butt";
                case CardKind.CartelLever: return "cartel_lever";
                case CardKind.CartelOpen: return "cartel_open";
                case CardKind.CartelPush: return "cartel_push";
                case CardKind.ShotgunClose: return "shotgun_close";
                case CardKind.ShotgunRush: return "shotgun_rush";
                case CardKind.ShotgunBlast: return "shotgun_blast";
                case CardKind.ShotgunDouble: return "shotgun_double";
                case CardKind.RatFlank: return "rat_flank";
                case CardKind.RatScreech: return "rat_screech";
                case CardKind.RatBurrow: return "rat_burrow";
                case CardKind.RatSwarm: return "rat_swarm";
                case CardKind.MeatCall: return "meat_call";
                case CardKind.ThiefTrip: return "thief_trip";
                case CardKind.ThiefAsh: return "thief_ash";
                case CardKind.ThiefDisarm: return "thief_disarm";
                case CardKind.ThiefHamstring: return "thief_hamstring";
                case CardKind.GunSuppress: return "gun_suppress";
                case CardKind.GunCross: return "gun_cross";
                case CardKind.GunHeadshot: return "gun_headshot";
                case CardKind.GunFlash: return "gun_flash";
                case CardKind.ShotgunBreach: return "shotgun_breach";
                case CardKind.ShotgunSlug: return "shotgun_slug";
                case CardKind.ScavTrap: return "scav_trap";
                case CardKind.ScavPilfer: return "scav_pilfer";
                case CardKind.ScavCall: return "scav_call";
                case CardKind.CartelPowder: return "cartel_powder";
                case CardKind.CartelInject: return "cartel_inject";
                case CardKind.CartelWeld: return "cartel_weld";
                case CardKind.CartelBinge: return "cartel_binge";
                case CardKind.Pounce: return "pounce";
                case CardKind.Haymaker: return "haymaker";
                case CardKind.Hesitate: return "hesitate";
                case CardKind.PinShot: return "pin_shot";
                case CardKind.DoubleTap: return "double_tap";
                case CardKind.RunGun: return "run_gun";
                case CardKind.GrenadeShot: return "grenade_shot";
            }
            return "none";
        }




        public sealed class Swap
        {
            public RunDifficulty From;
            public DeckKind Deck;
            public CardKind Old;
            public int Remove;
            public CardDef New;
        }





        public static List<Swap> HardSwaps()
        {
            var l = new List<Swap>();
            Action<RunDifficulty, DeckKind[], CardKind, int, CardDef> add = (d, decks, old, n, nw) => { foreach (DeckKind k in decks) l.Add(new Swap { From = d, Deck = k, Old = old, Remove = n, New = nw.Clone() }); };
            const RunDifficulty E = RunDifficulty.Expert, M = RunDifficulty.Master;
            DeckKind[] rat = { DeckKind.Rat }, meat = { DeckKind.MeatRat }, thief = { DeckKind.ThiefPipe, DeckKind.ThiefKnife };
            DeckKind[] pistols = { DeckKind.PistolGunman, DeckKind.PistolScavGun, DeckKind.PistolCampBoss, DeckKind.PistolCartelGun };
            DeckKind[] guns = { DeckKind.Gunman, DeckKind.ScavGun, DeckKind.CampBoss, DeckKind.CartelGun,
                DeckKind.PistolGunman, DeckKind.PistolScavGun, DeckKind.PistolCampBoss, DeckKind.PistolCartelGun };
            DeckKind[] shot = { DeckKind.Shotgun, DeckKind.CartelShotgun }, scav = { DeckKind.Scav, DeckKind.Raider };
            DeckKind[] cartelAll = { DeckKind.CartelMelee, DeckKind.CartelGun, DeckKind.CartelShotgun, DeckKind.PistolCartelGun };


            add(E, rat, CardKind.RatDart, 0, C(CardKind.RatScreech, CardMode.Still, 1, 0, 0, CardFx.Call));
            add(E, rat, CardKind.RatDart, 2, C(CardKind.RatFlank, CardMode.Semi, 1, 4, 10, CardFx.Flank));
            add(M, rat, CardKind.RatBite, 1, C(CardKind.RatBurrow, CardMode.Zone, 1, 0, 10));
            add(M, rat, CardKind.RatTear, 1, C(CardKind.RatSwarm, CardMode.Ultimate, 1, 0, 20));

            add(M, meat, CardKind.MeatRam, 1, C(CardKind.MeatCall, CardMode.Still, 1, 0, 0, CardFx.Call));

            add(E, new[] { DeckKind.ThiefPipe }, CardKind.Rush, 1, C(CardKind.ThiefTrip, CardMode.Semi, 1, 3, 10, CardFx.Trip));
            add(E, new[] { DeckKind.ThiefKnife }, CardKind.Rush, 1, C(CardKind.ThiefTrip, CardMode.Semi, 1, 3, 20, CardFx.Trip));
            add(E, thief, CardKind.Slash, 1, C(CardKind.ThiefAsh, CardMode.Zone, 1, 0, 0));
            add(M, thief, CardKind.Snatch, 1, C(CardKind.ThiefDisarm, CardMode.Semi, 1, 3, 0, CardFx.Disarm));
            add(M, thief, CardKind.Stab, 1, C(CardKind.ThiefHamstring, CardMode.Ultimate, 1, 1, 30, CardFx.Bleed | CardFx.Hobble, abs: true));


            add(E, guns, CardKind.RunFire, 1, C(CardKind.GunSuppress, CardMode.Semi, 1, 3, 0, CardFx.Gun, hit: -15, shots: 1));
            add(E, pistols, CardKind.RunGun, 1, C(CardKind.GunSuppress, CardMode.Semi, 1, 3, 0, CardFx.Gun, hit: -15, shots: 1));
            add(E, guns, CardKind.SteadyFire, 1, C(CardKind.GunCross, CardMode.Semi, 1, 3, 0, CardFx.Gun));
            add(M, new[] { DeckKind.Gunman, DeckKind.PistolGunman }, CardKind.Spray, 1, C(CardKind.GunHeadshot, CardMode.Ultimate, 1, 0, 0, CardFx.Gun, hit: 30, shots: 1));
            add(M, new[] { DeckKind.Gunman, DeckKind.ScavGun, DeckKind.CampBoss }, CardKind.Volley, 1, C(CardKind.GunFlash, CardMode.Zone, 1, 0, 0));
            add(M, new[] { DeckKind.PistolGunman, DeckKind.PistolScavGun, DeckKind.PistolCampBoss }, CardKind.DoubleTap, 1, C(CardKind.GunFlash, CardMode.Zone, 1, 0, 0));

            add(E, shot, CardKind.ShotgunRush, 1, C(CardKind.ShotgunBreach, CardMode.Semi, 1, 4, 0, CardFx.Gun));
            add(M, shot, CardKind.ShotgunDouble, 1, C(CardKind.ShotgunSlug, CardMode.Ultimate, 1, 0, 0, CardFx.Gun, shots: 1));

            add(E, scav, CardKind.ScavTruce, 1, C(CardKind.ScavTrap, CardMode.Zone, 1, 0, 0));
            add(E, scav, CardKind.ScavGuard, 1, C(CardKind.ScavPilfer, CardMode.Semi, 1, 3, 5, CardFx.Pilfer));
            add(M, scav, CardKind.ScavJunk, 1, C(CardKind.ScavCall, CardMode.Still, 1, 0, 0, CardFx.Call));

            add(E, new[] { DeckKind.CartelMelee }, CardKind.CartelSmash, 1, C(CardKind.CartelPowder, CardMode.Zone, 1, 0, 0));
            add(E, new[] { DeckKind.CartelMelee }, CardKind.CartelRally, 1, C(CardKind.CartelInject, CardMode.Semi, 1, 3, 0));
            add(M, cartelAll, CardKind.CartelShutter, 1, C(CardKind.CartelWeld, CardMode.Still, 1, 3, 0));
            add(M, new[] { DeckKind.CartelMelee }, CardKind.CartelDrug, 1, C(CardKind.CartelBinge, CardMode.Ultimate, 1, 3, 20, CardFx.Numb));
            add(M, new[] { DeckKind.CartelGun, DeckKind.CartelShotgun, DeckKind.PistolCartelGun }, CardKind.CartelGunDrug, 1, C(CardKind.CartelBinge, CardMode.Ultimate, 1, 0, 0, CardFx.Gun | CardFx.Numb, shots: 2));
            return l;
        }






        public static List<Swap> NormalSwaps()
        {
            var l = new List<Swap>();
            Action<DeckKind[], CardKind, int, CardDef> add = (decks, old, n, nw) => { foreach (DeckKind k in decks) l.Add(new Swap { From = RunDifficulty.Normal, Deck = k, Old = old, Remove = n, New = nw.Clone() }); };
            DeckKind[] guns = { DeckKind.Gunman, DeckKind.ScavGun, DeckKind.CartelGun }, shot = { DeckKind.Shotgun, DeckKind.CartelShotgun };
            CardDef hesitate = C(CardKind.Hesitate, CardMode.Still, 1, 0, 0);

            add(new[] { DeckKind.Rat }, CardKind.RatDart, 1, C(CardKind.Pounce, CardMode.Zone, 1, 4, 10));

            add(new[] { DeckKind.ThiefPipe }, CardKind.Rush, 1, C(CardKind.Pounce, CardMode.Zone, 1, 3, 20));
            add(new[] { DeckKind.ThiefKnife }, CardKind.Rush, 1, C(CardKind.Pounce, CardMode.Zone, 1, 3, 30));
            add(new[] { DeckKind.ThiefPipe }, CardKind.Slash, 1, C(CardKind.Haymaker, CardMode.Ultimate, 1, 0, 30));
            add(new[] { DeckKind.ThiefKnife }, CardKind.Slash, 1, C(CardKind.Haymaker, CardMode.Ultimate, 1, 0, 40));
            add(new[] { DeckKind.ThiefPipe, DeckKind.ThiefKnife }, CardKind.Sweep, 1, hesitate);

            add(guns, CardKind.RunFire, 1, C(CardKind.PinShot, CardMode.Zone, 1, 0, 0, CardFx.Gun, shots: 1));
            add(guns, CardKind.SteadyFire, 1, hesitate);
            DeckKind[] pistols = { DeckKind.PistolGunman, DeckKind.PistolScavGun, DeckKind.PistolCartelGun };
            add(pistols, CardKind.RunGun, 1, Pin(2));
            add(pistols, CardKind.SteadyFire, 1, hesitate);

            add(shot, CardKind.ShotgunRush, 1, hesitate);

            add(new[] { DeckKind.Scav }, CardKind.ScavSwing, 1, C(CardKind.Pounce, CardMode.Zone, 1, 3, 10));

            add(new[] { DeckKind.CartelMelee }, CardKind.CartelPress, 1, C(CardKind.Pounce, CardMode.Zone, 1, 3, 20));
            add(new[] { DeckKind.CartelMelee }, CardKind.CartelPress, 1, hesitate);
            add(new[] { DeckKind.CartelMelee }, CardKind.CartelSmash, 1, C(CardKind.Haymaker, CardMode.Ultimate, 1, 0, 30));
            return l;
        }






        public static DeckDef ForDifficulty(DeckDef d, RunDifficulty diff, List<Swap> swaps, bool boss = true, List<Swap> normalSwaps = null)
        {
            if (d == null) return d;
            if (diff == RunDifficulty.Normal)
            {
                if (boss || normalSwaps == null) return d;
                swaps = normalSwaps;
            }
            DeckDef o = d.Clone();
            var cards = new List<CardDef>(o.Cards);
            foreach (Swap s in swaps)
            {
                if (s.Deck != o.Deck || diff < s.From) continue;
                if (diff == RunDifficulty.Normal && s.From != RunDifficulty.Normal) continue;
                int at = cards.FindIndex(c => c.Kind == s.Old);
                if (at < 0) continue;
                if (s.Remove > 0)
                {
                    cards[at].Count -= s.Remove;
                    if (cards[at].Count <= 0) cards.RemoveAt(at);
                }
                CardDef had = cards.Find(c => c.Kind == s.New.Kind);
                if (had == null) cards.Add(s.New.Clone());
                else had.Count += s.New.Count;
            }
            o.Cards = cards.ToArray();
            return o;
        }
    }
}
