using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class SellerRoll
    {
        public string Item;
        public int Rolls, Chance;
    }


    public sealed class SellerGive
    {
        public string Item;
        public int Count;
    }











    public static class SellerStock
    {
        public const string Ammo45 = "nightrun.ammo_45";
        public const string Ammo12 = "nightrun.ammo_12g";


        public const string Merc = "merc_gun_seller";

        public const string Gunsmith = "lower_level_gunsmith";

        public const string SecSurplus = "secSurplusMerchant";

        public const string Revolver = "revolver";
        public const string Shotgun = "shotgun";


        public static bool Handles(string seller) { return seller == Merc || seller == Gunsmith || seller == SecSurplus; }


        public static List<SellerRoll> Rolls(string seller, bool permitIII, RulesConfig c)
        {
            var list = new List<SellerRoll>();
            if (seller == Merc) list.Add(new SellerRoll { Item = Ammo45, Rolls = c.SellerMercAmmo45Rolls, Chance = c.SellerMercAmmo45Chance });
            else if (seller == Gunsmith) list.Add(new SellerRoll { Item = Ammo45, Rolls = c.SellerGunsmithAmmo45Rolls, Chance = c.SellerGunsmithAmmo45Chance });
            else if (seller == SecSurplus && permitIII) list.Add(new SellerRoll { Item = Ammo12, Rolls = c.SellerSecAmmo12Rolls, Chance = c.SellerSecAmmo12Chance });

            if (seller == Merc && c.OwnGuns)
            {
                list.Add(new SellerRoll { Item = OwnGuns.Ammo762, Rolls = c.SellerMercAmmo762Rolls, Chance = c.SellerMercAmmo762Chance });
                list.Add(new SellerRoll { Item = OwnGuns.Ammo762P, Rolls = c.SellerMercAmmo762PRolls, Chance = c.SellerMercAmmo762PChance });
                list.Add(new SellerRoll { Item = OwnGuns.Ammo762Nl, Rolls = c.SellerMercAmmo762NlRolls, Chance = c.SellerMercAmmo762NlChance });
                if (permitIII)
                    foreach (OwnGunDef g in OwnGuns.All)
                        list.Add(new SellerRoll { Item = g.Id, Rolls = c.SellerMercOwnGunRolls, Chance = c.SellerMercOwnGunChance });
            }
            return list;
        }





        public static List<SellerGive> Guaranteed(string seller, IEnumerable<string> placed, RulesConfig c)
        {
            var list = new List<SellerGive>();
            if (placed == null || c.SellerGuaranteedAmmo <= 0) return list;
            string gun = seller == Merc || seller == Gunsmith ? Revolver : seller == SecSurplus ? Shotgun : null;
            if (gun == null) return list;
            int guns = 0;
            foreach (string id in placed) if (id == gun) guns++;
            if (guns > 0) list.Add(new SellerGive { Item = gun == Revolver ? Ammo45 : Ammo12, Count = guns * c.SellerGuaranteedAmmo });
            return list;
        }
    }
}
