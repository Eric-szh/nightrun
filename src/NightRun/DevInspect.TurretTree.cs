#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunBuiltIn;
using NightRunShared;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string TtHalf = "turrettree-half";
        private static Unit _ttOut;


        private static readonly LayoutEntry TurretDoorRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "炮塔开门", Slug = "turret-door-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "....#.......",
                "....#.......",
                "....#.......",
                "P...D.......",
                "....#.......",
                "....#......t",
                "....#.......")
        };

        private static string TtMarks(GameItem it) { return RegisteredTree.MarksOn(it) ?? ""; }
        private static string TtWorks(GameItem it) { return string.Join(" ", RegisteredTree.Working(it.identifier, RegisteredTree.MarksOn(it)).ToArray()); }

        private static bool TtTap(string name) { return RegisteredTree.It.DevPress("nru_" + name); }


        private static void TtTreeStep(string slug, string name, string look, Func<string> run)
        {
            string got = "";
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Pause = 0.8f,
                Stage = () => { got = run(); return true; },
                Check = () => (got == "" ? "对：" : "不对：" + got.TrimStart('；') + "；") + "记着 " + TtMarks(_tuItem) + "；亮着 " + TtWorks(_tuItem)
            });
        }

        private static string TtFork(string a, string b)
        {
            string bad = MtWant("升不了 " + a, TtTap("nightrun:" + a)) + MtWant(a + " 升完没亮", TtLit(a));
            bad += MtWant("升不了 " + b, TtTap("nightrun:" + b)) + MtWant("后升的 " + b + " 抢着亮了", TtLit(a) && !TtLit(b));
            bad += MtWant("换不到 " + b, TtTap("nightrun:" + b) && TtLit(b) && !TtLit(a));
            bad += MtWant("换不回 " + a, TtTap("nightrun:" + a) && TtLit(a) && !TtLit(b));
            return bad;
        }

        private static bool TtLit(string name) { return ModRegistry.Now.UpgradesOf(_tuItem.identifier).Any(u => u.Id == "nightrun:" + name && RegisteredTree.Read(_tuItem).Works(u)); }

        private static bool TtFill(GameItem turret, params string[] kinds)
        {
            bool ok = true;
            foreach (string id in kinds)
            {
                GameItem it = TuGive(id);
                if (it != null) GraphUtils.TryAcceptAll(TurretItem.Board(turret), it, -1);
                if (it == null || it.parentInventory != TurretItem.Board(turret)) { ok = false; _tuNote += "；" + id + " 放不进"; }
            }
            return ok;
        }


        private static void TtBoardClick(Pos c, float dx = 0.5f, float dy = 0.5f) { UnityEngine.Object.FindObjectOfType<TurretBoardPage.BoardHand>().DevClick(new UnityEngine.Vector2(c.X + dx, c.Y + dy)); }


        private static bool TtPlace(string id, int x, int y)
        {
            Pos[] shape = BoardKind.Turret.Piece(id).Cells;
            TtBoardClick(new Pos(x, y), (shape.Max(c => c.X) + 1) * 0.5f, (shape.Max(c => c.Y) + 1) * 0.5f);
            return TurretItem.Placed(_tuItem).Exists(p => p.Id == id && p.Cells.Contains(new Pos(shape[0].X + x, shape[0].Y + y)));
        }

        private static string TtAll(GameItem it) { return TuText(it) + "；" + TurretItem.Cells(it).Count + " 格；记着 " + TtMarks(it) + "；亮着 " + TtWorks(it); }

        private static void AddTurretTreeSteps()
        {
            _room = "turrettree";
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "ttr-home", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });
            TtTreeStep("ttr-open", "店里一台炮塔，打开改造", "头一列两格点得了，别的暗着；没有字压住、出界", () =>
            {
                _tuNote = "";
                foreach (GameItem it in new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false))) if (TurretItem.Is(it) || TurretItem.PartOf(it) != null) it.Destroy();
                _tuItem = TuGive(TurretParts.TurretId);

                TuStack("metal_ingot", 3); TuStack("module_bay_expansion_kit", 2); TuStack("printer_plastic", 10); TuStack("system_module_overclock", 4);
                TuStack("welder", 1); TuStack("wire", 10); TuStack(Electronics.Rare, 3);
                RegisteredTree.It.Open(_tuItem, null, true);
                return MtWant("没建出来" + _tuNote, _tuItem != null) + MtWant("窗口没开", RegisteredTree.It.IsOpen);
            });
            TtTreeStep("ttr-hp", "生命上限升三级", "这一格写满", () => MtWant("升不满", TtTap("nightrun:hp") && TtTap("nightrun:hp") && TtTap("nightrun:hp")) + MtWant("上限是 " + TurretItem.HpOf(_tuItem), TurretItem.HpOf(_tuItem) > 40));
            TtTreeStep("ttr-fork1", "护盾和抢修来回换", "护盾亮着，抢修暗着", () => TtFork("shield", "mend"));
            TtTreeStep("ttr-board", "加大零件盘升一级，翻到放扩展那一页", "左边是盘，右边三种形状都点得了；写着 0/1", () =>
                MtWant("升不了", TtTap("nightrun:board")) + MtWant("还没放就多了格子", TurretItem.Cells(_tuItem).Count == 9));
            string[][] put = { new[] { "block", "3", "0" }, new[] { "strip", "-1", "-1" }, new[] { "shards", "3", "0" } };
            foreach (string[] one in put)
            {
                string id = "nightrun:" + one[0];
                int x = int.Parse(one[1]), y = int.Parse(one[2]);
                TtTreeStep("ttr-shape-" + one[0], "放一块 " + id, "盘上多出这一块，窗口里的盘也是这个形状；写着 1/1", () =>
                {
                    BoardPlaced old = TurretItem.Placed(_tuItem).FirstOrDefault();
                    if (old != null) TtBoardClick(old.Cells[0]);
                    return MtWant("点不了", TtTap("piece_" + id)) + MtWant("放不下", TtPlace(id, x, y)) + MtWant("盘没跟着变", TurretItem.Placed(_tuItem).Count == 1 && TurretItem.Placed(_tuItem)[0].Id == id && TurretItem.Board(_tuItem).inventoryShape.width > 3);
                });
            }
            TtTreeStep("ttr-below", "返回，再升一级，接第二块在左边", "两块都在；写着 2/2，形状点不了", () => MtWant("返回不了", TtTap("back")) + MtWant("升不了第二级", TtTap("nightrun:board"))
                + MtWant("点不了", TtTap("piece_nightrun:block")) + MtWant("放不下", TtPlace("nightrun:block", -2, 1)) + MtWant("没接上", TurretItem.Placed(_tuItem).Count == 2));
            TtTreeStep("ttr-fork3", "返回，待机和守门来回换", "待机亮着，守门暗着", () => 
            {
                for (int i = 0; i < 5; i++) TuGive(Electronics.Common);
                return MtWant("返回不了", TtTap("back")) + TtFork("wait", "guard");
            });
            TtTreeStep("ttr-fork2", "重启和过载来回换", "重启亮着，过载暗着", () => TtFork("reboot", "overload"));
            TtTreeStep("ttr-parts", "摆满零件，换回守门", "树后面那台的盘里有连发枪、轮子、钢板；没有零件压在线外", () =>
            {
                TtTap("nightrun:guard");
                _tuCell = TuGive(EnergyCells.Ids[0]);
                GraphUtils.TryAcceptAll(TuSlot(_tuItem), _tuCell, -1);
                PowerHelper.SetPowerSourceAt(_tuCell, 60);
                TurretItem.SetTag(_tuItem, TurretItem.HpTag, 77);
                bool ok = TtFill(_tuItem, TurretParts.Of(TurretLoot.Gun).Id, OwnTurret.WheelId, TurretParts.Of(TurretLoot.Plate).Id, TurretParts.Of(TurretLoot.Gun).Id, TurretParts.Of(TurretLoot.Saver).Id, TurretParts.Of(TurretLoot.Gun).Id);
                return MtWant("没放齐" + _tuNote, ok) + MtWant("没有零件放在加出来的格子上", TurretItem.Placed(_tuItem).Exists(p => TurretItem.PartsOn(_tuItem, p).Count > 0));
            });
            _steps.Add(new Step
            {
                Slug = "ttr-window", Name = "关掉树，看炮塔自己的窗口", Look = "盘是加大后的形状，零件都在格子里；下面是改造按钮和电池格", Pause = 1f,
                Stage = () => { RegisteredTree.It.Close(); _tuItem.contentWindow.Show(); _tuItem.contentWindow.ToFront(); _tuItem.contentWindow.rectTransform.anchoredPosition += new UnityEngine.Vector2(300f, -100f); return true; }
            });
            MCheck("ttr-save", "存档", () =>
            {
                _tuItem.contentWindow.Hide();
                ModHelper.WriteModDataFileText(NightRunMod.Id, TtHalf, TtAll(_tuItem));
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·炮塔树] " + t), out saved);
                return (saved ? "对" : "不对") + "：" + TtAll(_tuItem) + "；存档：" + s;
            });
        }

        private static void AddTurretTreeReloadSteps()
        {
            _room = "turrettree-reload";
            MCheck("ttr-loaded", "读档后：升到哪、岔口在哪边、盘的形状、零件的位置、生命、电都没变", () =>
            {
                _tuItem = EmporiumEntry.Instance.GetAllOwnedItems(false, false).FirstOrDefault(TurretItem.Is);
                if (_tuItem == null) return "不对：读档后店里没有炮塔";
                string seen = TtAll(_tuItem), want = ModHelper.ReadModDataFileText(NightRunMod.Id, TtHalf);
                return (seen == want ? "对" : "不对") + "：" + seen + (seen == want ? "" : "；该是 " + want);
            });
            PeekEnter(TurretDoorRoom, "轮子走路和开门");
            SqStep("ttr-out", "从辅助格放出去", "带轮子的图，站在主角旁边；小队栏多一格", b =>
            {
                GameSlotInventory slot = GearWindow.DevSlot(GearWindow.FirstUtilitySlot);
                if (slot.childItem != null) slot.childItem.Destroy();
                GearWindow.DevForce = true;
                try { GraphUtils.TryAcceptAll(slot, _tuItem, -1); }
                finally { GearWindow.DevForce = false; }
                AllyGear.Pull("摆带轮子的炮塔");
                b.Hero.AP = b.Cfg.ActionPoints;
                BattleView.DevReset();
                if (!BattleView.DevActPress(TuPlace)) return Fail("没有放置这个按钮");
                BattleView.DevClick(1, 3, false);
                BattleView.DevClick(1, 3, false);
                BattleView.DevSettle();
                _ttOut = b.Units.FirstOrDefault(u => u.Kind == TuKind && !u.Down);
                return _ttOut != null || Fail("没放下");
            }, b => MtWant("不是带轮子的图：" + AllyRules.Picture(b, _ttOut), AllyRules.Picture(b, _ttOut).StartsWith("nr_turret_wheel")) + MtWant("生命 " + _ttOut.Hp, _ttOut.Hp == 77));
            SqStep("ttr-turn", "结束回合，选中炮塔", "走得到的格子涂出来，底栏是炮塔的按钮", b =>
            {
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                BattleView.DevClick(_ttOut.Pos.X, _ttOut.Pos.Y, false);
                return true;
            }, b => MtWant("没选中：" + BattleView.DevSquadLine, b.Player == _ttOut) + MtWant("行动点 " + _ttOut.AP, _ttOut.AP == 2));
            SqStep("ttr-walk", "点两格外，走到门前", "炮塔站在门左边那格", b => { TtGo(b, new Pos(3, 3)); return true; },
                b => MtWant("站在 " + _ttOut.Pos, _ttOut.Pos == new Pos(3, 3)) + MtWant("剩 " + _ttOut.AP + " 点", _ttOut.AP == 1));
            SqStep("ttr-door", "点门", "门是开着的样子", b => { BattleView.DevClick(4, 3, false); BattleView.DevSettle(); return true; },
                b => MtWant("门没开", b.Doors[0].Open) + MtWant("剩 " + _ttOut.AP + " 点", _ttOut.AP <= 1));
            SqStep("ttr-through", "下一回合穿过门", "炮塔站在门右边那半间", b =>
            {
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                BattleView.DevClick(_ttOut.Pos.X, _ttOut.Pos.Y, false);
                TtGo(b, new Pos(5, 3));
                return true;
            }, b => MtWant("站在 " + _ttOut.Pos, _ttOut.Pos == new Pos(5, 3)));
        }


        private static void TtGo(Battle b, Pos to)
        {
            BattleView.DevClick(to.X, to.Y, true);
            if (_ttOut.Pos != to) BattleView.DevClick(to.X, to.Y, true);
            BattleView.DevSettle();
        }
    }
}
#endif
