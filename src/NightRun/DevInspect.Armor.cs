#if !NR_RELEASE

using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
using NightRunShared;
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
        private const int ArOuter = 50;
        private const int ArStart = ArOuter + ArInner;
        private const int ArFull = 2 * ArInner;
        private const int ArTemp = 5 + 15 + 30;
        private const string ArPlateId = ArmorDefs.PlateStandard, ArHeavyId = ArmorDefs.PlateHeavy, ArLightId = ArmorDefs.PlateLight, ArVestId = ArmorDefs.Vest;


        private static GameItem ArSpawn(string id, out string via)
        {



            via = "地面";
            GameItem it = GameBridge.DevSpawnFound(id);
            if (it != null) return it;
            it = ModHelper.SpawnItem(id);
            if (it != null && id == GearWindow.ArmorId) LiningArt.ApplyLogged(it, "无人测试 armor：地面放不下，直接放进护甲格");
            via = "不经地面";
            return it;
        }


        private static void ArSetDurs(Battle b, params int[] durs)
        {
            ArmorPiece[] ps = b.Player.Kit != null ? b.Player.Kit.CopyPieces() : new ArmorPiece[0];
            for (int i = 0; i < ps.Length && i < durs.Length; i++) ps[i].Dur = durs[i];
            b.Player.Kit = ArmorKit.Of(ps);
        }

        private static string ArSlots()
        {
            return "护甲格 1 " + (GearWindow.ArmorIn(0) == _arItem ? "是衬垫" : "不是衬垫") + "，护甲格 2 " + (GearWindow.ArmorIn(1) == _arItem2 ? "是标准板" : "不是标准板");
        }

        private static bool ArBoth { get { return _arItem != null && _arItem2 != null && GearWindow.ArmorIn(0) == _arItem && GearWindow.ArmorIn(1) == _arItem2; } }


        private static int ArLinerSoaked(Battle b, int from = 0)
        {
            return b.Events.Skip(from).Where(e => e.Type == EventType.LinerSoak && e.UnitId == b.Player.Id).Sum(e => e.Amount);
        }

        private static string ArPieces(Battle b)
        {
            return string.Join("、", b.ArmorPiecesOf(b.Player).Select(p => p.Id + " " + p.Dur + "/" + p.Max).ToArray());
        }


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
                Slug = "armor-put", Name = "一件衬垫（耐久 " + ArOuter + "）和一块标准板，各放进一个护甲格（不截图）", Shot = false,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    string via1, via2, why;
                    _arItem = ArSpawn(GearWindow.ArmorId, out via1);
                    if (_arItem == null) return Fail("衬垫生成失败（ModHelper.SpawnItem 返回空）");
                    GameBridge.SetArmorNow(_arItem, ArOuter);
                    if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, _arItem, out why)) return Fail("衬垫放不进护甲格 1：" + why);
                    _arItem2 = ArSpawn(ArPlateId, out via2);
                    if (_arItem2 == null) return Fail("标准板生成失败（" + ArPlateId + "：ModHelper.SpawnItem 返回空，游戏里没有这件物品？）");
                    if (!GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem2, out why)) return Fail("标准板放不进护甲格 2：" + why);
                    Rules.Loadout st = RunSession.DevState;
                    ArmorPiece[] w = st != null ? st.Worn : null;
                    string got = w == null ? "没有穿着" : string.Join("；", w.Select(p => p.Id + " " + p.Dur + "/" + p.Max + "，防护 " + p.Prot + "，效率 " + p.Eff + "，板 " + p.Plate + "，能修 " + p.Fixable).ToArray());
                    bool ok = w != null && w.Length == 2 && w[0].Id == GearWindow.ArmorId && w[0].Dur == ArOuter && w[0].Fixable && !w[0].Plate
                              && w[1].Id == ArPlateId && w[1].Dur == ArInner && w[1].Plate && !w[1].Fixable && w[1].Eff == 15 * RunSession.Config.ArmorEffScale && ArBoth;
                    _index.AppendLine("（不截图）armor-put  衬垫从" + via1 + "、标准板从" + via2 + "放进两个护甲格");
                    _index.AppendLine("    自动核对：" + (ok ? "对" : "不对") + "：读进来 " + got + "（预期 2 件，衬垫 " + ArOuter + "/100、板 100/100，板效率 15 × 换算）；" + ArSlots());
                    ProbeLog.Line("[巡检] 核对：" + (ok ? "对" : "不对") + "：armor-put 读进来 " + got + "；" + ArSlots());
                    return ok || Fail("读进来的不对：" + got + "；" + ArSlots());
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-gear", Name = "路线图上，装备窗口两个护甲格各放一件（衬垫、标准板）",
                Look = "左下装备窗口：上一排'左手''右手'，下一排两个'护甲'格各一件（衬垫、板）；装备窗口右边紧挨地面窗口、不压住它；右栏状态有青色'护甲 " + ArStart + "/" + ArFull + "'",
                Pause = 1.5f,
                Stage = () =>
                {

                    string tog;
                    if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                    return GearWindow.DevShown || Fail("打开背包后装备窗口还是没显示");
                },
                Check = () =>
                {
                    int w, openW;
                    bool overlap;
                    string info = GearWindow.DevWindowInfo(out w, out openW, out overlap);
                    Rules.Loadout st = RunSession.DevState;
                    var names = new List<string>();
                    if (st != null) foreach (StatusEntry e in StatusList.Between(st, RunSession.Config)) names.Add(e.Name);
                    bool ok = ArBoth && !overlap && w == openW && names.Contains("护甲 " + ArStart + "/" + ArFull);
                    return (ok ? "对" : "不对") + "：" + ArSlots() + "；装备窗口 " + info + (overlap ? "，压住了背包窗口" : "，没压住背包窗口")
                         + "；路线图状态 '" + string.Join("　", names.ToArray()) + "'";
                }
            });
            ExpEnter("den-clear-1", "护甲");
            _steps.Add(new Step
            {
                Slug = "armor-layer", Name = "站到拿铅管的小偷旁边，结束回合让他打，挨一下：撕 8 点耐久，板先撕",
                Look = "顶栏生命条左边有青色'耐久'条和数字（挨之前 150/200，挨完是 142 再减衬垫扛掉的几点）；右栏小块'护甲 N/200'；记录里有'你的衬垫抵消了 N 点疼痛，耐久 -N。''你的护甲耐久 -8，剩余 N。'和'你的临时生命 -N，剩余 M。'，掉血那一行写'阻挡 N 点'；挨打时人身上飘'临时生命 -N'、青色'护甲 -8'，生命没掉；生命条右端接一截浅色、数字'100 +M'；左边装备窗口两个护甲格里各是那件衬垫、那块板",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (b.ArmorPiecesOf(b.Player).Length != 2 || Battle.ArmorDurOf(b.Player) != ArStart || Battle.ArmorMaxOf(b.Player) != ArFull || Battle.ArmorTempOf(b.Player) != ArTemp)
                        return Fail("进房间时护甲不对：" + ArPieces(b) + "，合计 " + Battle.ArmorDurOf(b.Player) + "/" + Battle.ArmorMaxOf(b.Player) + "（预期 2 件 " + ArStart + "/" + ArFull + "），临时生命 " + Battle.ArmorTempOf(b.Player) + "（预期 " + ArTemp + "）");
                    if (!ArBeside(b)) return false;
                    for (int t = 0; t < 8 && !b.IsOver && Battle.ArmorDurOf(b.Player) >= ArStart; t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return Battle.ArmorDurOf(b.Player) < ArStart || Fail("打了 8 回合耐久还是 " + Battle.ArmorDurOf(b.Player));
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames;

                    int tear = b.MeleeStrikeOf(ArNear(b)).Tear, hits = b.Stats.EnemyHits;
                    int liner = ArLinerSoaked(b);
                    int want = ArStart - tear * hits - liner, wantPlate = Math.Max(0, ArInner - tear * hits);
                    ArmorPiece[] ps = b.ArmorPiecesOf(b.Player);
                    int tagLining = GameBridge.ArmorNow(_arItem, RunSession.Config), tagPlate = GameBridge.ArmorNow(_arItem2, RunSession.Config);

                    int temp = Battle.ArmorTempOf(b.Player), soaked = b.Events.Where(e => e.Type == EventType.TempSoak && e.UnitId == b.Player.Id).Sum(e => e.Amount);
                    string hpText = temp > 0 ? b.Player.Hp + " +" + temp : b.Player.Hp + "/" + b.Player.MaxHp;
                    bool tempOk = soaked > 0 && temp == ArTemp - soaked && (temp == 0 || b.Player.Hp == b.Player.MaxHp) && BattleView.DevHpText == hpText && BattleView.DevLogHas("临时生命 -");

                    List<BattleEvent> took = b.Events.Where(e => e.Type == EventType.Damaged && e.UnitId == b.Player.Id).ToList();
                    int blocked = took.Sum(e => e.TargetId), lost = took.Sum(e => e.Amount);
                    int crits = b.Events.Count(e => e.Type == EventType.Critical && e.TargetId == b.Player.Id);
                    bool blockOk = blocked > 0 && blocked + lost + soaked == ArRaw(b) * hits + crits * (ArRaw(b) * b.Cfg.CritDamagePct / 100 - ArRaw(b)) && BattleView.DevLogHas("阻挡 ");
                    bool ok = tempOk && blockOk && tear == RunSession.Config.MeleeTearBlunt && hits >= 1 && ps.Length == 2 && Battle.ArmorDurOf(b.Player) == want && ps[1].Dur == wantPlate && ps[0].Dur == ArOuter - liner
                              && liner > 0 && BattleView.DevLogHas("衬垫抵消了 ")
                              && tagLining == ArOuter - liner && tagPlate == wantPlate && b.Player.Armor == 0
                              && chips.Contains("护甲 " + want + "/" + ArFull) && BattleView.DevArmorText == want + "/" + ArFull
                              && BattleView.DevLogHas("护甲耐久 -" + tear + "，剩余 " + want) && ArBoth;
                    return (ok ? "对" : "不对") + "：耐久 " + Battle.ArmorDurOf(b.Player) + "/" + Battle.ArmorMaxOf(b.Player) + "（预期 " + want + "，各件 " + ArPieces(b) + "，挨 " + hits + " 下每下撕 " + tear + "，衬垫扛 " + liner + "），生命 " + b.Player.Hp + "/" + b.Player.MaxHp
                         + "，临时生命 " + temp + "（吃掉 " + soaked + "），阻挡 " + blocked + "、掉血 " + lost + "（原数 " + ArRaw(b) + "）、记录" + (BattleView.DevLogHas("阻挡 ") ? "有" : "没有") + "'阻挡'，顶栏生命 '" + BattleView.DevHpText + "'；物品标签 衬垫 " + tagLining + "、板 " + tagPlate + "；顶栏 '" + BattleView.DevArmorText + "'；小块 '" + chips + "'；" + ArSlots();
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-chip", Name = "同一画面，当作鼠标指着'护甲'那一块（ChipHover.Show）",
                Look = "'护甲 N/200'下面出说明框，两段：'护甲：每次受击先减去防护……临时生命先于生命扣除……''耐久度：N/200。'；框不出右栏、字不出框",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    string[] names = BattleView.DevChipNames.Split('　');
                    int i = Array.FindIndex(names, n => n.StartsWith("护甲 "));
                    if (i < 0) return Fail("右栏没有'护甲'那一块（'" + BattleView.DevChipNames + "'）");
                    _arTip = BattleView.DevChipHover(i);
                    _note = "说明框：" + _arTip;
                    return _arTip != null || Fail("指不到第 " + (i + 1) + " 块");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string want1 = Loc.T("nightrun.status.armor_tip"), want2 = Loc.T("nightrun.status.armor_dur_only", Battle.ArmorDurOf(b.Player), Battle.ArmorMaxOf(b.Player));
                    UnityEngine.Vector2 at = TipBox.DevLastAt;
                    bool inside = at.x >= 0f && at.x + TipBox.W <= 320f + 0.5f;
                    bool ok = _arTip != null && _arTip.Contains(want1) && _arTip.Contains(want2) && inside;
                    return (ok ? "对" : "不对") + "：说明框 '" + _arTip + "'，左上角 (" + at.x + ", " + at.y + ")；预期有 '" + want1 + "' 和 '" + want2 + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-spill", Name = "板直接改成只剩 3 点（省时间），再挨一下：撕 8 点，板撕光、剩下 5 点接着撕衬垫",
                Look = "顶栏耐久条是 45 再减衬垫扛掉的几点；人身上先飘青色'护甲 -N'（衬垫）、'护甲 -8'再飘红色伤害；右栏小块同一个数（板撕光了不再挡，衬垫还在挡，所以不是橙色）；记录'你的衬垫抵消了 N 点疼痛，耐久 -N。''你的护甲耐久 -8，剩余 N。'",
                LogTail = 8,
                Stage = () =>
                {
                    BattleView.DevChipLeave();
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!ArBeside(b)) return false;
                    ArSetDurs(b, ArOuter, 3);
                    RunSession.SyncArmorTags();
                    ProbeLog.Line("[巡检] armor-spill：规则层各件直接改成 " + ArPieces(b) + "（省时间）");
                    _arFrom = b.Events.Count;
                    for (int t = 0; t < 8 && !b.IsOver && !b.Events.Skip(_arFrom).Any(e => e.Type == EventType.ArmorHit); t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return b.Events.Skip(_arFrom).Any(e => e.Type == EventType.ArmorHit) || Fail("打了 8 回合没挨到一下");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string chips = BattleView.DevChipNames;
                    int tear = b.MeleeStrikeOf(ArNear(b)).Tear;
                    List<BattleEvent> ev = b.Events.Skip(_arFrom).ToList();
                    int ix = ev.FindIndex(e => e.Type == EventType.ArmorHit && e.UnitId == b.Player.Id);
                    BattleEvent hit = ix >= 0 ? ev[ix] : default(BattleEvent);
                    int left = ArOuter - (tear - 3) - ArLinerSoaked(b, _arFrom);

                    bool order = ix >= 0 && ix + 2 < ev.Count && ev[ix + 1].Type == EventType.ArmorWorn && ev[ix + 1].Amount == 1 && ev[ix + 2].Type == EventType.Damaged;
                    ArmorPiece[] ps = b.ArmorPiecesOf(b.Player);
                    bool ok = ix >= 0 && hit.Amount == tear && hit.TargetId == left && order && ps.Length == 2 && ps[1].Dur == 0 && ps[0].Dur == left && left < ArOuter - (tear - 3)
                              && chips.Contains("护甲 " + left + "/" + ArFull) && BattleView.DevArmorText == left + "/" + ArFull
                              && GameBridge.ArmorNow(_arItem2, RunSession.Config) == 0 && BattleView.DevLogHas("护甲耐久 -" + tear + "，剩余 " + left);
                    return (ok ? "对" : "不对") + "：各件 " + ArPieces(b) + "；ArmorHit " + (ix < 0 ? "无" : hit.Amount + " 点、剩 " + hit.TargetId) + "，随后 " + (order ? "ArmorWorn(1)、Damaged" : "不对（" + string.Join("、", ev.Skip(ix < 0 ? 0 : ix + 1).Take(3).Select(e => e.Type.ToString()).ToArray()) + "）")
                         + "；板标签 " + GameBridge.ArmorNow(_arItem2, RunSession.Config) + "；顶栏 '" + BattleView.DevArmorText + "'；小块 '" + chips + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-empty", Name = "两件都撕光，再挨一下：全额落到生命上",
                Look = "顶栏耐久条 0/200；生命掉小偷的全额伤害；记录里只有'受到 N 点伤害'，没有新的护甲耐久那一行；右栏小块橙色'护甲耗尽'",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!ArBeside(b)) return false;
                    ArSetDurs(b, 0, 0);
                    foreach (ArmorPiece p in b.Player.Kit.Pieces) { p.Temp = 0; p.MidTemp = 0; }
                    RunSession.SyncArmorTags();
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
                    var dmgs = new List<int>();
                    int crits = 0;
                    bool full = true, crit = false;
                    foreach (BattleEvent e in ev)
                    {
                        if (e.Type == EventType.Critical && e.TargetId == b.Player.Id) { crit = true; crits++; }
                        if (e.Type != EventType.Damaged || e.UnitId != b.Player.Id) continue;
                        dmgs.Add(e.Amount);
                        if (e.Amount != (crit ? raw * b.Cfg.CritDamagePct / 100 : raw)) full = false;
                        crit = false;
                    }
                    bool ok = Battle.ArmorDurOf(b.Player) == 0 && dmgs.Count >= 1 && full && !ev.Any(e => e.Type == EventType.ArmorHit) && chips.Contains("护甲耗尽");
                    return (ok ? "对" : "不对") + "：挨 " + dmgs.Count + " 下，每下掉 " + string.Join(",", dmgs.Select(d => d.ToString()).ToArray()) + "（预期全额 " + raw + (crits > 0 ? "，暴击 " + crits + " 下 ×" + b.Cfg.CritDamagePct + "%" : "") + "），新的撕耐久事件 " + ev.Count(e => e.Type == EventType.ArmorHit) + " 件；小块 '" + chips + "'";
                }
            });
            _steps.Add(ArLeave("armor-route", "走回入口离开，回路线图（出房间时把各件耐久写回各自的原版标签）",
                "路线图右栏状态里有橙色'护甲耗尽'；装备窗口两个护甲格里还是那件衬垫、那块板",
                () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    int now = GameBridge.ArmorNow(_arItem, RunSession.Config), now2 = GameBridge.ArmorNow(_arItem2, RunSession.Config);
                    var names = new List<string>();
                    if (st != null) foreach (StatusEntry e in StatusList.Between(st, RunSession.Config)) names.Add(e.Name);
                    bool ok = now == 0 && now2 == 0 && _arItem != null && _arItem.unitCount == 1 && _arItem2 != null && _arItem2.unitCount == 1
                              && st != null && st.Worn != null && st.Worn.Length == 2 && RunSession.SumDur(st.Worn) == 0 && names.Contains("护甲耗尽") && ArBoth;
                    return (ok ? "对" : "不对") + "：衬垫、板标签 " + now + "、" + now2 + "（预期 0、0）；带着 "
                         + (st == null || st.Worn == null ? "？" : st.Worn.Length + " 件、耐久 " + RunSession.SumDur(st.Worn)) + "；路线图状态 '" + string.Join("　", names.ToArray()) + "'；" + ArSlots();
                }));
            MCheck("armor-util-refuse", "辅助格不收衬垫（GearWindow.DevMayAdd 问辅助格 1）", () =>
            {
                string via;
                GameItem l = ArSpawn(GearWindow.ArmorId, out via);
                if (l == null) return "不对：衬垫生成失败";
                bool may = GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot, l);
                ProbeLog.Try("无人测试 armor：销毁多生成的衬垫", l.Destroy);
                return (may ? "不对" : "对") + "：辅助格 1 收衬垫 " + may + "（要 False）";
            });
            MCheck("armor-plate-limit", "两格合起来最多一块板：护甲格 2 已有标准板，再放一块轻型板被拒；背心放进护甲格 1、另一格有板，往背心板槽里插板也被拒", () =>
            {
                string via;
                GameItem second = ArSpawn(ArLightId, out via);
                if (second == null) return "不对：轻型板生成失败（" + ArLightId + "）";
                bool mayPlate = GearWindow.DevMayAdd(GearWindow.FirstArmorSlot, second);
                GameItem vest = ArSpawn(ArVestId, out via);
                if (vest == null) { ProbeLog.Try("销毁", second.Destroy); return "不对：背心生成失败（" + ArVestId + "）"; }

                string why;
                GameBridge.DevToGround(_arItem);
                bool vestIn = GearWindow.DevPut(GearWindow.FirstArmorSlot, vest, out why);
                DragRules.Attach(vest);
                List<GameInventory> plateInvs = GearWindow.PlateInventories(vest);
                string kids = string.Join("、", vest.children.Select(c => c == null ? "空" : c.GetType().Name).ToArray());
                bool vestMayHold = plateInvs.Count == 0 || plateInvs.All(pi => pi.mayInventoryAddItemFunc == null || pi.mayInventoryAddItemFunc(second, pi));
                SlotMarker marker = vest.TryFindOneValidInventorySlot(second);
                bool second2 = GearWindow.VestPlateWouldBeSecond(vest, second);

                GameBridge.DevToGround(vest);
                bool back = GearWindow.DevPut(GearWindow.FirstArmorSlot, _arItem, out why);
                ProbeLog.Try("销毁", second.Destroy);
                ProbeLog.Try("销毁", vest.Destroy);
                bool ok = !mayPlate && vestIn && !vestMayHold && marker == null && second2 && back && ArBoth;
                return (ok ? "对" : "不对") + "：格 2 有板时轻型板进护甲格 " + mayPlate + "（要 False）；背心进护甲格 1 " + vestIn + "；拦截回调说能插第二块板 " + vestMayHold + "（要 False）；原版找板槽 " + (marker == null ? "找不到格子（拦住了）" : "找到了格子 " + (marker.inventory == null ? "空" : marker.inventory.GetType().Name + (plateInvs.Contains(marker.inventory) ? "（是我包的那个）" : "（不是我包的）"))) + "；背心子节点 " + kids + "，找到的板槽 " + plateInvs.Count + " 个"
                       + "；VestPlateWouldBeSecond " + second2 + "；衬垫放回 " + back;
            });
            MCheck("armor-heavy-put", "标准板换成重型板（闪避修正 −8）放进护甲格 2，重读", () =>
            {
                string via, why;
                _arItem3 = ArSpawn(ArHeavyId, out via);
                if (_arItem3 == null) return "不对：重型板生成失败（" + ArHeavyId + "）";
                GameBridge.DevToGround(_arItem2);
                bool put = GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem3, out why);
                Rules.Loadout st = RunSession.DevState;
                ArmorPiece[] w = st != null ? st.Worn : null;

                bool ok = put && w != null && w.Length == 2 && w[1].Id == ArHeavyId && w[1].Max == 150 && w[1].Dodge == -8 && w[1].Plate && w[1].Prot == 3 * RunSession.Config.ArmorProtScale;
                return (ok ? "对" : "不对") + "：" + (put ? "放进了" : "放不进：" + why) + "；读进来 " + (w == null ? "没有穿着" : string.Join("；", w.Select(p => p.Id + " " + p.Dur + "/" + p.Max + "，闪避修正 " + p.Dodge + "，命中修正 " + p.Acc + "，防护 " + p.Prot).ToArray()));
            });
            ExpEnter("den-clear-1", "重型板");
            _steps.Add(new Step
            {
                Slug = "armor-heavy-room", Name = "进房间：衬垫加重型板闪避修正合计 −8 是重甲：走 2 格、冲锋 4 格、不能冲刺",
                Look = "右栏状态有'护甲'小块；底栏'冲刺'一行压暗，悬停写原因",
                Stage = () =>
                {
                    Battle b = Cur();
                    return b != null || Fail("房间没了");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    string why;
                    bool sprint = b.CanApply(BattleAction.Sprint(), out why);
                    ArmorPiece[] ps = b.ArmorPiecesOf(b.Player);
                    bool ok = b.Player.ArmorWeight == ArmorWeight.Heavy && b.WeightNow(b.Player) == ArmorWeight.Heavy && b.MoveCellsOf(b.Player) == b.Cfg.MoveCellsHeavy && b.MoveCellsOf(b.Player) == 2
                              && b.ChargeCellsOf(b.Player) == b.Cfg.ChargeCellsHeavy && !sprint && ps.Length == 2 && ps[1].Id == ArHeavyId
                              && b.ArmorFloorNow(b.Player) == 8 && b.MyArmorCap() == b.Cfg.YourHitMax - 6;

                    UnityEngine.Rect? al = BattleView.DevAlertRect;
                    float taskW = BattleView.DevObjectiveTextW;
                    ok = ok && taskW <= BattleView.DevObjectiveW + 0.5f && (!al.HasValue || BattleView.DevObjectiveW <= al.Value.xMin);
                    return (ok ? "对" : "不对") + "：任务字宽 " + taskW + "、框宽 " + BattleView.DevObjectiveW + "、警觉条那组从 " + (al.HasValue ? al.Value.xMin.ToString() : "无") + " 起；" + b.Player.ArmorWeight + "，走 " + b.MoveCellsOf(b.Player) + " 格、冲锋 " + b.ChargeCellsOf(b.Player) + " 格，冲刺" + (sprint ? "能用（要不能）" : "不能用：" + why)
                         + "；别人打我命中至少 " + b.ArmorFloorNow(b.Player) + "（要 8），我的命中最多 " + b.MyArmorCap() + "；各件 " + ArPieces(b);
                }
            });
#if !NR_RELEASE
            _steps.Add(new Step
            {
                Slug = "armor-enemy-bar", Name = "给一个敌人穿标准板：他头顶血条上面多一条护甲条（看板 723、758），没穿的那个没有",
                Look = "穿板的敌人血条上面一条青色护甲条，左边盾、右边百分数；你自己头顶也有；没穿的敌人没有",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return Fail("房间没了");
                    Unit e = null;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && e == null) e = u;
                    if (e == null) return Fail("房间里没有敌人");
                    b.DevPutOnPlate(e);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    int armored = 0, bare = 0;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) { if (Battle.ArmorMaxOf(u) > 0) armored++; else bare++; }
                    string rows = HcArmorBad(b) ?? HeadRowsBad(b);
                    bool ok = armored >= 1 && Battle.ArmorMaxOf(b.Player) > 0 && rows == null;
                    return (ok ? "对" : "不对") + "：穿板的敌人 " + armored + " 个、没穿的 " + bare + " 个；你的护甲上限 " + Battle.ArmorMaxOf(b.Player) + (rows != null ? "；" + rows : "");
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-enemy-loot", Name = "放倒全部，穿板的敌人身上的板掉进缴获窗口（看板 984），耐久照他身上剩的",
                Look = "缴获窗口里有一块长夜自己的板",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return Fail("房间没了");
                    BattleView.DevReset();
                    foreach (Unit u in b.Units) if (!u.IsAlly) u.LootPct = 400;
                    DevCmds.DownAll(false);
                    if (CaptureWindow.IsOpen) RunSession.DevCloseCapture();
                    if (!RunSession.DevOpenCapture(b)) return Fail("缴获窗口没开出来");
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    var want = b.PlateDrops();
                    var plates = CaptureWindow.DevItems().Where(it => it != null && GearWindow.IsPlate(it)).ToList();
                    bool ok = want.Count >= 1 && plates.Count == want.Count;
                    if (ok) ok = GameBridge.ArmorNow(plates[0], RunSession.Config) == want[0].Dur && plates[0].identifier == want[0].PlateId;
                    return (ok ? "对：" : "不对：") + "规则层说该掉 " + want.Count + " 块板，缴获窗口里有 " + plates.Count + " 块"
                        + (plates.Count > 0 ? "；第一块 " + plates[0].identifier + " 耐久 " + GameBridge.ArmorNow(plates[0], RunSession.Config) + (want.Count > 0 ? "（要 " + want[0].Dur + "）" : "") : "");
                }
            });
            _steps.Add(new Step { Slug = "armor-enemy-loot-close", Name = "关上缴获窗口（不截图）", Shot = false, Stage = () => { RunSession.DevCloseCapture(); return true; } });
#endif
            _steps.Add(ArLeave("armor-heavy-route", "走回入口离开，回路线图（重型板的耐久没被改掉）",
                "路线图右栏状态有青色'护甲'小块",
                () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    int plate = GameBridge.ArmorNow(_arItem3, RunSession.Config);
                    bool ok = plate == 150 && st != null && st.Worn != null && st.Worn.Length == 2 && GearWindow.ArmorIn(1) == _arItem3;
                    return (ok ? "对" : "不对") + "：重型板标签 " + plate + "（要 150）；带着 " + (st == null || st.Worn == null ? "？" : st.Worn.Length + " 件、耐久 " + RunSession.SumDur(st.Worn));
                }));
            AddArmor156Steps();
            _steps.Add(new Step
            {
                Slug = "armor-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；装备格里的东西送回店里；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (!RunSession.Active) return Fail("不在夜行地点");
                    RunSession.DevHomeDirect();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "armor-shop-tip", Name = "回到店里：衬垫、重型板的提示框（'[夜行]'那一段写在左上进度框里）",
                Look = "进度框里'[夜行] 置于护甲格：防护 0，效率 6%'、蓝字'耐久度：0/100'和灰字'防护和效率随剩余耐久……''战斗中可用韧棉织物修理'；重型板那一份是'防护 45，效率 30%''闪避修正 -8''穿上命中最多 94''打穿它的人命中至少 8'",
                Stage = () =>
                {
                    bool away = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                    if (away || RunSession.Active) return Fail("还没回到店里");
                    if (_arItem == null) return Fail("没有那件衬垫");
                    _note = FTip(_arItem);
                    return true;
                },
                Check = () =>
                {
                    string t = GameBridge.DevTooltipText(_arItem);
                    RulesConfig c = RunSession.Config;
                    int now = GameBridge.ArmorNow(_arItem, c), now2 = _arItem3 != null ? GameBridge.ArmorNow(_arItem3, c) : -1;
                    bool inShop = _arItem.parentInventory != null, inShop2 = _arItem3 != null && _arItem3.parentInventory != null;

                    string f = GameBridge.DevTooltipText(_arItem, true);
                    bool folded = f.Contains("[夜行] 置于护甲格") && !f.Contains("耐久度：0/100") && f.Contains(Loc.T("nightrun.tip.armor_repair_hint"))
                                  && f.Contains(Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail))) && !f.Contains(Loc.T("nightrun.tip.armor_scale"))
                                  && !t.Contains(Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail)));
                    if (!folded) ProbeLog.Line("[巡检] 衬垫缩起来的提示框不对：" + Flat(f));
                    bool lining = folded && now == 0 && t.Contains("耐久度：0/100") && t.Contains(Loc.T("nightrun.tip.armor_head", 0, (4 * c.ArmorEffScale / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)))
                                  && t.Contains(Loc.T("nightrun.tip.armor_scale")) && t.Contains(Loc.T("nightrun.tip.armor_fixed")) && !t.Contains("辅助格") && inShop
                                  && t.Contains(Loc.T("nightrun.tip.armor_how")) && t.Contains(Loc.T("nightrun.tip.armor_temp_note"))
                                  && t.Contains(Loc.T("nightrun.tip.armor_liner_pain")) && !f.Contains(Loc.T("nightrun.tip.armor_liner_pain"));

                    string h = _arItem3 != null ? GameBridge.DevTooltipText(_arItem3) : "";
                    bool heavy = _arItem3 != null && inShop2 && h.Contains(Loc.T("nightrun.tip.armor_head", 3 * c.ArmorProtScale, (20 * c.ArmorEffScale / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)))
                                 && h.Contains(Loc.T("nightrun.tip.armor_dodge", -8)) && h.Contains(Loc.T("nightrun.tip.armor_cap", c.YourHitMax - 6)) && h.Contains(Loc.T("nightrun.tip.armor_floor", 8))
                                 && h.Contains(Loc.T("nightrun.tip.armor_plate_one")) && !h.Contains(Loc.T("nightrun.tip.armor_fixed")) && !h.Contains(Loc.T("nightrun.tip.armor_liner_pain"));

                    var vanilla = new RichTextBuilder();
                    ArmorHelper.CreateArmorItemTooltip(vanilla, _arItem);
                    if (_arItem3 != null) ArmorHelper.CreateArmorItemTooltip(vanilla, _arItem3);
                    string hf = _arItem3 != null ? GameBridge.DevTooltipText(_arItem3, true) : "";
                    bool noVanilla = vanilla.IsEmpty() && hf.Contains("[夜行] 置于护甲格") && !hf.Contains(Loc.T("nightrun.tip.armor_dodge", -8));

                    var el3 = _arItem3 as GameItemElement;
                    var whole = el3 != null ? el3.GetTooltip() : null;
                    string full = whole != null ? whole.nakedText : "";
                    noVanilla = noVanilla && full.Contains(Loc.T("nightrun.tip.armor_dodge", -8)) && !full.Contains("Efficiency:") && !full.Contains("Dodge:") && !full.Contains("Armor:");
                    if (!noVanilla) ProbeLog.Line("[巡检] 重型板整个提示框：" + Flat(full));
                    if (!noVanilla) ProbeLog.Line("[巡检] 原版护甲几行：" + (vanilla.IsEmpty() ? "没写" : Flat(vanilla.Build().nakedText)) + "；重型板缩起来：" + Flat(hf));
                    bool ok = lining && heavy && noVanilla;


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
                    ok = ok && modName == shortName && ModSourceHelper.GetItemModName(_arItem) == shortName
                         && (!EmporiumOption.ShowModSourceInTooltip || footText.Contains(shortName)) && !footText.Contains("Probably Stolen");
                    return (ok ? "对" : "不对") + "：衬垫那份 " + lining + "、重型板那份 " + heavy + "、原版几行没写 " + noVanilla + "；耐久 " + now + "、" + now2 + "；衬垫" + (inShop ? "在某个库存里" : "不在任何库存里") + "，重型板" + (inShop2 ? "在某个库存里" : "不在任何库存里") + "；长夜弹药的模组名 '" + modName + "'，提示框那一行：'" + Flat(footText) + "'；衬垫提示框：" + Flat(t) + "；重型板提示框：" + Flat(h);
                }
            });
#if !NR_RELEASE
            MCheck("armor-ingot-shop","店里：磨过的标准板、背心拖上金属锭 → 修满、满耐久掉 1 点、锭用掉；提示框蓝字换青字；满的不收", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                foreach (string id in new[] { ArPlateId, ArVestId })
                {
                    GameItem p = RpMake(id, true, 40), ing = RpMake(IngotRepair.IngotId, true);
                    if (p == null || ing == null) return "不对：生成不了 " + (p == null ? id : IngotRepair.IngotId);
                    GraphUtils.EmporiumTryAdd(p);
                    GraphUtils.EmporiumTryAdd(ing);
                    int max0 = GameBridge.ArmorMax(p, RunSession.Config);
                    bool hint = GameBridge.DevTooltipText(p).Contains(Loc.T("nightrun.tip.armor_ingot_hint"));

                    DragLayer.Watch(Time.frameCount, true, ing, false, _ => p);
                    bool may = ing.MayTarget(p) && ing.CanTarget(p), can = IngotRepair.CanRepair(ing, p);
                    DragLayer.Reset();
                    string dropped = DevDrop(ing, p);
                    _rpMade.Remove(ing);
                    string dur = RpDur(p);
                    bool done = GameBridge.DevTooltipText(p).Contains(Loc.T("nightrun.tip.armor_repaired"));

                    GameItem ing2 = RpMake(IngotRepair.IngotId, true);
                    if (ing2 != null) DragLayer.Watch(Time.frameCount, true, ing2, false, _ => p);
                    bool may2 = ing2 != null && ing2.MayTarget(p);
                    DragLayer.Reset();
                    string want = (max0 - 1) + "/" + (max0 - 1);
                    ok &= hint && may && can && dur == want && done && !may2;
                    r.Add(id + "：提示框有修理提示 " + hint + "，拖起来原版判能放（绿） " + may + "，规则收 " + can + "，松手 '" + dropped + "'，修后 " + dur + "（要 " + want + "），提示框已完全修复 " + done + "，满了再拖 MayTarget " + may2 + "（要 False）");
                }
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r.ToArray());
            });
            MCheck("armor-own-items", "店里：长夜自己的五块板和背心（看板 727）有名字、带护甲标签，板挂 armor_plate、背心挂 armor_plate_carrier 且有一格只收板的槽；耐久 40% 换受损图、20% 换严重受损图、修满换回", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                GameItem probePlate = RpMake(ArPlateId, true);
                foreach (ArmorItemDef d in ArmorDefs.Own)
                {
                    GameItem it = RpMake(d.Id, true);
                    if (it == null) { ok = false; r.Add(d.Id + " 生成不了"); continue; }
                    bool named = !string.IsNullOrEmpty(it.name) && it.name != d.Id && !it.name.StartsWith("nightrun.");
                    bool tags = it.IsTag(ArmorHelper.ARMOR_TAG) && ArmorHelper.IsPlate(it) == d.Plate && ArmorHelper.IsPlateCarrier(it) == d.Carrier
                                && GameBridge.ArmorMax(it, RunSession.Config) == d.Dur && GearWindow.IsArmorItem(it);
                    string slot = "";
                    bool slotOk = true;
                    if (d.Carrier)
                    {
                        List<GameInventory> invs = GearWindow.PlateInventories(it);
                        bool takes = invs.Count == 1 && probePlate != null && invs[0].mayInventoryAddItemFunc != null && invs[0].mayInventoryAddItemFunc(probePlate, invs[0]);
                        bool refuses = invs.Count == 1 && invs[0].mayInventoryAddItemFunc != null && !invs[0].mayInventoryAddItemFunc(it, invs[0]);
                        slotOk = takes && refuses;
                        slot = "，板槽 " + invs.Count + " 个、收标准板 " + takes + "、不收背心自己 " + refuses;
                    }
                    string s0 = it.spritePath;
                    GameBridge.SetArmorNow(it, d.Dur * 40 / 100); string s1 = it.spritePath;
                    GameBridge.SetArmorNow(it, d.Dur * 20 / 100); string s2 = it.spritePath;
                    GameBridge.SetArmorNow(it, d.Dur); string s3 = it.spritePath;
                    bool art = s0 == d.Sprite && s1 == d.Sprite + "_d" && s2 == d.Sprite + "_dd" && s3 == d.Sprite;

                    int full = ArmorDefs.FullValue(d.Id);
                    GameBridge.SetArmorNow(it, d.Dur / 2); long half = it.unitValue;
                    GameBridge.SetArmorNow(it, 0); long zero = it.unitValue;
                    GameBridge.SetArmorNow(it, d.Dur); long back = it.unitValue;
                    bool price = full > 0 && back == full && zero == (full + 5) / 10
                        && half == ArmorDefs.WornValue(full, d.Dur / 2, d.Dur) && half > zero && half < full;
                    ok &= named && tags && slotOk && art && price;
                    r.Add(d.Id + " 价：满 " + full + "、半 " + half + "、光 " + zero + "、修满 " + back + "，" + price);
                    r.Add(d.Id + " '" + it.name + "'：名字 " + named + "，标签 " + tags + slot + "，图 " + s0 + " → " + s1 + " → " + s2 + " → " + s3);
                }
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r.ToArray());
            });
#endif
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
            b.Player.States.Drop<BleedState>();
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
        private static void AddArmor156Steps()
        {
            MCheck("a156-setup", "路线图上衬垫和重型板改回满耐久，重读", () =>
            {
                GameBridge.SetArmorNow(_arItem, ArInner);
                GameBridge.SetArmorNow(_arItem3, 150);
                RunSession.RereadArmorBetweenRooms("无人测试 156");

                EmporiumEntry shop = EmporiumEntry.Instance;
                if (shop != null && shop.afterhourInventory != null && shop.afterhourInventory.childItems != null)
                    foreach (GameItem g in shop.afterhourInventory.childItems.ToArray())
                        if (g != null && g != _arItem && g != _arItem3) ProbeLog.Try("无人测试 156：腾地面", g.Destroy);
                Rules.Loadout st = RunSession.DevState;
                bool ok = st != null && st.Worn != null && st.Worn.Length == 2 && RunSession.SumDur(st.Worn) == ArInner + 150;
                return (ok ? "对" : "不对") + "：护甲格 " + (st == null || st.Worn == null ? "？" : st.Worn.Length + " 件、耐久 " + RunSession.SumDur(st.Worn));
            });
            ExpEnter("den-clear-1", "房间里脱护甲");
            MCheck("a156-worn-off", "房间里把护甲格的两件依次拿到地上：重甲 → 轻便（能冲刺、走 4 格）→ 没有，拿出来那件的耐久写在它自己身上", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                if (b.Player.ArmorWeight != ArmorWeight.Heavy) return "不对：拿出来之前就不是重甲";

                ArSetDurs(b, 60, 110);
                ArmorPiece[] before = b.ArmorPiecesOf(b.Player);
                GameBridge.DevToGround(_arItem3);
                int tagPlate = GameBridge.ArmorNow(_arItem3, b.Cfg);
                string why;
                bool sprint = b.CanApply(BattleAction.Sprint(), out why);
                ArmorPiece[] one = b.ArmorPiecesOf(b.Player);
                bool step1 = tagPlate == before[1].Dur && one.Length == 1 && one[0].Id == GearWindow.ArmorId && b.Player.ArmorWeight == ArmorWeight.None
                             && b.MoveCellsOf(b.Player) == b.Cfg.MoveCellsNoArmor && sprint && Battle.ArmorDurOf(b.Player) == before[0].Dur;
                string mid = "拿走板后 " + one.Length + " 件，" + b.Player.ArmorWeight + "，走 " + b.MoveCellsOf(b.Player) + " 格，冲刺" + (sprint ? "能用" : "不能用 " + why) + "，耐久 " + Battle.ArmorDurOf(b.Player);
                GameBridge.DevToGround(_arItem);
                int tagLining = GameBridge.ArmorNow(_arItem, b.Cfg);
                bool step2 = tagLining == before[0].Dur && b.Player.Kit == null && Battle.ArmorDurOf(b.Player) == 0 && Battle.ArmorMaxOf(b.Player) == 0;
                return (step1 && step2 ? "对" : "不对") + "：进房时各件 " + string.Join("、", before.Select(p => p.Id + " " + p.Dur).ToArray()) + "；" + mid + "，板标签 " + tagPlate
                       + "；拿完 " + (b.Player.Kit == null ? "没有护甲" : "还有 " + b.Player.Kit.Pieces.Length + " 件") + "，衬垫标签 " + tagLining;
            });
            _steps.Add(ArLeave("a156-route", "走回入口离开：身上没有护甲，拿下来的两件耐久没被改掉", "路线图右栏状态没有护甲", () =>
            {
                Rules.Loadout st = RunSession.DevState;
                int now1 = GameBridge.ArmorNow(_arItem, RunSession.Config), now2 = GameBridge.ArmorNow(_arItem3, RunSession.Config);
                bool ok = st != null && st.Worn == null && now1 == 60 && now2 == 110;
                return (ok ? "对" : "不对") + "：护甲格 " + (st == null || st.Worn == null ? "空" : st.Worn.Length + " 件") + "；两件耐久 " + now1 + "、" + now2 + "（要 60、110）";
            }));
            MCheck("a156-restore", "两件放回原来的格子，耐久改回 0", () =>
            {
                string why = "";
                GameBridge.SetArmorNow(_arItem, 0);
                GameBridge.SetArmorNow(_arItem3, 0);
                bool ok = GearWindow.DevPut(GearWindow.FirstArmorSlot, _arItem, out why) && GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem3, out why);
                return (ok ? "对" : "不对") + "：" + (ok ? "放回了" : why);
            });
            AddVest794Steps();
            AddMedium911Steps();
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
                + "、织物剩 " + LiningRepair.FabricPct(fabric) + "%，耐久 " + before + " → " + after;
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

            MCheck("lf-usedlog", "路线图上：耐久打光的织物拖不上、写原因；剩四成的织物把耐久 0 的衬垫修到 40，再来一块剩四成的修到 80", () =>
            {
                GameItem l = s1;
                GameItem f = PzFabric();
                if (l == null || f == null) return "不对：没有衬垫或织物";
                int fmax = DurabilityHelper.GetMaxDurability(f);
                GameBridge.SetArmorNow(l, 0);
                DurabilityHelper.SetDurability(f, 0, fmax, fmax);
                bool may = f.MayTarget(l);
                string why = LiningRepair.WhyNot(f, l);
                DurabilityHelper.SetDurability(f, fmax * 2 / 5, fmax, fmax);
                string d1 = LfDrop(f, l);
                int a1 = GameBridge.ArmorNow(l, RunSession.Config);
                GameItem f2 = PzFabric();
                if (f2 == null) return "不对：地面放不下第二块织物";
                DurabilityHelper.SetDurability(f2, fmax * 2 / 5, fmax, fmax);
                string d2 = LfDrop(f2, l);
                int a2 = GameBridge.ArmorNow(l, RunSession.Config);
                GameBridge.SetArmorNow(l, 0);
                bool ok = !may && why.Contains("打光") && a1 == 40 && a2 == 80;
                return (ok ? "对" : "不对") + "：打光的 MayTarget " + may + "（要 False），原因：" + why + "；剩四成第一块：" + d1 + "；第二块：" + d2;
            });

            _steps.Add(new Step
            {
                Slug = "lf-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；护甲格 1 那件耐久 0 的衬垫照原样送回店里；不截图）", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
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
                    if (RunSession.Active) RunSession.DevHomeDirect();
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

            MCheck("rp-vest-shop", "店里：磨过的急救背心拖上一块新织物 → 满耐久（60）（看板 972）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                GameItem g = RpMake(Abilities.FirstAidVestId, true, 5), f = RpMake(LiningRepair.FabricId, true);
                if (g == null || f == null) return "不对：生成不了急救背心或织物";
                GraphUtils.EmporiumTryAdd(g);
                GraphUtils.EmporiumTryAdd(f);
                string before = RpDur(g);
                string tip = GameBridge.DevTooltipText(g);
                bool hint = tip.Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                bool may = f.MayTarget(g), can = f.CanTarget(g);
                if (may && can) { f.Target(g); _rpMade.Remove(f); }
                string dur = RpDur(g);
                bool ok = hint && may && can && before == "5/60" && dur == "60/60";
                return (ok ? "对" : "不对") + "：修前 " + before + "，MayTarget " + may + "、CanTarget " + can + "，修后 " + dur;
            });

            MCheck("rp-refuse","店里：满的衬垫、耐久打光的织物、不是自己的织物都不收，硬调 Target 也不消耗", () =>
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
                DurabilityHelper.SetDurability(f2, 0, DurabilityHelper.GetMaxDurability(f2), DurabilityHelper.GetMaxDurability(f2));
                GraphUtils.EmporiumTryAdd(l2); GraphUtils.EmporiumTryAdd(f2);
                bool m2 = f2.MayTarget(l2);
                f2.Target(l2);
                if (m2) r.Add("打光的织物收了");
                if (RpDur(l2) != "0/100") r.Add("打光的织物硬调 Target 修了（" + RpDur(l2) + "）");

                GameItem l3 = RpMake(GearWindow.ArmorId, true, 0), f3 = RpMake(LiningRepair.FabricId, false);
                bool m3 = f3.MayTarget(l3);
                if (m3) r.Add("不是自己的织物收了");

                GameItem l4 = RpMake(GearWindow.ArmorId, false, 0), f4 = RpMake(LiningRepair.FabricId, true);
                bool m4 = f4.MayTarget(l4);
                if (m4) r.Add("不是自己的衬垫收了");
                string s = "满的 " + m1 + "，打光的织物（耐久 " + DurabilityHelper.GetRealDurability(f2) + "/" + DurabilityHelper.GetMaxDurability(f2) + "）" + m2 + "，别人的织物 " + m3 + "，别人的衬垫 " + m4;
                RpCleanup();
                return r.Count == 0 ? "对：四样都不收（" + s + "）" : "不对：" + string.Join("；", r) + "（" + s + "）";
            });


            MCheck("rp-ore-armor", "店里：稀有金属矿石拖到衬垫、护具都不收；提示框不写加固，写临时生命，护具写防护 5；以前加固过的照旧写'已加固'", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                RulesConfig cfg = RunSession.Config;
                GameItem l = RpMake(GearWindow.ArmorId, true, 40), ore = RpMake(OreUse.OreId, true);
                GameItem g = RpMake(Abilities.RatGuardId, true), old = RpMake(GearWindow.ArmorId, true);
                if (l == null || ore == null || g == null || old == null) return "不对：生成不了衬垫、护具或矿石";
                foreach (GameItem x in new[] { l, ore, g, old }) GraphUtils.EmporiumTryAdd(x);
                foreach (GameItem x in new[] { l, g }) DragRules.Attach(x);
                bool mayL = ore.MayTarget(l), mayG = ore.MayTarget(g);
                ore.Target(l);
                bool kept = ore.parentInventory != null && RpDur(l) == "40/100" && !OreUse.IsReinforced(l);
                ok &= !mayL && !mayG && kept;
                r.Add("矿石 MayTarget 衬垫 " + mayL + "、护具 " + mayG + "（都要 False），硬拖后衬垫 " + RpDur(l) + "，矿石还在 " + (ore.parentInventory != null));
                string tl = GameBridge.DevTooltipText(l), tg = GameBridge.DevTooltipText(g), to = GameBridge.DevTooltipText(ore);
                bool noHint = !tl.Contains("加固") && !tg.Contains("加固") && !to.Contains("加固");
                bool temps = tl.Contains(Loc.T("nightrun.tip.armor_temp", 4)) && tg.Contains(Loc.T("nightrun.tip.armor_temp", cfg.RatGuardTemp));
                bool prot = tg.Contains(Loc.T("nightrun.tip.armor_head", cfg.RatGuardProt, "6"));
                ok &= noHint && temps && prot;
                r.Add("提示框不提加固 " + noHint + "，临时生命（半旧衬垫 4、护具 15） " + temps + "，护具防护 5 " + prot);
                RpReinforce(old);
                bool done = GameBridge.DevTooltipText(old).Contains(Loc.T("nightrun.tip.reinforced")) && RpDur(old) == "200/200";
                ok &= done;
                r.Add("以前加固过的：" + RpDur(old) + "，提示框已加固 " + done);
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


            MCheck("rp-ore-hone-first", "店里：稀有金属矿石拖到没磨过的厨刀，改装槽不收；磨过以后槽收下（看板 921）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                string w;
                GameItem knife = GameBridge.DevStoreGive("kitchen_knife", out w), ore1 = RpMake(OreUse.OreId, true), ore2 = RpMake(OreUse.OreId, true);
                if (knife == null || ore1 == null || ore2 == null) return "不对：生成不了刀或矿石 " + w;
                GameSlotInventory s = KnifeSlots.DevSlot(knife, 0);
                if (s == null) return "不对：厨刀没有改装槽";
                s.TryAcceptAll(ore1);
                bool before = s.childItem != null;
                knife.ModifyTag(OreUse.HonedTag, t => t.Enable());
                s.TryAcceptAll(ore2);
                bool after = s.childItem != null && s.childItem.identifier == OreUse.OreId;
                RpCleanup();
                return (before || !after ? "不对" : "对") + "：没磨过时装进槽 " + before + "（预期 False），磨过后装进槽 " + after + "（预期 True）";
            });


            MCheck("rp-foreign-drag", "店里：别的模组的东西自己说能拖，拖到厨刀、衬垫上原版判能放；它说不行、谁都没说的照旧不能；目标上另有别家的判定照它的（看板 916）", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                GameItem knife = RpMake("kitchen_knife", true), lining = RpMake(GearWindow.ArmorId, true, 40), stone = RpMake("pipe_weapon", true);
                if (knife == null || lining == null || stone == null) return "不对：生成不了刀、衬垫或充当磨刀石的铅管";
                foreach (GameItem x in new[] { knife, lining, stone }) GraphUtils.EmporiumTryAdd(x);
                stone.mayItemTargetItemFunc = null; stone.canItemTargetItemFunc = null;
                foreach (GameItem x in new[] { knife, lining }) { x.mayItemTargetItemFunc = null; x.canItemTargetItemFunc = null; x.mayItemTargetThisFunc = null; x.canItemTargetThisFunc = null; DragRules.Attach(x); }
                Func<GameItem, GameItem, bool> yes = (s, t) => true, no = (s, t) => false;
                Action<string, Func<GameItem, GameItem, bool>, GameItem, bool> ask = (what, own, t, want) =>
                {
                    stone.mayThisTargetItemFunc = own; stone.canThisTargetItemFunc = own;
                    bool may = stone.MayTarget(t), can = stone.CanTarget(t);
                    ok &= may == want && can == want;
                    r.Add(what + "：MayTarget " + may + "、CanTarget " + can + "（都要 " + want + "）");
                };
                ok &= DragRules.Has(knife) && DragRules.Has(lining);
                ask("它说行，拖到厨刀", yes, knife, true);
                ask("它说行，拖到衬垫", yes, lining, true);
                ask("它说不行，拖到厨刀", no, knife, false);
                ask("谁都没说，拖到厨刀", null, knife, false);
                Func<GameItem, GameItem, bool> mayOurs = knife.mayItemTargetThisFunc, canOurs = knife.canItemTargetThisFunc;
                knife.mayItemTargetThisFunc = mayOurs + no; knife.canItemTargetThisFunc = canOurs + no;
                ask("它说行、刀上别家说不行", yes, knife, false);
                knife.mayItemTargetThisFunc = mayOurs + yes; knife.canItemTargetThisFunc = canOurs + yes;
                ask("它没说、刀上别家说行", null, knife, true);
                knife.mayItemTargetThisFunc = mayOurs; knife.canItemTargetThisFunc = canOurs;
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r);
            });
        }
    }
}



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
                    if (RunSession.Active) RunSession.DevHomeDirect();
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




        private static void RpReinforce(GameItem item)
        {
            int now = GameBridge.ArmorMax(item, RunSession.Config) * 2;
            item.ModifyTag(GameBridge.ArmorMaxTag, t => t.Enable().SetInt(now));
            GameBridge.SetArmorNow(item, now);
            item.ModifyTag(OreUse.ReinforcedTag, t => t.Enable());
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
                    if (RunSession.Active) RunSession.DevHomeDirect();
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
                GameItem ore = RpMake(OreUse.OreId, true);
                foreach (GameItem x in new[] { l, g, k, plain, ore }) { if (x == null) return "不对：生成不了东西"; GraphUtils.EmporiumTryAdd(x); }
                foreach (GameItem x in new[] { l, g, k }) DragRules.Attach(x);
                _rpMade.Clear();
                RpReinforce(l); RpReinforce(g); ore.Target(k);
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

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _v794Vest, _v794Heavy, _v794Special;


        private static bool V794Insert(GameItem plate)
        {
            List<GameInventory> invs = GearWindow.PlateInventories(_v794Vest);
            GameSlotInventory slot = invs.Count == 1 ? invs[0] as GameSlotInventory : null;
            if (slot == null || (slot.mayInventoryAddItemFunc != null && !slot.mayInventoryAddItemFunc(plate, slot))) return false;
            slot.TryAcceptAll(plate);
            return GearWindow.PlateOfVest(_v794Vest) == plate;
        }

        private static string V794Worn(ArmorPiece[] worn)
        {
            return worn == null ? "没有护甲" : string.Join("、", worn.Select(p => p.Id).ToArray());
        }


        private static string V794Room(Battle b, string plateId, bool heavy)
        {
            ArmorPiece[] ps = b.ArmorPiecesOf(b.Player);
            ArmorPiece plate = ps.FirstOrDefault(p => p.Plate);
            int cells = heavy ? b.Cfg.MoveCellsHeavy : b.Cfg.MoveCellsNoArmor;
            bool ok = (plate == null ? null : plate.Id) == plateId && (b.Player.ArmorWeight == ArmorWeight.Heavy) == heavy && b.MoveCellsOf(b.Player) == cells;
            return (ok ? "对" : "不对") + "：身上 " + V794Worn(ps) + "，" + b.Player.ArmorWeight + "，走 " + b.MoveCellsOf(b.Player) + " 格（要 " + cells + "）";
        }

        private static string V794Map(string plateId)
        {
            Rules.Loadout st = RunSession.DevState;
            ArmorPiece[] w = st == null ? null : st.Worn;
            bool ok = w != null && w.Count(p => p.Plate) == 1 && w.First(p => p.Plate).Id == plateId;
            return (ok ? "对" : "不对") + "：路线图上记着的护甲 " + V794Worn(w) + "（板要是 " + plateId + "）";
        }

        private static void AddVest794Steps()
        {
            MCheck("v794-setup", "两个护甲格腾空，插着重型板的背心放进护甲格 1", () =>
            {
                string via, why = "";
                GameBridge.DevToGround(_arItem);
                GameBridge.DevToGround(_arItem3);
                _v794Vest = ArSpawn(ArVestId, out via);
                _v794Heavy = ArSpawn(ArHeavyId, out via);
                _v794Special = ArSpawn(ArmorDefs.PlateSpecial, out via);
                if (_v794Vest == null || _v794Heavy == null || _v794Special == null) return "不对：背心或板生成失败";
                bool plated = V794Insert(_v794Heavy);
                bool worn = GearWindow.DevPut(GearWindow.FirstArmorSlot, _v794Vest, out why);
                DragRules.Attach(_v794Vest);
                string got = V794Map(ArHeavyId);
                return (plated && worn && got.StartsWith("对") ? "对" : "不对") + "：插板 " + plated + "，穿上 " + worn + " " + why + "；" + got;
            });
            ExpEnter("den-clear-1", "背心换板");
            MCheck("v794-heavy", "进房间：重甲，走 2 格", () =>
            {
                Battle b = RunSession.Current;
                return b == null ? "不对：房间没了" : V794Room(b, ArHeavyId, true);
            });
            MCheck("v794-pull", "打着的时候把重型板从背心里拿到地上：当场不是重甲，走 4 格", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                GameBridge.DevToGround(_v794Heavy);
                return V794Room(b, null, false);
            });
            MCheck("v794-refuse", "打着的时候往身上的背心里插特种板：插不进（和护甲格一样）", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                if (b.CanPutOnGear) return "不对：房间已经清场，这一项核对不到";
                bool in_ = V794Insert(_v794Special);
                string now = V794Room(b, null, false);
                return (!in_ && now.StartsWith("对") ? "对" : "不对") + "：插进去了 " + in_ + "；" + now;
            });
            _steps.Add(new Step
            {
                Slug = "v794-refuse-hint", Name = "同一画面，再插一次特种板，看提示条", Pause = 0.3f,
                Look = "底栏上面红色提示条：无法把特种板放进背心，战斗中无法放入物品",
                Stage = () => { V794Insert(_v794Special); return true; }
            });
            MCheck("v794-cleared-special", "清场后插特种板：当场按特种板算，走 4 格", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) { u.Down = true; u.Body = BodyState.Unconscious; }
                if (!b.CanPutOnGear) return "不对：放倒了房里的人还不算清场";
                if (!V794Insert(_v794Special)) return "不对：清场后插不进";
                return V794Room(b, ArmorDefs.PlateSpecial, false);
            });
            MCheck("v794-cleared-heavy", "清场后换回重型板（轻换重）：当场重甲，走 2 格", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：房间没了";
                GameBridge.DevToGround(_v794Special);
                if (!V794Insert(_v794Heavy)) return "不对：清场后插不进";
                return V794Room(b, ArHeavyId, true);
            });
            _steps.Add(ArLeave("v794-route", "走回入口离开，回路线图", "路线图右栏状态有护甲", () => V794Map(ArHeavyId)));
            MCheck("v794-map", "路线图上把背心里的重型板换成特种板（不拿下背心）", () =>
            {
                GameBridge.DevToGround(_v794Heavy);
                return V794Insert(_v794Special) ? V794Map(ArmorDefs.PlateSpecial) : "不对：路线图上插不进";
            });
            ExpEnter("den-clear-1", "换板以后进下一间");
            MCheck("v794-next", "下一间房按特种板算，走 4 格", () =>
            {
                Battle b = RunSession.Current;
                return b == null ? "不对：房间没了" : V794Room(b, ArmorDefs.PlateSpecial, false);
            });
            _steps.Add(ArLeave("v794-route2", "走回入口离开，回路线图", "路线图右栏状态有护甲", () => V794Map(ArmorDefs.PlateSpecial)));
            MCheck("v794-restore", "背心和两块板撤掉，衬垫和重型板放回原来的护甲格", () =>
            {
                string why = "";
                GameBridge.DevToGround(_v794Vest);
                foreach (GameItem it in new[] { _v794Vest, _v794Heavy, _v794Special }) ProbeLog.Try("销毁", it.Destroy);
                bool ok = GearWindow.DevPut(GearWindow.FirstArmorSlot, _arItem, out why) && GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem3, out why);
                return (ok ? "对" : "不对") + "：" + (ok ? "放回了" : why);
            });
        }
    }
}

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static GameItem _v911Plate;
        private static int _v911Liner;
        private const int V911Temp = 10 + 15 + 10 + 30;

        private static void AddMedium911Steps()
        {
            MCheck("v911-setup", "两个护甲格换成插着标准板的背心和满耐久衬垫，板的提示框多一行'中甲：每间房另给 30'", () =>
            {
                string via, why = "";
                RulesConfig c = RunSession.Config;
                _v911Liner = GameBridge.ArmorNow(_arItem, c);
                GameBridge.DevToGround(_arItem);
                GameBridge.DevToGround(_arItem3);
                _v794Vest = ArSpawn(ArVestId, out via);
                _v911Plate = ArSpawn(ArPlateId, out via);
                if (_v794Vest == null || _v911Plate == null) return "不对：背心或标准板生成失败";
                GameBridge.SetArmorNow(_arItem, ArInner);
                string tip = GameBridge.DevTooltipText(_v911Plate), line = Loc.T("nightrun.tip.armor_medium_temp", c.ArmorMediumTemp);
                bool plated = V794Insert(_v911Plate);
                bool worn = GearWindow.DevPut(GearWindow.FirstArmorSlot, _v794Vest, out why) && GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem, out why);
                DragRules.Attach(_v794Vest);
                RunSession.RereadArmorBetweenRooms("无人测试 911");
                Rules.Loadout st = RunSession.DevState;
                int n = st != null && st.Worn != null ? st.Worn.Length : 0;
                bool ok = plated && worn && n == 3 && c.ArmorMediumTemp == 30 && tip.Contains(line);
                return (ok ? "对" : "不对") + "：插板 " + plated + "，穿上 " + worn + " " + why + "；身上 " + V794Worn(st == null ? null : st.Worn) + "；板提示框" + (tip.Contains(line) ? "有" : "没有") + " '" + line + "'";
            });
            ExpEnter("den-clear-1", "中甲临时生命");
            _steps.Add(new Step
            {
                Slug = "v911-full", Name = "进房间：背心插标准板加衬垫，临时生命 " + V911Temp,
                Look = "顶栏生命数字写'100 +65'，生命条右端接一截浅色",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Hp = b.Player.MaxHp;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    int temp = Battle.ArmorTempOf(b.Player);
                    string want = b.Player.MaxHp + " +" + V911Temp;
                    bool ok = temp == V911Temp && b.Player.Kit.MidTemp == 30 && b.Player.ArmorWeight == ArmorWeight.Medium && BattleView.DevHpText == want;
                    return (ok ? "对" : "不对") + "：临时生命 " + temp + "（要 " + V911Temp + "），" + b.Player.ArmorWeight + "，顶栏 '" + BattleView.DevHpText + "'（要 '" + want + "'）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "v911-hit", Name = "挨铅管一下：记录里的剩余从 " + V911Temp + " 往下数",
                Look = "记录里有'你的临时生命 -N，剩余 M。'，N 加 M 是 65",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !ArBeside(b)) return false;
                    _arFrom = b.Events.Count;
                    for (int t = 0; t < 8 && !b.IsOver && !b.Events.Skip(_arFrom).Any(e => e.Type == EventType.TempSoak && e.UnitId == b.Player.Id); t++) ArTurn(b);
                    BattleView.DevRedraw();
                    return b.Events.Skip(_arFrom).Any(e => e.Type == EventType.TempSoak && e.UnitId == b.Player.Id) || Fail("打了 8 回合没有临时生命吃伤害的事件");
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    BattleEvent first = b.Events.Skip(_arFrom).First(e => e.Type == EventType.TempSoak && e.UnitId == b.Player.Id);
                    string line = "临时生命 -" + first.Amount + "，剩余 " + (V911Temp - first.Amount);
                    bool ok = first.Amount > 0 && first.TargetId == V911Temp - first.Amount && BattleView.DevLogHas(line);
                    return (ok ? "对" : "不对") + "：吃掉 " + first.Amount + "、剩 " + first.TargetId + "；记录里" + (BattleView.DevLogHas(line) ? "有" : "没有") + " '" + line + "'";
                }
            });
            _steps.Add(ArLeave("v911-route", "走回入口离开，回路线图", "路线图右栏状态有护甲", () => "对"));
            MCheck("v911-restore", "背心、标准板撤掉，原来的两件放回护甲格", () =>
            {
                string why = "";
                GameBridge.DevToGround(_v794Vest);
                GameBridge.DevToGround(_arItem);
                foreach (GameItem it in new[] { _v794Vest, _v911Plate }) ProbeLog.Try("销毁", it.Destroy);
                GameBridge.SetArmorNow(_arItem, _v911Liner);
                bool ok = GearWindow.DevPut(GearWindow.FirstArmorSlot, _arItem, out why) && GearWindow.DevPut(GearWindow.FirstArmorSlot + 1, _arItem3, out why);
                RunSession.RereadArmorBetweenRooms("无人测试 911 放回");
                return (ok ? "对" : "不对") + "：" + (ok ? "放回了" : why);
            });
        }
    }
}
#endif
