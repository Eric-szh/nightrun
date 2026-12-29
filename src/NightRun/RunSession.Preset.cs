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


        private const string PresetKey = "loadout";


        private static string ReadPreset()
        {
            return ModHelper.GetModData(NightRunMod.Id, PresetKey, "") ?? "";
        }

        private static void WritePreset(string preset)
        {
            ModHelper.SetModData(NightRunMod.Id, PresetKey, preset);
        }






        private static void PrunePulled(string why)
        {
            int n = _trip.Pulled.RemoveAll(it => it == null || ItemPlaces.Is(PlaceRules.PresetDone, it));
            if (n > 0) ProbeLog.Line("[预设] " + why + "：已拿到身上的 " + n + " 件不再记着（之后扔到地上照原版丢掉）");
        }









        private static void BoardExtras(BoardSide side)
        {
            var ins = new BoardBlock(Loc.T("nightrun.run.insurance"));
            ProbeLog.Try("保险", () => InsurancePanel(ins));

            ins.Add(BoardItem.Pair(Loc.T("nightrun.run.shelf_open"), OpenShelf, Loc.T("nightrun.run.shelf_open_tip"),
                Loc.T("nightrun.look.open"), OpenLook, Loc.T("nightrun.look.open_tip")));
            side.Blocks.Add(ins);
            var preset = new BoardBlock(Loc.T("nightrun.run.preset_label"));
            ProbeLog.Try("装备预设", () => PresetPanel(preset));
            if (_trip.PresetNote != "") preset.Add(BoardItem.Text(_trip.PresetNote, Ui.Dim));
            side.Blocks.Add(preset);
            List<HandOption> guns = CarriedGuns();
            while (guns.Count > 0 && guns.Count < DevCarePad) guns.Add(guns[0]);
            if (guns.Count > 0)
                side.Blocks.Add(new BoardBlock(Loc.T("nightrun.run.care_title")).Add(BoardItem.Paged(guns.Count, (p, x, y, w, from, take, tip, bw, bh) => CareSection(p, x, y, w, guns, ShowBoard, "目标板", tip, bw, bh, false, from, take))));
            else StartCareWatch("目标板", () => true, false, ShowBoard);
            ProbeLog.Try("未携带", () => MissingBlock(side));
            if (_challengeNote != "") side.Note(_challengeNote, Ui.Bad);
            ProbeLog.Try("出门前吃喝", () => BoardNeeds(side));
        }






        private static void BoardNeeds(BoardSide side)
        {
            bool on = NeedsOn(TargetBoard.Selected);
            side.Note(_trip.BoardNeedsNote, Ui.Warn);
            if (_state == null || _state.Needs == null) return;
            if (!on) { side.Note(Loc.T("nightrun.run.board_needs_off"), Ui.Dim); return; }
            if (_trip.BoardNeedsNote == "") return;
            string state = NeedsStateText(_state.Needs);
            if (state != null) side.Note(state, Ui.Bad);
        }


        public static string DevBoardNeeds()
        {
            LocationCard card = TargetBoard.Selected;
            bool on = NeedsOn(card);
            Rules.Needs n = _state != null && _state.Needs != null ? _state.Needs : Rules.Needs.Start(Cfg);
            return (card != null ? card.Name + " 档 " + card.Tier : "没选") + "：" + (on ? "饱食 " + n.Fed + "　水分 " + n.Water + "　状态 " + (NeedsStateText(n) ?? "正常") : "无需") + "；提示 '" + _trip.BoardNeedsNote + "'";
        }


        public static bool DevBoardSelect(string id)
        {
            if (!TargetBoard.DevSelect(id)) return false;
            _trip.BoardNeedsNote = "";
            ShowBoard();
            return true;
        }


        private static void PresetPanel(BoardBlock block)
        {
            List<GameBridge.PresetEntry> want = GameBridge.DecodeEntries(ReadPreset());
            if (want.Count == 0)
            {
                block.Add(BoardItem.Row(Loc.T("nightrun.run.preset_none"), "", Ui.Dim));
                return;
            }
            int total = want.Count, lack = GameBridge.StillNeeded(want).Count;
            block.Add(BoardItem.Row(lack == 0 ? Loc.TN("nightrun.run.preset_all", total, total) : Loc.TN("nightrun.run.preset_lack", total, total, lack), "", lack == 0 ? Ui.Good : Ui.White));
            if (lack > 0)
                {
                BoardItem pull = BoardItem.Btn(Loc.T("nightrun.run.preset_pull"), PullPreset, Loc.T("nightrun.run.preset_pull_tip"));
                pull.TipLeft = true;
                block.Add(pull);
            }
        }





        private static void PullPreset()
        {
            if (_route != null) return;
            List<GameBridge.PresetEntry> want = GameBridge.DecodeEntries(ReadPreset());
            var notFound = new List<string>();
            var noRoom = new List<string>();
            int got = 0;
            ProbeLog.Try("按预设补齐", () => got = GameBridge.PullLoadout(want, notFound, noRoom));
            ProbeLog.Try("登记补齐来的", () => SyncShelfCarried("补齐装备"));
            string note = got > 0 ? Loc.TN("nightrun.run.preset_got", got, got) : "";
            if (noRoom.Count > 0) note += (note != "" ? "\n" : "") + Loc.T("nightrun.run.preset_full", string.Join("、", noRoom.ToArray()));
            if (notFound.Count > 0) note += (note != "" ? "\n" : "") + Loc.T("nightrun.run.preset_short", string.Join("、", notFound.ToArray()));
            if (note == "") note = Loc.T("nightrun.run.preset_nothing");
            _trip.PresetNote = note;
            ShowBoard();
            ProbeLog.Flush();
        }


        internal static string DevPullPreset(string preset)
        {
            WritePreset(preset);
            _trip.PresetNote = "";
            PullPreset();
            return _trip.PresetNote;
        }


        internal static void DevShowPreset(string preset)
        {
            WritePreset(preset);
            _trip.PresetNote = "";
            ShowBoard();
        }


        internal static int DevStateAmmo(int key)
        {
            int n;
            return _state != null && _state.Ammo != null && _state.Ammo.TryGetValue(key, out n) ? n : 0;
        }


        internal static int DevPresetLack() { return GameBridge.StillNeeded(GameBridge.DecodeEntries(ReadPreset())).Count; }



        internal static void OpenLook()
        {
            if (_route != null || !Active || StoreShelf.IsOpen || LookWindow.IsOpen) return;
            if (!LookWindow.Open(() => { if (Active && _route == null) { TargetBoard.SetShown(true); ShowBoard(); } ProbeLog.Flush(); })) return;
            TargetBoard.SetShown(false);
            ProbeLog.Flush();
        }


        internal static GameItem HandItem(int hand)
        {
            if (!Active || _carried == null) return null;
            int idx = hand == 0 ? _carried.Left : hand == 1 ? _carried.Right : -1;
            return idx >= 0 && idx < _carried.Options.Count ? _carried.Options[idx].Item : null;
        }


        internal static string HandLook(HeldItem h)
        {
            return GunLooks.Ask(GunBook.For(Config), null, h, h.Weapon != null ? FireModes.Of(h.Weapon.ModeNow) : null);
        }


        internal static HeldItem[] HandsHeld()
        {
            var h = new HeldItem[2];
            if (!Active || _carried == null) return h;
            for (int i = 0; i < 2; i++)
            {
                int idx = i == 0 ? _carried.Left : _carried.Right;
                if (idx >= 0 && idx < _carried.Options.Count) h[i] = _carried.Options[idx].Held;
            }
            return h;
        }

        internal static void OpenShelf()
        {
            if (_route != null || !Active || StoreShelf.IsOpen || LookWindow.IsOpen) return;
            if (!StoreShelf.Open(() => CloseShelf("点了关闭库存", true))) return;
            TargetBoard.SetShown(false);
            ProbeLog.Flush();
        }






        private static void CloseShelf(string why, bool redraw)
        {
            if (!StoreShelf.IsOpen) return;
            StoreShelf.Close(why);
            ProbeLog.Try("登记库存来的", () => SyncShelfCarried(why));
            if (redraw && Active && _route == null) { TargetBoard.SetShown(true); ShowBoard(); }
            ProbeLog.Flush();
        }






        internal static int RegisterForHand(GameItem item)
        {
            if (item == null || _carried == null || _state == null) return -1;
            GameBridge.RegisterHandLoot(_carried, _state, item, Cfg, true);
            _carried.Book.CopyToRoom(false);
            return _carried.OptionOf(item);
        }

        private static void ShowBoard()
        {
            TargetBoard.SideKey = MissingKey;
            TargetBoard.Show(Cfg, OpenPack, BoardExtras, SkipTonight);
            if (StoreShelf.IsOpen || LookWindow.IsOpen) TargetBoard.SetShown(false);
        }







        private static void SkipTonight()
        {
            if (HeadingHome) return;
            ProbeLog.Line("[目标板] 今晚不去了");
            CloseShelf("今晚不外出", false);



            ProbeLog.Try("清扫库存来的东西", () => StoreShelf.SweepToStore(true));
            ProbeLog.Try("库存来的登记收尾", () => SyncShelfCarried("今晚不外出"));
            ProbeLog.Try("送回没带走的预设物品", () => HomeSteps.Only(HomeStep.BackStrays));

            bool tq = false;
            ProbeLog.Try("交通配额：退还", () => tq = CompatTransitQuota.RefundSkip());
            _refundTonight = true;
            _refundByQuota = tq;
            TargetBoard.SetShown(true);
            ShowBoard();
            ProbeLog.Flush();
            ModHelper.ReturnFromAfterhour(true);
        }


        private static bool HeadingHome
        {
            get { return _refundTonight && MapUIManager.Instance != null && MapUIManager.Instance.IsInTransit; }
        }
    }
}
