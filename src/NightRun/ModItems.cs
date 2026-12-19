using System;
using NightRun.Rules;

namespace NightRun
{










    internal static partial class ModItems
    {

        public const string Ammo45 = SellerStock.Ammo45;

        public const string Ammo12 = SellerStock.LegacyAmmo12;



        public static readonly System.Collections.Generic.List<string> Registered = new System.Collections.Generic.List<string>();


        private static void Add(ModItemDirectory dir, string id, Func<GameItem> make)
        {
            dir.Add(id, () =>
            {
                GameItem item = make();
                ProbeLog.Try("占格", () => ModShapes.Fix(item));
                return item;
            });
            if (!Registered.Contains(id)) Registered.Add(id);
        }

        public static void Register(ModItemDirectory dir)
        {
            if (dir == null) return;

            Add(dir, Ammo45, () => Ammo(Ammo45, "nightrun_ammo_45", Loc.T("nightrun.item.ammo45_name"), Loc.T("nightrun.item.ammo45_desc"), 40, 45));
            Add(dir, Ammo12, () => Ammo(Ammo12, "nightrun_ammo_12g", Loc.T("nightrun.item.ammo12_name"), Loc.T("nightrun.item.ammo12_desc"), 45, 12));

            Add(dir, OwnGuns.Ammo762, () => Ammo(OwnGuns.Ammo762, "nightrun_ammo_762", Loc.T("nightrun.item.ammo762_name"), Loc.T("nightrun.item.ammo762_desc"), 50, 762));
            Add(dir, OwnGuns.Ammo762P, () => Ammo(OwnGuns.Ammo762P, "nightrun_ammo_762_p", Loc.T("nightrun.item.ammo762p_name"), Loc.T("nightrun.item.ammo762p_desc"), 60, 762, 2, "ARMOR_PIERCING_AMMO"));
            Add(dir, OwnGuns.Ammo762Nl, () => Ammo(OwnGuns.Ammo762Nl, "nightrun_ammo_762_nl", Loc.T("nightrun.item.ammo762nl_name"), Loc.T("nightrun.item.ammo762nl_desc"), 40, 762, 0, "NON_LETHAL_AMMO"));

            foreach (OwnGunDef g in OwnGuns.All) { OwnGunDef gg = g; Add(dir, gg.Id, () => OwnGunItem(gg)); }
            RegisterMags(dir);
            RegisterArmor(dir);
            Add(dir, Grenade25, Grenade25Item);
            Add(dir, Casing, CasingItem);
            RegisterReload(dir);

            Add(dir, DivvyPistol, DivvyPistolItem);
            Add(dir, RatGuard, RatGuardItem);
            Add(dir, WaylayKnife, WaylayKnifeItem);
            Add(dir, CartelPillbox, CartelPillboxItem);
            Add(dir, Headscarf, HeadscarfItem);
            Add(dir, HydraulicRam, HydraulicRamItem);
            Add(dir, RiotShield, RiotShieldItem);
            Add(dir, GearCase.Id, GearCase.Make);
            Add(dir, Guarantee.Id, Guarantee.Make);
            Add(dir, MenluItem.Id, MenluItem.Make);
            Add(dir, Folder.Id, Folder.Make);
            RegisterGatePass(dir);
            RegisterMelee(dir);
            RegisterUpper(dir);
#if !NR_RELEASE
            foreach (DevLongGun g in DevLongGuns) { DevLongGun gg = g; Add(dir, gg.Id, () => DevLongGunItem(gg)); }
#endif

            OverflowCrate.Hook();
            ProbeLog.Line("[物品] 注册了 " + Ammo45 + "、" + Ammo12 + "、" + Grenade25 + "、" + DivvyPistol + "、" + RatGuard + "、" + WaylayKnife + "、" + CartelPillbox);
        }


        public const string Grenade25 = Abilities.Grenade25Id;







        private static GameItem Grenade25Item()
        {
            return Ammo(Grenade25, "nightrun_grenade_25", Loc.T("nightrun.item.grenade25_name"), Loc.T("nightrun.item.grenade25_desc"), 70, 25, 2);
        }


        public const string Casing = Abilities.CasingId;






        private static GameItem CasingItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Casing);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_casing");
            item.name = Loc.T("nightrun.item.casing_name");
            item.flavorText = Loc.T("nightrun.item.casing_desc");
            item.SetValue(5);
            var cfg = new RulesConfig();
            ProbeLog.Try("弹壳：写枚数", () => GameBridge.RollCasingRounds(item, cfg.CasingBoxMin, cfg.CasingBoxMax));
            return item;
        }


        public const string CartelPillbox = Abilities.CartelPillboxId;






        private static GameItem CartelPillboxItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(CartelPillbox);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_cartel_pillbox");
            item.name = Loc.T("nightrun.item.pillbox_name");
            item.shortDescription = Loc.T("nightrun.item.pillbox_desc");
            item.flavorText = Loc.T("nightrun.item.pillbox_flavor");
            item.unitValue = 160;



            item.SetGameItemType("MEDICAL");
            return item;
        }


        public const string WaylayKnife = Abilities.WaylayKnifeId;







        private static GameItem WaylayKnifeItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(WaylayKnife);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_waylay_knife");
            item.name = Loc.T("nightrun.item.waylay_name");
            item.flavorText = Loc.T("nightrun.item.waylay_flavor");
            item.unitValue = 150;
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("MELEE_WEAPON");
            HusbandryHelper.InitBladeItem(item);
            return item;
        }

#if !NR_RELEASE





        private sealed class DevLongGun
        {
            public string Id, Sprite, Name, Class; public int Fire, Style, Reliab, Recoil, Ergo, Acc, Value;
        }

        private static readonly DevLongGun[] DevLongGuns =
        {
            new DevLongGun { Id = "nightrun.dev_rifle", Sprite = "nightrun_dev_rifle", Name = "临时步枪（视频用）", Class = "rifle", Fire = 84, Style = 40, Reliab = 60, Recoil = 55, Ergo = 45, Acc = 60, Value = 400 },
            new DevLongGun { Id = "nightrun.dev_sniper", Sprite = "nightrun_dev_sniper", Name = "临时狙击枪（视频用）", Class = "sniper", Fire = 70, Style = 40, Reliab = 60, Recoil = 40, Ergo = 35, Acc = 85, Value = 500 },
            new DevLongGun { Id = "nightrun.dev_mg", Sprite = "nightrun_dev_mg", Name = "临时机枪（视频用）", Class = "mg", Fire = 70, Style = 40, Reliab = 55, Recoil = 50, Ergo = 30, Acc = 40, Value = 600 },
        };


        internal static string DevLongGunIds { get { var l = new System.Collections.Generic.List<string>(); foreach (DevLongGun g in DevLongGuns) l.Add(g.Id); return string.Join(" ", l.ToArray()); } }

        private static GameItem DevLongGunItem(DevLongGun g)
        {
            var w = GunModHelper.CreateGunModWindow(true, true, 5);
            GameItem item = ItemDirectory.CreateEmptyItem(g.Id);
            item.SetContentWindow(w.Item1);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, g.Sprite);
            item.name = g.Name;
            item.shortDescription = "视频用的临时枪，只在开发版出现。";
            item.EnableManufacturer("spacer");
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("FIREARM");
            AudioHelper.InitGun(item);
            GunHelper.InitGun(item, g.Fire, g.Style, g.Reliab, g.Recoil, g.Ergo, g.Acc, 10, 80, true);
            GunModHelper.EnableStockSlot(w.Item2);
            GunModHelper.EnableRailSlot(w.Item3);
            GunModHelper.EnableBarrelSlot(w.Item6);
            GunModHelper.EnableMagazineSlot(w.Item4, "pistol_reload");
            GunModHelper.EnableUnderbarrelSlot(w.Item5);
            GunModHelper.EnableSpecialSlot(w.Item7);
            GunModHelper.EnableSpecialSlot(w.Rest.Item1);
            GunModHelper.EnableSpecialSlot(w.Rest.Item2);
            item.SetValue(g.Value);
            item.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString(g.Class));
            GunHelper.SetEquipmentCondition(item, ItemFeatureList.EquipmentCondition.Good);
            return item;
        }
#endif


        public const string DivvyPistol = Abilities.DivvyPistolId;

        public const string RatGuard = Abilities.RatGuardId;


        public static string NameOf(string id)
        {
            switch (id)
            {
                case DivvyPistol: return Loc.T("nightrun.item.divvy_name");
                case RatGuard: return Loc.T("nightrun.item.ratguard_name");
                case WaylayKnife: return Loc.T("nightrun.item.waylay_name");
                case HydraulicRam: return Loc.T("nightrun.item.hydraulic_ram_name");
                case CartelPillbox: return Loc.T("nightrun.item.pillbox_name");
                case Casing: return Loc.T("nightrun.item.casing_name");
                case Headscarf: return Loc.T("nightrun.rep.headscarf_name");
                case GearCase.Id: return Loc.T("nightrun.gearcase.name");
                case Guarantee.Id: return Loc.T("nightrun.guarantee.name");
                case MenluItem.Id: return Loc.T("nightrun.menlu.name");
                case Folder.Id: return Loc.T("nightrun.folder.name");
                case Ammo45: return Loc.T("nightrun.item.ammo45_name");
                case Ammo12: return Loc.T("nightrun.item.ammo12_name");
                case OwnGuns.Ammo762: return Loc.T("nightrun.item.ammo762_name");
                case OwnGuns.Ammo762P: return Loc.T("nightrun.item.ammo762p_name");
                case OwnGuns.Ammo762Nl: return Loc.T("nightrun.item.ammo762nl_name");
            }
            OwnGunDef own = OwnGuns.Find(id);
            if (own != null) return Loc.T(own.LocKey + "_name");
            OwnMagDef mag = OwnMags.Find(id);
            if (mag != null) return Loc.T(mag.LocKey + "_name");
            return null;
        }






        private static GameItem DivvyPistolItem()
        {
            var w = GunModHelper.CreateGunModWindow(true, true, 5);
            GameItem item = ItemDirectory.CreateEmptyItem(DivvyPistol);
            item.SetContentWindow(w.Item1);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_divvy_pistol");
            item.name = Loc.T("nightrun.item.divvy_name");
            item.shortDescription = Loc.T("nightrun.item.divvy_desc");
            item.flavorText = Loc.T("nightrun.item.divvy_flavor");
            item.EnableManufacturer("spacer");
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("FIREARM");
            item.SetGameItemType("LOWTECH");
            AudioHelper.InitGun(item);
            GunHelper.InitGun(item, 40, 25, 45, 45, 50, 50, 10, 80, true);
            GunModHelper.EnableStockSlot(w.Item2);
            GunModHelper.EnableRailSlot(w.Item3);
            GunModHelper.EnableBarrelSlot(w.Item6);
            GunModHelper.EnableMagazineSlot(w.Item4, "pistol_reload");
            GunModHelper.EnableUnderbarrelSlot(w.Item5);
            GunModHelper.EnableSpecialSlot(w.Item7);
            GunModHelper.EnableSpecialSlot(w.Rest.Item1);
            GunModHelper.EnableSpecialSlot(w.Rest.Item2);
            item.SetValue(220);
            ContrabandHelper.InitContrabandItem(item, 2);
            GunHelper.SetEquipmentCondition(item, ItemFeatureList.EquipmentCondition.Good);
            return item;
        }







        public const string Headscarf = Repute.HeadscarfId;





        private static GameItem HeadscarfItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Headscarf);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_headscarf");
            item.name = Loc.T("nightrun.rep.headscarf_name");
            item.shortDescription = Loc.T("nightrun.rep.headscarf_desc");
            ArmorHelper.InitArmorItem(item, new RulesConfig().HeadscarfDur, 4, 0, 0, 0, 0, 0);
            AudioHelper.InitArmour(item);
            item.unitValue = ArmorDefs.HeadscarfValue;
            ProbeLog.Try("头巾：套修理回调", () => LiningRepair.Attach(item));
            return item;
        }

        private static GameItem RatGuardItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(RatGuard);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_ratkeeper_guard");
            item.name = Loc.T("nightrun.item.ratguard_name");
            item.shortDescription = Loc.T("nightrun.item.ratguard_desc");
            item.flavorText = Loc.T("nightrun.item.ratguard_flavor");
            item.EnableManufacturer("spacer");
            ArmorHelper.InitArmorItem(item, new RulesConfig().RatGuardDur, 4, 0, 0, 0, 0, 0);
            AudioHelper.InitArmour(item);
            item.unitValue = ArmorDefs.RatGuardValue;
            ProbeLog.Try("养鼠人护具：套修理回调", () => LiningRepair.Attach(item));
            return item;
        }






        public static void RegisterLoot()
        {
            var cfg = new RulesConfig();
            foreach (var kv in SiteLoot.Tables)
            {
                var flat = kv.Value.Flat(cfg);
                var arr = new ValueTuple<string, float>[flat.Count];
                for (int i = 0; i < flat.Count; i++) arr[i] = (flat[i].Key, flat[i].Value);
                ModHelper.RegisterLootTable(NightRunMod.Id, kv.Key, arr);
                ProbeLog.Line("[物品] 登记掉落表 " + kv.Key + "（" + arr.Length + " 件）");
            }
        }

        private static GameItem Ammo(string id, string sprite, string name, string flavor, int value, int caliber, int contraband = 1, string ammoType = "NORMAL_AMMO")
        {
            GameItem item = ItemDirectory.CreateEmptyItem(id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, sprite);
            item.name = name;
            item.flavorText = flavor;
            item.SetValue(value);
            if (contraband > 0) ContrabandHelper.InitContrabandItem(item, contraband);
            item.SetGameItemType("AMMUNITION");
            item.ModifyTag("GUN_CALIBER_TAG", t => t.Enable().SetInt(caliber));
            item.ModifyTag("AMMO_TYPE_TAG", t => t.Enable().SetString(ammoType));
            return item;
        }









        private static GameItem OwnGunItem(OwnGunDef g)
        {
            var w = GunModHelper.CreateGunModWindow(true, true, 5);
            GameItem item = ItemDirectory.CreateEmptyItem(g.Id);
            item.SetContentWindow(w.Item1);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, g.Sprite);
            item.name = Loc.T(g.LocKey + "_name");
            item.shortDescription = Loc.T(g.LocKey + "_desc");
            item.EnableManufacturer("meridian");
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("FIREARM");
            item.SetGameItemType("HIGHEND");
            AudioHelper.InitGun(item);
            int[] s = g.Base;
            GunHelper.InitGun(item, s[GunMods.Fp], s[GunMods.Style], s[GunMods.Rel], s[GunMods.Rec], s[GunMods.Ergo], s[GunMods.Acc], g.Caliber, g.Repairability, true);
            GunModHelper.EnableStockSlot(w.Item2);
            GunModHelper.EnableRailSlot(w.Item3);
            GunModHelper.EnableBarrelSlot(w.Item6);
            GunModHelper.EnableUnderbarrelSlot(w.Item5);
            GunModHelper.EnableSpecialSlot(w.Item7);
            GunModHelper.EnableSpecialSlot(w.Rest.Item1);
            GunModHelper.EnableSpecialSlot(w.Rest.Item2);


            GunModHelper.EnableMagazineSlot(w.Item4, "pistol_reload");
            var vanillaMay = w.Item4.mayInventoryAddItemFunc;
            string[] mags = g.Mags;
            w.Item4.mayInventoryAddItemFunc = (it, inv) => it != null && Array.IndexOf(mags, it.identifier) >= 0 && vanillaMay(it, inv);
            item.SetValue(g.Value);
            ContrabandHelper.InitContrabandItem(item, g.Contraband);
            item.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString(g.ClassMark));
            GunHelper.SetEquipmentCondition(item, ItemFeatureList.EquipmentCondition.Good);
            return item;
        }
    }
}
