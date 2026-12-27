using System.Linq;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{













    internal static partial class RunSession
    {




        internal static GameItem LightTakenBack
        {
            get
            {
                GameItem it = TakenItems.LightTaken;
                if (it == null || !LightLocked || it.parentInventory == null || !GeneralHelper.IsItemOwned(it)) return null;
                return GroundStashedAll().Contains(it) ? null : it;
            }
        }


        internal static bool DevLightDisarm(int hand)
        {
            GameItem item = GearWindow.ItemIn(hand);
            if (item == null || _carried == null) return false;
            if (hand == 0) _carried.Left = -1; else _carried.Right = -1;
            _carried.ApplyHands(_state);
            if (!GearWindow.TakeFromHand(hand, item)) return false;
            TakenItems.NoteLight(item);
            return true;
        }


        internal static string DevLightDisarmCmd(string what, out bool ok)
        {
            GameItem light = TakenItems.LightTaken;
            if (what == "back")
            {
                ok = light != null && light.parentInventory == null;
                if (ok) GameBridge.DevToGround(light);
                ok = ok && LightTakenBack != null;
                return ok ? "拿回来了，放在地面：" + light.identifier : "没有可以拿回的（要先勾轻装出发、dev disarm left|right）";
            }
            ok = (what == "left" || what == "right") && LightLocked && DevLightDisarm(what == "left" ? 0 : 1);
            return ok ? "摸走了 " + TakenItems.LightTaken.identifier : "没摸成（要勾轻装出发、那只手拿着东西）：参数 " + what + "，锁手 " + LightLocked
                + "，左手 " + (GearWindow.ItemIn(0) != null ? GearWindow.ItemIn(0).identifier : "空") + "，右手 " + (GearWindow.ItemIn(1) != null ? GearWindow.ItemIn(1).identifier : "空");
        }

#if !NR_RELEASE

        internal static int DevDisarmedCount { get { return TakenItems.Book.Count; } }


        internal static GameItem DevDisarmedItem(int unitId) { RoomVisit o = _rooms.Old; return TakenItems.Book.Of(o != null ? o.Id : -1, unitId); }
#endif


        internal static int DevOptionLoaded(GameItem item)
        {
            int at = _carried == null ? -1 : _carried.OptionOf(item);
            return at < 0 || _carried.Options[at].Held == null ? -1 : _carried.Options[at].Held.Loaded;
        }


        internal static int DevReturnDisarmed()
        {
            int n = 0;
            foreach (TakenEntry<GameItem> e in TakenItems.Book.All())
            {
                if (e.Item == null) continue;
                GameItem x = e.Item;
                ProbeLog.Try("开发：夺走的放回地面", () => GameBridge.DevToGround(x));
                n++;
            }
            TakenItems.Book.Clear();
            return n;
        }





        private static bool StealableNow(ItemKind kind)
        {
            var gone = new List<GameItem>();
            for (int h = 0; h < 2; h++)
            {
                GameItem held = GearWindow.ItemIn(h);
                if (held != null && _battle.Hero.Hands[h] == null && _carried.Book.Has(held, kind)) gone.Add(held);
            }
            return _battle.Hero.Items[(int)kind] > gone.Count
                && _carried.Book.Of(kind).Any(x => !gone.Contains(x) && ItemPlaces.Is(PlaceRules.Stealable, x));
        }


        internal static void TakeDisarmed(int unitId, int hand) { TakenItems.Disarm(unitId, hand); }


        internal static void TakeStolen(int unitId, ItemKind kind) { TakenItems.Steal(unitId, kind); }


        private static void Made(GameItem item) { _loot.CameWith(GameBridge.Kids(item, "跟着货来的"), item); }
        private static void Made(List<GameItem> items) { foreach (GameItem x in items) Made(x); }


        internal static void LootSplit(GameItem from, GameItem piece)
        {
            if (_loot.WentBack(from)) KidOut(from);
            if (RoomCapture.Own.Contains(from)) RoomCapture.Own.Add(piece);
            bool box = LootWindow.Split(from, piece), capture = CaptureWindow.Split(from, piece);

            _loot.Split(from, piece, box || (capture && !RoomCapture.Own.Contains(from)));
        }




        internal static void LootLeft(GameItem from, GameItem left)
        {
            SettleNow(from);
            if (RoomCapture.Own.Contains(from)) RoomCapture.Own.Add(left);
            if (_loot.Has(from)) _loot.Take(left);
            else if (_loot.NotMine(from)) _loot.CameWith(new[] { left });
        }


        internal static void SettleNow(GameItem item) { LootWindow.SettleNow(item); CaptureWindow.SettleNow(item); if (_loot.WentBack(item)) KidOut(item); }


        internal static void SettleForStack(GameItem item)
        {
            LootWindow.SettleNow(item);
            CaptureWindow.SettleNow(item);
            if (_loot.WentBack(item) && !LootWindow.Within(item)) KidOut(item);
            if (LootWindow.Within(item) || CaptureWindow.Within(item)) LeftInside(item);
        }





        private static void LeftInside(GameItem item)
        {
            if (_carried == null || !_carried.Book.Has(item)) return;
            RecMark("放进箱子");
            BookOut(item, BookRules.OwnToBox);
            RecFlush();
        }


        internal static void LootLanded(GameItem item) { if (_loot.Pending(item)) PieceLanded(item); }
        private static void PieceLanded(GameItem piece) { _loot.Landed(piece); }


        internal static class TakenItems
        {

            internal static readonly TakenBook<GameItem> Book = new TakenBook<GameItem>();

            internal static GameItem LightTaken;


            private static int RoomNow { get { return _rooms.Now != null ? _rooms.Now.Id : -1; } }

            internal static void NoteLight(GameItem item) { if (LightLocked && LightTaken == null) LightTaken = item; }






            internal static void Disarm(int unitId, int hand)
            {
                Battle b = _battle;
                if (b == null || _carried == null) return;
                int room = RoomNow;
                if (Book.Has(room, unitId)) return;
                GameItem item = GearWindow.ItemIn(hand);
                if (item == null) { ProbeLog.Line("!! [夺械] #" + unitId + " 夺走" + (hand == 0 ? "左手" : "右手") + "那件，装备窗口那一格是空的"); return; }

                Unit thief = b.Find(unitId);
                int at = _carried.OptionOf(item);
                if (at >= 0 && thief != null && thief.Grabbed != null) _carried.Options[at].Held = thief.Grabbed.Clone();
                if (hand == 0) _carried.Left = -1; else _carried.Right = -1;
                _carried.ApplyHands(_state);
                if (!GearWindow.TakeFromHand(hand, item))
                {
                    ProbeLog.Line("!! [夺械] " + item.identifier + " 从" + (hand == 0 ? "左手" : "右手") + "格子里拿不出来，放到地面");
                    ProbeLog.Try("夺械：拿不出来的放到地面", () => ModHelper.MoveItemToAfterhours(item));
                    return;
                }

                RecMark("被夺走");
                BookOut(item, BookRules.TrashIn, "被夺走");
                RecFlush();
                Hold(room, unitId, item, _loot.Has(item));
                NoteLight(item);
                ProbeLog.Line("[夺械] 房间 #" + RoomNow + " 的 #" + unitId + " 夺走" + (hand == 0 ? "左手" : "右手") + "的 " + item.identifier + "（" + item.name + "），记在他身上");
            }





            internal static void Steal(int unitId, ItemKind kind)
            {
                if (_battle == null || _carried == null) return;
                int room = RoomNow;
                if (Book.Has(room, unitId)) return;
                GameItem from;
                GameItem item = GameBridge.TakeStolen(_carried, kind, out from);
                if (item == null) return;
                Hold(room, unitId, item, _loot.Has(from));
                ProbeLog.Line("[偷窃] 房间 #" + RoomNow + " 的 #" + unitId + " 偷走 " + item.identifier + "（" + item.name + "），记在他身上");
            }

            internal static void Hold(int room, int unitId, GameItem item, bool loot)
            {
                Book.Hold(room, unitId, item, loot);
                _loot.Lend(item);
            }





            internal static List<TakenBack> Settle(Battle b, int room, string why)
            {
                var r = new List<TakenBack>();
                if (Book.Count == 0 || b == null) return r;
                var back = new HashSet<int>();
                foreach (KeyValuePair<int, HeldItem> d in b.DisarmDrops()) back.Add(d.Key);
                foreach (KeyValuePair<int, int> d in b.StolenDrops()) back.Add(d.Key);
                var units = new List<TakenUnit>();
                foreach (Unit u in b.Units) if (!u.IsAlly) units.Add(new TakenUnit(u.Id, back.Contains(u.Id), u.Escaped));
                foreach (TakenSettled<GameItem> s in Book.Settle(room, units, Keepsake.Keeps))
                {
                    GameItem it = s.Item;
                    if (s.Fate == TakenFate.Back)
                    {
                        r.Add(new TakenBack { Item = it, Own = s.Own });
                        ProbeLog.Line("[缴获] " + it.identifier + "（#" + s.Who + " 夺走的）放进缴获窗口");
                        continue;
                    }
                    if (s.Fate == TakenFate.Waits)
                    {
                        ProbeLog.Line("[夺械] #" + s.Who + " 带着 " + it.identifier + " 跑出去了，这件倒下不丢，一趟结束送回店");
                        continue;
                    }
                    if (s.Fate == TakenFate.Gone)
                    {
                        if (it == null) continue;
                        string id = it.identifier;
                        ProbeLog.Line("[夺械] #" + s.Who + " 带着 " + id + " 跑出去了，销毁");
                        ProbeLog.Try("夺械：销毁跑掉的人带走的", () => it.Destroy());
                        continue;
                    }
                    ProbeLog.Line("[夺械] 离开房间 #" + room + " 时 #" + s.Who + " 还带着 " + it.identifier + "（" + why + "），留着等下次进来");
                }
                return r;
            }



            internal static void Forget()
            {
                Book.Clear();
                RoomCapture.Own.Clear();
                LightTaken = null;
            }
        }


        internal struct TakenBack { public GameItem Item; public bool Own; }
    }
}
