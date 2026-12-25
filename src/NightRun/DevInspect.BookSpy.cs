#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{







    internal static class DevBookSpy
    {
        private const string HarmonyId = "nightrun.dev.bookspy";
        private static Harmony _h;
        private static bool _busy, _changed;
        private static int _step, _rows;
        private static readonly List<GameItem> _seen = new List<GameItem>();
        private static readonly List<string> _buf = new List<string>();
        private static readonly Stack<KeyValuePair<int, string>> _open = new Stack<KeyValuePair<int, string>>();
        private static Dictionary<string, string> _sent = new Dictionary<string, string>(), _now = new Dictionary<string, string>();

        private static readonly HashSet<string> Quiet = new HashSet<string>
        {
            "RegisterLoose", "SyncUtilityStock", "SyncCasings", "DropPouredRations", "ResyncHandCells", "SyncBattleCells", "SyncCellsToBattle", "RereadCellsInBattle", "CollectCasings",
            "OnSplit", "CountStack", "SettleCell", "OnItemUsed", "OnGearChanged"
        };

        public static void Set(bool on, string room = null)
        {
            RunSession.DevLooseHold = on;
            if (_h != null) { _h.UnpatchAll(HarmonyId); _h = null; Line("完|" + _rows); }
            if (!on) return;
            _seen.Clear(); _open.Clear(); _buf.Clear();
            _sent = new Dictionary<string, string>();
            _step = 0; _rows = 0; _busy = false;
            Line("组|" + room);
            _h = new Harmony(HarmonyId);
            On(AccessTools.Method(typeof(RunSession), "LoadCarried"), nameof(LoadCarried), false);
            On(AccessTools.Method(typeof(GameBridge), "Read"), nameof(Read), true);
            On(AccessTools.Method(typeof(GameBridge), "LoadMagazines"), nameof(LoadMagazines), true);
            On(AccessTools.Method(typeof(RunSession.RoomEntry), "OpenBattle"), nameof(OpenRoomBattle), false);
            On(AccessTools.Method(typeof(RunSession), "GiveExitGoods"), nameof(GiveExitGoods), false);
            On(RunSession.DevFinishMethod(), nameof(FinishRun), false);
            On(AccessTools.Method(typeof(RunSession), "OnBoxReveal"), nameof(OnBoxReveal), false);
            On(AccessTools.Method(typeof(RunSession), "OnBoxTaken"), nameof(OnBoxTaken), false);
            On(AccessTools.Method(typeof(RunSession), "OnBoxReturned"), nameof(OnBoxReturned), false);
            On(AccessTools.Method(typeof(RunSession), "KidBack"), nameof(KidBack), false);
            On(AccessTools.Method(typeof(RunSession), "KidOut"), nameof(KidOut), false);
            On(AccessTools.Method(typeof(RunSession), "OnForeignPut"), nameof(OnForeignPut), false);
            On(AccessTools.Method(typeof(RunSession), "OnForeignTaken"), nameof(OnForeignTaken), false);

            On(AccessTools.Method(typeof(RunSession), "StackedOut"), nameof(StackedOut), false);
            On(AccessTools.Method(typeof(RunSession), "StackedIn"), nameof(StackedIn), false);
            On(AccessTools.Method(typeof(RunSession), "StackedBody"), nameof(StackedBody), false);
            On(AccessTools.Method(typeof(RunSession), "StackedInBox"), nameof(StackedInBox), false);
            On(AccessTools.Method(typeof(RunSession), "StackedInsideBox"), nameof(StackedInsideBox), false);
            On(AccessTools.Method(typeof(RunSession), "StackedGoods"), nameof(StackedGoods), false);
            On(AccessTools.Method(typeof(RunSession), "PieceLanded"), nameof(PieceLanded), false);
            On(AccessTools.Method(typeof(RunSession), "OnBoxClosed"), nameof(OnBoxClosed), false);
            On(AccessTools.Method(typeof(RunSession.RoomCapture), "OnCaptureReveal"), nameof(OnCaptureReveal), false);
            On(AccessTools.Method(typeof(RunSession.RoomCapture), "OnCaptureTaken"), nameof(OnCaptureTaken), false);
            On(AccessTools.Method(typeof(RunSession.RoomCapture), "OnCaptureReturned"), nameof(OnCaptureReturned), false);
            On(AccessTools.Method(typeof(RunSession.RoomCapture), "OnCaptureClosed"), nameof(OnCaptureClosed), false);
            On(AccessTools.Method(typeof(RunSession.RoomCapture), "AddCapturedLoot"), nameof(AddCapturedLoot), false);
            On(AccessTools.Method(typeof(RunSession), "OnBartered"), nameof(OnBartered), true);
            On(AccessTools.Method(typeof(RunSession.RoomGround), "Stash"), nameof(StashGround), false);
            On(AccessTools.Method(typeof(RunSession.RoomGround), "Restore"), nameof(RestoreGround), true);
            On(AccessTools.Method(typeof(RunSession.RoomGround), "UnstashAll"), nameof(UnstashAll), false);
            On(AccessTools.Method(typeof(RunSession), "SyncShelfCarried"), nameof(SyncShelfCarried), false);
            On(AccessTools.Method(typeof(RunSession), "FinishShelfCarried"), nameof(FinishShelfCarried), false);
            On(AccessTools.Method(typeof(RunSession), "RegisterLoose"), nameof(RegisterLoose), false);
            On(AccessTools.Method(typeof(RunSession), "DropPouredRations"), nameof(DropPouredRations), false);
            On(AccessTools.Method(typeof(RunSession), "TrashTook"), nameof(TrashTook), false);
            On(AccessTools.Method(typeof(RunSession), "TrashGaveBack"), nameof(TrashGaveBack), false);
            On(AccessTools.Method(typeof(RunSession), "TrashForgetDestroyed"), nameof(TrashForgetDestroyed), false);
            On(AccessTools.Method(typeof(RunSession), "OnGearChanged"), nameof(OnGearChanged), false);
            On(AccessTools.Method(typeof(RunSession), "SyncUtilityStock"), nameof(SyncUtilityStock), false);
            On(AccessTools.Method(typeof(RunSession), "RegisterForHand"), nameof(RegisterForHand), true);
            On(AccessTools.Method(typeof(RunSession), "DevRegister"), nameof(DevRegister), false);
            OnSome(AccessTools.Method(typeof(CarryBook<GameItem>), "EnterAll"), nameof(EnterAll), false);
            OnSome(AccessTools.Method(typeof(CarryBook<GameItem>), "LeaveOne"), nameof(LeaveOne), true);
            On(AccessTools.Method(typeof(CarryBook<GameItem>), "LeaveSlotted"), nameof(LeaveSlotted), true);
            On(AccessTools.Method(typeof(CarryBook<GameItem>), "EnterUnits"), nameof(EnterUnits), true);
            On(AccessTools.Method(typeof(CarryBook<GameItem>), "LeaveUnits"), nameof(LeaveUnits), true);
            On(AccessTools.Method(typeof(CarryBook<GameItem>), "Rebuild"), nameof(Rebuild), false);
            On(AccessTools.Method(typeof(GameBridge), "SyncCells"), nameof(SyncCells), false);
            On(AccessTools.Method(typeof(GameBridge), "SettleCell"), nameof(SettleCell), false);
            On(AccessTools.Method(typeof(GameBridge), "RereadZapCells"), nameof(RereadZapCells), false);
            On(AccessTools.Method(typeof(GameBridge), "RereadCellsInBattle"), nameof(RereadCellsInBattle), true);
            On(AccessTools.Method(typeof(GameBridge), "SwapCellItem"), nameof(SwapCellItem), true);
            OnSome(AccessTools.Method(typeof(CarryBook<GameItem>), "CopyToRoom"), nameof(CopyToRoom), false);
            On(AccessTools.Method(typeof(RunSession), "ResyncHandCells"), nameof(ResyncHandCells), true);
            On(AccessTools.Method(typeof(RunSession), "OnItemUsed"), nameof(OnItemUsed), true);
            On(AccessTools.Method(typeof(RunSession), "SettleReload"), nameof(SettleReload), true);
            On(AccessTools.Method(typeof(RunSession), "CountStack"), nameof(CountStack), false);
            On(AccessTools.Method(typeof(RunSession), "SyncCasings"), nameof(SyncCasings), false);
            On(AccessTools.Method(typeof(RunSession), "CollectCasings"), nameof(CollectCasings), false);
            On(AccessTools.Method(typeof(RunSession), "TakeStolen"), nameof(TakeStolen), false);
            On(AccessTools.Method(typeof(RunSession.TakenItems), "Hold"), nameof(Hold), false);
            On(AccessTools.Method(typeof(GameBridge), "ConsumeOne"), nameof(ConsumeOne), false);
            On(AccessTools.Method(typeof(GameBridge), "ConsumeGiven"), nameof(ConsumeGiven), false);
            On(AccessTools.Method(typeof(GameBridge), "TakeStolen"), nameof(TakeStolenCore), true);
            On(AccessTools.Method(typeof(CarryBook<GameItem>), "SpendRounds"), nameof(SpendRounds), false);
            On(AccessTools.Method(typeof(GameBridge), "ReturnRounds"), nameof(ReturnRounds), true);
            On(AccessTools.Method(typeof(GameBridge), "RefundRounds"), nameof(RefundRounds), true);
            On(AccessTools.Method(typeof(CarryBook<GameItem>), "Settle"), nameof(Settle), false);
            On(AccessTools.Method(typeof(GameBridge), "OnSplit"), nameof(OnSplit), false);
            On(AccessTools.Method(typeof(GameBridge), "ForgetAmmoStack"), nameof(ForgetAmmoStack), false);
            On(AccessTools.Method(typeof(GameBridge), "ForgetBottle"), nameof(ForgetBottle), false);
        }

        private static void On(MethodInfo m, string pre, bool returns)
        {
            _h.Patch(m, prefix: new HarmonyMethod(typeof(DevBookSpy), pre), finalizer: new HarmonyMethod(typeof(DevBookSpy), returns ? nameof(EndWith) : nameof(End)));
        }


        private static void OnSome(MethodInfo m, string pre, bool returns)
        {
            _h.Patch(m, prefix: new HarmonyMethod(typeof(DevBookSpy), pre), finalizer: new HarmonyMethod(typeof(DevBookSpy), returns ? nameof(EndSomeWith) : nameof(EndSome)));
        }

        private static void EndSome(bool __state) { if (__state) End(); }
        private static void EndSomeWith(bool __state, object __result) { if (__state) EndWith(__result); }

        private static readonly object Other = new object();


        private static void EnterAll(object[] __args, out bool __state)
        {
            __state = __args[1] != BookRules.UtilityEat;
            if (__state) In("RegisterFound", new[] { __args[0] });
        }

        private static void LeaveOne(object[] __args, out bool __state)
        {
            var how = (BookRule)__args[1];
            __state = !how.AmmoOnly;
            if (__state) In("UnregisterFound", new[] { Other, __args[0], Other, how == BookRules.PouredRation ? null : Other, __args[2] });
        }

        private static void LeaveSlotted(object[] __args) { In("UnregisterAmmo", new[] { Other, __args[0], 0, 0 }); }
        private static void LeaveUnits(object[] __args) { In("StackIn", new[] { Other, __args[0], __args[1], __args[2] }); }
        private static void EnterUnits(object[] __args) { In(__args[2] == BookRules.StackOut ? "StackOut" : "RegisterCaptureUnits", new[] { Other, __args[0], __args[1], Other, Other }); }
        private static void Rebuild(object[] __args) { In("RefreshCells", new[] { Other, Other, __args[0] }); }
        private static void CopyToRoom(object[] __args, out bool __state)
        {
            __state = RunSession.Fighting;
            if (__state) In((bool)__args[0] ? "SyncCellsToBattle" : "SyncBattleCells", new object[0]);
        }

        private static void LoadCarried(object[] __args) { In("LoadCarried", __args); }
        private static void Read(object[] __args) { In("Read", __args); }
        private static void LoadMagazines(object[] __args) { In("LoadMagazines", __args); }
        private static void OpenRoomBattle(object[] __args) { In("OpenRoomBattle", RunSession.DevOpenArgs(__args)); }
        private static void FinishRun(object[] __args) { In("FinishRun", new object[] { (EndCause)__args[0] == EndCause.Down }); }
        private static void OnBoxReveal(object[] __args) { In("OnBoxReveal", __args); }

        private static void OnBoxTaken(object[] __args) { var it = (GameItem)__args[0]; In("OnBoxTaken", new object[] { it, it != null ? RunSession.DevStolenWorth(it).ToString() : "0" }); }
        private static void KidBack(object[] __args) { In("KidBack", __args); }
        private static void KidOut(object[] __args) { var it = (GameItem)__args[0]; In("KidOut", new object[] { it, RunSession.DevStolenWorth(it).ToString() }); }
        private static void OnBoxReturned(object[] __args) { In("OnBoxReturned", __args); }
        private static void OnForeignPut(object[] __args) { In("OnForeignPut", __args); }
        private static void OnForeignTaken(object[] __args) { In("OnForeignTaken", __args); }

        private static void StackedOut(object[] __args) { In("StackedOut", new[] { __args[0], __args[1], __args[2], __args[3], (object)((bool)__args[4] || RunSession.DevOwnStack((GameItem)__args[0], false)) }); }
        private static void StackedIn(object[] __args) { In("StackedIn", new[] { __args[0], __args[1], __args[2], __args[3], (object)RunSession.DevOwnStack((GameItem)__args[1], (bool)__args[3]) }); }
        private static void StackedBody(object[] __args) { In("StackedBody", __args); }

        private static void StackedInBox(object[] __args) { In("StackedInBox", new object[] { __args[0], __args[1], __args[2], ((long)__args[3]).ToString() }); }
        private static void StackedInsideBox(object[] __args) { In("StackedInsideBox", __args); }
        private static void StackedGoods(object[] __args) { In("StackedGoods", new object[] { __args[0], __args[1], __args[2], ((long)__args[3]).ToString() }); }
        private static void PieceLanded(object[] __args) { In("PieceLanded", __args); }
        private static void OnBoxClosed(object[] __args) { In("OnBoxClosed", new object[0]); }
        private static void OnCaptureReveal(object[] __args) { In("OnCaptureReveal", __args); }
        private static void OnCaptureTaken(object[] __args) { In("OnCaptureTaken", __args); }
        private static void OnCaptureReturned(object[] __args) { In("OnCaptureReturned", __args); }
        private static void OnCaptureClosed(object[] __args) { In("OnCaptureClosed", __args); }
        private static void AddCapturedLoot(object[] __args) { In("AddCapturedLoot", __args); }
        private static void OnBartered(object[] __args) { In("OnBartered", __args); }
        private static void StashGround(object[] __args) { In("StashGround", __args); }
        private static void RestoreGround(object[] __args) { In("RestoreGround", __args); }
        private static void UnstashAll(object[] __args) { In("UnstashAll", __args); }
        private static void SyncShelfCarried(object[] __args) { In("SyncShelfCarried", __args); }
        private static void FinishShelfCarried(object[] __args) { In("FinishShelfCarried", __args); }
        private static void RegisterLoose(object[] __args) { In("RegisterLoose", __args); }
        private static void DropPouredRations(object[] __args) { In("DropPouredRations", __args); }
        private static void TrashTook(object[] __args) { In("TrashTook", __args); }
        private static void TrashGaveBack(object[] __args) { In("TrashGaveBack", __args); }
        private static void TrashForgetDestroyed(object[] __args) { In("TrashForgetDestroyed", __args); }
        private static void OnGearChanged(object[] __args) { In("OnGearChanged", __args); }
        private static void SyncUtilityStock(object[] __args) { In("SyncUtilityStock", __args); }
        private static void RegisterForHand(object[] __args) { In("RegisterForHand", __args); }
        private static void DevRegister(object[] __args) { In("DevRegister", __args); }
        private static void SyncCells(object[] __args) { In("SyncCells", __args); }
        private static void GiveExitGoods(object[] __args) { In("GiveExitGoods", __args); }
        private static void SettleCell(object[] __args) { In("SettleCell", __args); }
        private static void RereadZapCells(object[] __args) { In("RereadZapCells", new[] { __args[0], Other }); }
        private static void RereadCellsInBattle(object[] __args) { In("RereadCellsInBattle", new[] { __args[0], Other, __args[1], ((CellRule)__args[2]).Word }); }
        private static void SwapCellItem(object[] __args) { In("SwapCellItem", __args); }
        private static void ResyncHandCells(object[] __args) { In("ResyncHandCells", __args); }
        private static void OnItemUsed(object[] __args) { In("OnItemUsed", __args); }
        private static void SettleReload(object[] __args) { In("SettleReload", __args); }
        private static void CountStack(object[] __args) { In("CountStack", __args); }
        private static void SyncCasings(object[] __args) { In("SyncCasings", __args); }
        private static void CollectCasings(object[] __args) { In("CollectCasings", __args); }
        private static void TakeStolen(object[] __args) { In("TakeStolen", __args); }
        private static void Hold(object[] __args) { In("Hold", __args); }
        private static void ConsumeOne(object[] __args) { In("ConsumeOne", __args); }
        private static void ConsumeGiven(object[] __args) { In("ConsumeGiven", __args, GameBridge.GivingItem); }
        private static void TakeStolenCore(object[] __args) { In("TakeStolenCore", __args); }
        private static void SpendRounds(object[] __args) { In("ConsumeAmmo", new[] { Other, __args[0], __args[1] }); }
        private static void ReturnRounds(object[] __args) { In("ReturnRounds", __args); }
        private static void RefundRounds(object[] __args) { In("RefundRounds", __args); }
        private static void Settle() { In("Consume", new[] { Other, RunSession.DevStateNow.Items, RunSession.DevStateNow.Ammo }); }
        private static void OnSplit(object[] __args) { In("OnSplit", __args); }
        private static void ForgetAmmoStack(object[] __args) { In("ForgetAmmoStack", __args); }
        private static void ForgetBottle(object[] __args) { In("ForgetBottle", __args); }


        internal static void Scene(string slug) { if (_h != null && _open.Count == 0) Line("局|" + slug); }

        private static void Line(string s) { ProbeLog.Line("[账步骤] " + s.Replace('\r', ' ').Replace('\n', ' ')); _rows++; }

        private static string Name(GameItem it)
        {
            if (it == null) return "空";
            int at = _seen.IndexOf(it);
            if (at < 0) { at = _seen.Count; _seen.Add(it); }
            return "#" + at;
        }

        private static int Steps() { return _buf.Count(x => x.StartsWith("做|", StringComparison.Ordinal)); }

        private static void In(string op, object[] args, GameItem giving = null)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                if (_open.Count == 0) { _buf.Clear(); _now = new Dictionary<string, string>(_sent); }
                Diff();
                if (_open.Count == 0) _changed = false;
                int n = _step + Steps();
                _buf.Add("做|" + n + "|" + _open.Count + "|" + op + "|" + string.Join(";", args.Select(Say).ToArray()) + (giving != null ? ";点的是 " + Name(giving) : ""));
                _open.Push(new KeyValuePair<int, string>(n, op));
            }
            catch (Exception e) { ProbeLog.Line("!! [账步骤] " + op + " 记不下来：" + e); }
            finally { _busy = false; }
        }

        private static void End() { Out(""); }
        private static void EndWith(object __result) { if (!_busy) Out(Say(__result)); }

        private static void Out(string result)
        {
            if (_busy || _open.Count == 0) return;
            _busy = true;
            try
            {
                Diff();
                KeyValuePair<int, string> op = _open.Pop();
                _buf.Add("毕|" + op.Key + "|" + result);
                if (_open.Count > 0) return;
                if (!_changed && Quiet.Contains(op.Value)) return;
                foreach (string s in _buf) Line(s);
                _step += Steps();
                _sent = _now;
            }
            catch (Exception e) { ProbeLog.Line("!! [账步骤] 记不下来：" + e); }
            finally { _busy = false; }
        }

        private static void Diff()
        {
            foreach (KeyValuePair<string, string> kv in RunSession.DevBookNow(Name)) Put("账 " + kv.Key, kv.Value);
            foreach (KeyValuePair<string, string> kv in DevInspect.DevFcRows(Name, _seen.ToList())) Put(kv.Key, kv.Value);
        }

        private static void Put(string key, string now)
        {
            string was;
            if (_now.TryGetValue(key, out was) && was == now) return;
            _now[key] = now;
            _buf.Add("变|" + key + "|" + now);
            _changed = true;
        }

        private static string Say(object o)
        {
            if (o == null) return "空";
            var it = o as GameItem;
            if (it != null) return Name(it);
            var many = o as IEnumerable<GameItem>;
            if (many != null) return "[" + string.Join(",", many.Select(Name).ToArray()) + "]";
            var hand = o as HandOption;
            if (hand != null) return "手上的" + Name(hand.Item);
            var held = o as HeldItem;
            if (held != null) return (held.Weapon != null ? held.Weapon.Id : "没有武器") + " " + held.Loaded + "/" + held.Cap;
            var ints = o as int[];
            if (ints != null) return "{" + string.Join(",", Enumerable.Range(0, ints.Length).Where(i => ints[i] != 0).Select(i => i + ":" + ints[i]).ToArray()) + "}";
            var ammo = o as Dictionary<int, int>;
            if (ammo != null) return "{" + string.Join(",", ammo.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value).ToArray()) + "}";
            if (o is int || o is bool || o is string || o is Enum) return o.ToString().Replace(';', '；').Replace('|', '/');
            return "-";
        }
    }
}
#endif
