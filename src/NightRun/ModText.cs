using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static class ModText
    {

        internal static string Row(string row)
        {
            string source, key;
            bool show;
            if (!ModRow.Read(row, out source, out key, out show)) return Loc.T(row);
            if (key == "") return SourceName(source);
            return show && source != ModApi.Id ? Loc.T("nightrun.battle.mod_row", Of(source, key), SourceName(source)) : Of(source, key);
        }


        internal static string Of(string source, string key) { return source == ModApi.Id || key.IndexOf(':') > 0 ? Loc.T(key) : GameText.OfMod(source, key); }


        internal static string Of(string source, AllyText t) { return Fill(Of(source, t.Key), Array.ConvertAll(t.Args, a => a is ItemArg ? RunSession.ItemNameById(((ItemArg)a).Id) : a)); }


        internal static string FromLine(string source) { return Loc.T("nightrun.tip.panel_source", SourceName(source)); }


        internal static string SourceName(string source)
        {
            if (ModLoader.Mods != null)
                foreach (LoadedMod m in ModLoader.Mods)
                    if (m != null && m.Manifest != null && m.Manifest.ID == source && !string.IsNullOrEmpty(m.Manifest.Name)) return m.Manifest.Name;
            return source;
        }


        private static string OrNull(string source, string key)
        {
            string s = Of(source, key);
            return key == s || key.EndsWith(":" + s, StringComparison.Ordinal) ? null : s;
        }


        internal static string Said(HurtNote n) { return n == null || n.Says == null ? null : Fill(OrNull(n.Source, n.Says.Key), n.Says.Args); }

        private static string Fill(string s, params object[] args)
        {
            if (s == null) return null;
            try { return string.Format(s, args); }
            catch (FormatException) { return s; }
        }




        internal static bool Badge(ModBook book, StateBag bag, int i, out string name, out string tip, out string from)
        {
            name = tip = from = null;
            ModStateDef d = book.DefOf(bag[i]);
            if (d == null || d.Badge == null) return false;
            object[] vars = d.ValuesOf((ModState)bag[i]);
            name = Fill(Of(d.Source, d.Badge), vars);
            tip = Fill(OrNull(d.Source, d.Badge + "_tip"), vars) ?? name;
            from = d.Source == ModApi.Id ? null : FromLine(d.Source);
            return true;
        }




        internal static string Log(Battle b, BattleEvent e, Func<int, string> name, Func<int, string> obj) { return Told(b, e, ".log", name, obj); }


        internal static string Float(Battle b, BattleEvent e, Func<int, string> name, Func<int, string> obj) { return Told(b, e, ".float", name, obj); }

        private static string Told(Battle b, BattleEvent e, string suffix, Func<int, string> name, Func<int, string> obj)
        {
            string source, step;
            if (b == null || !b.Guns.Mods.StepOf(e.Roll, out source, out step)) return null;
            return Fill(OrNull(source, step + suffix), e.UnitId >= 0 ? name(e.UnitId) : "", e.TargetId >= 0 ? obj(e.TargetId) : "", e.Amount);
        }
    }
}
