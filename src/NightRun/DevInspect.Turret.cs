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
        private const string TuKind = "nightrun:turret", TuGun = "nightrun:turret_gun1";
        private static GameItem _tuItem, _tuCell;
        private static Unit _tuUnit, _tuFoe;
        private static string _tuNote = "";

        private static readonly LayoutEntry TurretRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "炮塔", Slug = "turret-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "............",
                "............",
                "........t...",
                "............",
                "............",
                "..P.........",
                "............")
        };


        private static GameItem TuChips()
        {
            GameItem wire = TuStack("wire", 15);
            TuStack("current_converter", 2);
            return wire;
        }


        private static GameItem TuStack(string id, int n)
        {
            GameItem it = TuGive(id);
            if (it != null) it.SetUnitCount(n);
            return it;
        }

        private static GameItem TuGive(string id)
        {
            string w;
            GameItem it = GameBridge.DevStoreGive(id, out w);
            if (it == null) _tuNote += "；" + w;
            return it;
        }


        private static bool TuPart(string kind, int x, int y, int turn = 0, int level = 0)
        {
            GameItem it = TuGive(TurretParts.Of(kind).Id);
            if (it == null) return false;
            if (level > 0) TurretItem.SetTag(it, TurretItem.LevelTag, level);
            GameGridInventory board = TurretItem.Board(_tuItem);
            GridShape at = new GridShapeBuilder(it.modifiedShape).SetTransform(x, y, false, turn);
            if (board != null && HomeReturn.TryPlaceAt(it, board, at, 1, "[炮塔]") && it.parentInventory == board) return true;
            _tuNote += "；" + it.identifier + " 放不进 (" + x + "," + y + ") 转 " + turn;
            it.Destroy();
            return false;
        }

        private static GameSlotInventory TuSlot(GameItem turret)
        {
            List<GameSlotInventory> l = turret != null && turret.contentWindow != null ? GraphUtils.FindAllChildrenType<GameSlotInventory>(turret.contentWindow) : null;
            return l != null && l.Count > 0 ? l[0] : null;
        }


        private static bool TuMake()
        {
            _tuNote = "";
            foreach (GameItem it in new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false))) if (TurretItem.Is(it) || TurretItem.PartOf(it) != null) it.Destroy();
            _tuItem = TuGive(TurretParts.TurretId);
            if (_tuItem == null || TurretItem.Board(_tuItem) == null || TuSlot(_tuItem) == null) return Fail("炮塔没建出零件盘和电池格" + _tuNote);
            bool ok = TuPart(TurretLoot.Gun, 0, 0, 1) && TuPart(TurretLoot.Saver, 1, 0) && TuPart(TurretLoot.Gun, 2, 0, 1) && TuPart(TurretLoot.Plate, 0, 2);
            _tuCell = TuGive(EnergyCells.Ids[0]);
            if (_tuCell != null) GraphUtils.TryAcceptAll(TuSlot(_tuItem), _tuCell, -1);
            ok &= _tuCell != null && _tuCell.parentInventory == TuSlot(_tuItem);
            return ok || Fail("零件、电池没摆齐" + _tuNote);
        }

        private static string TuText(GameItem turret)
        {
            TurretBuild t = TurretItem.BuildOf(turret);
            GameItem cell = GameBridge.CellIn(turret);
            return "零件 " + string.Join("、", TurretItem.Parts(turret).Select(p => p.Key.Def.Id + "@" + string.Join("/", p.Key.Cells.Select(c => c.X + "," + c.Y)) + (p.Key.Level > 0 ? " 升 " + p.Key.Level : "") + (p.Key.Dur >= 0 ? " 耐久 " + p.Key.Dur : "")).OrderBy(x => x, StringComparer.Ordinal))
                + "；武器 " + string.Join("、", t.Arms.Select(a => a.Button + " " + a.Ap + " 点")) + "；生命 " + TurretItem.HpOf(turret)
                + "；电池 " + (cell != null ? cell.identifier + " " + GameBridge.ChargeOf(cell, RunSession.Config).Energy : "没有");
        }

        private static bool TuBuilt(GameItem turret)
        {
            TurretBuild t = TurretItem.BuildOf(turret);
            return t.Arms.Count == 2 && t.Arms.All(a => a.Ap == 1) && t.Armor.Count == 1 && GameBridge.CellIn(turret) != null;
        }

        private static void AddTurretSteps()
        {
            _steps.Add(new Step
            {
                Slug = "tu-slot", Name = "带零件和电池的炮塔放得进辅助格，进不了手格、护甲格", Shot = false,
                Stage = () =>
                {
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    foreach (GameItem g0 in new List<GameItem>(EmporiumEntry.Instance.afterhourInventory.childItems)) if (g0 != null) g0.Destroy();
                    RunSession.DevReloadCarried();
                    return TuMake();
                },
                Check = () =>
                {
                    var got = new List<string>();
                    bool ok = true;
                    for (int i = 0; i < 6; i++)
                    {
                        GameSlotInventory slot = GearWindow.DevSlot(i);
                        GameItem old = slot.childItem;
                        if (old != null) old.Destroy();
                        GraphUtils.TryAcceptAll(slot, _tuItem, -1);
                        bool inside = _tuItem.parentInventory == slot;
                        ok &= inside == (i >= 4);
                        got.Add(i + (inside ? " 收下" : " 不收"));
                        if (inside) { slot.Expel(_tuItem); ModHelper.MoveItemToInventory(_tuItem); }
                    }
                    ok &= TuBuilt(_tuItem);
                    return (ok ? "对" : "不对") + "：" + string.Join("，", got.ToArray()) + "（该只有 4、5 收下）；拿出来以后 " + TuText(_tuItem);
                }
            });
            _steps.Add(new Step
            {
                Slug = "tu-case", Name = "放得进夜行装备箱的辅助格，进不了医疗品那一块", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    foreach (GameItem it in new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false))) if (GearCase.Is(it)) it.Destroy();
                    GameItem box = TuGive(GearCase.Id);
                    GearCase.Parts p = GearCase.Of(box);
                    if (p == null) return "不对：没有装备箱" + _tuNote;
                    bool med = p.Med[0].mayInventoryAddItemFunc(_tuItem, p.Med[0]);
                    GraphUtils.TryAcceptAll(p.Slot[0, 4], _tuItem, -1);
                    bool inside = _tuItem.parentInventory == p.Slot[0, 4];
                    bool whole = TuBuilt(_tuItem);
                    if (inside) { p.Slot[0, 4].Expel(_tuItem); ModHelper.MoveItemToInventory(_tuItem); }
                    box.Destroy();
                    return (inside && !med && whole ? "对" : "不对") + "：辅助格收 " + inside + "；医疗品那块收 " + med + "；" + TuText(_tuItem);
                }
            });
            _steps.Add(new Step
            {
                Slug = "tu-accepts", Name = "零件盘只收炮塔零件，电池格只收能量电池；现有护甲板、衬垫、枪都拖不进", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    GameGridInventory board = TurretItem.Board(_tuItem);
                    GameSlotInventory slot = TuSlot(_tuItem);
                    var bad = new List<string>();
                    foreach (string id in new[] { ArmorDefs.PlateStandard, ArmorDefs.PlateLight, ArmorDefs.Lining, "pistol", "bandage_item", EnergyCells.Ids[0], TurretParts.TurretId })
                    {
                        GameItem it = TuGive(id);
                        if (it == null) { if (id != "pistol") bad.Add(id + " 没生成"); continue; }
                        if (board.mayInventoryAddItemFunc(it, board)) bad.Add("零件盘收了 " + id);
                        if (slot.mayInventoryAddItemFunc(it, slot) != (id == EnergyCells.Ids[0])) bad.Add("电池格收错 " + id);
                        it.Destroy();
                    }
                    foreach (TurretPartDef d in TurretItem.OwnParts)
                    {
                        GameItem it = TuGive(d.Id);
                        if (it == null) { bad.Add(d.Id + " 没生成"); continue; }
                        if (!board.mayInventoryAddItemFunc(it, board)) bad.Add("零件盘不收 " + d.Id);
                        if (slot.mayInventoryAddItemFunc(it, slot)) bad.Add("电池格收了 " + d.Id);
                        if (it.modifiedShape.globalWidth != d.W || it.modifiedShape.globalHeight != d.H) bad.Add(d.Id + " 占 " + it.modifiedShape.globalWidth + "×" + it.modifiedShape.globalHeight);
                        string tip = GameBridge.DevTooltipText(it);
                        if (d.Id != TurretLoot.Laser && d.Id != TurretLoot.Speaker && d.Id != TurretLoot.Marker && !tip.Contains(Loc.T("nightrun.tip.gun_head"))) bad.Add(d.Id + " 提示框没有长夜那几行");
                        it.Destroy();
                    }
                    return (bad.Count == 0 ? "对" : "不对") + "：" + (bad.Count == 0 ? "十件零件都收，别的都不收" : string.Join("；", bad.ToArray()));
                }
            });
            _steps.Add(new Step
            {
                Slug = "tu-window", Name = "店里双击打开炮塔", Pause = 1f,
                Look = "'便携式炮塔'窗口：左边 3×3 的零件盘，两把竖着的连发枪夹着一件青色省电件、底下一块横着的钢板；右边一格电源，插着能量电池；没压住没出界",
                Stage = () => { RunSession.OpenShelf(); if (!StoreShelf.IsOpen) return Fail("库存打不开"); _tuItem.contentWindow.Show(); _tuItem.contentWindow.Center(); return true; },
                Check = () => (_tuItem.contentWindow.IsVisible() && TuBuilt(_tuItem) ? "对" : "不对") + "：" + TuText(_tuItem)
            });
            _steps.Add(new Step
            {
                Slug = "tu-tip", Name = "指着库存里的炮塔", Pause = 1f,
                Look = "原版提示框：名字、说明，下面写生命、每回合几点电、电池、两把连发枪、防护；字没出框、行没压行",
                Stage = () => { _tuItem.contentWindow.Hide(); bool ok; string s = DevTip(_tuItem, out ok); return ok || Fail(s); },
                Check = () => { bool ok; string s = DevTip(_tuItem, out ok); return (ok && s.Contains("40/40") ? "对" : "不对") + "：" + s.Replace("\n", " / "); }
            });

            MCheck("tu-tipoff", "收起炮塔的提示框", () => { bool ok; DevTip(null, out ok); return ok ? "对" : "不对"; });
            _steps.Add(new Step
            {
                Slug = "tu-tip-part", Name = "指着库存里的一件零件", Pause = 1f,
                Look = "原版提示框：炮塔连发枪，下面写几点、几发、每发伤害",
                Stage = () => { GameItem gun = TuGive(TurretParts.Of(TurretLoot.Gun).Id); if (gun == null) return Fail(_tuNote); bool ok; _tuTipText = DevTip(gun, out ok); return ok || Fail(_tuTipText); },
                Check = () =>
                {

                    foreach (string line in _tuTipText.Split('\n'))
                    {
                        string t = Plain(line);
                        if (t.Length > 0 && LineHead.Never.IndexOf(t[0]) >= 0) return "不对：有一行以标点开头：" + t;
                    }
                    return "对";
                }
            });
            MCheck("tu-shut", "收起提示框，关掉库存", () => { bool ok; DevTip(null, out ok); StoreShelf.Close("测试"); return "对"; });

            AddTurretUpgradeSteps();

            PeekEnter(TurretRoom, "炮塔");
            SqStep("tu-place", "炮塔在场上，还没有电", "主角右边一台炮塔，大小和主角相称、没拉长；左下角两格小队栏；脚下、血条没压住",
                b =>
                {
                    BattleView.DevReset();
                    StoreShelf.Close("测试");
                    _tuFoe = At(b, 8, 2);
                    string why;
                    _tuUnit = AllyRules.Place(b, TuKind, new Pos(3, 5), out why, TurretItem.BuildOf(_tuItem).DevBag(1000, b.Cfg));
                    if (_tuUnit == null) return Fail("没放下：" + why);
                    BattleView.DevSquadStale();
                    BattleView.DevHover(_tuUnit.Pos.X, _tuUnit.Pos.Y);
                    return _tuFoe != null;
                },
                b => MtWant("一放下就有点", _tuUnit.AP == 0) + MtWant("小队栏不是两格：" + BattleView.DevSquadLine, BattleView.DevSquadLine.StartsWith("栏 2 格")) + MtWant("说明框没写电池：" + Plain(BattleView.DevHoverInfo), Plain(BattleView.DevHoverInfo).Contains("100")));
            SqStep("tu-pick", "选中炮塔", "底栏换成炮塔的两把连发枪，带图标，右下角写着 1、2；右栏是它的生命和行动点",
                b => { _tuUnit.AP = 4; BattleView.DevHover(0, 0); BattleView.DevClick(_tuUnit.Pos.X, _tuUnit.Pos.Y, false); return true; },
                b => MtWant("没选中", b.Player == _tuUnit) + MtWant("按钮不是两个：" + BattleView.DevSquadLine, BattleView.DevSquadLine.Contains("主角钮 关；他的按钮 2")));
            MCheck("tu-tips", "炮塔没有行动点：两个连发枪按钮都写名字、花费、说明，原因另起一行", () => { Battle b = Cur(); string s = TipsDark(b, 2); return b.Player == _tuUnit ? s : "不对：选中的不是炮塔；" + s; });
            SqStep("tu-aim", "点连发枪，再点敌人", "敌人那一格亮，牌子写命中和伤害",
                b => { if (!BattleView.DevActPress(TuGun)) return Fail("没有连发枪这个按钮"); BattleView.DevClick(_tuFoe.Pos.X, _tuFoe.Pos.Y, false); return true; },
                b => MtWant("没停在等确认：" + BattleView.DevSquadLine, BattleView.DevSquadLine.Contains("选目标 " + TuGun + " 已选")) + MtWant("还没确认就花了点", _tuUnit.AP == 4));
            SqStep("tu-fire", "再点一下确认", "从炮塔打出去，敌人掉血；炮塔剩 3 点",
                b => { _tuFoe.Hp = _tuFoe.MaxHp = 500; _tuNote = ""; Floater.DevOverlapReset(); BattleView.DevClick(_tuFoe.Pos.X, _tuFoe.Pos.Y, false); return true; },
                b => MtWant("炮塔没花 1 点，剩 " + _tuUnit.AP, _tuUnit.AP == 3) + MtWant("主角的点动了", b.Hero.AP == b.Cfg.ActionPoints) + TuFloats() + MtWant("没开出去", b.Events.Any(e => e.UnitId == _tuUnit.Id && e.TargetId == _tuFoe.Id)));
            SqStep("tu-hero-burst", "主角拿冲锋枪也朝他打一串", "几行“未命中”和掉血数字分开排，不叠在一起，头顶图标看得见（看板 1296）",
                b =>
                {
                    AllyRules.Select(b, Battle.HeroId);
                    return TuBurst(b);
                },
                b => TuFloats());
            SqStep("tu-edge-burst", "他站在最上面一行、倒数第二列，再打一串", "字都在地图里面，几行分开，不盖在一起",
                b =>
                {
                    var to = new Pos(b.Grid.W - 2, 0);
                    if (b.Units.Any(u => u != _tuFoe && !u.Down && u.Pos == to)) return Fail("那一格站着人");
                    _tuFoe.Pos = to;
                    foreach (Pos p in new[] { new Pos(to.X - 3, 0), new Pos(to.X - 3, 1), new Pos(to.X - 4, 0), new Pos(to.X - 4, 1), new Pos(to.X - 2, 1) })
                    {
                        if (b.UnitAt(p) != null) continue;
                        Teleport(b, p);
                        if (b.CanSee(p, to)) break;
                    }
                    return TuBurst(b);
                },
                b => TuFloats());
            SqStep("tu-dead-cell", "电池抽干", "炮塔换成枪管垂下、灯灭的那张，头顶写电量耗尽，两张图的底座对得上",
                b =>
                {
                    string why;
                    AllyRules.Select(b, Battle.HeroId);
                    TurretBuild low = TurretItem.BuildOf(_tuItem);
                    Unit flat = AllyRules.Place(b, TuKind, new Pos(3, 3), out why, low.DevBag(low.DrawTenths - 1, b.Cfg));
                    if (flat == null) return Fail("没放下：" + why);
                    BattleView.DevRedraw();
                    BattleView.DevSquadStale();
                    return true;
                },
                b => MtWant("第二台不是没电的图", AllyRules.Picture(b, b.Units.Last(u => u.Kind == TuKind)) == "nr_turret_off"));
            SqStep("tu-broken", "打坏一台", "倒下的那台停在原地、还是那张垂着枪管的图，不是灰扁块；小队栏少一格",
                b => { b.DevLoseHp(_tuUnit, 999); BattleView.DevRedraw(); BattleView.DevSquadStale(); return true; },
                b => MtWant("没停机", _tuUnit.Down && !_tuUnit.Escaped));
            SqStep("tu-shot-at", "结束回合，敌人回合照常播完", "", b => { string what; BattleView.KeyAction(KeyBinds.EndTurn, out what); BattleView.KeyAction(KeyBinds.EndTurn, out what); return true; }, b => "", false);
            AddTurretBeamSteps();
        }



        private const string TuPlace = "nightrun:turret_place", TuBeam = "nightrun:turret_laser1";
        private static string _tuPickHover, _tuTipText;

        private static void AddTurretBeamSteps()
        {
            PeekEnter(TurretRoom, "激光炮");
            SqStep("tu-beam-ahead", "带着激光炮，点放置，再点挨着的空格", "从那一格往八个方向各一条红线，每条最多 8 格，到墙为止；扩音器、标记器够得着的范围铺淡蓝；红线盖在淡蓝上面，人和字看得清",
                b =>
                {
                    BattleView.DevReset();
                    if (!TuUpMake()) return Fail("激光炮没摆齐" + _tuNote);
                    b.Hero.Pos = new Pos(4, 3);
                    b.Hero.AP = b.Cfg.ActionPoints;

                    GameSlotInventory slot = GearWindow.DevSlot(GearWindow.FirstUtilitySlot);
                    if (slot.childItem != null) slot.childItem.Destroy();
                    GearWindow.DevForce = true;
                    try { GraphUtils.TryAcceptAll(slot, _tuUp, -1); }
                    finally { GearWindow.DevForce = false; }
                    AllyGear.Pull("摆升级炮塔");
                    AllyPack up = AllyPacksState.Of(b.Hero.States, _tuUp.uniqueId);
                    if (up == null) return Fail("升级炮塔没记上账：" + (_tuUp.parentInventory == slot ? "在辅助格里" : "进不了辅助格"));
                    up.States = TurretItem.BuildOf(_tuUp).DevBag(1000, b.Cfg);
                    up.Unsaved = true;
                    b.Hero.AP = b.Cfg.ActionPoints;
                    BattleView.DevRedraw();
                    BattleView.DevSquadStale();
                    if (!BattleView.DevActPress(TuPlace)) return Fail("没有放置这个按钮");
                    BattleView.DevHover(4, 5);
                    _tuPickHover = BattleView.DevMovePreviewText;
                    BattleView.DevClick(5, 3, false);
                    return true;
                },
                b =>
                {
                    var put = BattleAction.Registered(TuPlace, Battle.HeroId, new Pos(5, 3));
                    List<Pos> red = ActRules.Cells(b, put);
                    return MtWant("选放置格时还出落点预览：" + _tuPickHover, string.IsNullOrEmpty(_tuPickHover)) + MtWant("没停在等确认：" + BattleView.DevSquadLine, BattleView.DevSquadLine.Contains("选目标 " + TuPlace + " 已选")) + MtWant("红格 " + red.Count, red.Contains(new Pos(8, 0)) && red.Contains(new Pos(2, 0)) && red.Contains(new Pos(11, 3)) && !red.Contains(new Pos(7, 2)))
                        + MtWant("没有淡色的范围", ActRules.Cells(b, put, true).Count > 0);
                });
            SqStep("tu-beam-aim", "放好以后点激光炮，再点斜上方", "只有右上那条斜线是红的，三格，经过敌人；牌子写他挨多少",
                b =>
                {
                    string why;
                    BattleView.DevCancel();
                    foreach (Unit old in b.Units.Where(u => u.Kind == TuKind).ToList()) old.Down = old.Escaped = true;
                    _tuUnit = AllyRules.Place(b, TuKind, new Pos(5, 3), out why, TurretItem.BuildOf(_tuUp).DevBag(1000, b.Cfg));
                    if (_tuUnit == null) return Fail("没放下：" + why);
                    _tuFoe = b.Units.First(u => !u.IsAlly && !u.Down);
                    _tuFoe.Pos = new Pos(7, 1);
                    _tuFoe.Hp = _tuFoe.MaxHp = 500;
                    _tuUnit.AP = 4;
                    BattleView.DevRedraw();
                    BattleView.DevSquadStale();
                    BattleView.DevClick(5, 3, false);
                    if (!BattleView.DevActPress(TuBeam)) return Fail("没有激光炮这个按钮：" + BattleView.DevSquadLine);
                    BattleView.DevClick(6, 2, false);
                    return true;
                },
                b =>
                {
                    BattleAction a = BattleAction.Registered(TuBeam, _tuUnit.Id, new Pos(6, 2));
                    return MtWant("没停在等确认：" + BattleView.DevSquadLine, BattleView.DevSquadLine.Contains("选目标 " + TuBeam + " 已选")) + MtWant("红格不是斜着三格", ActRules.Cells(b, a).SequenceEqual(new[] { new Pos(6, 2), new Pos(7, 1), new Pos(8, 0) }))
                        + MtWant("花的不是 3 点", b.Quote(a).Ap == TurretParts.Of(TurretLoot.Laser).Ap);
                });
            _steps.Add(new Step
            {
                Slug = "tu-beam-fire", Name = "再点一下开炮", Look = "先蓄：炮口一团越来越亮，细红线指出方向；再放：红色光柱约四分之一格粗，打中的人冒火花，掉血数字在光柱出来时才跳；收细以后剩余烬，最后收干净", Frames = 24, IntervalMs = 90, Pause = 2f,
                Stage = () => Cur() != null && _tuUnit != null,
                Act = () => { BeamFx.DevShown = 0; Hitch.DevClear(); BattleView.DevClick(6, 2, false); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    string bad = MtWant("光柱演了 " + BeamFx.DevShown + " 道", BeamFx.DevShown == 1) + MtWant("他没挨打", _tuFoe.Hp < _tuFoe.MaxHp) + MtWant("没花 3 点，剩 " + _tuUnit.AP, _tuUnit.AP == 1) + MtWant("画一帧要 " + BeamFx.DevMs.ToString("0.00") + " 毫秒", BeamFx.DevMs < 4.0);
                    return (bad == "" ? "对：" : "不对：" + bad.Substring(1) + "；") + "最多 " + BeamFx.DevPieces + " 块，画一帧最久 " + BeamFx.DevMs.ToString("0.00") + " 毫秒；" + Hitch.DevText();
                }
            });
            SqStep("tu-beam-again", "光柱收完以后", "", b => true, b => MtWant("还剩 " + BeamFx.DevLive + " 道没收掉", BeamFx.DevLive == 0), false);
            SqStep("tu-beam-cut", "再打一炮，刚开始演就换房间：光柱跟着没", "", b =>
                {
                    _tuUnit.AP = 4;
                    BattleView.DevSquadStale();
                    BeamFx.DevCut = 0;
                    if (!BattleView.DevActPress(TuBeam)) return Fail("没有激光炮这个按钮");
                    BattleView.DevClick(6, 2, false);
                    BattleView.DevClick(6, 2, false);
                    if (_tuUnit.AP >= 4) return Fail("没打出去");
                    if (BeamFx.DevLive != 1) return Fail("光柱没开始演");
                    BattleView.DevReset();
                    return RunSession.DevJump(TurretRoom, true) || Fail("进不去下一间");
                },
                b => MtWant("还剩 " + BeamFx.DevLive + " 道没收掉", BeamFx.DevLive == 0) + MtWant("不是演到一半拆的：" + BeamFx.DevCut, BeamFx.DevCut == 1), false);
            AddTurretSightSteps();
        }

        private static readonly LayoutEntry TurretSightRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "炮塔瞄准镜", Slug = "turret-sight-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "............",
                "............",
                "............",
                "............",
                "............",
                "..P....ht...",
                "............")
        };
        private static int _tuCovered;


        private static void AddTurretSightSteps()
        {
            PeekEnter(TurretSightRoom, "炮塔瞄准镜");
            SqStep("tu-sight", "装着 AR反射式瞄准镜点躲在箱子后的人（炮塔看得见他）", "命中牌子里没有掩体那一行",
                b =>
                {
                    BattleView.DevReset();
                    StoreShelf.Close("测试");
                    _tuFoe = At(b, 8, 5);
                    if (_tuFoe == null) return Fail("箱子后面没人");
                    _tuFoe.Mood = Mood.Hostile;
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    b.Player.Hands[1].Loaded = b.Player.Hands[1].Weapon.Magazine;
                    _tuCovered = b.PreviewShot(1, _tuFoe).CoverPenalty;
                    string why;
                    _tuUnit = AllyRules.Place(b, TuKind, new Pos(8, 3), out why, TurretItem.BuildOf(_tuItem).DevBag(1000, b.Cfg));
                    if (_tuUnit == null) return Fail("没放下：" + why);
                    string fit = RunSession.DevLoadoutFitMod(1, "sight_ar_reflex");
                    GameItem gun = GearWindow.ItemIn(1);
                    if (gun == null || !GameBridge.HasChild(gun, "sight_ar_reflex")) return Fail("装不上瞄准镜：" + fit);
                    BattleView.DevSquadStale();
                    BattleView.DevHover(0, 0);
                    BattleView.DevClick(_tuFoe.Pos.X, _tuFoe.Pos.Y, false);
                    return true;
                },
                b => MtWant("装之前掩体没挡", _tuCovered > 0) + MtWant("还写着掩体 " + b.PreviewShot(1, _tuFoe).CoverPenalty, b.PreviewShot(1, _tuFoe).CoverPenalty == 0)
                    + MtWant("瞄准要花 " + b.AimCost(1), b.AimCost(1) == 0));
            _steps.Add(new Step
            {
                Slug = "tu-sight-panel", Name = "打开装着 AR反射式瞄准镜那把枪的改枪窗口", Pause = 1.2f,
                Look = "面板里瞄准镜那一条三行字：不压、不出框",
                Stage = () =>
                {
                    GameItem gun = GearWindow.ItemIn(1);
                    if (gun == null || gun.contentWindow == null) return Fail("右手的枪没有改枪窗口");
                    GunPanel.DevShow(gun);
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    if (!GunPanel.DevOpen || GunPanel.DevItem != GearWindow.ItemIn(1)) return "不对：面板没开在这把枪上";
                    return "对：面板开着";
                }
            });
            SkCheck("tu-sight-panel-close", "关掉改枪窗口", () =>
            {
                GameItem gun = GearWindow.ItemIn(1);
                if (gun != null && gun.contentWindow != null) gun.contentWindow.Hide();
                return "对：关了";
            }, 0.3f);
        }

        private static bool TuBurst(Battle b)
        {
            if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
            HeldItem held = b.Player.Hands[1];
            held.Loaded = held.Weapon.Magazine;
            held.Jammed = false;
            b.Player.AP = b.Cfg.ActionPoints;
            _tuFoe.Hp = _tuFoe.MaxHp = 900;
            BattleView.DevReset();
            BattleView.DevSquadStale();
            Floater.DevOverlapReset();
            return Shoot(b, _tuFoe);
        }


        private static string TuFloats()
        {
            ProbeLog.Line("[飘字] 同时在飘的两行最多叠了字高的 " + (Floater.DevOverlap * 100f).ToString("0") + "%：" + Floater.DevOverlapWho);
            return MtWant("没有两行同时在飘，没量着", Floater.DevPairs > 0) + MtWant("字出了地图 " + Floater.DevOut.ToString("0.0"), Floater.DevOut <= 1f) + MtWant("飘字叠了 " + (Floater.DevOverlap * 100f).ToString("0") + "%：" + Floater.DevOverlapWho, Floater.DevOverlap < 0.2f);
        }




        private static GameItem _tuUp, _tuLaser, _tuLoose;

        private static TurretPart TuRead(GameItem part) { return TurretItem.Read(part); }


        private static bool TuUpMake()
        {
            GameItem keep = _tuItem;
            _tuNote = "";
            _tuItem = TuGive(TurretParts.TurretId);
            bool ok = _tuItem != null && TuPart(TurretLoot.Laser, 0, 0) && TuPart(TurretLoot.Speaker, 2, 0, 1) && TuPart(TurretLoot.Marker, 0, 2) && TuPart(TurretLoot.Booster, 1, 2);
            _tuUp = _tuItem;
            _tuItem = keep;
            if (!ok) return Fail("升级用的炮塔没摆齐" + _tuNote);
            _tuLaser = TurretItem.Parts(_tuUp).First(p => p.Key.Def.Id == TurretLoot.Laser).Value;
            return true;
        }

        private static void TuTipStep(string slug, string name, string look, Func<GameItem> what, Func<string[]> want)
        {

            MCheck(slug + "-off", "收起前一张提示框", () => { bool off; DevTip(null, out off); return off ? "对" : "不对"; });
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Pause = 1f, Look = look,
                Stage = () => { if (!StoreShelf.IsOpen) RunSession.OpenShelf(); bool ok; string s = DevTip(what(), out ok); return ok || Fail(s); },
                Check = () =>
                {
                    bool ok;
                    string s = DevTip(what(), out ok);
                    var missing = want().Where(w => !s.Contains(w)).ToArray();
                    return (ok && missing.Length == 0 ? "对" : "不对，缺 " + string.Join(" / ", missing)) + "：" + s.Replace("\n", " / ");
                }
            });
        }

        private static void AddTurretUpgradeSteps()
        {
            MCheck("tu-up-small", "店里把普通电子元件拖到一件电容上：当场升一级，用掉一个", () =>
            {
                _tuNote = "";
                RunSession.DevInShop(true);
                GameItem cap = TuGive(TurretParts.Of(TurretLoot.Capacitor).Id), chip = TuGive(Electronics.Common);
                if (cap == null || chip == null) return "不对：生成不了" + _tuNote;
                int before = UpgradeStock.Owned(Electronics.Common);
                string got = DevDrop(chip, cap);
                int level = TuRead(cap).Level, used = before - UpgradeStock.Owned(Electronics.Common);
                string tip = GameBridge.DevTooltipText(cap);
                bool ok = got == "做了" && level == 1 && used == 1 && tip.Contains(Loc.T("nightrun.turret.part_level", 1, 3))
                    && tip.Contains(Loc.T("nightrun.turret.part_capacitor", OwnTurret.CapacitorAp + OwnTurret.CapacitorPerLevel));
                cap.Destroy();
                return (ok ? "对" : "不对") + "：" + got + "，电容 " + level + " 级，用掉 " + used + " 个";
            });
            _steps.Add(new Step
            {
                Slug = "tu-up-graph", Name = "店里把线缆拖到零件盘里的激光炮上：开升级图", Pause = 1f,
                Look = "'炮塔激光炮'升级图，和义体左臂同一种样子：左边'伤害'线缆 0/15 能点，中间上下'贯穿''识别'，右边'烧蚀'，后三张半透明点不了；连线不穿过卡，字没出框",
                Stage = () =>
                {
                    if (!TuUpMake()) return false;
                    GameItem chip = TuChips();
                    if (chip == null) return Fail("没有料" + _tuNote);
                    string got = DevDrop(chip, _tuLaser);
                    return got == "做了" || Fail("拖上去：" + got);
                },
                Check = () => { string s = TurretPartGraph.It.DevState(); return (s == "n0 0/15+、n1 0/2锁、n2 0/1锁、n3 0/4锁" ? "对" : "不对") + "：" + s; }
            });
            _steps.Add(new Step
            {
                Slug = "tu-up-press", Name = "点三下'伤害'升满，再点一下'贯穿'", Pause = 1f,
                Look = "'伤害'3/3，往右两条线变绿；'贯穿'1/2 能看清；'识别'解锁（手头没有稀有元件时按钮点不了）；'烧蚀'还是半透明",
                Stage = () =>
                {
                    foreach (string id in new[] { "nrt_n0", "nrt_n0", "nrt_n0", "nrt_n1" })
                        if (!TurretPartGraph.It.DevPress(id)) return Fail("点不了 " + id + "：" + TurretPartGraph.It.DevState());
                    return true;
                },
                Check = () =>
                {
                    TurretPart p = TuRead(_tuLaser);
                    string got = string.Join("", p.Nodes.Select(n => n.ToString()).ToArray());
                    return (got == "3100" ? "对" : "不对") + "：四格 " + got + "；图上 " + TurretPartGraph.It.DevState();
                }
            });
            _steps.Add(new Step
            {
                Slug = "tu-up-close", Name = "关升级图（不截图）", Shot = false, Pause = 1f,
                Stage = () => { TurretPartGraph.It.Close(); return true; }
            });
            TuTipStep("tu-up-tip", "指着库存里装着激光炮、扩音器、标记器、增效件的炮塔",
                "提示框：激光炮、扩音器、标记器各一行数，激光炮下面写升了哪几格；行没压行、没出屏",
                () => _tuUp,
                () => TurretItem.BuildOf(_tuUp).Arms.Select(a => Loc.T(a.Part.Def.ArmName)).Concat(new[] { Loc.T("nightrun.turret.node_laser_damage") + " 3/3" }).ToArray());
            TuTipStep("tu-up-tip-part", "指着库存里一件升过两格的激光炮零件",
                "提示框：'[夜行]'后面写行动点、伤害、射程，下面一行写升了哪两格",
                () =>
                {
                    if (_tuLoose == null)
                    {
                        _tuLoose = TuGive(TurretParts.Of(TurretLoot.Laser).Id);
                        if (_tuLoose != null) TurretItem.SetTag(_tuLoose, TurretItem.NodesTag, "3100");
                    }
                    return _tuLoose;
                },
                () =>
                {
                    TurretArm a = TurretBuild.Of(new[] { TuRead(_tuLoose) }).Arms[0];
                    return new[] { Loc.T("nightrun.turret.arm_laser", a.Ap, TurretBuild.DataOf(a, RunSession.Config)[1], OwnTurret.LaserRange), Loc.T("nightrun.turret.node_laser_chain") + " 1/2" };
                });
            _steps.Add(new Step
            {
                Slug = "tu-up-done", Name = "增效件的说明写四种武器各加什么；收摊（不截图）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    bool ok;
                    DevTip(null, out ok);
                    GameItem boost = TuGive(TurretParts.Of(TurretLoot.Booster).Id);
                    string tip = boost != null ? GameBridge.DevTooltipText(boost) : "";
                    bool all = tip.Contains(Loc.T("nightrun.turret.boost_gun", OwnTurret.BoostShots)) && tip.Contains(Loc.T("nightrun.turret.boost_laser", OwnTurret.BoostLaserPct))
                        && tip.Contains(Loc.T("nightrun.turret.boost_speaker", OwnTurret.BoostCallRange)) && tip.Contains(Loc.T("nightrun.turret.boost_marker", OwnTurret.BoostMarks));
                    if (boost != null) boost.Destroy();
                    if (_tuUp != null) _tuUp.Destroy();
                    if (_tuLoose != null) _tuLoose.Destroy();
                    _tuUp = _tuLaser = _tuLoose = null;
                    StoreShelf.Close("测试");
                    RunSession.DevInShop(false);
                    return all || Fail("增效件的说明缺行：" + tip);
                }
            });
        }



        private const string TtKey = "炮塔", TtSpare = "备用电池";


        private const int TtPoint = TurretParts.DrawTenths / 10, TtStart = TtPoint * 3;

        private static int TtEnergy(GameItem cell) { return cell != null ? GameBridge.ChargeOf(cell, RunSession.Config).Energy : -1; }
        private static Unit TtUnit() { return AgUnit(RunSession.Current, TtKey); }


        private static bool TtPress(string act, Pos at, bool twice = true)
        {
            Battle b = RunSession.Current;
            FtNeed(Ready(b), _why);
            BattleView.DevRedraw();
            if (!BattleView.DevActPress("nightrun:turret_" + act)) { _ftBad.Add("按不了 " + act); return false; }
            BattleView.DevClick(at.X, at.Y, false);
            if (twice) { BattleView.DevClick(at.X, at.Y, false); BattleView.DevSettle(); }
            return true;
        }

        private static void TtOut()
        {
            Battle b = RunSession.Current;
            foreach (Unit f in b.Units) if (!f.IsAlly) { f.StunTurns = 99; f.Hp = f.MaxHp = 5000; }
            Pos? at = AllyRules.Nearest(b, b.Hero.Pos);
            if (at == null) { _ftBad.Add("旁边没有空格"); return; }
            int ap = b.Hero.AP;
            _agAt = at.Value;
            if (!TtPress("place", _agAt)) return;
            Unit u = TtUnit();
            FtNeed(u != null && u.Pos == _agAt && u.AP == 0 && b.Hero.AP == ap - 1, u == null ? "没站上去" : "行动点 " + u.AP + "，主角剩 " + b.Hero.AP);
        }

        private static void TtTurn()
        {
            Battle b = RunSession.Current;
            FtNeed(Ready(b), _why);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
        }

        private static void AddTurretTripSteps()
        {
            AgBegin();
            string p = "tt";
            RsStart(p, RsRat, null, "挨着的两间普通房", r => RsTwoRooms(r) && (_rsExit = 0) == 0);
            FtCheck(p + "-bring", "辅助格里一台炮塔：一把连发枪、一块剩 60 的钢板、一块剩 30 千焦的电池；背包里一块满的", TillRoute, () =>
            {
                _agMetal = FtTotals().TryGetValue(AgScrap, out _agMetal) ? _agMetal : 0;

                FtOwn(TtSpare, EnergyCells.Ids[0], Ft("背包-自己的大背包"));
                RunSession.DevReloadCarried();
                GameItem was = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                if (was != null) was.Destroy();
                GameItem t = FtOwn(TtKey, TurretParts.TurretId, null), gun = FtOwn("炮塔-连发枪", TurretParts.Of(TurretLoot.Gun).Id, null), plate = FtOwn("炮塔-钢板", TurretParts.Of(TurretLoot.Plate).Id, null), cell = FtOwn("炮塔-电池", EnergyCells.Ids[0], null);
                if (t == null || gun == null || plate == null || cell == null) return;
                TurretItem.SetTag(plate, TurretItem.DurTag, 60);
                FtNeed(TurretItem.Stock(t, gun), "连发枪装不进去");
                FtNeed(HomeReturn.TryPlaceAt(plate, TurretItem.Board(t), new GridShapeBuilder(plate.modifiedShape).SetTransform(0, 2, false, 0), 1, "[炮塔]"), "钢板装不进去");
                PowerHelper.SetPowerSourceAt(cell, TtStart);
                GraphUtils.TryAcceptAll(TuSlot(t), cell, -1);
                FtGround(TtKey);
                FtGear(TtKey, GearWindow.FirstUtilitySlot);
                FtNeed(TurretItem.BuildOf(t).Arms.Count == 1 && TurretItem.BuildOf(t).Armor.Count == 1 && TtEnergy(GameBridge.CellIn(t)) == TtStart, TuText(t));
            });
            RsWalk(p, "a", "第一间", () => _rsA);
            _steps.Add(new Step
            {
                Slug = p + "-bar", Name = "进门，指着放炮塔的按钮选好格子", Pause = 0.6f,
                Look = "底栏右边锈橙框里多出三个按钮：放置、收回、换电池，后两个是暗的；挨着的空格是淡青，选好的那格亮；提示写放置炮塔和警觉；图标没拉长",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    Pos? at = b != null && Ready(b) ? AllyRules.Nearest(b, b.Hero.Pos) : null;
                    if (at == null) return Fail("还不能动：" + _why);
                    FtNeed(b.Hero.Cells != null && b.Hero.Cells.Count == 1, "备用电池该是 1 块，数出 " + (b.Hero.Cells != null ? b.Hero.Cells.Count : 0));
                    TtPress("place", at.Value, false);
                    return true;
                },
                Check = () => { string bad = string.Join("；", _ftBad.ToArray()); _ftBad.Clear(); BattleView.DevReset(); return bad == "" ? "对" : "不对：" + bad; }
            });
            AgIn1(p, "out", () =>
            {

                GraphUtils.SwapItemsInPlace(Ft(TtSpare), Ft("炮塔-电池"));
                FtNeed(GameBridge.CellIn(Ft(TtKey)) == Ft(TtSpare), "没换成，这一条白试");
                TtOut();
                FtNeed(GameBridge.CellIn(Ft(TtKey)) == Ft("炮塔-电池") && !FtDead(Ft(TtSpare)), "战斗中白换了一块电池");
                AgLocked(TtKey); AgLocked("炮塔-电池"); AgDim(TtKey, true); });
            AgIn1(p, "turn", () =>
            {
                TtTurn();
                Unit u = TtUnit();
                FtNeed(u != null && u.AP == 2 && u.Kit != null && u.Kit.Dur == 60, u == null ? "没了" : "行动点 " + u.AP + "，装甲 " + (u.Kit != null ? u.Kit.Dur : -1));
                FtNeed(TtEnergy(Ft("炮塔-电池")) == TtPoint, "电池该剩 " + TtPoint + "，是 " + TtEnergy(Ft("炮塔-电池")));
            });
            AgIn1(p, "battery", () =>
            {
                TtTurn();
                Unit u = TtUnit();
                FtNeed(AllyRules.Head(RunSession.Current, u) != null && TtEnergy(Ft("炮塔-电池")) == 0, "电池该空了，是 " + TtEnergy(Ft("炮塔-电池")));
                TtPress("battery", _agAt);
                GameItem now = GameBridge.CellIn(Ft(TtKey));
                FtNeed(now == Ft(TtSpare) && TtEnergy(now) == 100 && AllyRules.Head(RunSession.Current, u) == null, "换上的是 " + (now != null ? now.identifier + " " + TtEnergy(now) : "空的"));
                GameItem old = Ft("炮塔-电池");
                FtNeed(!FtDead(old) && old.parentInventory != null, "换下的那块没了");
            });
            Pk(p + "-shot", "放出去、换过电池", () => true, TillQuiet);
            RsLeave(p, "a1", "没清场就走", false, b => { b.DevLoseHp(TtUnit(), 15); b.Reinforcements = 1; });
            FtCheck(p + "-stay", "留在那间房", 0f, () => { AgAt(TtKey, PackAt.Room); AgLocked(TtKey); });
            AgWalkB(p);
            FtCheck(p + "-none", "第二间里没有它", 0f, () =>
            {
                FtNeed(!RunSession.Current.Units.Any(u => AllyRules.IsFriend(u)), "第二间里多出一台");
                var w = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 50; i++) AllyGear.Pull("量时间");
                ProbeLog.Line("[炮塔] 动手前对账一次 " + (w.Elapsed.TotalMilliseconds / 50).ToString("0.00") + " 毫秒");
            });
            RsLeave(p, "b1", "什么都不做就走", false, RsNothing);
            FtCheck(p + "-turnback", "站回第一间之前", TillRoute, () => FtNeed(_rsR != null && (_rsFrom >= 0 ? RunSession.DevSetHere(_rsFrom) : RunSession.DevSetEntry()), "站不过去"));
            RsWalk(p, "a2", "回第一间", () => _rsA);
            FtCheck(p + "-there", "在原处，进门照常抽一次电", 0f, () =>
            {
                Unit u = TtUnit();
                FtNeed(u != null && u.Pos == _agAt && u.Hp == 25, u == null ? "没有" : "站在 " + u.Pos + "，生命 " + u.Hp);
                _ttHp = u != null ? u.Hp : -1;
            });
            AgIn1(p, "back", () => { foreach (Unit f in RunSession.Current.Units) if (!f.IsAlly) f.StunTurns = 99; RunSession.Current.Hero.Pos = AllyRules.Nearest(RunSession.Current, _agAt).Value; TtPress("back", _agAt); AgAt(TtKey, PackAt.Slot); AgDim(TtKey, false); FtNeed(Ft(TtKey).MayRemove(), "收回来了还锁着"); });
            FtCheck(p + "-clear", "再放出去，全放倒，自动收回", TillQuiet, () =>
            {
                Battle b = RunSession.Current;
                b.Hero.AP = 3;
                TtOut();
                b.Reinforcements = 0;
                b.Holes.Clear();
                foreach (Unit f in b.Units.Where(x => !x.IsAlly && !x.Down).ToList()) b.DevLoseHp(f, 99999);
                TtTurn();
                AgAt(TtKey, PackAt.Slot);
                FtNeed(TurretItem.HpOf(Ft(TtKey)) == _ttHp, "物品上写的生命是 " + TurretItem.HpOf(Ft(TtKey)) + "，该是 " + _ttHp);
            });
            RsLeave(p, "a3", "做完走", false, RsNothing);
            FtCheck(p + "-toexit", "站到撤离点前那间", TillRoute, () => FtNeed(RunSession.DevSetHere(_rsR.Exits[_rsExit].Room), "站不过去"));
            FtPress(p, Loc.T("nightrun.run.leave_extract"));
            FtCheck(p + "-count", "结算窗口：炮塔还在，零件、装甲、电池都在里面", 0f, () =>
            {
                GameItem t = Ft(TtKey);
                FtNeed(!FtDead(t) && TurretItem.HpOf(t) == _ttHp && TurretItem.Parts(t).Count == 2 && GameBridge.CellIn(t) == Ft(TtSpare), FtDead(t) ? "没了" : TuText(t));
                AmResetSwitches();
            });
            FtBack(p);
            WaitStep(p + "-settle", "等回店去向账写完", TillLedger);
            FtCheck(p + "-end", "回店", TillQuiet, FtClean);
            _rsNeedOut = true;
            AgEnd("turret-trip");
        }
        private static int _ttHp;



        private static void AddTurretSaveSteps(bool reload)
        {
            _room = "turret-save";
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "tus-home", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });
            if (reload)
                MCheck("tus-loaded", "读档后：零件的位置、升级、耐久，生命，电池的电都没变", () =>
                {
                    GameItem it = EmporiumEntry.Instance.GetAllOwnedItems(false, false).FirstOrDefault(TurretItem.Is);
                    if (it == null) return "不对：读档后店里没有炮塔";
                    string seen = TuText(it);
                    string want = "零件 " + TurretLoot.Gun + "@0,0/0,1、" + TurretLoot.Gun + "@2,0/2,1、" + TurretLoot.Plate + "@0,2/1,2 升 2 耐久 37、" + TurretLoot.Saver + "@1,0；武器 gun1 1 点、gun2 1 点；生命 13；电池 energy_credit 60";
                    return (seen == want ? "对" : "不对") + "：" + seen + (seen == want ? "" : "；该是 " + want);
                });
            else
                MCheck("tus-save", "店里一台装好的炮塔，用过、伤过，存档", () =>
                {
                    if (!TuMake()) return "不对：" + _why;
                    foreach (KeyValuePair<TurretPart, GameItem> kv in TurretItem.Parts(_tuItem))
                        if (kv.Key.Def.IsArmor) { TurretItem.SetTag(kv.Value, TurretItem.LevelTag, 2); TurretItem.SetTag(kv.Value, TurretItem.DurTag, 37); }
                    TurretItem.SetTag(_tuItem, TurretItem.HpTag, 13);
                    PowerHelper.SetPowerSourceAt(_tuCell, 60);
                    bool saved;
                    string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·炮塔] " + t), out saved);
                    return (saved ? "对" : "不对") + "：" + TuText(_tuItem) + "；存档：" + s;
                });
        }
    }

    internal static partial class RunSession
    {

        public static void DevInShop(bool on)
        {
            if (on) { _devShopWas = Active; Active = false; }
            else Active = _devShopWas;
        }
        private static bool _devShopWas;
    }
}
#endif
