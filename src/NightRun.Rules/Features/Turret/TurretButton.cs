using System;
using System.Collections.Generic;
using NightRunBuiltIn;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;





    internal sealed class TurretButton
    {
        private readonly TurretPartDef _part;
        private readonly int _no;
        private string Key { get { return _part.Key + _no; } }

        private TurretButton(TurretPartDef part, int no) { _part = part; _no = no; }


        internal static bool Make(TurretPartDef part)
        {
            for (int i = 1; i <= part.Fits; i++)
            {
                var b = new TurretButton(part, i);
                var row = new Row(part.Button);
                row.Remove("state");
                row["who"] = GunRegistry.BuiltInSource + ":" + OwnTurret.Kind;
                row["ap"] = (Func<Row, object>)(at => { var p = (Row)at["part"]; return b.Cost((int[])p["data"], (int)p["used"]); });
                ActDef d = ActFields.Read(part.Source, "turret_" + part.Key + i, row, b.Press);
                if (d == null) return false;
                d.Part = b;
                part.Buttons.Add(d);
            }
            return true;
        }


        internal static ModStateDef Widen(ModStateDef turret, IEnumerable<TurretPartDef> parts)
        {
            var ints = new List<string>();
            var lists = new List<string>();
            var quiet = new HashSet<string>();
            foreach (TurretPartDef p in parts)
                for (int i = 1; p.IsWeapon && i <= p.Fits; i++)
                {
                    string has = OwnTurret.Has + p.Key + i, used = OwnTurret.Used + p.Key + i, data = OwnTurret.Data + p.Key + i;
                    ints.Add(has); ints.Add(used); lists.Add(data);
                    if (i > p.FitsBase) quiet.UnionWith(new[] { has, used, data });
                }
            return turret.AddVars(ints, lists, quiet);
        }

        private static ModStateDef Def(Battle b) { return b.Guns.Mods.StateOf(GunRegistry.BuiltInSource, OwnTurret.State); }


        internal bool On(Unit u) { ModState s = Of(u); return s != null && s.Get(OwnTurret.Has + Key) == 1 && TurretParts.Of(_part.Id) == _part; }
        private static ModState Of(Unit u) { return u.States.Find(ModStateDef.Key(GunRegistry.BuiltInSource, OwnTurret.State)); }


        internal Row Tell(Unit u)
        {
            ModState s = Of(u);
            return new Row { { "no", _no }, { "data", s.List(OwnTurret.Data + Key).Clone() }, { "used", s.Get(OwnTurret.Used + Key) ?? 0 } };
        }

        private int Cost(int[] n, int used) { return OwnTurret.Price(n, used, _part.Presses == 0 ? 1 : n[_part.Presses]); }

        private void Press(Row ctx)
        {
            object done = _part.Act(ctx);
            if (done is bool && !(bool)done) { ((Func<Row, Row>)ctx["refuse"])(null); return; }
            var calls = (ActCalls)((CallRow)ctx).Calls;
            if (calls.Undone) return;
            var part = (Row)ctx["part"];
            int used = (int)part["used"];
            calls.Mark((b, u) =>
            {
                ModStateDef d = Def(b);
                return new KeyValuePair<ModStateDef, Row>(d, OwnTurret.After(ModState.Read(u.States, d), Key, used, Cost((int[])part["data"], used)));
            });
        }


        internal static object Ahead(Row at)
        {
            object v;
            var l = new List<Row>();
            if (!((Row)((Row)at["item"])["states"]).TryGetValue(OwnTurret.State, out v)) return l;
            var s = (Row)v;
            foreach (TurretPartDef p in TurretParts.All)
                for (int i = 1; p.Ahead != null && i <= p.Fits; i++)
                    if ((int)s[OwnTurret.Has + p.Key + i] == 1) l.AddRange(p.AheadOf(new Row(at) { ["part"] = new Row { { "no", i }, { "data", s[OwnTurret.Data + p.Key + i] }, { "used", 0 } } }));
            return l;
        }
    }

    internal abstract partial class UnitCalls
    {

        internal void Mark(Func<Battle, Unit, KeyValuePair<ModStateDef, Dictionary<string, object>>> what)
        {
            KeyValuePair<ModStateDef, Dictionary<string, object>> w = what(B, Doer);
            if (ModState.Hang(B, Doer, w.Key, w.Value)) Note("set_state", Doer, 0, w.Key.Id);
        }
    }
}
