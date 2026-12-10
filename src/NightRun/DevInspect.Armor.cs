
using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
#if !NR_RELEASE
using NightRunShared;
#endif
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{

















    internal static partial class DevInspect
    {
        private static GameItem _arItem;
        private static GameItem _arItem2;
        private static GameItem _arItem3;
        private static string _arTip;
        private static int _arFrom;
        private const int ArInner = 100;

        private static int ArUnit { get { return ArmorWear.DurPer10Hp(100, RunSession.Config); } }

        private static int ArOuter { get { return 2 * ArUnit; } }
        private static int ArStart { get { return ArOuter + ArInner; } }
        private static int ArPool { get { return ArmorWear.HpOf(ArStart, 100, RunSession.Config); } }
        private static int ArMax { get { return ArmorWear.HpMaxOf(2, RunSession.Config); } }


        private static GameItem ArSpawn(out string via)
        {




            via = "地面";
            GameItem it = GameBridge.DevSpawnFound(GearWindow.ArmorId);
            if (it != null) return it;
            it = ModHelper.SpawnItem(GearWindow.ArmorId);
            if (it != null) LiningArt.ApplyLogged(it, "无人测试 armor：地面放不下，直接放进护甲格");
            via = "不经地面";
            return it;
        }

        private static string ArSlots()
        {
            return "护甲格 1 " + (GearWindow.ArmorIn(0) == _arItem ? "是第一件" : "不是第一件") + "，护甲格 2 " + (GearWindow.ArmorIn(1) == _arItem2 ? "是第二件" : "不是第二件");
        }

        private static bool ArBoth { get { return _arItem != null && _arItem2 != null && GearWindow.ArmorIn(0) == _arItem && GearWindow.ArmorIn(1) == _arItem2; } }


        private static int ArRaw(Battle b)
        {
            Unit t = ArNear(b);
            return t == null ? -1 : t.AttackDamage;
        }


        private static Unit ArNear(Battle b)
        {
            Unit best = null;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || u.Def != EnemyDefs.Thief) continue;
                if (best == null || b.Grid.Distance(u.Pos, b.Player.Pos) < b.Grid.Distance(best.Pos, b.Player.Pos)) best = u;
            }
            return best;
        }

        private static void AddArmorSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "armor-put", Name = "两件韧棉衬垫（甲值 " + ArOuter + " 和 " + ArInner + "），各放进一个护甲格（不截图）", Shot = false,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    string via1, via2, why;
                    _arItem = ArSpawn(out via1);
                    if (_arItem == null) return Fail("第一件衬垫生成失败（ModHelper.SpawnItem 返回空）");
                    GameBridge.SetArmorNow(_arItem, ArOuter);
                    if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, _arItem, out why)) return Fail("第一件放不进护甲格 1：" + why);
                    _arItem2 = ArSpawn(out via2);
                    if (_arItem2 == null) return Fail("第二件衬垫生成失败（ModHelper.SpawnItem 返回空）");
                    GameBridge.SetArmorNow(_arItem2, ArInner);
                    if (!GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem2, out why)) return Fail("第二件放不进护甲格 2：" + why);
                    Rules.Loadout st = RunSession.DevState;
                    string got = st == null ? "没有状态" : st.Armor + " 件，耐久 " + st.ArmorDur + "，每件满 " + st.ArmorDurPerLayer + "，辅助格 " + st.UtilArmor + " 件";
                    bool ok = st != null && st.Armor == 2 && st.ArmorDur == ArStart && st.ArmorDurPerLayer == 100 && st.UtilArmor == 0 && ArBoth;
                    _index.AppendLine("（不截图）armor-put  第一件从" + via1 + "、第二件从" + via2 + "放进两个护甲格");
                    _index.AppendLine("    自动核对：" + (ok ? "对" : "不对") + "：读进来 " + got + "（预期 2 件，耐久 " + ArStart + "，每件满 100，辅助格 0 件）；" + ArSlots());
                    ProbeLog.Line("[巡检] 核对：" + (ok ? "对" : "不对") + "：armor-put 读进来 " + got + "；" + ArSlots());
                    return ok || Fail("读进来的不对：" + got + "；" + ArSlots());
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-gear", Name = "路线图上，装备窗口两个护甲格各放一件衬垫",
                Look = "左下装备窗口：上一排'左手''右手'，下一排两个'护甲'格各一件衬垫；装备窗口右边紧挨地面窗口、不压住它；右栏状态有青色'护甲值 " + ArPool + "/" + ArMax + "'",
                Pause = 1.5f,
                Stage = () => true,
                Check = () =>
                {
                    int w, openW;
                    bool overlap;
                    string info = GearWindow.DevWindowInfo(out w, out openW, out overlap);
                    Rules.Loadout st = RunSession.DevState;
                    var names = new List<string>();
                    if (st != null) foreach (StatusEntry e in StatusList.Between(st, RunSession.Config)) names.Add(e.Name);
                    bool ok = ArBoth && !overlap && w == openW && names.Contains("护甲值 " + ArPool + "/" + ArMax);
                    return (ok ? "对" : "不对") + "：" + ArSlots() + "；装备窗口 " + info + (overlap ? "，压住了背包窗口" : "，没压住背包窗口")
                         + "；路线图状态 '" + string.Join("　", names.ToArray()) + "'";
                }
            });
            ExpEnter("den-clear-1", "护甲值");
            _steps.Add(new Step
            {
                Slug = "armor-layer", Name = "站到拿铅管的小偷旁边，结束回合让他打，挨一下：先扣护甲值",
                Look = "顶栏生命条左边有青色'护甲值'条和数字 30/60（挨之前 50/60）；生命还是 100/100；右栏小块'护甲值 30/60'；记录里有'你的护甲值 -20，剩余 30。'，后面没有'你未受伤。'；挨打时人身上飘青色'护甲 -20'；左边装备窗口两个护甲格里各是那件衬垫",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (b.Player.ArmorLayers != 2 || b.Player.ArmorDur != ArStart || b.Player.ArmorHp != ArPool)
                        return Fail("进房间时护甲不对：" + b.Player.ArmorLayers + " 件，耐久 " + b.Player.ArmorDur + "，护甲值 " + b.Player.ArmorHp + "（预期 2 件 " + ArStart + " 护甲值 " + ArPool + "）");
                    if (!ArBeside(b)) return false;
                    for (int t = 0; t < 8 && !b.IsOver && b.Player.ArmorDur >= ArStart; t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return b.Player.ArmorDur < ArStart || Fail("打了 8 回合耐久是 " + b.Player.ArmorDur + "(预期挡一下后少 " + ArRaw(b) + " ÷ 10 × " + ArUnit + "）");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames;

                    int raw = ArRaw(b), hits = b.Stats.EnemyHits;
                    int want = ArPool - raw * hits;
                    int wantDur = ArStart - hits * ArmorWear.DurFor(raw, 100, RunSession.Config);
                    bool ok = raw >= 1 && hits >= 1 && b.Player.ArmorDur == wantDur && b.Player.ArmorHp == want && b.Player.Hp == b.Player.MaxHp && b.Player.Armor == 0
                              && chips.Contains("护甲值 " + want + "/" + ArMax) && BattleView.DevArmorText == want + "/" + ArMax
                              && BattleView.DevLogHas("护甲值 -" + raw + "，剩余 " + want) && ArBoth
                              && !BattleView.DevLogHas("未受伤");
                    return (ok ? "对" : "不对") + "：护甲值 " + b.Player.ArmorHp + "/" + b.Player.ArmorHpMax + "（预期 " + want + "），生命 " + b.Player.Hp + "/" + b.Player.MaxHp + "，耐久 " + b.Player.ArmorDur + "（预期 " + wantDur + "，挨 " + hits + " 下每下 " + raw + "）"
                         + "/200；顶栏 '" + BattleView.DevArmorText + "'；小块 '" + chips + "'；" + ArSlots();
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-chip", Name = "同一画面，当作鼠标指着'护甲值'那一块（ChipHover.Show）",
                Look = "'护甲值 30/60'下面出说明框，三行：'护甲值：先于生命承受伤害，承受的伤害一半计为疼痛。不会自行恢复。''耐久度：101/200。''每 10 点护甲值对应 34 点耐久度。'；框不出右栏、字不出框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    string[] names = BattleView.DevChipNames.Split('　');
                    int i = Array.FindIndex(names, n => n.StartsWith("护甲值"));
                    if (i < 0) return Fail("右栏没有'护甲值'那一块（'" + BattleView.DevChipNames + "'）");
                    _arTip = BattleView.DevChipHover(i);
                    _note = "说明框：" + _arTip;
                    return _arTip != null || Fail("指不到第 " + (i + 1) + " 块");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string want = "护甲值：先于生命承受伤害，承受的伤害一半计为疼痛。不会自行恢复。\n耐久度：" + b.Player.ArmorDur + "/200。\n每 10 点护甲值对应 " + ArUnit + " 点耐久度。";
                    UnityEngine.Vector2 at = TipBox.DevLastAt;
                    bool inside = at.x >= 0f && at.x + TipBox.W <= 320f + 0.5f;
                    bool ok = _arTip == want && inside;
                    return (ok ? "对" : "不对") + "：说明框 '" + _arTip + "'，左上角 (" + at.x + ", " + at.y + ")；预期 '" + want + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-spill", Name = "护甲值直接改成只剩 10 点（耐久 " + ArUnit + "，省时间），再挨一下：先扣完这 10 点，多出来的扣生命",
                Look = "顶栏护甲值条 0/60（空）、生命 90/100；右栏小块橙色'护甲值耗尽'；记录'你的护甲值 -10，已耗尽。'和'受到 10 点伤害'；人身上飘'护甲 -10'再飘红色'-10'",
                LogTail = 8,
                Stage = () =>
                {
                    BattleView.DevChipLeave();
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!ArBeside(b)) return false;
                    int was = b.Player.ArmorDur;
                    b.Player.ArmorDur = ArUnit;
                    b.SyncArmorHp(b.Player, false);
                    ProbeLog.Line("[巡检] armor-spill：耐久 " + was + " 直接改成 " + b.Player.ArmorDur + "（省时间），护甲值 " + b.Player.ArmorHp);
                    _arFrom = b.Events.Count;
                    for (int t = 0; t < 8 && !b.IsOver && !b.Events.Skip(_arFrom).Any(e => e.Type == EventType.ArmorHit); t++) ArTurn(b);
                    b.Player.Hp = Math.Max(b.Player.Hp, 10);
                    BattleView.DevRedraw();
                    return b.Events.Skip(_arFrom).Any(e => e.Type == EventType.ArmorHit) || Fail("打了 8 回合没挨到一下");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames;
                    int raw = ArRaw(b);
                    List<BattleEvent> ev = b.Events.Skip(_arFrom).ToList();
                    int ix = ev.FindIndex(e => e.Type == EventType.ArmorHit && e.UnitId == b.Player.Id);
                    BattleEvent hit = ix >= 0 ? ev[ix] : default(BattleEvent);
                    bool order = ix >= 0 && ix + 1 < ev.Count && ev[ix + 1].Type == EventType.Damaged && ev[ix + 1].Amount == raw - 10;

                    bool ok = ix >= 0 && hit.Amount == 10 && hit.TargetId == 0 && order && b.Player.ArmorHp == 0 && b.Player.ArmorDur == 0 && b.Player.Hp < b.Player.MaxHp
                              && chips.Contains("护甲值耗尽") && BattleView.DevLogHas("护甲值 -10，已耗尽。") && BattleView.DevArmorText == "0/" + ArMax;
                    return (ok ? "对" : "不对") + "：护甲值 " + b.Player.ArmorHp + "，耐久 " + b.Player.ArmorDur + "，生命 " + b.Player.Hp + "/" + b.Player.MaxHp + "（预期 " + (b.Player.MaxHp - (raw - 10)) + "）；"
                         + "ArmorHit " + (ix < 0 ? "无" : hit.Amount + " 点、剩 " + hit.TargetId) + "，紧跟的 Damaged " + (order ? "是 " + (raw - 10) : "不对") + "；顶栏 '" + BattleView.DevArmorText + "'；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-empty", Name = "护甲值已空，再挨一下：全额落到生命上",
                Look = "顶栏护甲值条还是 0/60；生命掉小偷的全额伤害；记录里只有'受到 N 点伤害'，没有新的护甲值那一行；右栏小块橙色'护甲值耗尽'",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!ArBeside(b)) return false;
                    _arFrom = b.Events.Count;
                    for (int t = 0; t < 8 && !b.IsOver && !b.Events.Skip(_arFrom).Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id); t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return b.Events.Skip(_arFrom).Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id) || Fail("打了 8 回合没挨到一下");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames;
                    int raw = ArRaw(b);
                    List<BattleEvent> ev = b.Events.Skip(_arFrom).ToList();
                    var dmgs = ev.Where(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id).Select(e => e.Amount).ToList();
                    bool ok = b.Player.ArmorHp == 0 && dmgs.Count >= 1 && dmgs.All(d => d == raw) && !ev.Any(e => e.Type == EventType.ArmorHit) && chips.Contains("护甲值耗尽");
                    return (ok ? "对" : "不对") + "：挨 " + dmgs.Count + " 下，每下掉 " + string.Join(",", dmgs.Select(d => d.ToString()).ToArray()) + "（预期全额 " + raw + "），新的护甲值事件 " + ev.Count(e => e.Type == EventType.ArmorHit) + " 件；小块 '" + chips + "'";
                }
            });
            _steps.Add(ArLeave("armor-route", "走回入口离开，回路线图（出房间时分回两件衬垫，写回各自的原版甲值）",
                "路线图右栏状态里有橙色'护甲值耗尽'；装备窗口两个护甲格里还是那两件衬垫",
                () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    int now = GameBridge.ArmorNow(_arItem, RunSession.Config), now2 = GameBridge.ArmorNow(_arItem2, RunSession.Config);
                    var names = new List<string>();
                    if (st != null) foreach (StatusEntry e in StatusList.Between(st, RunSession.Config)) names.Add(e.Name);
                    bool ok = now == 0 && now2 == 0 && _arItem != null && _arItem.unitCount == 1 && _arItem2 != null && _arItem2.unitCount == 1
                              && st != null && st.Armor == 2 && st.ArmorDur == 0 && names.Contains("护甲值耗尽") && ArBoth;
                    return (ok ? "对" : "不对") + "：两件衬垫甲值 " + now + "、" + now2 + "（预期 0、0）；带着 "
                         + (st == null ? "？" : st.Armor + " 件、耐久 " + st.ArmorDur) + "；路线图状态 '" + string.Join("　", names.ToArray()) + "'；" + ArSlots();
                }));
            _steps.Add(new Step
            {
                Slug = "armor-util-put", Name = "路线图上，一件新衬垫放进辅助格 1（GearWindow.DevPut → MayAdd → OnGearChanged → ReadUtility）",
                Look = "左下装备窗口辅助格 1 里是那件衬垫；右栏状态有青色'衬垫（减伤 -10）'，还有橙色'护甲值耗尽'",
                Pause = 1.5f,
                Stage = () =>
                {
                    string via, why;
                    _arItem3 = ArSpawn(out via);
                    if (_arItem3 == null) return Fail("辅助格那件衬垫生成失败（ModHelper.SpawnItem 返回空）");
                    GameBridge.SetArmorNow(_arItem3, ArInner);
                    if (!GearWindow.DevPut(GearWindow.FirstUtilitySlot, _arItem3, out why)) return Fail("衬垫放不进辅助格 1：" + why);
                    _index.AppendLine("    辅助格那件衬垫从" + via + "放进辅助格 1");
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    var names = new List<string>();
                    if (st != null) foreach (StatusEntry e in StatusList.Between(st, RunSession.Config)) names.Add(e.Name);
                    bool ok = st != null && st.UtilArmor == 1 && st.UtilArmorPieces != null && st.UtilArmorPieces.Length == 1 && st.UtilArmorPieces[0] == ArInner
                              && GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == _arItem3 && names.Contains("衬垫（减伤 -10）") && names.Contains("护甲值耗尽");
                    return (ok ? "对" : "不对") + "：辅助格 " + (st == null ? "？" : st.UtilArmor + " 件，耐久 " + (st.UtilArmorPieces == null ? "无" : string.Join(",", st.UtilArmorPieces.Select(x => x.ToString()).ToArray())))
                         + "；路线图状态 '" + string.Join("　", names.ToArray()) + "'";
                }
            });
            ExpEnter("den-clear-1", "衬垫放辅助格");
            _steps.Add(new Step
            {
                Slug = "armor-util-room", Name = "进房间：辅助格里有衬垫 = 重甲；站到小偷旁边挨一下：每下 −33%，护甲格里两件耐久 0 不再扣，剩下的扣生命",
                Look = "右栏小块青色'衬垫（减伤 -10）'和橙色'护甲值耗尽'；记录'受到 10 点伤害'（小偷 20 点 −10）；顶栏护甲值条 0/60",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (b.Player.ArmorWeight != ArmorWeight.Heavy || b.MoveCellsOf(b.Player) != b.Cfg.MoveCellsHeavy)
                        return Fail("进房间时不是重甲：" + b.Player.ArmorWeight + "，移动 " + b.MoveCellsOf(b.Player) + " 格");
                    if (!ArBeside(b)) return false;
                    _arFrom = b.Events.Count;
                    for (int t = 0; t < 8 && !b.IsOver && !b.Events.Skip(_arFrom).Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id); t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return b.Events.Skip(_arFrom).Any(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id) || Fail("打了 8 回合没挨到一下");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames;
                    int raw = ArRaw(b);
                    var dmgs = b.Events.Skip(_arFrom).Where(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id).Select(e => e.Amount).ToList();
                    bool ok = b.Player.Armor == 1 && b.Player.ArmorWeight == ArmorWeight.Heavy && b.MoveCellsOf(b.Player) == 2 && b.ChargeCellsOf(b.Player) == 4 && b.Conspicuous() >= b.Cfg.VisionHeavyArmorBonus
                              && dmgs.Count >= 1 && dmgs.All(d => d == b.ArmorCut(raw, 1)) && b.Player.UtilArmorPieces != null && b.Player.UtilArmorPieces[0] == ArInner - ArmorWear.WearFor(b.Absorbed(raw, 1), b.Cfg) * dmgs.Count
                              && chips.Contains("衬垫（减伤 -" + b.Cfg.ArmorCutPerPiece + "）") && !b.CanApply(BattleAction.Sprint(), out _)
                              && BattleView.DevTags.Contains("每件使饱食消耗 +" + b.Cfg.UtilArmorFedPct + "%")
                              && (b.Player.Needs == null || b.Player.Needs.RoundFed(b.Cfg) == b.Cfg.FedPerRound * (100 + b.Cfg.UtilArmorFedPct) / 100);
                    return (ok ? "对" : "不对") + "：" + b.Player.ArmorWeight + "，移动 " + b.MoveCellsOf(b.Player) + " 格、冲锋 " + b.ChargeCellsOf(b.Player) + " 格，察觉 +" + b.Conspicuous()
                         + "；挨 " + dmgs.Count + " 下每下掉 " + string.Join(",", dmgs.Select(d => d.ToString()).ToArray()) + "（预期 " + b.ArmorCut(raw, 1) + "）；辅助格衬垫耐久 " + (b.Player.UtilArmorPieces == null ? "无" : b.Player.UtilArmorPieces[0].ToString()) + "；小块 '" + chips + "'";
                }
            });
            _steps.Add(ArLeave("armor-util-route", "走回入口离开，回路线图（辅助格那件衬垫的耐久写回它的原版甲值）",
                "路线图右栏状态有'衬垫（减伤 -10）'；辅助格 1 里还是那件衬垫",
                () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    int now3 = GameBridge.ArmorNow(_arItem3, RunSession.Config);
                    int dmgTaken = (ArInner - now3) * 10 / Math.Max(1, RunSession.Config.ArmorWearPer10);
                    var names = new List<string>();
                    if (st != null) foreach (StatusEntry e in StatusList.Between(st, RunSession.Config)) names.Add(e.Name);
                    bool ok = now3 < ArInner && now3 > 0 && dmgTaken >= 1 && st != null && st.UtilArmor == 1 && st.UtilArmorPieces != null && st.UtilArmorPieces[0] == now3
                              && GameBridge.ArmorNow(_arItem, RunSession.Config) == 0 && GameBridge.ArmorNow(_arItem2, RunSession.Config) == 0 && GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == _arItem3 && names.Contains("衬垫（减伤 -10）");
                    return (ok ? "对" : "不对") + "：辅助格那件甲值 " + now3 + "（出发时 " + ArInner + "，挡了 " + dmgTaken + " 点）；带着辅助格 " + (st == null ? "？" : st.UtilArmor + " 件") + "；路线图状态 '" + string.Join("　", names.ToArray()) + "'";
                }));
            AddArmor156Steps();
            _steps.Add(new Step
            {
                Slug = "armor-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；装备格里的东西送回店里；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (!RunSession.Active) return Fail("不在夜行地点");
                    ModHelper.ReturnFromAfterhour(false);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-shop-tip", Name = "回到店里：衬垫的提示框（'[夜行]'那一段写在左上进度框里）",
                Look = "进度框里'[夜行] 置于护甲格：护甲值 +30'和灰字'先于生命承受伤害，每 10 点对应耐久度 34''最多 2 件；战斗中可用韧棉织物修理'；'[夜行] 置于辅助格：每次受到的伤害 -10'和灰字'按重甲计：移动 2 格，冲锋 4 格''他人察觉你的范围 +1 格'；蓝字'耐久度：0/100'，灰字'辅助格里每抵挡 10 点伤害，耐久度 -2''耐久度归零后不再减伤'",
                Stage = () =>
                {
                    bool away = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                    if (away || RunSession.Active) return Fail("还没回到店里");
                    if (_arItem == null) return Fail("没有那一叠衬垫");
                    _note = FTip(_arItem);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(_arItem);
                    RulesConfig c = RunSession.Config;
                    int now = GameBridge.ArmorNow(_arItem, c), now2 = _arItem2 != null ? GameBridge.ArmorNow(_arItem2, c) : -1;
                    bool inShop = _arItem.parentInventory != null, inShop2 = _arItem2 != null && _arItem2.parentInventory != null;

                    string f = GameBridge.DevTooltipText(_arItem, true);
                    bool folded = f.Contains("[夜行] 置于护甲格") && f.Contains(Loc.T("nightrun.tip.armor_head_util", c.ArmorCutPerPiece)) && f.Contains("耐久度：0/100")
                                  && f.Contains(Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail))) && !f.Contains("按重甲计") && !f.Contains("先于生命")
                                  && !t.Contains(Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail)));
                    if (!folded) ProbeLog.Line("[巡检] 衬垫缩起来的提示框不对：" + Flat(f));
                    bool ok = folded && now == 0 && now2 == 0 && t.Contains("耐久度：0/100")
                              && t.Contains("[夜行] 置于护甲格：护甲值 +" + c.ArmorHpPerPiece) && t.Contains("先于生命承受伤害，每 10 点对应耐久度 " + ArUnit) && t.Contains(Loc.T("nightrun.tip.armor_fixed", GearWindow.MaxArmorLayers))
                              && t.Contains(Loc.T("nightrun.tip.armor_head_util", c.ArmorCutPerPiece)) && t.Contains(Loc.T("nightrun.tip.stack_yes")) && t.Contains("按重甲计：移动 " + c.MoveCellsHeavy + " 格，冲锋 " + c.ChargeCellsHeavy + " 格")
                              && t.Contains("他人察觉你的范围 +" + c.VisionHeavyArmorBonus + " 格")
                              && t.Contains("辅助格里每抵挡 10 点伤害，耐久度 -" + c.ArmorWearPer10) && inShop && inShop2;


                    GameItem own = GameBridge.DevSpawnLoose("nightrun.ammo_45");
                    var foot = new RichTextBuilder();
                    string modName = null;
                    if (own != null)
                    {
                        modName = ModSourceHelper.GetItemModName(own);
                        ModSourceHelper.CreateTooltip(foot, own);
                        GraphUtils.DestroyIfUnplaced(own, "nightrun.dev");
                    }
                    string footText = foot.IsEmpty() ? "" : foot.Build().nakedText;
                    string shortName = Loc.T("nightrun.tip.mod_short");
                    ok = ok && modName == shortName && string.IsNullOrEmpty(ModSourceHelper.GetItemModName(_arItem))
                         && (!EmporiumOption.ShowModSourceInTooltip || footText.Contains(shortName)) && !footText.Contains("Probably Stolen");
                    return (ok ? "对" : "不对") + "：甲值 " + now + "、" + now2 + "；第一件" + (inShop ? "在某个库存里" : "不在任何库存里") + "，第二件" + (inShop2 ? "在某个库存里" : "不在任何库存里") + "；长夜弹药的模组名 '" + modName + "'，提示框那一行：'" + Flat(footText) + "'；提示框：" + Flat(t);
                }
            });
        }


        private static Step ArLeave(string slug, string name, string look, Func<string> check)
        {
            return new Step
            {
                Slug = slug, Name = name, Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Pos != _entry)
                    {
                        if (b.UnitAt(_entry) != null) return Fail("入口上站着人");
                        Teleport(b, _entry);
                    }
                    BattleView.DevReset();
                    string why;
                    if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    _roomOk = false;
                    _room = "route";
                    return true;
                },
                Check = check
            };
        }


        private static bool ArBeside(Battle b)
        {
            if (!Ready(b)) return false;
            Unit t = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && u.Def == EnemyDefs.Thief);
            if (t == null) return Fail("房间里没有拿铅管的小偷");
            Pos stand = new Pos(-1, -1);
            foreach (Pos p in new[] { new Pos(t.Pos.X - 1, t.Pos.Y), new Pos(t.Pos.X + 1, t.Pos.Y), new Pos(t.Pos.X, t.Pos.Y - 1), new Pos(t.Pos.X, t.Pos.Y + 1) })
                if (b.Player.Pos == p || (b.Grid.Walkable(p) && b.UnitAt(p) == null && b.BodyAt(p) == null)) { stand = p; break; }
            if (stand.X < 0) return Fail("小偷旁边没有空格");
            if (b.Player.Pos != stand) Teleport(b, stand);
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Hostile;
            PlanSure(b, t);
            BattleView.DevReset();
            return true;
        }


        private static void ArTurn(Battle b)
        {
            b.Player.Hp = b.Player.MaxHp;
            b.Player.Bleeding = false;
            b.Player.Pain = 0;

            Unit near = ArNear(b);
            foreach (Unit u in b.Units)
                if (!u.IsAlly && !u.Down && u != near) { u.StunTurns = 1; u.Intent = new Intent { Kind = IntentKind.Stunned }; }

            if (near != null) ForceCard(b, near, CardKind.Pursue);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
        }
    }
}

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static int _a156Util;

        private static void AddArmor156Steps()
        {
            MCheck("a156-setup", "路线图上两件护甲格的衬垫改回满耐久，重读", () =>
            {
                _a156Util = GameBridge.ArmorNow(_arItem3, RunSession.Config);
                GameBridge.SetArmorNow(_arItem, ArInner);
                GameBridge.SetArmorNow(_arItem2, ArInner);
                RunSession.RereadArmorBetweenRooms("无人测试 156");

                EmporiumEntry shop = EmporiumEntry.Instance;
                if (shop != null && shop.afterhourInventory != null && shop.afterhourInventory.childItems != null)
                    foreach (GameItem g in shop.afterhourInventory.childItems.ToArray())
                        if (g != null && g != _arItem && g != _arItem2 && g != _arItem3) ProbeLog.Try("无人测试 156：腾地面", g.Destroy);
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.Armor == 2 && st.ArmorDur == 2 * ArInner && st.UtilArmor == 1;
                return (ok ? "对" : "不对") + "：护甲格 " + (st == null ? "？" : st.Armor + " 件、耐久 " + st.ArmorDur + "，辅助格 " + st.UtilArmor + " 件");
            });
            ExpEnter("den-clear-1", "房间里脱护甲");
            MCheck("a156-util-off", "房间里把辅助格的衬垫拿到地上：不是重甲、移动照没穿、能冲刺、不减伤、不多扣饱食", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                if (b.Player.ArmorWeight != ArmorWeight.Heavy) return "不对：拿出来之前就不是重甲";
                GameBridge.DevToGround(_arItem3);
                if (GearWindow.ItemIn(GearWindow.FirstUtilitySlot) != null) return "不对：衬垫没拿出辅助格";
                string why;
                bool sprint = b.CanApply(BattleAction.Sprint(), out why);
                bool ok = b.Player.ArmorWeight == ArmorWeight.None && b.Player.Armor == 0 && b.Player.UtilArmorPieces == null
                          && b.MoveCellsOf(b.Player) == b.Cfg.MoveCellsNoArmor && sprint && (b.Player.Needs == null || b.Player.Needs.UtilPieces == 0);
                return (ok ? "对" : "不对") + "：" + b.Player.ArmorWeight + "，减伤件数 " + b.Player.Armor + "，移动 " + b.MoveCellsOf(b.Player) + " 格，冲刺" + (sprint ? "能用" : "不能用 " + why);
            });
            MCheck("a156-worn-off", "房间里把护甲格的两件依次拿到地上：护甲值 60 → 30 → 没有，拿出来那件的耐久写在它自己身上", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";

                b.Player.ArmorDur = ArInner + ArInner / 2;
                b.SyncArmorHp(b.Player, false);
                int[] pieces = (int[])Battle.ArmorPiecesOf(b.Player).Clone();
                GameBridge.DevToGround(_arItem);
                int now1 = GameBridge.ArmorNow(_arItem, b.Cfg);
                int hp1 = b.Player.ArmorHp, max1 = b.Player.ArmorHpMax, layers1 = b.Player.ArmorLayers;
                GameBridge.DevToGround(_arItem2);
                int now2 = GameBridge.ArmorNow(_arItem2, b.Cfg);
                bool ok = now1 == pieces[0] && now2 == pieces[1] && layers1 == 1 && max1 == b.Cfg.ArmorHpPerPiece
                          && hp1 == ArmorWear.HpOf(pieces[1], ArInner, b.Cfg)
                          && b.Player.ArmorLayers == 0 && b.Player.ArmorHp == 0 && b.Player.ArmorHpMax == 0;
                return (ok ? "对" : "不对") + "：进房时各件 " + pieces[0] + "、" + pieces[1] + "；拿走第一件后 " + layers1 + " 件、护甲值 " + hp1 + "/" + max1
                       + "；拿完 " + b.Player.ArmorLayers + " 件、护甲值 " + b.Player.ArmorHp + "/" + b.Player.ArmorHpMax + "；两件甲值 " + now1 + "、" + now2;
            });
            _steps.Add(ArLeave("a156-route", "走回入口离开：身上没有衬垫，拿下来的两件耐久没被改掉", "路线图右栏状态没有护甲值和衬垫", () =>
            {
                Rules.Loadout st = RunSession.DevState;
                int now1 = GameBridge.ArmorNow(_arItem, RunSession.Config), now2 = GameBridge.ArmorNow(_arItem2, RunSession.Config);
                bool ok = st != null && st.Armor == 0 && st.UtilArmor == 0 && now1 + now2 == ArInner + ArInner / 2;
                return (ok ? "对" : "不对") + "：护甲格 " + (st == null ? "？" : st.Armor + " 件，辅助格 " + st.UtilArmor + " 件") + "；两件甲值 " + now1 + "、" + now2;
            }));
            MCheck("a156-restore", "三件放回原来的格子", () =>
            {
                string why = "";
                GameBridge.SetArmorNow(_arItem, 0);
                GameBridge.SetArmorNow(_arItem2, 0);
                GameBridge.SetArmorNow(_arItem3, _a156Util);
                bool ok = GearWindow.DevPut(GearWindow.FirstArmorSlot, _arItem, out why) && GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem2, out why)
                          && GearWindow.DevPut(GearWindow.FirstUtilitySlot, _arItem3, out why);
                return (ok ? "对" : "不对") + "：" + (ok ? "放回了" : why);
            });
            AddTool122Steps();
        }
    }
}

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _t122Bar, _t122Wire;

        private static void AddTool122Steps()
        {
            MCheck("t122-rename", "身上的撬棍、线缆清掉，放一根改了名的撬棍", () =>
            {
                T122Clear();
                _t122Bar = GameBridge.DevSpawnFound(Abilities.CrowbarId);
                if (_t122Bar == null) return "不对：撬棍生成不出来";
                GeneralHelper.SetCustomName(_t122Bar, "开门用的");
                string shown = _t122Bar.GetDisplayName(true);
                return (shown == "开门用的" && _t122Bar.identifier == Abilities.CrowbarId ? "对" : "不对") + "：" + _t122Bar.identifier + "，显示名 " + shown;
            });
            ExpEnter("den-clear-1", "改了名的撬棍");
            MCheck("t122-renamed-room", "改了名的撬棍带进房间：认得", () => T122Expect(true, false));
            _steps.Add(ArLeave("t122-route1", "走回入口离开", "回到路线图", () => "对"));
            MCheck("t122-empty", "撬棍拿掉，空手进房间", () => { T122Clear(); return "对"; });
            ExpEnter("den-clear-1", "房间里才拿到工具");
            MCheck("t122-none", "进房间时没带工具", () => T122Expect(false, false));
            MCheck("t122-pick", "房间里往地上放一根改了名的撬棍、一捆线缆", () =>
            {
                _t122Bar = GameBridge.DevSpawnFound(Abilities.CrowbarId);
                _t122Wire = GameBridge.DevSpawnFound("wire");
                if (_t122Bar == null || _t122Wire == null) return "不对：生成不出来";
                GeneralHelper.SetCustomName(_t122Bar, "开门用的");
                return "对";
            }, 1.5f);
            MCheck("t122-picked", "不出房间：撬棍、线缆当场认得", () => T122Expect(true, true));
            MCheck("t122-drop", "房间里这两件没了", () => { T122Clear(); return "对"; }, 1.5f);
            MCheck("t122-dropped", "不出房间：当场不认了", () => T122Expect(false, false));
            _steps.Add(ArLeave("t122-route2", "走回入口离开", "回到路线图", () => "对"));
        }

        private static string T122Expect(bool bar, bool wire)
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：房间没了";
            return (b.HasCrowbar == bar && b.HasWire == wire ? "对" : "不对") + "：撬棍 " + b.HasCrowbar + "（应为 " + bar + "），线缆 " + b.HasWire + "（应为 " + wire + "）";
        }


        private static void T122Clear()
        {
            EmporiumEntry shop = EmporiumEntry.Instance;
            if (shop == null) return;
            foreach (GameItem g in shop.GetAllAfterhourOwnedItems().Concat(GearWindow.Items()).ToArray())
                if (g != null && (g.identifier == Abilities.CrowbarId || g.identifier == "wire")) ProbeLog.Try("无人测试 122：清工具", g.Destroy);
        }
    }
}

#if !NR_RELEASE


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly List<GameItem> _lfMade = new List<GameItem>();
        private static GameItem _lfHomeLining;

        private static GameItem LfSpawn(string id, int armor = -1)
        {
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) return null;
            _lfMade.Add(it);
            if (armor >= 0) GameBridge.SetArmorNow(it, armor);
            return it;
        }

        private static void LfCleanup()
        {
            foreach (GameItem it in _lfMade)
                if (it != null) ProbeLog.Try("无人测试 lining236：销毁", it.Destroy);
            _lfMade.Clear();
        }





        private static string LfHits(GameItem target, out int self)
        {
            self = 0;
            var el = target as GameItemElement;
            if (el == null) return "不是格子里的物品";
            if (el.background == null) return "还没画出来（background 为空）";
            RectTransform rt = el.background.rectTransform;
            if (rt == null || !rt.gameObject.activeInHierarchy) return "画面没显示（background 不在场景里显示）";
            return LfHitsIn(rt, el, out self) + "；" + LfImg(el);
        }

        private static string LfImg(GameItemElement el)
        {
            Image img = el.background != null ? el.background.image : null;
            return img != null ? "background 接不接射线 " + img.raycastTarget + "、透明阈值 " + img.alphaHitTestMinimumThreshold : "background 没有 Image";
        }


        private static string LfHitsIn(RectTransform rt, GameItemElement el, out int self)
        {
            self = 0;
            if (rt == null || !rt.gameObject.activeInHierarchy) return "这块地方没显示";
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            int other = 0, none = 0;
            var names = new List<string>();
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var p = new Vector2(Mathf.Lerp(a.x, b.x, 0.2f + 0.3f * i), Mathf.Lerp(a.y, b.y, 0.2f + 0.3f * j));
                    GameItemElement hit = null;
                    try { hit = RenderHandler.RaycastElement<GameItemElement>(p, null); } catch (Exception ex) { names.Add("出错 " + ex.GetType().Name); continue; }
                    if (hit == el) self++;
                    else if (hit != null) { other++; names.Add("别的物品 " + hit.identifier); }
                    else { none++; names.Add("没认出（最上面是 " + LfTop(p) + "）"); }
                }
            return "格子 " + (int)a.x + "," + (int)a.y + "–" + (int)b.x + "," + (int)b.y + "：9 个点认出是它 " + self + "、认成别的 " + other + "、没认出 " + none
                + (names.Count > 0 ? "（" + string.Join("；", names.Distinct().ToArray()) + "）" : "");
        }


        private static string LfSlotHits(int i, GameItem l, out int self)
        {
            string own = LfHits(l, out self);
            if (self > 0) return own;
            GameSlotInventory s = GearWindow.DevSlot(i);
            if (s == null) return own + "；装备窗口没开（第 " + i + " 格为空）";
            return own + "；改量护甲格那块：" + LfHitsIn(s.rectTransform, l as GameItemElement, out self) + "；" + (l is GameItemElement ? LfImg((GameItemElement)l) : "");
        }


        private static string LfTop(Vector2 p)
        {
            if (EventSystem.current == null) return "没有 EventSystem";
            var data = new PointerEventData(EventSystem.current) { position = p };
            var res = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, res);
            if (res.Count == 0) return "什么都没有";
            return string.Join(" > ", res.Take(3).Select(r => r.gameObject != null ? r.gameObject.name + (r.gameObject.GetComponent<TreeNodeRender>() != null ? "[TNR]" : "") : "?").ToArray());
        }


        private static string LfDrop(GameItem fabric, GameItem lining)
        {
            bool has = LiningRepair.Has(lining), may = fabric.MayTarget(lining), can = fabric.CanTarget(lining);
            string before = GameBridge.ArmorNow(lining, RunSession.Config) + "/" + GameBridge.ArmorMax(lining, RunSession.Config);
            if (may && can)
            {
                DragRules.DevNoKeptCheck = true;
                try { DevDrop(fabric, lining); }
                finally { DragRules.DevNoKeptCheck = false; }
            }
            string after = GameBridge.ArmorNow(lining, RunSession.Config) + "/" + GameBridge.ArmorMax(lining, RunSession.Config);
            return "套了回调 " + has + "、MayTarget " + may + "、CanTarget " + can + "、归属 " + GeneralHelper.IsItemEffectivelyOwned(fabric) + "/" + GeneralHelper.IsItemEffectivelyOwned(lining)
                + "、织物没用过 " + LiningRepair.FabricUnused(fabric) + "，耐久 " + before + " → " + after;
        }

        private static void AddLining236Steps()
        {
            _room = "lf";
            _lfMade.Clear();
            _lfHomeLining = null;
            KeepAfterLeave = true;


            GameItem s1 = null, s2 = null;
            MCheck("lf-open", "路线图上：打开背包（装备窗口跟着显示），护甲格 1、2 各放一件耐久 0 的衬垫（照从店里带出门：店里扫过、套了回调）；等 1.5 秒排版", () =>
            {
                if (!RunSession.Active || RunSession.Fighting) return "不对：开跑时不在路线图上（Active " + RunSession.Active + "、Fighting " + RunSession.Fighting + "）";
                PzClearArmor();

                string tog = "";
                if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                if (!GearWindow.DevShown) return "不对：打开背包后装备窗口还是没显示（" + tog + "）";
                s1 = LfSpawn(GearWindow.ArmorId, 0);
                s2 = LfSpawn(GearWindow.ArmorId, 0);
                LiningArt.ApplyLogged(s1, "无人测试 lining236（照从店里带出门：店里扫过）");
                LiningArt.ApplyLogged(s2, "无人测试 lining236");
                string why;
                if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, s1, out why)) return "不对：放不进护甲格 1：" + why;
                if (!GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, s2, out why)) return "不对：放不进护甲格 2：" + why;
                _lfHomeLining = s1;
                _lfMade.Remove(s1);
                return "对：背包" + (tog != "" ? "（" + tog + "）" : "开着") + "，两件衬垫放进了护甲格";
            }, 1.5f);

            MCheck("lf-control", "对照：外出窗口里几件原版物品，鼠标停在上面原版认得出（这几处拖放平时就好用，认不出说明是量法的毛病）", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                List<GameItem> all = e != null ? e.GetAllAfterhourOwnedItems() : null;
                if (all == null) return "不对：拿不到外出的物品";
                var r = new List<string>();
                int good = 0, tried = 0;
                foreach (GameItem it in all)
                {
                    var el = it as GameItemElement;
                    if (el == null || el.background == null || !el.background.rectTransform.gameObject.activeInHierarchy || GearWindow.Items().Contains(it)) continue;
                    int one;
                    string h = LfHits(it, out one);
                    tried++;
                    if (one >= 5) good++;
                    r.Add(it.identifier + "：" + h);
                    if (tried >= 3) break;
                }
                return (tried > 0 && good == tried ? "对" : "不对") + "：量了 " + tried + " 件、认得出的 " + good + " 件；" + string.Join(" | ", r.ToArray());
            });

            MCheck("lf-slot1", "路线图上：护甲格 1 里耐久 0 的衬垫，鼠标停在它上面原版认得出；地面的新织物拖上去修满", () =>
            {
                GameItem l = s1;
                if (l == null) return "不对：上一步没放成";
                GameItem f = PzFabric();
                if (f == null) return "不对：地面放不下织物";
                int self;
                string hits = LfSlotHits(GearWindow.FirstArmorSlot, l, out self);
                string drop = LfDrop(f, l);
                bool ok = self == 9 && GameBridge.ArmorNow(l, RunSession.Config) == 100;
                GameBridge.SetArmorNow(l, 0);
                return (ok ? "对" : "不对") + "：" + hits + "；松手：" + drop;
            });

            MCheck("lf-slot2", "路线图上：护甲格 2 里耐久 0 的衬垫，鼠标停在它上面原版认得出；拖织物修满", () =>
            {
                GameItem l = s2;
                if (l == null) return "不对：上一步没放成";
                GameItem f = PzFabric();
                if (f == null) return "不对：地面放不下织物";
                int self;
                string hits = LfSlotHits(GearWindow.FirstArmorSlot + 1, l, out self);
                string drop = LfDrop(f, l);
                bool ok = self == 9 && GameBridge.ArmorNow(l, RunSession.Config) == 100;
                return (ok ? "对" : "不对") + "：" + hits + "；松手：" + drop;
            });



            MCheck("lf-clobber", "路线图上：护甲格 1 那件的回调被换掉（模拟别的 mod 直接赋值），等 1.5 秒", () =>
            {
                GameItem l = s1;
                if (l == null) return "不对：没有护甲格 1 那件";
                l.mayItemTargetThisFunc = null;
                l.canItemTargetThisFunc = null;
                l.onItemTargetThisFunc = null;
                return "对：换掉后套了回调 " + LiningRepair.Has(l) + "（要 False）";
            }, 1.5f);

            MCheck("lf-clobber2", "路线图上：过了 1.5 秒，护甲格 1 那件补上了回调、拖织物修满", () =>
            {
                GameItem l = s1;
                if (l == null) return "不对：没有护甲格 1 那件";
                GameItem f = PzFabric();
                if (f == null) return "不对：地面放不下织物";
                string drop = LfDrop(f, l);
                bool ok = GameBridge.ArmorNow(l, RunSession.Config) == 100;
                GameBridge.SetArmorNow(l, 0);
                return (ok ? "对" : "不对") + "：松手：" + drop;
            });

            MCheck("lf-usedlog", "路线图上：拿用过的织物（耐久 500/1000）停在耐久 0 的衬垫上，不收，日志写 !! 和原因", () =>
            {
                GameItem l = s1;
                GameItem f = PzFabric();
                if (l == null || f == null) return "不对：没有衬垫或织物";
                DurabilityHelper.SetDurability(f, 500, DurabilityHelper.GetMaxDurability(f), DurabilityHelper.GetMaxDurability(f));
                bool may = f.MayTarget(l);
                string why = LiningRepair.WhyNot(f, l);
                bool ok = !may && why.Contains("用过");
                return (ok ? "对" : "不对") + "：MayTarget " + may + "（要 False），原因：" + why + "（日志里要有一行 '[修衬垫] 原版问了能不能拖到'，规则本来不收，不带 !!）";
            });

            _steps.Add(new Step
            {
                Slug = "lf-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；护甲格 1 那件耐久 0 的衬垫照原样送回店里；不截图）", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) ModHelper.ReturnFromAfterhour(false); return true; }
            });


            MCheck("lf-home-lining", "店里：从护甲格送回店里的那件耐久 0 的衬垫，鼠标停在它上面认得出；店里的新织物拖上去修满", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                GameItem l = _lfHomeLining;
                if (l == null) return "不对：路线图那步没放成衬垫";
                _lfMade.Add(l);
                string where = l.parentInventory != null ? "在 " + HomeReturn.PlaceName(l.parentInventory) : "哪儿都不在";
                GameItem f = LfSpawn(LiningRepair.FabricId);
                GraphUtils.EmporiumTryAdd(f);
                int self;
                string hits = LfHits(l, out self);
                string drop = LfDrop(f, l);
                bool ok = GameBridge.ArmorNow(l, RunSession.Config) == 100;
                return (ok ? "对" : "不对") + "：衬垫" + where + "；" + hits + "；松手：" + drop;
            });

            MCheck("lf-shop-tip", "店里：新进店的耐久 0 的衬垫，提示框写'[使用韧棉织物修理]'的那一刻回调已经在，马上拖织物修满", () =>
            {
                GameItem l = LfSpawn(GearWindow.ArmorId, 0);
                GraphUtils.EmporiumTryAdd(l);
                bool hasNow = LiningRepair.Has(l);
                string tip = GameBridge.DevTooltipText(l);
                bool hint = tip.Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                bool hasAfterTip = LiningRepair.Has(l);
                GameItem f = LfSpawn(LiningRepair.FabricId);
                GraphUtils.EmporiumTryAdd(f);
                string drop = LfDrop(f, l);
                bool ok = hint && hasAfterTip && GameBridge.ArmorNow(l, RunSession.Config) == 100;
                return (ok ? "对" : "不对") + "：进店那一刻套了回调 " + hasNow + "，提示框写可修 " + hint + "，读完提示框套了回调 " + hasAfterTip + "；松手：" + drop;
            });

            MCheck("lf-shop-new", "店里：新进店的耐久 0 的衬垫（不读提示框、不手动套回调），等 1.5 秒", () =>
            {
                GameItem l = LfSpawn(GearWindow.ArmorId, 0);
                GraphUtils.EmporiumTryAdd(l);
                return "对（记录）：刚进店时套了回调 " + LiningRepair.Has(l);
            }, 1.5f);

            MCheck("lf-shop-new2", "店里：上一步那件衬垫过了 1.5 秒，套上了回调、拖织物修满", () =>
            {
                GameItem l = _lfMade.LastOrDefault(x => x != null && x.identifier == GearWindow.ArmorId && x != _lfHomeLining);
                if (l == null) return "不对：上一步没生成衬垫";
                GameItem f = LfSpawn(LiningRepair.FabricId);
                GraphUtils.EmporiumTryAdd(f);
                string drop = LfDrop(f, l);
                bool ok = GameBridge.ArmorNow(l, RunSession.Config) == 100;
                return (ok ? "对" : "不对") + "：松手：" + drop;
            });

            MCheck("lf-shop-stack", "店里：一叠 3 块的织物拖到耐久 0 的衬垫上，修满、织物剩 2 块", () =>
            {
                GameItem l = LfSpawn(GearWindow.ArmorId, 0);
                LiningArt.ApplyLogged(l, "无人测试 lining236");
                GraphUtils.EmporiumTryAdd(l);
                GameItem f = LfSpawn(LiningRepair.FabricId);
                f.SetUnitCount(3);
                int set = f.unitCount;
                if (set < 2) return "对：原版韧棉织物叠不起来（SetUnitCount(3) 后还是 " + set + " 块），这一步不适用";
                GraphUtils.EmporiumTryAdd(f);
                int inStore = f.unitCount;
                if (inStore < 2) return "对：原版韧棉织物放进店里就拆成一块一块（叠 " + set + " 块，放进店里后这一份 " + inStore + " 块），玩家拿不到一叠，这一步不适用";
                string drop = LfDrop(f, l);
                int left = f != null ? f.unitCount : -1;
                bool ok = GameBridge.ArmorNow(l, RunSession.Config) == 100 && left == 2;
                return (ok ? "对" : "不对") + "：叠了 " + set + " 块；松手：" + drop + "，织物剩 " + left + " 块";
            });

            MCheck("lf-cleanup", "收尾：这一组生成的东西销毁", () => { LfCleanup(); return "对：销毁了"; });
        }
    }
}
#endif

#if !NR_RELEASE


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly List<GameItem> _rpMade = new List<GameItem>();

        private static GameItem RpMake(string id, bool own, int armor = -1)
        {
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) return null;
            _rpMade.Add(it);
            GeneralHelper.SetItemOwned(it, own);
            if (armor >= 0) GameBridge.SetArmorNow(it, armor);
            if (id == GearWindow.ArmorId) LiningArt.ApplyLogged(it, "无人测试 repair");
            return it;
        }

        private static string RpDur(GameItem lining)
        {
            return GameBridge.ArmorNow(lining, RunSession.Config) + "/" + GameBridge.ArmorMax(lining, RunSession.Config);
        }

        private static void RpCleanup()
        {
            foreach (GameItem it in _rpMade)
                if (it != null) ProbeLog.Try("无人测试 repair：销毁", it.Destroy);
            _rpMade.Clear();
        }

        private static void AddRepairSteps()
        {
            _room = "repair";
            _rpMade.Clear();
            KeepAfterLeave = true;


            MCheck("rp-night", "夜行途中不在战斗里：耐久 0 的衬垫拖上新织物收、提示框有修理提示；养鼠人护具不收、不写", () =>
            {
                if (!RunSession.Active) return "对：开跑时不在夜行里，这一步跳过（夜行途中由 prize 一组测）";
                if (RunSession.Fighting) return "不对：开跑时在战斗里";
                GameItem l = RpMake(GearWindow.ArmorId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                GameItem g = RpMake(Abilities.RatGuardId, true, 0);
                if (l == null || f == null || g == null) return "不对：生成不了衬垫、护具或织物";
                if (!LiningRepair.Has(l) || !LiningRepair.Has(g)) return "不对：衬垫或护具没套上修理回调";
                bool may = f.MayTarget(l), can = f.CanTarget(l), gMay = f.MayTarget(g);
                bool hint = GameBridge.DevTooltipText(l).Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                bool gHint = GameBridge.DevTooltipText(g).Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                RpCleanup();
                bool ok = may && can && hint && !gMay && !gHint;
                return (ok ? "对" : "不对") + "：衬垫 MayTarget " + may + "、CanTarget " + can + "、提示框有修理提示 " + hint + "；护具 MayTarget " + gMay + "（要 False）、提示框有修理提示 " + gHint + "（要 False）";
            });

            _steps.Add(new Step
            {
                Slug = "rp-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (RunSession.Active) ModHelper.ReturnFromAfterhour(false);
                    return true;
                }
            });

            MCheck("rp-fix", "店里：耐久 0 的衬垫拖上一块新织物 → 100/100，织物用掉，提示框前后两样", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                GameItem l = RpMake(GearWindow.ArmorId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                if (l == null || f == null) return "不对：生成不了衬垫或织物";
                GraphUtils.EmporiumTryAdd(l);
                GraphUtils.EmporiumTryAdd(f);
                string where = "衬垫在 " + (l.parentInventory != null ? "店里" : "哪儿都不在") + "、织物在 " + (f.parentInventory != null ? "店里" : "哪儿都不在");
                string tip0 = GameBridge.DevTooltipText(l);
                if (!tip0.Contains(Loc.T("nightrun.tip.armor_repair_hint"))) return "不对：耐久 0 的衬垫提示框没有修理提示；提示框：" + tip0;
                bool may = f.MayTarget(l), can = f.CanTarget(l);
                if (!may || !can) return "不对：店里不收（MayTarget=" + may + "，CanTarget=" + can + "，" + where + "，归属 " + GeneralHelper.IsItemEffectivelyOwned(l) + "/" + GeneralHelper.IsItemEffectivelyOwned(f) + "）";
                bool inBefore = f.parentInventory != null;
                f.Target(l);
                _rpMade.Remove(f);
                string dur = RpDur(l);
                if (dur != "100/100") return "不对：修完耐久 " + dur;
                if (inBefore && f.parentInventory != null) return "不对：织物还在格子里";
                string tip1 = GameBridge.DevTooltipText(l);
                if (!tip1.Contains(Loc.T("nightrun.tip.armor_repaired")) || tip1.Contains(Loc.T("nightrun.tip.armor_repair_hint")))
                    return "不对：修满后提示框不对：" + tip1;
                return "对：" + where + "；修前提示框有修理提示，MayTarget/CanTarget 真，修后耐久 " + dur + "，织物" + (inBefore ? "离开了格子" : "（原来不在格子里，看日志'织物用掉'）") + "，提示框换成已完全修复";
            });


            MCheck("rp-half", "店里：剩一半、只磨掉 1 点的衬垫拖上一块新织物 → 都修到 100/100，织物用掉", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                foreach (int start in new[] { 50, 99 })
                {
                    GameItem l = RpMake(GearWindow.ArmorId, true, start), f = RpMake(LiningRepair.FabricId, true);
                    if (l == null || f == null) return "不对：生成不了衬垫或织物";
                    GraphUtils.EmporiumTryAdd(l);
                    GraphUtils.EmporiumTryAdd(f);
                    bool hint = GameBridge.DevTooltipText(l).Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                    bool may = f.MayTarget(l), can = f.CanTarget(l);
                    if (may && can) { f.Target(l); _rpMade.Remove(f); }
                    string dur = RpDur(l);
                    ok &= hint && may && can && dur == "100/100";
                    r.Add("耐久 " + start + "：提示框有修理提示 " + hint + "，MayTarget " + may + "、CanTarget " + can + "，修后 " + dur);
                }
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r);
            });

            MCheck("rp-guard-shop","店里：耐久 0 的养鼠人护具拖上一块新织物 → 满耐久（167）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                GameItem g = RpMake(Abilities.RatGuardId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                if (g == null || f == null) return "不对：生成不了护具或织物";
                GraphUtils.EmporiumTryAdd(g);
                GraphUtils.EmporiumTryAdd(f);
                bool hint = GameBridge.DevTooltipText(g).Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                bool may = f.MayTarget(g), can = f.CanTarget(g);
                if (may && can) { f.Target(g); _rpMade.Remove(f); }
                string dur = RpDur(g);
                bool ok = hint && may && can && dur == RunSession.Config.RatGuardDur + "/" + RunSession.Config.RatGuardDur;
                return (ok ? "对" : "不对") + "：修前提示框有修理提示 " + hint + "，MayTarget " + may + "、CanTarget " + can + "，修后 " + dur;
            });

            MCheck("rp-scarf-shop", "店里：磨过的头巾提示框写耐久度和修理提示，拖上一块新织物 → 满耐久（34），提示框改写已完全修复（看板 446）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                GameItem g = RpMake(Repute.HeadscarfId, true, 5), f = RpMake(LiningRepair.FabricId, true);
                if (g == null || f == null) return "不对：生成不了头巾或织物";
                GraphUtils.EmporiumTryAdd(g);
                GraphUtils.EmporiumTryAdd(f);
                int max = RunSession.Config.HeadscarfDur;
                string before = GameBridge.DevTooltipText(g);
                bool hint = before.Contains(Loc.T("nightrun.tip.armor_repair_hint")) && before.Contains(Loc.T("nightrun.tip.armor_dur", 5, max));
                bool may = f.MayTarget(g), can = f.CanTarget(g);
                if (may && can) { f.Target(g); _rpMade.Remove(f); }
                string dur = RpDur(g), after = GameBridge.DevTooltipText(g);
                bool done = after.Contains(Loc.T("nightrun.tip.armor_repaired")) && after.Contains(Loc.T("nightrun.tip.armor_dur", max, max));
                bool ok = hint && may && can && dur == max + "/" + max && done;
                return (ok ? "对" : "不对") + "：修前提示框写耐久 5 和修理提示 " + hint + "，MayTarget " + may + "、CanTarget " + can + "，修后 " + dur + "，提示框写已完全修复 " + done;
            });

            MCheck("rp-refuse","店里：满的衬垫、用过的织物、不是自己的织物都不收，硬调 Target 也不消耗", () =>
            {
                var r = new List<string>();

                GameItem full = RpMake(GearWindow.ArmorId, true), f1 = RpMake(LiningRepair.FabricId, true);
                GraphUtils.EmporiumTryAdd(full); GraphUtils.EmporiumTryAdd(f1);
                bool m1 = f1.MayTarget(full);
                bool in1 = f1.parentInventory != null;
                f1.Target(full);
                if (m1) r.Add("满的衬垫收了");
                if (in1 && f1.parentInventory == null) r.Add("满的衬垫硬调 Target 把织物用掉了");

                GameItem l2 = RpMake(GearWindow.ArmorId, true, 0), f2 = RpMake(LiningRepair.FabricId, true);
                DurabilityHelper.SetDurability(f2, 500, DurabilityHelper.GetMaxDurability(f2), DurabilityHelper.GetMaxDurability(f2));
                GraphUtils.EmporiumTryAdd(l2); GraphUtils.EmporiumTryAdd(f2);
                bool m2 = f2.MayTarget(l2);
                f2.Target(l2);
                if (m2) r.Add("用过的织物收了");
                if (RpDur(l2) != "0/100") r.Add("用过的织物硬调 Target 修了（" + RpDur(l2) + "）");

                GameItem l3 = RpMake(GearWindow.ArmorId, true, 0), f3 = RpMake(LiningRepair.FabricId, false);
                bool m3 = f3.MayTarget(l3);
                if (m3) r.Add("不是自己的织物收了");

                GameItem l4 = RpMake(GearWindow.ArmorId, false, 0), f4 = RpMake(LiningRepair.FabricId, true);
                bool m4 = f4.MayTarget(l4);
                if (m4) r.Add("不是自己的衬垫收了");
                string s = "满的 " + m1 + "，用过的织物（耐久 " + DurabilityHelper.GetRealDurability(f2) + "/" + DurabilityHelper.GetMaxDurability(f2) + "）" + m2 + "，别人的织物 " + m3 + "，别人的衬垫 " + m4;
                RpCleanup();
                return r.Count == 0 ? "对：四样都不收（" + s + "）" : "不对：" + string.Join("；", r) + "（" + s + "）";
            });


            MCheck("rp-ore-armor", "店里：稀有金属矿石拖到衬垫 → 200/200、挂加固标签、矿石用掉、提示框换成已加固；再拖一块不收；护具 → 334/334；头巾不收（看板 494）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                RulesConfig cfg = RunSession.Config;
                GameItem l = RpMake(GearWindow.ArmorId, true, 40), ore = RpMake(OreUse.OreId, true);
                GameItem g = RpMake(Abilities.RatGuardId, true, 10), ore2 = RpMake(OreUse.OreId, true), ore3 = RpMake(OreUse.OreId, true);
                GameItem scarf = RpMake(Repute.HeadscarfId, true, 5);
                if (l == null || ore == null || g == null || ore2 == null || ore3 == null || scarf == null) return "不对：生成不了衬垫、护具、头巾或矿石";
                foreach (GameItem x in new[] { l, ore, g, ore2, ore3, scarf }) GraphUtils.EmporiumTryAdd(x);
                foreach (GameItem x in new[] { l, g, scarf }) DragRules.Attach(x);
                bool hint = GameBridge.DevTooltipText(l).Contains(Loc.T("nightrun.tip.reinforce_hint"));
                bool may = ore.MayTarget(l), can = ore.CanTarget(l);
                if (may && can) ore.Target(l);
                _rpMade.Remove(ore);
                string dur = RpDur(l);
                bool tag = OreUse.IsReinforced(l);
                bool tip = GameBridge.DevTooltipText(l).Contains(Loc.T("nightrun.tip.reinforced")) && !GameBridge.DevTooltipText(l).Contains(Loc.T("nightrun.tip.reinforce_hint"));
                ok &= hint && may && can && dur == "200/200" && tag && tip && ore.parentInventory == null;
                r.Add("衬垫：能加固提示 " + hint + "，MayTarget " + may + "、CanTarget " + can + "，加固后 " + dur + "，标签 " + tag + "，提示框已加固 " + tip + "，矿石离开格子 " + (ore.parentInventory == null));
                bool again = ore2.MayTarget(l);
                ore2.Target(l);
                bool kept = ore2.parentInventory != null && RpDur(l) == "200/200";
                ok &= !again && kept;
                r.Add("再拖一块：收 " + again + "（要 False），矿石还在 " + kept);
                bool gMay = ore3.MayTarget(g);
                if (gMay) { ore3.Target(g); _rpMade.Remove(ore3); }
                string gDur = RpDur(g);
                ok &= gMay && gDur == cfg.RatGuardDur * 2 + "/" + cfg.RatGuardDur * 2 && OreUse.IsReinforced(g);
                r.Add("护具：MayTarget " + gMay + "，加固后 " + gDur + "，标签 " + OreUse.IsReinforced(g));
                bool sMay = ore2.MayTarget(scarf);
                ok &= !sMay;
                r.Add("头巾：MayTarget " + sMay + "（要 False）");
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r);
            });


            MCheck("rp-ore-blade", "店里：稀有金属矿石拖到厨刀 → 挂磨利标签、矿石用掉、提示框已磨利；再拖不收；铅管不收；读出门伤害 28 → 34；回店摘标签（看板 494）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                RulesConfig cfg = RunSession.Config;
                GameItem knife = RpMake("kitchen_knife", true), ore = RpMake(OreUse.OreId, true), ore2 = RpMake(OreUse.OreId, true), pipe = RpMake("pipe_weapon", true);
                if (knife == null || ore == null || ore2 == null || pipe == null) return "不对：生成不了刀、铅管或矿石";
                foreach (GameItem x in new[] { knife, ore, ore2, pipe }) GraphUtils.EmporiumTryAdd(x);
                DragRules.Attach(knife);
                DragRules.DevNoKeptCheck = true;
                bool hint = GameBridge.DevTooltipText(knife).Contains(Loc.T("nightrun.tip.hone_hint"));
                bool may = ore.MayTarget(knife), can = ore.CanTarget(knife);
                if (may && can) ore.Target(knife);
                _rpMade.Remove(ore);
                bool tag = OreUse.IsHoned(knife);
                string tipText = GameBridge.DevTooltipText(knife);
                bool tip = tipText.Contains(Loc.T("nightrun.tip.honed", cfg.HoneDamagePct)) && !tipText.Contains(Loc.T("nightrun.tip.hone_hint"));
                ok &= hint && may && can && tag && tip && ore.parentInventory == null;
                r.Add("厨刀：能磨提示 " + hint + "，MayTarget " + may + "、CanTarget " + can + "，标签 " + tag + "，提示框已磨利 " + tip + "，矿石离开格子 " + (ore.parentInventory == null));
                bool again = ore2.MayTarget(knife);
                ore2.Target(knife);
                bool kept = ore2.parentInventory != null;
                ok &= !again && kept;
                r.Add("再拖一块：收 " + again + "（要 False），矿石还在 " + kept);
                bool pMay = ore2.MayTarget(pipe);
                ore2.Target(pipe);
                bool pKept = ore2.parentInventory != null && !OreUse.IsHoned(pipe);
                ok &= !pMay && pKept;
                r.Add("铅管：MayTarget " + pMay + "（要 False），矿石还在、没挂标签 " + pKept);
                WeaponSpec w = OreUse.MeleeSpec(knife, WeaponClass.Blade, cfg);
                ok &= w.Damage == 34 && w.Honed;
                r.Add("出门读伤害 " + w.Damage + "（要 34）");
                OreUse.EndRun(true);
                bool cleared = !OreUse.IsHoned(knife);
                ok &= cleared;
                r.Add("回店后标签摘掉 " + cleared);
                DragRules.DevNoKeptCheck = false;
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r);
            });
        }
    }
}
#endif

#if !NR_RELEASE


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly string[] BaIds = { Challenge.BrokenAlarm, Challenge.BrokenFurnace, Challenge.BrokenMoistureFarm };

        private static string BaDesc(GameItem it)
        {
            GridShape s = it.shape;
            string where = "不在格子里";
            try { GameInventory inv = it.parentInventory; if (inv != null) where = "在 " + inv.identifier; } catch (Exception) { }
            return it.identifier + "：" + it.spriteAtlasPath + " / " + it.spritePath + "，" + (s != null ? s.width + "×" + s.height : "没有格子") + "，" + where;
        }

        private static bool BaBad(GameItem it)
        {
            return it.spritePath != null && it.spritePath.StartsWith("broken_");
        }

        private static List<GameItem> BaOwned()
        {
            var list = new List<GameItem>();
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                if (it != null && it.IsTag(MachineBrokenHelper.BROKEN_MACHINE_TAG)) list.Add(it);
            return list;
        }

        private static void AddBrokenArtSteps(bool reload)
        {
            _room = "brokenart";
            KeepAfterLeave = true;

            _steps.Add(new Step
            {
                Slug = "ba-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (RunSession.Active) ModHelper.ReturnFromAfterhour(false);
                    return true;
                }
            });

            MCheck("ba-loaded", "读档带回来的废弃机器用的是正常机器的图（不是问号）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                List<GameItem> got = BaOwned();
                if (got.Count == 0) return reload ? "不对：读档后店里一台废弃机器都没有（上一组没存上，或者读档没把它们读回来）" : "对：店里没有读档带来的废弃机器（第一趟），这一步跳过；第二趟读档后再核对";
                var seen = new List<string>();
                bool ok = true;
                foreach (GameItem it in got) { seen.Add(BaDesc(it)); if (BaBad(it)) ok = false; }
                return (ok ? "对" : "不对") + "：读档后店里 " + got.Count + " 台：" + string.Join("；", seen.ToArray());
            });

            MCheck("ba-call", "店里新放的废弃机器：调原版 LoadBrokenMachine（读档那一下）再走读档后换图，回到正常机器的图和原来的格子", () =>
            {
                var seen = new List<string>();
                var made = new List<GameItem>();
                var before = new Dictionary<GameItem, string>();
                bool ok = true;
                foreach (string id in BaIds)
                {
                    GameItem it = GameBridge.SpawnById(id);
                    if (it == null) { ok = false; seen.Add(id + " 生成不了"); continue; }
                    made.Add(it);
                    GeneralHelper.SetItemOwned(it, true);
                    GraphUtils.EmporiumTryAdd(it);
                    before[it] = BaDesc(it);
                    MachineBrokenHelper.LoadBrokenMachine(it);
                    seen.Add(it.identifier + " 原版读档那一下后 " + it.spritePath + "（" + it.shape.width + "×" + it.shape.height + "）");
                }
                GameBridge.FixBrokenArtOnLoad();
                foreach (GameItem it in made)
                {
                    string after = BaDesc(it);
                    if (BaBad(it) || after != before[it]) ok = false;
                    seen.Add("放进店时 " + before[it] + " → 换图后 " + after);
                    ProbeLog.Try("无人测试 brokenart：销毁", it.Destroy);
                }
                return (ok ? "对" : "不对") + "：" + string.Join("；", seen.ToArray());
            });

            MCheck("ba-save", "店里放三台废弃机器，存档（下一趟读档后核对）", () =>
            {
                var seen = new List<string>();
                bool ok = true;
                foreach (string id in BaIds)
                {
                    GameItem it = GameBridge.SpawnById(id);
                    if (it == null) { ok = false; seen.Add(id + " 生成不了"); continue; }
                    GeneralHelper.SetItemOwned(it, true);
                    GraphUtils.EmporiumTryAdd(it);
                    bool put = it.parentInventory != null;
                    if (!put || BaBad(it)) ok = false;
                    seen.Add(BaDesc(it) + (put ? "" : "（放不进店里）"));
                }
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·废弃机器] " + t), out saved);
                if (!saved) ok = false;
                return (ok ? "对" : "不对") + "：" + string.Join("；", seen.ToArray()) + "；存档：" + s;
            });
        }



        private static List<GameItem> OkOwned(string id)
        {
            var list = new List<GameItem>();
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                if (it != null && it.identifier == id) list.Add(it);
            return list;
        }






        private static void AddOreKeepSteps(bool reload)
        {
            _room = "orekeep";
            KeepAfterLeave = true;

            _steps.Add(new Step
            {
                Slug = "ok-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (RunSession.Active) ModHelper.ReturnFromAfterhour(false);
                    return true;
                }
            });

            MCheck("ok-loaded", "读档后：加固的衬垫 130/200、护具满 334、厨刀磨利标签在，对照衬垫满 100 没标签，提示框两行字还在", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                RulesConfig cfg = RunSession.Config;
                List<GameItem> linings = OkOwned(GearWindow.ArmorId), guards = OkOwned(Abilities.RatGuardId), knives = OkOwned("kitchen_knife");
                GameItem re = linings.Find(OreUse.IsReinforced), plain = linings.Find(x => !OreUse.IsReinforced(x)), gr = guards.Find(OreUse.IsReinforced), kn = knives.Find(OreUse.IsHoned);
                if (re == null && gr == null && kn == null)
                    return reload ? "不对：读档后店里没有加固的衬垫、护具和磨利的刀（上一组没存上，或者读档把标签丢了）" : "对：店里没有读档带来的加固件（第一趟），这一步跳过；第二趟读档后再核对";
                var seen = new List<string>();
                bool ok = re != null && plain != null && gr != null && kn != null;
                if (re != null)
                {
                    bool good = GameBridge.ArmorMax(re, cfg) == 200 && GameBridge.ArmorNow(re, cfg) == 130 && GameBridge.DevTooltipText(re).Contains(Loc.T("nightrun.tip.reinforced"));
                    ok &= good; seen.Add("加固衬垫 " + RpDur(re) + "，提示框已加固 " + good);
                }
                if (plain != null)
                {
                    bool good = GameBridge.ArmorMax(plain, cfg) == 100 && !OreUse.IsReinforced(plain);
                    ok &= good; seen.Add("对照衬垫 " + RpDur(plain) + "，没标签 " + good);
                }
                if (gr != null)
                {
                    bool good = GameBridge.ArmorMax(gr, cfg) == cfg.RatGuardDur * 2;
                    ok &= good; seen.Add("加固护具 " + RpDur(gr));
                }
                if (kn != null)
                {
                    bool good = GameBridge.DevTooltipText(kn).Contains(Loc.T("nightrun.tip.honed", cfg.HoneDamagePct));
                    ok &= good; seen.Add("磨利的厨刀，提示框已磨利 " + good);
                }
                return (ok ? "对" : "不对") + "：" + string.Join("；", seen.ToArray());
            });

            MCheck("ok-save", "店里加固一件衬垫（磨到 130）、一件护具，磨利一把厨刀，放一件对照衬垫，存档（下一趟读档后核对）", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GameItem l = RpMake(GearWindow.ArmorId, true), g = RpMake(Abilities.RatGuardId, true), k = RpMake("kitchen_knife", true), plain = RpMake(GearWindow.ArmorId, true);
                var ores = new[] { RpMake(OreUse.OreId, true), RpMake(OreUse.OreId, true), RpMake(OreUse.OreId, true) };
                foreach (GameItem x in new[] { l, g, k, plain, ores[0], ores[1], ores[2] }) { if (x == null) return "不对：生成不了东西"; GraphUtils.EmporiumTryAdd(x); }
                foreach (GameItem x in new[] { l, g, k }) DragRules.Attach(x);
                _rpMade.Clear();
                ores[0].Target(l); ores[1].Target(g); ores[2].Target(k);
                GameBridge.SetArmorNow(l, 130);
                bool ok = OreUse.IsReinforced(l) && OreUse.IsReinforced(g) && OreUse.IsHoned(k) && RpDur(l) == "130/200" && RpDur(g) == cfg.RatGuardDur * 2 + "/" + cfg.RatGuardDur * 2;
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·加固磨利] " + t), out saved);
                if (!saved) ok = false;
                return (ok ? "对" : "不对") + "：衬垫 " + RpDur(l) + "，护具 " + RpDur(g) + "，厨刀磨利 " + OreUse.IsHoned(k) + "；存档：" + s;
            });
        }
    }
}
#endif
