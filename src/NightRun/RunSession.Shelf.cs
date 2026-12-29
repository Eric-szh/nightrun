using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        private static readonly HashSet<GameItem> _shelfRegistered = new HashSet<GameItem>();






        private static void SyncShelfCarried(string why)
        {
            if (_carried == null || _state == null) return;
            var now = new HashSet<GameItem>();
            foreach (GameItem it in StoreShelf.RestrictedNow()) if (ItemPlaces.Is(PlaceRules.ShelfIn, it) || EatenFromSlot(it)) now.Add(it);
            int off = 0;
            foreach (GameItem it in new List<GameItem>(_shelfRegistered))
            {
                if (it != null && now.Contains(it)) continue;
                GameItem x = it;
                if (x != null)
                    ProbeLog.Try("撤销库存来的登记", () => BookOut(x, BookRules.ShelfBack));
                _shelfRegistered.Remove(it);
                off++;
            }
            var add = new List<GameItem>();
            foreach (GameItem it in now) if (!_shelfRegistered.Contains(it)) add.Add(it);
            if (add.Count > 0) { BookIn(add, BookRules.ShelfTaken); foreach (GameItem it in add) _shelfRegistered.Add(it); }
            if (add.Count > 0 || off > 0) ProbeLog.Line("[库存] " + why + "：库存来的放在背包口袋里的新登记 " + add.Count + " 件、撤掉 " + off + " 件（共 " + _shelfRegistered.Count + " 件）");
            ProbeLog.Try("补登身上没登记的吃喝", () => RegisterLoose(why));
        }


        private static bool EatenFromSlot(GameItem it)
        {
            return UtilityDefs.Fx(GameBridge.PassiveOfItem(it)).UseFromSlot && GearWindow.UtilityItems().Contains(it);
        }


        internal static void DevSyncShelfCarried(string why) { SyncShelfCarried(why); }











        private static void RegisterLoose(string why)
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (_carried == null || _state == null || store == null) return;
            ProbeLog.Try("弹壳接双击", GameBridge.HookCasings);
            DropPouredRations();
            var loose = new List<GameItem>();
            PlaceQuery<GameItem> ask = ItemPlaces.Ask(PlaceRules.LooseNow);
            foreach (GameItem it in ask.Gather())
            {
                if (HeldInRoom(it)) continue;
                GameBridge.HookGift(it);
                if (StoreShelf.IsFromShelf(it) || _shelfRegistered.Contains(it) || GameBridge.IsRegistered(_carried, it)) continue;
                if (GameBridge.Countable(it) && ask.Is(it)) loose.Add(it);
            }
            if (loose.Count == 0) { _lastLooseLine = ""; return; }
            var names = new List<string>();
            foreach (GameItem it in loose) names.Add(it.identifier);

            string looseLine = loose.Count + "：" + string.Join("、", names.ToArray());
            if (looseLine != _lastLooseLine)
            {
                _lastLooseLine = looseLine;
                ProbeLog.Line("[装备] " + why + "：身上有 " + loose.Count + " 件消耗品没登记（灌满的瓶子、合成的东西、打开盒子露出来的子弹），补登：" + string.Join("、", names.ToArray()));
            }
            BookIn(loose, BookRules.Loose);
        }

        private static string _lastLooseLine = "";






        private static void MissingBlock(BoardSide side)
        {
            List<string> lines = GameBridge.MissingKit(NeedsOn(TargetBoard.Selected), BringOf(TargetBoard.Selected));
            _devMissing = string.Join("｜", lines.ToArray());
            if (lines.Count == 0) return;
            var block = new BoardBlock(Loc.T("nightrun.board.missing_title"));
            foreach (string l in lines) block.Add(BoardItem.Row(l, ""));
            side.Blocks.Add(block);
        }


        internal static string MissingKey()
        {
            if (!Active || _route != null || _carried == null) return null;
            string s = null;
            ProbeLog.Try("看未携带", () => s = string.Join("｜", GameBridge.MissingKit(NeedsOn(TargetBoard.Selected), BringOf(TargetBoard.Selected)).ToArray()));
            return s;
        }


        private static SiteBring BringOf(LocationCard card) { return card != null ? Sites.Find(card.Id).Bring : null; }

        private static string _devMissing = "";

        internal static string DevMissing { get { return _devMissing; } }


        private static void FinishShelfCarried(string why)
        {
            if (_carried != null && _state != null)
                foreach (GameItem it in new List<GameItem>(_shelfRegistered))
                {
                    if (ItemPlaces.Is(PlaceRules.ShelfKeep, it)) continue;
                    GameItem x = it;
                    if (x != null)
                        ProbeLog.Try("撤销库存来的登记", () => BookOut(x, BookRules.ShelfBack));
                    ProbeLog.Line("[库存] " + why + "：" + (x != null ? x.identifier : "?") + " 不在身上了，撤掉登记");
                }
            _shelfRegistered.Clear();
        }
    }
}
