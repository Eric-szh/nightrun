#if !NR_RELEASE

using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;
using UnityEngine;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static GameItem _gcBox, _gcMachete, _gcLining, _gcBandage, _gcKnife, _gcOldA, _gcOldB;
        private static int _gcOldWorn;
        private static string _gcNote = "";

        private static bool GcSetup()
        {
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            string w;
            EmporiumEntry e = EmporiumEntry.Instance;
            foreach (GameItem g0 in new List<GameItem>(e.afterhourInventory.childItems)) if (g0 != null) g0.Destroy();
            RunSession.DevReloadCarried();
            GameItem pack = ModHelper.SpawnItem("backpack_medium");
            if (pack == null) return Fail("背包生成失败");
            GameItem old = e.afterhourPocketSlotInvBackpack.childItem;
            if (old != null) old.Destroy();
            e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
            return GcFillBox();
        }


        private static bool GcFillBox()
        {
            string w;
            EmporiumEntry e = EmporiumEntry.Instance;
            foreach (GameItem it in new List<GameItem>(e.GetAllOwnedItems(false, false))) if (GearCase.Is(it)) it.Destroy();
            _gcBox = GameBridge.DevStoreGive(GearCase.Id, out w); if (_gcBox == null) return Fail(w);
            GearCase.Parts p = GearCase.Of(_gcBox);
            if (p == null) return Fail("箱子没有建出格子");
            if (!GcPut(p.Slot[0, 0], "combat_machete", out _gcMachete)) return Fail("砍刀放不进第 1 页左手");
            if (!GcPut(p.Slot[0, 2], ArmorDefs.Lining, out _gcLining)) return Fail("衬垫放不进第 1 页护甲");
            if (!GcPut(p.Med[0], "bandage_item", out _gcBandage)) return Fail("绷带放不进第 1 页医疗品");
            if (!GcPut(p.Slot[1, 0], "kitchen_knife", out _gcKnife)) return Fail("厨刀放不进第 2 页左手");
            return true;
        }

        private static bool GcPut(GameInventory inv, string id, out GameItem item)
        {
            string w;
            item = GameBridge.DevStoreGive(id, out w);
            if (item == null) return false;
            GraphUtils.TryAcceptAll(inv, item, -1);
            return item.parentInventory == inv;
        }

        private static string GcState(GearCase.Parts p)
        {
            return "左手 " + (GearWindow.ItemIn(0) != null ? GearWindow.ItemIn(0).identifier : "空") + "；护甲 " + (GearWindow.ItemIn(2) != null ? GearWindow.ItemIn(2).identifier : "空")
                + "；绷带 " + GameBridge.DevWhere(_gcBandage) + "；第 " + (GearCase.Page(_gcBox) + 1) + " 页；砍刀在箱 " + (_gcMachete.parentInventory == (GameInventory)p.Slot[0, 0])
                + "，衬垫在箱 " + (_gcLining.parentInventory == (GameInventory)p.Slot[0, 2]) + "，绷带在箱 " + (_gcBandage.parentInventory == (GameInventory)p.Med[0])
                + "，厨刀在箱 " + (_gcKnife.parentInventory == (GameInventory)p.Slot[1, 0]);
        }


        private static void AddGearCaseSaveSteps(bool reload)
        {
            _room = "gearcase-save";
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "gs-home", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });
            if (reload)
                MCheck("gs-loaded", "读档后：箱子还在，选着第 2 页，砍刀、衬垫、绷带、厨刀都在原来那一页那一格", () =>
                {
                    GameItem box = null;
                    foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false)) if (GearCase.Is(it)) { box = it; break; }
                    if (box == null) return "不对：读档后店里没有装备箱";
                    GearCase.Parts p = GearCase.Of(box);
                    if (p == null) return "不对：读档后箱子没有格子";
                    Func<GameInventory, string> ids = inv =>
                    {
                        var l = new List<string>();
                        foreach (GameItem c in inv.childItems) if (c != null) l.Add(c.identifier);
                        return string.Join("+", l.ToArray());
                    };
                    string seen = "第 " + (GearCase.Page(box) + 1) + " 页；1 左手 " + ids(p.Slot[0, 0]) + "；1 护甲 " + ids(p.Slot[0, 2]) + "；1 医疗品 " + ids(p.Med[0]) + "；2 左手 " + ids(p.Slot[1, 0]);
                    bool ok = seen == "第 2 页；1 左手 combat_machete；1 护甲 " + ArmorDefs.Lining + "；1 医疗品 bandage_item；2 左手 kitchen_knife";
                    int tabs = p.Tabs.count;
                    string last = tabs == 6 ? ids(p.Slot[5, 0]) + "，页名 " + p.Tabs.GetCaption(5) : "没有第 6 页";
                    ok &= tabs == 6 && last == "kitchen_knife，页名 狙击";
                    seen += "；" + tabs + " 页；6 左手 " + last;
                    bool rowsOk = true;
                    for (int pg = 0; pg < tabs; pg++) rowsOk &= p.Med[pg].inventoryShape.height == 5;
                    ok &= rowsOk;
                    seen += "；医疗块 5 行 " + rowsOk;
                    return (ok ? "对" : "不对") + "：" + seen;
                });
            else
                MCheck("gs-save", "店里一只装备箱，两页里放四样、选第 2 页，存档", () =>
                {
                    if (!GcFillBox()) return "不对：箱子没摆出来：" + _why;
                    string bad = GcExpand();
                    if (bad != "") return "不对：" + bad;
                    GearCase.SetPage(_gcBox, 1);
                    bool saved;
                    string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·装备箱] " + t), out saved);
                    return (saved ? "对" : "不对") + "：" + GcState(GearCase.Of(_gcBox)) + "；存档：" + s;
                });
        }


        private static string GcExpand()
        {
            var rule = new GearCase.Rule();
            string w;
            int[] want = { 5, 6 };
            int[] rows = { 4, 5 };
            if (GearCase.MedRows(_gcBox) != 3 || GearCase.Of(_gcBox).Med[0].inventoryShape.height != 3) return "没放套件时医疗块不是 3 行";
            for (int k = 0; k < 2; k++)
            {
                GameItem kit = GameBridge.DevStoreGive(StorageExpansionHelper.IDENTIFIER, out w);
                if (kit == null) return "套件生成不了：" + w;
                if (!rule.IsDragged(kit) || rule.Can(kit, _gcBox) == RunSession.Active || !rule.Do(kit, _gcBox)) return "第 " + (k + 1) + " 个套件用不上去";
                if (GearCase.PageCount(_gcBox) != want[k] || GearCase.Of(_gcBox).Tabs.count != want[k]) return "第 " + (k + 1) + " 个套件以后页数不是 " + want[k];
                GearCase.Parts pp = GearCase.Of(_gcBox);
                for (int pg = 0; pg < want[k]; pg++)
                    if (pp.Med[pg].inventoryShape.height != rows[k] || pp.Med[pg].inventoryShape.width != GearCase.MedW) return "第 " + (k + 1) + " 个套件以后第 " + (pg + 1) + " 页医疗块不是 " + GearCase.MedW + "×" + rows[k];
            }
            GameItem more = GameBridge.DevStoreGive(StorageExpansionHelper.IDENTIFIER, out w);
            if (more == null) return "套件生成不了：" + w;
            if (rule.Can(more, _gcBox)) return "满六页了还收套件";
            more.Destroy();
            GameItem knife;
            if (!GcPut(GearCase.Of(_gcBox).Slot[5, 0], "kitchen_knife", out knife)) return "第 6 页左手放不进厨刀";
            GearCase.SetPage(_gcBox, 5);
            GearCase.SetPageName(_gcBox, 5, "狙击");
            if (GearCase.Page(_gcBox) != 5 || GearCase.Of(_gcBox).Tabs.selected != 5) return "选不到第 6 页";
            return "";
        }

        private static void AddGearCaseSteps()
        {
            _steps.Add(new Step
            {
                Slug = "gc-accepts", Name = "六格各收各的：手上收刀不收绷带，护甲收衬垫不收刀，医疗品那块收医疗品和子弹", Shot = false,
                Stage = GcSetup,
                Check = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    bool ok = GearCase.Accepts(0, _gcKnife) && !GearCase.Accepts(0, _gcBandage) && GearCase.Accepts(2, _gcLining) && !GearCase.Accepts(2, _gcKnife)
                        && !GearCase.Accepts(4, _gcLining) && !p.Med[2].mayInventoryAddItemFunc(_gcKnife, p.Med[2]) && !GearCase.Accepts(0, _gcBox);
                    string w;
                    GameItem ammo = GameBridge.DevStoreGive("small_pistol_ammo", out w);
                    bool ammoOk = ammo != null && p.Med[2].mayInventoryAddItemFunc(ammo, p.Med[2]) && !GearCase.Accepts(0, ammo);
                    if (ammo != null) ammo.Destroy();
                    return (ok && ammoOk ? "对" : "不对") + "：" + GcState(p) + "；备弹进医疗块 " + ammoOk;
                }
            });
            _steps.Add(new Step
            {
                Slug = "gc-window", Name = "箱子打开：原版页签三个，六格加医疗品一块，只显示第 1 页", Pause = 1f,
                Look = "一个'夜行装备箱'窗口，上面是和原版储藏区一样的页签'标签页1/2/3'、第 1 个亮着：左手砍刀、右手空、辅助空、医疗品一块里有绷带；下一行护甲里有衬垫、另两格空；没有别的页的格子露出来、没压住没出界",
                Stage = () => { RunSession.OpenShelf(); if (!StoreShelf.IsOpen) return Fail("库存打不开"); _gcBox.contentWindow.Show(); _gcBox.contentWindow.Center(); return true; },
                Check = () => (_gcBox.contentWindow.IsVisible() ? "对" : "不对") + "：窗口 " + _gcBox.contentWindow.widthPixels + "×" + _gcBox.contentWindow.heightPixels
            });
            _steps.Add(new Step
            {
                Slug = "gc-window-2", Name = "点第 2 页：只剩第 2 页的格子，左手是厨刀", Pause = 1f,
                Look = "同一个窗口、第 2 个页签亮着：左手一把厨刀，别的格子和医疗品都是空的",
                Stage = () => { GearCase.SetPage(_gcBox, 1); return true; },
                Check = () => (GearCase.Page(_gcBox) == 1 ? "对" : "不对") + "：第 " + (GearCase.Page(_gcBox) + 1) + " 页"
            });
            _steps.Add(new Step
            {
                Slug = "gc-expand", Name = "扩建套件拖上去：3 页变 5 页，再一个变 6 页，第三个不收；第 6 页能放东西，页签能改名", Pause = 1f,
                Look = "同一个窗口六个页签、最后一个叫'狙击'并亮着：左手一把厨刀；页签没出窗口、格子没压住",
                Stage = () => { _gcNote = GcExpand(); _gcBox.contentWindow.Center(); return true; },
                Check = () => (_gcNote == "" ? "对" : "不对") + "：" + GearCase.PageCount(_gcBox) + " 页 " + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-equip", Name = "目标板上点'整备'：库存、背包、装备窗口一起开着，第 1 页的砍刀、衬垫、绷带已经在身上", Pause = 1.5f,
                Look = "目标板让位：屏幕右边整列，标题是地点名，六个页签名按钮竖着排、第 1 个标着选中，列的最下面'返回''出发'；库存窗口、背包、装备窗口都开着，装备窗口左手砍刀、护甲格衬垫；没压住没出界",
                Stage = () =>
                {
                    GearCase.SetPage(_gcBox, 0);
                    _gcBox.contentWindow.Hide();
                    StoreShelf.Close("测试");
                    TargetBoard.SetShown(true);
                    return RunSession.DevOpenPack() || Fail("整备打不开");
                },
                Check = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    bool ok = GearWindow.ItemIn(0) == _gcMachete && GearWindow.ItemIn(2) == _gcLining && GameBridge.DevWhere(_gcBandage) == "背包";
                    return (ok ? "对" : "不对") + "：" + GcState(p);
                }
            });
            _steps.Add(new Step
            {
                Slug = "gc-switch", Name = "整备里点第 2 页：第 1 页的三样回到箱里原格，第 2 页的厨刀上手", Pause = 1.5f,
                Look = "右边那一列第 2 页标着选中；装备窗口左手是厨刀、护甲格空；库存和背包照旧开着",
                Stage = () => { RunSession.PickCasePage(1); return true; },
                Check = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    bool ok = GearWindow.ItemIn(0) == _gcKnife && GearWindow.ItemIn(2) == null
                        && _gcMachete.parentInventory == (GameInventory)p.Slot[0, 0] && _gcLining.parentInventory == (GameInventory)p.Slot[0, 2] && _gcBandage.parentInventory == (GameInventory)p.Med[0];
                    return (ok ? "对" : "不对") + "：" + GcState(p);
                }
            });
            _steps.Add(new Step
            {
                Slug = "gc-back", Name = "整备里点'返回'：回到目标板；再点'整备'身上还是第 2 页的厨刀，不重新拿一遍", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    RunSession.DevPackBack();
                    _gcNote = StoreShelf.IsOpen ? "返回后库存还开着" : "";
                    if (!RunSession.DevOpenPack()) _gcNote += "；整备再打不开";
                    return true;
                },
                Check = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    bool ok = _gcNote == "" && GearWindow.ItemIn(0) == _gcKnife && _gcMachete.parentInventory == (GameInventory)p.Slot[0, 0];
                    return (ok ? "对" : "不对") + "：" + _gcNote + " " + GcState(p);
                }
            });
            _steps.Add(new Step
            {
                Slug = "gc-preset", Name = "补齐装备不从装备箱里拿（单子里写砍刀，店里只有箱里那把）", Shot = false, Pause = 1f,
                Stage = () => { _gcNote = RunSession.DevPullPreset("combat_machete=1"); return true; },
                Check = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    bool ok = _gcMachete.parentInventory == (GameInventory)p.Slot[0, 0];
                    return (ok ? "对" : "不对") + "：" + GcState(p) + "；提示 '" + _gcNote.Replace("\n", " ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "gc-go", Name = "整备里点'出发'：到路线图，库存窗口收了，厨刀在手上", Pause = 2f,
                Look = "路线图，右边整备那一列和库存窗口都不在了",
                Stage = () => { _gcNote = RunSession.DevPackGo() ? "" : "没到路线图"; return true; },
                Check = () => (_gcNote == "" && !StoreShelf.IsOpen && GearWindow.ItemIn(0) == _gcKnife ? "对" : "不对") + "：" + _gcNote + " " + GcState(GearCase.Of(_gcBox))
            });
            _steps.Add(new Step
            {
                Slug = "gc-home", Name = "回店：上身的回到箱子里原来那一页那一格", Shot = false, Pause = 1f,
                Stage = () => { StoreShelf.Close("测试"); HomeReturn.ReturnCarried(); return true; },
                Check = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    bool ok = _gcKnife.parentInventory == (GameInventory)p.Slot[1, 0] && GearWindow.ItemIn(0) == null;
                    return (ok ? "对" : "不对") + "：" + GcState(p);
                }
            });
            _steps.Add(new Step
            {
                Slug = "gc-drop", Name = "掉落：店里有箱子时不掉；没有时能放进这一趟某只箱子，只放一只", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    if (!RunSession.DevStage("route", 0)) return Fail("摆不出路线图");
                    int had = RunSession.DevCaseDrops();
                    _gcNote = "店里有箱子时 " + had;
                    foreach (GameItem it in new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems())) if (GearCase.Is(it)) it.Destroy();
                    return true;
                },
                Check = () =>
                {
                    int n = RunSession.DevCaseDrops();
                    bool ok = _gcNote == "店里有箱子时 0" && n == 1;
                    return (ok ? "对" : "不对") + "：" + _gcNote + "；没有箱子时 " + n;
                }
            });
            AddGearCaseTwoHandSteps();
            AddGearCaseWindowSteps();
            AddGearCaseReturnSteps();
        }

        private static string GcLabel(GearCase.Parts p, int page, int hand)
        {
            MachineryPanel m = p.Panels[page][hand];
            return m != null && m.label != null ? m.label.GetText() : "?";
        }


        private static string GcTwoHand(int page, int hand, string first, string second, out bool firstIn, out bool secondIn)
        {
            GearCase.Parts p = GearCase.Of(_gcBox);
            for (int h = 0; h < 2; h++) { GameItem old = p.Slot[page, h].childItem; if (old != null) old.Destroy(); }
            GearCase.SetPage(_gcBox, page);
            GameItem a, b;
            firstIn = GcPut(p.Slot[page, hand], first, out a);
            secondIn = GcPut(p.Slot[page, 1 - hand], second, out b);
            if (!secondIn && b != null) b.Destroy();
            return "先放 " + first + " " + (firstIn ? "收下" : "没收") + "，另一只手放 " + second + " " + (secondIn ? "收下" : "没收")
                + "；标签 '" + GcLabel(p, page, 0) + "' '" + GcLabel(p, page, 1) + "'";
        }


        private static void AddGearCaseTwoHandSteps()
        {
            _steps.Add(new Step
            {
                Slug = "gc-2h-left", Name = "第 1 页左手放霰弹枪：右手格写'双手持握'、不收厨刀", Pause = 1.5f,
                Look = "'夜行装备箱'窗口第 1 页：左手一把霰弹枪；右手那一格顶上标签'双手持握'、格子里是这把枪的灰图、没有厨刀；没压住没出界",
                Stage = () =>
                {
                    if (!GcSetup()) return false;
                    bool a, b;
                    _gcNote = GcTwoHand(0, 0, "shotgun", "kitchen_knife", out a, out b);
                    _gcNote = (a && !b ? "" : "!") + _gcNote;
                    RunSession.OpenShelf();
                    _gcBox.contentWindow.Show(); _gcBox.contentWindow.Center();
                    return true;
                },
                Check = () => (!_gcNote.StartsWith("!") && GcLabel(GearCase.Of(_gcBox), 0, 1) == "双手持握" && GcLabel(GearCase.Of(_gcBox), 0, 0) == "左手" ? "对" : "不对") + "：" + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-2h-right", Name = "第 2 页右手放霰弹枪：左手格写'双手持握'、不收厨刀", Pause = 1.5f,
                Look = "第 2 页：右手一把霰弹枪；左手那一格顶上标签'双手持握'、格子里是这把枪的灰图；没压住没出界",
                Stage = () =>
                {
                    bool a, b;
                    _gcNote = GcTwoHand(1, 1, "shotgun", "kitchen_knife", out a, out b);
                    _gcNote = (a && !b ? "" : "!") + _gcNote;
                    return true;
                },
                Check = () => (!_gcNote.StartsWith("!") && GcLabel(GearCase.Of(_gcBox), 1, 0) == "双手持握" ? "对" : "不对") + "：" + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-2h-self", Name = "第 3 页左手已有厨刀：右手不收霰弹枪；两只手都收厨刀", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    bool a, b, c, d;
                    string one = GcTwoHand(2, 0, "kitchen_knife", "shotgun", out a, out b);
                    string two = GcTwoHand(2, 0, "kitchen_knife", "kitchen_knife", out c, out d);
                    _gcNote = (a && !b && c && d ? "" : "!") + one + "；" + two;
                    return true;
                },
                Check = () => (!_gcNote.StartsWith("!") && GcLabel(GearCase.Of(_gcBox), 2, 1) == "右手" ? "对" : "不对") + "：" + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-plate", Name = "第 3 页护甲格放了一块板：另一格不收第二块、不收插着板的背心，收韧棉衬垫（看板 1241）", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    GearCase.SetPage(_gcBox, 2);
                    GameItem first, second, lining, vest;
                    bool one = GcPut(p.Slot[2, 2], ArmorDefs.PlateStandard, out first);
                    bool two = GcPut(p.Slot[2, 3], ArmorDefs.PlateLight, out second);
                    if (!two && second != null) second.Destroy();
                    bool soft = GcPut(p.Slot[2, 3], ArmorDefs.Lining, out lining);
                    if (lining != null) lining.Destroy();
                    string w;
                    vest = GameBridge.DevStoreGive(ArmorDefs.Vest, out w);
                    GameItem inside = GameBridge.DevStoreGive(ArmorDefs.PlateLight, out w);
                    List<GameInventory> invs = vest == null ? null : GearWindow.PlateInventories(vest);
                    if (inside == null || invs == null || invs.Count != 1) return Fail("背心插板摆不出来");
                    invs[0].TryAcceptAll(inside);
                    if (GearWindow.PlateOfVest(vest) != inside) return Fail("板没插进背心");
                    GraphUtils.TryAcceptAll(p.Slot[2, 3], vest, -1);
                    bool carrier = vest.parentInventory == (GameInventory)p.Slot[2, 3];
                    vest.Destroy();

                    GameItem empty = GameBridge.DevStoreGive(ArmorDefs.Vest, out w), spare = GameBridge.DevStoreGive(ArmorDefs.PlateLight, out w);
                    if (first == null || empty == null || spare == null) return Fail("空背心插板摆不出来");
                    DragRules.Attach(empty);
                    Func<bool> fits = () => empty.TryFindOneValidInventorySlot(spare) != null;
                    bool inStore = fits();
                    GraphUtils.TryAcceptAll(p.Slot[2, 3], empty, -1);
                    if (empty.parentInventory != (GameInventory)p.Slot[2, 3]) return Fail("空背心放不进护甲格");
                    bool paired = fits();
                    p.Slot[2, 2].Expel(first);
                    first.Destroy();
                    bool alone = fits();
                    empty.Destroy();
                    spare.Destroy();
                    _gcNote = (one && !two && soft && !carrier && inStore && !paired && alone ? "" : "!") + "第一块板收 " + one + "；第二块收 " + two + "（该不收）；衬垫收 " + soft + "；插着板的背心收 " + carrier + "（该不收）"
                        + "；空背心收板：店里 " + inStore + "，箱里另一格有板 " + paired + "（该不收），板拿走后 " + alone;
                    return true;
                },
                Check = () => (!_gcNote.StartsWith("!") ? "对" : "不对") + "：" + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-2h-clear", Name = "第 1 页把霰弹枪拿走：右手格标签回到'右手'，收得下厨刀", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    GearCase.SetPage(_gcBox, 0);
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    GameItem gun = p.Slot[0, 0].childItem;
                    if (gun != null) p.Slot[0, 0].Expel(gun);
                    GameItem k;
                    bool ok = p.Slot[0, 0].childItem == null && GcLabel(p, 0, 1) == "右手" && GcPut(p.Slot[0, 1], "kitchen_knife", out k);
                    _gcNote = (ok ? "" : "!") + "标签 '" + GcLabel(p, 0, 1) + "'";
                    if (gun != null) gun.Destroy();
                    return true;
                },
                Check = () => (!_gcNote.StartsWith("!") ? "对" : "不对") + "：" + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-2h-old", Name = "老存档里左手厨刀、右手霰弹枪的一页：整备时霰弹枪上手，厨刀送回店里并写明放到哪", Pause = 1.5f,
                Look = "整备页、装备窗口：右手霰弹枪、左手格'双手持握'加灰图；右边那一列里写着厨刀与双手武器同页、已放回哪里；字没出界",
                Stage = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    for (int h = 0; h < 2; h++) { GameItem old = p.Slot[0, h].childItem; if (old != null) old.Destroy(); }
                    string w;
                    _gcKnife = GameBridge.DevStoreGive("kitchen_knife", out w);
                    _gcMachete = GameBridge.DevStoreGive("shotgun", out w);
                    if (_gcKnife == null || _gcMachete == null) return Fail(w);

                    _gcKnife.parentInventory.Expel(_gcKnife);
                    p.Slot[0, 0].UncheckedAccept(_gcKnife);
                    _gcMachete.parentInventory.Expel(_gcMachete);
                    p.Slot[0, 1].UncheckedAccept(_gcMachete);
                    if (p.Slot[0, 0].childItem != _gcKnife || p.Slot[0, 1].childItem != _gcMachete) return Fail("老存档那一页摆不出来");
                    GearCase.SetPage(_gcBox, 0);
                    _gcBox.contentWindow.Hide();
                    StoreShelf.Close("测试");
                    TargetBoard.SetShown(true);
                    return RunSession.DevOpenPack() || Fail("整备打不开");
                },
                Check = () =>
                {
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    bool ok = GearWindow.ItemIn(1) == _gcMachete && GearWindow.ItemIn(0) == null
                        && _gcKnife.parentInventory != null && !GearCase.Inside(_gcKnife) && !DevSpots.OnBody(_gcKnife)
                        && RunSession.DevCaseNote.Contains(_gcKnife.name) && RunSession.DevCaseNote.Contains("双手");
                    return (ok ? "对" : "不对") + "：左手 " + (GearWindow.ItemIn(0) != null ? GearWindow.ItemIn(0).identifier : "空") + "；右手 " + (GearWindow.ItemIn(1) != null ? GearWindow.ItemIn(1).identifier : "空")
                        + "；厨刀在箱 " + GearCase.Inside(_gcKnife) + "；提示 '" + RunSession.DevCaseNote + "'";
                }
            });
        }

        private static GameItem _gcRifle, _gcPistol, _gcSpare;


        private static bool GcGunSetup(string first)
        {
            if (!GcSetup()) return false;
            GearCase.Parts p = GearCase.Of(_gcBox);
            _gcMachete.Destroy();
            _gcKnife.Destroy();
            if (!GcPut(p.Slot[0, 0], first, out _gcRifle)) return Fail(first + " 放不进第 1 页左手");
            if (!GcPut(p.Slot[1, 0], "handmade_pistol", out _gcPistol)) return Fail("手枪放不进第 2 页左手");
            GearCase.SetPage(_gcBox, 0);
            _gcBox.contentWindow.Hide();
            StoreShelf.Close("测试");
            TargetBoard.SetShown(true);
            return RunSession.DevOpenPack() || Fail("整备打不开");
        }

        private static string GcGunWhere()
        {
            GearCase.Parts p = GearCase.Of(_gcBox);
            Func<GameItem, GameInventory, string> at = (it, home) => it == null ? "没有这件" : it.parentInventory == home ? "在箱里原格"
                : it.parentInventory == null ? "哪里都不在" : HomeReturn.PlaceName(it.parentInventory);
            return "第 1 页那把 " + at(_gcRifle, p.Slot[0, 0]) + "；第 2 页手枪 " + at(_gcPistol, p.Slot[1, 0]) + "；" + _gcNote;
        }


        private static void AddGearCaseReturnSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "gc-again", Name = "整备换到第 2 页（巡夜人回箱），放下手枪、手动把巡夜人拿回手上：原处还记着", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    if (!GcGunSetup("nightrun.gun_meridian_rifle")) return false;
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    RunSession.PickCasePage(1);
                    bool back = _gcRifle.parentInventory == (GameInventory)p.Slot[0, 0] && GearWindow.ItemIn(0) == _gcPistol;
                    GraphUtils.TryAcceptAll(p.Slot[1, 0], _gcPistol, -1);
                    bool on = GearWindow.PutInSlot(0, _gcRifle);
                    _gcNote = "换页后巡夜人回箱 " + back + "；手动上手 " + on;
                    return back && on || Fail(_gcNote);
                },
                Check = () => (HomeReturn.DevHasSpot(_gcRifle) ? "对" : "不对") + "：巡夜人记着原处 " + HomeReturn.DevHasSpot(_gcRifle) + "；" + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-again-home", Name = "出发、回店：巡夜人回到箱子第 1 页原来那格", Shot = false, Pause = 5f,
                Stage = () =>
                {
                    if (!RunSession.DevPackGo()) return Fail("没到路线图");
                    RunSession.DevHomeDirect();
                    return true;
                },
                Check = () => (_gcRifle.parentInventory == (GameInventory)GearCase.Of(_gcBox).Slot[0, 0] ? "对" : "不对") + "：巡夜人走的回店；" + GcGunWhere()
            });
            _steps.Add(new Step
            {
                Slug = "gc-out1", Name = "回店以后再出门", Shot = false, Pause = 7f,
                Stage = () => { if (!RunSession.Active) DevPanel.ForceTravel(); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "gc-swap", Name = "夜行途中把装备箱的枪拿下来放进背包、换上另一把：两把都不丢", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    if (!GcGunSetup("handmade_pistol")) return false;
                    string w;
                    _gcSpare = GameBridge.DevStoreGive("handmade_pistol", out w);
                    if (_gcSpare == null) return Fail(w);
                    StoreShelf.TakeOut(_gcSpare);
                    if (!GameBridge.PlaceOnBody(_gcSpare, -1, out w)) return Fail("第二把放不上身：" + w);
                    if (!RunSession.DevPackGo()) return Fail("没到路线图");
                    GameItem pack = EmporiumEntry.Instance.afterhourPocketSlotInvBackpack.childItem;
                    if (_gcSpare.parentInventory == null) return Fail("第二把不见了");
                    GraphUtils.TryAcceptAll(pack, _gcRifle, -1);
                    if (GearWindow.ItemIn(0) != null && GearWindow.ItemIn(0) != _gcSpare) return Fail("左手没腾出来");
                    if (GearWindow.ItemIn(0) == null && GearWindow.ItemIn(1) != _gcSpare && !GearWindow.PutInSlot(0, _gcSpare)) return Fail("换不上第二把");
                    _gcNote = "途中：箱里那把在" + GameBridge.DevWhere(_gcRifle);
                    return true;
                },
                Check = () => (GameBridge.DevWhere(_gcRifle) == "背包" ? "对" : "不对") + "：" + _gcNote
            });
            _steps.Add(new Step
            {
                Slug = "gc-swap-home", Name = "回店：箱里那把回箱子原格，另一把也在店里", Shot = false, Pause = 5f,
                Stage = () => { RunSession.DevHomeDirect(); return true; },
                Check = () => (_gcRifle.parentInventory == (GameInventory)GearCase.Of(_gcBox).Slot[0, 0] && _gcSpare.parentInventory != null && !DevSpots.OnBody(_gcSpare) ? "对" : "不对")
                    + "：" + GcGunWhere() + "；另一把在" + (_gcSpare.parentInventory != null ? HomeReturn.PlaceName(_gcSpare.parentInventory) : "哪里都不在")
            });
            _steps.Add(new Step
            {
                Slug = "gc-out2", Name = "回店以后再出门", Shot = false, Pause = 7f,
                Stage = () => { if (!RunSession.Active) DevPanel.ForceTravel(); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "gc-med", Name = "整备换页再换回来、出发、回店：医疗品回箱里原处", Shot = false, Pause = 5f,
                Stage = () =>
                {
                    if (!GcGunSetup("handmade_pistol")) return false;
                    RunSession.PickCasePage(1);
                    RunSession.PickCasePage(0);
                    if (!RunSession.DevPackGo()) return Fail("没到路线图");
                    RunSession.DevHomeDirect();
                    return true;
                },
                Check = () => (_gcBandage.parentInventory == (GameInventory)GearCase.Of(_gcBox).Med[0] && _gcRifle.parentInventory == (GameInventory)GearCase.Of(_gcBox).Slot[0, 0] ? "对" : "不对")
                    + "：医疗品走的回店；绷带" + GameBridge.DevWhere(_gcBandage) + "；" + GcGunWhere()
            });
            _steps.Add(new Step
            {
                Slug = "gc-out3", Name = "回店以后再出门", Shot = false, Pause = 7f,
                Stage = () => { if (!RunSession.Active) DevPanel.ForceTravel(); return true; }
            });
            AddGcPlateOld("gc-plate-old", "老存档里一页已经摆了两块板：整备只穿上一块，出发、回店两块都还在", false);
            _steps.Add(new Step
            {
                Slug = "gc-out4", Name = "回店以后再出门", Shot = false, Pause = 7f,
                Stage = () => { if (!RunSession.Active) DevPanel.ForceTravel(); return true; }
            });
            AddGcPlateOld("gc-plate-old-vest", "老存档里一页是一块板加插着板的背心：整备只穿上一块，回店后三件都在、背心里的板没掉（看板 1280）", true);
        }

        private static void AddGcPlateOld(string slug, string name, bool inVest)
        {
            GameItem inside = null;
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = false, Pause = 5f,
                Stage = () =>
                {
                    if (!GcSetup()) return false;
                    GearCase.Parts p = GearCase.Of(_gcBox);
                    string w;
                    GameItem a = GameBridge.DevStoreGive(ArmorDefs.PlateStandard, out w), b = GameBridge.DevStoreGive(inVest ? ArmorDefs.Vest : ArmorDefs.PlateLight, out w);
                    if (a == null || b == null) return Fail(w);
                    inside = null;

                    _gcLining.Destroy();
                    a.parentInventory.Expel(a);
                    p.Slot[0, 2].UncheckedAccept(a);
                    if (inVest)
                    {

                        inside = GameBridge.DevStoreGive(ArmorDefs.PlateLight, out w);
                        List<GameInventory> invs = GearWindow.PlateInventories(b);
                        if (inside == null || invs.Count != 1) return Fail("背心插板摆不出来：板 " + (inside != null) + "（" + w + "），背心里 " + invs.Count + " 个格子");
                        invs[0].TryAcceptAll(inside);
                        if (GearWindow.PlateOfVest(b) != inside) return Fail("板没插进背心");
                    }
                    b.parentInventory.Expel(b);
                    p.Slot[0, 3].UncheckedAccept(b);
                    GearCase.SetPage(_gcBox, 0);
                    _gcBox.contentWindow.Hide();
                    StoreShelf.Close("测试");
                    TargetBoard.SetShown(true);
                    if (!RunSession.DevOpenPack()) return Fail("整备打不开");
                    int worn = GearWindow.PlatesWorn(null);
                    if (!RunSession.DevPackGo()) return Fail("没到路线图");
                    RunSession.DevHomeDirect();
                    _gcOldWorn = worn;
                    _gcOldA = a;
                    _gcOldB = b;
                    return true;
                },

                Check = () =>
                {
                    List<GameItem> owned = EmporiumEntry.Instance.GetAllOwnedItems(false, false).ToList();
                    bool both = new[] { _gcOldA, _gcOldB }.All(x => owned.Contains(x) || GearCase.Inside(x));
                    bool kept = !inVest || GearWindow.PlateOfVest(_gcOldB) == inside;
                    return (_gcOldWorn == 1 && both && kept ? "对" : "不对") + "：整备穿上 " + _gcOldWorn + " 块；回店后两件都在 " + both
                        + (inVest ? "；背心里的板还在 " + kept : "")
                        + "：一件 " + GameBridge.DevWhere(_gcOldA) + "，另一件 " + GameBridge.DevWhere(_gcOldB);
                }
            });
        }

        private static Vector2 _gcHome, _gcPlaced;
        private static int _gcCols, _gcRows;


        private static void AddGearCaseWindowSteps()
        {
            Func<PixelWindow> win = () => EmporiumEntry.Instance.invWindow;
            _steps.Add(new Step
            {
                Slug = "gc-big", Name = "主库存加大一行一列，整备开着：库存窗口还在上面", Pause = 1.5f,
                Look = "整备页：库存窗口在背包窗口上方，右边整备那一列没被盖住、没出屏",
                Stage = () =>
                {
                    if (!GcSetup()) return false;
                    StoreShelf.Close("测试");
                    _gcBox.contentWindow.Hide();
                    GameGridInventory grid = EmporiumEntry.Instance.invElement;
                    _gcCols = grid.inventoryShape.width; _gcRows = grid.inventoryShape.height;
                    grid.SetShape(_gcCols + 1, _gcRows + 1);
                    win().Validate();
                    EmporiumEntry.Instance.Validate(true);
                    _gcHome = win().rectTransform.anchoredPosition;
                    TargetBoard.SetShown(true);
                    return RunSession.DevOpenPack() || Fail("整备打不开");
                },
                Check = () =>
                {
                    _gcPlaced = win().rectTransform.anchoredPosition;
                    return (_gcPlaced != _gcHome ? "对" : "不对") + "：格子 " + _gcCols + "×" + _gcRows + " 加大到 " + (_gcCols + 1) + "×" + (_gcRows + 1) + "；原位 " + _gcHome + "，摆到 " + _gcPlaced + "；" + StoreShelf.Describe();
                }
            });
            _steps.Add(new Step
            {
                Slug = "gc-putback", Name = "窗口被别的 mod 放回原位：整备把它摆回上面", Pause = 1.5f,
                Look = "整备页：库存窗口在背包窗口上方，没有停在原来的位置挡住整备",
                Stage = () => { EmporiumEntry.Instance.Validate(true); return true; },
                Check = () => ((win().rectTransform.anchoredPosition - _gcPlaced).sqrMagnitude < 1f ? "对" : "不对") + "：窗口停在原位还是摆回去了：现在 " + win().rectTransform.anchoredPosition + "，该在 " + _gcPlaced
            });
            _steps.Add(new Step
            {
                Slug = "gc-dragged", Name = "玩家自己拖开库存窗口：不拽回来", Shot = false, Pause = 1.5f,
                Stage = () => { win().rectTransform.anchoredPosition = _gcPlaced + new Vector2(150f, -60f); return true; },
                Check = () =>
                {
                    Vector2 now = win().rectTransform.anchoredPosition;
                    bool ok = (now - _gcPlaced - new Vector2(150f, -60f)).sqrMagnitude < 1f;
                    StoreShelf.Close("测试");
                    EmporiumEntry.Instance.invElement.SetShape(_gcCols, _gcRows);
                    return (ok ? "对" : "不对") + "：拖开后在 " + now;
                }
            });
        }
    }
}
#endif
