using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        private static EndResult _end = new EndResult();





        private static class TripEnd
        {

            private sealed class EndRun
            {
                internal EndRule Rule;
                internal EndItems<GameItem> Items;
                internal bool Skipped;
            }

            internal static void Finish(EndCause cause)
            {
                if (!Active)
                {
                    ProbeLog.Line("!! [结算] 这一趟已经不在进行，又要结算（" + cause + "），不做");
                    ProbeLog.Try("关战斗画面", () => BattleView.Close());
                    return;
                }
                var r = new EndRun { Rule = EndRules.Of(new EndFacts(cause, _trip.Insured)) };
                r.Items = new EndItems<GameItem>(r.Rule.Why, r.Rule.Ask, _loot, TakenItems.Book, new EndHost());
                _end = new EndResult { Down = r.Rule.Down };
                ProbeLog.Section("这趟结束：" + r.Rule.Title);
                EndOpen(r.Rule);
                StepRun.Go(r.Rule.Steps, s => Do(s, r), ProbeLog.Try, s => { if (!r.Skipped) EndDid(s); r.Skipped = false; });
                if (!_end.Shown) ShowSummary();
                ProbeLog.Flush();
            }


            internal static void Only(EndStep s, string why)
            {
                Do(s, new EndRun { Rule = EndRules.Out, Items = new EndItems<GameItem>(why, false, _loot, TakenItems.Book, new EndHost()) });
            }


            internal static HashSet<GameItem> WouldLose() { return new EndItems<GameItem>("算收益", false, _loot, TakenItems.Book, new EndHost()).WouldLose(); }


            internal static void LeaveAdded(GameItem it, string why) { new EndItems<GameItem>(why, false, _loot, TakenItems.Book, new EndHost()).LeaveAdded(it); }

            private static bool Do(EndStep s, EndRun r)
            {
                DevFail(s.ToString());
                if (s == EndStep.LoseGear) ProbeLog.Try("数丢的值多少", () => _end.LostWorth = GearLeft());
                if (r.Items.Do(s))
                {
                    if (s == EndStep.Kit) KitKept(r);
                    if (s == EndStep.LeftBehind) r.Skipped = r.Items.LeftNames.Count == 0;
                    return true;
                }
                switch (s)
                {

                    case EndStep.Music: NightMusic.Finish(r.Rule.Down); return true;
                    case EndStep.CloseCaptureDrop:

                        r.Items.CaptureDropped(CloseCaptureDropping(), RoomCapture.DroppedFound);
                        return true;
                    case EndStep.AbandonTrash: AsideBack("放弃"); return true;
                    case EndStep.TrashBack: AsideBack(r.Rule.BackWhy); return true;
                    case EndStep.CloseCapture: CloseCapture(); return true;
                    case EndStep.LoseCash: LoseStolenCash(); return true;
                    case EndStep.DropKept: LootWindow.DropKept(); return true;
                    case EndStep.DropBarter: DropBarterHeld(); return true;
                    case EndStep.EndActive:
                        Active = false;
                        _awaitLeave = true;
                        ProbeLog.Try("锁手跟着解开", GearWindow.RefreshHandTips);
                        ProbeLog.Try("友方物品亮回来", AllyGear.TripOver);
                        CloseWindow(RouteId);
                        return true;
                    case EndStep.Consume: _carried.Book.Settle(); return true;
                    case EndStep.Wounds: Wounds(r); return true;
                    case EndStep.Rep:

                        _trip.RepApplied = null;
                        _trip.RepRefused.Clear();
                        _end.HomeStolen = r.Items.HomeStolen;
                        _end.ScarfHome = r.Items.SentHome(x => x.identifier == Repute.HeadscarfId);
                        RepFinish(r.Rule);
                        return true;
                    case EndStep.DumpRecord: Record(r); return true;
                    case EndStep.Summary:
                        _end.Loot = r.Rule.Down ? r.Items.Lost(r.Rule.Loss) : r.Items.Found(LossCount.Nothing);
                        ShowSummary();
                        return true;


                    case EndStep.ExitGoods: GiveExitGoods(); return true;
                    case EndStep.Shortcut: r.Skipped = !KeepShortcut(); return true;
                    case EndStep.DietBack: CompatDiet.GiveBack(_state.Needs, r.Rule.BackWhy); return true;
                    case EndStep.Luck: KeepLuck(); return true;
                    case EndStep.DayPerks: SettleDayPerks(r.Rule.Down); return true;
                    case EndStep.Perfect: PerfectStealth(r.Rule.Down); return true;
                    case EndStep.Menlu:
                        r.Skipped = !_trip.Perfect;
                        if (_trip.Perfect) GiveStealthMenlu();
                        return true;
                    case EndStep.Bounty: Bounty(); return true;
                    default: throw new ArgumentOutOfRangeException("s", s, "这一步没人做");
                }
            }





            private static bool KeepShortcut()
            {
                if (_route == null || !_route.Finished || _route.ShortcutOpen || _location == null || string.IsNullOrEmpty(_route.ShortcutKey)) return false;
                ModHelper.SetModDataInt(NightRunMod.Id, _route.ShortcutKey, 1);
                ProbeLog.Line("[路线] " + _location.Name + "「" + _route.MapName + "」打通了，检修通道以后开着（键 " + _route.ShortcutKey + "）");
                return true;
            }





            private static void KeepLuck()
            {
                ProbeLog.Try("记手气", () =>
                {
                    if (_trip.Luck == null || _trip.LootPlan == null) return;
                    _trip.LootPlan.EndTrip(_trip.Luck, Cfg);
                    LootReport p = _trip.LootPlan.Report;
                    ProbeLog.Line("[掉落] 这一趟搜了 " + p.Searched + " 个箱子，见过抢手货 " + p.SawHot + "，头彩 " + p.Jackpots + " 件"
                        + (p.GuaranteeUsed ? "，用了保底" : "") + " → 连续 " + _trip.Luck.DryTrips + " 趟没见过，倍数 " + _trip.Luck.LuckPct + "%");
                    LuckFile.Save(_trip.Luck, _devRoute || DevInspect.Running || DevAutoTest.Active);
                });
                _trip.LootPlan = null;
                _trip.Luck = null;
            }


            private static void KitKept(EndRun r)
            {
                bool own = r.Items.OwnKit, found = r.Items.FoundKit;
                _end.KitKept = Economy.KitKept(own, found, r.Rule.Down, r.Rule.Insured);
                if (own || found)
                    ProbeLog.Line("[伤势] 手术工具：自己带的 " + own + "，这一趟搜到的 " + found + "，" + (r.Rule.Down ? r.Rule.Title : r.Rule.BackWhy) + " → " + (_end.KitKept ? "带回店" : "没带回"));
            }





            private static void Wounds(EndRun r)
            {
                _end.WoundPoints = Economy.WoundPoints(_state.LightInjury, _state.HeavyInjury, _end.KitKept, Cfg);
                _end.WoundNow = -1;
                ProbeLog.Try("记伤势", () => _end.WoundNow = Aftermath.ApplyWounds(_end.WoundPoints, _end.KitKept));
            }


            private static void Bounty()
            {
                _end.MercsDown = Economy.MercDown(_trip.Incidents);
                ProbeLog.Try("治安部赏金", () =>
                {
                    _end.ThievesKilled = Economy.ThiefKilled(_trip.Incidents);
                    int heads, perHead, each;
                    if (!BountyDue(out heads, out perHead)) return;
                    _end.BountyHeads = heads;
                    _end.BountyPaid = Aftermath.PayBounty(heads, perHead, out each);
                    _end.BountyEach = each;
                });
            }


            internal static bool BountyDue(out int heads, out int perHead)
            {
                int total = Economy.ThiefBounty(_trip.Incidents, Cfg, out heads);
                perHead = heads > 0 ? total / heads : 0;
                return perHead > 0;
            }


            private static void Record(EndRun r)
            {
                _end.AbandonLost = r.Items.AbandonLost;
                _end.LostGear = r.Items.LostGear;
                _end.Cut = r.Items.CutName;
                _end.Shed = r.Items.BagLeft;
                _end.Left = r.Items.LeftNames;
                ProbeLog.Try("清点", () => GameBridge.DumpCarried("这趟结束之后"));
                if (NightRunMod.Dev) ProbeLog.Try("刷新开发面板", DevPanel.RefreshIfStale);
                DataRecFinish(r.Rule.Down, r.Rule.GaveUp, r.Items.Found(r.Rule.Loss), r.Items.Lost(r.Rule.Loss));
            }
        }


        static partial void EndOpen(EndRule rule);
        static partial void EndDid(EndStep s);
        static partial void HomeDid(HomeStep s);

        static partial void DevFail(string where);
        static partial void DevFailItem(GameItem item);

        static partial void DevDirectMark(ref string mark);
    }
}
