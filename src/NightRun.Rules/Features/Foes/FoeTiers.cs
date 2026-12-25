using System;

namespace NightRun.Rules
{

    [Flags]
    public enum FoeHabit
    {
        None = 0,

        Hide = 1,

        Angle = 2,

        ClearLine = 4,

        OffBand = 8,
    }





    public sealed class FoeTier
    {

        public readonly int Id;

        public readonly string Name;

        public readonly Func<RulesConfig, int> MercHp;

        public readonly Func<RulesConfig, int> Composure;

        public readonly Func<RulesConfig, int> PainPct;

        public readonly Func<Unit, int> TonightHp;

        public readonly DeckKind MeleeDeck, GunDeck;

        public readonly FoeHabit Habits;

        public readonly bool Firm;

        public readonly bool WakesFree;

        public readonly bool BetterGun;

        public readonly bool MachineGun;

        public readonly bool Affixes;

        public readonly bool Mob;

        public readonly bool Leads;

        public readonly FoeHabit Lends, LendsFlanker;

        public FoeTier(int id, string name, Func<RulesConfig, int> mercHp, Func<RulesConfig, int> composure, Func<RulesConfig, int> painPct, Func<Unit, int> tonightHp,
            DeckKind meleeDeck, DeckKind gunDeck, FoeHabit habits, bool firm, bool wakesFree, bool betterGun, bool machineGun, bool affixes, bool mob,
            bool leads, FoeHabit lends, FoeHabit lendsFlanker)
        {
            Id = id; Name = name;
            MercHp = mercHp; Composure = composure; PainPct = painPct; TonightHp = tonightHp;
            MeleeDeck = meleeDeck; GunDeck = gunDeck; Habits = habits;
            Firm = firm; WakesFree = wakesFree; BetterGun = betterGun; MachineGun = machineGun; Affixes = affixes; Mob = mob;
            Leads = leads; Lends = lends; LendsFlanker = lendsFlanker;
        }
    }





    public static class FoeTiers
    {
        private const FoeHabit Smart = FoeHabit.Hide | FoeHabit.Angle | FoeHabit.ClearLine | FoeHabit.OffBand;


        public static readonly FoeTier Grunt = new FoeTier(-1, "grunt",
            mercHp: null, composure: null, painPct: null, tonightHp: u => u.MaxHp,
            meleeDeck: DeckKind.GruntMelee, gunDeck: DeckKind.GruntGun, habits: FoeHabit.None,
            firm: false, wakesFree: false, betterGun: false, machineGun: false, affixes: false, mob: true,
            leads: false, lends: FoeHabit.None, lendsFlanker: FoeHabit.None);


        public static readonly FoeTier Normal = new FoeTier(0, "normal",
            mercHp: null, composure: null, painPct: null, tonightHp: null,
            meleeDeck: DeckKind.None, gunDeck: DeckKind.None, habits: FoeHabit.None,
            firm: false, wakesFree: false, betterGun: false, machineGun: false, affixes: false, mob: false,
            leads: false, lends: FoeHabit.None, lendsFlanker: FoeHabit.None);


        public static readonly FoeTier Veteran = new FoeTier(1, "veteran",
            mercHp: c => c.MercVeteranHp, composure: c => c.VeteranComposure, painPct: c => c.VeteranPainPct, tonightHp: null,
            meleeDeck: DeckKind.None, gunDeck: DeckKind.None, habits: Smart,
            firm: false, wakesFree: false, betterGun: true, machineGun: true, affixes: false, mob: false,
            leads: false, lends: FoeHabit.None, lendsFlanker: FoeHabit.None);


        public static readonly FoeTier Elite = new FoeTier(2, "elite",
            mercHp: c => c.MercEliteHp, composure: c => c.EliteComposure, painPct: c => c.ElitePainPct, tonightHp: null,
            meleeDeck: DeckKind.None, gunDeck: DeckKind.None, habits: Smart,
            firm: true, wakesFree: true, betterGun: true, machineGun: true, affixes: true, mob: false,
            leads: true, lends: FoeHabit.ClearLine | FoeHabit.OffBand, lendsFlanker: FoeHabit.Angle);

        private static readonly FoeTier[] All = { Grunt, Normal, Veteran, Elite };


        public static FoeTier Of(Unit u) { return u == null || u.IsAlly ? Normal : Of(u.Tier); }


        internal static FoeTier Called(string name) { return Array.Find(All, t => t.Name == name); }
        internal static string[] Names() { return Array.ConvertAll(All, t => t.Name); }


        public static FoeTier Of(int id)
        {
            foreach (FoeTier t in All) if (t.Id == id) return t;
            throw new ArgumentOutOfRangeException("id", "敌人没有第 " + id + " 档，要在 FoeTiers.All 里登记");
        }
    }
}
