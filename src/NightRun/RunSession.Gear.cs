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
            RunDifficulty diff = InsureDifficulty();
            if (_trip.Insured)
            {
                int est = 0;
                ProbeLog.Try("估保费", () => est = Economy.DifficultyFee(Aftermath.Fee(Cfg), diff, Cfg));
                block.Add(BoardItem.Row(Loc.T("nightrun.run.this_run"), Loc.T("nightrun.run.insured"), Ui.Good));
                BoardItem fee0 = BoardItem.Row(Loc.T("nightrun.run.ins_fee"), Loc.T("nightrun.run.credits", est));
                fee0.Note = Loc.T("nightrun.run.ins_kept_note");
                block.Add(fee0);
                block.Add(BoardItem.Text(Loc.T("nightrun.run.ins_depart_note"), Ui.Dim));
                if (!Aftermath.CanPay(est)) block.Add(BoardItem.Text(Loc.T("nightrun.run.ins_no_money"), Ui.Bad));
                block.Add(BoardItem.Btn(Loc.T("nightrun.run.ins_cancel"), CancelInsurance, null, true));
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


        private static void BuyInsurance()
        {
            if (_trip.Insured || _route != null) return;
            if (TargetBoard.Selected != null && Challenge.InsuranceBlocked(ChallengeKeysFor(TargetBoard.Selected))) return;
            int fee = Economy.DifficultyFee(Aftermath.Fee(Cfg), InsureDifficulty(), Cfg);
            if (!Aftermath.CanPay(fee)) return;
            _trip.Insured = true;
            _trip.FeePaid = 0;
            _challengeNote = "";
            ProbeLog.Line("[保险] 勾上投保，估保费 " + fee + "（出发时按实际带的东西扣）");
            ShowBoard();
        }

        private static void CancelInsurance()
        {
            if (!_trip.Insured || _route != null) return;
            _trip.Insured = false;
            _trip.FeePaid = 0;
            _challengeNote = "";
            ProbeLog.Line("[保险] 取消投保");
            ShowBoard();
        }





        private static bool PayInsuranceAtDeparture(LocationCard card)
        {
            if (!_trip.Insured) return true;
            int fee = Economy.DifficultyFee(Aftermath.Fee(Cfg), Challenge.DifficultyOf(ChallengeKeysFor(card)), Cfg);
            if (!Aftermath.PayFee(fee))
            {
                int cash = PlayerStore.Instance != null ? PlayerStore.Instance.GetCash() : 0;
                _challengeNote = Loc.T("nightrun.run.ins_depart_short", fee, Math.Max(0, fee - cash));
                ProbeLog.Line("[保险] 出发时付不起保费 " + fee + "（现金 " + cash + "），不出发");
                ShowBoard();
                ProbeLog.Flush();
                return false;
            }
            _trip.FeePaid = fee;
            return true;
        }

        private static string HandLabel(int index)
        {
            if (index < 0) return Loc.T("nightrun.run.empty_hand");
            HandOption o = _carried.Options[index];
            return o.Name + "\n<color=#9A938C>" + GameBridge.HandDetail(o) + "</color>";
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

                if (fighting && was[h] >= 0 && _battle.Hero.Hands[h] != null)
                {
                    HandOption off = _carried.Options[was[h]];
                    off.Held = _battle.Hero.Hands[h];
                    ProbeLog.Try("吃电池的武器换下手：电落账", () => GameBridge.SettleCell(off, Cfg));
                }
                if (h == 0) _carried.Left = now[h]; else _carried.Right = now[h];
                ProbeLog.Line("[装备] " + (h == 0 ? "左手" : "右手") + " → " + (now[h] < 0 ? "空" : _carried.Options[now[h]].Name));

                if (fighting && now[h] >= 0)
                {
                    HandOption on = _carried.Options[now[h]];
                    ProbeLog.Try("战斗中重读武器的电池", () => { if (GameBridge.RereadCellsInBattle(_carried, on, CellRules.HandTaken) >= 0) _carried.Book.CopyToRoom(false); });
                }
                if (fighting) BattleView.Equip(h, now[h] < 0 ? null : _carried.Options[now[h]].Held);
            }
            _carried.ApplyHands(_state);
            if (!fighting) ReadArmor();

            if (!fighting) ReadUtility("房间之间");
            else if (RecUtilityChanged())
            {
                PlayScreen.Outside(OutsidePart.Armor);
                ProbeLog.Line("[装备] 战斗中辅助格变了：手电 " + _battle.Hero.UtilityLight + "，刀 " + (_battle.Hero.UtilityBlade != null ? _battle.Hero.UtilityBlade.Id : "无"));
            }

            if (fighting && RecPutOn()) ProbeLog.Line("[装备] 清场后装上：护甲 " + (_battle.Hero.Kit != null ? _battle.Hero.Kit.Pieces.Length : 0) + " 件、耐久 " + Battle.ArmorDurOf(_battle.Hero) + "/" + Battle.ArmorMaxOf(_battle.Hero));
            if (fighting) BattleView.Reopen();


            else if (Active && _route != null && _battle == null) ShowRouteSoon();
            ProbeLog.Flush();
        }


        private static void ShowRouteSoon() { if (RouteView.IsOpen) RoomCapture.RedrawRouteForCapture(); else ShowRoute(); }






        private static void ReadUtility(string when)
        {
            if (_state == null) return;
            ProbeLog.Try("友方物品：" + when, () => { AllyGear.Push(when); AllyGear.Pull(when); });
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
                    BookOut(it, BookRules.UtilityAmmo);
                }
                else if (fx.UseFromSlot && !GameBridge.IsRegistered(_carried, it))
                {
                    _carried.Book.Enter(new List<GameItem> { it }, BookRules.UtilityEat);
                    if (StoreShelf.IsFromShelf(it)) _shelfRegistered.Add(it);
                }
            }
            var gone = new List<GameItem>();
            foreach (GameItem it in _utilPrev) if (it != null && !now.Contains(it) && UtilityDefs.Fx(GameBridge.PassiveOfItem(it)).NotAmmoInSlot) gone.Add(it);



            if (gone.Count > 0) Drugs.Later(() => { BookIn(gone, BookRules.UtilityOut); BattleView.RefreshAfterMenuClose(); });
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
            Unit p = _battle.Hero;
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

        internal static int SumDur(ArmorPiece[] worn)
        {
            int s = 0;
            if (worn != null) foreach (ArmorPiece p in worn) s += Math.Max(0, p.Dur);
            return s;
        }


        private static void ReadArmor()
        {
            int wasN = _state.Worn != null ? _state.Worn.Length : 0, wasDur = SumDur(_state.Worn);
            var items = new List<GameItem>();
            var pieces = new List<ArmorPiece>();
            foreach (GameItem it in GearWindow.ArmorPieceItems())
            {
                ArmorPiece p = GameBridge.PieceOf(it, Cfg);
                if (p == null) continue;
                items.Add(it);
                pieces.Add(p);
            }
            _armorItems = items.ToArray();
            _trip.HeadscarfWorn = GearWindow.HeadscarfIn() != null;
            _armorBefore = new int[_armorItems.Length];
            var each = new List<string>();
            for (int i = 0; i < pieces.Count; i++)
            {
                _armorBefore[i] = pieces[i].Dur;
                each.Add(pieces[i].Id + " " + pieces[i].Dur + "/" + pieces[i].Max);
            }
            _state.Worn = pieces.Count == 0 ? null : pieces.ToArray();
            _state.ArmorWeight = ArmorWeight.None;
            if (wasN != pieces.Count || wasDur != SumDur(_state.Worn))
                ProbeLog.Line("[装备] 护甲 " + pieces.Count + " 件，耐久 " + SumDur(_state.Worn) + "（各件 " + (each.Count > 0 ? string.Join("；", each.ToArray()) : "无") + "）");
        }





        internal static void RereadArmorBetweenRooms(string why)
        {
            if (!Active || _state == null || Fighting) return;
            ReadArmor();
            ProbeLog.Line("[装备] " + why + "：护甲格重读，耐久 " + SumDur(_state.Worn) + "（各件 " + string.Join("、", Array.ConvertAll(_armorBefore, x => x.ToString())) + "）");

            ModHelper.Delay(NightRunMod.Id, 0.05f, () => { if (Active && _route != null && _battle == null && RouteView.IsOpen) ProbeLog.Try("修衬垫后重画路线图", ShowRoute); });
        }


        private static void WriteArmor()
        {
            if (_armorItems.Length == 0 || _state == null || _state.Worn == null || _state.Worn.Length != _armorItems.Length) return;
            var log = new List<string>();
            for (int i = 0; i < _armorItems.Length; i++)
            {
                GameItem item = _armorItems[i];
                if (item == null) continue;
                int dur = Math.Max(0, Math.Min(GameBridge.ArmorMax(item, Cfg), _state.Worn[i].Dur));
                if (dur != _armorBefore[i] || dur != GameBridge.ArmorNow(item, Cfg))
                {
                    GameBridge.SetArmorNow(item, dur);
                    log.Add(item.identifier + " " + _armorBefore[i] + " → " + dur + "（读回 " + GameBridge.ArmorNow(item, Cfg) + "）");
                }
                _armorBefore[i] = dur;
            }
            if (log.Count > 0) ProbeLog.Line("[装备] 护甲耐久写回：" + string.Join("；", log.ToArray()));
        }





        public static void GearHint(string hint)
        {
            Toast.Bad(hint);
        }


        public static bool Fighting { get { return _battle != null && !_battle.IsOver; } }

        internal static bool FoesThinking { get { return _battle != null && !_battle.IsOver && _battle.FoesThinking(); } }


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
