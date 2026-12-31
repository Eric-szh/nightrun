using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class TripTally
    {

        public BattleStats Stats = new BattleStats();
        public int RoomsDone, Items, Hot, Hp;

        public bool Down;
    }

    public enum StatGroup { Explore, Attack, Hurt }
    public enum StatTone { Plain, Good, Warn, Bad }


    public sealed class TripStat
    {
        public readonly StatGroup Group;
        public readonly string Key;
        public readonly Func<TripTally, string> Text;
        public readonly Func<TripTally, StatTone> Tone;

        private TripStat(StatGroup group, string key, Func<TripTally, string> text, Func<TripTally, StatTone> tone = null)
        {
            Group = group; Key = key; Text = text; Tone = tone ?? (t => StatTone.Plain);
        }

        private static string N(int n) { return n.ToString(); }
        private static string Of(int hit, int all) { return hit + "/" + all; }

        public static readonly IReadOnlyList<TripStat> All = new[]
        {
            new TripStat(StatGroup.Explore, "nightrun.run.sum_rooms", t => Loc.T("nightrun.run.sum_rooms_n", t.RoomsDone)),
            new TripStat(StatGroup.Explore, "nightrun.run.stat_rounds", t => N(t.Stats.Rounds)),
            new TripStat(StatGroup.Explore, "nightrun.run.stat_boxes", t => Loc.T("nightrun.run.stat_boxes_n", t.Stats.ContainersSearched)),
            new TripStat(StatGroup.Explore, "nightrun.run.stat_items", t => Loc.T("nightrun.run.stat_items_n", t.Items), t => t.Down && t.Items == 0 ? StatTone.Bad : StatTone.Plain),
            new TripStat(StatGroup.Explore, "nightrun.run.sum_stolen", t => Loc.T("nightrun.run.stat_items_n", t.Hot), t => t.Hot > 0 ? StatTone.Warn : StatTone.Plain),
            new TripStat(StatGroup.Explore, "nightrun.run.stat_noticed", t => Loc.T("nightrun.run.stat_times_n", t.Stats.Noticed)),

            new TripStat(StatGroup.Attack, "nightrun.run.stat_downed", t => Loc.T("nightrun.run.stat_people_n", t.Stats.Kills)),
            new TripStat(StatGroup.Attack, "nightrun.run.stat_dealt", t => N(t.Stats.DamageDealt)),
            new TripStat(StatGroup.Attack, "nightrun.run.stat_top_hit", t => N(t.Stats.TopHit)),
            new TripStat(StatGroup.Attack, "nightrun.run.stat_shots", t => Of(t.Stats.BulletsHit, t.Stats.BulletsFired)),
            new TripStat(StatGroup.Attack, "nightrun.run.stat_melee", t => Of(t.Stats.MeleeHits, t.Stats.MeleeSwings)),
            new TripStat(StatGroup.Attack, "nightrun.run.stat_crits", t => Loc.T("nightrun.run.stat_times_n", t.Stats.Crits)),

            new TripStat(StatGroup.Hurt, "nightrun.run.sum_hp_left", t => Loc.T("nightrun.run.sum_hp_n", t.Hp), t => t.Hp > 0 ? StatTone.Good : StatTone.Bad),
            new TripStat(StatGroup.Hurt, "nightrun.run.stat_taken", t => N(t.Stats.DamageTaken)),
            new TripStat(StatGroup.Hurt, "nightrun.run.stat_bled", t => N(t.Stats.BledHp)),
            new TripStat(StatGroup.Hurt, "nightrun.run.stat_enemy_hits", t => Of(t.Stats.EnemyHits, t.Stats.EnemyAttacks)),
            new TripStat(StatGroup.Hurt, "nightrun.run.stat_pain", t => N(t.Stats.PeakPain)),
            new TripStat(StatGroup.Hurt, "nightrun.run.stat_bandages", t => Loc.T("nightrun.run.stat_bandages_n", t.Stats.BandagesUsed)),
        };
    }
}
