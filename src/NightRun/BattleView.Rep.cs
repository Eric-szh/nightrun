using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class BattleView
    {

        private static string RepLogTail(BattleEvent e)
        {
            if (_b == null) return "";
            int id = e.Type == EventType.Rescued ? e.TargetId : e.UnitId;
            Unit u = _b.Units.Find(x => x.Id == id);
            if (u == null || u.IsAlly || u.Pest || !u.HurtByPlayer || u.DownedByOther) return "";
            IncidentKind kind;
            switch (e.Type)
            {
                case EventType.KnockedOut: kind = IncidentKind.KnockedOut; break;
                case EventType.Surrendered: kind = IncidentKind.KnockedOut; break;
                case EventType.BledOut: kind = IncidentKind.Killed; break;
                case EventType.Rescued: kind = u.RescuedGood ? IncidentKind.RescuedGood : IncidentKind.RescuedPlain; break;
                case EventType.Fled:
                    if (u.Surrendered || !_b.Cfg.FledCountsHalfKnockout || u.Identity == Identity.Target) return "";
                    kind = IncidentKind.FledHurt; break;
                default: return "";
            }

            if (e.Type == EventType.KnockedOut && u.Body == BodyState.Bleeding) return "";

            if (e.Type == EventType.KnockedOut && u.Body == BodyState.Dead) kind = IncidentKind.Killed;
            var inc = new Incident { Identity = u.Identity, FactionId = u.FactionId, Kind = kind, UnitKind = u.Kind };
            Dictionary<string, int> d = Economy.Reputation(new[] { inc }, _b.Cfg);
            if (d.Count == 0) return "";
            string s = "";
            foreach (KeyValuePair<string, int> kv in d)
                if (kv.Value > 0 || !RunSession.RepLossFree)
                    s += "\n" + Loc.T("nightrun.rep.log_line", Aftermath.FactionName(kv.Key), (kv.Value > 0 ? "+" : "") + kv.Value, Name(u.Id));
            return s;
        }


        private static string WitnessTipLine(Unit u)
        {
            if (_b == null || u == null || !_b.IsWitness(u)) return "";
            return WitnessText(_b) + "\n";
        }


        internal static string WitnessText(Battle b)
        {
            if (b.Masked) return Loc.T("nightrun.rep.tip_witness_masked");
            return Loc.T(RunSession.NobodyToAnswer ? "nightrun.rep.tip_witness_noowner" : "nightrun.rep.tip_witness");
        }


        private static void WarnWitnessGone(int id)
        {
            if (_b.Masked || RunSession.NobodyToAnswer) return;
            Unit u = _b.Units.Find(x => x.Id == id);
            if (u == null || !_b.IsWitness(u)) return;
            Toast.Bad(Loc.T("nightrun.rep.toast_witness_fled"));
            RunSession.NoteLostTold();
        }


        private static string RepTipLine(Unit u)
        {
            if (u == null || u.Pest || u.Identity != Identity.Faction || string.IsNullOrEmpty(u.FactionId) || RunSession.RepLossFree) return "";
            return Loc.T("nightrun.rep.tip_faction", Aftermath.FactionName(u.FactionId)) + "\n";
        }
    }
}
