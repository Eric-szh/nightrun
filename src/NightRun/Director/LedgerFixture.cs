using System;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    public sealed partial class Director
    {
        internal static CardSchedule MakeLedgerSchedule(Battle battle, bool isFixture)
        {
            var plan = MakeSchedule(battle, battle.Round + 1, isFixture);
            plan.Origin = isFixture ? LedgerOrigin.Fixture : LedgerOrigin.Run;
            return plan;
        }

        private bool StartLedgerJob(Battle battle, BattleAction turnAction, bool isFixture)
        {
            // The Harmony prefix can run inside OnGUI or a board click callback.
            // Only hold the end-turn action here. Tick rechecks the room, turn and
            // player position before starting exactly one request on the main loop.
            var schedule = MakeLedgerSchedule(battle, isFixture);
            cardJob = new CardJob(schedule, turnAction) { LedgerPending = true };
            status = $"第 {battle.Round} 回合 · 正在准备账房指挥";
            log.Log(status);
            return true;
        }

        // Log method names only. Never include exception messages, request headers or the submitted key.
        internal static string LedgerFailure(string stage, Exception error)
        {
            string method = (error.StackTrace ?? "").Split('\n')[0].Trim();
            int end = method.IndexOf('(');
            method = end > 0 ? method.Substring(0, Math.Min(end, 96)) : "";
            return stage + "失败（" + error.GetType().Name + "）" + (method.Length == 0 ? "" : " · " + method);
        }

        private void BeginLedgerRequest(CardJob job)
        {
            if (!ReferenceEquals(job, cardJob) || !job.LedgerPending) return;
            var battle = job.Schedule.Battle;
            if (!job.Unchanged(battle))
            {
                CancelCardRequest();
                DiscardStaleTurn(job);
                return;
            }
            job.LedgerPending = false;
            string stage = "读取装备栏";
            string fallback = null;
            try
            {
                int? selected = null;
                try { selected = ModReflect.GetStatic<int>(view, "_hand"); }
                catch (Exception error) { log.Warning(LedgerFailure(stage, error)); }
                const bool online=true;
                var snapshot = LedgerSelection.Prepare(battle, () => LedgerSelection.Project(battle, selected),
                    online, step => stage = step, error =>
                    {
                        log.Warning(LedgerFailure(stage, error));
                    }, out var bytes);
                job.Snapshot = snapshot;
                if (snapshot.PreviewErrors > 0)
                    log.Warning($"账房 第 {battle.Round} 回合 · {snapshot.PreviewErrors} 次行动预演失败，相关单位保留原版");
                if (!snapshot.HasLedgerChoice) AiParticipation.Get(battle)?.Exclude();
                if (!snapshot.HasLedgerChoice)
                    fallback = "本轮无可选行动，下轮无可选牌" + (string.IsNullOrEmpty(snapshot.LedgerSummary) ? "" : " · " + snapshot.LedgerSummary);
                else
                {
                    stage = "设置认证头";
                    if (!connected) throw new ArgumentException();
                    job.Request = new DeepSeekRequest(null, bytes, step => stage = step);
                }
            }
            catch (Exception error)
            {
                log.Warning($"账房 第 {battle.Round} 回合 · " + LedgerFailure(stage, error));
                fallback = stage + "失败（" + error.GetType().Name + "）";
                if (stage == "设置认证头")
                {
                    fallback += " · 请重新载入密钥";
                }
            }
            if (fallback == null) return;
            // Never resubmit on a transport error or retry the native turn after it has begun.
            CancelCardRequest();
            try { ApplyEndTurn(job, null, fallback); }
            finally { if (stage == "设置认证头") InvalidateApiKey(); }
        }

        private void FinishLedgerTurn(CardJob job, bool advanced, string label)
        {
            var plan = job.Schedule;
            var b = plan.Battle;
            string detail = LedgerSelection.Report(plan, out int adopted);
            int requested = plan.Picks?.Count ?? 0;
            int first = plan.Picks?.Count(pair => LedgerSelection.Adopted(plan, b.Find(pair.Key), pair.Value)) ?? 0;
            string current = "";
            if (plan.Current?.Count > 0)
            {
                int done = plan.Current.Values.Count(a => a.Success);
                int backups = plan.Current.Values.Count(a => a.Success && a.Used == a.Backup);
                current = $"本轮行动 {done}/{plan.Current.Count} · 备选成功 {backups}";
                string report = LedgerActions.Report(plan.Current);
                log.Log($"账房 第 {plan.Round - 1} 回合 · {current} · {report.Replace("\n", " / ")}");
            }
            string summary = !advanced ? "原版拒绝结束回合" :
                b.IsOver ? "战斗已结束" : b.Cleared ? "账房已清场" :
                requested == 0 ? "下轮原版抽牌" : $"第 {b.Round} 回合采纳 {adopted}/{requested} 张 · 首选 {first} · 备选 {adopted - first}";
            status = (current.Length > 0 ? current + " · " : "") + summary + " · " + label;
            log.Log($"账房 {status} · {detail.Replace("\n", " / ")}");
        }

    }
}
