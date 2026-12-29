namespace NightRun.Rules
{

    public sealed class BudgetKind
    {

        public readonly string Key;

        public readonly char Ch;
        public readonly SiteNum Weight;
        public readonly bool Gun;

        public readonly string Melee;

        public readonly int Cost;

        public BudgetKind(string key, char ch, SiteNum weight, bool gun = false, string melee = null, int cost = 0) { Key = key; Ch = ch; Weight = weight; Gun = gun; Melee = melee; Cost = cost; }
    }


    public sealed class BudgetCast
    {
        public BudgetKind[] Kinds;

        public string AlsoDrawn;

        public string FixedChar, FixedKey;

        public string GunBody;

        public GunUser? GunUser;
        public SiteNum GunFromTier, GunToTier;


        public static BudgetCast None()
        {
            return new BudgetCast { Kinds = new BudgetKind[0], AlsoDrawn = "", FixedChar = "", FixedKey = "", GunBody = "", GunUser = Rules.GunUser.Other, GunFromTier = 0, GunToTier = 0 };
        }


        internal string Drawn
        {
            get
            {
                string s = "";
                foreach (BudgetKind k in Kinds) if (s.IndexOf(k.Ch) < 0) s += k.Ch;
                return s + AlsoDrawn;
            }
        }
    }





    public sealed class SiteBudget
    {

        public SiteNum On;

        public SiteNum Base;

        public BudgetCast Room, Boss;

        public bool? Hiding;

        public static SiteBudget Off() { return new SiteBudget { On = 0, Base = 0, Room = BudgetCast.None(), Boss = BudgetCast.None(), Hiding = false }; }
    }
}
