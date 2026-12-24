#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {

        private static void CampPlainNight() { PlainNight(Sites.ScavId); }
        private static void RatPlainNight() { PlainNight(Sites.RatId); }
        private static void PlainNight(string site)
        {
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[site] = TonightKind.None;
        }

        private static readonly string[] SrSites = { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId, Sites.UpperId };


        private const ulong SrSeed = 7697500125929164416UL;

        private static string SrLine(bool ok, string s) { s = (ok ? "对" : "不对") + "：" + s; ProbeLog.Line("[site-rules] " + s); return s; }


        private static bool SrBoard(string site)
        {
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            TargetBoard.DevShowSite = site == Sites.UpperId ? site : null;
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[site] = TonightKind.None;
            RunSession.DevSetChallenge(TargetBoard.ById(site), new string[0]);
            return true;
        }

        private static void AddSiteRulesSteps()
        {
            _room = "site-rules";

            MCheck("sr-report", "目标板：情报里的报信规则那一行只有卡特尔散货点有", () =>
            {
                string head = "情报 " + Loc.T("nightrun.cartel.row_alarm") + "｜", full = head + Loc.T("nightrun.cartel.report_rule");
                bool ok = true;
                var got = new List<string>();
                foreach (string site in SrSites)
                {
                    if (!SrBoard(site)) return "不对：" + _why;
                    if (!RunSession.DevBoardSelect(site)) return "不对：目标板选不了 " + site;
                    int n = TargetBoard.DevTexts.Count(s => s.StartsWith(head)), same = TargetBoard.DevTexts.Count(s => s == full);
                    int want = site == Sites.CartelId ? 1 : 0;
                    ok &= n == want && same == want && TargetBoard.DevTexts.Any(s => s.StartsWith("情报 "));
                    got.Add(site + " " + n + " 行（要 " + want + "）");
                }
                TargetBoard.DevShowSite = null;
                return SrLine(ok, string.Join("，", got.ToArray()));
            });

            MCheck("sr-backpack", "背包几率临时设成 100、原版说有资格：出发后只有贼窝的箱子里有背包，一只", () => SrWithPack(pack =>
            {
                bool ok = true;
                var got = new List<string>();
                foreach (string site in SrSites)
                {
                    if (!SrBoard(site)) return "不对：" + _why;
                    RunSession.SetScouted(TargetBoard.ById(site), false);
                    RunSession.DevDropStoredBoxes(TargetBoard.ById(site), true);
                    if (!RunSession.DevGo(site)) return "不对：出发不了 " + site;
                    int n = SrCount(RunSession.DevRoute, pack), want = site == Sites.DenId ? 1 : 0;
                    ok &= n == want;
                    got.Add(site + " " + n + " 只（要 " + want + "）");
                }
                return SrLine(ok, pack + "：" + string.Join("，", got.ToArray()));
            }));

            MCheck("sr-backpack-scout", "踩过点：预先看到的箱子里贼窝有背包、营地没有；同一个种子不照存的放、出发时重抽，箱子一件不差", () => SrWithPack(pack =>
            {
                bool ok = true;
                var got = new List<string>();
                foreach (string site in new[] { Sites.DenId, Sites.ScavId })
                {
                    if (!SrBoard(site)) return "不对：" + _why;
                    LocationCard card = TargetBoard.ById(site);
                    RunSession.DevSetScoutSeed(card);
                    RunSession.DevFixScoutSeed(card, SrSeed);
                    if (RunSession.ScoutPreview(card, TargetBoard.ReadAlert(card, RunSession.DevCfg)) == null) return "不对：踩点预先看不了 " + site;
                    string seen = RunSession.DevStoredBoxes(card);
                    RunSession.DevDropStoredBoxes(card, false);
                    if (!RunSession.DevGo(site)) return "不对：出发不了 " + site;
                    string now = RunSession.DevBoxesNow;
                    bool has = seen.Contains(pack), want = site == Sites.DenId;
                    ok &= has == want && SrCount(RunSession.DevRoute, pack) == (want ? 1 : 0) && seen.Length > 0 && seen == now;
                    got.Add(site + " 踩点看到背包 " + has + "（要 " + want + "）、和出发时一样 " + (seen == now) + (seen == now ? "" : "\n看到 " + seen + "\n出发 " + now));
                }
                return SrLine(ok, pack + "：" + string.Join("；", got.ToArray()));
            }));

            MCheck("sr-reploss", "“袭击卡特尔不损失声望”勾着时只有卡特尔这一趟不扣，没勾哪儿都照扣", () =>
            {
                bool was = RunSession.DevCfg.CartelNoRepLoss, ok = true;
                var got = new List<string>();
                try
                {
                    foreach (string site in SrSites)
                    {
                        if (!SrBoard(site)) return "不对：" + _why;
                        if (!RunSession.DevGo(site)) return "不对：出发不了 " + site;
                        RunSession.DevCfg.CartelNoRepLoss = true;
                        bool on = RunSession.RepLossFree;
                        RunSession.DevCfg.CartelNoRepLoss = false;
                        bool off = RunSession.RepLossFree;
                        bool want = site == Sites.CartelId;
                        ok &= on == want && !off;
                        got.Add(site + " 勾着 " + on + "（要 " + want + "）、没勾 " + off + "（要 False）");
                    }
                }
                finally { RunSession.DevCfg.CartelNoRepLoss = was; }
                RunSession.DevAbandonRoom();
                return SrLine(ok, string.Join("，", got.ToArray()));
            });
        }

        private static int SrCount(Route r, string id)
        {
            int n = 0;
            foreach (RouteNode x in r.Nodes) if (x.Boxes != null) foreach (List<BoxItem> box in x.Boxes) n += box.Count(b => b.Id == id);
            return n;
        }


        private static string SrWithPack(Func<string, string> body)
        {
            PlayerStore ps = PlayerStore.Instance;
            if (ps == null) return "不对：没有 PlayerStore";
            bool satchel = ps.dumpingGroundSatchelFound, kids = ps.dumpingGroundKidsBackpackFound;
            int chance = RunSession.DevCfg.DenBackpackChance;
            ps.dumpingGroundSatchelFound = ps.dumpingGroundKidsBackpackFound = false;
            RunSession.DevCfg.DenBackpackChance = 100;
            try
            {
                string pack = GameBridge.EligibleBackpackFind();
                return pack == null ? "不对：清了标记原版还是说没有背包可出" : body(pack);
            }
            finally
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCfg.DenBackpackChance = chance;
                ps.dumpingGroundSatchelFound = satchel;
                ps.dumpingGroundKidsBackpackFound = kids;
            }
        }
    }

    internal static partial class RunSession
    {

        internal static void DevFixScoutSeed(LocationCard card, ulong seed)
        {
            ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), Scouting.SeedText(seed));
            _previewKey = null;
        }


        internal static void DevDropStoredBoxes(LocationCard card, bool seed)
        {
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            if (seed) ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), "");
            _previewKey = null;
        }
    }
}
#endif
