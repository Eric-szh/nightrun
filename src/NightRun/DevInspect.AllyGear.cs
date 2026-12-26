#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{
    using Row = Dictionary<string, object>;







    internal static partial class DevInspect
    {
        private const string AgMod = "nr_dev_gear", AgHp = "NR_DEV_ALLY_HP", AgScrap = "scrap_metal";
        private const string AgOne = "放-废金属", AgTwo = "放-废金属二", AgVest = "放-背心", AgIn = "放-背心里的绷带";
        private static int _agMetal;
        private static Pos _agAt;

        private static void AgRegister()
        {
            ModRegistry.Remove(AgMod);
            ((Action<string, string, Row>)GunApi.Lookup("register_ally"))(AgMod, "post", new Row
            {
                { "name", "nightrun.battle.unit_carrier" }, { "picture", "nr_scav" }, { "hp", 40 }, { "ap", 2 }
            });
            var item = (Action<string, string, Row>)GunApi.Lookup("register_ally_item");
            Func<Row, Row> read = x =>
            {
                int n = ((GameItem)x["item"]).GetTagReadonly(AgHp).GetInt();
                return n > 0 ? new Row { { "hp", n } } : new Row();
            };
            Action<Row> write = x => ((GameItem)x["item"]).ModifyTag(AgHp, t => t.Enable().SetInt((int)x["hp"]));
            item(AgMod, AgScrap, new Row { { "ally", "post" }, { "read", read }, { "write", write } });
            item(AgMod, Abilities.FirstAidVestId, new Row { { "ally", "post" }, { "from", "backpack" } });
            item(AgMod, "stun_gun", new Row { { "ally", "post" }, { "from", "backpack" }, { "cell", true } });
            var act = (Action<string, string, Row, Action<Row>>)GunApi.Lookup("register_action");
            Func<object, string, Row, bool> does = (ctx, name, row) =>
            {
                Row r = ((Func<Row, Row>)((Row)ctx)[name])(row);
                bool ok = r.ContainsKey("ok") && (bool)r["ok"];
                if (!ok) ((Func<Row, Row>)((Row)ctx)["refuse"])(new Row());
                return ok;
            };
            act(AgMod, "out", new Row { { "name", "nightrun.skill.breathe" }, { "pick", "near" }, { "from_item", new[] { AgScrap, Abilities.FirstAidVestId, "stun_gun" } } },
                ctx => does(ctx, "place", new Row { { "item", ctx["item"] }, { "cell", ctx["cell"] } }));
            act(AgMod, "back", new Row { { "name", "nightrun.battle.btn_attack" }, { "pick", "unit" }, { "side", "ally" }, { "range", 30 } },
                ctx => does(ctx, "take_back", new Row { { "target", ctx["target"] } }));
            act(AgMod, "use", new Row { { "name", "nightrun.skill.breathe" }, { "ap", 0 }, { "pick", "unit" }, { "side", "ally" }, { "range", 30 } },
                ctx => ((Func<Row, Row>)((Row)ctx)["drain"])(new Row { { "target", ctx["target"] }, { "amount", 30 } }));
            act(AgMod, "swap", new Row { { "name", "nightrun.skill.breathe" }, { "ap", 0 }, { "pick", "unit" }, { "side", "ally" }, { "range", 30 } },
                ctx =>
                {
                    Row r = ((Func<Row, Row>)((Row)ctx)["swap_cell"])(new Row { { "target", ctx["target"] } });
                    if (!(bool)r["ok"]) ((Func<Row, Row>)((Row)ctx)["refuse"])(new Row { { "why", "nightrun.turret.no_spare" } });
                });
        }

        private static void AgHint(string want) { FtNeed(BattleView.DevHint == want, "提示行 '" + BattleView.DevHint + "'，该是 '" + want + "'"); }


        private static void AgStuck()
        {
            GameItem it = Ft(AgCell), old = GameBridge.CellIn(Ft(AgZap));
            FtNeed(old != null && it != null && old != it, "里面和备用的电池认不出来，试不到");
            int was = AgPower(AgCell);
            FtEnergy(it, 100);
            var fill = new List<GameItem>();
            for (int k = 0; k < 400; k++)
            {
                GameItem f = GameBridge.DevSpawnFound("energy_credit_dis");
                if (f == null) break;
                FtEnergy(f, 0);
                if (!GameBridge.DevIntoPack(f)) GameBridge.DevIntoPocket(f);
                fill.Add(f);
            }
            RunSession.DevRefreshCells();
            int spares = RunSession.Current.Hero.Cells.Count, inside = GameBridge.ChargeOf(old, RunSession.Config).Energy;
            GameInventory at = it.parentInventory;
            GameBridge.DevCellShapeDiff = true;
            try { AgOn("swap", AgZap); }
            finally { GameBridge.DevCellShapeDiff = false; }
            AgHint(Loc.T("nightrun.battle.cell_no_room", old.name));
            FtNeed(GameBridge.CellIn(Ft(AgZap)) == old && it.parentInventory == at, "放不下，东西却挪了");
            FtNeed(GameBridge.ChargeOf(old, RunSession.Config).Energy == inside && AgPack(AgZap).Cell.Energy == inside, "放不下，电量却变了");
            FtNeed(RunSession.Current.Hero.Cells.Count == spares, "放不下，备用电池却从 " + spares + " 变成 " + RunSession.Current.Hero.Cells.Count);
            foreach (GameItem f in fill) f.Destroy();
            FtEnergy(it, was);
            RunSession.DevRefreshCells();
        }



        private static AllyPack AgPack(string key) { GameItem it = Ft(key); return it != null ? AllyPacksState.Of(RunSession.LastBag, it.uniqueId) : null; }
        private static Unit AgUnit(Battle b, string key) { AllyPack p = AgPack(key); return p != null ? AllyItems.UnitOf(b, p) : null; }
        private static int AgMetal() { int n; FtTotals().TryGetValue(AgScrap, out n); return n - _agMetal; }
        private static void AgCount(int want) { FtNeed(AgMetal() == want, "废金属该有 " + want + " 份，数出 " + AgMetal()); }
        private static void AgAt(string key, PackAt at) { AllyPack p = AgPack(key); FtNeed(p != null && p.At == at, key + " 该在 " + at + "，账上是 " + (p != null ? p.At.ToString() : "没有")); }





        private static void AgLocked(string key)
        {
            GameItem it = Ft(key);
            FtNeed(!it.MayRemove(), key + " 问能不能拿走，说能");

            if (it.contentWindow == null) return;
            it.contentWindow.Show();
            FtNeed(!it.contentWindow.IsVisible(), key + " 锁着还打得开");
            GameItem more = FtOwn("放-塞进去的", "bandage_item", null);
            foreach (GameInventory inv in GraphUtils.FindAllChildrenType<GameInventory>(it.contentWindow))
                FtNeed(inv.mayInventoryAddItemFunc != null && !inv.mayInventoryAddItemFunc(more, inv), key + " 锁着还收东西");
            more.Destroy();
            _ft.Remove("放-塞进去的");
        }

        private static void AgDim(string key, bool dim)
        {
            var el = Ft(key) as GameItemElement;
            var g = el != null && el.rectTransform != null ? el.rectTransform.GetComponent<UnityEngine.CanvasGroup>() : null;
            FtNeed(dim ? g != null && g.alpha < 0.5f : g == null || g.alpha > 0.9f, key + (dim ? " 没画暗" : " 还是暗的"));
        }


        private static int AgTags()
        {
            string tag = Loc.T("nightrun.route.left_tag");
            return UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshProUGUI>().Count(x => x.text == tag);
        }




        private static void AgStart(string p, string perk = null, bool insured = false, int metal = 1, bool vest = false)
        {
            RsStart(p, RsRat, perk, "挨着的两间普通房", r => RsTwoRooms(r) && (_rsExit = 0) == 0, insured);
            FtCheck(p + "-bring", "废金属放进辅助格", TillRoute, () =>
            {
                AgRegister();
                _agMetal = FtTotals().TryGetValue(AgScrap, out _agMetal) ? _agMetal : 0;
                AgPut(AgOne, GearWindow.FirstUtilitySlot);
                if (metal > 1) AgPut(AgTwo, GearWindow.FirstUtilitySlot + 1);
                if (vest)
                {
                    FtOwn(AgVest, Abilities.FirstAidVestId, Ft("背包-自己的大背包"));
                    FtOwn(AgIn, "bandage_item", FtVest(Ft(AgVest)));
                }
            });
        }

        private static void AgPut(string key, int slot)
        {
            GameItem was = GearWindow.ItemIn(slot);
            if (was != null) was.Destroy();
            GameItem it = FtOwn(key, AgScrap, null);
            if (it == null) return;
            it.SetUnitCount(1);
            FtGround(key);
            FtGear(key, slot);
        }


        private static void AgOut(string key, int menu = -1)
        {
            Battle b = RunSession.Current;
            FtNeed(Ready(b), _why);
            BattleView.DevRedraw();
            if (!BattleView.DevActPress(AgMod + ":out")) { _ftBad.Add("没有放出去的按钮"); return; }
            if (menu >= 0)
            {
                string[] rows = BattleView.DevMenuLabels().Split('、');
                FtNeed(rows.Distinct().Count() == rows.Length || rows.Take(rows.Length - 1).All(x => x.Contains(Loc.T("nightrun.squad.pack_hp", 40, 40))), "小菜单几行一样，没写生命：" + BattleView.DevMenuLabels());
                FtNeed(rows.Length > menu && BattleView.DevMenuPick(rows[menu]), "小菜单里没有第 " + (menu + 1) + " 件：" + BattleView.DevMenuLabels());
            }
            Pos? at = AllyRules.Nearest(b, b.Player.Pos);
            if (at == null) { _ftBad.Add("旁边没有空格"); return; }
            _agAt = at.Value;
            BattleView.DevClick(_agAt.X, _agAt.Y, false);
            BattleView.DevClick(_agAt.X, _agAt.Y, false);
            BattleView.DevSettle();
            Unit u = AgUnit(b, key);
            FtNeed(u != null && u.Pos == _agAt, key + " 没站到 " + _agAt.X + "," + _agAt.Y);
            AgAt(key, PackAt.Field);
        }


        private static void AgBack(string key) { AgOn("back", key); AgAt(key, PackAt.Slot); }


        private static void AgOn(string act, string key)
        {
            Battle b = RunSession.Current;
            FtNeed(Ready(b), _why);
            Unit u = AgUnit(b, key);
            if (u == null || !BattleView.DevActPress(AgMod + ":" + act)) { _ftBad.Add(act + " 按不了：人 " + (u != null)); return; }
            BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
            BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
            BattleView.DevSettle();
        }

        private const string AgZap = "放-电击枪", AgCell = "放-里面的电池", AgSpare = "放-备用电池", AgFull = "放-另一块电池";
        private static int AgPower(string key) { return Ft(key).GetTagReadonly("power_source_item_energy").GetInt(); }
        private static void AgCells(string inside, int cell, int spare)
        {
            FtNeed(GameBridge.CellIn(Ft(AgZap)) == Ft(inside), "里面的电池不是 " + inside);
            FtNeed(AgPower(AgCell) == cell && AgPower(AgSpare) == spare, "电量 " + AgPower(AgCell) + "、" + AgPower(AgSpare) + "，该是 " + cell + "、" + spare);
        }


        private static void AgCellTrip()
        {
            string p = "ag-cell";
            AgStart(p);
            FtCheck(p + "-kit2", "背包里放电击枪和两块电池", TillRoute, () =>
            {
                GameItem bag = Ft("背包-自己的大背包");
                FtOwn(AgZap, "stun_gun", bag);
                GameItem was = GameBridge.CellIn(Ft(AgZap));
                if (was != null) was.Destroy();
                FtEnergy(FtOwn(AgCell, "energy_credit", null), 90);
                FtInto(AgCell, Ft(AgZap));
                FtEnergy(FtOwn(AgSpare, "energy_credit", bag), 100);
                AgCells(AgCell, 90, 100);
            });
            RsWalk(p, "a", "第一间", () => _rsA);
            AgIn1(p, "out", () => { AgOut(AgZap, 1); AgOn("use", AgZap); AgCells(AgCell, 60, 100); AgLocked(AgCell); AgLocked(AgZap); });
            AgIn1(p, "force", () =>
            {
                GraphUtils.SwapItemsInPlace(Ft(AgSpare), Ft(AgCell));
                FtNeed(GameBridge.CellIn(Ft(AgZap)) == Ft(AgSpare), "对调没成，试不到");
                AgOn("use", AgZap);
                AgCells(AgCell, 30, 100);
            });
            AgIn1(p, "undo", () =>
            {
                Battle b = RunSession.Current;
                FtNeed(Ready(b), _why);
                Pos to = b.Player.Pos;
                foreach (BattleAction m in new[] { new Pos(0, 1), new Pos(0, -1), new Pos(1, 0), new Pos(-1, 0) }.Select(d => BattleAction.Move(to + d)))
                {
                    string why;
                    if (!b.CanApply(m, out why)) continue;
                    BattleView.DevDo(m);
                    BattleView.DevSettle();
                    break;
                }
                FtNeed(b.Player.Pos != to && b.CanUndoMove, "没走成一步，试不到撤销");
                BattleView.DevUndo();
                AgOn("swap", AgZap);
                AgCells(AgSpare, 30, 100);
                AgOn("swap", AgZap);
                AgHint(Loc.T("nightrun.turret.no_spare"));
                AgOn("use", AgZap);
                AgCells(AgSpare, 30, 70);
                AgStuck();
                AgBack(AgZap);
                PixelWindow w = Ft(AgZap).contentWindow;
                w.Show();
                FtNeed(w.IsVisible(), "收回来了，内容窗口还打不开");
                w.Hide();
            });
            RsLeave(p, "a1", "收回来再走", false, RsNothing);
            FtCheck(p + "-new", "路线图上换一块满的进去", 0f, () =>
            {
                FtEnergy(FtOwn(AgFull, "energy_credit", Ft("背包-自己的大背包")), 100);
                GraphUtils.SwapItemsInPlace(Ft(AgFull), Ft(AgSpare));
                FtNeed(GameBridge.CellIn(Ft(AgZap)) == Ft(AgFull), "没换进去");
            });
            AgWalkB(p);
            FtCheck(p + "-full", "进第二间，那块还是 100", 0f, () =>
            {
                FtNeed(AgPower(AgFull) == 100 && AgPack(AgZap).Cell.Energy == 100, "剩 " + AgPower(AgFull) + "，账上 " + AgPack(AgZap).Cell.Energy);
                FtNeed(RunSession.Current.Hero.Cells.Count == 2, "备用电池该有 2 块，数出 " + RunSession.Current.Hero.Cells.Count);
            });
            RsLeave(p, "b1", "什么都不做就走", false, RsNothing);
            RsStop(p);
        }

        private static void AgIn1(string p, string slug, Action act) { FtCheck(p + "-" + slug, "放出去", TillQuiet, act); }


        private static void AgShot(string slug, string name, string look, Func<bool> stage = null)
        {
            _steps.Add(new Step { Slug = slug, Name = name, Look = look, NoOverlay = true, Pause = 0.6f, Stage = stage ?? (() => true) });
        }

        private static bool AgBag() { string tog; BagDock.Toggle(out tog); return true; }

        private static void AgLeaveOne(string p, int hurt = 0)
        {
            RsWalk(p, "a", "第一间", () => _rsA);
            AgIn1(p, "out", () => { AgOut(AgOne); if (hurt > 0) RunSession.Current.DevLoseHp(AgUnit(RunSession.Current, AgOne), hurt); });
            RsLeave(p, "a1", "没清场就走", false, RsNothing);
            FtCheck(p + "-stay", "留在那间房：账上、锁着、路线图上写着", 0f, () =>
            {
                AgAt(AgOne, PackAt.Room);
                AgCount(1);
                AgLocked(AgOne);
                AgDim(AgOne, true);
                string here = RunSession.LeftHere(_rsR.Nodes[_rsA]);
                FtNeed(here != null && here.Contains(Ft(AgOne).name), "第一间的说明没写：" + here);
                FtNeed(RunSession.LeftHere(_rsR.Nodes[_rsB]) == null, "第二间也写了");
                FtNeed(AgTags() == 1, "图上“留有装备”该有 1 处，画了 " + AgTags());
            });
            if (p == "ag-out") AgShot(p + "-map", "留在第一间，路线图", "那间卡片上有“留有装备”，不压别的字、不出卡片");
        }




        private static void AgWalkB(string p)
        {
            FtCheck(p + "-pass", "站到第一间", TillRoute, () => FtNeed(_rsR != null && RunSession.DevSetHere(_rsA), "站不过去"));
            RsWalk(p, "b", "第二间", () => _rsB);
            FtCheck(p + "-undone", "第一间改回没做完", 0f, () => { if (_rsR != null) _rsR.Nodes[_rsA].Done = false; });
        }

        private static void AgExit(string p, bool left)
        {
            FtCheck(p + "-toexit", "站到撤离点前那间", TillRoute, () => { if (_rsR != null) FtNeed(RunSession.DevSetHere(_rsR.Exits[_rsExit].Room), "站不过去"); });
            FtCheck(p + "-press", "点撤离，看确认框", TillConfirm, () => FtNeed(RunSession.DevPressLeaveButton(Loc.T("nightrun.run.leave_extract")), "点不动，现在是 " + RunSession.DevLeaveButtons()));
            FtCheck(p + "-ask", "确认框写没写会丢哪几样", 0f, () => AgAsks(left));
            if (left) AgShot(p + "-askshot", "撤离确认框", "写着会丢哪几样、留在哪间，不出框");
            FtConfirm(p);
        }

        private static void AgAsks(bool left)
        {
            string said = RunSession.DevLastConfirm;
            bool wrote = said.Contains(Loc.T("nightrun.run.left_warning")) && said.Contains(Ft(AgOne).name);
            FtNeed(wrote == left, "确认框" + (left ? "没写" : "不该写") + "：" + said.Replace("\n", " / "));
        }


        private static void AgSettled(string p, int want, bool lost, Action home = null)
        {
            FtCheck(p + "-count", "结算窗口：数一遍", 0f, () =>
            {
                FtNeed(SummaryView.IsOpen, "没走到结算窗口");
                AgCount(want);
                FtNeed(SummaryView.DevTexts.Contains(Loc.T("nightrun.run.sum_left")) == lost, "结算窗口" + (lost ? "没写" : "不该写") + "丢了哪几样：" + SummaryView.DevTexts);
                AmResetSwitches();
            });
            if (lost) AgShot(p + "-sum", "结算窗口", "写着留在其他房间丢了哪几样，不叠字、不出框");
            FtBack(p);
            WaitStep(p + "-settle", "等回店去向账写完", TillLedger);
            FtCheck(p + "-end", "回店再数一遍，清掉这一趟的", TillQuiet, () =>
            {
                FtNeed(!RunSession.Active && EmporiumEntry.Instance != null, "没回到店里");
                AgCount(want);
                GameItem it = Ft(AgOne);
                FtNeed((want > 0) == !FtDead(it), "原来那一件" + (want > 0 ? "没了" : "还在"));
                if (want > 0) FtNeed(it.parentInventory != null && it.MayRemove(), "回店了还锁着");
                if (home != null) home();
                FtClean();
            });
            _rsNeedOut = true;
        }



        private static void AddAllyGearSteps()
        {
            AgBegin();


            string p = "ag-keep";
            AgStart(p);
            RsWalk(p, "a", "第一间", () => _rsA);
            AgIn1(p, "out", () =>
            {
                AgOut(AgOne);
                AgCount(1);
                AgLocked(AgOne);
                AgDim(AgOne, true);
            });
            AgShot(p + "-shot", "放出去以后", "辅助格里那件画暗，别的照常亮；友方站在主角旁边", AgBag);
            Pk(p + "-fold", "背包收回去", AgBag, TillQuiet);
            AgIn1(p, "back", () =>
            {
                AgBack(AgOne);
                AgDim(AgOne, false);
                AgCount(1);
                FtNeed(Ft(AgOne).MayRemove(), "收回来了还锁着");
            });
            AgIn1(p, "again", () => { AgOut(AgOne); RunSession.Current.DevLoseHp(AgUnit(RunSession.Current, AgOne), 7); });
            RsLeave(p, "a1", "没清场就走", false, RsNothing);
            FtCheck(p + "-stay", "留在那间房", 0f, () => { AgAt(AgOne, PackAt.Room); AgCount(1); AgLocked(AgOne); FtNeed(AgTags() == 1, "图上“留有装备”该有 1 处，画了 " + AgTags()); });
            AgWalkB(p);
            FtCheck(p + "-none", "第二间里没有他，也放不出去", 0f, () =>
            {
                AgAt(AgOne, PackAt.Room);
                FtNeed(!RunSession.Current.Units.Any(u => AllyRules.IsFriend(u)), "第二间里多出一个");
                AgCount(1);
            });
            RsLeave(p, "b1", "什么都不做就走", false, RsNothing);
            FtCheck(p + "-turn", "站回第一间之前", TillRoute, () => FtNeed(_rsR != null && (_rsFrom >= 0 ? RunSession.DevSetHere(_rsFrom) : RunSession.DevSetEntry()), "站不过去"));
            RsWalk(p, "a2", "回第一间", () => _rsA);
            FtCheck(p + "-there", "站在原处，生命还是 33", 0f, () =>
            {
                Unit u = AgUnit(RunSession.Current, AgOne);
                FtNeed(u != null && u.Pos == _agAt && u.Hp == 33, u == null ? "人不在" : "站在 " + u.Pos.X + "," + u.Pos.Y + "，生命 " + u.Hp);
                AgCount(1);
            });
            FtCheck(p + "-clear", "全放倒，自动收回来", TillQuiet, () =>
            {
                FtDone();
                foreach (Unit f in RunSession.Current.Units.Where(x => !x.IsAlly && !x.Down).ToList()) RunSession.Current.DevLoseHp(f, 9999);
                FtNeed(Ready(RunSession.Current), _why);
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                AgAt(AgOne, PackAt.Slot);
                AgDim(AgOne, false);
                FtNeed(Ft(AgOne).GetTagReadonly(AgHp).GetInt() == 33, "物品上写的生命是 " + Ft(AgOne).GetTagReadonly(AgHp).GetInt());
            });
            RsLeave(p, "a3", "做完走", false, RsNothing);
            FtCheck(p + "-tagoff", "收回来了，图上的标签没了", 0f, () => FtNeed(AgTags() == 0, "图上还画着 " + AgTags() + " 处"));
            AgExit(p, false);
            AgSettled(p, 1, false, () => FtNeed(Ft(AgOne).GetTagReadonly(AgHp).GetInt() == 33, "回店后物品上写的生命变了"));


            p = "ag-out";
            AgStart(p);
            AgLeaveOne(p);
            AgExit(p, true);
            AgSettled(p, 0, true);


            p = "ag-quit";
            AgStart(p);
            AgLeaveOne(p);
            FtPress(p, Loc.T("nightrun.run.leave_abandon"));
            AgSettled(p, 1, false);


            foreach (bool insured in new[] { false, true })
            {
                p = insured ? "ag-downins" : "ag-down";
                AgStart(p, null, insured);
                RsWalk(p, "a", "第一间", () => _rsA);
                AgIn1(p, "out", () => AgOut(AgOne));
                FtCheck(p + "-down", "放着的时候倒下", TillSummary, RunSession.DevDown);
                AgSettled(p, insured ? 1 : 0, false);
            }


            p = "ag-shed";
            AgStart(p, Perks.Shed, false, 2);
            RsWalk(p, "a", "第一间", () => _rsA);
            AgShot(p + "-menu", "带着两件一样的，点放出去", "小菜单两行，名字后面写着生命，整个在屏幕里、不叠字", () => { BattleView.DevRedraw(); return BattleView.DevActPress(AgMod + ":out"); });
            AgIn1(p, "out", () => { BattleView.DevCancel(); AgOut(AgOne, 0); });
            RsLeave(p, "a1", "没清场就走", false, RsNothing);
            AgWalkB(p);
            AgIn1(p, "out2", () => { AgOut(AgTwo); AgCount(2); });
            FtCheck(p + "-press", "点金蝉脱壳", TillConfirm, () =>
            {
                Battle b = RunSession.Current;
                RsCalm(b);
                Ready(b);
                BattleView.DevRedraw();
                FtNeed(BattleView.DevPressBar("nr_icon_shed"), "没有金蝉脱壳按钮");
            });
            FtCheck(p + "-ask", "确认框写没写会丢哪几样", 0f, () => AgAsks(true));
            FtConfirm(p);
            FtCheck(p + "-count", "结算窗口：只剩后放的那一件", 0f, () =>
            {
                AgCount(1);
                FtNeed(FtDead(Ft(AgOne)) && !FtDead(Ft(AgTwo)), "丢的不是留在第一间的那件");
                AmResetSwitches();
            });
            FtBack(p);
            WaitStep(p + "-settle", "等回店去向账写完", TillLedger);
            FtCheck(p + "-end", "回店再数一遍", TillQuiet, () => { AgCount(1); FtClean(); });
            _rsNeedOut = true;


            p = "ag-vest";
            AgStart(p, null, false, 1, true);
            RsWalk(p, "a", "第一间", () => _rsA);
            AgIn1(p, "out", () => { AgOut(AgVest, 1); AgLocked(AgVest); AgLocked(AgIn); AgDim(AgVest, true); AgDim(AgOne, false); });
            AgShot(p + "-shot", "背包里的背心放出去以后", "背包里那件画暗，别的照常亮", AgBag);
            Pk(p + "-fold", "背包收回去", AgBag, TillQuiet);
            RsLeave(p, "a1", "没清场就走", false, RsNothing);
            FtCheck(p + "-stay", "留在那间房，绷带跟着锁着", 0f, () => { AgAt(AgVest, PackAt.Room); AgLocked(AgVest); AgLocked(AgIn); });
            FtCheck(p + "-toexit", "站到撤离点前那间", TillRoute, () => FtNeed(RunSession.DevSetHere(_rsR.Exits[_rsExit].Room), "站不过去"));
            FtPress(p, Loc.T("nightrun.run.leave_extract"));
            FtCheck(p + "-count", "结算窗口：背心和绷带都没了，废金属还在", 0f, () =>
            {
                FtNeed(FtDead(Ft(AgVest)) && FtDead(Ft(AgIn)), "背心 " + FtDead(Ft(AgVest)) + "，绷带 " + FtDead(Ft(AgIn)));
                AgCount(1);
                AmResetSwitches();
            });
            FtBack(p);
            WaitStep(p + "-settle", "等回店去向账写完", TillLedger);
            FtCheck(p + "-end", "回店", TillQuiet, FtClean);

            _rsNeedOut = true;
            AgCellTrip();
            AgEnd("allygear");
        }

        private static void AgBegin()
        {
            KeepAfterLeave = true;
            _room = "allygear";
            _rsNeedOut = false;
            MCheck("ag-list", "记下店里原来有的", () =>
            {
                CurrentSuite = "returnbag";
                AmResetSwitches();
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                return "对：店里原来有 " + _ftShop.Count + " 件";
            });
        }

        private static void AgEnd(string suite)
        {
            MCheck("ag-over", "撤掉登记，开发开关改回来", () =>
            {
                ModRegistry.Remove(AgMod);
                RunSession.DevDenSeen = null;
                AmResetSwitches();
                CurrentSuite = suite;
                TargetBoard.DevTonight.Clear();
                TakePerks();
                return "对";
            });
        }



        private static void AddAllyGearSaveSteps(bool reload)
        {
            if (reload)
            {
                _room = "allygear";
                MCheck("ag-loaded", "读档后：那一件还在店里，一份，生命是存的时候的 17，拿得走", () =>
                {
                    List<GameItem> l = FtAll().Where(x => x.identifier == AgScrap && x.GetTagReadonly(AgHp).GetInt() > 0).ToList();
                    if (l.Count != 1) return "不对：做过记号的有 " + l.Count + " 件";
                    int hp = l[0].GetTagReadonly(AgHp).GetInt();
                    bool free = l[0].parentInventory != null && l[0].MayRemove();
                    bool gone = AllyPacksState.In(RunSession.LastBag).Count == 0;
                    return (hp == 17 && free && gone ? "对" : "不对") + "：生命 " + hp + "，拿得走 " + free + "，那一趟当没发生过 " + gone;
                });
                return;
            }
            AgBegin();
            FtCheck("ag-save", "店里放一件生命 17 的，存档", TillQuiet, () =>
            {
                string why;
                GameItem it = GameBridge.DevStoreGive(AgScrap, out why);
                if (it == null) { _ftBad.Add("店里放不下：" + why); return; }
                it.SetUnitCount(1);
                it.ModifyTag(AgHp, t => t.Enable().SetInt(17));
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[友方物品] " + t), out saved);
                FtNeed(saved, "没存上：" + s);
            });
            string p = "ag-trip";
            AgStart(p);
            AgLeaveOne(p, 9);
            RsWalk(p, "a2", "回第一间，停在这里等读档", () => _rsA);
            FtCheck(p + "-there", "他在场上，生命 31", 0f, () => { Unit u = AgUnit(RunSession.Current, AgOne); FtNeed(u != null && u.Hp == 31, u == null ? "人不在" : "生命 " + u.Hp); });
        }
    }
}
#endif
