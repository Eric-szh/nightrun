using System;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    [HarmonyPatch("NightRun.ChallengeWindow", "Button", MethodType.Normal)]
    internal static class ChallengeBridge
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Challenge == null);

        internal static Director Active;

        internal static void Postfix(object ____card, RectTransform ____win, bool ____intro, string ____diffIntro)
        {
            if (!ReferenceEquals(Active, null) && !ReferenceEquals(____win, null) && ____card != null && !____intro && ____diffIntro == null)
                Active.DrawChallengeOption(____card, ____win);
        }
    }

    [HarmonyPatch("NightRun.ChallengeWindow", "Confirm", MethodType.Normal)]
    internal static class ChallengeConfirm
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Challenge == null);

        internal static void Prefix() { HiveChallenge.Confirm(); ChallengeBridge.Active?.ConfirmChallenge(); }
    }

    [HarmonyPatch("NightRun.ChallengeWindow", "Close", MethodType.Normal)]
    internal static class ChallengeClose
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Challenge == null);

        internal static void Prefix() { HiveChallenge.Discard(); ChallengeBridge.Active?.DiscardChallenge(); }
    }

    public sealed partial class Director
    {
        private bool? challengeDraft;
        private bool challengeLedger;
        private bool liveLedger;
        private bool AnyLive => liveHive || liveCards || liveLedger;

        internal static bool SupportedSite(string site) => site == Sites.RatId || site == Sites.CartelId;

        private bool SelectedSite(bool ledger) => ledger ? liveLedger : liveCards;
        private RectTransform challengeWindow;
        private bool openedForKey;

        internal void DrawChallengeOption(object card, RectTransform window)
        {
            try
            {
                // Native draws several buttons per window. The extra button also calls this hook.
                if (ReferenceEquals(window, challengeWindow)) return;
                string site = ModReflect.Get<string>(card, "Id");
                if (!SupportedSite(site)) return;
                bool ledger = site == Sites.CartelId;
                if (challengeLedger != ledger) challengeDraft = null;
                challengeLedger = ledger;
                if (!ready) Bind();
                if (!ready) return;
                challengeWindow = window;
                bool selected = challengeDraft ?? SelectedSite(ledger);
                challengeDraft = selected;
                string text = "流窜AI指挥 · " + (!selected ? "关" : !connected ? "待连接" : "开");
                // Use the native title strip. This option must never enter ChallengePick.Entries().
                ModReflect.CallStatic("NightRun.ChallengeWindow", "Button",
                    856f, 12f, 198f, 32f, text, selected, true, (Action)(() =>
                    {
                        if (initialized && window != null && window == challengeWindow && challengeDraft.HasValue)
                            UpdateChallengeSetting(!challengeDraft.Value, ledger);
                    }));
                ModReflect.CallStatic("NightRun.ChallengeWindow", "Button",
                    1064f, 12f, 98f, 32f, "AI 设置", false, true, (Action)(() =>
                    {
                        if (window != null && window == challengeWindow && challengeDraft.HasValue) OpenAiSettings();
                    }));
                if (selected) DrawRewardPreview(ModReflect.GetStatic<ChallengePick>("NightRun.ChallengeWindow","_pick"));
            }
            catch (Exception ex)
            {
                log.Warning("流窜AI指挥入口加载失败。" + ex.GetType().Name);
            }
        }

        internal void OpenAiSettings()
        {
            if (!initialized || show || cardJob != null) return;
            if (!ready) Guard(Bind);
            openedForKey = true;
            OpenPanel();
        }

        internal void ConfirmChallenge()
        {
            if (!challengeDraft.HasValue) return;
            bool enabled = challengeDraft.Value;
            if (challengeLedger) liveLedger = enabled;
            else liveCards = enabled;
            log?.Log((challengeLedger ? "卡特尔集团" : "鼠患储藏区") + " · 流窜AI指挥" + (!enabled ? "已关闭" :
                !connected ? "等待连接，暂由原版接管" : "已开启，跟随本局难度"));
        }

        internal void DiscardChallenge()
        {
            challengeDraft = null;
            challengeLedger = false;
            challengeWindow = null;
            if (openedForKey)
            {
                ClosePanel();
            }
        }

        private void RefreshChallenge()
        {
            if (!challengeDraft.HasValue || challengeWindow == null) return;
            try { ModReflect.CallStatic("NightRun.ChallengeWindow", "Redraw"); }
            catch (Exception ex) { log.Warning("难度窗口刷新失败 " + ex.GetType().Name); }
        }

        private void UpdateChallengeSetting(bool enabled, bool ledger)
        {
            if (challengeDraft.HasValue)
                challengeDraft = enabled;
            else
            {
                if (!enabled && cardJob?.Schedule.IsFixture == false && cardJob.Schedule.IsLedger == ledger)
                    SkipFixtureTurnRequest();
                if (ledger) liveLedger = enabled;
                else liveCards = enabled;
            }
            if (enabled && !connected)
            {
                if (!show) openedForKey = true;
                OpenPanel();
                status = "请连接 DeepSeek。未载入时按原版推进。";
            }
            else
                status = (ledger ? "卡特尔账房" : "肉鼠最终战") + (enabled ? "将在结束回合后请求 DeepSeek。" : "已关闭指挥。");
            RefreshChallenge();
        }
    }
}
