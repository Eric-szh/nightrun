using System;
using System.Collections.Generic;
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


            OwnRounds(dir, Ammo45);
            OwnRounds(dir, Ammo12);
            OwnRounds(dir, OwnGuns.Ammo762);
            OwnRounds(dir, OwnGuns.Ammo762P);
            OwnRounds(dir, OwnGuns.Ammo762Nl);

            foreach (OwnGunDef g in OwnGuns.All) { OwnGunDef gg = g; Add(dir, gg.Id, () => OwnGunItem(gg)); }
            RegisterMags(dir);
            RegisterArmor(dir);
            OwnRounds(dir, Grenade25);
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
            Add(dir, Handbook.Id, Handbook.Make);
            Add(dir, RatPackItem.Id, RatPackItem.Make); RatPackItem.Hook();
            RegisterChristmas(dir);
            RegisterGatePass(dir);
            RegisterTurret(dir);
            RegisterMelee(dir);
            RegisterUpper(dir);
#if !NR_RELEASE
            foreach (DevLongGun g in DevLongGuns) { DevLongGun gg = g; Add(dir, gg.Id, () => DevLongGunItem(gg)); }
#endif

            OverflowCrate.Hook();
            ProbeLog.Line("[物品] 注册了 " + Ammo45 + "、" + Ammo12 + "、" + Grenade25 + "、" + DivvyPistol + "、" + RatGuard + "、" + WaylayKnife + "、" + CartelPillbox);
        }


        public const string Grenade25 = Abilities.Grenade25Id;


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
            item.unitValue = Weapons.MeleePrice(WaylayKnife);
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
                case Handbook.Id: return Loc.T("nightrun.handbook.name");
                case Popper.ItemId: return Loc.T("nightrun.item.party_cannon_name");
                case GiftFx.ItemId: return Loc.T("nightrun.item.empty_gift_name");
                case SantaHatState.ItemId: return Loc.T("nightrun.item.santa_hat_name");
                case CandyCane.ItemId: return Loc.T("nightrun.item.candy_cane_name");
                case CandyCane.BrokenId: return Loc.T("nightrun.item.broken_candy_cane_name");
            }
            if (TurretItem.TextOf(id) != null) return Loc.T(TurretItem.TextOf(id) + "_name");
            AmmoDef ammo = AmmoDefs.Of(id);
            if (ammo != null && ammo.Make != null) return Loc.T(ammo.Make.Text + "_name");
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


        internal static readonly List<string> LootTables = new List<string>();






        public static void RegisterLoot()
        {
            var cfg = new RulesConfig();
            LootTables.Clear();
            foreach (SiteDef s in Sites.Own)
            {
                if (s.Loot.Table == null) continue;
                var flat = s.Loot.Table.Flat(cfg);
                var arr = new ValueTuple<string, float>[flat.Count];
                for (int i = 0; i < flat.Count; i++) arr[i] = (flat[i].Key, flat[i].Value);
                ModHelper.RegisterLootTable(NightRunMod.Id, s.Id, arr);
                LootTables.Add(s.Id);
                ProbeLog.Line("[物品] 登记掉落表 " + s.Id + "（" + arr.Length + " 件）");
            }
        }

        private static void OwnRounds(ModItemDirectory dir, string id)
        {
            AmmoDef d = AmmoDefs.Of(id);
            Add(dir, id, () => Ammo(d));
        }




        private static GameItem Ammo(AmmoDef d)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(d.Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, d.Make.Sprite);
            item.name = Loc.T(d.Make.Text + "_name");
            item.flavorText = Loc.T(d.Make.Text + "_desc");
            item.SetValue(d.Value);
            if (d.Make.Contraband > 0) ContrabandHelper.InitContrabandItem(item, d.Make.Contraband);
            string kind = d.Kind == AmmoKind.Piercing ? "ARMOR_PIERCING_AMMO" : d.Kind == AmmoKind.NonLethal ? "NON_LETHAL_AMMO" : d.Kind == AmmoKind.Airburst ? "AIRBURST_AMMO" : "NORMAL_AMMO";
            item.SetGameItemType("AMMUNITION");
            item.ModifyTag("GUN_CALIBER_TAG", t => t.Enable().SetInt(d.Caliber));
            item.ModifyTag("AMMO_TYPE_TAG", t => t.Enable().SetString(kind));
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
