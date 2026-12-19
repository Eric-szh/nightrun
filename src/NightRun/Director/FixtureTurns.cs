using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    [HarmonyPatch("NightRun.BattleView", "Do", MethodType.Normal)]
    internal static class FixtureRoundGate
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Combat == null);

        internal static Func<BattleAction, bool> Defer;

        internal static bool Prefix(BattleAction __0, ref bool __result)
        {
            if (Defer?.Invoke(__0) != true)
                return true;
            __result = false;
            return false;
        }
    }

    public sealed partial class Director
    {
        private bool committingFixtureRound;

        private bool DeferFixtureAction(BattleAction action)
        {
            if (committingFixtureRound || !ready)
                return false;
            try
            {
                var battle = ViewedBattle();
                if (battle == null || battle.IsOver)
                    return false;
                const bool isFixture=false;
                if (!CanUseLiveCards(battle))
                {
                    if (action.Type==ActionType.EndTurn && battle.Boss && !ViewBusy() && AiParticipation.Get(battle)!=null)
                        AiParticipation.Get(battle).Begin(battle.Round);
                    return false;
                }
                if (cardJob != null)
                    return TurnStillCurrent(cardJob, battle);
                if (action.Type != ActionType.EndTurn || ViewBusy()) return false;
                if(HiveSite.Is(battle)) return StartHiveJob(battle,action);
                RegisterReward(battle);
                if (battle.LedgerRoom)
                {
                    if (battle.Cleared)
                        return false;
                    BattleMemory.Begin(battle);
                    return StartLedgerJob(battle, action, isFixture);
                }
                if (!connected) return false;
                BattleMemory.Begin(battle);

                var options = CardSelection.NextOffers(battle);
                if (!StartCardJob(battle, options, isFixture, action))
                {
                    AiParticipation.Get(battle)?.Exclude();
                    status = $"第 {battle.Round} 回合没有可选落点或下一轮候选牌，使用原版指令。";
                    log.Log(status);
                    return false;
                }
                return true;
            }
            catch (Exception error)
            {
                CancelCardRequest();
                status = "发起回合末指挥失败，按原版推进（" + error.GetType().Name + "）。";
                log.Warning(LedgerFailure("拦截回合结束", error));
                return false;
            }
        }

        private bool TurnStillCurrent(CardJob job, Battle battle) =>
            job.Matches(battle)&&CanUseLiveCards(battle);

        private void DiscardStaleTurn(CardJob job)
        {
            var battle = job.Schedule.Battle;
            AiParticipation.Get(battle)?.Exclude();
            if (HiveCommand.InDistrict(battle))
            {
                MovementSelection.Forget(battle);
                TurnRecording.Pending.Remove(battle);
            }
            status = "战斗局面已变化，已取消指挥，请重新结束回合。";
            Notify(status);
        }

        private void ApplyEndTurn(CardJob job, ModelCardOrders orders, string label, bool authenticationRejected = false)
        {
            var battle = ViewedBattle();
            if (!TurnStillCurrent(job, battle) || ViewBusy() || !job.Unchanged(battle))
            {
                DiscardStaleTurn(job);
                return;
            }

            var previous = DrawFromPatch.Schedule;
            int round = battle.Round;
            bool isFixture = job.Schedule.IsFixture;
            var movement = MakeSchedule(battle, round, isFixture);
            if (orders != null && !job.Schedule.IsLedger)
            {
                movement.Claims = Claims(battle);
                StageRoundOrders(job.Snapshot, movement, orders);
                int rejected = orders.Landings.Count(pick => !movement.Moves.ContainsKey(pick.Key.Actor.Id));
                if (rejected > 0)
                    log.Log($"第 {round} 回合：{rejected} 个选定落点在应用前失效。");
            }
            job.Schedule.Picks = orders?.Cards;
            if (job.Schedule.IsLedger)
            {
                job.Schedule.BackupCards = orders?.BackupCards;
                job.Schedule.Current = orders?.Actions;
            }
            BattleMemory.Stage(battle,job.Schedule,movement,orders);
            bool online = job.Request!=null && orders!=null;
            AiParticipation.Get(battle)?.Stage(job.Schedule,movement,online && !isFixture);
            WhaleDialogue.StageOrders(battle,job.Schedule,movement,orders!=null && (online || isFixture) ? WhaleLine.Prepare(battle,orders.Line) : null);
            bool advanced;
            committingFixtureRound = true;
            DrawFromPatch.Schedule = job.Schedule.Picks?.Count > 0 || job.Schedule.Current?.Count > 0 ? job.Schedule : null;
            try
            {
                advanced = ModReflect.CallStatic(view, "Do", job.TurnAction, "结束回合失败") is bool ok && ok;
            }
            finally
            {
                DrawFromPatch.Schedule = previous;
                committingFixtureRound = false;
                MovementSelection.Forget(battle);
            }

            if(advanced&&online&&!isFixture&&HiveCommand.InDistrict(battle)){
                try{HiveChipSettlement.Applied(battle,job.Schedule,movement);}
                catch(Exception e){Warn("据点指挥核对 "+e.GetType().Name);}
            }
            if (!isFixture) CommandLog.Record(battle,round,job.Schedule,movement,orders,
                label=="手动跳过 DeepSeek" ? "手动跳过" : job.Request?.Audit ?? "无候选或请求未启动",advanced);
            if(!advanced) log.Warning("长夜拒绝结束回合。");
            else if(job.Schedule.IsLedger) FinishLedgerTurn(job,advanced,label);
        }

        internal static void StageRoundOrders(TacticalBoard snapshot, CardSchedule plan, ModelCardOrders orders)
        {
            var reserved = new HashSet<Pos>(orders.Landings.Values);
            foreach (var offer in snapshot.MoveOffers.Values)
            {
                bool protective = snapshot.ProtectiveMoves.Contains(offer.Id);
                if (!orders.Landings.TryGetValue(offer, out var landing))
                {
                    if (!protective)
                        continue;
                    var options = snapshot.Landings[offer.Id];
                    int index = Array.FindIndex(options, p => !reserved.Contains(p));
                    if (index < 0)
                        continue;
                    landing = options[index];
                    reserved.Add(landing);
                }
                orders.Backups.TryGetValue(offer, out var backups);
                MovementSelection.TrackMovement(plan, offer, landing, backups ?? Array.Empty<Pos>(), protective);
            }
            foreach (var pair in snapshot.DevourOffers)
            {
                var actor = plan.Battle.Find(pair.Key);
                if (actor == null || actor.Intent.Kind != IntentKind.Devour)
                    continue;
                if (!orders.Devours.TryGetValue(pair.Key, out var choice))
                {
                    if (!MeatRatSurvival.Wounded(actor))
                        continue;
                    choice = pair.Value.Find(pick => pick.Prey == actor.Intent.TargetId && pick.Landing == actor.Intent.Dest)
                        ?? pair.Value[0];
                }
                plan.Devours.Add(pair.Key, new DevourOrder { Requested = choice, Protect = MeatRatSurvival.Wounded(actor) });
            }
            if (plan.Devours.Count > 0)
                MovementSelection.Remember(plan);
        }

        private void SkipFixtureTurnRequest()
        {
            var job = cardJob;
            if (job == null)
                return;
            CancelCardRequest();
            ApplyEndTurn(job, null, "手动跳过 DeepSeek");
        }

    }
}
