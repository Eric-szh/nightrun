using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{











    internal static partial class RunSession
    {

        private static readonly Dictionary<long, GameItem> _disarmed = new Dictionary<long, GameItem>();

        private static readonly HashSet<GameItem> _takenLoot = new HashSet<GameItem>();

        private static readonly HashSet<GameItem> _captureOwn = new HashSet<GameItem>();


        private static GameItem _lightTaken;





        internal static GameItem LightTakenBack
        {
            get
            {
                GameItem it = _lightTaken;
                if (it == null || !LightLocked || it.parentInventory == null || !GeneralHelper.IsItemOwned(it)) return null;
                return GroundStashedAll().Contains(it) ? null : it;
            }
        }

        private static void NoteLightTaken(GameItem item) { if (LightLocked && _lightTaken == null) _lightTaken = item; }


        internal static bool DevLightDisarm(int hand)
        {
            GameItem item = GearWindow.ItemIn(hand);
            if (item == null || _carried == null) return false;
            if (hand == 0) _carried.Left = -1; else _carried.Right = -1;
            _carried.ApplyHands(_state);
            if (!GearWindow.TakeFromHand(hand, item)) return false;
            NoteLightTaken(item);
            return true;
        }


        internal static string DevLightDisarmCmd(string what, out bool ok)
        {
            if (what == "back")
            {
                ok = _lightTaken != null && _lightTaken.parentInventory == null;
                if (ok) GameBridge.DevToGround(_lightTaken);
                ok = ok && LightTakenBack != null;
                return ok ? "拿回来了，放在地面：" + _lightTaken.identifier : "没有可以拿回的（要先勾轻装出发、dev disarm left|right）";
            }
            ok = (what == "left" || what == "right") && LightLocked && DevLightDisarm(what == "left" ? 0 : 1);
            return ok ? "摸走了 " + _lightTaken.identifier : "没摸成（要勾轻装出发、那只手拿着东西）：参数 " + what + "，锁手 " + LightLocked
                + "，左手 " + (GearWindow.ItemIn(0) != null ? GearWindow.ItemIn(0).identifier : "空") + "，右手 " + (GearWindow.ItemIn(1) != null ? GearWindow.ItemIn(1).identifier : "空");
        }

        private static long DisarmKey(int room, int unitId) { return (long)room * 100000L + unitId; }
        private static int DisarmRoomNow { get { return _node != null ? _node.Id : -1; } }


        internal static int DevDisarmedCount { get { return _disarmed.Count; } }


        internal static GameItem DevDisarmedItem(int unitId) { GameItem it; return _disarmed.TryGetValue(DisarmKey(DisarmRoomNow, unitId), out it) ? it : null; }


        internal static int DevOptionLoaded(GameItem item)
        {
            int at = _carried == null ? -1 : _carried.OptionOf(item);
            return at < 0 || _carried.Options[at].Held == null ? -1 : _carried.Options[at].Held.Loaded;
        }


        internal static int DevReturnDisarmed()
        {
            int n = 0;
            foreach (GameItem it in _disarmed.Values)
            {
                if (it == null) continue;
                GameItem x = it;
                ProbeLog.Try("开发：夺走的放回地面", () => GameBridge.DevToGround(x));
                n++;
            }
            _disarmed.Clear();
            _takenLoot.Clear();
            return n;
        }






        internal static void TakeDisarmed(int unitId, int hand)
        {
            Battle b = _battle;
            if (b == null || _carried == null) return;
            long key = DisarmKey(DisarmRoomNow, unitId);
            if (_disarmed.ContainsKey(key)) return;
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
            Hold(key, item, _loot.Contains(item));
            NoteLightTaken(item);
            ProbeLog.Line("[夺械] 房间 #" + DisarmRoomNow + " 的 #" + unitId + " 夺走" + (hand == 0 ? "左手" : "右手") + "的 " + item.identifier + "（" + item.name + "），记在他身上");
        }





        internal static void TakeStolen(int unitId, ItemKind kind)
        {
            if (_battle == null || _carried == null) return;
            long key = DisarmKey(DisarmRoomNow, unitId);
            if (_disarmed.ContainsKey(key)) return;
            GameItem from;
            GameItem item = GameBridge.TakeStolen(_carried, kind, out from);
            if (item == null) return;
            Hold(key, item, _loot.Contains(from));
            ProbeLog.Line("[偷窃] 房间 #" + DisarmRoomNow + " 的 #" + unitId + " 偷走 " + item.identifier + "（" + item.name + "），记在他身上");
        }

        private static void Hold(long key, GameItem item, bool loot)
        {
            _disarmed[key] = item;
            _loot.Remove(item);
            if (loot) _takenLoot.Add(item);
        }


        private static void AddCapturedLoot(GameItem item)
        {
            if (!_captureOwn.Contains(item) && !_loot.Contains(item)) _loot.Add(item);
        }


        private static void ForgetTaken()
        {
            _disarmed.Clear();
            _takenLoot.Clear();
            _captureOwn.Clear();
            _lightTaken = null;
        }







        private static void SettleDisarmed(Battle b, List<GameItem> into, string why, int room = -1)
        {
            if (_disarmed.Count == 0) return;
            if (into == null) { SettleDisarmedAll(why, true); return; }
            if (b == null) return;
            var back = new HashSet<int>();
            foreach (KeyValuePair<int, HeldItem> d in b.DisarmDrops()) back.Add(d.Key);
            foreach (KeyValuePair<int, int> d in b.StolenDrops()) back.Add(d.Key);
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly) continue;
                long key = DisarmKey(room, u.Id);
                GameItem it;
                if (!_disarmed.TryGetValue(key, out it)) continue;
                if (it != null && back.Contains(u.Id))
                {
                    into.Add(it);
                    _disarmed.Remove(key);
                    if (!_takenLoot.Remove(it)) _captureOwn.Add(it);
                    ProbeLog.Line("[缴获] " + it.identifier + "（#" + u.Id + " 夺走的）放进缴获窗口");
                    continue;
                }
                if (u.Escaped || it == null)
                {
                    _disarmed.Remove(key);
                    _takenLoot.Remove(it);
                    if (it == null) continue;
                    string id = it.identifier;
                    ProbeLog.Line("[夺械] #" + u.Id + " 带着 " + id + " 跑出去了，销毁");
                    ProbeLog.Try("夺械：销毁跑掉的人带走的", () => it.Destroy());
                    continue;
                }
                ProbeLog.Line("[夺械] 离开房间 #" + room + " 时 #" + u.Id + " 还带着 " + it.identifier + "（" + why + "），留着等下次进来");
            }
        }


        private static void SettleDisarmedAll(string why, bool down)
        {
            if (down) ProbeLog.Try("夺械：倒下不丢的送回店", () =>
            {
                foreach (long key in new List<long>(_disarmed.Keys))
                    if (Keepsake.Is(_disarmed[key]) && Keepsake.SendHome(new[] { _disarmed[key] }, why) > 0) _disarmed.Remove(key);
            });
            foreach (KeyValuePair<long, GameItem> kv in _disarmed)
            {
                GameItem it = kv.Value;
                if (it == null) continue;
                string id = it.identifier;
                ProbeLog.Line("[夺械] 夺走的 " + id + " 没夺回来（" + why + "），销毁");
                ProbeLog.Try("夺械：销毁没夺回来的", () => it.Destroy());
            }
            _disarmed.Clear();
            _takenLoot.Clear();
            _lightTaken = null;
        }
    }
}
