#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        internal static bool DevSpareHas(GameItem x) { return _carried != null && x != null && _carried.Book.Spare.Contains(x); }


        internal static int DevItemsNow(ItemKind kind) { return _battle != null ? _battle.Player.Items[(int)kind] : _state != null ? _state.Items[(int)kind] : 0; }


        internal static void DevCameWith(GameItem x, GameItem host = null) { if (x != null) _loot.CameWith(new[] { x }, host); }


        internal static long DevStolenWorth(GameItem x) { return StolenWorth(x); }


        internal static bool DevOwnStack(GameItem x, bool box) { return x != null && YoursInWindow(x, box); }


        internal static List<KeyValuePair<string, string>> DevBookNow(Func<GameItem, string> name)
        {
            var l = new List<KeyValuePair<string, string>>();
            Action<string, string> add = (k, v) => l.Add(new KeyValuePair<string, string>(k, v));
            Func<IEnumerable<GameItem>, string> list = items => string.Join(",", items.Select(name).ToArray());
            Func<IEnumerable<GameItem>, string> set = items => string.Join(",", items.Select(name).OrderBy(x => x, StringComparer.Ordinal).ToArray());
            Carried c = _carried;
            if (c == null) add("带着的", "没有");
            else
            {
                add("登记的消耗品", string.Join("；", c.Book.Kinds.Where(x => c.Book.Of(x).Count > 0).OrderBy(x => (int)x).Select(x => x + "=" + list(c.Book.Of(x))).ToArray()));
                add("登记的备弹", string.Join("；", c.Book.AmmoKeyList.Where(x => c.Book.OfRounds(x).Count > 0).OrderBy(x => x).Select(x => x + "=" + list(c.Book.OfRounds(x))).ToArray()));
                add("出发时", DevBookItems(c.Book.ItemsAtStart) + "/" + DevBookAmmo(c.Book.AmmoAtStart));
                add("弹的编号", string.Join(",", c.Book.AmmoIds.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value).ToArray()));
                add("备用电池", list(c.Book.Spare));
                add("离开过的电池", set(c.Book.DevAway));
                add("能拿的", string.Join("；", c.Options.Select(o => name(o.Item) + " 余" + (o.Held != null ? o.Held.Loaded : -1) + (o.CellItem != null ? " 电池" + name(o.CellItem) + " 记" + o.CellShots : "")).ToArray()));
                add("两手", c.Left + "/" + c.Right);
            }
            if (_state == null) add("房间之间", "没有");
            else add("房间之间", DevBookItems(_state.Items) + "/" + DevBookAmmo(_state.Ammo) + "/" + DevBookCells(_state.Cells) + "/" + DevBookHand(_state.Left) + "/" + DevBookHand(_state.Right));
            if (_battle == null) add("这间房", "不在房里");
            else
            {
                Unit p = _battle.Player;
                add("这间房", DevBookItems(p.Items) + "/" + DevBookAmmo(p.Ammo) + "/" + DevBookCells(p.Cells) + "/" + DevBookHand(p.Hands[0]) + "/" + DevBookHand(p.Hands[1]));
            }
            add("货", list(_loot.All));
            add("跟着货来", list(_loot.With));
            add("箱子存份", string.Join("；", _loot.Deposits.Select(x => name(x.Key) + "×" + x.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray()));
            add("盗窃", _loot.Stolen + "/热 " + _loot.Hot + "/" + string.Join("；", _loot.Thefts.Select(x => name(x.Key) + " " + x.Value.Worth + "+" + x.Value.Hot).OrderBy(x => x, StringComparer.Ordinal).ToArray()));
            add("开着的箱子", _lootBox + "/" + (TheftHere ? "偷" : "不偷"));
            add("被夺走",set(TakenItems.Book.Items()) + "/本来是货 " + set(TakenItems.Book.LootItems()) + "/缴获里是自己的 " + set(RoomCapture.Own));
            add("库存来的", set(StoreShelf.RestrictedNow()) + "/补登过 " + set(_shelfRegistered) + "/预设 " + list(_trip.Pulled));
            add("销毁格里面的", list(_trashInner));
            add("别房地上", list(RoomGround.Rooms.All()));
            return l;
        }





        internal static bool DevLooseHold;


        internal static int DevLooseRuns;

        internal static void DevLooseTick() { if (Active && _carried != null) LooseOnce(); }


        internal static string DevBartered(int unitId) { return OnBartered(unitId); }

        private static string DevBookItems(IReadOnlyList<int> n) { return string.Join(",", Enumerable.Range(0, n.Count).Where(i => n[i] != 0).Select(i => (ItemKind)i + ":" + n[i]).ToArray()); }
        private static string DevBookAmmo(IReadOnlyDictionary<int, int> a) { return a == null ? "空表" : string.Join(",", a.Where(x => x.Value != 0).OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value).ToArray()); }
        private static string DevBookCells(List<CellCharge> l) { return l == null ? "不建" : string.Join(",", l.Select(x => x + " " + x.Energy).ToArray()); }
        private static string DevBookHand(HeldItem h) { return h == null || h.Weapon == null ? "空" : h.Weapon.Id + " " + h.Loaded + "/" + h.Cap; }
    }
}
#endif
