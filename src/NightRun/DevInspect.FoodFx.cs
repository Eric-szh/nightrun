#if !NR_RELEASE
using System;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static Rules.Loadout XState() { return RunSession.DevState; }


        private static void XUse(string slug, string name, Func<GameItem> make, Func<Needs, string> check, Action<Needs> before = null)
        {
            FStep(slug, name, () =>
            {
                GameItem item = make();
                if (item == null) return Fail("东西放不到地面上");
                Needs n = HNeeds();
                if (n == null) return Fail("这里没有饱食和水分");
                n.Fed = 200; n.Water = 300; n.Sick = false; n.Poisoned = false; n.SparingRooms = 0; n.LuckRooms = 0; n.NextHeal = 0;
                if (before != null) before(n);
                string why;
                if (!RunSession.DevUseThis(item, out why)) return Fail(why);
                BattleView.DevSettle();
                string line = check(HNeeds());
                _index.AppendLine("    自动核对：" + line);
                ProbeLog.Line("[无人测试] " + slug + " " + line);
                return !line.StartsWith("不对") || Fail("词条的后果不对（详见清单）");
            });
        }

        private static string XSay(bool ok, Needs n)
        {
            Rules.Loadout st = XState();
            return (ok ? "对" : "不对") + "：饱食 " + n.Fed + "，水分 " + n.Water + "，省着用 " + n.SparingRooms + "，下一间回血 " + n.NextHeal + "，痛 " + (st != null ? st.Pain : -1);
        }

        private static GameItem XFood(string id)
        {
            GameItem it = WSpawn(id);
            if (it != null) RunSession.DevRegister(it);
            return it;
        }

        private static void AddFoodFxSteps()
        {
            FStep("fx-needs", "开一份饱食和水分（房间之间）", () => { if (HNeeds() == null) RunSession.DevStartNeeds(); return HNeeds() != null; });
            XUse("fx-juice", "冰过的果汁代乳：甜、多汁，冰镇多补一半", () =>
            {
                GameItem it = WSpawn("processed_juice");
                if (it == null) return null;
                MachineFridge.ChillItem(it);
                RunSession.DevRegister(it);
                return it;
            }, n => XSay(n.Water == RunSession.Config.WaterMax && n.SparingRooms == RunSession.Config.SparingRooms, n));

            XUse("fx-beer", "啤酒：原版饮料没写水量，按 4 格补水", () => XFood("red_beer"),
                n => XSay(n.Water == 300 + 4 * RunSession.Config.DrinkMlPerCell, n));
            XUse("fx-synth", "合成肉：高蛋白、咸", () => XFood("processed_meat"),
                n => XSay(n.NextHeal > 0 && n.Water == 300 - RunSession.Config.SaltyWater, n));
            XUse("fx-raw", "生肉：高蛋白，不咸", () => XFood("raw_meat"),
                n => XSay(n.NextHeal > 0 && n.Water == 300, n));
            XUse("fx-noodle", "拉面：热乎减疼、咸扣水", () => { if (XState() != null) XState().Pain = 50; return XFood("cup_noodle"); },
                n => XSay(XState() != null && XState().Pain == 50 - RunSession.Config.WarmPainRelief && n.Water == 300 - RunSession.Config.SaltyWater, n));
            XUse("fx-cat", "轻食能量棒：甜、高蛋白", () => XFood("li_eat_snackbar"),
                n => XSay(n.SparingRooms == RunSession.Config.SparingRooms && n.NextHeal > 0, n));
            FStep("fx-cleanup", "销毁词条几步生成的东西", () => { WDestroySpawned("词条"); Needs n = HNeeds(); if (n != null) { n.SparingRooms = 0; n.LuckRooms = 0; n.NextHeal = 0; } return true; });
        }

        private static GameItem _fxTipItem;


        private static string XTip(GameItem it, params string[] want)
        {
            if (it == null) return "不对：东西放不到地面上";
            string t = GameBridge.DevTooltipText(it) ?? "";
            string bad = TipProblem(t) ?? "";
            foreach (string w in want) if (!t.Contains(w)) bad += " 缺'" + w + "'";
            return (bad == "" ? "对" : "不对") + "：" + it.identifier + bad + "：" + Flat(FTip(it));
        }


        private static void AddFoodFxUiSteps()
        {
            FStep("fxui-needs", "开一份饱食和水分", () => { RunSession.DevStartNeeds(); return true; });

            FStep("fxui-tip-clear", "收起前面的提示框", () => { F21TipOff(); return true; });
            ExpEnter("den-clear-1", "吃喝词条的界面");
            SkCheck("fxui-tips", "长夜常见吃喝的提示框词条行", () =>
            {
                RulesConfig c = RunSession.Config;
                GameItem juice = WSpawn("processed_juice");
                if (juice != null) MachineFridge.ChillItem(juice);
                string sweet = Loc.TN("nightrun.food.tip_sweet", c.SparingRooms, c.SparingRooms, c.SparingPct);
                string salty = Loc.T("nightrun.food.tip_salty", c.SaltyWater);
                GameItem mix = HBottle(200000, "sugar", 60000, "synaprest", 2000, "char", 20000, "livestock_steroid", 6000, "livestock_immunity", 6000);
                if (mix != null) Drugs.DevMarkScanned(mix);
                var lines = new[]
                {
                    XTip(juice, sweet, Loc.T("nightrun.food.tip_juice", juice == null ? 0 : Provisions.Fx(juice, c).Juice), Loc.T("nightrun.food.tip_chilled", c.ChilledWaterPct - 100)),
                    XTip(WSpawn("processed_meat"), salty),
                    XTip(WSpawn("cup_noodle"), Loc.T("nightrun.food.tip_warm", c.WarmPainRelief), salty),
                    XTip(WSpawn("li_eat_snackbar"), sweet),
                    XTip(WSpawn("fat_meat"), Loc.T("nightrun.food.tip_greasy", c.GreasyWater)),
                    XTip(mix, Loc.T("nightrun.food.tip_synapse", 2), Loc.T("nightrun.food.tip_charcoal"), Loc.T("nightrun.food.tip_unappetizing", RunSession.Config.UnappetizingApMul))
                };
                string head = Array.Exists(lines, s => s.StartsWith("不对")) ? "不对" : "对";
                WDestroySpawned("词条");
                return head + "：" + string.Join(" ｜ ", lines);
            });
            _steps.Add(new Step
            {
                Slug = "fxui-tip", Name = "生肉的原版提示框（高蛋白、奢侈）",
                Look = "提示框'[夜行] 食用'下面有'高蛋白：进入下一个房间时恢复 N 点生命''奢侈：之后 3 个房间运气 +10'和灰字'箱中常货 10% 换为好货'；每行不出框",
                Stage = () =>
                {
                    _fxTipItem = WSpawn("raw_meat");
                    if (_fxTipItem == null) return Fail("生肉放不到地面上");
                    RunSession.DevRegister(_fxTipItem);
                    return SkTip(_fxTipItem);
                }
            });
            FStep("fxui-tip-off", "收起提示框", () => { F21TipOff(); return true; });
            _steps.Add(new Step
            {
                Slug = "fxui-room", Name = "房间里吃下生肉、轻食能量棒",
                Look = "右栏小块有青色'消耗降低（3 间）''好运（3 间）''下一房间生命 +N'，不出栏；记录里有'奢侈：之后 3 个房间运气 +10。''高蛋白：进入下一个房间时恢复 N 点生命。''甜：之后 3 个房间饱食、水分消耗 -25%。'",
                LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.Player.Needs == null) return Fail("房间里没有饱食和水分");
                    BattleView.DevReset();
                    b.Player.Needs.Fed = 200; b.Player.Needs.Water = 600; b.Player.AP = 4;
                    foreach (string id in new[] { "raw_meat", "li_eat_snackbar" })
                    {
                        GameItem it = XFood(id);
                        string why;
                        if (it == null || !RunSession.DevUseThis(it, out why)) return Fail(id + " 吃不了");
                        BattleView.DevSettle();
                    }
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    RulesConfig c = RunSession.Config;
                    string chips = BattleView.DevChipNames;
                    bool ok = chips.Contains(Loc.T("nightrun.food.chip_sparing", c.SparingRooms)) && chips.Contains(Loc.T("nightrun.food.chip_luck", c.LuckRooms))
                              && BattleView.DevLogHas(Loc.TN("nightrun.food.log_luxury", c.LuckRooms, c.LuckRooms, c.LuxuryLuck))
                              && BattleView.DevLogHas(Loc.TN("nightrun.food.log_sweet", c.SparingRooms, c.SparingRooms, c.SparingPct));
                    return (ok ? "对" : "不对") + "：小块 '" + chips + "'；记录 " + string.Join(" / ", BattleView.DevLogTail(8).ToArray());
                }
            });
            _steps.Add(new Step
            {
                Slug = "fxui-route", Name = "回到路线图，吃合成肉、拉面",
                Look = "路线图右栏小块有'消耗降低''好运''下一房间生命'；路线栏记录里接着'水分 -50。''高蛋白：进入下一个房间时恢复 N 点生命。'等几句，字不出框、不压别的",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    Rules.Loadout st = RunSession.DevState;
                    if (st == null) return Fail("没有这一趟");
                    if (st.Needs == null) RunSession.DevStartNeeds();
                    st.Needs.Fed = 200; st.Needs.Water = 600; st.Needs.SparingRooms = 3; st.Needs.LuckRooms = 3; st.Pain = 50;
                    RunSession.DevShowRoute();
                    foreach (string id in new[] { "processed_meat", "cup_noodle" })
                    {
                        GameItem it = XFood(id);
                        string why;
                        if (it == null || !RunSession.DevUseThis(it, out why)) return Fail(id + " 吃不了");
                    }
                    return true;
                },
                Check = () =>
                {
                    RulesConfig c = RunSession.Config;
                    string chips = RunSession.DevRouteChips, note = RunSession.DevNote;
                    bool ok = chips.Contains(Loc.T("nightrun.food.chip_sparing", 3)) && note.Contains(Loc.T("nightrun.food.log_dry", c.SaltyWater));
                    return (ok ? "对" : "不对") + "：小块 '" + chips + "'；路线栏 '" + note + "'";
                }
            });
            FStep("fxui-cleanup", "销毁这几步生成的东西", () => { WDestroySpawned("词条"); Needs n = HNeeds(); if (n != null) { n.SparingRooms = 0; n.LuckRooms = 0; n.NextHeal = 0; } return true; });
        }

        private static void AddMixFxSteps()
        {
            FStep("mix-needs", "开一份饱食和水分", () => { if (HNeeds() == null) RunSession.DevStartNeeds(); return HNeeds() != null; });
            XUse("mix-cold", "冰过的纯水：多补一半", () =>
            {
                GameItem b = WSpawn("bottled_water");
                if (b == null) return null;
                WaterHelper.EmptyContainer(b);
                WaterHelper.AddWater(b, 0, 200000);
                b.ModifyTag("CONTAINER_TEMP_TAG", t => t.Enable().SetDouble(3));
                RunSession.DevRegister(b);
                return b;
            }, n => XSay(n.Water == 300 + 200 * RunSession.Config.ChilledWaterPct / 100, n));
            XUse("mix-sugar", "糖水：甜", () => HBottle(200000, "sugar", 60000),
                n => XSay(n.SparingRooms == RunSession.Config.SparingRooms, n));
            XUse("mix-char", "掺木炭的脏水：中着毒喝下去解掉", () => HBottle(200000, "char", 20000, "microbe", 3000),
                n => XSay(!n.Poisoned, n), n => n.Poisoned = true);
            XUse("mix-synapse", "掺赛纳普斯的水：清依赖，照常补水", () => HBottle(200000, "synaprest", 1000),
                n => XSay(n.Water > 300, n));
            FStep("mix-cleanup", "销毁混合液几步生成的东西", () => { WDestroySpawned("词条"); Needs n = HNeeds(); if (n != null) n.SparingRooms = 0; return true; });
        }
    }
}
#endif
