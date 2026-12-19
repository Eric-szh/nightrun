using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    public sealed partial class Director
    {
        private sealed class CardJob
        {
            internal readonly CardSchedule Schedule;
            internal TacticalBoard Snapshot;
            internal DeepSeekRequest Request;
            internal readonly BattleAction TurnAction;
            internal bool LedgerPending;
            readonly ulong fingerprint, randomState;

            // The end-turn action and the board form one immutable request context,
            // including the frame before a deferred Ledger request is sent.
            internal CardJob(CardSchedule schedule, BattleAction action)
            {
                Schedule = schedule;
                TurnAction = action;
                fingerprint = schedule.Battle.StateFingerprint();
                randomState = schedule.Battle.RngSig();
            }
            internal bool Matches(Battle b)=>b!=null&&!b.IsOver&&Schedule!=null&&
                ReferenceEquals(b,Schedule.Battle)&&b.Round+1==Schedule.Round&&
                b.Player.Pos==Schedule.PlayerAt;
            internal bool Unchanged(Battle b)=>Matches(b) &&
                b.RngSig()==randomState && b.StateFingerprint()==fingerprint;
        }

        private bool liveCards;
        private CardJob cardJob;

        private void TickCardSelection(Battle viewed)
        {
            if (MovementSelection.InRound(viewed)?.IsFixture == false && !CanUseLiveCards(viewed))
                MovementSelection.Forget(viewed);
            var waiting = cardJob;
            if (waiting == null)
                return;
            if (!TurnStillCurrent(waiting, viewed))
            {
                CancelCardRequest();
                status = "局面已改变，本次指挥已取消。";
                log.Log(status);
            }
            else if (waiting.LedgerPending)
            {
                if (!ViewBusy()) BeginLedgerRequest(waiting);
            }
            else if (!ViewBusy() && (waiting.Request.IsDone || waiting.Request.Expired))
                FinishCardJob();
        }

        private bool WantsLiveCards(Battle viewed) => viewed != null && viewed.Boss && !viewed.IsOver &&
            SelectedSite(viewed.LedgerRoom) && connected;

        private bool CanUseLiveCards(Battle viewed) => IsLiveHive(viewed) || (WantsLiveCards(viewed) && IsLiveBoss(viewed));

        private static CardSchedule MakeSchedule(Battle battle, int round, bool isFixture) => new CardSchedule
        {
            Battle = battle,
            PlayerAt = battle.Player.Pos,
            Round = round,
            IsFixture = isFixture
        };

        private bool StartCardJob(Battle battle, List<CardOffer> options, bool isFixture, BattleAction turnAction)
        {
            int round = battle.Round;
            var observation = PlayerObservation.ForBoss(battle, isFixture, 0);
            if (observation?.Visible == true && observation.TestProfile == 0)
            {
                try { observation.SelectedHand = ModReflect.GetStatic<int>(view, "_hand"); }
                catch (Exception error) { log.Warning($"未读到当前装备栏，按可见装备判断（{error.GetType().Name}）。"); }
            }
            var snapshot = TacticalBoard.Capture(battle, round + 1, options, observation, Claims(battle),
                (copy, actor, card, used) => ModReflect.Call(copy, "ApplyCard", actor, card, used));
            if (snapshot.MoveOffers.Count == 0 && snapshot.Offers.Count == 0 && snapshot.DevourOffers.Count == 0)
                return false;
            BattleMemory.Attach(battle, snapshot);
            cardJob = new CardJob(MakeSchedule(battle, round + 1, isFixture), turnAction)
            {
                Snapshot = snapshot,
                Request = new DeepSeekRequest(null, snapshot)
            };
            status = "正在等待 DeepSeek";
            return true;
        }

        private void FinishCardJob()
        {
            var job = cardJob;
            cardJob = null;
            ModelCardOrders orders;
            string summary;
            string intent;
            bool rejected;
            using (job.Request)
            {
                orders = job.Request.Result(job.Snapshot, out summary, out intent);
                rejected = job.Request.AuthenticationRejected;
            }
            log.Log(summary);
            try { ApplyEndTurn(job, orders, summary, rejected); }
            finally
            {
                if (rejected)
                    InvalidateApiKey();
            }
        }

        private void CancelCardRequest()
        {
            var job = cardJob;
            cardJob = null;
            if(job==null)return;
            var b=job.Schedule?.Battle;
            if(DrawFromPatch.Schedule?.Battle==b)DrawFromPatch.Schedule=null;
            try{
                if(HiveCommand.InDistrict(b)){
                    MovementSelection.Forget(b);
                    TurnRecording.Pending.Remove(b);
                    log?.Log("[长夜指挥][指挥中断] "+HiveCommand.SiteName(b)+" 第"+b.Round+"回合 已撤销待处理指令");
                }
            }finally{job.Request?.Dispose();}
        }

    }
}
