using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public sealed class ChallengePick
    {
        public readonly string SiteId;
        public readonly int Cap;

        public readonly bool Locked;
        public readonly bool Insured;

        public readonly bool ExpertCleared;
        private readonly RulesConfig _c;
        private readonly Dictionary<string, int> _lv = new Dictionary<string, int>();

        private readonly Dictionary<string, int> _before = new Dictionary<string, int>();

        public ChallengePick(string siteId, IEnumerable<string> current, int cap, bool locked, bool insured, bool expertCleared, RulesConfig c)
        {
            SiteId = siteId; Cap = cap; Locked = locked; Insured = insured; ExpertCleared = expertCleared; _c = c;

            if (current != null)
                foreach (string e in Challenge.WithBundle(current, siteId)) _lv[Challenge.KeyOf(e)] = Challenge.LevelOf(e);
        }

        public int LevelNow(string key) { int n; return _lv.TryGetValue(key, out n) ? n : 0; }


        public List<string> Entries()
        {
            var list = new List<string>();
            foreach (KeyValuePair<string, int> kv in _lv) if (kv.Value > 0) list.Add(kv.Key + ":" + kv.Value);
            return Challenge.Parse(string.Join(",", list));
        }

        public RunDifficulty Difficulty { get { return Challenge.DifficultyOf(Entries()); } }


        public int LockedLevel(string key) { return Challenge.LockedLevel(Entries(), key, SiteId); }


        public bool NeedsLookoutNow(Challenge.Def d) { return d != null && Challenge.NeedsLookout(d.Key, SiteId) && LevelNow(Challenge.Lookout) == 0; }


        public bool Usable(Challenge.Def d)
        {
            if (d == null || Locked || !Challenge.At(d, SiteId)) return false;
            if (d.Key == Challenge.NoInsure && Insured) return false;
            if (NeedsLookoutNow(d)) return false;
            if (d.Key == Challenge.Master && !ExpertCleared) return false;
            return true;
        }


        public List<string> Effective()
        {
            var list = new List<string>();
            foreach (string e in Entries()) if (Usable(Challenge.Of(Challenge.KeyOf(e)))) list.Add(e);
            return list;
        }

        public int Points() { return Challenge.Total(Effective(), SiteId, _c); }


        public bool Over() { return !Locked && Points() > Cap; }


        public int RewardPoints() { return Math.Min(Points(), Cap); }


        public int BundlePoints(string difficultyKey) { return Challenge.Total(new[] { difficultyKey }, SiteId, _c); }


        public bool Toggle(string key)
        {
            Challenge.Def d = Challenge.Of(key);
            if (d == null || !Usable(d)) return false;
            if (d.IsDifficulty)
            {
                if (LevelNow(key) > 0) { DropDifficulty(); return true; }
                PutDifficulty(key);
                return true;
            }
            if (LevelNow(key) > 0)
            {
                if (LockedLevel(key) > 0) return false;
                _lv[key] = 0;
                return true;
            }
            _lv[key] = 1;
            return true;
        }


        public bool Step(string key, int by)
        {
            Challenge.Def d = Challenge.Of(key);
            if (d == null || d.IsDifficulty || d.MaxLevel <= 1 || !Usable(d)) return false;
            if (by > 0 && LevelNow(key) >= d.MaxLevel) return false;
            if (by < 0 && LevelNow(key) <= LockedLevel(key)) return false;
            _lv[key] = Math.Max(LockedLevel(key), Math.Min(d.MaxLevel, LevelNow(key) + by));
            return true;
        }


        public bool CanStepDown(string key) { return LevelNow(key) > LockedLevel(key); }


        private void PutDifficulty(string key)
        {
            if (Difficulty != RunDifficulty.Normal) DropDifficulty();
            RunDifficulty d = key == Challenge.Master ? RunDifficulty.Master : RunDifficulty.Expert;
            _before.Clear();
            foreach (KeyValuePair<string, int> kv in Challenge.Bundle(d, SiteId))
            {
                _before[kv.Key] = LevelNow(kv.Key);
                if (LevelNow(kv.Key) < kv.Value) _lv[kv.Key] = kv.Value;
            }
            _lv[key] = 1;
        }


        private void DropDifficulty()
        {
            RunDifficulty d = Difficulty;
            foreach (KeyValuePair<string, int> kv in Challenge.Bundle(d, SiteId))
            {
                int had;
                if (!_before.TryGetValue(kv.Key, out had)) had = 0;
                int now = LevelNow(kv.Key);
                _lv[kv.Key] = now > kv.Value ? now : had;
            }
            _lv[Challenge.Expert] = 0;
            _lv[Challenge.Master] = 0;
            _before.Clear();
        }





        public static string ClearedKey(string normalKey, RunDifficulty d)
        {
            if (string.IsNullOrEmpty(normalKey) || d == RunDifficulty.Normal) return null;
            return normalKey.Replace(".boss_cleared_", d == RunDifficulty.Master ? ".boss_cleared_master_" : ".boss_cleared_expert_");
        }




        public struct Slot { public int Page, Col, Row; }






        public static Slot[] PageSlots(int count, int firstRows, int moreRows, int cols, out int pages)
        {
            if (cols < 1) cols = 1;
            if (firstRows < 1) firstRows = 1;
            if (moreRows < 1) moreRows = 1;
            var slots = new Slot[Math.Max(0, count)];
            int i = 0, page = 0;
            while (i < count)
            {
                int cap = (page == 0 ? firstRows : moreRows) * cols;
                int n = Math.Min(cap, count - i);
                int perCol = (n + cols - 1) / cols;
                for (int k = 0; k < n; k++) slots[i + k] = new Slot { Page = page, Col = k / perCol, Row = k % perCol };
                i += n;
                page++;
            }
            pages = Math.Max(1, page);
            return slots;
        }







        private static RulesConfig _cfg;

        public static int BossHpBonus(RunDifficulty d, string siteId)
        {

            if (d == RunDifficulty.Normal) return 0;
            RulesConfig c = _cfg ?? (_cfg = new RulesConfig());
            bool m = d == RunDifficulty.Master;
            if (siteId == Sites.RatId) return m ? c.MeatRatHpMaster : c.MeatRatHpExpert;
            if (siteId == Sites.ScavId) return m ? c.CampBossHpMaster : c.CampBossHpExpert;
            if (siteId == Sites.CartelId) return m ? c.LedgerBossHpMaster : c.LedgerBossHpExpert;
            return 0;
        }
    }




    public static class Extraction
    {



        public static bool AnyTime(RunDifficulty d, int points, bool anyTimeSetting, RulesConfig c)
        {
            return anyTimeSetting || d == RunDifficulty.Normal && points < c.ChallengeExtractFromPoints;
        }


        public enum Leave
        {

            NotEntered,

            AtExit,

            AnyTime,

            DarkPoints,

            Dark,
        }




        public static Leave State(bool entered, int roomsDone, bool busy, bool atExit, RunDifficulty d, int points, bool anyTimeSetting, RulesConfig c, bool gated = false)
        {
            if (!entered) return Leave.NotEntered;
            if (busy) return AnyTime(d, points, anyTimeSetting, c) || d != RunDifficulty.Normal ? Leave.Dark : Leave.DarkPoints;
            if (atExit) return Leave.AtExit;

            if (gated && !anyTimeSetting) return Leave.Dark;
            if (AnyTime(d, points, anyTimeSetting, c)) return roomsDone >= 1 ? Leave.AnyTime : Leave.Dark;
            return d == RunDifficulty.Normal ? Leave.DarkPoints : Leave.Dark;
        }


        public static bool Lit(Leave s) { return s == Leave.AtExit || s == Leave.AnyTime; }
    }
}
