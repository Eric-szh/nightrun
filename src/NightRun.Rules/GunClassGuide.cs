using System.Collections.Generic;

namespace NightRun.Rules
{



    public static class GunClassGuide
    {

        public enum Stat { Firepower, Accuracy, Recoil, Reliability, Ergonomics, Style }

        private static readonly string[] Letters = { "D", "C", "B", "A", "S" };

        public struct Note
        {
            public string Key;
            public int[] Args;
            public Note(string key, params int[] args) { Key = key; Args = args; }
        }


        public static string Grade(GunClassDef d, Stat s)
        {
            switch (s)
            {
                case Stat.Firepower: return Letters[(int)d.FireTier];
                case Stat.Accuracy: return Letters[(int)d.AccTier];
                case Stat.Recoil: return d.KicksBack ? "" : d.Firepower == FirepowerTo.Shots ? Letters[(int)d.RecoilTier] : "-";
                case Stat.Reliability: return Letters[(int)d.RelTier];
                case Stat.Ergonomics: return Letters[(int)d.ErgoTier];
                default: return Letters[(int)d.StyleTier];
            }
        }


        public static string GradeNoteKey(GunClassDef d, Stat s)
        {
            if (s == Stat.Firepower && d.Firepower == FirepowerTo.Nothing && d.SemiAutoFirepower > 0) return "nightrun.tip.class_fire_semi";
            if (s == Stat.Recoil && d.KicksBack) return "nightrun.tip.class_recoil_cells";
            if (s == Stat.Accuracy && d.ConeAccPerDeg > 0) return "nightrun.tip.class_acc_cone";
            return null;
        }


        public static List<Note> Notes(RulesConfig c, GunClassDef d)
        {
            var plain = new GunClassDef();
            var n = new List<Note>();
            if (d.OverflowUnaimed) n.Add(new Note("nightrun.tip.class_over_unaimed"));
            if (d.OverflowPct > plain.OverflowPct) n.Add(new Note("nightrun.tip.class_over_more"));
            if (d.OverflowPct <= 0) n.Add(new Note("nightrun.tip.class_over_none"));
            if (d.OverflowAccGrow == 0) n.Add(new Note("nightrun.tip.class_over_flat"));
            if (d.AimLostOnHurt > 0) n.Add(new Note("nightrun.tip.class_aim_keep", d.AimLostOnHurt));
            if (d.OverPenSixths.Length > 0) n.Add(new Note("nightrun.tip.class_overpen"));
            if (d.Firepower == FirepowerTo.Pellets)
            {
                n.Add(new Note("nightrun.tip.class_cone_fire"));
                n.Add(new Note("nightrun.tip.class_pellet_count"));
                n.Add(new Note("nightrun.tip.class_no_dodge"));
            }
            if (d.BaseShots > plain.BaseShots) n.Add(new Note("nightrun.tip.class_min_shots", d.BaseShots));
            if (d.ShotCost < plain.ShotCost) n.Add(new Note("nightrun.tip.class_shot_cost", d.ShotCost));
            else if (d.SingleCost < plain.SingleCost) n.Add(new Note("nightrun.tip.class_single_cost", d.SingleCost));
            foreach (FireMode m in d.Modes)
            {
                string key = FireModeDef.Of(m).ClassNoteKey;
                if (key != null) n.Add(new Note(key));
            }
            if (!d.Suppresses) n.Add(new Note("nightrun.tip.class_no_suppress"));

            if (d.FreeReloadStep > 0) n.Add(new Note("nightrun.tip.class_free_reload", GunGrowth.Written(c, GunGrowth.FreeReloadFirst(c, d), d.ErgoTier)));
            if (d.ErgoCheapensSkills) n.Add(new Note("nightrun.tip.class_cheap_skills", GunGrowth.Written(c, c.PistolSkillErgo, d.ErgoTier)));
            if (d.WatchAp > 0 && d.WatchAp < c.WatchCost) n.Add(new Note("nightrun.tip.class_watch_cost", d.WatchAp));
            if (d.ReloadFixed > 0) n.Add(new Note("nightrun.tip.class_reload_fixed", d.ReloadFixed * c.CostOther));
            if (d.BareMagazine > 0) n.Add(new Note("nightrun.tip.class_bare_mag", d.BareMagazine));
            return n;
        }
    }
}
