using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal sealed class AllyStep
    {

        internal Pos? To;

        internal string Act;
        internal int Target = -1;
        internal Pos? Cell;

        internal BattleAction For(Unit u)
        {
            BattleAction a = To != null ? BattleAction.Move(To.Value) : BattleAction.Registered(Act, u.Id);
            a.ActorId = u.Id;
            if (To != null) return a;
            a.TargetId = Target;
            if (Cell != null) a.Cell = Cell.Value;
            return a;
        }


        internal static string Write(AllyStep s)
        {
            if (s == null) return "";
            Pos? at = s.To ?? s.Cell;
            return (s.To != null ? "" : s.Act) + "|" + s.Target + (at != null ? "|" + at.Value.X + "|" + at.Value.Y : "");
        }

        internal static AllyStep Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] p = text.Split('|');
            var s = new AllyStep { Target = int.Parse(p[1]) };
            Pos? at = p.Length > 3 ? new Pos(int.Parse(p[2]), int.Parse(p[3])) : (Pos?)null;
            if (p[0] == "") s.To = at; else { s.Act = p[0]; s.Cell = at; }
            return s;
        }

        internal string Name { get { return To != null ? "走到 " + To.Value : "按 " + Act; } }
    }





    internal static class AllyMind
    {

        internal sealed class Choices
        {
            internal readonly List<Row> Moves = new List<Row>(), Acts = new List<Row>();
            internal bool None { get { return Moves.Count == 0 && Acts.Count == 0; } }
        }

        internal static Choices Read(Battle b, AllyDef d, Unit u)
        {
            var c = new Choices();
            int busy = b.Guns.Aside();
            try
            {
                int cells = b.MoveCellsOf(u);
                int[] dist = cells > 0 ? b.Grid.Flood(u.Pos, b.IsOccupied, cells, null) : new int[0];
                HashSet<Pos> shun = b.ShunnedBy(u, Prey(b));
                var q = default(ActionQuote);
                bool asked = false;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] <= 0) continue;
                    var s = new AllyStep { To = b.Grid.At(i) };
                    if (b.Doorway(s.To.Value)) continue;
                    int steps = dist[i];
                    if (shun != null && b.PathFrom(u, s.To.Value, cells, out steps).Exists(shun.Contains)) continue;
                    if (!asked || u.FreeSteps > 0) { q = b.Quote(s.For(u)); asked = true; }
                    if (q.Allowed) c.Moves.Add(new Row(3) { { "move", AuthorCalls.Cell(s.To.Value) }, { "steps", steps }, { "ap", q.Ap } });
                }
                foreach (ActDef act in ActRules.Buttons(b, u))
                    foreach (BattleAction a in ActRules.Choices(b, u, act))
                    {
                        ActionQuote p = b.Quote(a);
                        if (!p.Allowed) continue;
                        var r = new Row(4) { { "act", act.Source == d.Source ? act.Name : act.Id }, { "ap", p.Ap }, { "stamina", p.Stamina } };
                        if (act.Pick == ActPick.Unit) r["target"] = a.TargetId;
                        else if (LineWay.Count(act.Pick) > 0) r["dir"] = LineWay.Names[LineWay.Picked(act.Pick, u.Pos, a.Cell, u.Facing)];
                        else if (act.Pick != ActPick.None) r["cell"] = AuthorCalls.Cell(a.Cell);
                        c.Acts.Add(r);
                    }
            }
            finally { b.Guns.Back(busy); }
            return c;
        }


        internal static AllyStep StepOff(Battle b, AllyDef d, Unit u, Choices can)
        {
            Row near = can.Moves[0];
            foreach (Row r in can.Moves) if ((int)r["steps"] < (int)near["steps"]) near = r;
            return ReadStep(b, d, u, near);
        }


        private static Pos[] Prey(Battle b)
        {
            List<Unit> foes = b.Units.FindAll(x => !x.IsAlly && !x.Down && x.Mood == Mood.Hostile);
            return foes.Count > 0 ? foes.ConvertAll(x => x.Pos).ToArray() : new[] { b.Hero.Pos };
        }

        private static Row Facts(Battle b, AllyDef d, Unit u, Choices can)
        {
            Row r = FoeFacts.Room(b, d.Source);
            r["who"] = FoeFacts.Person(b, d.Source, u);
            r["hero"] = FoeFacts.Person(b, d.Source, b.Hero);
            ModFacts.Room(r, b, d.Source);
            r["ap"] = u.AP;
            r["stamina"] = u.Stamina;
            r["moves"] = can.Moves.ToArray();
            r["acts"] = can.Acts.ToArray();
            r["next_to"] = new Func<Row, Row>(a => NextTo(b, u, a));
            return r;
        }


        private static int PersonId(object v)
        {
            var who = v as Row;
            if (who != null) who.TryGetValue("id", out v);
            return ModRegistry.Whole(v) ?? -1;
        }


        private static Row NextTo(Battle b, Unit u, Row a)
        {
            object v;
            Unit t = b.Find(a.TryGetValue("target", out v) ? PersonId(v) : -1);
            Pos from = (a.TryGetValue("cell", out v) ? Cell(b, v) : null) ?? u.Pos;
            return new Row(1) { { "ok", t != null && b.Grid.Adjacent(from, t.Pos) } };
        }


        internal static AllyStep Ask(Battle b, AllyDef d, Unit u, Choices can, int step, bool mayWait, out FoeReply wait)
        {
            wait = null;
            var asked = new FoeReply(d.What, d.Source);
            Row facts = Facts(b, d, u, can);
            facts["step"] = step;
            facts["later"] = new Func<int, Action<object>>(asked.Later);
            object back;
            AuthorCalls.Enter();
            try { back = FoeReply.Copy(d.Brain(facts), 0); }
            catch (Exception e) { asked.Close(); b.Guns.Failed(d.BrainLine, d.What + "（brain）", e); return null; }
            finally { asked.Shut(); AuthorCalls.Leave(); }
            if (back == null && asked.Wants && !asked.Answered && mayWait) { wait = asked; return null; }
            if (asked.Wants) { object told; if (asked.Take(out told) && back == null) back = told; }
            return ReadStep(b, d, u, back);
        }


        internal static AllyStep ReadStep(Battle b, AllyDef d, Unit u, object back)
        {
            if (back == null) return null;
            var row = back as Row;
            if (row == null) return Bad(b, d, "交回来的要是 Dictionary<string, object>，" + back.GetType().Name + " 不认");
            var s = new AllyStep();
            bool slant = false;
            foreach (KeyValuePair<string, object> kv in row)
                switch (kv.Key)
                {
                    case "ap": case "stamina": case "steps": break;
                    case "move":
                        s.To = Cell(b, kv.Value);
                        if (s.To == null) return Bad(b, d, "move 要写地图里的一格 { x, y }");
                        break;
                    case "act":
                        var name = kv.Value as string;
                        s.Act = string.IsNullOrEmpty(name) ? null : AllyDef.Full(d.Source, name);
                        if (b.Guns.Mods.ActOf(s.Act) == null) return Bad(b, d, "没有 " + SiteFields.Show(kv.Value) + " 这个按钮");
                        break;
                    case "target":
                        s.Target = PersonId(kv.Value);
                        break;
                    case "cell":
                        s.Cell = Cell(b, kv.Value);
                        if (s.Cell == null) return Bad(b, d, "cell 要写地图里的一格 { x, y }");
                        break;
                    case "dir":
                        int at = Array.IndexOf(LineWay.Names, kv.Value as string);
                        if (at < 0) return Bad(b, d, "dir 要写 " + string.Join("、", LineWay.Names));
                        s.Cell = u.Pos + LineWay.Vec[at];
                        slant = at >= 4;
                        break;
                    default: AllyTurns.Say(b, d.What + "：交回的那一步里没有 " + kv.Key + " 这一项，不看它"); break;
                }
            if (slant && s.Act != null && b.Guns.Mods.ActOf(s.Act).Pick == ActPick.Dir) return Bad(b, d, "这个按钮只有上下左右，dir 要写 up、down、left 或 right");
            if (s.To != null != (s.Act != null)) return s;
            return Bad(b, d, "一步要写 move 或者 act，只写一样");
        }

        private static AllyStep Bad(Battle b, AllyDef d, string why) { AllyTurns.Say(b, d.What + "：" + why + "，这一步不做，他这回合不动了"); return null; }

        private static Pos? Cell(Battle b, object v)
        {
            Row d = ModRegistry.Table(v);
            object x, y;
            if (d == null || !d.TryGetValue("x", out x) || !d.TryGetValue("y", out y) || ModRegistry.Whole(x) == null || ModRegistry.Whole(y) == null) return null;
            var p = new Pos(ModRegistry.Whole(x).Value, ModRegistry.Whole(y).Value);
            return b.Grid.InBounds(p) ? p : (Pos?)null;
        }


        internal static AllyText Plan(Battle b, AllyDef d, Unit u)
        {
            if (d.Plan == null || b.Guns.IsOff(d.PlanLine)) return null;
            Row facts = Facts(b, d, u, Read(b, d, u));
            object back;
            AuthorCalls.Enter();
            try { back = d.Plan(facts); }
            catch (Exception e) { b.Guns.Failed(d.PlanLine, d.What + "（plan）", e); return null; }
            finally { AuthorCalls.Leave(); }
            AllyText t = back != null ? AllyFields.Line(back) : null;
            if (back != null && t == null) AllyTurns.Say(b, d.What + "：plan 要交回字表键，或 [字表键, 数…]，" + SiteFields.Show(back) + " 不认");
            return t;
        }
    }
}
