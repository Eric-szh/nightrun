#pragma warning disable CS0618
#if !NR_RELEASE

using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;
using UnityEngine;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static int CalmToday() { return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0; }
        private static int CalmData(string key) { return ModHelper.GetModDataInt(NightRunMod.Id, key, 0); }
        private static NetworkUpgrade CalmNu(string site) { return ModHelper.GetNetworkUpgrade(WildCalm.UpgradeId(site)); }
        private static int CalmAlert(string site) { return TargetBoard.ReadAlert(TargetBoard.ById(site), RunSession.DevCfg); }

        private static void CalmSet(string site, int alert, int day, int steps)
        {
            ModHelper.SetModDataInt(NightRunMod.Id, site + ".alert", alert);
            ModHelper.SetModDataInt(NightRunMod.Id, site + ".alert_day", day);
            ModHelper.SetModDataInt(NightRunMod.Id, site + ".calm_n", steps);
            ModHelper.SetModDataInt(NightRunMod.Id, site + ".calm_day", CalmToday());
        }


        internal static string CalmOpen(string site, out bool ok)
        {
            bool shown, enabled;
            string text;
            WildNetworkUI.Open(true);
            ok = CalmSelect(site, out shown, out enabled, out text);
            if (!ok) return "面板里没有 " + site + " 的条目";
            Canvas.ForceUpdateCanvases();
            Object.FindObjectOfType<WildNetworkFrame>().scroll.verticalNormalizedPosition = 0f;
            ProbeLog.Line("[平息风声] 面板开着：" + text);
            return "面板开着：" + text;
        }

        private static void CalmMoney(int favor, int cash)
        {
            PlayerStore.Instance.wildFavor = favor;
            PlayerStore.Instance.playerCash = cash;
        }


        private static bool CalmSelect(string site, out bool shown, out bool enabled, out string text)
        {
            return CalmSelectId(WildCalm.UpgradeId(site), out shown, out enabled, out text);
        }

        private static bool CalmSelectId(string id, out bool shown, out bool enabled, out string text)
        {
            shown = enabled = false;
            text = "";
            if (!WildNetworkUI.IsOpen) WildNetworkUI.Open(true);
            WildNetworkSlot slot = Object.FindObjectsOfType<WildNetworkSlot>().FirstOrDefault(s => s.id == id);
            WildNetworkFrame frame = Object.FindObjectOfType<WildNetworkFrame>();
            if (slot == null || frame == null) return false;
            slot.onClick(slot.id);
            shown = frame.useButton.gameObject.activeSelf;
            enabled = shown && frame.useButton.interactable;
            text = (frame.infoTitle.text + " / " + frame.infoDescription.text + " / " + frame.infoMessage.text + (shown ? " / " + frame.usePrice.text : "")).Replace("\n", " ");
            return true;
        }


        private static string CalmBuy(string site, out bool ok)
        {
            ok = false;
            bool shown, enabled;
            string text;
            if (!CalmSelect(site, out shown, out enabled, out text)) return "面板里没有 " + site + " 的格子";
            if (!enabled) return "按钮点不了：" + text;
            int price = CalmNu(site).GetCost();
            int favor = PlayerStore.Instance.wildFavor, cash = (int)PlayerStore.Instance.playerCash;
            Object.FindObjectOfType<WildNetworkFrame>().useButton.onClick.Invoke();
            int favorPaid = favor - PlayerStore.Instance.wildFavor, cashPaid = cash - (int)PlayerStore.Instance.playerCash;
            ok = favorPaid == Mathf.Min(favor, price) && cashPaid == price - favorPaid;
            return "价 " + price + "，扣恩惠 " + favorPaid + "、现金 " + cashPaid;
        }

        private static void AddCalmSteps(bool reload)
        {
            _room = "calm";
            KeepAfterLeave = true;

            _steps.Add(new Step
            {
                Slug = "calm-home", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });

            if (reload) { AddCalmReloadSteps(); return; }

            MCheck("calm-set", "摆好五个地点的戒备（鼠患 2、营地 0、贼窝锁着、卡特尔 1、上层区 2）：价钱 100、营地灰着、贼窝 200、上层区能买，名字不缺字", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                int today = CalmToday();
                CalmSet(Sites.RatId, 2, today - 1, 0);
                CalmSet(Sites.ScavId, 0, today, 0);
                CalmSet(Sites.DenId, 3, today + RunSession.DevCfg.AlertLockDays, 0);
                CalmSet(Sites.CartelId, 1, today, 0);
                CalmSet(Sites.UpperId, 2, today, 0);
                CalmMoney(60, 5000);
                WildCalm.SyncAll();
                string[] sites = { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId, Sites.UpperId };
                if (sites.Any(s => CalmNu(s) == null)) return "不对：存档里缺条目";
                var seen = sites.Select(s => CalmNu(s).GetLocalizedTitle() + " 价 " + CalmNu(s).cost + "（面板 " + CalmNu(s).GetCost() + "） state " + CalmNu(s).state).ToArray();
                bool ok = CalmNu(Sites.RatId).cost == 100 && CalmNu(Sites.RatId).state == 1
                    && CalmNu(Sites.ScavId).state == 2 && CalmNu(Sites.DenId).cost == 200 && CalmNu(Sites.DenId).state == 1
                    && CalmNu(Sites.CartelId).cost == 100
                    && CalmNu(Sites.UpperId).cost == 100 && CalmNu(Sites.UpperId).state == 1
                    && sites.All(s => !CalmNu(s).GetLocalizedTitle().Contains("nightrun.") && !CalmNu(s).GetLocalizedDescription().Contains("nightrun."));
                return (ok ? "对" : "不对") + "：" + string.Join("；", seen);
            });

            _steps.Add(new Step
            {
                Slug = "calm-panel", Name = "王尔德面板：鼠患那一条", Pause = 1f,
                Look = "人脉面板'夜行'一块：夜行保险加四条'平息风声'；营地那条绿框、没价钱牌；右边是'平息风声（鼠患储藏区）'、说明、'当前戒备 2 档。'、解锁按钮和价钱",
                Stage = () =>
                {
                    bool shown, enabled; string text;
                    WildNetworkUI.Open(true);
                    if (!CalmSelect(Sites.RatId, out shown, out enabled, out text)) return Fail("面板里没有鼠患那一条");
                    WildNetworkFrame frame = Object.FindObjectOfType<WildNetworkFrame>();
                    Canvas.ForceUpdateCanvases();
                    frame.scroll.verticalNormalizedPosition = 0f;
                    return true;
                },
                Check = () =>
                {
                    bool shown, enabled; string text;
                    bool found = CalmSelect(Sites.RatId, out shown, out enabled, out text);
                    return (found && enabled ? "对" : "不对") + "：" + text;
                }
            });

            MCheck("calm-buy", "鼠患连买两次：先扣恩惠不够扣现金；2 → 1 → 0 档，记的日子不动；价 100 → 150 → 225；别的地点价不变", () =>
            {
                int day = CalmData(Sites.RatId + ".alert_day");
                bool ok1, ok2;
                string a = CalmBuy(Sites.RatId, out ok1);
                int alert1 = CalmAlert(Sites.RatId), cost1 = CalmNu(Sites.RatId).cost, state1 = CalmNu(Sites.RatId).state;
                int later = Economy.CurrentAlert(CalmData(Sites.RatId + ".alert"), day, day + RunSession.DevCfg.AlertDecayDays, RunSession.DevCfg);
                string b = CalmBuy(Sites.RatId, out ok2);
                int alert2 = CalmAlert(Sites.RatId), cost2 = CalmNu(Sites.RatId).cost, state2 = CalmNu(Sites.RatId).state;
                bool ok = ok1 && ok2 && alert1 == 1 && cost1 == 150 && state1 == 1 && later == 0 && alert2 == 0 && cost2 == 225 && state2 == 2
                    && CalmData(Sites.RatId + ".alert_day") == day && CalmNu(Sites.CartelId).cost == 100;
                return (ok ? "对" : "不对") + "：第一次 " + a + " → " + alert1 + " 档、下次 " + cost1 + "（到第 " + (day + 3) + " 天 " + later + " 档）；第二次 " + b + " → " + alert2 + " 档、下次 " + cost2 + "、state " + state2
                    + "；卡特尔价 " + CalmNu(Sites.CartelId).cost;
            });

            _steps.Add(new Step
            {
                Slug = "calm-quiet", Name = "戒备 0 的那一条", Pause = 0.5f,
                Look = "右边写'那里眼下风平浪静。'，没有解锁按钮",
                Stage = () => { bool s, e; string t; return CalmSelect(Sites.RatId, out s, out e, out t); },
                Check = () =>
                {
                    bool shown, enabled; string text;
                    CalmSelect(Sites.RatId, out shown, out enabled, out text);
                    return (!shown && text.Contains(Loc.T("nightrun.calm.quiet")) ? "对" : "不对") + "：" + text;
                }
            });

            _steps.Add(new Step
            {
                Slug = "calm-locked", Name = "锁着的贼窝", Pause = 0.5f,
                Look = "说明写'当前戒备 3 档，锁定中（3 天后解锁），价格翻倍。'，价钱是别处的两倍",
                Stage = () => { bool s, e; string t; return CalmSelect(Sites.DenId, out s, out e, out t); },
                Check = () =>
                {
                    bool shown, enabled; string text;
                    CalmSelect(Sites.DenId, out shown, out enabled, out text);
                    return (enabled && !text.Contains("nightrun.") ? "对" : "不对") + "：" + text;
                }
            });

            MCheck("calm-unlock", "锁着买一次：锁解开、2 档、记在今天；3 天后 1 档", () =>
            {
                bool paid;
                string a = CalmBuy(Sites.DenId, out paid);
                int today = CalmToday(), day = CalmData(Sites.DenId + ".alert_day");
                int later = Economy.CurrentAlert(CalmData(Sites.DenId + ".alert"), day, today + 3, RunSession.DevCfg);
                bool ok = paid && CalmAlert(Sites.DenId) == 2 && day == today && later == 1 && CalmNu(Sites.DenId).cost == 150;
                return (ok ? "对" : "不对") + "：" + a + " → " + CalmAlert(Sites.DenId) + " 档，记在第 " + day + " 天（今天 " + today + "），3 天后 " + later + " 档，下次 " + CalmNu(Sites.DenId).cost;
            });

            MCheck("calm-poor", "恩惠加现金不够：按钮点不了，戒备不变", () =>
            {
                CalmMoney(10, 20);
                bool shown, enabled; string text;
                bool found = CalmSelect(Sites.CartelId, out shown, out enabled, out text);
                bool ok = found && shown && !enabled && CalmAlert(Sites.CartelId) == 1;
                return (ok ? "对" : "不对") + "：" + text + "；按钮亮 " + enabled;
            });

            AddUpperUnlockSteps();

            MCheck("calm-save", "关面板、存档", () =>
            {
                WildNetworkUI.Close();
                CalmMoney(1000, 5000);
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·平息风声] " + t), out saved);
                return (saved ? "对" : "不对") + "：" + s;
            });
        }


        private static void AddOutStep(string slug)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "从店里出门", Shot = false, Pause = 6f,
                Stage = () => { WildNetworkUI.Close(); return BdDo(0, "出门", "goto night"); }
            });
        }


        private static bool UpperBoard(bool open)
        {
            WildNetworkUI.Close();
            TargetBoard.DevShowSite = open ? Sites.UpperId : null;
            TargetBoard.ForgetTonight();
            return RunSession.Active && RunSession.DevStage("board", 0) && RunSession.DevBoardSelect(Sites.UpperId);
        }

        private static void AddUpperUnlockSteps()
        {
            string id = Aftermath.UpperUpgradeId;
            AddOutStep("upper-out-1");

            _steps.Add(new Step
            {
                Slug = "upper-board-locked", Name = "目标板，上层区储藏室还没开通", Pause = 1f,
                Look = "上层区储藏室的站牌压暗、第二行黄字'未开通'；浮窗最后一行'解锁'写'可在王尔德的人脉面板中开通。'；'出发''挑战'两个按钮都是暗的",
                Stage = () => { Aftermath.DevUpperReal = true; return UpperBoard(false) || Fail("目标板选不了没开通的上层区储藏室"); },
                Check = () =>
                {
                    LocationCard c = TargetBoard.ById(Sites.UpperId);
                    string all = string.Join("\n", TargetBoard.DevTexts.ToArray());
                    bool went = RunSession.DevGo(Sites.UpperId);
                    bool ok = c.Locked && !TargetBoard.DevGoUsable && !went && all.Contains("（未开通）")
                        && all.Contains(Loc.T("nightrun.run.ins_unlock_hint")) && TargetBoard.FirstOpen() != c;
                    return (ok ? "对" : "不对") + "：锁着 " + c.Locked + "，出发亮 " + TargetBoard.DevGoUsable + "，硬走出发 " + went + "；" + all.Replace("\n", " / ");
                }
            });

            _steps.Add(new Step
            {
                Slug = "upper-home-1", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });

            _steps.Add(new Step
            {
                Slug = "upper-panel-locked", Name = "王尔德面板：上层区储藏室，没买", Pause = 1f,
                Look = "人脉面板'夜行'一块里有'上层区储藏室'一条；右边写标题、说明、解锁按钮和价钱",
                Stage = () =>
                {
                    CalmMoney(60, 5000);
                    bool shown, enabled; string text;
                    WildNetworkUI.Open(true);
                    if (!CalmSelectId(id, out shown, out enabled, out text)) return Fail("面板里没有上层区储藏室那一条");
                    Canvas.ForceUpdateCanvases();
                    Object.FindObjectOfType<WildNetworkFrame>().scroll.verticalNormalizedPosition = 0f;
                    return true;
                },
                Check = () =>
                {
                    bool shown, enabled; string text;
                    bool found = CalmSelectId(id, out shown, out enabled, out text);
                    NetworkUpgrade nu = ModHelper.GetNetworkUpgrade(id);
                    bool ok = found && enabled && nu != null && !nu.IsUnlocked() && nu.cost == 1000 && !text.Contains("nightrun.");
                    return (ok ? "对" : "不对") + "：" + text + "；标价 " + (nu != null ? nu.cost : -1);
                }
            });

            MCheck("upper-buy", "点解锁：先扣恩惠不够扣现金，扣的和面板价一样；买完算开通", () =>
            {
                bool shown, enabled; string text;
                if (!CalmSelectId(id, out shown, out enabled, out text) || !enabled) return "不对：按钮点不了：" + text;
                int price = ModHelper.GetNetworkUpgrade(id).GetCost();
                int favor = PlayerStore.Instance.wildFavor, cash = (int)PlayerStore.Instance.playerCash;
                Object.FindObjectOfType<WildNetworkFrame>().useButton.onClick.Invoke();
                int favorPaid = favor - PlayerStore.Instance.wildFavor, cashPaid = cash - (int)PlayerStore.Instance.playerCash;
                bool ok = favorPaid == Mathf.Min(favor, price) && cashPaid == price - favorPaid && Aftermath.Unlocked(Aftermath.UpperUpgradeId);
                return (ok ? "对" : "不对") + "：价 " + price + "，扣恩惠 " + favorPaid + "、现金 " + cashPaid + "，开通 " + Aftermath.Unlocked(Aftermath.UpperUpgradeId);
            });

            _steps.Add(new Step
            {
                Slug = "upper-panel-bought", Name = "王尔德面板：上层区储藏室，买完", Pause = 1f,
                Look = "同一条变成已购的样子，没有解锁按钮",
                Stage = () => { bool s, e; string t; return CalmSelectId(id, out s, out e, out t); },
                Check = () =>
                {
                    bool shown, enabled; string text;
                    bool found = CalmSelectId(id, out shown, out enabled, out text);
                    return (found && !enabled ? "对" : "不对") + "：" + text;
                }
            });

            AddOutStep("upper-out-2");

            _steps.Add(new Step
            {
                Slug = "upper-board-open", Name = "目标板，上层区储藏室开通以后", Pause = 1f,
                Look = "上层区储藏室的站牌不暗、没有'未开通'；浮窗没有'解锁'那一行；'出发'是青底亮的",
                Stage = () => UpperBoard(true) || Fail("目标板选不了开通后的上层区储藏室"),
                Check = () =>
                {
                    LocationCard c = TargetBoard.ById(Sites.UpperId);
                    bool ok = c.Open && TargetBoard.DevGoUsable;
                    TargetBoard.DevShowSite = null;
                    return (ok ? "对" : "不对") + "：开放 " + c.Open + "，出发亮 " + TargetBoard.DevGoUsable;
                }
            });

            _steps.Add(new Step
            {
                Slug = "upper-home-2", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });
        }

        private static void AddCalmReloadSteps()
        {
            MCheck("upper-loaded", "读档后上层区储藏室还是开通的", () =>
            {
                Aftermath.DevUpperReal = true;
                bool ok = Aftermath.Unlocked(Aftermath.UpperUpgradeId);
                Aftermath.DevUpperReal = false;
                return (ok ? "对" : "不对") + "：开通 " + ok;
            });

            MCheck("calm-loaded", "读档后四条还在面板里，价钱、能不能买和存档前一样", () =>
            {
                string[] sites = { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId };
                bool shown, enabled; string text;
                var missing = sites.Where(s => !CalmSelect(s, out shown, out enabled, out text)).ToArray();
                if (missing.Length > 0) return "不对：面板里没有 " + string.Join("、", missing);
                bool ok = CalmNu(Sites.RatId).cost == 225 && CalmNu(Sites.RatId).state == 2 && CalmAlert(Sites.RatId) == 0
                    && CalmNu(Sites.DenId).cost == 150 && CalmNu(Sites.DenId).state == 1 && CalmAlert(Sites.DenId) == 2
                    && CalmNu(Sites.CartelId).cost == 100 && CalmAlert(Sites.CartelId) == 1;
                string seen = string.Join("；", sites.Select(s => s + " " + CalmAlert(s) + " 档、价 " + CalmNu(s).cost + "、state " + CalmNu(s).state).ToArray());
                WildNetworkUI.Close();
                return (ok ? "对" : "不对") + "：" + seen;
            });


            LocationCard card = null;
            RunSession.ScoutView before = null, after = null;
            string a = null, boxesBefore = null, boxesAfter = null;
            bool paid = false, dropped = false;
            _steps.Add(new Step
            {
                Slug = "calm-scout-buy", Name = "营地踩过点、2 档：看过箱子后买降一档", Shot = false,
                Stage = () =>
                {
                    card = TargetBoard.ById(Sites.ScavId);
                    CalmSet(Sites.ScavId, 2, CalmToday(), 0);
                    CalmMoney(1000, 5000);
                    WildCalm.SyncAll();
                    ulong seed = RunSession.DevSetScoutSeed(card);
                    TargetBoard.DevTonight.Clear();
                    TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                    RunSession.DevSetChallenge(card, new string[0]);
                    before = RunSession.ScoutPreview(card, CalmAlert(Sites.ScavId));
                    boxesBefore = RunSession.DevStoredBoxes(card);
                    a = CalmBuy(Sites.ScavId, out paid);
                    WildNetworkUI.Close();
                    dropped = string.IsNullOrEmpty(RunSession.DevStoredBoxes(card)) && RunSession.ScoutSeedOf(card) == seed;
                    after = RunSession.ScoutPreview(card, CalmAlert(Sites.ScavId));
                    boxesAfter = RunSession.DevStoredBoxes(card);
                    return true;
                }
            });

            AddOutStep("calm-scout-out");

            MCheck("calm-scout", "营地踩过点、2 档：看过箱子后降一档，箱子重抽；出发后进房的人和箱子跟看到的一样", () =>
            {
                if (!RunSession.Active || !RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Dictionary<int, List<string>> seen = RunSession.DevScoutPeople, now = RunSession.DevPeopleNow;
                bool people = seen != null && now != null && seen.Count == now.Count && seen.All(kv => now.ContainsKey(kv.Key) && kv.Value.SequenceEqual(now[kv.Key]));
                bool boxes = RunSession.DevBoxesNow == boxesAfter;
                bool ok = paid && before != null && after != null && dropped && !string.IsNullOrEmpty(boxesAfter) && boxesAfter != boxesBefore && people && boxes;
                RunSession.DevAbandonRoom();
                return (ok ? "对" : "不对") + "：" + a + "，戒备 " + CalmAlert(Sites.ScavId) + "；买后存的箱子清掉 " + dropped + "；重抽后和原来" + (boxesAfter != boxesBefore ? "不一样" : "一样")
                    + "；出发后人一致 " + people + "、箱子一致 " + boxes + "\n买前 " + boxesBefore + "\n买后 " + boxesAfter;
            });

            _steps.Add(new Step
            {
                Slug = "calm-back", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });
        }
    }
}
#endif
