using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {




        internal static void DevRepSample(bool blocked)
        {

            int gainMax = Cfg.RepTripGainMax, lossMax = Cfg.RepTripMax;
            Cfg.RepTripGainMax = 10;
            Cfg.RepTripMax = -33;
            var killed = new List<Incident>();
            for (int i = 0; i < 13; i++) killed.Add(new Incident { Kind = IncidentKind.Killed, Identity = Identity.Faction, FactionId = Factions.BlackMarket, UnitKind = "cartel_melee" });
            var road = new RouteRep();
            road.Set("dev.ledger", Factions.BlackMarket, 5, "nightrun.rep.line_ledger", "");
            RepTrip t = Repute.Trip(killed, Factions.BlackMarket, -8, Cfg, false, road);
            t.AddAfterCap(Factions.Revolution, 16, "nightrun.rep.line_gloat", Cfg);
            Cfg.RepTripGainMax = gainMax;
            Cfg.RepTripMax = lossMax;
            _trip.RepTrip = t;
            _trip.TheftRep = -8;
            _trip.AlertLocked = true;
            _trip.RepApplied = new Dictionary<string, int> { { Factions.BlackMarket, blocked ? 0 : -28 }, { Factions.Revolution, 10 } };
            _trip.RepRefused.Clear();
            if (blocked) _trip.RepRefused[Factions.BlackMarket] = -28;
            ShowSummary();
        }

        private static void RepSummary(SumBlock rep)
        {
            SneakRows(rep);
            var factions = new List<string>();
            if (_trip.RepApplied != null) factions.AddRange(_trip.RepApplied.Keys);
            if (_trip.RepTrip != null)
                foreach (RepLine l in _trip.RepTrip.Lines) if (!factions.Contains(l.Faction)) factions.Add(l.Faction);
            if (rep.Items.Count > 0 && factions.Count > 0) rep.Line();
            foreach (string f in factions)
            {
                int v = Get(_trip.RepApplied, f);
                rep.Row(Aftermath.FactionName(f), Ui.Signed(v), v > 0 ? Ui.Good : v < 0 ? Ui.Bad : Ui.Dim);
                if (_trip.RepRefused.ContainsKey(f)) { rep.Sub(Loc.T("nightrun.rep.line_refused", Ui.Signed(_trip.RepRefused[f])), null, Ui.Warn); continue; }
                if (_trip.RepTrip == null) continue;
                foreach (RepLine l in _trip.RepTrip.Lines)
                    if (l.Faction == f) rep.Sub(Loc.T(l.Key, l.N), Ui.Signed(l.Points), l.Points > 0 ? Ui.Good : l.Points < 0 ? Ui.Bad : Ui.Dim);
            }
            if (_trip.AlertLocked) rep.Note(Loc.T("nightrun.rep.sum_locked"), Ui.Bad);
        }


        private static void SneakRows(SumBlock rep)
        {
            TripScore s = _trip.Score;
            if (_trip.RoomSeq > 0 && _location != null && !string.IsNullOrEmpty(_location.Owner))
            {
                int rooms = s.Spotted.Count, seen = s.Witnesses, knew = s.Knew;
                rep.Row(Loc.T("nightrun.run.stat_noticed"), rooms > 0 ? Loc.T("nightrun.rep.sum_spotted_n", rooms) : Loc.T("nightrun.rep.sum_spotted_none"), rooms > 0 ? Ui.Warn : Ui.Good);
                rep.Row(Loc.T("nightrun.rep.sum_witness"), seen == 0 ? Loc.T("nightrun.run.sum_none") : knew == 0 ? Loc.T("nightrun.rep.sum_witness_blind", seen)
                    : knew >= seen ? Loc.T("nightrun.rep.sum_witness_knew", seen) : Loc.T("nightrun.rep.sum_witness_some", seen, knew), knew > 0 ? Ui.Bad : Ui.Good);
                if (rooms == 0) rep.Row(Loc.T("nightrun.rep.sum_hurt"), Loc.T(_trip.HurtAny ? "nightrun.rep.sum_hurt_yes" : "nightrun.run.sum_none"), _trip.HurtAny ? Ui.Warn : Ui.Good);
            }
            if (s.ScarfFrom < 0) return;
            int saved = _end.ScarfSaved;
            string did = saved > 0 ? Loc.T("nightrun.rep.sum_scarf_saved", saved) : saved < 0 ? Loc.T("nightrun.rep.sum_scarf_cost", -saved) : Loc.T("nightrun.rep.sum_scarf_same");
            rep.Row(Loc.T("nightrun.rep.headscarf_name"), did + Loc.T("nightrun.rep.line_sep") + (s.ScarfNow > 0 ? Loc.T("nightrun.rep.sum_scarf_dur", s.ScarfFrom, s.ScarfNow) : Loc.T("nightrun.rep.sum_scarf_broken")),
                saved > 0 ? Ui.Good : saved < 0 ? Ui.Warn : Ui.Dim);
        }
    }
}
