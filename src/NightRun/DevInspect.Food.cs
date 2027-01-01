#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using NightRun.Rules;

namespace NightRun
{











    internal static partial class DevInspect
    {
        private static readonly List<GameItem> _wSpawned = new List<GameItem>();
        private static GameItem _wGhost, _wTabGround, _wTabPocket;
        private static string _wPocketWhere = "";

        private static readonly string[] WaterItemIds =
        {

            "li_eat_snackbar", "cat_bar", "cup_noodle", "processed_juice", "processed_milk", "galaxy_blend", "processed_cheese",
            "processed_meat", "raw_meat", "small_raw_meat", "fat_meat", "meat_scrap", "morsel", "small_morsel", "beis_icecream",
            "nutrifruit", "fillerweed", "wine_berry",

            "mini_bottle", "small_bottled_water", "bottled_water", "large_bottled_water", "water_jug", "bottled_water_premium",
            "water_ration", "water_ration_small", "liquid_luck",

            "water_test_container", "water_test_strip", "aquascan", "water_tablet_container", "water_tablet",
            "portable_water_purifier", "water_filter", "water_filter_adv", "uv_filter", "water_pitcher",
        };

        private static void AddWaterSteps()
        {
            W("chem-items", "烟、酒、麻醉品各生成几件：全部标签、成分、纯度、光谱仪的毒性和欣快感（只读，生成的当场销毁）", 0f, ChemItems);
            W("water-grades", "六档水质：GetPurityArrayIndex、GetWaterDisplayName 的分界", 0f, WaterGrades);
            W("water-items", "食物、水、净水道具各生成一件：占几格、类型、标签、回调", 0f, WaterItems);
            W("water-clear", "清空外出的地面（测试装备这一组用不到，瓶装水 1×4 要一整列）", 0f, WaterClear);
            W("water-place", "两瓶水：一瓶放地面、一瓶放口袋，看算不算属于玩家、在哪", 0f, WaterPlace);
            W("water-remove", "地面那瓶幽灵水 RemoveMl 200 毫升：水量、水质、售价、贴图、提示框前后", 0f, WaterRemove);
            W("water-label", "同一瓶标成基础水（SetPresumedPurity 9850）：标签和实际分开", 0f, WaterLabel);
            _steps.Add(new Step
            {
                Slug = "water-strip", Name = "试纸 Target 这瓶水（拖放的同一条路）",
                Look = "原版的试纸结果面板开着（一张试纸、色卡）；日志 [水] 试纸 一行：水上 STRIP_TESTED_TAG 开、特征已发现已揭示、试纸 IS_SPENT",
                Stage = () => { bool ok = false; ProbeLog.Try("水：试纸", () => ok = WaterStrip()); return ok; },
                Check = () => _wCheck
            });
            W("water-strip-close", "关掉试纸面板", 0f, () =>
            {
                if (WaterStripUIManager.Instance != null && WaterStripUIManager.Instance.panel != null && WaterStripUIManager.Instance.panel.activeSelf) WaterStripUIManager.Instance.Close();
                return true;
            });
            _steps.Add(new Step
            {
                Slug = "water-scan", Name = "水质扫描仪 Target 这瓶水",
                Look = "原版的水质扫描仪面板开着，显示纯度和杂质；日志 [水] 扫描仪 一行：LAST_SCAN_RESULT_TAG 写了'上次扫描'",
                Stage = () => { bool ok = false; ProbeLog.Try("水：扫描仪", () => ok = WaterScan()); return ok; },
                Check = () => _wCheck
            });
            W("water-scan-close", "关掉扫描仪面板", 0f, () =>
            {
                if (WaterScannerUIManager.Instance != null && WaterScannerUIManager.Instance.panel != null && WaterScannerUIManager.Instance.panel.activeSelf) WaterScannerUIManager.Instance.Close();
                return true;
            });
            W("water-tablet", "两瓶铁锈水（地面、口袋）各溶一片净水药片，当场读一次", 3f, WaterTablet);
            W("water-tablet-after", "3 秒后再读：药片的反应在地面、口袋里跑了没有", 0f, WaterTabletAfter);
            W("water-purifier", "一瓶沟渠水，微型净水器 Target 它：水质、耐久前后", 0f, WaterPurifier);
            W("water-ration", "空瓶 + 小配给包 Target：倒进去多少、什么水，配给包还在不在", 0f, WaterRation);
            W("food-eat", "能量棒：热量、份数、能不能叠，Destroy 后还在不在带着的东西里", 0f, FoodEat);
            W("water-cleanup","销毁这一组生成的东西", 0f, () =>
            {
                int n = WDestroySpawned("水");
                WLine("清理：销毁了 " + n + " 件");
                return true;
            });
        }

        private static string _wCheck = "";


        private static void W(string slug, string name, float pause, Func<bool> act)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = false, Pause = pause,
                Stage = () =>
                {
                    bool ok = false;
                    _index.AppendLine("—— " + name + " ——");
                    ProbeLog.Try("水：" + name, () => ok = act());
                    return ok;
                }
            });
        }

        private static void WLine(string s)
        {
            _index.AppendLine("    " + s);
            ProbeLog.Line("[水] " + s);
        }



        private static int WTag(GameItem it, string tag)
        {
            if (it == null || !it.IsTag(tag)) return 0;
            TagState t = it.GetTagReadonly(tag);
            return t != null ? t.GetInt() : 0;
        }

        private static string WTagStr(GameItem it, string tag)
        {
            if (it == null || !it.IsTag(tag)) return "（无）";
            TagState t = it.GetTagReadonly(tag);
            return t != null ? t.GetString() : "（空）";
        }

        private static int WPart(GameItem it, string liquid) { return WTag(it, Liquid.GetCurrentPartFromId(liquid)); }

        private static string WGrade(int purity)
        {
            int i = WaterFeatureHelper.GetPurityArrayIndex(purity);
            return i + "档 " + WaterFeatureHelper.GetWaterDisplayName(purity);
        }


        private static string WDump(GameItem b)
        {
            if (b == null) return "（空）";
            int vol = WaterHelper.GetTotalVolume(b);
            int pur = WaterHelper.GetWaterPurity(b);
            var sb = new StringBuilder();
            sb.Append(b.identifier).Append(" 水量 ").Append(vol / 1000).Append(" 毫升（").Append(vol).Append(" 微升）/ 容量 ")
              .Append(WaterHelper.GetTotalCapacityML(b)).Append(" 毫升；实际纯度 ").Append(pur).Append("（").Append(WGrade(pur)).Append("）")
              .Append("；unitValue ").Append(b.unitValue).Append("；贴图 ").Append(b.spritePath)
              .Append("；水 ").Append(WPart(b, "water")).Append(" 微生物 ").Append(WPart(b, "microbe"))
              .Append(" 化学 ").Append(WPart(b, "chemical_contaminant")).Append(" 重金属 ").Append(WPart(b, "heavy_metal"))
              .Append(" 氯 ").Append(WPart(b, "chlorine"))
              .Append("；STRIP_TESTED ").Append(b.IsTag("STRIP_TESTED_TAG") ? "开" : "关")
              .Append("；LAST_SCAN ").Append(WTagStr(b, "LAST_SCAN_RESULT_TAG"));
            ItemFeature f = WaterFeatureHelper.GetWaterFeature(b);
            if (f != null)
                sb.Append("；特征 公开='").Append(f.GetPublicDisplay()).Append("' 实际='").Append(f.GetActualDisplay())
                  .Append("' 已揭示=").Append(f.IsExposed()).Append(" 已发现=").Append(f.IsFeatureDiscovered())
                  .Append(" customIntValue1=").Append(f.customIntValue1).Append(" isDisabled=").Append(f.isDisabled);
            sb.Append("；属于玩家=").Append(GeneralHelper.IsItemOwned(b)).Append("；在 ").Append(GameBridge.WhereIs(b) ?? "（不在外出窗口）");
            return sb.ToString();
        }


        private static string WTip(GameItem b)
        {
            var rb = new RichTextBuilder();
            WaterFeatureHelper.CreateWaterFeatureTooltip(rb, b);
            WaterHelper.CreateWaterContainerTooltip(rb, b);
            if (rb.IsEmpty()) return "（空）";
            return rb.Build().nakedText.Replace("\r", "").Replace("\n", " / ");
        }

        private static GameItem WSpawn(string id)
        {
            GameItem it = GameBridge.SpawnById(id);
            if (it != null && !GameBridge.DevToGround(it)) { it.Destroy(); it = null; }
            if (it != null) _wSpawned.Add(it);
            else WLine(id + " 放不到地面上");
            return it;
        }

        private static string WFuncs(GameItem it)
        {
            var parts = new List<string>();
            if (it.mayActivateSlotItemFunc != null || it.onActivateSlotItemFunc != null) parts.Add("双击(Activate)");
            if (it.onItemTargetItemFunc != null) parts.Add("拖到别的上(ItemTarget)");
            if (it.onThisTargetItemFunc != null) parts.Add("拖到别的上(ThisTarget)");
            if (it.onSlotItemTargetItemFunc != null) parts.Add("SlotItemTarget");
            return parts.Count == 0 ? "无" : string.Join("、", parts.ToArray());
        }



        private static bool WaterGrades()
        {
            int[] ps = { 10000, 9990, 9989, 9900, 9899, 9800, 9799, 9600, 9599, 9000, 8999, 3500, 3499, 0 };
            int[] want = { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 5, 5 };
            int bad = 0;
            for (int i = 0; i < ps.Length; i++)
            {
                int idx = WaterFeatureHelper.GetPurityArrayIndex(ps[i]);
                if (idx != want[i]) bad++;
                string vd = idx >= 0 && idx < WaterFeatureHelper.WATER_VALUE_DISPLAY.Length ? WaterFeatureHelper.WATER_VALUE_DISPLAY[idx] : "?";
                WLine("纯度 " + ps[i] + " → 第 " + idx + " 档，档名 '" + WaterFeatureHelper.GetWaterDisplayName(ps[i]) + "'，区间 '" + vd + "'" + (idx != want[i] ? "　← 预期第 " + want[i] + " 档" : ""));
            }
            WLine("分档核对：" + (bad == 0 ? "对" : "不对 " + bad + " 处"));
            return true;
        }

        private static bool WaterItems()
        {
            foreach (string id in WaterItemIds)
            {
                GameItem it = null;
                string id2 = id;
                ProbeLog.Try("水：生成 " + id, () => it = GameBridge.DevSpawnLoose(id2));
                if (it == null) { WLine(id + "：生成不了"); continue; }
                try
                {
                    GridShape sh = it.shape;
                    string types = (it.IsGameItemType("FOOD") ? "FOOD " : "") + (it.IsGameItemType("BREVAGE") ? "BREVAGE " : "")
                                 + (it.IsGameItemType("WATER") ? "WATER " : "") + (it.IsGameItemType("WATER_RATION") ? "WATER_RATION " : "")
                                 + (it.IsGameItemType("WATER_PURIFICATION_SUPPLY") ? "WATER_PURIFICATION_SUPPLY " : "");
                    string s = id + "（" + it.name + "）：" + (sh != null ? sh.width + "×" + sh.height : "?") + " 格，unitCount " + it.unitCount
                             + "，类型 " + (types == "" ? "（无）" : types.Trim())
                             + "，千卡 " + (it.IsTag("CALORIE_VALUE_TAG") ? WTag(it, "CALORIE_VALUE_TAG").ToString() : "（无标签）")
                             + "，液体容器 " + (it.IsTag("LIQUID_CONTAINER_TAG") ? "是（容量 " + WaterHelper.GetTotalCapacityML(it) + " 毫升、现有 " + WaterHelper.GetTotalVolume(it) / 1000 + " 毫升）" : "否")
                             + "，耐久 " + (it.IsTag("DURABILITY_TAG") ? DurabilityHelper.GetRealDurability(it) + "/" + DurabilityHelper.GetMaxDurability(it) : "（无）")
                             + "，回调 " + WFuncs(it)
                             + "，add_thirst " + (it.IsTag("add_thirst") ? WTag(it, "add_thirst").ToString() : "（无）");
                    WLine(s);
                }
                finally
                {
                    GameItem x = it;
                    ProbeLog.Try("水：销毁生成的 " + id, () => GraphUtils.DestroyIfUnplaced(x, "nightrun.dev"));
                }
            }
            return true;
        }







        private static bool ChemItems()
        {
            string[] ids = { "fanta_pill", "fanta_pill", "fanta_pill", "fanta_pill", "fanta_pill",
                             "dream_dust", "dream_dust", "dream_dust", "dream_dust", "dream_dust",
                             "pink_injector", "pink_alt_injector", "pink_alt_injector", "pink_alt_injector",
                             "packet_red_cigarette", "red_beer", "nudka" };
            foreach (string rid in new[] { "fanta_pill", "dream_dust", "pink_alt_injector" })
            {
                ChemFinisherRecipe r = ChemFinisherRecipe.GetRecipeById(rid);
                WLine("配方 " + rid + "：" + (r == null ? "（没有）" : "requiredVolume " + r.requiredVolume + "，有效成分 " + r.activeIngredientId + "，要干燥 " + r.isRequireDry));
            }
            foreach (string id in ids)
            {
                GameItem it = null;
                string id2 = id;
                ProbeLog.Try("化学：生成 " + id, () => it = GameBridge.DevSpawnLoose(id2));
                if (it == null) { WLine(id + "：生成不了"); continue; }
                try
                {
                    GridShape sh = it.shape;
                    var tags = new List<string>();
                    TagSystem st = it.state;
                    if (st != null && st.dict != null)
                        foreach (KeyValuePair<string, TagState> kv in st.dict)
                        {
                            TagState t = kv.Value;
                            if (t == null || !t.IsEnabled()) continue;
                            string v = "";
                            if (t.valueInt != 0) v += " i=" + t.valueInt;
                            if (t.valueDouble != 0) v += " d=" + t.valueDouble;
                            if (t.valueFloat != 0) v += " f=" + t.valueFloat;
                            if (t.valueLong != 0) v += " l=" + t.valueLong;
                            if (!string.IsNullOrEmpty(t.valueString)) v += " s=" + t.valueString;
                            tags.Add(kv.Key + v);
                        }
                    int total = 0;
                    double leth = 0, eup = 0;
                    var parts = new List<string>();
                    foreach (Liquid l in Liquid.Liquids)
                    {
                        int ul = it.IsTag(l.currentPart) ? it.GetTagReadonly(l.currentPart).GetInt() : 0;
                        if (ul == 0) continue;
                        total += ul;
                        leth += ul * l.lethality;
                        eup += ul * l.euphoria;
                        parts.Add(l.identifier + " " + ul);
                    }
                    string types = "";
                    foreach (string ty in new[] { "SUBSTANCE", "ALCOHOL", "BREVAGE", "NARCOTIC", "MEDICAL", "FOOD" })
                        if (it.IsGameItemType(ty)) types += ty + " ";
                    bool hasPur = ChemicalProductHelper.HasChemicalPurity(it);
                    double pur = ChemicalProductHelper.GetPurity(it);
                    string s = id + "（" + it.name + "）：" + (sh != null ? sh.width + "×" + sh.height : "?") + " 格，unitCount " + it.unitCount
                             + "，unitValue " + it.unitValue + "，类型 " + (types == "" ? "（无）" : types.Trim())
                             + "，回调 " + WFuncs(it)
                             + "；成分（非零全列）" + (parts.Count == 0 ? "无" : string.Join("、", parts.ToArray()))
                             + "，合计 " + total + "，ChemicalHelper.GetTotalVolume " + ChemicalHelper.GetTotalVolume(it)
                             + "；HasChemicalPurity " + hasPur + "，纯度 " + pur.ToString("0.###") + "，纯度档 " + (hasPur ? ChemicalProductHelper.GetCurrentChemicalConditionId(it) : "（无）")
                             + "；Σ致死 " + leth.ToString("0.##") + "，IsLethal " + ChemicalFeedbackHelper.IsLethal(it) + "，GetLethalDose " + ChemicalFeedbackHelper.GetLethalDose(it)
                             + "，IsToxic " + ChemicalFeedbackHelper.IsToxic(it)
                             + "；Σ欣快 " + eup.ToString("0.##") + "，IsNarcotic " + ChemicalFeedbackHelper.IsNarcotic(it) + "，GetEuphoriaLevel " + ChemicalFeedbackHelper.GetEuphoriaLevel(it)
                             + "；标签（开着的全列）" + string.Join("、", tags.ToArray());
                    WLine(s);
                }
                finally
                {
                    GameItem x = it;
                    ProbeLog.Try("化学：销毁生成的 " + id, () => GraphUtils.DestroyIfUnplaced(x, "nightrun.dev"));
                }
            }
            return true;
        }


        private static bool WaterClear()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.afterhourInventory == null) return Fail("没有外出的地面");
            var top = new List<GameItem>(e.afterhourInventory.childItems);
            int n = 0;
            foreach (GameItem it in top)
            {
                if (it == null) continue;
                GameItem x = it;
                ProbeLog.Try("水：清地面", () => x.Destroy());
                n++;
            }
            WLine("地面上销毁了 " + n + " 件，剩 " + e.afterhourInventory.childItems.Count + " 件");
            return true;
        }






        private static int WDestroySpawned(string tag)
        {
            int n = 0, gone = 0;
            foreach (GameItem it in _wSpawned)
            {
                if (it == null) continue;
                GameItem x = it;
                GameItemElement el = x as GameItemElement;
                if (el != null && el.IsDestroyed())
                {
                    gone++;
                    if (x.parentInventory != null) ProbeLog.Line("!! " + tag + "：" + x.identifier + "（uniqueId " + x.uniqueId + "）界面元素没了，却还在物品栏里（没走 Destroy）");
                    continue;
                }
                ProbeLog.Try(tag + "：销毁 " + x.identifier, () => x.Destroy());
                n++;
            }
            _wSpawned.Clear();
            WLine(tag + "：收尾销毁 " + n + " 件，已经没了的 " + gone + " 件");
            return n;
        }

        private static bool WaterPlace()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            WLine("外出窗口：地面 " + (e != null && e.afterhourInventory != null ? "有" : "无")
                + "，背包格 " + (e != null && e.afterhourPocketSlotInvBackpack != null ? (e.afterhourPocketSlotInvBackpack.childItem != null ? "装着 " + e.afterhourPocketSlotInvBackpack.childItem.identifier : "空") : "无")
                + "，口袋 #1 " + (e != null && e.afterhourPocketSlotInvLeft != null ? (e.afterhourPocketSlotInvLeft.childItem != null ? "装着 " + e.afterhourPocketSlotInvLeft.childItem.identifier : "空") : "无")
                + "，口袋 #2 " + (e != null && e.afterhourPocketSlotInvRight != null ? (e.afterhourPocketSlotInvRight.childItem != null ? "装着 " + e.afterhourPocketSlotInvRight.childItem.identifier : "空") : "无"));
            _wGhost = WSpawn("bottled_water");
            if (_wGhost == null) return Fail("地面放不下瓶装水");
            WaterHelper.FillWithGhostwater(_wGhost);
            WLine("地面那瓶（灌了幽灵水）：" + WDump(_wGhost));

            GameItem p = GameBridge.DevSpawnLoose("bottled_water");
            if (p == null) return Fail("生成不了瓶装水");
            _wSpawned.Add(p);
            WaterHelper.FillWithRustWater(p);
            _wPocketWhere = "";
            if (e != null && e.afterhourPocketSlotInvLeft != null && e.afterhourPocketSlotInvLeft.childItem == null)
            {
                GameItem px = p;
                ProbeLog.Try("水：放进口袋 #1", () => e.afterhourPocketSlotInvLeft.TryAcceptAll(px));
                if (e.afterhourPocketSlotInvLeft.childItem == p) _wPocketWhere = "口袋 #1";
            }
            if (_wPocketWhere == "" && e != null && e.afterhourPocketSlotInvRight != null && e.afterhourPocketSlotInvRight.childItem == null)
            {
                GameItem px = p;
                ProbeLog.Try("水：放进口袋 #2", () => e.afterhourPocketSlotInvRight.TryAcceptAll(px));
                if (e.afterhourPocketSlotInvRight.childItem == p) _wPocketWhere = "口袋 #2";
            }
            WLine("口袋那瓶（灌了铁锈水）：放进" + (_wPocketWhere != "" ? _wPocketWhere : "口袋没成") + "；" + WDump(p));
            _wTabPocket = _wPocketWhere != "" ? p : null;
            List<GameItem> owned = e != null ? e.GetAllAfterhourOwnedItems() : null;
            WLine("GetAllAfterhourOwnedItems 里有地面那瓶=" + (owned != null && owned.Contains(_wGhost)) + "，有口袋那瓶=" + (owned != null && owned.Contains(p)));
            List<GameItem> all = e != null ? e.GetAllItems() : null;
            WLine("EmporiumEntry.GetAllItems（每秒那一跳遍历的）里有地面那瓶=" + (all != null && all.Contains(_wGhost)) + "，有口袋那瓶=" + (all != null && all.Contains(p)));
            return true;
        }

        private static bool WaterRemove()
        {
            GameItem b = _wGhost;
            if (b == null) return Fail("没有地面那瓶");
            WLine("扣之前：" + WDump(b));
            WLine("扣之前提示框：" + WTip(b));
            WaterHelper.RemoveMl(b, 200);
            WLine("扣之后：" + WDump(b));
            WLine("扣之后提示框：" + WTip(b));
            return true;
        }

        private static bool WaterLabel()
        {
            GameItem b = _wGhost;
            if (b == null) return Fail("没有地面那瓶");
            WaterFeatureHelper.SetPresumedPurity(b, 9850);
            WLine("标成基础水之后：" + WDump(b));
            WLine("提示框：" + WTip(b));
            return true;
        }

        private static bool WaterStrip()
        {
            GameItem b = _wGhost;
            if (b == null) return Fail("没有地面那瓶");
            _index.AppendLine("—— 试纸 ——");
            GameItem s = WSpawn("water_test_strip");
            if (s == null) return Fail("试纸放不到地面上");
            bool may = s.MayTarget(b), can = s.CanTarget(b);
            s.Target(b);
            bool open = WaterStripUIManager.Instance != null && WaterStripUIManager.Instance.panel != null && WaterStripUIManager.Instance.panel.activeSelf;
            WLine("试纸 MayTarget=" + may + " CanTarget=" + can + "；Target 之后试纸：IS_SPENT " + (s.IsTag("IS_SPENT") ? "开" : "关")
                + "，TEST_WATER_QUALITY " + WTag(s, "TEST_WATER_QUALITY") + "，ASSOCIATED_ITEM_ID " + WTag(s, "ASSOCIATED_ITEM_ID") + "（水的 uniqueId " + b.uniqueId + "）"
                + "，名字 '" + s.name + "'，贴图 " + s.spritePath + "；试纸面板开着=" + open);
            WLine("试纸之后的水：" + WDump(b));
            WLine("试纸之后提示框：" + WTip(b));
            ItemFeature f = WaterFeatureHelper.GetWaterFeature(b);


            int quality = WTag(s, "TEST_WATER_QUALITY"), assoc = WTag(s, "ASSOCIATED_ITEM_ID");
            bool ok = s.IsTag("IS_SPENT") && open && quality == WaterHelper.GetWaterPurity(b) && assoc.ToString() == b.uniqueId.ToString();
            _wCheck = (ok ? "对" : "不对") + "：试纸用掉 " + s.IsTag("IS_SPENT") + "，面板开着 " + open + "，试纸记的纯度 " + quality + "（水现在 " + WaterHelper.GetWaterPurity(b) + "），试纸记的水 " + assoc + "（水的 uniqueId " + b.uniqueId + "）"
                    + "；STRIP_TESTED " + b.IsTag("STRIP_TESTED_TAG") + "，已发现 " + (f != null && f.IsFeatureDiscovered()) + "（不核对）";
            return true;
        }

        private static bool WaterScan()
        {
            GameItem b = _wGhost;
            if (b == null) return Fail("没有地面那瓶");
            _index.AppendLine("—— 水质扫描仪 ——");
            GameItem s = WSpawn("aquascan");
            if (s == null) return Fail("扫描仪放不到地面上");
            bool may = s.MayTarget(b), can = s.CanTarget(b);
            s.Target(b);
            bool open = WaterScannerUIManager.Instance != null && WaterScannerUIManager.Instance.panel != null && WaterScannerUIManager.Instance.panel.activeSelf;
            WLine("扫描仪 MayTarget=" + may + " CanTarget=" + can + "；扫描仪面板开着=" + open + "；水：" + WDump(b));
            WLine("扫描之后提示框：" + WTip(b));
            string last = WTagStr(b, "LAST_SCAN_RESULT_TAG");
            _wCheck = (last.StartsWith("（") ? "不对" : "对") + "：LAST_SCAN_RESULT_TAG='" + last + "'，面板开着 " + open;
            return true;
        }

        private static bool WaterTablet()
        {
            _wTabGround = WSpawn("bottled_water");
            if (_wTabGround == null) return Fail("地面放不下瓶装水");
            WaterHelper.FillWithRustWater(_wTabGround);
            var targets = new List<KeyValuePair<string, GameItem>> { new KeyValuePair<string, GameItem>("地面", _wTabGround) };
            if (_wTabPocket != null) targets.Add(new KeyValuePair<string, GameItem>(_wPocketWhere, _wTabPocket));
            else WLine("口袋那瓶没放成，只测地面");
            foreach (KeyValuePair<string, GameItem> kv in targets)
            {
                GameItem b = kv.Value;
                WLine(kv.Key + "那瓶溶药片前：" + WDump(b));
                GameItem t = WSpawn("water_tablet");
                if (t == null) continue;
                bool may = t.MayTarget(b), can = t.CanTarget(b);
                t.Target(b);
                List<GameItem> owned = EmporiumEntry.Instance.GetAllAfterhourOwnedItems();
                WLine(kv.Key + "那瓶：药片 MayTarget=" + may + " CanTarget=" + can + "，Target 后药片还在带着的东西里=" + owned.Contains(t) + "；水：" + WDump(b));
            }
            return true;
        }

        private static bool WaterTabletAfter()
        {
            WLine("3 秒后 地面那瓶：" + WDump(_wTabGround));
            if (_wTabPocket != null) WLine("3 秒后 " + _wPocketWhere + "那瓶：" + WDump(_wTabPocket));
            return true;
        }

        private static bool WaterPurifier()
        {
            GameItem b = WSpawn("bottled_water");
            if (b == null) return Fail("地面放不下瓶装水");
            WaterHelper.FillWithGutterflow(b);
            GameItem p = WSpawn("portable_water_purifier");
            if (p == null) return Fail("净水器放不到地面上");
            int d0 = DurabilityHelper.GetRealDurability(p), dMax = DurabilityHelper.GetMaxDurability(p);
            WLine("净化前：" + WDump(b) + "；净水器耐久 " + d0 + "/" + dMax + "，unitValue " + p.unitValue);
            bool may = p.MayTarget(b), can = p.CanTarget(b);
            p.Target(b);
            int d1 = DurabilityHelper.GetRealDurability(p);
            WLine("净水器 MayTarget=" + may + " CanTarget=" + can + "；净化后：" + WDump(b) + "；净水器耐久 " + d1 + "/" + dMax + "（少了 " + (d0 - d1) + "），unitValue " + p.unitValue);
            WLine("净化后提示框：" + WTip(b));
            return true;
        }

        private static bool WaterRation()
        {
            GameItem b = WSpawn("bottled_water");
            if (b == null) return Fail("地面放不下瓶装水");
            GameItem r = WSpawn("water_ration_small");
            if (r == null) return Fail("配给包放不到地面上");
            WLine("倒之前：" + WDump(b));
            bool may = r.MayTarget(b), can = r.CanTarget(b);
            r.Target(b);
            List<GameItem> owned = EmporiumEntry.Instance.GetAllAfterhourOwnedItems();
            WLine("配给包 MayTarget=" + may + " CanTarget=" + can + "；倒之后：" + WDump(b) + "；配给包还在带着的东西里=" + owned.Contains(r));
            return true;
        }

        private static bool FoodEat()
        {
            GameItem a = WSpawn("li_eat_snackbar");
            GameItem c = WSpawn("li_eat_snackbar");
            if (a == null || c == null) return Fail("能量棒放不到地面上");
            WLine("能量棒：千卡 " + WTag(a, "CALORIE_VALUE_TAG") + "，unitCount " + a.unitCount + "，FOOD " + a.IsGameItemType("FOOD")
                + "，两根 MayStack=" + a.MayStack(c) + "，在 " + GameBridge.WhereIs(a) + "，属于玩家 " + GeneralHelper.IsItemOwned(a));
            a.Destroy();
            List<GameItem> owned = EmporiumEntry.Instance.GetAllAfterhourOwnedItems();
            WLine("Destroy 一根后：还在带着的东西里=" + owned.Contains(a) + "，另一根还在=" + owned.Contains(c) + "，WhereIs=" + (GameBridge.WhereIs(a) ?? "（找不到）"));
            return true;
        }
    }
}

namespace NightRun
{












    internal static partial class DevInspect
    {
        private static GameItem _fGhost, _fBar;
        private static int _fDepFed, _fDepWater, _fHp0;

        private static void AddFoodSteps()
        {

            FStep("food-clear", "清空外出的地面（要放 1×4 的瓶装水，M-084）", () => { Provisions.DevForget(); return WaterClear(); });
            _steps.Add(new Step
            {
                Slug = "board-tier0", Name = "目标板选着鼠患储藏区（档 0），双击一根能量棒",


                Look = "目标板右边没有'饱食和水分'那一块；'保险'等几块下面一行黄字'所选地点无需饱食和水分，出发前无需进食。'；地面上能量棒还在",
                Stage = () =>
                {
                    RunSession.DevDenSeen = false;
                    if (!RunSession.DevBoardSelect("nightrun.rat_storage")) return Fail("目标板选不了鼠患储藏区（目标板没开着？）");
                    _fBar = WSpawn("li_eat_snackbar");
                    if (_fBar == null) return Fail("能量棒放不到地面上");
                    RunSession.DevRegister(_fBar);
                    _fHp0 = RunSession.DevState != null ? (RunSession.DevState.Hp < 0 ? RunSession.Config.PlayerMaxHp : RunSession.DevState.Hp) : -1;
                    string why;
                    RunSession.DevUseThis(_fBar, out why);
                    _note = RunSession.DevBoardNeeds();
                    return true;
                },
                Check = () =>
                {
                    bool still = EmporiumEntry.Instance != null && EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(_fBar);
                    string s = RunSession.DevBoardNeeds();
                    string left = BoardNeedsBlockLeft();
                    bool said = BoardSays("所选地点无需饱食和水分，出发前无需进食。");
                    bool ok = still && RunSession.DevState != null && RunSession.DevState.Needs == null && s.Contains("所选地点无需饱食和水分，出发前无需进食。") && left == "" && said;
                    return (ok ? "对" : "不对") + "：能量棒" + (still ? "还在" : "没了") + "，规则里" + (RunSession.DevState != null && RunSession.DevState.Needs != null ? "开了一份" : "没开") + "；" + s
                         + "；目标板上写出回应 " + said + (left != "" ? "；" + left : "");
                }
            });
            _steps.Add(new Step
            {
                Slug = "board-rat-seen", Name = "去过贼窝以后，目标板选着鼠患储藏区（档 0）",
                Look = "目标板右边没有'饱食和水分'那一块、没有'双击食物或水以食用、饮用。'，块下面没有回应；出门的数（饱食 800、水分 750）只在清单的核对里",
                Stage = () =>
                {
                    RunSession.DevDenSeen = true;
                    if (!RunSession.DevBoardSelect("nightrun.rat_storage")) return Fail("目标板选不了鼠患储藏区");
                    _note = RunSession.DevBoardNeeds();
                    return true;
                },
                Check = () =>
                {
                    Rules.RulesConfig c = RunSession.Config;
                    string s = RunSession.DevBoardNeeds();
                    string left = BoardNeedsBlockLeft();
                    RunSession.DevDenSeen = true;
                    bool camp = RunSession.DevBoardSelect("nightrun.scav_camp") && RunSession.DevBoardNeeds().Contains("饱食 " + c.FedStart);
                    string sc = RunSession.DevBoardNeeds();
                    bool ok = s.Contains("饱食 " + c.FedStart + "　水分 " + c.WaterStart) && camp && left == "";
                    return (ok ? "对" : "不对") + "：" + s + "；营地 " + sc + (left != "" ? "；" + left : "；目标板上没有'饱食和水分'一块");
                }
            });
            _steps.Add(new Step
            {
                Slug = "board-tier1", Name = "目标板换成贼窝（档 1），双击同一根能量棒、再双击一瓶铁锈水",
                Look = "目标板右边几块下面：黄字'已饮用铁锈水，生命 -1。'、红字'肠胃不适：命中 -10'；没有'饱食和水分'那一块；饱食、水分的数（1050、1125）只在清单的核对里；目标板窗口和上一张一样大（不跳）",
                Stage = () =>
                {
                    RunSession.DevDenSeen = null;
                    if (!RunSession.DevBoardSelect(Sites.DenId)) return Fail("目标板选不了贼窝");
                    string why;
                    if (!RunSession.DevUseThis(_fBar, out why)) return Fail(why);

                    GameItem r = FBottle(x => WaterHelper.FillWithRustWaterLowEnd(x), -1);
                    if (r == null) return false;
                    if (!RunSession.DevUseThis(r, out why)) return Fail(why);
                    _note = RunSession.DevBoardNeeds();
                    return true;
                },
                Check = () =>
                {
                    Rules.RulesConfig c = RunSession.Config;
                    Rules.Loadout st = RunSession.DevState;
                    int hp = st != null ? (st.Hp < 0 ? c.PlayerMaxHp : st.Hp) : -1;
                    string s = RunSession.DevBoardNeeds();
                    bool ok = st != null && st.Needs != null && st.Needs.Fed == c.FedStart + 250 && st.Needs.Water == c.WaterStart + 750 * c.RustWaterGainPct / 100
                              && st.Needs.Sick && hp == _fHp0 - c.RustHpLoss && s.Contains("肠胃不适：命中 -10");
                    string left = BoardNeedsBlockLeft();
                    bool said = BoardSays("已饮用铁锈水，生命 -" + c.RustHpLoss + "。") && BoardSays("肠胃不适：命中 -" + c.SickHitPenalty);
                    ok = ok && said && left == "";
                    return (ok ? "对" : "不对") + "：" + s + "；生命 " + _fHp0 + " → " + hp + "；目标板上写出两行回应 " + said + (left != "" ? "；" + left : "");
                }
            });
            AddUseShot("use-board", "目标板上双击一瓶甜水：弹小菜单", 200, 200);


            FStep("food-refill", "目标板上一个没登记的空瓶灌满优质水，走关库存、出发的登记：补登、接上双击（不截图，核对写进清单）", () =>
            {
                GameItem b = WSpawn("bottled_water");
                if (b == null) return Fail("瓶装水放不到地面上");
                Rules.Loadout st = RunSession.DevState;
                int w0 = st != null ? st.Items[(int)Rules.ItemKind.Water] : -1;
                bool emptyBefore = !Provisions.IsDrinkable(b);
                bool regBefore = GameBridge.IsRegistered(RunSession.DevCarriedNow, b);
                WaterHelper.FillWithHighQualityWater(b);
                bool drinkable = Provisions.IsDrinkable(b);
                RunSession.DevSyncShelfCarried("开发：关库存、出发的登记");
                bool reg = GameBridge.IsRegistered(RunSession.DevCarriedNow, b), hooked = GameBridge.IsHookedLive(b);
                bool may = b.MayActivateSlotItem(), can = may && b.CanActivateSlotItem();
                int w1 = st != null ? st.Items[(int)Rules.ItemKind.Water] : -1;

                GameItem pill = WSpawn("caffeine_pill");
                bool pillReg = false, pillHook = false;
                if (pill != null)
                {
                    bool pillBefore = GameBridge.IsRegistered(RunSession.DevCarriedNow, pill);
                    RunSession.DevSyncShelfCarried("开发：关库存、出发的登记（药片）");
                    pillReg = !pillBefore && GameBridge.IsRegistered(RunSession.DevCarriedNow, pill);
                    pillHook = GameBridge.IsHookedLive(pill);
                }

                string drinkLabel = RunSession.ConsumeMenuLabel(b);
                _index.AppendLine("    右键菜单的字：瓶装水 '" + drinkLabel + "'");
                bool labels = drinkLabel == Loc.T("nightrun.battle.menu_drink");
                bool ok = emptyBefore && !regBefore && drinkable && reg && hooked && may && can && w1 == w0 + 1 && pillReg && pillHook && labels;
                string line = (ok ? "对" : "不对") + "：灌之前空瓶 " + emptyBefore + "、登记 " + regBefore + "；灌满后能喝 " + drinkable + "，补登 " + reg + "、接上双击 " + hooked
                              + "，原版双击放行 may " + may + " can " + can + "；带着的水 " + w0 + " → " + w1 + " 份；到达后才有的咖啡因药片补登 " + pillReg + "、接上双击 " + pillHook + "；右键菜单的字 '" + drinkLabel + "'";
                _index.AppendLine("    自动核对：" + line);
                ProbeLog.Line("[无人测试] food-refill " + line);
                return ok || Fail("灌满的空瓶没补登上（详见清单）");
            });
            FStep("food-start", "照出发定这一趟的饱食和水分（Needs.Depart，出门前吃喝过的带上）", () =>
            {
                RunSession.DevDepartNeeds();
                Rules.Loadout st = RunSession.DevState;
                if (st == null || st.Needs == null) return Fail("没定出来");
                _fDepFed = st.Needs.Fed;
                _fDepWater = st.Needs.Water;
                _index.AppendLine("    出门：饱食 " + _fDepFed + "，水分 " + _fDepWater + (st.Needs.Sick ? "，肠胃不适" : ""));
                return true;
            });
            ExpEnter("den-clear-1", "饱食和水分");
            _steps.Add(new Step
            {
                Slug = "food-bars", Name = "贼窝清场 1 刚进门：原版地点面板不出现，右栏从屏幕顶上起：回合格、紧接着三行",
                Look = "顶栏只有任务、生命、行动；右上角没有原版'夜行'小窗（无人测试照发布版藏掉）；右栏从屏幕顶上起：顶上一格'第 1 回合'和问号，紧接着饱食、水分、疼痛三行（名字、条、数，下面没有小字），回合格和三行之间没有空出的一段；饱食 875、水分 925、疼痛 0/10；三行下面一块橙色'肠胃不适'小块，再下面是记录",
                Stage = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevReset(); BattleView.DevRedraw(); bool clear; _note = BattleView.DevNeedsPanel + "；" + BattleView.DevRowsVsPanel(out clear); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Rules.RulesConfig c = RunSession.Config;

                    Needs spare = b != null && b.Player.Needs != null ? b.Player.Needs : new Needs();
                    int fed = _fDepFed - spare.RoomFed(c) - spare.RoundFed(c), water = _fDepWater - spare.RoomWater(c);
                    bool clear;
                    string pos = BattleView.DevRowsVsPanel(out clear);
                    string chips = BattleView.DevChipNames;
                    bool sick = b != null && b.Player.Needs != null && b.Player.Needs.Sick;
                    bool ok = b != null && b.Player.Needs != null && b.Player.Needs.Fed == fed && b.Player.Needs.Water == water
                              && BattleView.DevNeedsPanel == "饱食 " + fed + "　水分 " + water + "　疼痛 " + b.Player.Pain + "/" + c.PainMax
                              && clear && chips.Contains("肠胃不适") == sick && !chips.Contains("饥饿") && !chips.Contains("口渴") && !chips.Contains("疼痛");
                    bool hideRule = NightRunMod.ShouldHidePanel(false, false) && !NightRunMod.ShouldHidePanel(true, false) && NightRunMod.ShouldHidePanel(true, true);
                    ok = ok && hideRule && NightRunMod.PanelStubbed;
                    return (ok ? "对" : "不对") + "：小窗藏不藏（发布版藏、开发版留、无人测试藏）" + (hideRule ? "对" : "不对") + "，接的是空物件 " + NightRunMod.PanelStubbed + "；规则里 饱食 " + (b != null && b.Player.Needs != null ? b.Player.Needs.Fed + " 水分 " + b.Player.Needs.Water : "（没有）")
                         + "，右栏写 '" + BattleView.DevNeedsPanel + "'，" + pos + "，小块 '" + chips + "'；预期 饱食 " + fed + "（出门 " + _fDepFed + " - 进房 " + spare.RoomFed(c) + " - 第一回合 " + spare.RoundFed(c) + "）水分 " + water + (sick ? "，有肠胃不适" : "");
                }
            });
            int nFed = 0, nWater = 0, nPain = 0;
            bool nSick = false, nPoison = false, nBleed = false;
            Rules.Intake nIntake = null;
            int nCaff = 0;
            string wantChips = null;
            _steps.Add(new Step
            {
                Slug = "food-chips", Name = "你身上同时挂 11 个状态（开发直接改）：右栏三行下面的状态小块",
                Look = "三行下面一块块填满底色的小长方形，一行放不下换行：会掉血的在前、扣命中的其次、好的最后：红'流血'、红'中毒'、红'剧痛'、红'极度饥饿'、橙'口渴'、橙'肠胃不适'、橙'醉意'、橙'恍惚'、青'镇痛（2 回合）'、青'咖啡因'、青'已瞄准（右手）'；字不出块、块不出栏、不叠在一起；记录的顶跟着往下挪、不被小块压住；你头顶只有已瞄准、流血两个图标",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.Player.Needs == null) return false;
                    Rules.RulesConfig c = RunSession.Config;
                    Unit p = b.Player;
                    nFed = p.Needs.Fed; nWater = p.Needs.Water; nPain = p.Pain; nSick = p.Needs.Sick; nPoison = p.Needs.Poisoned; nBleed = BleedState.Now(p.States);
                    nIntake = p.Intake != null ? p.Intake.Clone() : null; nCaff = p.CaffeineRound;
                    if (p.Intake == null) p.Intake = new Rules.Intake();
                    p.Aimed = true; p.AimedHand = 1;
                    p.States.Put(new BleedState(true, 0));
                    p.Pain = c.PainSevereFrom;
                    p.Needs.Fed = 0;
                    p.Needs.Water = c.ThirstyBelow - 1;
                    p.Needs.Sick = true;
                    p.Needs.Poisoned = true;
                    p.Intake.RoomBooze = 1; p.Intake.LockRounds = 2; p.Intake.LockRoom = false; p.Intake.Daze = 2;
                    p.CaffeineRound = b.Round; p.CaffeineGiven = 1; p.CaffeinePoints = 0;
                    BattleView.DevRedraw();
                    wantChips = "流血　中毒　剧痛　极度饥饿　口渴　肠胃不适　醉意　恍惚　消耗降低（3 间）　镇痛（2 回合）　咖啡因　已瞄准（右手）";
                    _note = "小块：" + BattleView.DevChipNames;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    string chips = BattleView.DevChipNames, head = b != null ? BattleView.DevHeadNames(b.Player) : "";
                    bool ok = chips == wantChips && head == "流血、已瞄准（右手）";
                    return (ok ? "对" : "不对") + "：小块 '" + chips + "'；预期 '" + wantChips + "'；你头顶 '" + head + "'（预期只有已瞄准、流血）";
                }
            });
            string chipTip = null;
            _steps.Add(new Step
            {
                Slug = "food-chip-tip", Name = "同一画面，当作鼠标指着'剧痛'那一块（走真鼠标同一个函数 ChipHover.Show）",
                Look = "'剧痛'那块下面出一个深蓝紫底、青框的说明框：两行：'剧痛（70/100）：命中 -20，每回合行动点 -1。''疼痛每回合减轻 10 点。'；框不出右栏、不被原版面板盖住、字不出框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    chipTip = BattleView.DevChipHover(2);
                    if (chipTip == null) return Fail("右栏没有第 3 块小块");
                    _note = "说明框：" + chipTip;
                    return true;
                },
                Check = () =>
                {
                    Rules.RulesConfig c = RunSession.Config;
                    string want = "剧痛（" + c.PainSevereFrom + "/" + c.PainMax + "）：命中 -" + c.PainSevereHitPenalty + "，每回合行动点 -" + c.PainSevereApLoss + "。\n疼痛每回合减轻 " + c.PainDecay + " 点。";
                    UnityEngine.Vector2 at = TipBox.DevLastAt;
                    bool inside = at.x >= 0f && at.x + TipBox.W <= 320f + 0.5f;
                    bool ok = chipTip == want && TipBox.DevLast == want && inside;
                    return (ok ? "对" : "不对") + "：说明框 '" + TipBox.DevLast + "'，左上角 (" + at.x + ", " + at.y + ")（右栏内左右 0–320）；预期 '" + want + "'";
                }
            });
            FStep("food-chips-back", "收起说明框；你身上的状态复原成上一步之前（不截图）", () =>
            {
                BattleView.DevChipLeave();
                Battle b = Cur();
                if (b == null || b.Player.Needs == null) return false;
                Unit p = b.Player;
                p.Needs.Fed = nFed; p.Needs.Water = nWater; p.Pain = nPain; p.Needs.Sick = nSick; p.Needs.Poisoned = nPoison; if (nBleed) p.States.Put(new Rules.BleedState(true, 0)); else p.States.Drop<Rules.BleedState>();
                p.Aimed = false; p.AimedHand = -1;
                p.Intake = nIntake ?? new Rules.Intake();
                p.CaffeineRound = nCaff; p.CaffeineGiven = 0;
                BattleView.DevRedraw();
                return true;
            });

            Unit hu = null;
            bool hBleed = false; int hPain = 0, hStun = 0; HeldItem hGun = null;
            string headTip = null, painTip = null, lastTip = null;
            _steps.Add(new Step
            {
                Slug = "food-enemy-head", Name = "一个小偷身上挂 4 个状态（开发直接改：流血、剧痛、眩晕、手上一把卡壳的巢火）",
                Look = "他血格那一排的旁边（先右边，右边挨着人或地图边就左边），和血格底边齐平：红血滴、红疼痛折线等，放不全时最后一格换成+N；不压血格、不压人、不压意图图标、不压邻格的人和他的血格",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    hu = null;
                    foreach (Unit u in b.Units) if (!u.IsAlly && u.Body == BodyState.Up && !u.Pest) { hu = u; break; }
                    if (hu == null) return Fail("房间里没有站着的人");
                    hBleed = BleedState.Now(hu.States); hPain = hu.Pain; hStun = hu.StunTurns; hGun = hu.Gun;
                    hu.States.Put(new BleedState(true, 0));
                    hu.Pain = b.Cfg.PainSevereFrom;
                    hu.StunTurns = 2;
                    WeaponSpec g = Enemies.Nestfire(b.Cfg);
                    hu.Gun = HeldItem.Of(g);
                    hu.Gun.Jammed = true;
                    BattleView.DevRedraw();
                    _note = "头顶：" + BattleView.DevHeadNames(hu);
                    return true;
                },
                Check = () =>
                {
                    string names = BattleView.DevHeadNames(hu);

                    bool ok = hu != null && (names == "流血、剧痛、眩晕、卡壳" || names == "流血、剧痛、+2" || names == "流血、剧痛、眩晕、+1");
                    return (ok ? "对" : "不对") + "：头顶 '" + names + "'（预期 '流血、剧痛、眩晕、卡壳'，放不全时末尾并成 '+N'）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "food-enemy-head-tip", Name = "同一个小偷，当作鼠标指着他头顶最后那个'+2'（走真鼠标同一个函数 OnStatusHover）",
                Look = "'+2'上面出说明框，眩晕、卡壳两样各两行：'眩晕：轮到其行动时不行动。''剩余 2 回合。''卡壳：排除之前无法射击。''排除要用掉其一回合。'；框不出地图",
                Stage = () =>
                {
                    if (Cur() == null || hu == null) return false;

                    painTip = BattleView.DevHeadStatusHover(hu, 1);

                    string t3 = BattleView.DevHeadStatusHover(hu, 2);
                    string t4 = BattleView.DevHeadStatusHover(hu, 3);
                    headTip = t3 == null ? null : t4 == null ? t3 : t3 + "\n" + t4;
                    lastTip = t4 ?? t3;
                    _note = "说明框：" + (headTip ?? "（没有第 3 个）");
                    return true;
                },
                Check = () =>
                {
                    RulesConfig c = RunSession.Config;
                    int decay = c.EnemyPainDecay < 0 ? c.PainDecay : c.EnemyPainDecay;
                    string fix = decay > 0 ? Loc.T("nightrun.status.pain_fix", decay) : Loc.T("nightrun.status.pain_fix_none");
                    bool painOk = painTip != null && painTip.Contains(fix);
                    bool ok = painOk && headTip != null && headTip.Contains("眩晕：") && headTip.Contains("卡壳：") && BattleView.DevStatusTip == lastTip;
                    return (ok ? "对" : "不对") + "：+2 的说明 '" + Flat(headTip) + "'；剧痛的说明 '" + Flat(painTip) + "'（应有 '" + fix + "'）";
                }
            });
            FStep("food-enemy-back", "那个小偷复原（不截图）", () =>
            {
                if (hu != null) { if (hBleed) hu.States.Put(new Rules.BleedState(true, 0)); else hu.States.Drop<Rules.BleedState>(); hu.Pain = hPain; hu.StunTurns = hStun; hu.Gun = hGun; }
                BattleView.DevRedraw();
                return true;
            });
            _steps.Add(new Step
            {
                Slug = "food-ghost-tip", Name = "一瓶没验过的幽灵水（标签基础水）的提示框（文字在左上进度框里）",
                Look = "左上进度框里的提示框文字：'水质：基础水（标签），未经检测'，有'若为幽灵水：50% 几率肠胃不适'；不出现'幽灵水（已检测）'这类说出实际水质的话",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    _fGhost = FBottle(b => FGhostMix(b, 300), 9850);
                    if (_fGhost == null) return false;
                    _note = FTip(_fGhost);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(_fGhost);
                    int pur = Provisions.Purity(_fGhost);
                    bool ok = t.Contains("未经检测") && t.Contains("基础水（标签）") && !t.Contains("（已检测）") && Provisions.Grade(_fGhost) == WaterGrade.Ghost;
                    return (ok ? "对" : "不对") + "：实际纯度 " + pur + "（" + Rules.WaterGrades.Name(Provisions.Grade(_fGhost)) + "），标签纯度 " + Provisions.LabelPurity(_fGhost) + "；提示框：" + Flat(t);
                }
            });
            _steps.Add(new Step
            {
                Slug = "food-strip-tip", Name = "原版试纸拖到同一瓶上之后，同一瓶的提示框（文字在左上进度框里）",
                Look = "左上进度框：'水质：幽灵水（已检测）'、'正常补充水分'、'50% 几率肠胃不适'、'肠胃不适：本次夜行命中 -10'，没有'生命 -10'；原版试纸面板已关掉",
                Stage = () =>
                {
                    if (Cur() == null || _fGhost == null) return Fail("没有那瓶幽灵水");
                    if (!FStrip(_fGhost)) return false;
                    _note = FTip(_fGhost);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(_fGhost);
                    bool ok = t.Contains("幽灵水（已检测）") && t.Contains("50% 几率肠胃不适") && !t.Contains("必定肠胃不适") && !t.Contains("生命 -") && !t.Contains("未经检测");
                    return (ok ? "对" : "不对") + "：提示框：" + Flat(t);
                }
            });
            _steps.Add(new Step
            {
                Slug = "food-ghost-edge", Name = "幽灵水最脏的一瓶（纯度正好 9600），试纸验过之后的提示框（文字在左上进度框里）",
                Look = "左上进度框：'水质：幽灵水（已检测）'、'正常补充水分'、'生命 -10'、'必定肠胃不适'；没有'50% 几率'",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    if (_fGhost != null) { _wSpawned.Remove(_fGhost); _fGhost.Destroy(); }
                    _fGhost = FBottle(b => FGhostMix(b, 400), 9850);
                    if (_fGhost == null || !FStrip(_fGhost)) return false;
                    _note = FTip(_fGhost);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(_fGhost);
                    int pur = Provisions.Purity(_fGhost);
                    bool ok = pur == 9600 && t.Contains("幽灵水（已检测）") && t.Contains("必定肠胃不适") && t.Contains("生命 -10") && !t.Contains("50% 几率") && !t.Contains("未经检测");
                    return (ok ? "对" : "不对") + "：实际纯度 " + pur + "；提示框：" + Flat(t);
                }
            });

            GameItem scanBase = null, chemBase = null, scanMix = null;
            W("food-scan512", "两瓶标签优质水的基础水：一瓶用水质扫描仪、一瓶用成分光谱仪扫", 3f, () =>
            {
                scanBase = FBottle(b => WaterHelper.AddWater(b, 2, -1, true, 9810, 9890), 9950);
                chemBase = FBottle(b => WaterHelper.AddWater(b, 2, -1, true, 9810, 9890), 9950);
                if (scanBase == null || chemBase == null) return false;
                GameItem aq = WSpawn("aquascan");
                if (aq == null) return Fail("扫描仪放不到地面上");
                aq.Target(scanBase);
                ProbeLog.Line("[饮水512] 扫描仪面板开着时：" + WTagStr(scanBase, "LAST_SCAN_RESULT_TAG"));
                if (WaterScannerUIManager.Instance != null) WaterScannerUIManager.Instance.Close();
                ProbeLog.Line("[饮水512] 扫描仪面板关掉后：" + WTagStr(scanBase, "LAST_SCAN_RESULT_TAG"));
                GameItem chem = WSpawn("chem_scanner");
                if (chem == null) return Fail("光谱仪放不到地面上");
                ProbeLog.Line("[饮水512] 光谱仪 CanTarget=" + chem.CanTarget(chemBase));
                chem.Target(chemBase);
                Drugs.NoteScanner();
                if (ChemScannerUIManager.Instance != null) ChemScannerUIManager.Instance.Close();

                scanMix = WSpawn("bottled_water");
                if (scanMix == null) return Fail("瓶装水放不到地面上");
                WaterHelper.AddLiquid(scanMix, "alcohol", 100000);
                WaterHelper.AddWater(scanMix, 2, 400000, true, 9810, 9890);
                RunSession.DevRegister(scanMix);
                aq.Target(scanMix);
                if (WaterScannerUIManager.Instance != null) WaterScannerUIManager.Instance.Close();
                return true;
            });
            _steps.Add(new Step
            {
                Slug = "food-scan512-mix", Name = "水质扫描仪扫过的掺酒瓶子：提示框，倒掉一些之后再看",
                Look = "写扫过的效果，没有'成分未经检测'",
                Stage = () => { if (scanMix == null) return Fail("没有那瓶"); _note = FTip(scanMix); return true; },
                Check = () =>
                {
                    string seen = Loc.T("nightrun.drug.liquid_scanned"), unseen = Loc.T("nightrun.drug.liquid_unscanned");
                    string a = GameBridge.DevTooltipText(scanMix);
                    WaterHelper.RemoveMl(scanMix, 100);
                    string b = GameBridge.DevTooltipText(scanMix);
                    bool ok = a.Contains(seen) && !a.Contains(unseen) && b.Contains(seen) && !b.Contains(unseen);
                    return (ok ? "对" : "不对") + "：扣量前 " + Flat(a) + "｜扣 100 毫升后 " + Flat(b);
                }
            });
            _steps.Add(new Step
            {
                Slug = "food-scan512-tip", Name = "扫过 3 秒后两瓶的提示框",
                Look = "两瓶都写'基础水（已检测）'，没有'未经检测'和'若为幽灵水'",
                Stage = () => { if (chemBase == null) return Fail("没有那两瓶"); _note = FTip(chemBase); return true; },
                Check = () =>
                {
                    string a = GameBridge.DevTooltipText(scanBase), c = GameBridge.DevTooltipText(chemBase);
                    bool ok = a.Contains("（已检测）") && !a.Contains("未经检测") && c.Contains("（已检测）") && !c.Contains("未经检测");
                    return (ok ? "对" : "不对") + "：扫描仪那瓶 LAST_SCAN='" + WTagStr(scanBase, "LAST_SCAN_RESULT_TAG") + "' 纯度 " + Provisions.Purity(scanBase) + "，提示框：" + Flat(a)
                         + "｜光谱仪那瓶提示框：" + Flat(c);
                }
            });
            int apBefore = 0;
            _steps.Add(new Step
            {
                Slug = "food-gutter", Name = "房间里双击一瓶沟渠水（照双击的同一条路）",
                Look = "右边状态多了'中毒'（红字）和'肠胃不适'，生命少了 10（看板 307 起沟渠水三样都有）；记录里'饮用沟渠水 N 毫升：水分未增加。'和'中毒：本次夜行每进入一个房间，生命 -1。'；右栏水分还是 925；行动少了 1 格",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;

                    GameItem g = FBottle(x => WaterHelper.AddWater(x, 5, -1, true, 3500, 8000), -1);
                    if (g == null) return false;
                    apBefore = b.Player.AP;
                    string why;
                    if (!RunSession.DevUseThis(g, out why)) return Fail(why);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    _note = BattleView.DevTags;
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Rules.RulesConfig c = RunSession.Config;
                    bool ok = b != null && b.Player.Needs.Poisoned && b.Player.Needs.Water == _fDepWater - b.Player.Needs.RoomWater(c) && b.Player.AP == apBefore - c.CostOther
                              && BattleView.DevTags.Contains("中毒") && BattleView.DevLogHas("饮用沟渠水");
                    return (ok ? "对" : "不对") + "：中毒 " + (b != null && b.Player.Needs.Poisoned) + "，水分 " + (b != null ? b.Player.Needs.Water.ToString() : "?") + "，行动点 " + apBefore + " → " + (b != null ? b.Player.AP.ToString() : "?")
                         + "，状态行 '" + BattleView.DevTags + "'";
                }
            });
            int fedBefore = 0, kcal = 0;
            GameItem bar = null;
            _steps.Add(new Step
            {
                Slug = "food-eat", Name = "房间里双击一根轻食能量棒",
                Look = "右栏饱食比上一张多了这根的千卡（日志里写了多少）；记录里'食用食物：饱食 +N。'；地面上少了一根能量棒",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    bar = WSpawn("li_eat_snackbar");
                    if (bar == null) return Fail("能量棒放不到地面上");
                    RunSession.DevRegister(bar);
                    kcal = Provisions.Kcal(bar);
                    fedBefore = b.Player.Needs.Fed;
                    string why;
                    if (!RunSession.DevUseThis(bar, out why)) return Fail(why);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    _note = BattleView.DevNeedsBar + "（能量棒 " + kcal + " 千卡）";
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    bool gone = EmporiumEntry.Instance != null && !EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(bar);
                    bool ok = b != null && kcal > 0 && b.Player.Needs.Fed == fedBefore + kcal && gone && BattleView.DevNeedsBar.StartsWith("饱食 " + b.Player.Needs.Fed);
                    return (ok ? "对" : "不对") + "：饱食 " + fedBefore + " → " + (b != null ? b.Player.Needs.Fed.ToString() : "?") + "（+" + kcal + " 千卡），能量棒" + (gone ? "已销毁" : "还在") + "，右栏 '" + BattleView.DevNeedsBar + "'";
                }
            });

            FStep("food-busy", "房间里走一格，趁走路动画还在播双击一根能量棒：不吃，提示行写'动画播放中，现在无法食用。'；播完后提示行换回来（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null) return false;
                BattleView.DevSettle();
                b.Player.AP = RunSession.Config.ActionPoints;
                List<Pos> reach = b.ReachableCells(b.MoveCellsOf(b.Player));
                if (reach.Count == 0) return Fail("没有能走的格子");
                GameItem busyBar = WSpawn("li_eat_snackbar");
                if (busyBar == null) return Fail("能量棒放不到地面上");
                RunSession.DevRegister(busyBar);

                string eatLabel = RunSession.ConsumeMenuLabel(busyBar);
                _index.AppendLine("    右键菜单的字：能量棒 '" + eatLabel + "'");
                if (eatLabel != Loc.T("nightrun.battle.menu_eat")) return Fail("能量棒右键菜单的字是 '" + eatLabel + "'");
                int fed0 = b.Player.Needs.Fed;
                if (!BattleView.DevDo(BattleAction.Move(reach[0]))) return Fail("走不了 (" + reach[0].X + "," + reach[0].Y + ")：" + BattleView.DevFailWhy(BattleAction.Move(reach[0])));
                bool playing = BattleView.DevPlaying;
                string why;
                bool used = RunSession.DevUseThis(busyBar, out why);
                string during = BattleView.DevHintLine;
                int fedDuring = b.Player.Needs.Fed;
                bool still = EmporiumEntry.Instance != null && EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(busyBar);
                BattleView.DevSettle();
                string after = BattleView.DevHintLine;
                bool ok = playing && fedDuring == fed0 && still && during == "动画播放中，现在无法食用。" && !after.Contains("动画播放中");
                _index.AppendLine("    " + (ok ? "对" : "不对") + "：走一格后在播 " + playing + "；双击（接上了 " + used + "）后饱食 " + fed0 + " → " + fedDuring
                    + "，能量棒" + (still ? "还在" : "没了") + "；播放中提示行 '" + during + "'；播完后 '" + after + "'");
                if (!ok) return Fail("动画播放中双击能量棒：在播 " + playing + "，饱食 " + fed0 + " → " + fedDuring + "，能量棒" + (still ? "还在" : "没了") + "，提示行 '" + during + "'，播完 '" + after + "'");
                return true;
            });
            AddUseShot("use-room", "房间里双击一瓶甜水（水满、饱食差一点）：弹小菜单，标题带行动点", 200, 0);

            FStep("food-settle", "分了胜负、动画还在播时依次双击绷带、能量棒、手上的枪、弹壳：都不用，提示行写是动画在播，路线图不提前开（不截图）", () =>
            {
                Battle b = Cur();
                Rules.Loadout st = RunSession.DevState;
                if (b == null || st == null) return false;
                BattleView.DevSettle();
                GameItem roll = WSpawn("bandage_item"), bar = WSpawn("li_eat_snackbar");
                if (roll == null || bar == null) return Fail("绷带或能量棒放不到地面上");
                RunSession.DevRegister(roll);
                RunSession.DevRegister(bar);

                GameItem pistol = WSpawn("handmade_pistol"), heldWas = GearWindow.ItemIn(0);
                if (pistol == null) return Fail("枪放不到地面上");
                RunSession.DevRegister(pistol);
                if (heldWas != null) GameBridge.DevToGround(heldWas, pistol);
                if (!GearWindow.PutInSlot(0, pistol)) return Fail("枪放不进左手：" + BattleView.DevHintLine);

                GameItem coat = WSpawn(ArmorDefs.Vest), slab = WSpawn(ArmorDefs.PlateStandard);
                if (coat == null || slab == null) return Fail("背心或板放不到地面上");
                List<GameInventory> plateSlots = GearWindow.PlateInventories(coat);
                if (plateSlots.Count == 0) return Fail("背心没有板槽");
                plateSlots[0].TryAcceptAll(slab);
                GearWindow.AttachVestGuard(coat);
                int armorAt = GearWindow.ItemIn(GearWindow.FirstArmorSlot) == null ? GearWindow.FirstArmorSlot : GearWindow.FirstArmorSlot + 1;
                GearWindow.DevForce = true;
                bool wore = GearWindow.PutInSlot(armorAt, coat);
                GearWindow.DevForce = false;
                if (!wore || GearWindow.PlateOfVest(coat) != slab) return Fail("背心穿不上或板没插进去：" + BattleView.DevHintLine);
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;

                Teleport(b, b.Entry);
                b.Player.AP = RunSession.Config.ActionPoints;
                Pos by = b.ReachableCells(b.MoveCellsOf(b.Player)).FirstOrDefault(c => b.Grid.Adjacent(c, b.Entry));
                Teleport(b, by);
                if (!BattleView.DevDo(BattleAction.Move(b.Entry))) return Fail("走不回入口：" + BattleView.DevFailWhy(BattleAction.Move(b.Entry)));
                b.Apply(BattleAction.Leave());
                if (!BattleView.DevPlaying || !b.IsOver) return Fail("摆不出来：在播 " + BattleView.DevPlaying + "，分了胜负 " + b.IsOver);
                int hpWas = st.Hp;
                st.Hp = 40;
                var bad = new StringBuilder();
                System.Action<string, GameItem, string> dbl = (what, it, key) =>
                {
                    string why;
                    if (it != null && !RunSession.DevUseThis(it, out why)) { bad.Append(what + "：" + why + "；"); return; }
                    if (it == null) RunSession.UseCasing();
                    string hint = BattleView.DevHintLine;
                    if (hint != Loc.T(key)) bad.Append(what + "：提示行 '" + hint + "'；");
                    if (RouteView.IsOpen) { bad.Append(what + "：路线图提前开了；"); }
                    bool gone = it != null && it != pistol && !GAlive(it);
                    if (gone) bad.Append(what + "：东西扣掉了；");
                };
                dbl("枪", pistol, "nightrun.battle.busy_use");
                dbl("绷带", roll, "nightrun.battle.busy_use");
                dbl("能量棒", bar, "nightrun.battle.busy_eat");
                dbl("弹壳", null, "nightrun.battle.busy_use");

                GameItem cloth = WSpawn(LiningRepair.FabricId), vest = WSpawn(GearWindow.ArmorId);
                if (cloth == null || vest == null) return Fail("织物或衬垫放不到地面上");
                GameBridge.SetArmorNow(vest, 0);
                string dropped = DragRules.Finish(DragRules.Capture(cloth, vest));
                if (dropped != "动画在播，不做" || GameBridge.ArmorNow(vest, RunSession.Config) != 0) bad.Append("衬垫修理：" + dropped + "，耐久 " + GameBridge.ArmorNow(vest, RunSession.Config) + "；");
                if (coat.MayRemove()) bad.Append("装备窗口：这几秒还能把身上的背心拿下来；");
                if (slab.MayRemove()) bad.Append("装备窗口：这几秒还能把背心里的板拿出来；");
                if (pistol.MayRemove()) bad.Append("装备窗口：这几秒还能把手上的枪拿下来；");
                st.Hp = hpWas;
                RunSession.DevAbandonRoom();
                BattleView.DevSettle();
                GameBridge.DevToGround(pistol);
                string put;
                if (heldWas != null) GearWindow.DevPut(0, heldWas, out put);
                GameBridge.DevToGround(coat);
                foreach (GameItem it in new[] { roll, bar, pistol, cloth, vest, slab, coat })
                    if (GAlive(it)) { RunSession.DevCarried.Forget(it); it.Destroy(); }
                _index.AppendLine("    " + (bad.Length == 0 ? "对" : "不对：" + bad));
                return bad.Length == 0 || Fail(bad.ToString());
            });
            _steps.Add(new Step
            {
                Slug = "food-route", Name = "丢下这间房回到路线图，房间之间喝一瓶铁锈水、饱食压到 350（开发改的）",
                Look = "路线图窗口是战斗画面的配色（深底、青框）：左边地点图、路线图，左边状态栏本趟收益、地点图（原大小）、生命、'本次未投保。'，没有'疼痛: 0　饱食: 350'那行字；窗口外右边那一栏（和战斗右栏同一个位置）顶上'贼窝　未投保'，饱食 350、水分、疼痛三根条在原版面板下面，状态小块橙'饥饿'、橙'肠胃不适'，记录里'已饮用铁锈水 N 毫升：水分 +M，生命 -1。肠胃不适：……'；左边没有'疼痛: 0　饱食: 350'那行字和红字状态行；底板没压住装备、地面窗口",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null || st.Needs == null) return Fail("房间之间没有饱食和水分");
                    st.Needs.Fed = 350;
                    RunSession.DevShowRoute();
                    GameItem r = FBottle(x => WaterHelper.FillWithRustWater(x), -1);
                    if (r == null) return false;
                    string why;
                    if (!RunSession.DevUseThis(r, out why)) return Fail(why);
                    _note = RunSession.DevNeedsLine();
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    string line = RunSession.DevNeedsLine();
                    string chips = RunSession.DevRouteChips;
                    bool ok = st != null && st.Needs.Sick && line.Contains("饥饿、肠胃不适：命中 -20") && RunSession.DevNote.StartsWith("已饮用铁锈水")
                              && chips.Contains("饥饿") && chips.Contains("肠胃不适") && RouteView.DevLog.Contains("已饮用铁锈水");
                    float battleTop = BattleView.DevLastSideTop;
                    bool clear;
                    string pos = RouteView.DevSideVsPanel(out clear);
                    bool same = battleTop > 0f && System.Math.Abs(BattleView.DevLastSideTop - battleTop) < 0.5f;
                    ok = ok && clear && same;
                    return (ok ? "对" : "不对") + "：" + line + "；小块 '" + chips + "'；记录 '" + RouteView.DevLog + "'；" + pos + "（战斗右栏外框顶 " + battleTop.ToString("0") + "，两边" + (same ? "一致" : "不一致") + "）；" + RouteView.DevLayout;
                }
            });

            bool rBleed = false, rPoison = false, rLight = false; int rPain = 0, rWater = 0; Rules.Intake rIntake = null;
            string rWant = null, rTip = null;
            _steps.Add(new Step
            {
                Slug = "food-route-chips", Name = "路线图上你身上挂 10 个状态（开发直接改）",
                Look = "右栏三根条下面一块块小块：红'流血'、红'脱水'、红'中毒'、红'剧痛'、橙'饥饿'、橙'肠胃不适'、橙'醉意'、橙'恍惚'、橙'轻伤'、青'镇痛'，换行整齐、不出栏；记录挪到小块下面",
                Stage = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null || st.Needs == null) return Fail("房间之间没有饱食和水分");
                    Rules.RulesConfig c = RunSession.Config;
                    rBleed = BleedState.Now(st.States); rPoison = st.Needs.Poisoned; rLight = st.LightInjury; rPain = st.Pain; rWater = st.Needs.Water;
                    rIntake = st.Intake != null ? st.Intake.Clone() : new Rules.Intake();
                    if (st.Intake == null) st.Intake = new Rules.Intake();
                    st.States.Put(new BleedState(true, 0)); st.Pain = c.PainSevereFrom; st.Needs.Water = 0; st.Needs.Sick = true; st.Needs.Poisoned = true; st.LightInjury = true;
                    st.Intake.NextBooze = 1; st.Intake.NextLockRoom = true; st.Intake.NextDaze = 2;
                    RunSession.DevShowRoute();
                    rWant = "流血　脱水　中毒　剧痛　饥饿　肠胃不适　醉意　恍惚　轻伤　消耗降低（3 间）　镇痛";
                    _note = "小块：" + RunSession.DevRouteChips;
                    return true;
                },
                Check = () =>
                {
                    string chips = RunSession.DevRouteChips;
                    bool ok = chips == rWant;
                    return (ok ? "对" : "不对") + "：小块 '" + chips + "'；预期 '" + rWant + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "food-route-chip-tip", Name = "同一画面，当作鼠标指着'脱水'那一块（走真鼠标同一个函数 ChipHover.Show）",
                Look = "'脱水'下面出说明框，第一行'脱水（水分 0）：命中 -20，每进入一个房间生命 -1。'，只有这一行（2026-11-19 删了'饮水以解除……'），框不出右栏",
                Stage = () =>
                {
                    rTip = RouteView.DevChipHover(1);
                    _note = "说明框：" + (rTip ?? "（没有第 2 块）");
                    return rTip != null || Fail("右栏没有第 2 块");
                },
                Check = () =>
                {
                    UnityEngine.Vector2 at = TipBox.DevLastAt;
                    bool ok = rTip != null && rTip.StartsWith("脱水（水分 0）") && TipBox.DevLast == rTip && at.x >= 0f && at.x + TipBox.W <= 320.5f;
                    return (ok ? "对" : "不对") + "：说明框 '" + rTip + "'，左上角 (" + at.x + ", " + at.y + ")（右栏内左右 0–320）";
                }
            });
            FStep("food-route-back", "路线图上的状态复原（肠胃不适留着给下一步治；不截图）", () =>
            {
                Rules.Loadout st = RunSession.DevState;
                if (st == null || st.Needs == null) return false;
                if (rBleed) st.States.Put(new Rules.BleedState(true, 0)); else st.States.Drop<Rules.BleedState>(); st.Pain = rPain; st.Needs.Water = rWater; st.Needs.Poisoned = rPoison; st.LightInjury = rLight; st.Intake = rIntake;
                RunSession.DevShowRoute();
                return true;
            });
            FStep("food-cure", "房间之间双击噬菌霉素片：肠胃不适治好（不截图，核对写进清单）", () =>
            {
                GameItem p = WSpawn("phagimycin_pill");
                if (p == null) return Fail("药片放不到地面上");
                RunSession.DevRegister(p);
                string why;
                if (!RunSession.DevUseThis(p, out why)) return Fail(why);
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.Needs != null && !st.Needs.Sick;
                _index.AppendLine("    自动核对：" + (ok ? "对" : "不对") + "：肠胃不适 " + (st != null && st.Needs != null && st.Needs.Sick) + "；右栏提示 '" + RunSession.DevNote + "'；" + RunSession.DevNeedsLine());
                ProbeLog.Line("[无人测试] food-cure 自动核对：" + (ok ? "对" : "不对") + "，" + RunSession.DevNeedsLine());
                return true;
            });


            FStep("food-split", "一叠能量饮料、一叠能量棒各拆出一份，双击拆出来的那份（不截图，核对写进清单）", () =>
            {
                Rules.Loadout st = RunSession.DevState;
                if (st == null || st.Needs == null) return Fail("房间之间没有饱食和水分");
                EmporiumEntry store = EmporiumEntry.Instance;
                if (store == null || store.afterhourInventory == null) return Fail("没有外出的地面");
                bool allOk = true;
                foreach (string id in new[] { "energy_drink", "li_eat_snackbar" })
                {
                    st.Needs.Water = 300; st.Needs.Fed = 300;
                    GameItem a = WSpawn(id);
                    if (a == null) { allOk = false; _index.AppendLine("    " + id + "：放不到地面上"); continue; }
                    a.SetUnitCount(2);
                    RunSession.DevRegister(a);
                    bool hookA = GameBridge.IsHookedLive(a);
                    GameItem b = a.GetSplitItem(1);
                    if (b == null || b == a) { allOk = false; _index.AppendLine("    " + id + "：拆不出（GetSplitItem 返回 " + (b == null ? "空" : "同一件") + "，原有 " + a.unitCount + "）"); continue; }
                    _wSpawned.Add(b);
                    bool down = GameBridge.DevToGround(b, a);
                    bool apart = b.parentInventory != null && b.unitCount > 0 && a.unitCount == 1;
                    bool hookB = GameBridge.IsHookedLive(b);
                    int w0 = st.Needs.Water, f0 = st.Needs.Fed;
                    bool may = b.MayActivateSlotItem(), can = may && b.CanActivateSlotItem();
                    if (may && can) b.ActivateSlotItem();
                    bool used = st.Needs.Water != w0 || st.Needs.Fed != f0;
                    bool ok = apart && used;
                    allOk &= ok;
                    string line = id + "：" + (ok ? "对" : "不对") + "：原来那叠接上双击 " + hookA + "，拆出来的单放着 " + apart + "（放到地面 " + down + "）、接上双击 " + hookB
                                  + "；双击放行 may " + may + " can " + can + "；水分 " + w0 + " → " + st.Needs.Water + "，饱食 " + f0 + " → " + st.Needs.Fed + "；右栏提示 '" + RunSession.DevNote + "'";
                    _index.AppendLine("    自动核对：" + line);
                    ProbeLog.Line("[无人测试] food-split " + line);
                }
                return allOk || Fail("拆出来的那份双击没吃喝（详见清单）");
            });


            GameItem lBottle = null, lAmmo = null;
            int lAmmo0 = 0, lWater0 = 0;
            _steps.Add(new Step
            {
                Slug = "food-loose", Name = "路线图上一个空瓶灌满、一件没登记的 12 号弹放到地面，等 1 秒（不截图）", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null) return Fail("没有这一趟的状态");
                    lAmmo0 = 0; foreach (int v in st.Ammo.Values) lAmmo0 += v;
                    lWater0 = st.Items[(int)Rules.ItemKind.Water];
                    lBottle = WSpawn("bottled_water");
                    if (lBottle == null) return Fail("瓶装水放不到地面上");
                    WaterHelper.FillWithHighQualityWater(lBottle);
                    lAmmo = WSpawn(SellerStock.Ammo12);
                    if (lAmmo == null) return Fail("12 号弹放不到地面上");
                    return true;
                }
            });
            FStep("food-loose-check", "等过 1 秒：灌满的瓶子、12 号弹都补登上（不截图，核对写进清单）", () =>
            {
                Rules.Loadout st = RunSession.DevState;
                if (st == null) return Fail("没有这一趟的状态");
                int ammo1 = 0; foreach (int v in st.Ammo.Values) ammo1 += v;
                int water1 = st.Items[(int)Rules.ItemKind.Water];
                bool bReg = GameBridge.IsRegistered(RunSession.DevCarriedNow, lBottle), bHook = GameBridge.IsHookedLive(lBottle);
                bool may = lBottle != null && lBottle.MayActivateSlotItem();
                bool aReg = GameBridge.IsRegistered(RunSession.DevCarriedNow, lAmmo);
                bool ok = bReg && bHook && may && water1 == lWater0 + 1 && aReg && ammo1 > lAmmo0;
                string line = (ok ? "对" : "不对") + "：瓶子补登 " + bReg + "、接上双击 " + bHook + "、原版双击放行 " + may + "，带着的水 " + lWater0 + " → " + water1
                              + " 份；12 号弹补登 " + aReg + "，备弹合计 " + lAmmo0 + " → " + ammo1 + " 发";
                _index.AppendLine("    自动核对：" + line);
                ProbeLog.Line("[无人测试] food-loose " + line);
                return ok || Fail("出发后冒出来的没补登上（详见清单）");
            });
            FStep("food-cleanup", "销毁这一组生成的东西", () =>
            {
                int n = WDestroySpawned("饮水");
                _index.AppendLine("    清理：销毁了 " + n + " 件");
                return true;
            });
        }


        private static void FStep(string slug, string name, Func<bool> act)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = false,
                Stage = () =>
                {
                    bool ok = false;
                    _index.AppendLine("—— " + name + " ——");
                    ProbeLog.Try("饱食：" + name, () => ok = act());
                    return ok;
                }
            });
        }


        private static GameItem FBottle(Action<GameItem> fill, int label)
        {
            GameItem b = WSpawn("bottled_water");
            if (b == null) { Fail("瓶装水放不到地面上"); return null; }
            fill(b);
            if (label >= 0) WaterFeatureHelper.SetPresumedPurity(b, label);
            RunSession.DevRegister(b);
            ProbeLog.Line("[饮水] 放了一瓶：" + WDump(b) + "；能喝=" + Provisions.IsDrinkable(b));
            if (!Provisions.IsDrinkable(b)) { Fail("这瓶不算能喝的水（Provisions.Classify）"); return null; }
            return b;
        }






        private static void FGhostMix(GameItem b, int dirtBp)
        {
            const int Full = 750000;
            int dirt = Full / 10000 * dirtBp;
            WaterHelper.EmptyContainer(b);
            WaterHelper.AddLiquid(b, "microbe", dirt * 15 / 100);
            WaterHelper.AddLiquid(b, "chemical_contaminant", dirt * 30 / 100);
            WaterHelper.AddLiquid(b, "heavy_metal", dirt * 10 / 100);
            WaterHelper.AddLiquid(b, "mineral", dirt * 45 / 100);
            WaterHelper.AddWater(b, 0, Full - dirt, true, 10000, 10000);
        }


        private static bool FStrip(GameItem b)
        {
            GameItem s = WSpawn("water_test_strip");
            if (s == null) return Fail("试纸放不到地面上");
            s.Target(b);
            if (WaterStripUIManager.Instance != null && WaterStripUIManager.Instance.panel != null && WaterStripUIManager.Instance.panel.activeSelf) WaterStripUIManager.Instance.Close();
            ProbeLog.Line("[饮水] 试纸 Target 之后：试纸 ASSOCIATED_ITEM_ID " + WTag(s, "ASSOCIATED_ITEM_ID") + "，TEST_WATER_QUALITY " + WTag(s, "TEST_WATER_QUALITY") + "；水瓶 uniqueId " + b.uniqueId);
            return true;
        }


        private static string FTip(GameItem item)
        {
            string t = GameBridge.DevTooltipText(item);
            int i = t.IndexOf("[夜行]");
            return (i >= 0 ? t.Substring(i) : t).Replace("\r", "");
        }

        private static string Flat(string t) { return (t ?? "").Replace("\r", "").Replace("\n", " / "); }
    }
}

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static Needs HNeeds()
        {
            Battle b = RunSession.Current;
            if (b != null && !b.IsOver && b.Player != null) return b.Player.Needs;
            Rules.Loadout st = RunSession.DevState;
            return st != null ? st.Needs : null;
        }

        private static int HHp()
        {
            Battle b = RunSession.Current;
            if (b != null && !b.IsOver && b.Player != null) return b.Player.Hp;
            Rules.Loadout st = RunSession.DevState;
            return st == null ? -1 : st.Hp < 0 ? RunSession.Config.PlayerMaxHp : st.Hp;
        }


        private static GameItem HBottle(int pureUl, params object[] parts)
        {
            GameItem b = WSpawn("bottled_water");
            if (b == null) { Fail("瓶装水放不到地面上"); return null; }
            WaterHelper.EmptyContainer(b);
            for (int i = 0; i + 1 < parts.Length; i += 2) WaterHelper.AddLiquid(b, (string)parts[i], (int)parts[i + 1]);
            if (pureUl > 0) WaterHelper.AddWater(b, 0, pureUl);
            RunSession.DevRegister(b);
            string others;
            ProbeLog.Line("[饮水] 放了一瓶：" + WDump(b) + "；分类 " + Provisions.Classify(b, out others) + "（" + others + "）");
            return b;
        }

        private static bool _hSick0, _hPoison0;
        private static int _hWater0, _hHp0;


        private static bool HPrep()
        {
            Needs n = HNeeds();
            if (n == null) return Fail("这里没有饱食和水分");
            _hSick0 = n.Sick; _hPoison0 = n.Poisoned; _hWater0 = n.Water;
            n.Water = 300; n.Sick = false; n.Poisoned = false;
            _hHp0 = HHp();
            return true;
        }

        private static void HRestore()
        {
            Needs n = HNeeds();
            if (n == null) return;
            n.Sick = _hSick0; n.Poisoned = _hPoison0; n.Water = _hWater0;
        }

        private static void AddHarmSteps()
        {
            GameItem juice = null, dirty = null, caffeine = null;
            FStep("harm-juice", "果汁掺纯水（水那部分 97.1% 幽灵水，旧算法一半概率肠胃不适）：提示框写'可能肠胃不适'，喝下去补水、不肠胃不适、不中毒、不掉血", () =>
            {
                juice = HBottle(300000, "sugar", 80000, "plant_matter", 40000, "organic_waste", 6000, "mineral", 3000);
                if (juice == null) return false;
                string others;
                if (Provisions.Classify(juice, out others) != DrinkKind.Mixed) return Fail("这瓶没算成混合液：" + Provisions.Classify(juice, out others));
                Mixture m = Drugs.Composition(juice);
                string tip = GameBridge.DevTooltipText(juice);
                if (!HPrep()) return false;
                string why;
                if (!RunSession.DevUseThis(juice, out why)) { HRestore(); return Fail(why); }
                BattleView.DevSettle();
                Needs n = HNeeds();
                int hp = HHp();
                bool ok = m.WaterGrade == WaterGrade.Ghost && tip.Contains("可能肠胃不适") && n != null && n.Water > 300 && !n.Sick && !n.Poisoned && hp == _hHp0;
                string line = (ok ? "对" : "不对") + "：水那部分 " + m.WaterPurity + "（" + Rules.WaterGrades.Name(m.WaterGrade) + "），微生物 " + Harm.Of(m).MicrobeBp + "‱；喝后水分 300 → " + (n != null ? n.Water.ToString() : "?")
                              + "，肠胃不适 " + (n != null && n.Sick) + "，中毒 " + (n != null && n.Poisoned) + "，生命 " + _hHp0 + " → " + hp + "；提示框：" + Flat(tip);
                _index.AppendLine("    自动核对：" + line);
                ProbeLog.Line("[无人测试] harm-juice " + line);
                HRestore();
                return ok || Fail("果汁掺纯水的后果不对（详见清单）");
            });
            FStep("harm-dirty", "果汁掺带菌的水（微生物约 1.6%）：喝下去必定肠胃不适、不中毒、不掉血", () =>
            {
                dirty = HBottle(400000, "sugar", 80000, "microbe", 8000);
                if (dirty == null) return false;
                Harm h = Harm.Of(Drugs.Composition(dirty));
                if (!HPrep()) return false;
                string why;
                if (!RunSession.DevUseThis(dirty, out why)) { HRestore(); return Fail(why); }
                BattleView.DevSettle();
                Needs n = HNeeds();
                int hp = HHp();
                bool ok = h.SickChance(RunSession.Config) == 100 && n != null && n.Sick && !n.Poisoned && hp == _hHp0;
                string line = (ok ? "对" : "不对") + "：微生物 " + h.MicrobeBp + "‱（几率 " + h.SickChance(RunSession.Config) + "%）；喝后肠胃不适 " + (n != null && n.Sick)
                              + "，中毒 " + (n != null && n.Poisoned) + "，生命 " + _hHp0 + " → " + hp;
                _index.AppendLine("    自动核对：" + line);
                ProbeLog.Line("[无人测试] harm-dirty " + line);
                HRestore();
                return ok || Fail("掺带菌水的后果不对（详见清单）");
            });
            FStep("harm-bag", "打开背包，让地面上的瓶子看得见", () =>
            {
                string tog;
                if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                return true;
            });
            _steps.Add(new Step
            {
                Slug = "harm-caffeine", Name = "100% 咖啡因的瓶子扫过光谱仪（看板 433），弹它的提示框",
                Look = "提示框写'补水：无不良反应'；房间外另写'咖啡因仅在房间内生效'和房间内超量掉血",
                Stage = () =>
                {
                    caffeine = HBottle(0, "caffeine", 50000);
                    if (caffeine == null) return false;
                    Drugs.DevMarkScanned(caffeine);

                    GameItemElement el = caffeine as GameItemElement;
                    if (el == null || OverlayHandler.current == null) return Fail("弹不出提示框");
                    ItemTooltipHandler h = ItemTooltipHandler.current;
                    if (h != null) h.Disable();
                    UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
                    UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
                    OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60);
                    _prTipItem = caffeine;
                    _prTipKeep = true;
                    _prTipHidden = 0;
                    if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
                    F21Keep(_token, at, tr, el);
                    return true;
                },
                Check = () =>
                {
                    string tip = GameBridge.DevTooltipText(caffeine);
                    bool inRoom = RunSession.Current != null && !RunSession.Current.IsOver;
                    bool ok = tip.Contains("补水：无不良反应") && tip.Contains("超过安全剂量") && tip.Contains("咖啡因仅在房间内生效") != inRoom;
                    return (ok ? "对" : "不对") + "：在房间里 " + inRoom + "；提示框：" + Flat(tip);
                }
            });
            FStep("harm-cleanup","销毁这两步生成的东西", () =>
            {
                int n = WDestroySpawned("饮水");
                _index.AppendLine("    清理：销毁了 " + n + " 件");
                return true;
            });
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static string _zcTip;
        private static GameItem _zcItem;
        private static int _zcAp, _zcFed;

        private static void AddZeroChewSteps()
        {
            FStep("zc-needs", "开一份饱食和水分（进房间前；靶场不经过目标板的出发）", () => { RunSession.DevStartNeeds(); return true; });
            ExpEnter("range-half", "一板零嚼");
            _steps.Add(new Step
            {
                Slug = "zc-hungry", Name = "吞之前：饱食压到饥饿档（300），右手换巢火，选中 (9,4) 的木人",
                Look = "右栏小块里有橙色'饥饿'；(9,4) 木人头上命中牌子下面灰字有'饥饿 -10'（对照用）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Needs == null) return Fail("房间里没有饱食和水分（DevStartNeeds 没生效）");
                    BattleView.DevReset();
                    b.Player.Pain = 0;
                    b.Player.Needs.Fed = b.Cfg.HungryBelow - 100;
                    b.Player.Needs.Water = b.Cfg.WaterMax;
                    if (!Gun22(b, false)) return false;
                    _itA = At(b, 9, 4);
                    if (_itA == null) return Fail("(9,4) 上没有木人，布局变了");
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    ShotPreview v = b.PreviewShot(h, _itA);
                    string badge = BattleView.DevBadgeText ?? "";
                    string hungry = Loc.T("nightrun.term.state_hungry");
                    bool ok = b.Player.Needs.Hungry(b.Cfg) && v.Rows.Cut("needs") == b.Cfg.HungryHitPenalty && badge.Contains(hungry + " -" + b.Cfg.HungryHitPenalty)
                              && BattleView.DevChipNames.Contains(hungry);
                    return (ok ? "对" : "不对") + "：饱食 " + b.Player.Needs.Fed + "，射击预览饥饿那一项 " + v.Rows.Cut("needs") + "，命中 " + v.Chance + "%；命中牌子 '" + badge + "'；小块 '" + BattleView.DevChipNames + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "zc-chew", Name = "双击一板零嚼吞下（照双击的同一条路），再选中 (9,4) 的木人",
                Look = "右栏小块'饥饿'没了，多了青色'食欲抑制'；命中牌子灰字里不再有'饥饿 -10'，命中比上一张高 10；行动少 1 格；记录'服用一板零嚼：含本房间 3 个房间内，饥饿不影响命中与行动点。'；饱食条不变",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    _zcItem = WSpawn("zerochew");
                    if (_zcItem == null) return Fail("一板零嚼放不到地面上");
                    RunSession.DevRegister(_zcItem);
                    _zcAp = b.Player.AP;
                    _zcFed = b.Player.Needs != null ? b.Player.Needs.Fed : -1;
                    string why;
                    if (!RunSession.DevUseThis(_zcItem, out why)) return Fail(why);
                    BattleView.DevSettle();
                    BattleView.DevClick(9, 4, false);
                    BattleView.DevHover(9, 4);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    if (h < 0) return "不对：手上没有枪";
                    Needs n = b.Player.Needs;
                    ShotPreview v = b.PreviewShot(h, _itA);
                    string badge = BattleView.DevBadgeText ?? "";
                    string hungry = Loc.T("nightrun.term.state_hungry"), appetite = Loc.T("nightrun.term.state_appetite");
                    string log = Loc.TN("nightrun.log.zerochew_used", b.Cfg.ZeroChewRooms, b.Cfg.ZeroChewRooms);
                    bool gone = EmporiumEntry.Instance != null && !EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(_zcItem);
                    bool ok = n != null && n.AppetiteRooms == b.Cfg.ZeroChewRooms && n.Fed == _zcFed && n.Hungry(b.Cfg)
                              && b.Player.AP == _zcAp - b.Cfg.CostOther && v.Rows.Cut("needs") == 0 && !badge.Contains(hungry)
                              && BattleView.DevChipNames.Contains(appetite) && !BattleView.DevChipNames.Contains(hungry) && BattleView.DevLogHas(log) && gone;
                    return (ok ? "对" : "不对") + "：还管 " + (n != null ? n.AppetiteRooms : -1) + " 个房间（应 " + b.Cfg.ZeroChewRooms + "），饱食 " + _zcFed + " → " + (n != null ? n.Fed : -1)
                         + "，行动点 " + _zcAp + " → " + b.Player.AP + "；射击预览饥饿那一项 " + v.Rows.Cut("needs") + "，命中 " + v.Chance + "%；命中牌子 '" + badge + "'；小块 '" + BattleView.DevChipNames
                         + "'；记录" + (BattleView.DevLogHas(log) ? "有" : "没有") + "'" + log + "'；那一板" + (gone ? "没了" : "还在");
                }
            });
            _steps.Add(new Step
            {
                Slug = "zc-chip-tip", Name = "同一画面，当作鼠标指着'食欲抑制'那一块（走真鼠标同一个函数 ChipHover.Show）",
                Look = "'食欲抑制'那块下面出深蓝紫底、青框的说明框，两行：'食欲抑制：饥饿（饱食 N）不影响命中。''含本房间，剩余 3 个房间；饱食照常减少。'；框不出右栏、字不出框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    string[] names = BattleView.DevChipNames.Split('　');
                    string appetite = Loc.T("nightrun.term.state_appetite");
                    int i = Array.FindIndex(names, x => x.StartsWith(appetite));
                    if (i < 0) return Fail("右栏没有'" + appetite + "'那一块（'" + BattleView.DevChipNames + "'）");
                    _zcTip = BattleView.DevChipHover(i);
                    _note = "说明框：" + _zcTip;
                    return _zcTip != null || Fail("指不到第 " + (i + 1) + " 块");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Needs n = b != null ? b.Player.Needs : null;
                    if (n == null) return "不对：没有饱食和水分";
                    string want = Loc.T("nightrun.status.appetite_tip_hungry", n.Fed) + "\n" + Loc.TN("nightrun.status.appetite_fix", n.AppetiteRooms, n.AppetiteRooms);
                    UnityEngine.Vector2 at = TipBox.DevLastAt;
                    bool inside = at.x >= 0f && at.x + TipBox.W <= 320f + 0.5f;
                    bool ok = _zcTip == want && TipBox.DevLast == want && inside;
                    return (ok ? "对" : "不对") + "：说明框 '" + TipBox.DevLast + "'，左上角 (" + at.x + ", " + at.y + ")（右栏内左右 0–320）；预期 '" + want + "'";
                }
            });
            FStep("zc-chip-back", "收起说明框（不截图）", () => { BattleView.DevChipLeave(); return true; });
            _steps.Add(new Step
            {
                Slug = "zc-item-tip", Name = "地面再放一板零嚼，在地图正中弹它的原版提示框",
                Look = "原版提示框'一板零嚼'下面有'[夜行] 饥饿不影响命中与行动点''持续 3 个房间，含所在房间''房间内 1 行动点'，灰字'饱食照常减少；对口渴无效''再次服用不叠加，房间数重新计算'；每行不出框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    GameItem it = WSpawn("zerochew");
                    if (it == null) return Fail("一板零嚼放不到地面上");
                    RunSession.DevRegister(it);
                    _zcItem = it;
                    return ShowTipOver(it, "map");
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(_zcItem) ?? "";
                    RulesConfig c = RunSession.Config;
                    bool ok = t.Contains(Loc.T("nightrun.tip.zerochew_head")) && t.Contains(Loc.TN("nightrun.tip.zerochew_rooms", c.ZeroChewRooms, c.ZeroChewRooms))
                              && t.Contains(Loc.T("nightrun.tip.in_room", c.CostOther)) && t.Contains(Loc.T("nightrun.tip.zerochew_fed")) && t.Contains(Loc.T("nightrun.tip.zerochew_again"));
                    return (ok ? "对" : "不对") + "：提示框：" + Flat(t);
                }
            });
            FStep("zc-tip-off", "收起提示框（不截图）", () => { F21TipOff(); return true; });
            AddBottledWineSteps();
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static readonly string[] GiveIds =
        {
            "li_eat_snackbar", "cup_noodle", "galaxy_blend", "processed_meat", "nutrifruit", "energy_drink",
            SiteLoot.WaterBottle, "bottled_water_premium", "water_ration_small", "zerochew",
        };

        private static GameItem _vItem, _vBottle;
        private static int _vWater, _vStart;

        private static void AddGive327Steps()
        {
            _room = "give327";
            KeepAfterLeave = false;
            MCheck("v-setup", "摆装备：2 份零食放在地面，重读带着的", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                GnSpawn("li_eat_snackbar", "snack0");
                GnSpawn("li_eat_snackbar", "snack1");
                GnReread("give327");
                return "对：零食 " + GCount("li_eat_snackbar") + " 份";
            });
            MCheck("v-find", "拾荒客营地：找一间交易房", PFindTrade);
            MCheck("v-enter", "进交易房", () =>
            {
                if (_pTrade == null || !RunSession.DevEnterAny(_pTrade.Id)) return "不对：进不了交易房";
                BattleView.DevSettle();
                Battle b = RunSession.Current;
                return b == null ? "不对：进了却没有战斗" : "对：#" + _pTrade.Id + "，饱食水分 " + (b.Player.Needs != null ? "启用" : "不启用");
            });
            foreach (string id in GiveIds)
            {
                string gid = id;

                MCheck("v-put-" + gid, "交易房：照搜箱子的路放一件 " + gid + "，等 0.8 秒", () =>
                {
                    string why;
                    _vItem = RunSession.DevFound(gid, out why);
                    return _vItem != null ? "对：放下了 " + _vItem.name : "不对：" + gid + " 放不出来：" + why;
                }, 0.8f);
                MCheck("v-" + gid, "交易房：点等你谈的人 → 给予 → 照原版双击的顺序（先问能不能用，再用）双击刚放的那件", () => GiveOne(gid));
            }

            MCheck("v-put-ration-self", "交易房：再放一件密封水配给包（小），等 0.8 秒", () =>
            {
                string why;
                _vItem = RunSession.DevFound("water_ration_small", out why);
                return _vItem != null ? "对：放下了" : "不对：放不出来：" + why;
            }, 0.8f);
            MCheck("v-ration-self", "没对着人（取消选中）时双击配给包：自己喝掉整包，补 375 毫升，花 1 行动点", RationSelf);
            MCheck("v-put-ration-pour", "交易房：放一件密封水配给包（小）和一个空瓶，等 0.8 秒", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在交易房里";
                _vWater = b.Player.Items[(int)ItemKind.Water];
                _vStart = RunSession.DevStartCount(ItemKind.Water);
                string why;
                _vItem = RunSession.DevFound("water_ration_small", out why);
                if (_vItem == null) return "不对：放不出来：" + why;
                _vBottle = GameBridge.DevSpawnFound("bottled_water", 0);
                return _vBottle != null ? "对：放下了" : "不对：空瓶放不出来";
            }, 0.8f);
            MCheck("v-ration-pour", "照原版把配给包倒进空瓶：倒掉的那包从带着的水里去掉，灌了水的瓶子算一份", () =>
            {
                if (_vItem == null || _vBottle == null) return "不对：上一步没放出来";
                bool may = _vItem.MayTarget(_vBottle) && _vItem.CanTarget(_vBottle);
                if (may) _vItem.Target(_vBottle);
                RunSession.DevLooseNow();
                Battle b = RunSession.Current;
                int water = b.Player.Items[(int)ItemKind.Water], start = RunSession.DevStartCount(ItemKind.Water);
                int ml = Provisions.Ml(_vBottle);
                bool ok = may && ml == 375 && water == _vWater + 1 && start == _vStart + 1
                    && !RunSession.DevCarriedNow.Book.Has(_vItem, ItemKind.Water) && GameBridge.IsRegistered(RunSession.DevCarriedNow, _vBottle);
                return (ok ? "对" : "不对") + "：原版放行 " + may + "，瓶里 " + ml + " 毫升；带着的水 " + _vWater + " → " + water + " 份，出发时的数量 " + _vStart + " → " + start;
            });
            MCheck("v-cleanup","收尾：清掉强制的情况", () => { TargetBoard.DevTonight.Clear(); return "对：已清掉"; });
        }

        private static string RationSelf()
        {
            Battle b = RunSession.Current;
            GameItem it = _vItem;
            if (b == null || b.IsOver) return "不对：不在交易房里";
            if (it == null || !GAlive(it)) return "不对：没放出来";
            BattleView.DevReset();
            if (b.Player.Needs == null) b.Player.Needs = NightRun.Rules.Needs.BeforeDeparture(null, RunSession.DevCfg);
            b.Player.Needs.Water = 100;
            b.Player.AP = Math.Max(b.Player.AP, 2);
            int ap0 = b.Player.AP, water0 = b.Player.Items[(int)ItemKind.Water], start0 = RunSession.DevStartCount(ItemKind.Water);
            bool sick0 = b.Player.Needs.Sick;
            int hp0 = b.Player.Hp;
            bool may = it.MayActivateSlotItem(), can = may && it.CanActivateSlotItem();
            if (may && can) it.ActivateSlotItem();
            BattleView.DevSettle();
            int water1 = b.Player.Items[(int)ItemKind.Water], start1 = RunSession.DevStartCount(ItemKind.Water);
            bool ok = may && can && !GAlive(it) && b.Player.Needs.Water == 475 && b.Player.AP == ap0 - 1 && water1 == water0 - 1 && start1 == start0 - 1
                && b.Player.Needs.Sick == sick0 && b.Player.Hp == hp0;
            string line = (ok ? "对" : "不对") + "：原版双击放行 " + may + " can " + can + "，这件" + (GAlive(it) ? "还在" : "没了") + "，水分 100 → " + b.Player.Needs.Water
                + "，行动点 " + ap0 + " → " + b.Player.AP + "，带着的水 " + water0 + " → " + water1 + " 份，出发时的数量 " + start0 + " → " + start1 + "，生命 " + hp0 + " → " + b.Player.Hp
                + "，提示行「" + BattleView.DevHint + "」";
            ProbeLog.Line("[give327] " + line);
            return line;
        }

        private static string GiveOne(string id)
        {
            Battle b = RunSession.Current;
            if (b == null || b.IsOver) return "不对：不在交易房里";
            BattleView.DevReset();
            Unit t = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && !u.Pest);
            if (t == null) return "不对：房里没人";
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Waiting;
            if (!GStandBy(b, t)) return "不对：找不到站到他旁边的格子";
            GameItem it = _vItem;
            if (it == null || !GAlive(it)) return "不对：上一步放的 " + id + " 不在了";
            var sb = new StringBuilder();
            sb.Append(it.name + "（" + id + "）：登记 " + GameBridge.IsRegistered(RunSession.DevCarriedNow, it) + "、接上双击 " + GameBridge.IsHookedLive(it));
            BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
            bool picked = BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_give"));
            int ap0 = b.Player.AP;
            int water0 = b.Player.Items[(int)ItemKind.Water], start0 = RunSession.DevStartCount(ItemKind.Water);

            bool may = it.MayActivateSlotItem(), can = may && it.CanActivateSlotItem();
            if (may && can) it.ActivateSlotItem();
            BattleView.DevSettle();
            string hint1 = BattleView.DevHint;
            bool gave = t.Mood == Mood.Pacified;
            bool alive = GAlive(it);
            sb.Append("；按'给予' " + picked + "；原版双击放行 may " + may + " can " + can + "；双击后 " + (gave ? "给出去了" : "没给出去") + "，这件" + (alive ? "还在" : "没了") + "，行动点 " + ap0 + " → " + b.Player.AP
                + "，提示行「" + hint1 + "」");

            bool countsOk = true;
            if (id == "water_ration_small")
            {
                int water1 = b.Player.Items[(int)ItemKind.Water], start1 = RunSession.DevStartCount(ItemKind.Water);
                countsOk = water1 == water0 - 1 && start1 == start0 - 1;
                sb.Append("；带着的水 " + water0 + " → " + water1 + " 份，出发时的数量 " + start0 + " → " + start1);
            }

            bool ok = picked && gave && !alive && b.Player.AP == ap0 - 1 && countsOk;
            string line = (ok ? "对" : "不对") + "：" + sb;
            ProbeLog.Line("[give327] " + line);
            return line;
        }
    }
}

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _uItem;
        private static int _uFed, _uWater;
        private static string _uLang;


        private static Needs USet(int fedShort, int waterShort)
        {
            Needs n = HNeeds();
            if (n == null) return null;
            n.Fed = RunSession.Config.FedMax - fedShort; n.Water = RunSession.Config.WaterMax - waterShort;
            return n;
        }

        private static GameItem USweet() { return HBottle(300000, "sugar", 80000); }


        private static string URows()
        {
            string rows = UseMenu.DevRows;
            if (rows == "") return "";
            var got = new List<string>();
            foreach (string row in rows.Split('｜'))
            {
                string key = "?";
                if (row.StartsWith(Loc.T("nightrun.run.use_quench"))) key = "quench";
                else if (row.StartsWith(Loc.T("nightrun.run.use_fill"))) key = "fill";
                else if (row.StartsWith(Loc.T("nightrun.run.use_drink_all")) || row.StartsWith(Loc.T("nightrun.run.use_eat_all"))) key = "all";
                got.Add(key);
            }
            return string.Join(",", got.ToArray());
        }


        private static void AddUseShot(string slug, string name, int fedShort, int waterShort)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name,
                Look = "小菜单盖在背包窗口上面、整个在屏幕里；标题、每一行（毫升、饱食、水分）、取消都不出框不叠字",
                Stage = () =>
                {
                    _uItem = USweet();
                    if (_uItem == null) return false;
                    Needs n = HNeeds();
                    _uFed = n != null ? n.Fed : -1; _uWater = n != null ? n.Water : -1;
                    if (n != null) USet(fedShort, waterShort);
                    string why;
                    if (!RunSession.DevUseThis(_uItem, out why)) return Fail(why);
                    _note = UseMenu.DevRows;
                    return true;
                },
                Check = () =>
                {
                    string rows = UseMenu.DevRows, got = URows();
                    bool ok = got.EndsWith("all") && got != "all";
                    return (ok ? "对" : "不对") + "：菜单 " + rows;
                }
            });

            FStep(slug + "-close", "关掉菜单，饱食和水分放回原样", () =>
            {
                UseMenu.Close();
                Needs n = HNeeds();
                if (n != null && _uFed >= 0) { n.Fed = _uFed; n.Water = _uWater; }
                if (_uItem != null) _uItem.Destroy();
                return true;
            });
        }





        private static void UCase(string slug, string name, int fedShort, int waterShort, Func<GameItem> make, string expect, int pick, Func<Needs, bool, bool> after)
        {
            FStep(slug, name, () =>
            {
                UseMenu.Close();
                GameItem it = make();
                if (it == null) return Fail("东西放不到地面上");
                Needs n = USet(fedShort, waterShort);
                if (n == null) return Fail("没有饱食和水分");
                n.Sick = false; n.Poisoned = false; n.SparingRooms = 0;
                int f0 = n.Fed, w0 = n.Water;
                string why;
                if (!RunSession.DevUseThis(it, out why)) return Fail(why);
                string got = URows(), rows = UseMenu.DevRows;
                bool asked = got != "", untouched = !asked || n.Fed == f0 && n.Water == w0;
                if (pick >= 0 && !UseMenu.DevPick(pick)) return Fail("菜单没有第 " + pick + " 项：'" + rows + "'");
                UseMenu.Close();
                Needs n1 = HNeeds();
                bool gone = Gone(it);
                if (!gone && it.identifier == "bottled_water") gone = Drugs.Composition(it).TotalUl == 0;
                bool ok = got == expect && untouched && after(n1, gone);
                string line = (ok ? "对" : "不对") + "：菜单 '" + rows + "'（要 '" + expect + "'）；饱食 " + f0 + " → " + n1.Fed + "，水分 " + w0 + " → " + n1.Water + "，这件" + (gone ? "用光了" : "还在");
                _index.AppendLine("    自动核对：" + line);
                ProbeLog.Line("[无人测试] " + slug + " " + line);
                if (!gone) it.Destroy();
                return ok || Fail("吃喝菜单不对（详见清单）");
            });
        }

        static partial void AddUseMenuSteps()
        {
            int fm = 0, wm = 0;
            FStep("use-needs", "回到路线图，开一份饱食和水分", () =>
            {
                RunSession.DevAbandonRoom();
                if (HNeeds() == null) RunSession.DevStartNeeds();
                RunSession.DevShowRoute();
                fm = RunSession.Config.FedMax; wm = RunSession.Config.WaterMax;
                return HNeeds() != null;
            });
            Func<GameItem> bar = () => XFood("li_eat_snackbar");
            Func<GameItem> paste = () => XFood("processed_juice");
            Func<GameItem> clear = () => HBottle(500000);
            Func<GameItem> protein = () => HBottle(0, "protein", 200000);
            Func<GameItem> drug = () => HBottle(400000, "sugar", 80000, "caffeine", 2000);

            UCase("use-sweet-waterfull", "水满、饱食差一点，甜水：喝到饱 / 全部喝光；点喝到饱只喝够", 200, 0, USweet, "fill,all", 0, (n, gone) => n.Fed == fm && !gone);
            UCase("use-sweet-fedfull", "饱食满、水差一点，甜水：喝到不渴 / 全部喝光；点喝到不渴只喝够", 0, 200, USweet, "quench,all", 0, (n, gone) => n.Water == wm && n.Fed == fm && !gone);
            UCase("use-sweet-bothfull", "两样都满，甜水：只有全部喝光；点了喝光", 0, 0, USweet, "all", 0, (n, gone) => n.Fed == fm && n.Water == wm && gone);
            UCase("use-sweet-bothshort", "两样都缺，甜水：三项；不点、关掉什么都不变", 200, 200, USweet, "quench,fill,all", -1, (n, gone) => n.Fed == fm - 200 && n.Water == wm - 200 && !gone);
            UCase("use-protein-hungry", "没水的蛋白液、饱食差一点：喝到饱 / 全部喝光，水分不动", 200, 200, protein, "fill,all", 0, (n, gone) => n.Fed == fm && n.Water == wm - 200 && !gone);
            UCase("use-protein-fedfull", "没水的蛋白液、饱食满：只有全部喝光", 0, 200, protein, "all", -1, (n, gone) => !gone);
            UCase("use-clear-thirsty", "清水、水没满：不弹，直接喝", 0, 200, clear, "", -1, (n, gone) => n.Water == wm);
            UCase("use-clear-full", "清水、水满：只有全部喝光（防手滑）；点了喝光", 200, 0, clear, "all", 0, (n, gone) => n.Water == wm && gone);
            UCase("use-drug", "带咖啡因的瓶子、两样都满：不弹，整瓶直接喝", 0, 0, drug, "", -1, (n, gone) => gone);
            UCase("use-bar-fedfull", "固体食物（能量棒）、饱食满水缺：只有全部吃掉；不点就还在", 0, 200, bar, "all", -1, (n, gone) => !gone);
            UCase("use-bar-hungry", "固体食物（能量棒）、饿着：不弹，直接吃", 600, 200, bar, "", -1, (n, gone) => gone);
            UCase("use-juice-fedfull", "带水分的整份吃喝（果汁代乳）、饱食满水缺：不弹，直接用掉补水分", 0, 400, paste, "", -1, (n, gone) => n.Water > wm - 400 && gone);

            AddUseShot("use-route-zh", "路线图上双击一瓶甜水：三项都有（中文）", 200, 200);
            _steps.Add(new Step
            {
                Slug = "use-en", Name = "切成英文", Shot = false,
                Stage = () => { _uLang = GameText.Code(); ModHelper.StartCoroutine(NightRunMod.Id, GameText.SetLocale("en")); return true; },
                Until = new Till { What = "切成英文", Ok = () => GameText.Code() == "en" }
            });
            FStep("use-en-route", "英文下重画路线图", () => { RunSession.DevShowRoute(); return true; });
            AddUseShot("use-route-en", "同一个菜单（英文）", 200, 200);
            _steps.Add(new Step
            {
                Slug = "use-back", Name = "切回原来的语言", Shot = false,
                Stage = () => { ModHelper.StartCoroutine(NightRunMod.Id, GameText.SetLocale(_uLang)); return true; },
                Until = new Till { What = "切回原来的语言", Ok = () => GameText.Code() == _uLang }
            });
            FStep("use-cleanup", "重画路线图，销毁这一段生成的东西", () =>
            {
                RunSession.DevShowRoute();
                int n = WDestroySpawned("吃喝菜单");
                _index.AppendLine("    清理：销毁了 " + n + " 件");
                return true;
            });
        }
    }
}

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _vwTip;

        private sealed class WineWant
        {
            public int Score; public bool Fake; public int Booze;
            public bool Unappetizing, Sweet, Delicious, Luxury;
        }

        private static readonly WineWant[] WineWants =
        {
            new WineWant { Score = 0, Booze = 2, Unappetizing = true },
            new WineWant { Score = 1, Booze = 2 },
            new WineWant { Score = 2, Booze = 1, Sweet = true },
            new WineWant { Score = 3, Booze = 1, Sweet = true },
            new WineWant { Score = 4, Booze = 1, Sweet = true },
            new WineWant { Score = 5, Booze = 1, Delicious = true },
            new WineWant { Score = 6, Booze = 1, Delicious = true, Luxury = true },
            new WineWant { Score = 4, Fake = true, Booze = 1 },
        };

        private static GameItem VWine(int score, bool fake)
        {
            GameItem it = WineHelper.CreateFinishedWineForDebug(score, fake);
            if (it != null && !GameBridge.DevToGround(it)) { it.Destroy(); it = null; }
            if (it == null) { Fail("果酿放不到地面上"); return null; }
            _wSpawned.Add(it);
            RunSession.DevRegister(it);
            return it;
        }


        private static Battle VFresh()
        {
            Battle b = RunSession.Current;
            if (b == null || b.Player.Needs == null) { Fail("房间没了，或没有饱食和水分"); return null; }
            GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
            if (g != null && g.panel != null && g.panel.activeSelf) g.ClosePanel();
            Drugs.DevReset();
            Drugs.DevAddicted = new[] { false, false, false };
            Drugs.DevSetDep(Habit.Alcohol, 0);
            b.Player.Intake = new Rules.Intake();
            b.Player.AP = b.Cfg.ActionPoints;
            b.Player.Pain = 60;
            Needs n = b.Player.Needs;
            n.Water = 300; n.Sick = false; n.Poisoned = false; n.SparingRooms = 0; n.LuckRooms = 0;
            return b;
        }

        private static bool VLine(bool ok, string what)
        {
            string line = (ok ? "对" : "不对") + "：" + what;
            _index.AppendLine("    自动核对：" + line);
            ProbeLog.Line("[无人测试] wine " + line);
            return ok;
        }

        private static void AddBottledWineSteps()
        {
            FStep("wine-table", "八瓶果酿（酒分 0 到 6、假酒）对表：层数、词条、行动点、提示框；倒进容器的 1 层没有词条、水和依赖一样", () =>
            {
                Battle b = VFresh();
                if (b == null) return false;
                RulesConfig c = b.Cfg;
                bool all = true;
                foreach (WineWant w in WineWants)
                {
                    WDestroySpawned("果酿");
                    GameItem it = VWine(w.Score, w.Fake);
                    if (it == null) return false;
                    string others;
                    DrinkKind k = Provisions.Classify(it, out others);
                    Dose d = Drugs.LiquidDose(it, b.Player.Needs);
                    int ap = b.MyIngestCost(d);
                    string tip = FTip(it);
                    GameItem glass = WSpawn("wine_bottle");
                    if (glass == null) return Fail("空酒瓶放不到地面上");
                    WineHelper.PourWineIntoContainer(it, glass);
                    Mixture m = Drugs.Composition(glass);
                    Dose poured = Substances.LiquidDose(m, m.TotalMl, c);
                    bool ok = k == DrinkKind.Mixed && d.Booze == w.Booze && d.Fx.Unappetizing == w.Unappetizing && d.Fx.Sweet == w.Sweet
                              && d.Fx.Delicious == w.Delicious && d.Fx.Luxury == w.Luxury && ap == (w.Unappetizing ? 2 : 1) && d.Ml == 750
                              && poured.Booze == 1 && !poured.Fx.Any && Math.Abs(poured.WaterMl - d.WaterMl) <= 10 && poured.Alcohol == d.Alcohol && d.Alcohol == 2
                              && tip.Contains("酒精 " + w.Booze + " 层") && !tip.Contains("成分未经检测")
                              && tip.Contains("难以下咽：") == w.Unappetizing && tip.Contains("甜：") == w.Sweet && tip.Contains("美味：") == w.Delicious && tip.Contains("奢侈：") == w.Luxury;
                    all &= VLine(ok, "酒分 " + w.Score + (w.Fake ? "（假）" : "") + " " + it.name + "：" + k + "，" + d.Booze + " 层，" + ap + " 行动点，水 " + d.WaterMl + "，依赖 " + d.Alcohol
                                     + "；倒出来 " + poured.Booze + " 层、水 " + poured.WaterMl + "、依赖 " + poured.Alcohol + "；提示框：" + Flat(tip));

                    foreach (string line in tip.Split('\n'))
                        if (line.Contains("酒精 " + w.Booze + " 层") || line.Contains("近战伤害"))
                        {
                            string shown = System.Text.RegularExpressions.Regex.Replace(line, "<[^>]*>", "").Trim();
                            all &= VLine(shown.Length <= 22, "酒分 " + w.Score + " 酒精那行 " + shown.Length + " 字：" + shown);
                        }

                    if (w.Unappetizing)
                    {
                        Needs kept = b.Player.Needs;
                        b.Player.Needs = null;
                        string noNeeds = FTip(it);
                        b.Player.Needs = kept;
                        all &= VLine(noNeeds.Contains("需要 2 行动点") && noNeeds.Contains("难以下咽："), "不启用饱食水分时的提示框：" + Flat(noNeeds));
                    }
                }
                WDestroySpawned("果酿");
                GameItem empty = WSpawn("wine_bottle");
                GameItem brewing = WSpawn("wine_bottle");
                if (empty == null || brewing == null) return Fail("空酒瓶放不到地面上");
                brewing.ModifyTag("WINE_CONTAINER_STATE", t => t.SetInt(1), false);
                brewing.DisableTag("LIQUID_CONTAINER_TAG");
                string o;
                all &= VLine(Provisions.Classify(empty, out o) == DrinkKind.None && !BottledWine.Is(empty) && Provisions.Classify(brewing, out o) == DrinkKind.None && !BottledWine.Is(brewing),
                             "空瓶和发酵中的都不能喝");
                return all || Fail("果酿对表不对（详见清单）");
            });
            FStep("wine-drink", "房间里真喝：难以下咽（2 行动点、空瓶不能再喝、能装水）、超量确认框、粗桶劣酿、琼浆玉液、手工自酿", () =>
            {
                Battle b = VFresh();
                if (b == null) return false;
                RulesConfig c = b.Cfg;
                WDestroySpawned("果酿");
                GameItem it = VWine(0, false);
                if (it == null) return false;
                Dose d = Drugs.LiquidDose(it, b.Player.Needs);
                int water = Math.Min(c.WaterMax, b.Player.Needs.Water + b.Player.Needs.WaterGain(d.WaterMl, d.Grade, d.Fx.Chilled, c));
                int melee = b.Player.Intake.RoomBooze;
                string why;
                if (!RunSession.DevUseThis(it, out why)) return Fail(why);
                BattleView.DevSettle();
                string o;
                bool all = VLine(melee == 0 && b.Player.Intake.RoomBooze == 2 && b.Player.AP == c.ActionPoints - 2 && b.Player.Pain == 60 - 2 * c.AlcoholPainPerLayer && b.Player.Needs.Water == water
                                 && !WineHelper.IsFinishedWine(it) && Provisions.Classify(it, out o) == DrinkKind.None && it.IsTag("LIQUID_CONTAINER_TAG"),
                                 "难以下咽：层 " + b.Player.Intake.RoomBooze + "，行动点剩 " + b.Player.AP + "，痛 " + b.Player.Pain + "，水分 " + b.Player.Needs.Water + "（应 " + water + "），瓶子 " + it.identifier + " " + it.name);
                int ap = b.Player.AP;
                if (it.onActivateSlotItemFunc != null) RunSession.DevUseThis(it, out why);
                all &= VLine(b.Player.Intake.RoomBooze == 2 && b.Player.AP == ap, "空瓶再双击不当酒喝");
                WaterHelper.AddWater(it, 0, 750000);
                all &= VLine(Provisions.Ml(it) == 750, "空瓶装水 " + Provisions.Ml(it) + " 毫升");
                GameItem next = VWine(1, false);
                if (next == null) return false;
                if (!RunSession.DevUseThis(next, out why)) return Fail(why);
                GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
                bool asked = g != null && g.panel != null && g.panel.activeSelf;
                string body = asked && g.bodyTMP != null ? g.bodyTMP.text : "";
                all &= VLine(asked && body.Contains("超过安全剂量") && WineHelper.IsFinishedWine(next), "2 层之后再喝弹超量确认框：" + Flat(body));
                if (asked) g.ClosePanel();
                foreach (int score in new[] { 1, 6, 2 })
                {
                    b = VFresh();
                    if (score != 1) WDestroySpawned("果酿");
                    GameItem w = score == 1 ? next : VWine(score, false);
                    if (b == null || w == null) return false;
                    if (!RunSession.DevUseThis(w, out why)) return Fail(why);
                    BattleView.DevSettle();
                    Needs n = b.Player.Needs;
                    int layers = score == 1 ? 2 : 1;
                    int relief = layers * c.AlcoholPainPerLayer + (score == 6 ? c.DeliciousPainRelief : 0);
                    all &= VLine(b.Player.Intake.RoomBooze == layers && b.Player.AP == c.ActionPoints - 1 && b.Player.Pain == 60 - relief
                                 && n.LuckRooms == (score == 6 ? c.LuckRooms : 0) && n.SparingRooms == (score == 2 ? c.SparingRooms : 0) && !WineHelper.IsFinishedWine(w),
                                 "酒分 " + score + "：层 " + b.Player.Intake.RoomBooze + "，行动点剩 " + b.Player.AP + "，痛 " + b.Player.Pain + "，好运 " + n.LuckRooms + " 间，省着用 " + n.SparingRooms + " 间");
                }
                VFresh();
                return all || Fail("房间里喝果酿不对（详见清单）");
            });
            foreach (int shot in new[] { 0, 6 })
            {
                int score = shot;

                FStep("wine-tip-off-" + score, "收起上一张提示框（不截图）", () => { F21TipOff(); return true; });
                _steps.Add(new Step
                {
                    Slug = "wine-tip-" + score, Name = "酒分 " + score + " 的果酿提示框",
                    Look = "原版提示框里'[夜行] 饮用'一段：酒精几层那一行；没有'成分未经检测'",
                    Stage = () =>
                    {
                        _vwTip = VWine(score, false);
                        GameItemElement el = _vwTip as GameItemElement;
                        if (el == null || OverlayHandler.current == null) return Fail("弹不出提示框");
                        ItemTooltipHandler h = ItemTooltipHandler.current;
                        if (h != null) h.Disable();
                        UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
                        UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
                        OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60);
                        _prTipItem = _vwTip;
                        _prTipKeep = true;
                        _prTipHidden = 0;
                        if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
                        F21Keep(_token, at, tr, el);
                        return true;
                    },
                    Check = () =>
                    {
                        string tip = FTip(_vwTip);
                        bool ok = tip.Contains("酒精 " + (score == 0 ? 2 : 1) + " 层") && !tip.Contains("成分未经检测");
                        return (ok ? "对" : "不对") + "：" + Flat(tip);
                    }
                });
            }
            FStep("wine-route", "收起提示框，回路线图喝一瓶粗桶劣酿：算到下一间房 2 层，瓶子变空酒瓶", () =>
            {
                F21TipOff();
                RunSession.DevAbandonRoom();
                Rules.Loadout st = RunSession.DevState;
                if (st == null) return Fail("房间之间没有状态");
                st.Intake = new Rules.Intake();
                Drugs.DevSetDep(Habit.Alcohol, 0);
                GameItem it = VWine(1, false);
                if (it == null) return false;
                string why;
                if (!RunSession.DevUseThis(it, out why)) return Fail(why);
                bool ok = VLine(st.Intake.NextBooze == 2 && !WineHelper.IsFinishedWine(it), "房间之间喝：下一间房 " + st.Intake.NextBooze + " 层");
                st.Intake = new Rules.Intake();
                Drugs.DevReset();
                WDestroySpawned("果酿");
                return ok || Fail("房间之间喝果酿不对（详见清单）");
            });
        }
    }
}
#endif
