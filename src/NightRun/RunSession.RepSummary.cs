using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{




    internal static partial class RunSession
    {




        internal static void DevRepSample(bool blocked)
        {
            var t = new RepTrip { LossCap = 33, Died = true, Unrecognized = true };
            t.Road.Add(new RepPoint { Faction = Factions.BlackMarket, Points = 5, Key = "nightrun.rep.line_ledger" });
            t.AfterCap.Add(new RepPoint { Faction = Factions.Revolution, Points = 16, Key = "nightrun.rep.line_gloat" });
            t.Discounted[Factions.BlackMarket] = -138;
            t.Capped.Add(Factions.BlackMarket);
            t.GainCapped.Add(Factions.Revolution);
            _trip.RepTrip = t;
            _trip.TheftRep = -8;
            _trip.AlertLocked = true;
            _trip.RepApplied = new Dictionary<string, int> { { Factions.BlackMarket, blocked ? 0 : -28 }, { Factions.Revolution, 10 } };
            _trip.RepRefused.Clear();
            if (blocked) _trip.RepRefused[Factions.BlackMarket] = -28;


            int gainMax = Cfg.RepTripGainMax;
            Cfg.RepTripGainMax = 10;
            ShowSummary();
            Cfg.RepTripGainMax = gainMax;
        }

        private static SumBlock RepSummary()
        {
            SumBlock rep = null;
            var factions = new List<string>();
            if (_trip.RepApplied != null) factions.AddRange(_trip.RepApplied.Keys);
            if (_trip.RepTrip != null)
            {

                var more = new List<string>(_trip.RepTrip.Capped);
                more.AddRange(_trip.RepTrip.GainCapped);
                more.AddRange(_trip.RepTrip.Waived);
                more.AddRange(_trip.RepTrip.Road.ConvertAll(r => r.Faction));
                more.AddRange(_trip.RepTrip.AfterCap.ConvertAll(r => r.Faction));
                if (_trip.TheftRep != 0 && _location != null) more.Add(_location.Owner);
                foreach (string f in more) if (!factions.Contains(f)) factions.Add(f);
            }
            foreach (string f in factions)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                int v = Get(_trip.RepApplied, f);
                rep.Row(Aftermath.FactionName(f), v == 0 ? "0" : Signed(v), v > 0 ? Ui.Good : v < 0 ? Ui.Bad : Ui.Dim);
                if (_trip.RepTrip != null) RepSources(rep, f);
            }


            if (_trip.RepTrip == null) return rep;
            bool quiet = false;
            if (_trip.RepTrip.Unrecognized && !_trip.RepTrip.Died)
                foreach (KeyValuePair<string, int> kv in _trip.RepTrip.Final) quiet |= kv.Value < 0;
            if (_trip.RepTrip.NoWitnessRooms > 0 || quiet || _trip.AlertLocked)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                if (_trip.RepTrip.NoWitnessRooms > 0) rep.Note(Loc.T("nightrun.rep.sum_no_witness", _trip.RepTrip.NoWitnessRooms), Ui.Dim);
                if (_trip.RepTrip.MaskedRooms > 0) rep.Note(Loc.T("nightrun.rep.sum_masked"), Ui.Dim);
                if (quiet) rep.Note(Loc.T("nightrun.rep.sum_quiet", _trip.RepTrip.LossCap), Ui.Dim);
                if (_trip.AlertLocked) rep.Note(Loc.T("nightrun.rep.sum_locked"), Ui.Bad);
            }
            return rep;
        }


        private static void RepSources(SumBlock rep, string f)
        {
            RepTrip t = _trip.RepTrip;
            int theft = _location != null && _location.Owner == f ? _trip.TheftRep : 0;
            int people = Get(t.Discounted, f) - theft;
            bool lossCap = t.Capped.Contains(f), gainCap = t.GainCapped.Contains(f), waived = t.Waived.Contains(f);
            List<RepPoint> road = t.Road.FindAll(r => r.Faction == f), after = t.AfterCap.FindAll(r => r.Faction == f);
            bool refused = _trip.RepRefused.ContainsKey(f);
            if (theft == 0 && !lossCap && !gainCap && !waived && road.Count == 0 && after.Count == 0 && !refused) return;

            if (refused) { RepLine(rep, Loc.T("nightrun.rep.line_refused", Signed(_trip.RepRefused[f])), null, Ui.Warn); return; }

            var parts = new List<string>();
            if (people < 0) parts.Add(Loc.T("nightrun.rep.line_harm", Signed(people)));
            if (people > 0) parts.Add(Loc.T("nightrun.rep.line_catch", Signed(people)));
            if (theft != 0) parts.Add(Loc.T(TripSeen ? "nightrun.rep.line_theft_seen" : "nightrun.rep.line_theft", Signed(theft)));
            if (parts.Count > 0) RepLine(rep, string.Join(Loc.T("nightrun.rep.line_sep"), parts.ToArray()), null, Ui.Dim);
            if (waived) RepLine(rep, Loc.T("nightrun.rep.line_waived"), "0", Ui.Dim);
            if (lossCap) RepLine(rep, Loc.T("nightrun.rep.line_loss_cap", t.LossCap), Signed(-t.LossCap), Ui.Dim);
            foreach (RepPoint r in road) RepLine(rep, Loc.T(r.Key), Signed(r.Points), Ui.Good);
            foreach (RepPoint r in after.FindAll(FromMod)) RepLine(rep, Loc.T(r.Key), Signed(r.Points), r.Points > 0 ? Ui.Good : Ui.Bad);
            after.RemoveAll(FromMod);
            foreach (RepPoint r in after)
                RepLine(rep, gainCap ? Loc.T(r.Key + "_capped", r.Points, t.GainCap(f, Cfg)) : Loc.T(r.Key, r.Points), null, Ui.Dim);
            if (after.Count == 0 && gainCap)
                RepLine(rep, Loc.T("nightrun.rep.line_gain_cap", t.GainCap(f, Cfg)), Signed(t.GainCap(f, Cfg)), Ui.Dim);
        }


        private static bool FromMod(RepPoint r) { return r.Key.IndexOf(':') > 0; }


        private static void RepLine(SumBlock rep, string text, string value, Color color)
        {
            rep.Custom((parent, x, y, w, i) =>
            {
                const float indent = 28f, pad = 12f, valueW = 56f;
                if (value != null) Ui.Text(parent, x + w - pad - valueW, y, valueW, 18f, 14f, TextAlignmentOptions.TopRight, color, value);
                return Ui.Note(parent, x + indent, y, w - indent - pad - (value != null ? valueW : 0f), text, color);
            });
            rep.Items[rep.Items.Count - 1].Text = text;
        }
    }
}
