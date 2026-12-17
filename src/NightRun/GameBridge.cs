using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class GameBridge
    {

        private static readonly Dictionary<string, WeaponClass> Melee = new Dictionary<string, WeaponClass>
        {
            { "pipe_weapon", WeaponClass.Blunt }, { "crowbar", WeaponClass.Blunt },
            { "glass_shard_shiv", WeaponClass.Blade }, { "box_cutter", WeaponClass.Blade },
            { "kitchen_knife", WeaponClass.Blade }, { "kitchen_cleaver", WeaponClass.Blade },
            { "combat_knife", WeaponClass.Blade }, { "skinning_knife", WeaponClass.Blade },
            { "hatchet", WeaponClass.HeavyBlade }, { "combat_machete", WeaponClass.HeavyBlade },
            { Abilities.WaylayKnifeId, WeaponClass.Blade },
            { Abilities.RamId, WeaponClass.Blunt },
            { "tazer", WeaponClass.Shock }, { "stun_baton", WeaponClass.Shock }, { "stun_gun", WeaponClass.Shock },
        };




        private static readonly HashSet<string> Pistols = new HashSet<string>
        {
            "printed_gun", "handmade_pistol", "heavy_handmade_pistol", "glock_receiver", "revolver", "smg", "shotgun",
            "double_barrel_shotgun", "decker_smg", "stinger_smg"
        };

        private static readonly Dictionary<string, ItemKind> Consumables = WithThrowables(new Dictionary<string, ItemKind>
        {
            { "bandage_item", ItemKind.BasicBandage }, { "hemostatic_bandage_item", ItemKind.HemoBandage },
            { "topical_bandage_item", ItemKind.OintmentBandage }, { "smelling_salt", ItemKind.SmellingSalts },


            { "blood_bag", ItemKind.BloodBag }, { "caffeine_pill", ItemKind.Caffeine }, { "rubbing_alcohol", ItemKind.RubbingAlcohol },
            { "salve", ItemKind.Salve }, { "surgery_tool", ItemKind.SurgeryKit },

            { "phagimycin_pill", ItemKind.Phagimycin }, { "unlicensed_phagimycin_pill", ItemKind.Phagimycin },


            { "zerochew", ItemKind.ZeroChew },

            { "pure_white_injector", ItemKind.Naloxone }, { "blue_blood_bag", ItemKind.BlueBlood }, { "large_purple_injector", ItemKind.Immunivax },



            { "tilapia_skin_graft", ItemKind.SkinGraft }, { "graft_tilapia_roe", ItemKind.MedicalRoe },
            { "common_medical", ItemKind.CommonMedical }, { "restricted_medical", ItemKind.RestrictedMedical },
        });


        private static Dictionary<string, ItemKind> WithThrowables(Dictionary<string, ItemKind> d)
        {
            foreach (ThrowableDef t in Throwables.WithItemId()) d[t.ItemId] = t.Kind;
            return d;
        }


        private static bool FertilizedRoe(GameItem item) { return item != null && item.identifier == "graft_tilapia_roe" && item.IsTag("FISH_FERTILIZED_TAG"); }





        private static readonly Dictionary<string, int> Ammo = new Dictionary<string, int>
        {
            { "small_pistol_ammo", AmmoKeys.Key(22, AmmoKind.Standard) }, { "heavy_pistol_ammo", AmmoKeys.Key(10, AmmoKind.Standard) },
            { "small_pistol_ammo_p", AmmoKeys.Key(22, AmmoKind.Piercing) }, { "heavy_pistol_ammo_p", AmmoKeys.Key(10, AmmoKind.Piercing) },
            { "small_pistol_ammo_nl", AmmoKeys.Key(22, AmmoKind.NonLethal) }, { "heavy_pistol_ammo_nl", AmmoKeys.Key(10, AmmoKind.NonLethal) },

            { SellerStock.Ammo12, AmmoKeys.Key(12, AmmoKind.Standard) }, { "shotgun_ammo_p", AmmoKeys.Key(12, AmmoKind.Piercing) },
            { "shotgun_ammo_nl", AmmoKeys.Key(12, AmmoKind.NonLethal) },

            { ModItems.Ammo45, AmmoKeys.Key(45, AmmoKind.Standard) }, { ModItems.Ammo45P, AmmoKeys.Key(45, AmmoKind.Piercing) },
            { ModItems.Ammo45Nl, AmmoKeys.Key(45, AmmoKind.NonLethal) }, { ModItems.Ammo12, AmmoKeys.Key(12, AmmoKind.Standard) },

            { OwnGuns.Ammo762, AmmoKeys.Key(762, AmmoKind.Standard) }, { OwnGuns.Ammo762P, AmmoKeys.Key(762, AmmoKind.Piercing) },
            { OwnGuns.Ammo762Nl, AmmoKeys.Key(762, AmmoKind.NonLethal) },
        };
    }
}
