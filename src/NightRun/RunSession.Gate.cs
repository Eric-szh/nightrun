using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {
        internal const string ScavKey = "nightrun.scav_open";
        internal const string Tier1Key = "nightrun.tier1_open";




        internal static string BossClearedKey(string siteId)
        {
            if (siteId == Sites.RatId) return "nightrun.boss_cleared_rat";
            if (siteId == Sites.ScavId) return "nightrun.boss_cleared_scav";
            if (siteId == Sites.DenId) return "nightrun.boss_cleared_den";
            if (siteId == Sites.UpperId) return UpperClearedKey;
            if (siteId == Sites.CartelId) return "nightrun.boss_cleared_cartel";
            return null;
        }





        internal static bool BossClearedAt(string siteId)
        {
            if (NRD.DirectorHost.Native)
            {
                bool outcome = default;
                if (!NRD.HiveCleared.Allow(siteId, 0, ref outcome)) return outcome;
            }
            string key = BossClearedKey(siteId);
            if (key == null) return false;
            if (DevTreatCleared()) return true;
            bool cleared = false;
            ProbeLog.Try("读难关房打通过没有", () =>
            {
                if (ModHelper.GetModDataInt(NightRunMod.Id, key, 0) > 0) { cleared = true; return; }
                string itemId, prizeKey;
                if (PrizeOf(siteId, out itemId, out prizeKey) && ModHelper.GetModDataInt(NightRunMod.Id, prizeKey, 0) > 0) cleared = true;
            });
            return cleared;
        }




        internal static string ChallengeCapKey(string siteId)
        {
            string key = BossClearedKey(siteId);
            return key == null ? null : key.Replace(".boss_cleared_", ".challenge_cap_");
        }





        internal static int ChallengeCapAt(string siteId)
        {
            if (NRD.DirectorHost.Native)
            {
                int outcome = default;
                if (!NRD.HiveLimit.Allow(siteId, ref outcome)) return outcome;
            }
            if (!BossClearedAt(siteId)) return 0;
            int max = Challenge.MaxPoints(siteId, Cfg);
            if (DevTreatCleared()) return max;
            int cap = 0;
            ProbeLog.Try("读挑战上限", () =>
            {
                string key = ChallengeCapKey(siteId);
                cap = ModHelper.GetModDataInt(NightRunMod.Id, key, 0);
                if (cap > 0) return;
                cap = Math.Min(max, Cfg.ChallengeCapOld);
                ModHelper.SetModDataInt(NightRunMod.Id, key, cap);
                ProbeLog.Line("[挑战] 以前打通过、还没有上限：" + key + " 写 " + cap);
            });
            return Math.Min(cap, max);
        }





        private static bool DevTreatCleared()
        {
            if (!NightRunMod.Dev) return false;
            if (DevInspect.Running) return DevInspect.CurrentSuite != "chalgate";
            return DevAutoTest.Active;
        }





        private static void NoteBossCleared(Battle b)
        {
            if (b == null || !b.BossCleared || _route == null) return;
            string key = BossClearedKey(_route.SiteId);
            if (key == null) return;
            if (_devRoute) { ProbeLog.Line("[挑战] 打通难关房：开发拼的路线，不写 " + key); return; }
            string site = _route.SiteId;

            bool first = !DevTreatCleared() && !BossClearedAt(site);
            if (ModHelper.GetModDataInt(NightRunMod.Id, key, 0) <= 0)
            {
                ModHelper.SetModDataInt(NightRunMod.Id, key, 1);
                ProbeLog.Line("[挑战] 打通难关房，存档键 " + key + " 写 1（下一趟起这个地点能勾挑战）");
            }


            string tierKey = BossClearedKey(site, b.Difficulty);
            if (tierKey != null)
            {
                if (ModHelper.GetModDataInt(NightRunMod.Id, tierKey, 0) <= 0)
                {
                    ModHelper.SetModDataInt(NightRunMod.Id, tierKey, 1);
                    ProbeLog.Line("[挑战] 以" + b.Difficulty + "攻克难关房，存档键 " + tierKey + " 写 1");
                }
                _note = Cat(_note, Loc.T(b.Difficulty == RunDifficulty.Master ? "nightrun.log.boss_cleared_master" : "nightrun.log.boss_cleared_expert"));
            }
            if (!DevTreatCleared()) RaiseChallengeCap(site, first);
        }




        internal static string BossClearedKey(string siteId, RunDifficulty d)
        {
            return ChallengePick.ClearedKey(BossClearedKey(siteId), d);
        }


        internal static bool BossClearedAt(string siteId, RunDifficulty d)
        {
            if (NRD.DirectorHost.Native)
            {
                bool outcome = default;
                if (!NRD.HiveCleared.Allow(siteId, (int)d, ref outcome)) return outcome;
            }
            string key = BossClearedKey(siteId, d);
            if (key == null) return false;
            bool cleared = false;
            ProbeLog.Try("读以难度攻克过没有", () => cleared = ModHelper.GetModDataInt(NightRunMod.Id, key, 0) > 0);
            return cleared;
        }





        private static void RaiseChallengeCap(string site, bool first)
        {
            int max = Challenge.MaxPoints(site, Cfg);
            int was = first ? 0 : ChallengeCapAt(site);
            int points = Challenge.Total(_route.Challenge, site, Cfg);
            int cap = first ? Math.Min(max, Cfg.ChallengeCapStart) : Challenge.NextCap(_route.ChallengeCap, points, max, Cfg.ChallengeCapStep);
            if (cap <= was) return;
            ModHelper.SetModDataInt(NightRunMod.Id, ChallengeCapKey(site), cap);
            ProbeLog.Line("[挑战] 上限 " + was + " → " + cap + "（这一趟 " + points + " 点）");
            _note = Cat(_note, Loc.T("nightrun.log.challenge_cap_up", cap));
        }

#if !NR_RELEASE

        internal static bool ScavKeyWritten() { return ModHelper.GetModDataInt(NightRunMod.Id, ScavKey, 0) > 0; }
        internal static bool Tier1KeyWritten() { return ModHelper.GetModDataInt(NightRunMod.Id, Tier1Key, 0) > 0; }


        internal static bool DevTryStart(string siteId)
        {
            if (!Active || _route != null || _battle != null) return false;
            LocationCard card = TargetBoard.ById(siteId);
            if (card == null) return false;
            StartRun(card, 0);
            return _route != null;
        }
#endif
    }
}
