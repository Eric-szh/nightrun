using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{




    [HarmonyPatch(typeof(NegociationUIManager), "BuildBarter")]
    internal static class CounterPaper
    {
        private static void Prefix(TabletFrame ___frame)
        {
            CounterDef d = Counter.Asking;
            if (d != null) ProbeLog.Try("交东西的单子", () => Write(___frame, d));
        }

        private static void Write(TabletFrame f, CounterDef d)
        {
            Head(f, GameText.Mechanic("mech_required_items"));
            if (d.Wants.Count == 0) Row(f, Loc.T("nightrun.counter.worth", d.NeedFor(Counter.GoodsWorth)));
            foreach (CounterWant w in d.Wants) Row(f, Loc.T("nightrun.counter.want", w.Name != null ? ModText.Of(d.Source, w.Name) : RunSession.ItemNameById(w.Item), w.Count));
            if (d.Pays == null && d.Goods.Count == 0) return;
            Head(f, GameText.UI("ui_request_reward"));
            if (d.Pays != null) Row(f, ModText.Of(d.Source, d.Pays));
        }

        private static void Head(TabletFrame f, string text) { TabletUI.SubHeader(f, f.content, text, TabletStyle.ROW_H); }
        private static void Row(TabletFrame f, string text) { TabletUI.TextRow(f, f.content, text, TabletStyle.ROW_NAME_SIZE, TabletStyle.INK); }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 交东西的单子补丁装不上（NegociationUIManager.BuildBarter），价签上看不到要哪几样: " + ex.Message);
            return null;
        }
    }
}
