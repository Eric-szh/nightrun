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

        private static bool _awaitLeave;


        internal static bool DevStrandExpected = false;


        internal static bool BackHome { get { MapUIManager m = MapUIManager.Instance; return m != null && m.Current == null; } }






        internal static void SummaryStranded(string how)
        {
            MapUIManager m = MapUIManager.Instance;
            ProbeLog.Line("!! [回店] 结算窗口还开着，人已经回店（" + how + "）：在路上 " + (m != null && m.IsInTransit)
                + "，回店收尾" + (_awaitLeave ? "没跑到，现在补做" : "跑过了，只关窗口") + (DevStrandExpected ? "（看板 854，无人测试预期）" : ""));
            if (_awaitLeave) Leave();
            else SummaryView.Close();
            ProbeLog.Flush();
        }

        public static void Leave()
        {
            if (!NRD.DirectorHost.Native)
            {
                LeaveBase();
                return;
            }
            NRD.HiveStripLeave.Before();
            LeaveBase();
            NRD.HiveBoardLeave.After();
        }

        private static void LeaveBase()
        {
            _awaitLeave = false;
            ProbeLog.Section("离开夜行地点");
            NightMusic.End();

            ProbeLog.Try("回店：去向账记下身上地上的东西", ReturnLedger.Begin);
            ProbeLog.Try("回店：接手原版销毁", HomeReturn.OpenReturnGate);


            try { LeaveSteps(); }
            finally
            {
                ProbeLog.Try("回店：结算窗口还开着就关", () => { if (SummaryView.IsOpen) { ProbeLog.Line("!! 回店收尾后结算窗口还开着，关掉"); SummaryView.Close(); } });
                bool departed = _route != null;
                _battle = null;
                Active = false;
                ModApi.Send("left", new Dictionary<string, object> { { "departed", departed }, { "location", LocationId ?? "" } });
                ProbeLog.Try("磨过的刀回店摘标签", () => OreUse.EndRun(departed));
                ProbeLog.Try("不再认这一趟接过的物品", GameBridge.ForgetHooked);
                ProbeLog.Try("背包：清夜行记号", BagDock.End);
                ProbeLog.Flush();
            }
        }

        private static void LeaveSteps()
        {

            ProbeLog.Try("关结算窗口", () => CloseWindow(SummaryId));

            ProbeLog.Try("回店：拿掉坏掉的物品", () => DeadItems.Purge("回店前"));

            ProbeLog.Try("销毁格子放回", () => TrashWindow.PutBack("离开地点"));



            if (!BackHome) ProbeLog.Try("背包：离开前打开", BagDock.RestoreForLeave);
            ProbeLog.Try("收起店里的库存窗口", () => { if (StoreShelf.IsOpen) StoreShelf.Close("离开地点"); StoreShelf.SweepToStore(); });
            ProbeLog.Try("库存来的登记收尾", () => FinishShelfCarried("离开地点"));
            ProbeLog.Try("收起外观窗口", () => LookWindow.Close(false));
            ProbeLog.Try("开发探针收尾", DevProbe.End);
            if (DevInspect.Running && !DevInspect.KeepAfterLeave) DevInspect.Stop("left");
            ProbeLog.Try("收缴获窗口", () => { CloseCapture(); });

            ProbeLog.Try("退还弹匣里的子弹", RefundMagazines);
            ProbeLog.Try("关战斗画面", BattleView.Close);
            ProbeLog.Try("关目标板", TargetBoard.Close);
            ProbeLog.Try("关路线图", () => CloseWindow(RouteId));




            ProbeLog.Try("库存来的放回原处", () => HomeReturn.ReturnCarried());
            ProbeLog.Try("先搬背包和口袋", GearWindow.TransferPocketsFirst);
            ProbeLog.Try("关装备窗口", () => GearWindow.Close(true));
            ProbeLog.Try("关销毁窗口", TrashWindow.Close);

            ProbeLog.Try("送回没带走的预设物品", () => GameBridge.ReturnStrays(_pulled));

            ProbeLog.Try("送回奇物机器", () => ReturnMachines(false));

            ProbeLog.Try("回店：捡回落在地上的", () => ReturnLedger.RescueFallen());

            ProbeLog.Try("各房间地面上的", () => DropStashedGround("回店"));
            ProbeLog.Try("地面按房间存的清掉", ResetGround);
            ProbeLog.Try("回店：忘掉记的原处", HomeReturn.EndTrip);

            ProbeLog.Try("饮食需求：还剩下的", () => CompatDiet.GiveBack(_battle != null && _battle.Player != null ? _battle.Player.Needs : _state != null ? _state.Needs : null, "离开地点"));

        }







        private static void RefundMagazines()
        {
            if (_carried == null || _route == null) return;
            int total = 0;
            var tally = new System.Collections.Generic.Dictionary<string, int>();
            foreach (HandOption o in OnBodyGuns(CarriedGuns()))
            {
                HeldItem held = o.Held;
                if (held == null || held.Weapon == null || !held.Weapon.IsGun || held.Weapon.EatsCells || held.Loaded <= 0) continue;
                int key = AmmoKeys.Key(held.Weapon.Caliber, held.Rounds), n = held.Loaded;
                int back = GameBridge.RefundRounds(_carried, key, n, o.Name, tally);
                held.Loaded = n - back;
                total += back;
            }

            foreach (System.Collections.Generic.KeyValuePair<string, int> kv in tally) HomeReturn.NoteText(Loc.T("nightrun.home.refund", kv.Key, kv.Value));
            ProbeLog.Line("[退还] 回店：弹匣里剩的子弹共退还 " + total + " 发");
        }










        public static void ForgetStale(string why)
        {
            bool stale = Active || _battle != null || _route != null || GearWindow.DevWindow != null || TrashWindow.Window != null || LootWindow.IsOpen || CaptureWindow.IsOpen || StoreShelf.IsOpen;
            _refundTonight = false;
            _awaitLeave = false;
            ProbeLog.Try("交通配额：撤销退还", CompatTransitQuota.CancelSkip);
            ProbeLog.Try("饮食需求：丢下这一趟", CompatDiet.Forget);

            ProbeLog.Try("背包：丢下夜行记号", BagDock.End);
            if (!stale) return;
            ProbeLog.Section("丢下没收尾的夜行（" + why + "）");
            ProbeLog.Line("[夜行] Active=" + Active + "，战斗 " + (_battle != null ? "有" : "无") + "，路线 " + (_route != null ? "有" : "无")
                + "，装备窗口 " + (GearWindow.DevWindow != null ? "有" : "无") + "：旧场景已经没了，只清引用、不碰物品");
            Active = false;
            ModApi.Send("left", new Dictionary<string, object> { { "departed", false }, { "location", "" }, { "stale", why } });
            OreUse.Forget();
            GameBridge.ForgetHooked();
            ProbeLog.Try("忘掉装备窗口", GearWindow.Forget);
            ProbeLog.Try("忘掉销毁窗口", TrashWindow.Forget);
            ProbeLog.Try("忘掉箱子窗口", LootWindow.Forget);
            ProbeLog.Try("忘掉缴获窗口", CaptureWindow.Forget);
            ProbeLog.Try("忘掉库存窗口", StoreShelf.Forget);
            ProbeLog.Try("忘掉回店要放回的原处", HomeReturn.Clear);
            _shelfRegistered.Clear();
            ProbeLog.Try("关战斗画面", BattleView.Close);
            ProbeLog.Try("关目标板", TargetBoard.Close);
            CloseWindow(RouteId);
            CloseWindow(SummaryId);
            ProbeLog.Try("关情境卡", Learn.Close);
            if (NightRunMod.Dev) ProbeLog.Try("开发探针收尾", DevProbe.End);
            _battle = null;
            _route = null;
            _node = null;
            ResetAmbush("丢下没收尾的夜行");
            _location = null;
            _carried = null;
            _state = null;
            _lootTrip = null;
            _luck = null;
            _rubbleNode = null;
            _rubbleEdge = null;
            _ammoHand = -1;
            _pulled.Clear();
            _machines.Clear();
            ResetGround();
            _loot.Clear();
            ForgetTaken();
            _armorItems = new GameItem[0]; _armorBefore = new int[0];
            DevAfterArrive = null;
            ProbeLog.Flush();
        }


        public static void ReopenWindow()
        {
            if (_battle != null && !_battle.IsOver) BattleView.Reopen();
            else if (Active && _route == null) ShowBoard();
            else if (Active) ShowRoute();
        }
    }
}
