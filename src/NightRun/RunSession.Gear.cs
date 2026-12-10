using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class RunSession
    {





        private static void InsurancePanel(BoardBlock block)
        {
            ProbeLog.Try("保费补差退差", SettleInsurance);
            RunDifficulty diff = InsureDifficulty();
            if (_insured)
            {
                block.Add(BoardItem.Row(Loc.T("nightrun.run.this_run"), Loc.T("nightrun.run.insured"), Ui.Good));
                BoardItem fee0 = BoardItem.Row(Loc.T("nightrun.run.ins_fee"), Loc.T("nightrun.run.credits", _feePaid));
                fee0.Note = Loc.T("nightrun.run.ins_kept_note");
                block.Add(fee0);
                if (diff != RunDifficulty.Normal) block.Add(BoardItem.Text(Loc.T("nightrun.challenge.unbalanced"), Ui.Warn));
                return;
            }
            bool unlocked = false;
            int fee = 0;
            ProbeLog.Try("读保险", () => { unlocked = Aftermath.InsuranceUnlocked(); if (unlocked) fee = Economy.DifficultyFee(Aftermath.Fee(Cfg), diff, Cfg); });
            BoardItem now = BoardItem.Row(Loc.T("nightrun.run.this_run"), Loc.T("nightrun.run.uninsured"), Ui.Warn);
            now.Note = Loc.T("nightrun.run.ins_lose_note");
            now.NoteColor = Ui.Warn;
            block.Add(now);
            if (!unlocked)
            {
                block.Add(BoardItem.Text(Loc.T("nightrun.run.ins_unlock_hint"), Ui.Dim));
                return;
            }

            bool chalBlocks = TargetBoard.Selected != null && Challenge.InsuranceBlocked(ChallengeKeysFor(TargetBoard.Selected));
            bool afford = Aftermath.CanPay(fee);
            bool can = afford && !chalBlocks;

            BoardItem buy = BoardItem.Btn(Loc.T("nightrun.run.ins_buy", fee), can ? (Action)BuyInsurance : null, can ? Loc.T("nightrun.run.ins_buy_tip") : null, can);
            if (chalBlocks) { buy.Note = Loc.T("nightrun.run.ins_challenge"); buy.NoteColor = Ui.Bad; }
            else if (!afford) { buy.Note = Loc.T("nightrun.run.ins_no_money"); buy.NoteColor = Ui.Bad; }
            block.Add(buy);
            if (diff != RunDifficulty.Normal) block.Add(BoardItem.Text(Loc.T("nightrun.challenge.unbalanced"), Ui.Warn));
        }


        private static RunDifficulty InsureDifficulty()
        {
            return TargetBoard.Selected != null ? Challenge.DifficultyOf(ChallengeKeysFor(TargetBoard.Selected)) : RunDifficulty.Normal;
        }





        private static void SettleInsurance()
        {
            if (!_insured || _route != null || TargetBoard.Selected == null || PlayerStore.Instance == null) return;
            int want = Economy.DifficultyFee(_feeFull, InsureDifficulty(), Cfg);
            if (want == _feePaid) return;
            int before = PlayerStore.Instance.GetCash();
            if (want < _feePaid) PlayerStore.Instance.ModCash(_feePaid - want, true);
            else if (!Aftermath.PayFee(want - _feePaid))
            {
                PlayerStore.Instance.ModCash(_feePaid, true);
                _insured = false;
                want = 0;
            }
            ProbeLog.Line("[保险] 难度变了，保费 " + _feePaid + " → " + want + "，现金 " + before + " → " + PlayerStore.Instance.GetCash() + (_insured ? "" : "（不够补差，已退保）"));
            _feePaid = want;
        }

        private static void BuyInsurance()
        {
            if (_insured || _route != null) return;
            if (TargetBoard.Selected != null && Challenge.InsuranceBlocked(ChallengeKeysFor(TargetBoard.Selected))) return;
            int full = Aftermath.Fee(Cfg);
            int fee = Economy.DifficultyFee(full, InsureDifficulty(), Cfg);
            if (Aftermath.PayFee(fee))
            {
                _insured = true;
                _feeFull = full;
                _feePaid = fee;
            }
            ShowBoard();
        }

        private static string HandLabel(int index)
        {
            if (index < 0) return Loc.T("nightrun.run.empty_hand");
            HandOption o = _carried.Options[index];
            return o.Name + "\n<color=#9A938C>" + o.Detail + "</color>";
        }





        private static void HandHint()
        {
            _note = Loc.T("nightrun.run.hand_hint");
            ShowRoute();
        }






        private static void OnGearChanged(int slotLeft, int slotRight, int armor)
        {
            if (_carried == null || _state == null) return;
            bool fighting = _battle != null && !_battle.IsOver;
            int[] now = { slotLeft, slotRight }, was = { _carried.Left, _carried.Right };

            int[] order = now[1] < 0 && now[0] >= 0 ? new[] { 1, 0 } : new[] { 0, 1 };
            foreach (int h in order)
            {
                if (now[h] == was[h]) continue;

                if (fighting && was[h] >= 0 && _battle.Player.Hands[h] != null)
                {
                    HandOption off = _carried.Options[was[h]];
                    off.Held = _battle.Player.Hands[h];
                    ProbeLog.Try("吃电池的武器换下手：电落账", () => GameBridge.SettleCell(off, Cfg));
                }
                if (h == 0) _carried.Left = now[h]; else _carried.Right = now[h];
                ProbeLog.Line("[装备] " + (h == 0 ? "左手" : "右手") + " → " + (now[h] < 0 ? "空" : _carried.Options[now[h]].Name));

                if (fighting && now[h] >= 0)
                {
                    HandOption on = _carried.Options[now[h]];
                    ProbeLog.Try("战斗中重读武器的电池", () => { if (GameBridge.RereadCellsInBattle(_carried, _state, on, "战斗中拿起后") >= 0) SyncBattleCells(); });
                }
                if (fighting) BattleView.Equip(h, now[h] < 0 ? null : _carried.Options[now[h]].Held);
            }
            _carried.ApplyHands(_state);
            if (!fighting) ReadArmor(armor);

            if (!fighting) ReadUtility("房间之间");
            else if (RecUtilityChanged()) ProbeLog.Line("[装备] 战斗中辅助格变了：手电 " + _battle.Player.UtilityLight + "，刀 " + (_battle.Player.UtilityBlade != null ? _battle.Player.UtilityBlade.Id : "无"));

            if (fighting && RecPutOn()) ProbeLog.Line("[装备] 清场后装上：护甲 " + _battle.Player.ArmorLayers + " 层、护甲值 " + _battle.Player.ArmorHp + "/" + _battle.Player.ArmorHpMax + "，辅助格衬垫 " + _state.UtilArmor + " 件");
            if (fighting) BattleView.Reopen();


            else if (Active && _route != null && _battle == null) ShowRoute();
            ProbeLog.Flush();
        }






        private static void ReadUtility(string when)
        {
            if (_state == null) return;
            ReadUtilArmor();
            bool toolbox, light, crowbar;
            int traps;
            WeaponSpec blade;
            UtilityNow(out toolbox, out traps, out light, out blade, out crowbar);
            SyncUtilityStock(false);

            Passive pas = PassivesNow();
            if (pas != _state.Passives)
            {
                int stWas = _state.Stamina;
                _state.SetPassives(pas, Cfg);
                ProbeLog.Line("[装备] 辅助格被动（" + when + "）：" + pas + "；体力 " + stWas + " → " + _state.Stamina + "/" + _state.StaminaCap(Cfg));
            }
            HandFx hand = GameBridge.HandOfSlots(GearWindow.UtilityItems(), Cfg);
            if (!HandFx.Same(hand, _state.UtilityHand))
            {
                _state.UtilityHand = hand;
                ProbeLog.Line("[装备] 辅助格机械手（" + when + "）：" + (hand == null ? "无" : "近战命中 " + hand.Hit + "，每下减伤 " + hand.Cut + "，刀刃 " + hand.BladeDmg + "（流血 " + hand.BladeBleed + "%），估对 " + hand.Known));
            }
            string bladeWas = _state.UtilityBlade != null ? _state.UtilityBlade.Id : null, bladeNow = blade != null ? blade.Id : null;
            if (toolbox == _state.Toolbox && traps == _state.RatTraps && light == _state.UtilityLight && bladeWas == bladeNow && crowbar == _state.UtilityCrowbar) return;
            _state.Toolbox = toolbox;
            _state.RatTraps = traps;
            _state.UtilityLight = light;
            _state.UtilityBlade = blade;
            _state.UtilityCrowbar = crowbar;
            ProbeLog.Line("[装备] 辅助格（" + when + "）：手电 " + (light ? "有" : "无") + "，刀 " + (bladeNow ?? "无") + (blade != null ? "（伤害 " + blade.Damage + "）" : "")
                + "，撬棍 " + (crowbar ? "有" : "无")
                + (toolbox || traps > 0 ? "，工具箱 " + (toolbox ? "有" : "无") + "，捕鼠夹 " + traps + " 个" : ""));
        }





        private static void UtilityNow(out bool toolbox, out int traps, out bool light, out WeaponSpec blade, out bool crowbar)
        {
            toolbox = false; traps = 0; light = false; blade = null; crowbar = false;
            foreach (GameItem it in GearWindow.UtilityItems())
            {
                if (it == null) continue;
                if (it.identifier == Abilities.ToolboxId) toolbox = true;
                else if (it.identifier == Abilities.RatTrapId) traps += Math.Max(1, it.unitCount);
                else if (it.identifier == Abilities.FlashlightId) light = true;
                else if (Abilities.IsCrowbar(it.identifier)) crowbar = true;
                else
                {
                    WeaponSpec w = GameBridge.UtilityBladeSpec(it, Cfg);
                    if (w != null && (blade == null || w.Damage > blade.Damage)) blade = w;
                }
            }
        }


        internal static Passive PassivesNow()
        {
            Passive p = Passive.None;
            foreach (GameItem it in GearWindow.UtilityItems()) if (it != null) p |= GameBridge.PassiveOfItem(it);
            return p;
        }


        private static readonly List<GameItem> _utilPrev = new List<GameItem>();








        private static void SyncUtilityStock(bool fighting)
        {
            if (_carried == null || _state == null) return;
            var now = new List<GameItem>();
            foreach (GameItem it in GearWindow.UtilityItems()) if (it != null) now.Add(it);
            foreach (GameItem it in now)
            {
                UtilityFx fx = UtilityDefs.Fx(GameBridge.PassiveOfItem(it));
                if (fx.NotAmmoInSlot && (!fighting || GearOpenInRoom))
                {
                    int key, units;
                    if (GameBridge.UnregisterAmmo(_carried, it, out key, out units))
                    {
                        AddAmmo(_state.Ammo, key, -units);
                        if (_battle != null) AddAmmo(_battle.Player.Ammo, key, -units);
                    }
                }
                else if (fx.UseFromSlot && !GameBridge.IsRegistered(_carried, it))
                    GameBridge.RegisterFound(_carried, new List<GameItem> { it },
                        (kind, n) => { _state.Items[(int)kind] += n; if (_battle != null) _battle.Player.Items[(int)kind] += n; },
                        null, true);
            }
            var gone = new List<GameItem>();
            foreach (GameItem it in _utilPrev) if (it != null && !now.Contains(it) && UtilityDefs.Fx(GameBridge.PassiveOfItem(it)).NotAmmoInSlot) gone.Add(it);



            if (gone.Count > 0) Drugs.Later(() => { RegisterFound(gone); BattleView.RefreshAfterMenuClose(); });
            _utilPrev.Clear();
            _utilPrev.AddRange(now);
        }







        private static bool UtilityChanged()
        {
            if (_battle == null) return false;
            bool toolbox, light, crowbar;
            int traps;
            WeaponSpec blade;
            UtilityNow(out toolbox, out traps, out light, out blade, out crowbar);
            Unit p = _battle.Player;
            bool changed = false;
            SyncUtilityStock(true);
            Passive pas = PassivesNow();
            if (pas != p.Passives)
            {
                int stWas = p.Stamina;
                _battle.SetPassives(pas);
                changed = true;
                ProbeLog.Line("[装备] 战斗中辅助格被动变了：" + pas + "；体力 " + stWas + " → " + p.Stamina + "/" + _battle.StaminaCap);
            }
            HandFx handNow = GameBridge.HandOfSlots(GearWindow.UtilityItems(), Cfg);
            if (!HandFx.Same(handNow, p.UtilityHand))
            {
                p.UtilityHand = handNow;
                changed = true;
                ProbeLog.Line("[装备] 战斗中辅助格机械手变了：" + (handNow == null ? "无" : "近战命中 " + handNow.Hit + "，每下减伤 " + handNow.Cut + "，刀刃 " + handNow.BladeDmg));
            }
            if (p.UtilityLight && !light)
            {
                p.UtilityLight = false;
                changed = true;
                ProbeLog.Line("[装备] 战斗中手电拿出了辅助格：这间房里不能再晃眼");
            }
            if (p.UtilityCrowbar && !crowbar)
            {
                p.UtilityCrowbar = false;
                changed = true;
                ProbeLog.Line("[装备] 战斗中撬棍拿出了辅助格：手上没有撬棍时不能再推撞");
            }
            string had = p.UtilityBlade != null ? p.UtilityBlade.Id : null, now = blade != null ? blade.Id : null;
            if (had != null && had != now)
            {

                p.UtilityBlade = now != null ? blade : null;
                changed = true;
                ProbeLog.Line("[装备] 战斗中辅助格的刀变了：" + had + " → " + (now ?? "无"));
                if (p.UtilityBlade == null && p.Retaliating && p.CounterHand == Abilities.SlotHand)
                {
                    p.Retaliating = false;
                    p.CounterHand = -1;
                    ProbeLog.Line("[装备] 正在用辅助格里那把刀还击，刀拿走了：还击取消");
                }
            }
            if (toolbox != p.Toolbox || traps != p.Traps) changed = true;
            return changed;
        }



        private static GameItem[] _armorItems = new GameItem[0];
        private static int[] _armorBefore = new int[0];
        private static bool _headscarfWorn;



        private static GameItem[] _utilArmorItems = new GameItem[0];
        private static int[] _utilArmorBefore = new int[0];


        private static void ReadUtilArmor()
        {
            var items = new List<GameItem>();
            foreach (GameItem it in GearWindow.UtilityItems()) if (it != null && it.identifier == GearWindow.ArmorId) items.Add(it);
            _utilArmorItems = items.ToArray();
            _utilArmorBefore = new int[_utilArmorItems.Length];
            for (int i = 0; i < _utilArmorItems.Length; i++) _utilArmorBefore[i] = GameBridge.ArmorNow(_utilArmorItems[i], Cfg);
            int was = _state.UtilArmor;
            _state.UtilArmor = _utilArmorItems.Length;
            _state.UtilArmorPieces = _utilArmorItems.Length == 0 ? null : (int[])_utilArmorBefore.Clone();
            _state.ArmorWeight = ArmorWeight.None;
            if (was != _state.UtilArmor)
                ProbeLog.Line("[装备] 辅助格里的衬垫 " + _state.UtilArmor + " 件（各件耐久 " + (_utilArmorBefore.Length > 0 ? string.Join("、", Array.ConvertAll(_utilArmorBefore, x => x.ToString())) : "无") + "），按重甲算");
        }


        private static void WriteUtilArmor()
        {
            if (_utilArmorItems.Length == 0 || _state == null || _state.UtilArmorPieces == null || _state.UtilArmorPieces.Length != _utilArmorBefore.Length) return;
            var log = new List<string>();
            for (int i = 0; i < _utilArmorItems.Length; i++)
            {
                GameItem item = _utilArmorItems[i];
                if (item == null) continue;
                int max = GameBridge.ArmorMax(item, Cfg);
                int per = ArmorWear.PerUnitAfter(_state.UtilArmorPieces[i], 1, Math.Max(1, item.unitCount), _utilArmorBefore[i], max);
                if (per != _utilArmorBefore[i] || per != GameBridge.ArmorNow(item, Cfg))
                {
                    GameBridge.SetArmorNow(item, per);
                    log.Add("第 " + (i + 1) + " 件 " + _utilArmorBefore[i] + " → " + per + "（读回 " + GameBridge.ArmorNow(item, Cfg) + "）");
                }
                _utilArmorBefore[i] = per;
            }
            if (log.Count > 0) ProbeLog.Line("[装备] 辅助格衬垫耐久写回：" + string.Join("；", log.ToArray()));
            _state.UtilArmorPieces = (int[])_utilArmorBefore.Clone();
        }


        private static void ReadArmor(int layers)
        {
            List<GameItem> items = layers > 0 ? GearWindow.ArmorItems() : new List<GameItem>();
            if (items.Count > layers) items.RemoveRange(layers, items.Count - layers);
            int was = _state.Armor, wasDur = _state.ArmorDur;
            _state.Armor = items.Count;
            _state.ArmorWeight = ArmorWeight.None;
            _armorItems = items.ToArray();
            _headscarfWorn = GearWindow.HeadscarfIn() != null;
            _armorBefore = new int[_armorItems.Length];
            var each = new List<string>();
            int fullSum = 0;
            if (_armorItems.Length == 0) { _state.ArmorDur = -1; _state.ArmorDurPerLayer = 0; _state.ArmorPieceMax = null; _state.ArmorPieceFixable = null; _state.ArmorPieceReinforced = null; }
            else
            {


                int pool = 0;
                var maxes = new int[_armorItems.Length];
                var fixable = new bool[_armorItems.Length];
                var reinforced = new bool[_armorItems.Length];
                for (int i = 0; i < _armorItems.Length; i++)
                {
                    _armorBefore[i] = GameBridge.ArmorNow(_armorItems[i], Cfg);
                    maxes[i] = GameBridge.ArmorMax(_armorItems[i], Cfg);
                    fixable[i] = _armorItems[i].identifier == GearWindow.ArmorId;
                    reinforced[i] = OreUse.IsReinforced(_armorItems[i]);
                    fullSum += maxes[i];
                    pool += ArmorWear.PoolOf(_armorBefore[i], 1);
                    each.Add(_armorBefore[i] + "/" + maxes[i]);
                }
                _state.ArmorDurPerLayer = Cfg.ArmorDurPerLayer;
                _state.ArmorPieceMax = maxes;
                _state.ArmorPieceFixable = fixable;
                _state.ArmorPieceReinforced = Battle.AnyReinforced(reinforced) ? reinforced : null;
                _state.ArmorDur = pool;
            }

            _state.ArmorPieces = _armorItems.Length == 0 ? null : (int[])_armorBefore.Clone();
            if (was != _state.Armor || wasDur != _state.ArmorDur)
                ProbeLog.Line("[装备] 护甲 " + _state.Armor + " 层，耐久 " + Math.Max(0, _state.ArmorDur) + "/" + fullSum
                    + "（各件 " + (each.Count > 0 ? string.Join("、", each.ToArray()) : "无") + "）");
        }





        internal static void RereadArmorBetweenRooms(string why)
        {
            if (!Active || _state == null || Fighting) return;
            int layers = Math.Min(GearWindow.MaxArmorLayers, GearWindow.ArmorItems().Count);
            ReadArmor(layers);
            ProbeLog.Line("[装备] " + why + "：护甲格重读，耐久 " + _state.ArmorDur + "（各件 " + (_state.ArmorPieces != null ? string.Join("、", Array.ConvertAll(_state.ArmorPieces, x => x.ToString())) : "无") + "）");

            ModHelper.Delay(NightRunMod.Id, 0.05f, () => { if (Active && _route != null && _battle == null && RouteView.IsOpen) ProbeLog.Try("修衬垫后重画路线图", ShowRoute); });
        }


        private static void WriteArmor()
        {
            if (_armorItems.Length == 0 || _state == null || _state.ArmorDur < 0 || _state.Armor <= 0) return;

            int[] after = _state.ArmorPieces != null && _state.ArmorPieces.Length == _armorBefore.Length
                ? (int[])_state.ArmorPieces.Clone() : ArmorWear.SplitBack(_state.ArmorDur, _armorBefore);
            int pool = 0;
            var log = new List<string>();
            for (int i = 0; i < _armorItems.Length; i++)
            {
                GameItem item = _armorItems[i];
                if (item == null) continue;
                int max = GameBridge.ArmorMax(item, Cfg);

                int per = ArmorWear.PerUnitAfter(after[i], 1, Math.Max(1, item.unitCount), _armorBefore[i], max);
                if (per != _armorBefore[i] || per != GameBridge.ArmorNow(item, Cfg))
                {
                    GameBridge.SetArmorNow(item, per);
                    log.Add("第 " + (i + 1) + " 件 " + _armorBefore[i] + " → " + per + "（读回 " + GameBridge.ArmorNow(item, Cfg) + "）");
                }
                _armorBefore[i] = per;
                pool += ArmorWear.PoolOf(per, 1);
            }
            if (log.Count > 0)
                ProbeLog.Line("[装备] 护甲耐久写回：" + string.Join("；", log.ToArray()) + "（" + _state.Armor + " 层合起来剩 " + _state.ArmorDur + "）");

            _state.ArmorDur = pool;
            _state.ArmorPieces = (int[])_armorBefore.Clone();
        }





        public static void GearHint(string hint)
        {
            Toast.Bad(hint);
        }


        public static bool Fighting { get { return _battle != null && !_battle.IsOver; } }


        public static bool GearOpenInRoom { get { return Fighting && _battle.CanPutOnGear; } }

        private static void CycleHandOld(int hand)
        {
            int cur = hand == 0 ? _carried.Left : _carried.Right;
            int other = hand == 0 ? _carried.Right : _carried.Left;
            int n = _carried.Options.Count, next = cur;
            for (int i = 0; i <= n; i++)
            {
                next = next + 1 >= n ? -1 : next + 1;
                if (next == -1 || next != other) break;
            }
            if (hand == 0) _carried.Left = next; else _carried.Right = next;
            _carried.ApplyHands(_state);
            string now = next < 0 ? Loc.T("nightrun.run.empty_hand") : _carried.Options[next].Name;
            _note = hand == 0 ? Loc.T("nightrun.run.left_changed", now) : Loc.T("nightrun.run.right_changed", now);
            ProbeLog.Line("[装备] " + _note);
            ShowRoute();
        }
    }
}
