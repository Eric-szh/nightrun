using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class GameBridge
    {

        internal sealed class DevEntry
        {
            public string Id, Name;
            public int Units = 1;
            public DevEntry(string id, string name, int units = 1) { Id = id; Name = name; Units = units; }
        }

        internal static readonly DevEntry[] DevGuns =
        {
            new DevEntry("printed_gun", "解放者"), new DevEntry("handmade_pistol", "巢火"), new DevEntry("heavy_handmade_pistol", "铁铸10"),
            new DevEntry("glock_receiver", "哨兵3型"), new DevEntry("revolver", "兰斯维尔左轮"), new DevEntry("smg", "和平使者冲锋枪"), new DevEntry("shotgun", "壁垒霰弹枪"),
            new DevEntry(ModItems.DivvyPistol, "分赃手枪"),
        };

        internal static readonly DevEntry[] DevMelee =
        {
            new DevEntry("pipe_weapon", "铅管"), new DevEntry("crowbar", "撬棍"), new DevEntry("glass_shard_shiv", "玻璃片刀"), new DevEntry("box_cutter", "美工刀"),
            new DevEntry("kitchen_knife", "厨刀"), new DevEntry("kitchen_cleaver", "切肉刀"), new DevEntry("combat_knife", "战斗匕首"), new DevEntry("skinning_knife", "剥皮刀"),
            new DevEntry("hatchet", "短柄斧"), new DevEntry("combat_machete", "战斗砍刀"), new DevEntry("tazer", "泰瑟枪"), new DevEntry("stun_baton", "电棍"),
            new DevEntry("stun_gun", "电击器"), new DevEntry("flashlight", "手电筒"), new DevEntry(ModItems.WaylayKnife, "拦路刀"), new DevEntry(ModItems.RiotShield, "防暴盾"), new DevEntry(ModItems.HydraulicRam, "液压破门器"),
        };

        internal static readonly DevEntry[] DevMods =
        {
            new DevEntry("rds", "红点瞄准镜"), new DevEntry("rds_makeshift", "简易红点"), new DevEntry("silencer", "消音器"), new DevEntry("silencer2", "夜枭消音器"),
            new DevEntry("silencer_makeshift", "简易消音器"), new DevEntry("compensator", "补偿器"), new DevEntry("barrel", "加长枪管"), new DevEntry("laser", "激光瞄准器"),
            new DevEntry("laser2", "目标捕获装置"), new DevEntry("laser_toy", "玩具激光笔"), new DevEntry("bipod", "两脚架"), new DevEntry("grip", "前握把"),
            new DevEntry("stock", "守护者枪托"), new DevEntry("short_stock", "小圆盾枪托"), new DevEntry("grip_gel", "握把凝胶"), new DevEntry("trigger_group", "精调扳机组"),
            new DevEntry("match_barrel", "比赛级枪管"), new DevEntry("ammo_display", "弹药显示器"), new DevEntry("internal_springs", "内部弹簧组"), new DevEntry("pistol_switch", "手枪自动阻铁"),
            new DevEntry("mag_22", ".22弹匣"), new DevEntry("mag_22_high", "大容量.22"), new DevEntry("mag_22_ext", "加长.22"),
            new DevEntry("mag_10mm", "10mm弹匣"), new DevEntry("mag_10mm_high", "大容量10mm"), new DevEntry("mag_10mm_ext", "加长10mm"),
            new DevEntry("mag_10mm_smg", "冲锋枪弹匣"), new DevEntry("mag_10mm_smg_high", "大容量冲锋枪"), new DevEntry("mag_10mm_smg_box", "冲锋枪箱式"),
            new DevEntry(TacticalLightId, "战术灯（枪匠扩展）"),
        };


        internal static readonly DevEntry[] DevAmmo =
        {
            new DevEntry("small_pistol_ammo", ".22 普通", 3), new DevEntry("small_pistol_ammo_p", ".22 穿甲", 3), new DevEntry("small_pistol_ammo_nl", ".22 非致命", 3),
            new DevEntry("heavy_pistol_ammo", "10mm 普通", 3), new DevEntry("heavy_pistol_ammo_p", "10mm 穿甲", 3), new DevEntry("heavy_pistol_ammo_nl", "10mm 非致命", 3),
            new DevEntry(ModItems.Ammo45, ".45 普通", 3), new DevEntry(SellerStock.Ammo12, "12 号", 3),
        };

        internal static readonly DevEntry[] DevUtility =
        {
            new DevEntry(Abilities.FlashlightId, "手电筒"), new DevEntry("combat_knife", "战斗匕首"), new DevEntry("combat_machete", "战斗砍刀"), new DevEntry(Abilities.CrowbarId, "撬棍"),
            new DevEntry(Abilities.ZeroChewId, "零嚼"), new DevEntry(Abilities.EnergyDrinkId, "能量饮料"), new DevEntry(Abilities.PipeId, "铅管"), new DevEntry(Abilities.BipodId, "两脚架"),
            new DevEntry(Abilities.LaserId, "目标捕获装置"), new DevEntry("small_pistol_ammo_p", ".22 穿甲弹"), new DevEntry("heavy_pistol_ammo_p", "10mm 穿甲弹"),
            new DevEntry(Abilities.StockId, "守护者枪托"), new DevEntry(Abilities.GripId, "前握把"),
            new DevEntry("mag_22", ".22弹匣"), new DevEntry("mag_10mm", "10mm弹匣"), new DevEntry("mag_10mm_smg", "冲锋枪弹匣"),
            new DevEntry(ModItems.CartelPillbox, "卡特尔药盒"),
        };

        internal static readonly DevEntry[] DevArmor = { new DevEntry(GearWindow.ArmorId, "韧棉衬垫"), new DevEntry(ModItems.RatGuard, "养鼠人护具"), new DevEntry(Abilities.FirstAidVestId, "急救背心") };





        internal static readonly DevEntry[] DevOtherMods =
        {
            new DevEntry("gsx_pocket_pistol", "蝰蛇.22"), new DevEntry("gsx_service_10", "哨兵10"), new DevEntry("gsx_compact_smg", "大黄蜂"),
            new DevEntry("gsx_carbine", "远瞻"), new DevEntry("gsx_hand_cannon", "打桩机"), new DevEntry("gsx_slug_gun", "喇叭管"),
            new DevEntry("vge_lineguard", "线卫"), new DevEntry("vge_breakbranch", "折枝"), new DevEntry("vge_packhorse", "驮兽"),
            new DevEntry("vge_escort", "傍身（能量）"), new DevEntry("vge_hush", "止鸣（能量）"), new DevEntry("vge_boundary", "定界（能量）"),
            new DevEntry("vge_ammo_45", ".45 AFP", 3), new DevEntry("vge_ammo_45_p", ".45 AFP穿甲", 3), new DevEntry("vge_ammo_12", "12号霰弹", 3),
            new DevEntry("energy_credit", "能量电池"), new DevEntry("energy_credit_ext", "能量电池（2型）"), new DevEntry("energy_credit_breeder", "自充电能量电池"),
            new DevEntry("energy_credit_dis", "一次性电池"),
        };





        internal static bool DevInsertCell(HandOption o, GameItem cell, RulesConfig cfg, out string why)
        {
            why = "";
            if (o == null || o.Item == null || !o.IsGun || !o.Held.Weapon.Cell) { why = "那只手上不是能量枪"; return false; }
            if (!IsCellItem(cell)) { why = "不是能量电池"; return false; }
            if (CellIn(o.Item) != null) { why = "枪里已插着 " + CellIn(o.Item).identifier; return false; }

            SwappingCell = true;
            try { GraphUtils.TryAcceptAll(o.Item, cell, -1); }
            finally { SwappingCell = false; }
            if (CellIn(o.Item) != cell) { why = "插不进枪的弹匣槽（电池在 " + (cell.parentInventory != null ? cell.parentInventory.GetType().Name : "无") + "）"; return false; }
            FillCell(o, cfg);
            ProbeLog.Line("[配装] " + o.Name + " 插上 " + cell.identifier + "（uniqueId " + cell.uniqueId + "）");
            return true;
        }

        internal static readonly DevEntry[] DevConsumables =
        {
            new DevEntry("bandage_item", "基础绷带"), new DevEntry("hemostatic_bandage_item", "止血绷带"), new DevEntry("topical_bandage_item", "药膏绷带"),
            new DevEntry("smelling_salt", "嗅盐"), new DevEntry("blood_bag", "血袋"), new DevEntry("caffeine_pill", "咖啡因药片"), new DevEntry("rubbing_alcohol", "外用酒精"),
            new DevEntry("salve", "药膏"), new DevEntry("surgery_tool", "外科手术工具"), new DevEntry("phagimycin_pill", "噬菌霉素片"),
            new DevEntry("flashbang_grenade", "闪光弹"), new DevEntry("smoke_grenade", "烟雾弹"), new DevEntry("li_eat_snackbar", "能量棒"),
            new DevEntry(Provisions.PremiumId, "瓶装泉水"), new DevEntry("wire", "线缆"), new DevEntry(XrayScannerId, "X射线扫描仪"),
            new DevEntry("tilapia_skin_graft", "植皮片"), new DevEntry("graft_tilapia_roe", "植皮鱼卵"), new DevEntry("common_medical", "医疗用品普通"),
            new DevEntry("restricted_medical", "医疗用品管制"), new DevEntry("small_raw_meat", "生肉小"),
        };









        internal static GameItem DevSpawnCarried(Carried c, Rules.Loadout state, string id, RulesConfig cfg, Action<List<GameItem>> register, out string why)
        {
            why = "";
            if (c == null) { why = "还没出门"; return null; }
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null) { why = id + " 生成失败（SpawnItem 返回 null）"; return null; }
            LiningArt.ApplyLogged(item, "开发配装");
            EmporiumEntry store = EmporiumEntry.Instance;
            bool placed = false;
            if (store != null && store.afterhourInventory != null)
                placed = GraphUtils.TryAcceptAll(store.afterhourInventory, item, -1) <= 0;
            if (!placed && store != null && store.afterhourPocketSlotInvBackpack != null && store.afterhourPocketSlotInvBackpack.childItem != null)
                placed = GraphUtils.TryAcceptAll(store.afterhourPocketSlotInvBackpack.childItem, item, -1) <= 0;

            if (placed) DevGroundPin(item);
            else if (DevInspect.Running && store != null && store.afterhourInventory != null
                     && (store.afterhourInventory.mayInventoryAddItemFunc == null || store.afterhourInventory.mayInventoryAddItemFunc(item, store.afterhourInventory)))
                placed = DevToGround(item);
            if (!placed)
            {
                GraphUtils.DestroyIfUnplaced(item, "nightrun.dev");
                why = "地面和背包都放不下 " + id + "（先点“清空地面”）";
                return null;
            }
            WeaponClass cls;

            if (IsGunItem(item))
            {
                WeaponSpec w = GunSpec(item, cfg);
                if (w == null) { why = id + " 读不出枪的属性"; return item; }
                HeldItem held = HeldItem.Of(w);
                held.Rounds = AmmoKeys.Initial(state != null ? state.Ammo : null, w.Caliber);
                var opt = new HandOption { Item = item, Name = item.name, Held = held, CareAtStart = w.Care, Detail = GunDetail(w) };
                c.Options.Add(opt);
                if (_gunUse != null && _gunActive != null) HookGun(item, _gunUse, _gunActive);

                if (w.Cell) { FillCell(opt, cfg); RefreshCells(c, state, "开发配装"); }
                ProbeLog.Line("[配装] 能拿的 #" + (c.Options.Count - 1) + " " + id + "：口径 " + w.Caliber + (w.CaliberUnadapted ? "（未适配，按 10 毫米）" : "") + " 伤害 " + w.Damage
                    + " 命中 " + w.HitPct + " 一次 " + w.ShotsPerAction + " 发 弹匣 " + w.Magazine + (w.Smg ? (w.TwoHanded ? " 冲锋枪" : " 单手冲锋枪") : "") + (w.Shotgun ? " 霰弹枪" : "") + (w.Cell ? " 吃电池" : ""));
            }
            else if (IsCellItem(item))
                RefreshCells(c, state, "开发配装");
            else if (TryMeleeClass(item, out cls))
            {
                WeaponSpec w = OreUse.MeleeSpec(item, cfg);
                var mo = new HandOption { Item = item, Name = item.name, Held = HeldItem.Of(w), Detail = MeleeDetail(w) };
                c.Options.Add(mo);
                if (w.Zap != ZapKind.None) { FillCell(mo, cfg); RefreshCells(c, state, "开发配装"); }
            }
            else if (id == Abilities.FlashlightId)
                c.Options.Add(new HandOption { Item = item, Name = item.name, Held = HeldItem.Flashlight(), Detail = Loc.T("nightrun.tip.hand_light") });
            else if (id == Abilities.RiotShieldId)
                c.Options.Add(new HandOption { Item = item, Name = item.name, Held = HeldItem.Shield(), Detail = Loc.T("nightrun.tip.hand_shield") });
            else if (register != null)
            {

                var got = new List<GameItem> { item };
                register(got);
            }
            ProbeLog.Line("[配装] 生成 " + id + "（" + item.name + "）×" + Math.Max(1, item.unitCount) + "，" + (item.parentInventory == (store != null ? store.afterhourInventory : null) ? "在地面" : "在背包"));
            return item;
        }





        internal static void DevForget(Carried c, GameItem item, Action<int, int, int> adjust)
        {
            if (c == null || item == null) return;
            int units = Math.Max(1, item.unitCount);
            foreach (KeyValuePair<ItemKind, List<GameItem>> kv in c.ItemStacks)
                if (kv.Value.Remove(item))
                {
                    c.ItemsAtStart[(int)kv.Key] = Math.Max(0, c.ItemsAtStart[(int)kv.Key] - units);
                    if (adjust != null) adjust((int)kv.Key, -1, units);
                    return;
                }
            foreach (KeyValuePair<int, List<GameItem>> kv in c.AmmoStacks)
                if (kv.Value.Remove(item))
                {
                    int have, rounds = AmmoRounds(item);
                    c.AmmoAtStart.TryGetValue(kv.Key, out have);
                    c.AmmoAtStart[kv.Key] = Math.Max(0, have - rounds);
                    if (adjust != null) adjust(-1, kv.Key, rounds);
                    return;
                }
        }





        internal static bool DevFitMod(GameItem gun, string modId, out string why)
        {
            why = "";
            if (gun == null || !IsGunItem(gun)) { why = (gun == null ? "没有枪" : gun.identifier + " 不是枪"); return false; }
            if (HasChild(gun, modId)) { why = "已经装着"; return false; }
            try { PreBuiltItemHelper.FitGunMod(gun, modId); GunHelper.UpdateCurrentGunStats(gun); }
            catch (Exception e) { why = e.GetType().Name + ": " + e.Message; return false; }
            if (!HasChild(gun, modId)) { why = DevWhyNotFitted(gun, modId); return false; }
            ProbeLog.Line("[配装] " + gun.identifier + " 装上 " + modId);
            return true;
        }





        private static string DevWhyNotFitted(GameItem gun, string modId)
        {
            try
            {

                if (!DirectoryMaster.Has<GameItem>(modId)) return "没有这个物品 id（拼错了，或那个 mod 没启用）";
                GameItem mod = ModHelper.SpawnItem(modId);
                if (mod == null) return "生成不了 " + modId;
                bool isMod = mod.IsTag("WEAPON_MOD_TAG");
                mod.Destroy();
                if (!isMod) return modId + " 不是枪械配件";

                string shape;
                if (!DevTryFitLoose(gun.identifier, new List<string>(), modId, out shape))
                    return "原版不让 " + gun.identifier + " 装这件（没有这类槽，或当前游戏版本不支持这把枪装它）";
                List<string> on = DevModsOn(gun);
                if (!DevTryFitLoose(gun.identifier, on, modId, out shape))
                    return "和枪上已装的配件抢同一个槽或互斥（枪上现有：" + string.Join(",", on.ToArray()) + "）";
                return "枪现在放的地方（" + DevLayoutExport.ItemWhere(gun) + "）容不下装上后的占格 " + shape + "：挪开旁边的东西或换个位置再装";
            }
            catch (Exception e) { return "装不上，查原因时出错 " + e.GetType().Name + ": " + e.Message; }
        }


        private static bool DevTryFitLoose(string gunId, List<string> already, string modId, out string shape)
        {
            shape = "";
            GameItem probe = ModHelper.SpawnItem(gunId);
            if (probe == null) return false;
            try
            {
                foreach (string m in already) if (!HasChild(probe, m)) PreBuiltItemHelper.FitGunMod(probe, m);
                PreBuiltItemHelper.FitGunMod(probe, modId);
                GunHelper.UpdateCurrentGunStats(probe);
                shape = DevShapeText(probe.modifiedShape);
                return HasChild(probe, modId);
            }
            finally { probe.Destroy(); }
        }


        internal static bool DevStripMod(GameItem gun, string modId, bool discard, out string why)
        {
            why = "";
            if (gun == null || !IsGunItem(gun)) { why = "那只手上不是枪"; return false; }
            GameItem mod = null;
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && child.identifier == modId) { mod = child; break; }
            if (mod == null) { why = "没装着"; return false; }
            if (discard) mod.Destroy();
            else DevToGround(mod);
            if (HasChild(gun, modId) && !discard) { mod.Destroy(); }
            try { GunHelper.UpdateCurrentGunStats(gun); } catch (Exception e) { why = e.GetType().Name + ": " + e.Message; }
            ProbeLog.Line("[配装] " + gun.identifier + " 卸下 " + modId + (discard ? "（收走）" : "（放到地面）"));
            return !HasChild(gun, modId);
        }


        internal static List<string> DevModsOn(GameItem gun)
        {
            var list = new List<string>();
            if (gun == null) return list;
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && child.IsTag("WEAPON_MOD_TAG")) list.Add(child.identifier);
            return list;
        }


        internal static WeaponSpec DevRereadGun(HandOption o, RulesConfig cfg)
        {
            if (o == null || o.Item == null || o.Held == null) return null;
            WeaponSpec w = GunSpec(o.Item, cfg);
            if (w == null) return null;
            o.Held.Weapon = w;
            if (o.Held.Loaded > w.Magazine) o.Held.Loaded = w.Magazine;
            o.Detail = GunDetail(w);
            return w;
        }


        internal static List<GameItem> DevGroundItems()
        {
            var list = new List<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null) return list;
            foreach (GameItem it in new List<GameItem>(e.afterhourInventory.childItems))
                if (it != null && !it.IsTag("CONTAINER_TAG")) list.Add(it);
            return list;
        }


        internal static List<GameItem> DevGroundContainers()
        {
            var list = new List<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null) return list;
            foreach (GameItem it in new List<GameItem>(e.afterhourInventory.childItems))
                if (it != null && it.IsTag("CONTAINER_TAG")) list.Add(it);
            return list;
        }


        internal static List<GameItem> DevPackItems()
        {
            var list = new List<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return list;
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;

            if (pack != null)
                foreach (GameItem it in pack.FindAllChildItems())
                    if (it != null && it != pack && it.parentInventory != null && it.parentInventory.GetParentItem() == pack) list.Add(it);
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (pocket != null && pocket.childItem != null && !pocket.childItem.IsTag("CONTAINER_TAG")) list.Add(pocket.childItem);
            return list;
        }


        internal static bool DevIntoPack(GameItem item)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            GameItem pack = e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack == null || item == null) return false;
            return GraphUtils.TryAcceptAll(pack, item, -1) <= 0;
        }


        internal static bool DevIntoPocket(GameItem item)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || item == null) return false;
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (pocket != null && pocket.childItem == null) { pocket.TryAcceptAll(item); if (pocket.childItem == item) return true; }
            return false;
        }


        internal static string DevWhere(GameItem item)
        {
            if (item == null) return "没了";
            EmporiumEntry e = EmporiumEntry.Instance;
            GameInventory inv = item.parentInventory;
            if (inv == null) return "没了";
            if (e != null && inv == e.afterhourInventory) return "地面";
            if (e != null && (inv == e.afterhourPocketSlotInvLeft || inv == e.afterhourPocketSlotInvRight)) return "口袋";
            GameItem pack = e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            GameItem parent = inv.GetParentItem();
            if (pack != null && parent == pack) return "背包";
            if (InGun(item)) return "枪或武器里";
            return "别处（" + (parent != null ? parent.identifier : inv.GetType().Name) + "）";
        }


        internal static string DevShapeText(GridShape s)
        {
            if (s == null) return "无";
            int n = 0;
            for (int x = 0; x < s.width; x++)
                for (int y = 0; y < s.height; y++)
                    if (s.GetLocal(x, y) != 0) n++;
            return s.width + "×" + s.height + "（" + n + " 格）";
        }





        internal static string DevSizeRow(GameItem gun, RulesConfig cfg)
        {
            if (gun == null) return "（空）";
            string size = gun.IsTag("GUN_SIZE_TAG") ? Tag(gun, "GUN_SIZE_TAG").ToString() : "无标签";
            string sh = "?", msh = "?";
            try { sh = DevShapeText(gun.shape); } catch (Exception e) { sh = "读不到（" + e.GetType().Name + "）"; }
            try { msh = DevShapeText(gun.modifiedShape); } catch (Exception e) { msh = "读不到（" + e.GetType().Name + "）"; }
            WeaponSpec w = null;
            try { w = GunSpec(gun, cfg); } catch (Exception e) { ProbeLog.Line("[枪大小] " + gun.identifier + " GunSpec 抛 " + e.GetType().Name + ": " + e.Message); }
            string cls = w == null ? "夜行不认作枪" : w.Smg && !w.TwoHanded ? "单手冲锋枪" : cfg.Class(w.Kind).Name;
            var mods = new List<string>();
            var other = new List<string>();
            foreach (GameItem ch in gun.FindAllChildItems())
            {
                if (ch == null || ch == gun) continue;
                if (ch.IsTag("WEAPON_MOD_TAG")) mods.Add(ch.identifier + "（" + ch.name + "）");
                else other.Add(ch.identifier + "（" + ch.name + "）");
            }
            return size + "|" + sh + "|" + msh + "|" + Tag(gun, "GUN_CALIBER_TAG") + "|" + ExternalMods(gun) + "|" + cls
                + "|" + (w == null ? "-" : w.Long ? "大枪" : "不是大枪") + "|" + (w == null ? "-" : w.TwoHanded ? "两只手" : "一只手")
                + "|" + (mods.Count > 0 ? string.Join("、", mods.ToArray()) : "无") + "|" + (other.Count > 0 ? string.Join("、", other.ToArray()) : "无")
                + "|裸枪长 " + (gun.shape != null ? Math.Max(gun.shape.width, gun.shape.height).ToString() : "?");
        }
    }
}
