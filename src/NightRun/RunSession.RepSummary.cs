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
            var t = new RepTrip { LossCap = 33, LedgerRep = 5, GloatFaction = Factions.Revolution, GloatRep = 16, Died = true, Unrecognized = true };
            t.Discounted[Factions.BlackMarket] = -138;
            t.Capped.Add(Factions.BlackMarket);
            t.GainCapped.Add(Factions.Revolution);
            _repTrip = t;
            _theftRep = -8;
            _alertLocked = true;
            _repApplied = new Dictionary<string, int> { { Factions.BlackMarket, blocked ? 0 : -28 }, { Factions.Revolution, 10 } };
            _repRefused.Clear();
            if (blocked) _repRefused[Factions.BlackMarket] = -28;


            int gainMax = Cfg.RepTripGainMax;
            Cfg.RepTripGainMax = 10;
            ShowSummary(_summaryDown, _summaryLoot);
            Cfg.RepTripGainMax = gainMax;
        }

        private static SumBlock RepSummary()
        {
            SumBlock rep = null;
            var factions = new List<string>();
            if (_repApplied != null) factions.AddRange(_repApplied.Keys);
            if (_repTrip != null)
            {

                var more = new List<string>(_repTrip.Capped);
                more.AddRange(_repTrip.GainCapped);
                more.AddRange(_repTrip.Waived);
                if (_repTrip.LedgerRep != 0) more.Add(Factions.BlackMarket);
                if (_repTrip.GloatFaction != null) more.Add(_repTrip.GloatFaction);
                if (_theftRep != 0 && _location != null) more.Add(_location.Owner);
                foreach (string f in more) if (!factions.Contains(f)) factions.Add(f);
            }
            foreach (string f in factions)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                int v = Get(_repApplied, f);
                rep.Row(Aftermath.FactionName(f), v == 0 ? "0" : Signed(v), v > 0 ? Ui.Good : v < 0 ? Ui.Bad : Ui.Dim);
                if (_repTrip != null) RepSources(rep, f);
            }


            if (_repTrip == null) return rep;
            bool quiet = false;
            if (_repTrip.Unrecognized && !_repTrip.Died)
                foreach (KeyValuePair<string, int> kv in _repTrip.Final) quiet |= kv.Value < 0;
            if (_repTrip.NoWitnessRooms > 0 || quiet || _alertLocked)
            {
                if (rep == null) rep = new SumBlock(Loc.T("nightrun.run.sum_rep"));
                if (_repTrip.NoWitnessRooms > 0) rep.Note(Loc.T("nightrun.rep.sum_no_witness", _repTrip.NoWitnessRooms), Ui.Dim);
                if (_repTrip.MaskedRooms > 0) rep.Note(Loc.T("nightrun.rep.sum_masked"), Ui.Dim);
                if (quiet) rep.Note(Loc.T("nightrun.rep.sum_quiet", _repTrip.LossCap), Ui.Dim);
                if (_alertLocked) rep.Note(Loc.T("nightrun.rep.sum_locked"), Ui.Bad);
            }
            return rep;
        }


        private static void RepSources(SumBlock rep, string f)
        {
            RepTrip t = _repTrip;
            int theft = _location != null && _location.Owner == f ? _theftRep : 0;
            int people = Get(t.Discounted, f) - theft;
            bool lossCap = t.Capped.Contains(f), gainCap = t.GainCapped.Contains(f), waived = t.Waived.Contains(f);
            bool ledger = f == Factions.BlackMarket && t.LedgerRep != 0, gloat = t.GloatFaction == f, refused = _repRefused.ContainsKey(f);
            if (theft == 0 && !lossCap && !gainCap && !waived && !ledger && !gloat && !refused) return;

            if (refused) { RepLine(rep, Loc.T("nightrun.rep.line_refused", Signed(_repRefused[f])), null, Ui.Warn); return; }

            var parts = new List<string>();
            if (people < 0) parts.Add(Loc.T("nightrun.rep.line_harm", Signed(people)));
            if (people > 0) parts.Add(Loc.T("nightrun.rep.line_catch", Signed(people)));
            if (theft != 0) parts.Add(Loc.T(_seen ? "nightrun.rep.line_theft_seen" : "nightrun.rep.line_theft", Signed(theft)));
            if (parts.Count > 0) RepLine(rep, string.Join(Loc.T("nightrun.rep.line_sep"), parts.ToArray()), null, Ui.Dim);
            if (waived) RepLine(rep, Loc.T("nightrun.rep.line_waived"), "0", Ui.Dim);
            if (lossCap) RepLine(rep, Loc.T("nightrun.rep.line_loss_cap", t.LossCap), Signed(-t.LossCap), Ui.Dim);
            if (ledger) RepLine(rep, Loc.T("nightrun.rep.line_ledger"), Signed(t.LedgerRep), Ui.Good);
            if (gloat)
                RepLine(rep, gainCap ? Loc.T("nightrun.rep.line_gloat_capped", t.GloatRep, t.GainCap(f, Cfg)) : Loc.T("nightrun.rep.line_gloat", t.GloatRep), null, Ui.Dim);
            else if (gainCap)
                RepLine(rep, Loc.T("nightrun.rep.line_gain_cap", t.GainCap(f, Cfg)), Signed(t.GainCap(f, Cfg)), Ui.Dim);
        }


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
