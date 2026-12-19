using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class RunSession
    {

        internal static readonly string[] DevTargets = { "左手", "右手", "辅助格 1", "辅助格 2", "护甲格 1", "护甲格 2", "背包", "地面" };
        internal const int DevToGround = 7, DevToPack = 6;

        private static int DevSlotOf(int target)
        {
            if (target == 0 || target == 1) return target;
            if (target == 2 || target == 3) return GearWindow.FirstUtilitySlot + target - 2;
            if (target == 4 || target == 5) return GearWindow.FirstArmorSlot + target - 4;
            return -1;
        }





        public static string DevLoadoutPut(string id, int units, int target, bool discardOld)
        {
            if (!Active || _carried == null || _state == null) return "还没出门";
            string result = null, miss = null;
            int n = Math.Max(1, units), done = 0;
            string name = null;
            DevKeepAp(() =>
            {
                for (int i = 0; i < n; i++)
                {
                    string why;
                    GameItem item = GameBridge.DevSpawnCarried(_carried, _state, id, Cfg, RegisterFound, out why);
                    if (item == null) { result = why; break; }
                    name = item.name;
                    done++;

                    if (GameBridge.IsCellItem(item) && i == 0 && (target == 0 || target == 1))
                    {
                        if (!GameBridge.DevInsertCell(DevHandOption(target), item, Cfg, out why) && miss == null) miss = "没插进" + DevTargets[target] + "的枪：" + why + "，留在地面";
                        GameBridge.RefreshCells(_carried, _state, "开发配装");
                        continue;
                    }
                    int to = i == 0 || target == DevToPack ? target : DevToGround;


                    if (!DevPlace(item, to, discardOld, out why) && miss == null) miss = "没放进" + DevTargets[to] + "：" + why + "，留在地面";
                }
                if (result == null) result = "已放到" + (miss == null ? DevTargets[target] : "地面") + "：" + name + (n > 1 ? " ×" + done : "") + (miss == null ? "" : "（" + miss + "）");
                else if (done > 0) result = "放了 " + done + "/" + n + " 件，" + result;

                if (Fighting) SyncCellsToBattle();
            });
            DevAfter();
            ProbeLog.Line("[配装] " + result);
            ProbeLog.Flush();
            return result;
        }



        private static void SyncBattleCells()
        {
            if (!Fighting) return;
            _battle.Player.Cells = _state.Cells == null ? null : new List<CellCharge>(_state.Cells);
        }







        internal static bool ResyncHandCells()
        {
            if (!Fighting || _carried == null || _state == null || GameBridge.SwappingCell || _resyncing) return false;

            _resyncing = true;
            try { return ResyncHandCellsCore(); }
            finally { _resyncing = false; }
        }


        internal static string DevZapHandLine(int h)
        {
            HeldItem bh = Fighting && _battle != null ? _battle.Player.Hands[h] : null;
            if (bh == null || bh.Weapon == null) return "没在房间里或手上是空的";
            int idx = h == 0 ? _carried.Left : _carried.Right;
            HandOption o = idx >= 0 && idx < _carried.Options.Count ? _carried.Options[idx] : null;
            string s = bh.Weapon.Id + " 电击 " + bh.Loaded + "/" + bh.Cap + "，改装 " + MeleeMods.Names(bh.Weapon.Mods)
                + "；物品里的电池 " + (o != null && o.Item != null && GameBridge.CellIn(o.Item) != null) + "、登记的电池 " + (o != null && o.CellItem != null);
            return (bh.Loaded == 5 && bh.Cap == 5 && (bh.Weapon.Mods & MeleeMod.PowerShock) != 0 ? "对：" : "") + s;
        }

        private static bool _resyncing;

        private static bool ResyncHandCellsCore()
        {
            bool changed = false;
            for (int h = 0; h < 2; h++)
            {
                HeldItem bh = _battle.Player.Hands[h];
                int idx = h == 0 ? _carried.Left : _carried.Right;
                if (bh == null || bh.Weapon == null || !bh.Weapon.EatsCells || idx < 0 || idx >= _carried.Options.Count) continue;
                HandOption o = _carried.Options[idx];
                GameItem now = o.Item != null ? GameBridge.CellIn(o.Item) : null;
                if (o.Item == null || now == o.CellItem) continue;


                bool inserted = now != null;
                if (inserted && !BattleView.CanPayCellIn(h))
                {
                    string how = GameBridge.UndoCellIn(o, now);
                    ProbeLog.Line("[电池] 战斗中 " + o.Name + " 插进 " + now.identifier + " 付不起换弹的行动点，退回：" + how);
                    changed = true;
                    continue;
                }
                o.Held = bh;
                RecMark("电池");
                int shots = GameBridge.RereadCellsInBattle(_carried, _state, o, "战斗中槽里的电池变了后");
                if (shots < 0) continue;
                SyncBattleCells();
                if (inserted) BattleView.PayCellIn(h);
                ProbeLog.Line("[电池] 战斗中 " + o.Name + " 槽里的电池变了" + (inserted ? "（插进一块，扣换弹的行动点）" : "（拔出，不花行动点）") + "：现在弹匣 " + o.Held.Loaded + "/" + o.Held.Cap);
                changed = true;
            }
            if (changed) ProbeLog.Flush();
            return changed;
        }






        internal static bool MayInsertCell(GameInventory slot, GameItem item)
        {
            if (!Fighting || _carried == null || slot == null || GameBridge.SwappingCell || GearWindow.DevForce || !GameBridge.IsCellItem(item)) return true;
            GameItem weapon = slot.GetParentItem();
            int hand = _carried.HandHolding(weapon);
            if (hand < 0) return true;
            int idx = hand == 0 ? _carried.Left : _carried.Right;
            HandOption o = _carried.Options[idx];
            if (o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.EatsCells || item == o.CellItem) return true;
            return BattleView.CanInsertCell(hand);
        }

        private static void SyncCellsToBattle()
        {
            if (!Fighting) return;
            _battle.Player.Cells = _state.Cells == null ? null : new List<CellCharge>(_state.Cells);
            for (int h = 0; h < 2; h++)
            {
                HandOption o = DevHandOption(h);
                HeldItem bh = _battle.Player.Hands[h];
                if (o == null || !o.IsGun || !o.Held.Weapon.Cell || bh == null || bh.Weapon == null || bh.Weapon.Id != o.Held.Weapon.Id) continue;
                bh.Loaded = o.Held.Loaded; bh.Cap = o.Held.Cap; bh.CellType = o.Held.CellType;
            }
        }


        private static bool DevPlace(GameItem item, int target, bool discardOld, out string why)
        {
            why = "";
            if (target == DevToGround) return true;
            if (target == DevToPack) { if (GameBridge.DevIntoPack(item)) return true; why = "背包放不下或没背背包"; return false; }
            int slot = DevSlotOf(target);
            if (slot < 0) { why = "没有这个去处"; return false; }
            if (slot < 2)
            {
                int opt = _carried.OptionOf(item);
                if (opt < 0) { why = "这件拿不到手上"; return false; }

                if (TwoHands.Of(_carried.Options[opt].Held)) DevVacate(1 - slot, discardOld);

                GameItem otherItem = GearWindow.ItemIn(1 - slot);
                int otherOpt = otherItem != null ? _carried.OptionOf(otherItem) : -1;
                if (otherOpt >= 0 && TwoHands.Of(_carried.Options[otherOpt].Held)) DevVacate(1 - slot, discardOld);
            }
            if (discardOld && GearWindow.ItemIn(slot) != null && GearWindow.ItemIn(slot) != item) DevVacate(slot, true);
            bool ok = GearWindow.DevPut(slot, item, out why);
            if (ok && slot >= 2 && Fighting) DevRefitBattle();
            return ok;
        }


        private static void DevVacate(int slot, bool discard)
        {
            GameItem old = GearWindow.ItemIn(slot);
            if (old == null) return;
            if (discard) DevDestroy(old);
            else GameBridge.DevToGround(old);
            if (slot >= 2 && Fighting) DevRefitBattle();
        }

        private static void DevDestroy(GameItem item)
        {
            if (item == null) return;
            GameBridge.DevForget(_carried, item, (kind, key, n) =>
            {
                if (kind >= 0)
                {
                    _state.Items[kind] = Math.Max(0, _state.Items[kind] - n);
                    if (Fighting) _battle.Player.Items[kind] = Math.Max(0, _battle.Player.Items[kind] - n);
                }
                else
                {
                    AddAmmo(_state.Ammo, key, -n);
                    if (Fighting) AddAmmo(_battle.Player.Ammo, key, -n);
                }
            });
            ProbeLog.Line("[配装] 收走 " + item.identifier + "（" + item.name + "）×" + Math.Max(1, item.unitCount));
            item.Destroy();
        }


        private static void DevRefitBattle()
        {
            if (!Fighting) return;
            ReadArmor();
            ReadUtility("开发配装");
            _battle.DevRefitPlayer(_state);
            ProbeLog.Line("[配装] 战斗中重读护甲、辅助格：护甲 " + (_battle.Player.Kit != null ? _battle.Player.Kit.Pieces.Length : 0) + " 件，被动 " + _battle.Player.Passives + "，体力 " + _battle.Player.Stamina + "/" + _battle.StaminaCap);
        }


        private static void DevKeepAp(Action act)
        {
            bool fighting = Fighting;
            int ap = fighting ? _battle.Player.AP : 0;
            try
            {
                GearWindow.DevForce = true;
                if (fighting) _battle.Player.AP = Math.Max(ap, _battle.Cfg.ActionPoints + 3);
                ProbeLog.Try("开发配装", act);
            }
            finally
            {
                GearWindow.DevForce = false;
                if (fighting && _battle != null) _battle.Player.AP = ap;
            }
        }


        private static void DevAfter()
        {
            _carried.ApplyHands(_state);
            ReopenWindow();
        }


        public static string DevLoadoutFitMod(int hand, string modId)
        {
            HandOption o = DevHandOption(hand);
            if (o == null || !o.IsGun) return (hand == 0 ? "左手" : "右手") + "上不是枪";
            string why;
            bool ok = GameBridge.DevFitMod(o.Item, modId, out why);
            if (ok) DevReread(hand, o);
            DevAfter();
            string s = ok ? o.Name + " 装上了 " + modId : o.Name + " 没装上 " + modId + "：" + why;
            ProbeLog.Line("[配装] " + s);
            ProbeLog.Flush();
            return s;
        }


        public static string DevLoadoutStripMod(int hand, string modId, bool discard)
        {
            HandOption o = DevHandOption(hand);
            if (o == null || !o.IsGun) return (hand == 0 ? "左手" : "右手") + "上不是枪";
            var ids = modId != null ? new List<string> { modId } : GameBridge.DevModsOn(o.Item);
            var done = new List<string>();
            string why = "";
            foreach (string id in ids) if (GameBridge.DevStripMod(o.Item, id, discard, out why)) done.Add(id);
            DevReread(hand, o);
            DevAfter();
            string s = done.Count > 0 ? o.Name + " 卸下了 " + string.Join("、", done.ToArray()) : o.Name + " 没卸下：" + (why == "" ? "没有配件" : why);
            ProbeLog.Line("[配装] " + s);
            ProbeLog.Flush();
            return s;
        }


        internal static GameItem DevHandItem(int hand)
        {
            HandOption o = DevHandOption(hand);
            return o != null ? o.Item : null;
        }

        internal static HandOption DevHandOption(int hand)
        {
            if (!Active || _carried == null) return null;
            int idx = hand == 0 ? _carried.Left : _carried.Right;
            return idx >= 0 && idx < _carried.Options.Count ? _carried.Options[idx] : null;
        }


        private static void DevReread(int hand, HandOption o)
        {
            WeaponSpec w = GameBridge.DevRereadGun(o, Cfg);
            if (w == null) return;
            if (Fighting && _battle.Player.Hands[hand] != null && _battle.Player.Hands[hand].Weapon != null && _battle.Player.Hands[hand].Weapon.Id == w.Id)
            {
                HeldItem h = _battle.Player.Hands[hand];
                h.Weapon = w;
                if (h.Loaded > w.Magazine) h.Loaded = w.Magazine;
            }
            ProbeLog.Line("[配装] 重读 " + o.Name + "：命中 " + w.HitPct + " 弹匣 " + w.Magazine + " 消音 " + w.Suppressed + " 红点 " + w.RedDot + " 凝胶 " + w.GripGel + " 战术灯 " + w.TacticalLight);
        }


        public static string DevLoadoutClearGround()
        {
            if (!Active || _carried == null) return "还没出门";
            int n = 0;
            DevKeepAp(() => { foreach (GameItem it in GameBridge.DevGroundItems()) { DevDestroy(it); n++; } });
            DevAfter();
            ProbeLog.Flush();
            return "地面收走了 " + n + " 件";
        }


        public static string DevLoadoutClearBody()
        {
            if (!Active || _carried == null) return "还没出门";
            int n = 0;
            DevKeepAp(() =>
            {
                for (int s = 0; s < GearWindow.FirstUtilitySlot + Abilities.UtilitySlots; s++)
                {
                    GameItem it = GearWindow.ItemIn(s);
                    if (it != null) { DevDestroy(it); n++; }
                }
                foreach (GameItem it in GameBridge.DevPackItems()) { DevDestroy(it); n++; }
                if (Fighting) DevRefitBattle();
            });
            DevAfter();
            ProbeLog.Flush();
            return "身上收走了 " + n + " 件";
        }


        public static string DevLoadoutDefault()
        {
            if (!Active || _carried == null) return "还没出门";
            DevLoadoutClearGround();
            DevLoadoutClearBody();
            var bad = new List<string>();
            foreach (KeyValuePair<string, int> kv in GameBridge.ManualKit)
            {
                int target = kv.Key == "handmade_pistol" ? 1 : kv.Key == "kitchen_knife" ? 0 : DevToGround;
                string s = DevLoadoutPut(kv.Key, kv.Value, target, false);
                if (!s.StartsWith("已放到")) bad.Add(s);
            }
            return bad.Count == 0 ? "已恢复默认测试装备" : "恢复了，有几件不对：" + string.Join("；", bad.ToArray());
        }





        public static string DevLoadoutSpecialAmmo()
        {
            if (!Active || _carried == null) return "还没出门";
            var bad = new List<string>();
            string[] ids = { "small_pistol_ammo_p", "small_pistol_ammo_nl", "heavy_pistol_ammo_p", "heavy_pistol_ammo_nl" };


            foreach (string id in ids)
                for (int n = 0; n < 3; n++)
                {
                    string s = DevLoadoutPut(id, 1, DevToGround, false);
                    if (!s.StartsWith("已放到")) { bad.Add(s); break; }
                }
            string res = bad.Count == 0 ? "特种弹已放到地面：.22、10mm 的穿甲、非致命各 3 份" : "放了，有几件不对：" + string.Join("；", bad.ToArray());
            ProbeLog.Line("[配装] 特种弹套装：" + res);
            return res;
        }


        public static string DevLoadoutStatus()
        {
            if (!Active || _carried == null) return "还没出门";
            var sb = new System.Text.StringBuilder();
            sb.Append("左手 ").Append(_carried.LeftName).Append("\n右手 ").Append(_carried.RightName);
            for (int h = 0; h < 2; h++)
            {
                HandOption o = DevHandOption(h);
                if (o != null && o.IsGun)
                {
                    List<string> mods = GameBridge.DevModsOn(o.Item);
                    if (mods.Count > 0) sb.Append("\n").Append(h == 0 ? "左手" : "右手").Append("配件：").Append(string.Join("、", mods.ToArray()));
                }
            }
            sb.Append("\n辅助格：");
            for (int u = 0; u < Abilities.UtilitySlots; u++)
            {
                GameItem it = GearWindow.ItemIn(GearWindow.FirstUtilitySlot + u);
                sb.Append(u > 0 ? "、" : "").Append(it != null ? it.name : "空");
            }
            sb.Append("　护甲 ").Append(GearWindow.ArmorItems().Count).Append(" 件");
            if (Fighting) sb.Append("　行动点 ").Append(_battle.Player.AP);
            return sb.ToString();
        }

#if !NR_RELEASE




        internal static string DevSetStomach(bool on)
        {
            if (!Active) return "不在夜行里";
            var sb = new System.Text.StringBuilder();
            if (_state != null)
            {
                bool had = _state.Needs != null;
                if (!had) _state.Needs = Rules.Needs.Start(Cfg);
                bool was = _state.Needs.Sick;
                _state.Needs.Sick = on;
                sb.Append("路线图那一份 stomach=").Append(was ? 1 : 0).Append(" → ").Append(on ? 1 : 0).Append(had ? "" : "（原来不启用饱食水分，新开了一份）").Append('\n');
            }
            if (_battle != null && !_battle.IsOver && _battle.Player != null)
            {
                Unit p = _battle.Player;
                bool had = p.Needs != null;
                if (!had) p.Needs = Rules.Needs.Start(_battle.Cfg);
                bool was = p.Needs.Sick;
                p.Needs.Sick = on;
                sb.Append("房间里那一份 stomach=").Append(was ? 1 : 0).Append(" → ").Append(on ? 1 : 0).Append(had ? "" : "（原来不启用，新开了一份）").Append('\n');
                BattleView.DevRedraw();
            }
            else RedrawRouteForCapture();
            ProbeLog.Line("[控制台] 肠胃不适 → " + (on ? 1 : 0));
            return sb.ToString().TrimEnd('\n');
        }


        internal static void DevRefreshBoard()
        {
            if (Active && _route == null && _battle == null && TargetBoard.IsOpen) ShowBoard();
        }






        internal static bool DevInsuredNow { get { return _insured; } }

        internal static bool DevInsured(bool on, out string why)
        {
            if (!Active || _route != null || _battle != null || !TargetBoard.IsOpen) { why = "要在目标板上（没出发）才能改这一趟投不投保"; return false; }
            if (!on)
            {
                bool was = _insured;
                _insured = false;
                _feePaid = 0;
                ShowBoard();
                ProbeLog.Line("[控制台] 这一趟不投保（原来" + (was ? "已投保" : "没投保") + "）");
                why = "insured=" + (was ? 1 : 0) + " → 0";
                return true;
            }
            if (_insured) { why = "insured=1（已经投保）"; return true; }
            if (!Aftermath.InsuranceUnlocked()) { why = "夜行保险没开通（先 set insurance on）"; return false; }
            int fee = Economy.DifficultyFee(Aftermath.Fee(Cfg), InsureDifficulty(), Cfg);
            if (!Aftermath.CanPay(fee)) { why = "现金不够付保费 " + fee + "（先 set cash）"; return false; }
            if (TargetBoard.Selected != null && Challenge.InsuranceBlocked(ChallengeKeysFor(TargetBoard.Selected))) { why = "选着的地点勾了挑战\"不投保\"，投不了"; return false; }
            BuyInsurance();
            ProbeLog.Line("[控制台] 这一趟勾投保，估保费 " + fee + "（出发时扣） → insured=" + (_insured ? 1 : 0));
            why = "insured=" + (_insured ? 1 : 0) + "（估保费 " + fee + "，出发时才扣）";
            return _insured;
        }


        internal static bool DevBoardSite(string siteId)
        {
            if (!Active || _route != null || _battle != null || !TargetBoard.IsOpen) return false;
            LocationCard card = TargetBoard.ById(siteId);
            if (card == null || !TargetBoard.DevSelect(siteId)) return false;
            ShowBoard();
            return true;
        }


        internal static int DevDropGear()
        {
            if (!Active || _carried == null || _state == null) return 0;
            var gear = new List<GameItem>(GearWindow.Items());
            foreach (GameItem it in HomeReturn.CarriedNow())
                if (it != null && GameBridge.CanEquip(it) && !GameBridge.InsideGear(it) && !gear.Contains(it)) gear.Add(it);
            if (gear.Count == 0) return 0;
            DevKeepAp(() => { foreach (GameItem it in gear) DevDestroy(it); });
            DevAfter();
            ProbeLog.Line("[开发] 收走身上的装备 " + gear.Count + " 件");
            return gear.Count;
        }


        internal static int DevDropJunk()
        {
            if (!Active || _carried == null || _state == null) return 0;
            var junk = new List<GameItem>();
            if (EmporiumEntry.Instance != null)
                foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems()) if (it != null && Abilities.IsJunk(it.identifier) && !junk.Contains(it)) junk.Add(it);
            foreach (GameItem it in GearWindow.Items()) if (it != null && Abilities.IsJunk(it.identifier) && !junk.Contains(it)) junk.Add(it);
            if (junk.Count == 0) return 0;
            DevKeepAp(() => { foreach (GameItem it in junk) DevDestroy(it); });
            DevAfter();
            ProbeLog.Line("[开发] 收走身上的小垃圾 " + junk.Count + " 件");
            return junk.Count;
        }





        internal static GameItem DevSpawnInSlot(string id, int slot, out string why)
        {
            why = "";
            if (!Active || _carried == null || _state == null) { why = "还没出门"; return null; }
            DevVacate(0, true);
            DevVacate(1, true);
            GameItem it = GameBridge.SpawnById(id);
            if (it == null) { why = id + " 生成不了"; return null; }
            if (!GearWindow.DevPut(slot, it, out why)) { it.Destroy(); return null; }
            ProbeLog.Line("[开发] 第 " + slot + " 格放进新生成的 " + id);
            return it;
        }


        internal static GameItem DevSpawnInPocket(string id, out string why)
        {
            why = "";
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) { why = "店还没起来"; return null; }
            GameItem it = GameBridge.SpawnById(id);
            if (it == null) { why = id + " 生成不了"; return null; }
            foreach (GameSlotInventory slot in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
            {
                if (slot == null || slot.childItem != null) continue;
                slot.TryAcceptAll(it);
                if (slot.childItem == it) { ProbeLog.Line("[开发] " + id + " 放进口袋"); return it; }
            }
            if (GameBridge.DevIntoPack(it)) { ProbeLog.Line("[开发] " + id + " 放进背包"); return it; }
            it.Destroy();
            why = "口袋、背包都放不下";
            return null;
        }


        internal static int DevDropCells()
        {
            if (!Active || _carried == null || _state == null) return 0;
            var cells = new List<GameItem>();
            if (EmporiumEntry.Instance != null)
                foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems()) if (it != null && EnergyCells.IsCell(it.identifier) && !GameBridge.DevInGun(it) && !cells.Contains(it)) cells.Add(it);
            foreach (GameItem it in GearWindow.Items()) if (it != null && EnergyCells.IsCell(it.identifier) && !cells.Contains(it)) cells.Add(it);
            if (cells.Count == 0) return 0;
            DevKeepAp(() => { foreach (GameItem it in cells) DevDestroy(it); });
            DevAfter();
            ProbeLog.Line("[开发] 收走身上的能量电池 " + cells.Count + " 块");
            return cells.Count;
        }


        internal static void DevRefreshCells()
        {
            if (!Active || _carried == null || _state == null) return;
            GameBridge.RefreshCells(_carried, _state, "开发");
            if (Fighting) SyncCellsToBattle();
        }


        internal static void DevShowBoard()
        {
            if (Active && _route == null && _battle == null && TargetBoard.IsOpen) ShowBoard();
        }






        internal static string DevClearGroundAll(bool all, out bool ok)
        {
            ok = false;
            if (Active && (_route != null || _battle != null)) return "夜行房间或路线图上不清地面，回到目标板（goto board）或回店再用";
            if (!Active && EmporiumEntry.Instance == null) return "不在店里或目标板上";
            int n = 0, boxes = 0;
            Action act = () =>
            {
                foreach (GameItem it in GameBridge.DevGroundItems()) { if (Active) DevDestroy(it); else it.Destroy(); n++; }
                foreach (GameItem box in GameBridge.DevGroundContainers())
                {
                    if (!all) { boxes++; continue; }
                    foreach (GameItem inner in new List<GameItem>(box.FindAllChildItems()))
                        if (inner != null && inner != box) { if (Active) DevDestroy(inner); else inner.Destroy(); n++; }
                    if (Active) DevDestroy(box); else box.Destroy();
                    n++;
                }
            };
            if (Active && _carried != null) { DevKeepAp(act); DevAfter(); }
            else act();
            ProbeLog.Line("[控制台] 清空地面：收走 " + n + " 件" + (boxes > 0 ? "，留下容器 " + boxes + " 个" : ""));
            ProbeLog.Flush();
            ok = true;
            return "地面收走了 " + n + " 件" + (boxes > 0 ? "；地面上还有 " + boxes + " 个容器没动（要连容器一起收走加 all=1）" : "");
        }
#endif
    }
}
