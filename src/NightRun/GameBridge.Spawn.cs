using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {

        public static GameItem DevSpawnLoose(string id) { return ModHelper.SpawnItem(id); }





        public static GameItem DevSpawnFound(string id, int purity = 0)
        {
            GameItem item = SpawnById(id, 0, purity);
            if (item == null) { ProbeLog.Line("[开发] " + id + " 生成失败"); return null; }
            int full = Math.Max(1, item.unitCount);
            if (PutOnGround(item, "nightrun.loot") < full) { ProbeLog.Line("[开发] " + id + " 地面放不下"); return null; }
            DevGroundPin(item);
            ProbeLog.Line("[开发] 照搜箱子的路放到地面：" + id + "（" + item.name + "）×" + full);
            return item;
        }







        public static GameItem DevAddGun(Carried c, Rules.Loadout state, string id, RulesConfig cfg, out string why)
        {
            why = "";
            if (c == null) { why = "还没出门"; return null; }
            GameItem gun = ModHelper.SpawnItem(id);
            if (gun == null) { why = id + " 生成失败（SpawnItem 返回 null）"; return null; }
            if (!DevToGround(gun)) { why = "地面放不下 " + id; gun.Destroy(); return null; }
            WeaponSpec w = GunSpec(gun, cfg);
            if (w == null) { why = id + " 读不出枪的属性（口径 " + Tag(gun, "GUN_CALIBER_TAG") + "）"; return null; }
            HeldItem held = HeldItem.Of(w);
            held.Rounds = AmmoKeys.Initial(state != null ? state.Ammo : null, w.Caliber);
            c.Options.Add(new HandOption
            {
                Item = gun, Name = gun.name, Held = held, CareAtStart = w.Care,
                Detail = GunDetail(w)
            });
            if (_gunUse != null && _gunActive != null) HookGun(gun, _gunUse, _gunActive);
            ProbeLog.Line("[开发] 地面上放了 " + id + "（" + gun.name + "）：口径 " + w.Caliber + " 命中 " + w.HitPct + " 一次 " + w.ShotsPerAction + " 发 弹匣 " + w.Magazine
                + (w.Smg ? (w.TwoHanded ? " 冲锋枪" : " 单手冲锋枪") : "") + (w.Shotgun ? " 霰弹枪" : "") + "；能拿的 #" + (c.Options.Count - 1));
            return gun;
        }






        public static GameItem DevAddRedDotGun(Carried c, Rules.Loadout state, RulesConfig cfg, out string why)
        {
            why = "";
            if (c == null) { why = "还没出门"; return null; }
            string[] ids = { "handmade_pistol", "heavy_handmade_pistol", "glock_receiver", "revolver", "printed_gun", "smg" };
            var tried = new List<string>();
            foreach (string id in ids)
            {
                GameItem gun = ModHelper.SpawnItem(id);
                if (gun == null) { tried.Add(id + " 生成失败"); continue; }
                string err = null;
                try { PreBuiltItemHelper.FitGunMod(gun, "rds"); GunHelper.UpdateCurrentGunStats(gun); }
                catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
                if (!HasWatchSight(gun))
                {
                    tried.Add(id + " 装不上" + (err != null ? "（" + err + "）" : ""));
                    gun.Destroy();
                    continue;
                }
                if (!DevToGround(gun)) { why = "地面放不下 " + id; gun.Destroy(); return null; }
                WeaponSpec w = GunSpec(gun, cfg);
                if (w == null) { why = id + " 读不出枪的属性"; return null; }
                HeldItem held = HeldItem.Of(w);
                held.Rounds = AmmoKeys.Initial(state != null ? state.Ammo : null, w.Caliber);
                c.Options.Add(new HandOption { Item = gun, Name = gun.name, Held = held, CareAtStart = w.Care, Detail = GunDetail(w) });
                if (_gunUse != null && _gunActive != null) HookGun(gun, _gunUse, _gunActive);
                ProbeLog.Line("[开发] 地面上放了装着红点瞄准镜的 " + id + "（" + gun.name + "）：RedDot=" + w.RedDot + "，口径 " + w.Caliber + "；能拿的 #" + (c.Options.Count - 1)
                    + (tried.Count > 0 ? "；之前试过：" + string.Join("、", tried.ToArray()) : ""));
                return gun;
            }
            why = "红点瞄准镜装不上任何一把枪：" + string.Join("、", tried.ToArray());
            return null;
        }





        public static GameItem DevAddMelee(Carried c, string id, RulesConfig cfg, out string why)
        {
            why = "";
            WeaponClass cls;
            if (c == null) { why = "还没出门"; return null; }
            if (!Melee.TryGetValue(id, out cls)) { why = id + " 不是近战武器表里的"; return null; }
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null) { why = id + " 生成失败"; return null; }
            if (!DevToGround(item)) { why = "地面放不下 " + id; item.Destroy(); return null; }
            WeaponSpec w = Weapons.Melee(id, cls, cfg);
            c.Options.Add(new HandOption { Item = item, Name = item.name, Held = HeldItem.Of(w), Detail = MeleeDetail(cls, w.Damage) });
            ProbeLog.Line("[开发] 地面上放了 " + id + "（" + item.name + "）：伤害 " + w.Damage + "，还击 " + w.Counter + "；能拿的 #" + (c.Options.Count - 1));
            return item;
        }






        private static int ExternalMods(GameItem gun)
        {
            int n = 0;
            foreach (GameItem child in gun.FindAllChildItems())
            {
                if (child == null || !child.IsTag("WEAPON_MOD_TAG")) continue;
                if (child.IsTag("MOD_SUPPRESSOR_TAG") || child.IsTag("MOD_STOCK_TAG") || child.IsTag("MOD_RAIL_TAG") || child.IsTag("MOD_BARREL_TAG")
                    || child.IsTag("MOD_MAGAZINE_TAG") || child.IsTag("MOD_UNDER_RAIL_TAG")) n++;
            }
            return n;
        }

        internal static int Tag(GameItem item, string tag)
        {
            TagState t = item.IsTag(tag) ? item.GetTagReadonly(tag) : null;
            return t != null ? t.GetInt() : 0;
        }

        private static List<GameItem> Stack<TKey>(Dictionary<TKey, List<GameItem>> map, TKey key)
        {
            List<GameItem> list;
            if (!map.TryGetValue(key, out list)) map[key] = list = new List<GameItem>();
            return list;
        }





        public static void SpawnTestKit() { SpawnTestKit(false); }





        public static void SpawnTestKit(bool lean)
        {

            string suite = DevInspect.KitSuiteNow;
            if (suite != null && !DevKitSuites.Has(suite))
            {
                ProbeLog.Line("[测试装备] 组 " + suite + " 不在旧名单里：不发整套测试装备，地面空着");
                return;
            }
            _spill = lean;
            try { SpawnKitItems(lean); }
            finally { _spill = false; }
        }


        private static bool _spill;





        internal static readonly KeyValuePair<string, int>[] ManualKit =
        {
            new KeyValuePair<string, int>("handmade_pistol", 1), new KeyValuePair<string, int>("small_pistol_ammo", 3),
            new KeyValuePair<string, int>("kitchen_knife", 1), new KeyValuePair<string, int>("bandage_item", 2),
            new KeyValuePair<string, int>("li_eat_snackbar", 2), new KeyValuePair<string, int>(Provisions.PremiumId, 1),
        };

        private static void SpawnKitItems(bool lean)
        {

            if (!DevAutoTest.Active && !DevInspect.Pending)
            {
                foreach (KeyValuePair<string, int> kv in ManualKit) Give(kv.Key, kv.Value);
                return;
            }
            Give("pipe_weapon", 1);
            Give("handmade_pistol", 1);

            bool earlySuppressed = DevAutoTest.Active && DevAutoTest.Suite == "passive";
            if (earlySuppressed) DevGiveSuppressedPistol();
            Give("small_pistol_ammo", 3);
            Give("bandage_item", 3);
            Give("hemostatic_bandage_item", 1);
            Give("smelling_salt", 1);

            if (!lean)
            {
                Give("kitchen_knife", 1);
                Give("flashlight", 1);
            }

            for (int i = 0; i < (lean ? 2 : 6); i++) Give("li_eat_snackbar", 1);

            Give("wire", 1);
            Give("crowbar", 1);


            if (!earlySuppressed && !(DevAutoTest.Active && DevAutoTest.Suite == "promo-win")) DevGiveSuppressedPistol();



            Give("surgery_tool", 1);
            Give("blood_bag", 1);
            Give("caffeine_pill", 1);
            Give("rubbing_alcohol", 1);
            Give("salve", 1);
            Give("flashbang_grenade", 1);
            Give("smoke_grenade", 1);


            Give("small_pistol_ammo_p", 1);
            Give("small_pistol_ammo_nl", 1);
        }


        public static void DevGive(string id)
        {
            if (!DevInspect.Running) { Give(id, 1); return; }
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null) { ProbeLog.Line("[开发] " + id + " 生成失败（SpawnItem 返回 null）"); return; }
            if (!DevToGround(item)) item.Destroy();
        }







        public static string DevGiveLongGuns()
        {
            List<GameItem> now = ItemPlaces.List(PlaceRules.DevList);
            bool smg = false, shotgun = false;
            if (now != null)
                foreach (GameItem it in now)
                {
                    if (it == null) continue;
                    var all = SelfAndKids(it, "开发发长枪");
                    foreach (GameItem g in all)
                    {
                        if (g == null) continue;
                        if (g.identifier == "smg") smg = true;
                        if (g.identifier == "shotgun") shotgun = true;
                    }
                }
            var said = new List<string>();
            if (!smg) { Give("smg", 1); said.Add("冲锋枪"); }
            if (!shotgun) { Give("shotgun", 1); said.Add("霰弹枪"); }

            if (!smg) { Give("heavy_pistol_ammo", 2); said.Add("10mm 普通弹×2"); }
            if (!shotgun) { Give(SellerStock.Ammo12, 2); said.Add("12 号弹×2"); }
            string s = said.Count == 0 ? "已带着冲锋枪和霰弹枪，不再放" : "放到地面：" + string.Join("、", said.ToArray()) + "；测试装备随后少放几样，放不下的放进背包、口袋";
            ProbeLog.Line("[测试装备] " + s);
            return s;
        }




        private static readonly HashSet<string> KitIds = new HashSet<string>
        {
            "pipe_weapon", "handmade_pistol", "small_pistol_ammo", "bandage_item", "hemostatic_bandage_item", "smelling_salt",
            "kitchen_knife", "flashlight", "li_eat_snackbar", "wire", "crowbar", "surgery_tool", "blood_bag", "caffeine_pill",
            "rubbing_alcohol", "salve", "flashbang_grenade", "smoke_grenade", "small_pistol_ammo_p", "small_pistol_ammo_nl",
            "xray_scanner", "wire_cutter", GunPartId,
        };





        public static bool DevMakeRoom(out string what) { return DevMakeRoom(out what, false); }





        public static bool DevMakeRoom(out string what, bool kitToo) { return DevMakeRoom(out what, kitToo, null); }

        private static readonly Spot[] Worn = { Spot.LeftHand, Spot.RightHand, Spot.Armor1, Spot.Armor2, Spot.Vest };


        public static bool DevMakeRoom(out string what, bool kitToo, GameItem keep)
        {
            what = null;
            List<GameItem> items = ItemPlaces.List(PlaceRules.DevList);
            if (items == null) return false;
            for (int pass = 0; pass < (kitToo ? 2 : 1); pass++)
            foreach (GameItem item in items)
            {
                if (item == null || item == keep || Pistols.Contains(item.identifier) || Melee.ContainsKey(item.identifier)) continue;
                if (pass == 0 && KitIds.Contains(item.identifier)) continue;
                if (pass == 1 && (IsOurReserve(item.identifier, out _) || Array.IndexOf(Worn, ItemPlaces.Find(item)) >= 0)) continue;
                if (item.IsTag("CONTAINER_TAG")) continue;
                what = item.identifier + "（" + item.name + "）";
                item.Destroy();
                ProbeLog.Line("[测试装备] 地面满了，销毁搜来的 " + what + " 腾地方");
                return true;
            }
            return false;
        }







        public static void DevGiveSuppressedPistol()
        {
            GameItem gun = ModHelper.SpawnItem("handmade_pistol");
            if (gun == null)
            {
                ProbeLog.Line("[测试装备] 消音巢火：handmade_pistol 生成失败（SpawnItem 返回 null）");
                return;
            }
            PreBuiltItemHelper.FitGunMod(gun, "silencer");
            GunHelper.UpdateCurrentGunStats(gun);
            ModHelper.MoveItemToAfterhours(gun);
            List<GameItem> landed = ItemPlaces.List(PlaceRules.DevList);
            if (landed != null && !landed.Contains(gun))
            {
                string aside = SpillAside(gun);
                ProbeLog.Line("[测试装备] 消音巢火：地面放不下" + (aside != "" ? aside : "，没放进去"));
            }
            ProbeLog.Line("[测试装备] 消音巢火（" + gun.name + "）GUN_SUPPRESSED_TAG=" + Tag(gun, "GUN_SUPPRESSED_TAG")
                + "，外部配件 " + ExternalMods(gun) + " 件，大小 " + Tag(gun, "GUN_SIZE_TAG")
                + (Tag(gun, "GUN_SUPPRESSED_TAG") > 0 ? "" : "　→ 消音器没装上"));
            Give("small_pistol_ammo", 2);
        }

        private static void Give(string id, int count)
        {
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null)
            {
                ProbeLog.Line("[测试装备] " + id + " 生成失败（SpawnItem 返回 null）");
                return;
            }

            if (count > 1) item.SetUnitCount(count);
            ModHelper.MoveItemToAfterhours(item);
            List<GameItem> now = ItemPlaces.List(PlaceRules.DevList);
            bool landed = now == null || now.Contains(item);
            string where = "";
            if (!landed && _spill)
            {
                string aside = SpillAside(item);
                if (aside != "") where = "，地面放不下" + aside;
                landed = where != "";
            }
            ProbeLog.Line("[测试装备] " + id + "（" + item.name + "）×" + count + (landed ? where : "，地面放不下，没放进去"));
        }


        private static string SpillAside(GameItem item)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return "";
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null) { ProbeLog.Try("测试装备：放进背包", () => GraphUtils.TryAcceptAll(pack, item, -1)); if (item.parentInventory != null) return "，放进了背包"; }
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (pocket != null && pocket.childItem == null)
                {
                    pocket.TryAcceptAll(item);
                    if (pocket.childItem == item) return "，放进了口袋";
                }
            return "";
        }


        public static void DumpCarried(string when)
        {
            List<GameItem> items = ItemPlaces.List(PlaceRules.DevList);
            ProbeLog.Line("[清点] " + when + "：" + (items != null ? items.Count : -1) + " 件");
            if (items == null) return;
            foreach (GameItem item in items)
                if (item != null) ProbeLog.Line("[清点]   " + item.identifier + "（" + item.name + "）×" + item.unitCount + " 单价 " + item.unitValue);
        }



        public static readonly string[] LootTables = { "materialTable", "materialTable", "householdTable", "householdTable", "junkTable" };






        public static string EligibleBackpackFind()
        {
            try { return ScavHelper.GetEligibleBackpackFind(); }
            catch (Exception e) { ProbeLog.Line("[背包] 问原版有没有资格出背包失败：" + e.Message); return null; }
        }






        public static string MarkBackpackFound(GameItem item)
        {
            PlayerStore ps = PlayerStore.Instance;
            if (ps == null || item == null) return null;
            if (item.identifier == ScavHelper.BACKPACK_FIND_SATCHEL && !ps.dumpingGroundSatchelFound) { ps.dumpingGroundSatchelFound = true; return item.identifier; }
            if (item.identifier == ScavHelper.BACKPACK_FIND_KIDS && !ps.dumpingGroundKidsBackpackFound) { ps.dumpingGroundKidsBackpackFound = true; return item.identifier; }
            return null;
        }


        public static void UnmarkBackpackFound(string id)
        {
            PlayerStore ps = PlayerStore.Instance;
            if (ps == null) return;
            if (id == ScavHelper.BACKPACK_FIND_SATCHEL) ps.dumpingGroundSatchelFound = false;
            else if (id == ScavHelper.BACKPACK_FIND_KIDS) ps.dumpingGroundKidsBackpackFound = false;
        }









        public static int MarkStolen(List<GameItem> items, int bonus)
        {
            if (PlayerStore.Instance == null || !PlayerStore.Instance.isStolenItemIntroduced)
            {
                ProbeLog.Line("[热度] 这个存档里赃物还没向玩家介绍过，照原版的规矩不打标记");
                return 0;
            }
            int n = 0;
            foreach (GameItem item in items)
            {
                if (item == null) continue;
                StolenHelper.InitStolenItem(item);
                bool hot = StolenHelper.IsStolenItem(item);
                if (hot) n++;

                if (hot && bonus > 0) StolenHelper.SetHeat(item, Math.Min(100, StolenHelper.GetFoundChance(item) + bonus));
                ProbeLog.Line("[热度] " + item.identifier + "（" + item.name + "）单价 " + item.unitValue
                    + (hot ? " → 热度 " + StolenHelper.GetFoundChance(item) : " → 太便宜，打不上"));
            }
            return n;
        }














        public static GameItem SpawnById(string id, int condition = 0, int purity = 0, int nth = 0)
        {
            return Claim(CreateById(id, condition, purity, nth));
        }





        private static GameItem Claim(GameItem item)
        {
            if (item == null) return null;
            ProbeLog.Try("生成的物品记成玩家的", () =>
            {
                if (item.uniqueId == 0 && PlayerStore.Instance != null) item.uniqueId = PlayerStore.Instance.GetUniqueID();
                if (!GeneralHelper.IsItemOwned(item))
                {
                    ModHelper.SetItemOwnerShip(item, true);
                    ProbeLog.Line("[生成] " + item.identifier + " 出来时不属于玩家，补记上（uniqueId " + item.uniqueId + "）");
                }
            });
            return item;
        }

        private static GameItem CreateById(string id, int condition, int purity, int nth)
        {
            if (CasingMissing(id)) { ProbeLog.Line("[弹壳] 原版没有 " + id + "（游戏不是 1.0.1？），这一件不出"); return null; }
            if (!CanMake(id)) return NotMade(id);
            if (purity > 0 && SiteLoot.HasBoxPurity(id)) return ChemWithPurity(id, purity);
            if (id == SiteLoot.ImmunivaxId && condition >= 1 && condition <= 4) return ImmunivaxInjector(condition);
            switch (id)
            {
                case Challenge.BrokenAlarm: return FixBrokenArt(PreBuiltItemHelper.CreateBrokenAlarm(), "security_alarm");
                case Challenge.BrokenFurnace: return FixBrokenArt(PreBuiltItemHelper.CreateBrokenFurnace(), "furnace");
                case Challenge.BrokenMoistureFarm: return FixBrokenArt(PreBuiltItemHelper.CreateBrokenBrokenMoistureFarm(), "moisture_farm");
                case "packet_red_cigarette": return RandomCigarette();
                case SiteLoot.WaterBottle: return FullWaterBottle();
                case Abilities.HandId: return PreBuiltItemHelper.CreateHandRandom();
                case PredecessorRemains.WornLiningId: return WornLining();
                case SiteLoot.UsedCasingLoot: return LootUsedCasing();
                case LiveRat.Id: return RunSession.LootRat(SpawnPlain(id), nth);
                case UpperStorage.AmmoCarton: return MakeAmmoCarton();
                case UpperWine.Aged:
                case UpperWine.Cellar: return MakeAgedWine(id);
                default:
                    GameItem made = ModHelper.SpawnItem(Fallback101(id));
                    if (id == TurretLoot.Shelf && made != null) StockTurret(made);
                    return made;
            }
        }

#if !NR_RELEASE

        internal static GameItem DevLoot(string id, int nth = 0) { return Claim(CreateById(id, 0, 0, nth)); }
#endif


        private static void StockTurret(GameItem turret)
        {
            GameItem gun = CreateById(TurretLoot.Inside, 0, 0, 0);
            if (gun == null) return;
            GeneralHelper.SetItemOwned(gun, GeneralHelper.IsItemOwned(turret));
            if (TurretItem.Stock(turret, gun)) return;
            ProbeLog.Line("!! [炮塔] 连发枪没装进去");
            gun.Destroy();
        }





        internal static string Fallback101(string id)
        {
            if (id == null) return null;
            string back = AmmoDefs.Resolve(id, HasItem);
            if (back == id) return id;
            if (_fallbackLogged.Add(id)) ProbeLog.Line("[物品] 原版没有 " + id + "（游戏不是 1.0.1？），出货退回 " + back);
            return back;
        }


        internal static bool HasItem(string id)
        {
#if !NR_RELEASE
            if (DevMissing.Contains(id)) return false;
#endif
            try { return DirectoryMaster.Has<GameItem>(id); } catch (Exception) { return false; }
        }




        internal static bool CasingMissing(string id)
        {
            if (id == SiteLoot.UsedCasingLoot) id = AmmoDefs.Casing22;
            foreach (CasingDef d in AmmoDefs.Casings) if (d.Id == id) return d.Since101 && !HasItem(id);
            foreach (CasingBoxDef d in AmmoDefs.CasingBoxes) if (d.Id == id) return d.Since101 && !HasItem(id);
            return false;
        }

        private static readonly HashSet<string> _fallbackLogged = new HashSet<string>();





        private static GameItem LootUsedCasing()
        {
            string id = _casingDice.Next(2) == 0 ? Abilities.UsedCasing22 : Abilities.UsedCasing10;
            GameItem item = CasingMissing(id) ? null : ModHelper.SpawnItem(id);
            if (item == null) { ProbeLog.Line("[弹壳] 生成不了 " + id + "（游戏不是 1.0.1？），箱子里这一件不出"); return null; }
            RulesConfig cfg = RunSession.Config ?? new RulesConfig();
            int lo = cfg.CasingBoxMin, hi = cfg.CasingBoxMax;
            ProbeLog.Try("旧弹壳：写把数", () => SetReloadUses(item, lo >= hi ? lo : _casingDice.Next(lo, hi + 1)));
            return item;
        }

        private static readonly System.Random _wineDice = new System.Random();





        private static GameItem MakeAgedWine(string id)
        {
            int score, days;
            UpperWine.Roll(id, _wineDice.NextDouble(), _wineDice.NextDouble(), out score, out days);
            try
            {
                GameItem item = WineHelper.CreateFinishedWineForDebug(score, false);
                if (item == null) { ProbeLog.Line("!! [果酿] 原版没生成酒瓶，这一件不出"); return null; }
                for (int d = 0; d < days; d++) WineHelper.OnAgeWine(item);
                ProbeLog.Line("[果酿] " + id + "：酒分 " + score + "，陈化 " + days + " 天");
                return item;
            }
            catch (Exception e) { ProbeLog.Line("!! [果酿] 生成陈化的果酿出错，这一件不出：" + e); return null; }
        }


        private static GameItem WornLining()
        {
            GameItem item = ModHelper.SpawnItem(ArmorDefs.Lining);
            if (item != null) ProbeLog.Try("写遗骸衬垫的耐久", () => SetArmorNow(item, RunSession.Config.RemainsLiningDur));
            return item;
        }





        private static GameItem FullWaterBottle()
        {
            GameItem item = ModHelper.SpawnItem("bottled_water");
            if (item == null) return null;
            try { WaterHelper.FillWithBaseWater(item); }
            catch (Exception e) { ProbeLog.Line("!! [饮水] 瓶装水灌基础水失败，给的是空瓶：" + e.Message); }
            return item;
        }







        private static GameItem ImmunivaxInjector(int condition)
        {
            try
            {
                var real = (ItemFeatureList.InjectorConditionType)(condition - 1);
                GameItem item = PreBuiltItemHelper.CreateInjector(ItemFeatureList.InjectorConditionType.Genuine, real);
                if (item != null) { ProbeLog.Line("[免疫宁] 看着是真的，实际是 " + real + "　基础价 " + (int)item.GetBaseValue()); return item; }
                ProbeLog.Line("!! [免疫宁] 原版 CreateInjector 返回空，照 id 生成");
            }
            catch (Exception e) { ProbeLog.Line("!! [免疫宁] 生成带真假的出错，照 id 生成：" + e.GetType().Name + ": " + e.Message); }
            return ModHelper.SpawnItem(SiteLoot.ImmunivaxId);
        }





        public static int ImmunivaxActual(GameItem item)
        {
            int actual = 0;
            ProbeLog.Try("读免疫宁真假", () =>
            {
                ItemFeature f = item != null ? item.FindItemFeatureByID("CATEGORY_GENUINE_INJECTOR") : null;
                if (f == null || f.realCondition == null) return;
                string id = f.realCondition.identifier;
                actual = id == "genuineInjector" ? 0 : id == "counterfeitInjector" ? 1 : id == "expiredInjector" ? 2 : 3;
            });
            return actual;
        }





        private static GameItem ChemWithPurity(string id, int purity)
        {
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null) return null;
            try
            {
                ChemFinisherRecipe.SetCompositionByPurity(item, purity, purity + 1, id);
                ChemicalProductHelper.GradeProduct(item);
                ProbeLog.Line("[药] " + id + " 定纯度 " + purity + "，实际 " + ChemicalProductHelper.GetPurity(item).ToString("0.00"));
            }
            catch (Exception e) { ProbeLog.Line("!! [药] " + id + " 写纯度出错，照原版生成的给：" + e.GetType().Name + ": " + e.Message); }
            return item;
        }

        private static GameItem RandomCigarette()
        {
            GameItem item = PreBuiltItemHelper.RandomCigarette();

            if (item != null) ProbeLog.Line("[香烟] " + item.name + "　基础价 " + (int)item.GetBaseValue() + (item.IsGameItemType("LUXURY_ITEM") ? "　奢侈品" : ""));
            return item;
        }











        private static GameItem FixBrokenArt(GameItem item, string baseId)
        {
            if (item == null) return null;
            try
            {
                string[] art;
                if (!NormalMachineArt.TryGetValue(baseId, out art))
                {
                    GameItem tmp = DirectoryMaster.Item(baseId, false);
                    art = tmp != null && !string.IsNullOrEmpty(tmp.spriteAtlasPath) && !string.IsNullOrEmpty(tmp.spritePath)
                        ? new[] { tmp.spriteAtlasPath, tmp.spritePath } : null;
                    if (tmp != null) { try { tmp.Destroy(); } catch (Exception e) { ProbeLog.Line("!! 销毁临时 " + baseId + " 出错：" + e.Message); } }
                    NormalMachineArt[baseId] = art;
                    ProbeLog.Line("[奇物] 废弃机器用 " + baseId + " 的图：" + (art == null ? "读不到" : art[0] + " / " + art[1]));
                }
                if (art != null) item.SetSpriteAndShape(art[0], art[1]);
            }
            catch (Exception e) { ProbeLog.Line("!! 废弃机器换贴图 " + baseId + " 出错：" + e.GetType().Name + ": " + e.Message); }
            return item;
        }

        private static readonly Dictionary<string, string[]> NormalMachineArt = new Dictionary<string, string[]>();







        public static void FixBrokenArtOnLoad()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            int n = 0;
            foreach (GameItem it in e.GetAllItems())
            {
                if (it == null || !it.IsTag(MachineBrokenHelper.BROKEN_MACHINE_TAG)) continue;
                if (it.spritePath == null || !it.spritePath.StartsWith("broken_")) continue;
                string id = it.identifier;
                if (id != "security_alarm" && id != "furnace" && id != "moisture_farm") continue;
                FixBrokenArt(it, id);
                n++;
            }
            if (n > 0) ProbeLog.Line("[奇物] 读档后 " + n + " 台废弃机器换回正常机器的图");
        }





        public static bool BackpackRefuses(GameItem item)
        {
            return item != null && item.IsGameItemType("MACHINE") && !ContainerHelper.IsNestableDevice(item);
        }

        public static List<GameItem> SpawnLootIds(List<string> ids, string table, out int lost)
        {
            return SpawnLootItems(ids.ConvertAll(id => new BoxItem { Id = id }), table, out lost);
        }


        public static List<GameItem> SpawnLootItems(List<BoxItem> items, string table, out int lost)
        {
            var list = new List<GameItem>();
            lost = 0;
            foreach (BoxItem x in items)
            {
                string want = x.Id;
                GameItem item = SpawnById(want, x.Condition, x.Purity, -1 - items.IndexOf(x));
                if (item == null)
                {
                    ProbeLog.Line("[战利品] " + table + " → " + want + " 生成不了（物品目录里没有？）");
                    continue;
                }
                ModItems.PreloadBelt(item);
                string id = item.identifier, name = item.name;
                int full = Math.Max(1, item.unitCount);
                int put = PutOnGround(item, "nightrun.loot");
                if (put < full)
                {
                    lost++;
                    ProbeLog.Line("[战利品] " + table + " → " + id + "（" + name + "）地面已满，只放下 " + put + "/" + full + " 份，其余照原版销毁");
                    continue;
                }
                list.Add(item);
                ProbeLog.Line("[战利品] " + table + " → " + id + "（" + name + "）×" + full + " 基础价 " + item.GetBaseValue());
            }
            return list;
        }

        public static List<GameItem> SpawnLoot(Rng rng, int count, out int lost, string[] tables = null)
        {
            if (tables == null || tables.Length == 0) tables = LootTables;
            var list = new List<GameItem>();
            lost = 0;
            for (int i = 0; i < count; i++)
            {
                string table = tables[rng.Next(tables.Length)];
                GameItem item = ModHelper.SpawnFromLootTable(table);
                if (item == null)
                {
                    ProbeLog.Line("[战利品] 表 " + table + " 没抽出东西");
                    continue;
                }
                string id = item.identifier, name = item.name;
                int full = Math.Max(1, item.unitCount);
                int put = PutOnGround(item, "nightrun.loot");
                if (put < full)
                {

                    lost++;
                    ProbeLog.Line("[战利品] " + table + " → " + id + "（" + name + "）地面已满，只放下 " + put + "/" + full + " 份，其余照原版销毁");
                    continue;
                }
                list.Add(item);
                ProbeLog.Line("[战利品] " + table + " → " + id + "（" + name + "）×" + full);
            }
            return list;
        }
    }
}
