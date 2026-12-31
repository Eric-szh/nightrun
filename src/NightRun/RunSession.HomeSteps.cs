using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        private static bool _awaitLeave;


        internal static bool DevStrandExpected;


        internal static bool BackHome { get { MapUIManager m = MapUIManager.Instance; return m != null && m.Current == null; } }





        internal static class HomeSteps
        {

            internal static void Back() { Back(false); }


            internal static void Back(bool stuck)
            {
                ProbeLog.Line(stuck ? "!! [夜行] 结算窗口开不出来，直接返回店铺；地面上的东西照原版丢掉" : "[夜行] 在结算窗口点了返回店铺");
                EndBegin("返回", _end.Down ? "倒下" : "撤出来");
                ProbeLog.Flush();
                if (BackHome) { Stranded("点了返回店铺"); return; }
                HomeRules.Run(HomeRules.Back(_end.Down, stuck), s => Do(s, null), ProbeLog.Try, s => HomeDid(s));
            }






            internal static void Stranded(string how)
            {
                MapUIManager m = MapUIManager.Instance;
                EndBegin("滞留", how);
                ProbeLog.Line("!! [回店] 结算窗口还开着，人已经回店（" + how + "）：在路上 " + (m != null && m.IsInTransit)
                    + "，回店收尾" + (_awaitLeave ? "没跑到，现在补做" : "跑过了，只关窗口") + (DevStrandExpected ? "（看板 854，无人测试预期）" : ""));
                if (_awaitLeave) Run();
                else SummaryView.Close();
                ProbeLog.Flush();
            }


            internal static void Run()
            {
                HomeRule rule = HomeRules.Of(new HomeFacts(BackHome, _route != null, _awaitLeave));
                EndBegin("回店", BackHome ? "人在店里补做" : "原版回店");
                _awaitLeave = false;
                ProbeLog.Section("离开夜行地点");
                HomeRules.Run(rule, s => Do(s, null), ProbeLog.Try, s => HomeDid(s));
            }










            internal static void Drop(string why)
            {
                bool stale = Active || _battle != null || _route != null || GearWindow.DevWindow != null || TrashWindow.Window != null || LootWindow.IsOpen || CaptureWindow.IsOpen || StoreShelf.IsOpen;
                EndBegin("丢下", why);
                HomeRules.Run(HomeRules.Drop(stale), s => Do(s, why), ProbeLog.Try, s => HomeDid(s));
            }


            internal static void Only(HomeStep s) { Do(s, null); }

            private static bool Do(HomeStep s, string why)
            {
                switch (s)
                {

                    case HomeStep.BackCloseSummary: CloseWindow(SummaryId); return true;
                    case HomeStep.BackTrash: AsideBack("返回店铺"); return true;
                    case HomeStep.BackStrays: GameBridge.ReturnStrays(_trip.Pulled); return true;
                    case HomeStep.BackMachines: ReturnMachines(); return true;
                    case HomeStep.BackForgetMachines: ForgetMachines(); return true;
                    case HomeStep.BackAsk: ModHelper.ReturnFromAfterhour(true); return true;
                    case HomeStep.BackNoAsk:
                    {
                        bool left = false;
                        try { ModHelper.ReturnFromAfterhour(false); left = true; }
                        finally { if (!left) ShowSummary(); }
                        return true;
                    }
                    case HomeStep.BackForce: ModHelper.ReturnFromAfterhour(false); return true;


                    case HomeStep.MusicEnd: NightMusic.End(); return true;
                    case HomeStep.Ledger: ReturnLedger.Begin(); return true;
                    case HomeStep.OpenGate: HomeReturn.OpenReturnGate(); return true;
                    case HomeStep.CloseSummary: CloseWindow(SummaryId); return true;

                    case HomeStep.PurgeDead: DeadItems.Purge("回店前"); return true;
                    case HomeStep.TrashBack: AsideBack("离开地点"); return true;

                    case HomeStep.BagOpen: BagDock.RestoreForLeave(); return true;
                    case HomeStep.ShelfClose:
                        if (StoreShelf.IsOpen) StoreShelf.Close("离开地点");
                        StoreShelf.SweepToStore();
                        return true;
                    case HomeStep.ShelfFinish: FinishShelfCarried("离开地点"); return true;
                    case HomeStep.LookClose: LookWindow.Close(false); return true;
                    case HomeStep.DevProbe: DevProbe.End(); return true;
                    case HomeStep.DevStop:
                        if (DevInspect.Running && !DevInspect.KeepAfterLeave) DevInspect.Stop("left");
                        return true;
                    case HomeStep.CloseCapture: RoomCapture.Close(); return true;
                    case HomeStep.Refund: RefundMagazines(); return true;
                    case HomeStep.BattleClose: BattleView.Close(); return true;
                    case HomeStep.BoardClose: TargetBoard.Close(); return true;
                    case HomeStep.RouteClose: CloseWindow(RouteId); return true;

                    case HomeStep.DirectTaken:
                    {
                        string mark = "";
                        DevDirectMark(ref mark);
                        ProbeLog.Line("!! [回店] 这一趟没结算就走了原版回店：伤势、声望、消耗品不补算，搜到的货照旧带回" + mark);
                        TripEnd.Only(EndStep.SettleTaken, "没结算直接回店");
                        return true;
                    }
                    case HomeStep.DirectKept: TripEnd.Only(EndStep.DropKept, "没结算直接回店"); return true;
                    case HomeStep.DirectBarter: TripEnd.Only(EndStep.DropBarter, "没结算直接回店"); return true;
                    case HomeStep.DirectPasses: TripEnd.Only(EndStep.GatePasses, "没结算直接回店"); return true;
                    case HomeStep.OreLook: OreUse.NoteCarried("回店"); return true;

                    case HomeStep.ReturnCarried: HomeReturn.ReturnCarried(); return true;
                    case HomeStep.Pockets: GearWindow.TransferPocketsFirst(); return true;
                    case HomeStep.GearClose: GearWindow.Close(true); return true;
                    case HomeStep.TrashClose: TrashWindow.Close(); return true;

                    case HomeStep.Strays: GameBridge.ReturnStrays(_trip.Pulled); return true;
                    case HomeStep.Machines: ReturnMachines(); return true;

                    case HomeStep.Fallen: ReturnLedger.RescueFallen((it, top) => { string m = ""; DevDropMark(it, top, ref m); return m; }); return true;
                    case HomeStep.DropGrounds: RoomGround.DropAll("回店"); return true;
                    case HomeStep.ResetGround: RoomGround.Forget(); return true;
                    case HomeStep.HomeEnd: HomeReturn.EndTrip(); return true;
                    case HomeStep.DietBack:
                        CompatDiet.GiveBack(_battle != null && _battle.Hero != null ? _battle.Hero.Needs : _state != null ? _state.Needs : null, "离开地点");
                        return true;


                    case HomeStep.SummaryClose:
                        if (SummaryView.IsOpen) { ProbeLog.Line("!! 回店收尾后结算窗口还开着，关掉"); SummaryView.Close(); }
                        return true;
                    case HomeStep.ClearBattle: _rooms.FightOver(_rooms.Now); return true;
                    case HomeStep.ClearActive:
                        Active = false;
                        TripFields.Clear(ClearAt.Home);
                        ProbeLog.Try("回店露出临时储藏区", OverflowCrate.ApplyShown);
                        return true;
                    case HomeStep.NotifyLeft:
                        ModApi.Send("left", new Dictionary<string, object> { { "departed", _route != null }, { "location", LocationId ?? "" } });
                        return true;
                    case HomeStep.OreEnd: OreUse.EndRun(true); return true;
                    case HomeStep.OreKeep: OreUse.EndRun(false); return true;
                    case HomeStep.ForgetHooked: GameBridge.ForgetHooked(); return true;
                    case HomeStep.BagEnd: BagDock.End(); return true;
                    case HomeStep.Flush: ProbeLog.Flush(); return true;


                    case HomeStep.DropAlways: TripFields.Clear(ClearAt.DropAlways); return true;
                    case HomeStep.TransitCancel: CompatTransitQuota.CancelSkip(); return true;
                    case HomeStep.DietForget: CompatDiet.Forget(); return true;

                    case HomeStep.MenluClose: MenluWindow.Close(); return true;
                    case HomeStep.ChallengeClose: ChallengeWindow.Close(false); return true;
                    case HomeStep.BagButton: BagCloseButton.Remove(); return true;
                    case HomeStep.LogStale:
                        ProbeLog.Section("丢下没收尾的夜行（" + why + "）");
                        ProbeLog.Line("[夜行] Active=" + Active + "，战斗 " + (_battle != null ? "有" : "无") + "，路线 " + (_route != null ? "有" : "无")
                            + "，装备窗口 " + (GearWindow.DevWindow != null ? "有" : "无") + "：旧场景已经没了，只清引用、不碰物品");
                        return true;
                    case HomeStep.StaleActive: Active = false; return true;
                    case HomeStep.NotifyStale:
                        ModApi.Send("left", new Dictionary<string, object> { { "departed", false }, { "location", "" }, { "stale", why } });
                        return true;
                    case HomeStep.OreForget: OreUse.Forget(); return true;
                    case HomeStep.ForgetHookedBare: GameBridge.ForgetHooked(); return true;
                    case HomeStep.GearForget: GearWindow.Forget(); return true;
                    case HomeStep.TrashForget: TrashWindow.Forget(); return true;
                    case HomeStep.LootForget: LootWindow.Forget(); LockWindow.Forget(); return true;
                    case HomeStep.CaptureForget: CaptureWindow.Forget(); AskQueue.Forget(); return true;
                    case HomeStep.ShelfForget: StoreShelf.Forget(); return true;
                    case HomeStep.HomeClear: HomeReturn.Clear(); return true;
                    case HomeStep.ShelfRegistered: _shelfRegistered.Clear(); return true;
                    case HomeStep.RouteCloseBare: CloseWindow(RouteId); return true;
                    case HomeStep.SummaryCloseBare: CloseWindow(SummaryId); return true;
                    case HomeStep.LearnClose: Learn.Close(); return true;
                    case HomeStep.DropFields:
                        ResetAmbush("丢下没收尾的夜行");
                        TripFields.Clear(ClearAt.DropStale);
                        return true;
                    default: throw new ArgumentOutOfRangeException("s", s, "这一步没人做");
                }
            }
        }


        private static List<HandOption> LoadedGuns()
        {
            return CarriedGuns(PlaceRules.MagRefund).FindAll(o => o.Held != null && o.Held.Weapon != null && o.Held.Weapon.IsGun && !o.Held.Weapon.EatsCells && o.Held.Loaded > 0);
        }







        private static void RefundMagazines()
        {
            if (_carried == null || _route == null) return;
            int total = 0;
            var tally = new Dictionary<string, int>();
            foreach (HandOption o in LoadedGuns())
            {
                HeldItem held = o.Held;
                int key = AmmoKeys.Key(held.Weapon.Caliber, held.Rounds), n = held.Loaded;
                int back = GameBridge.RefundRounds(_carried, key, n, o.Name, tally);
                held.Loaded = n - back;
                total += back;
            }

            foreach (KeyValuePair<string, int> kv in tally) HomeReturn.NoteText(Loc.T("nightrun.home.refund", kv.Key, kv.Value));
            ProbeLog.Line("[退还] 回店：弹匣里剩的子弹共退还 " + total + " 发");
        }


        public static void ReopenWindow()
        {
            if (_battle != null && !_battle.IsOver) BattleView.Reopen();
            else if (Active && _route == null) ShowBoard();
            else if (Active) ShowRoute();
        }
    }
}
