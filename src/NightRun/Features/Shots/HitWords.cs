using NightRun.Rules;
using UnityEngine;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{

    internal struct HitWord
    {

        internal const float OverIcon = 0.8f;

        internal int Who;
        internal string Text;
        internal Color Tint;

        internal float Big, Lift;


        internal const float ArmorBeat = 0.24f, HurtBeat = 0.28f;


        internal const float AcheLag = 0.35f;

        private static HitWord Of(int who, string text, Color tint, float big = 1f, float lift = 0f) { return new HitWord { Who = who, Text = text, Tint = tint, Big = big, Lift = lift }; }


        internal static bool Soaks(EventType t) { return t == EventType.ArmorHit || t == EventType.TempSoak || t == EventType.LinerSoak; }


        internal static HitWord? Wound(BattleEvent e, BattleEvent before, bool crit)
        {
            if (e.Type == EventType.ArmorHit || e.Type == EventType.LinerSoak) return Of(e.UnitId, Loc.T("nightrun.battle.float_armor_hit", e.Amount), Ui.Cyan);
            if (e.Type == EventType.TempSoak) return Of(e.UnitId, Loc.T("nightrun.battle.float_temp_hit", e.Amount), Ui.Ink);
            if (e.Amount > 0) return crit ? Of(e.UnitId, Loc.T("nightrun.battle.float_crit", e.Amount), Ui.Bad, 1.25f) : Of(e.UnitId, "-" + e.Amount, Ui.Bad);
            if (Soaks(before.Type) && before.UnitId == e.UnitId) return null;
            return Of(e.UnitId, Loc.T("nightrun.battle.float_unhurt"), Ui.Dim);
        }


        internal static HitWord Miss(BattleEvent e, bool side = false)
        {
            return Of(e.TargetId, Loc.T(e.Outcome == (int)ShotOutcome.Dodge && (side || ShownOrder.IsBullet(e)) ? "nightrun.battle.float_dodge" : "nightrun.battle.float_miss"), Ui.Dim);
        }


        internal static HitWord Stunned(int who) { return Of(who, Loc.T("nightrun.status.stun"), Ui.Warn); }


        internal static HitWord Thrown(ItemKind kind) { return Of(-1, ItemKinds.Name(kind), Ui.Warn); }


        internal static HitWord? Say(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.Aimed: return Of(e.UnitId, Loc.T("nightrun.battle.float_aimed"), Ui.Warn);
                case EventType.AimLost: return Of(e.UnitId, Loc.T("nightrun.battle.float_aim_lost"), Ui.Dim);
                case EventType.BleedStart: return Of(e.UnitId, Loc.T("nightrun.battle.float_bleed"), Ui.Bad);
                case EventType.BleedTick: return Of(e.UnitId, "-" + e.Amount, Ui.Bad);
                case EventType.Crashed: case EventType.Ached: return e.Amount <= 0 ? (HitWord?)null : Of(e.UnitId, Loc.T("nightrun.skill.float_pain", e.Amount), Ui.Bad);
                case EventType.WindUpBroken: return Of(e.UnitId, Loc.T(e.TargetId == 1 ? "nightrun.card.float_windup_void" : "nightrun.card.float_windup_broken"), Ui.Dim, 1f, HitWord.OverIcon);
                default: return null;
            }
        }
    }
}
