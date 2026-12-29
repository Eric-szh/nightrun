using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;






    public static class ActRules
    {

        internal const string Refused = "author";




        public static List<ActDef> Buttons(Battle b, Unit u)
        {
            var l = new List<ActDef>();
            foreach (ActDef d in b.Guns.Mods.Acts) if (d.Pick != ActPick.Thing && Has(b, u, d)) l.Add(d);
            return l;
        }


        public const int LeaveRoom = 2;






        public static List<ActSlot> Slots(List<ActDef> acts, int leaveRoom, Battle b = null)
        {
            var l = new List<ActSlot>();
            foreach (ActDef d in acts)
            {
                ActSlot at = d.Group == null ? null : l.Find(s => s.Group == d.Group && s.Acts[0].Source == d.Source);
                if (at == null)
                {
                    at = new ActSlot(d.Group);
                    ActDef head = null;
                    if (d.Group != null && b != null)
                        foreach (ActDef o in b.Guns.Mods.Acts)
                        {
                            if (o.Group != d.Group || o.Source != d.Source || o.Hero != d.Hero || o.Pick == ActPick.Thing) continue;
                            if (head == null) head = o;
                            if (at.Icon == null) at.Icon = o.GroupIcon;
                        }
                    if (head == null) head = d;
                    if (head.AtLeave && leaveRoom > 0) { at.AtLeave = true; leaveRoom--; }
                    else at.Spilled = head.AtLeave;
                    l.Add(at);
                }
                at.Acts.Add(d);
                if (at.Icon == null && d.Group != null) at.Icon = d.GroupIcon;
            }
            return l;
        }




        public static List<ActDef> ThingButtons(Battle b, Unit u, Pos at)
        {
            var l = new List<ActDef>();
            foreach (ActDef d in b.Guns.Mods.Acts) if (d.Pick == ActPick.Thing && Has(b, u, d) && ThingAt(b, u, d, at) != null) l.Add(d);
            return l;
        }




        public static Row ThingAt(Battle b, Unit u, ActDef d, Pos at)
        {
            PoolsState.Pool? item = PoolsState.Thing(b, at);
            Row hit = null;
            var rows = (Row[])b.ListGround(d.Source)["things"];
            List<PoolsState.Pool> all = PoolsState.All(b);
            for (int i = 0; i < rows.Length; i++)
            {
                Row r = rows[i];
                if (!all[i].Covers(at) || Array.IndexOf(d.On, (string)r["kind"]) < 0 || !d.Others && !(bool)r["mine"]) continue;
                if (hit == null || item != null && (int)r["no"] == item.Value.No) hit = r;
            }
            if (hit == null && Array.IndexOf(d.On, "box") >= 0 && b.Containers.Exists(k => k.Pos == at)) hit = new Row(3) { { "kind", "box" }, { "x", at.X }, { "y", at.Y } };
            if (hit != null) return hit;
            Unit t = Array.IndexOf(d.On, "unit") >= 0 ? PersonAt(b, u, d, at) : null;
            if (t != null) return new Row(4) { { "kind", "unit" }, { "x", at.X }, { "y", at.Y }, { "id", t.Id } };
            return Array.IndexOf(d.On, "cell") >= 0 && Named(b, u, d, at) ? new Row(3) { { "kind", "cell" }, { "x", at.X }, { "y", at.Y } } : null;
        }


        private static Unit PersonAt(Battle b, Unit u, ActDef d, Pos at)
        {
            Unit hit = null;
            foreach (Unit t in b.Units)
                if (t.Pos == at && Pickable(u, d, t) && (hit == null || hit.Down)) hit = t;
            return hit;
        }

        private static bool Pickable(Unit u, ActDef d, Unit t) { return t != u && !t.Escaped && (!t.Down || d.Fallen) && OnSide(d.Side, t) && (d.Person == null || d.Person.Is(t)); }


        private static bool Named(Battle b, Unit u, ActDef d, Pos at)
        {
            if (b.ClosedDoorAt(at) || b.Switches.Exists(s => s.Pos == at) || b.IsShelf(at) || b.Alarm != null && b.Alarm.Cell == at) return false;
            object v;
            return Answer(b, d, d.At, u, default(ActChoice), out v) && v != null && Array.Exists((KeyValuePair<Pos, bool>[])v, p => p.Key == at);
        }


        public static ActionQuote Button(Battle b, Unit u, ActDef d)
        {
            if (b.IsOver) return ActionQuote.No("over");
            if (b.FoesThinking()) return ActionQuote.No("thinking");
            if (!Battle.InPlay(u)) return ActionQuote.No("actor");
            return Check(b, u, BattleAction.Registered(d.Id, u.Id), false);
        }


        public static ActLabel Label(Battle b, Unit u, ActDef d, Pos? at = null)
        {
            if (d.Talks) return new ActLabel(null, 0, null, null);
            var c = default(ActChoice);
            c.Cell = at;
            Row on = at != null && d.Pick == ActPick.Thing ? ThingAt(b, u, d, at.Value) : null;
            if (on != null && (string)on["kind"] == "unit") c.Target = b.Find((int)on["id"]);
            if (d.Packs != null) foreach (AllyPack p in AllyItems.Held(b, d.Packs)) { c.Pack = p; break; }
            int ap, stamina;
            bool priced = Fees(b, u, d, c, out ap, out stamina);
            object far = null, desc;
            if (d.Pick == ActPick.Near) far = 1;
            else if (d.Pick == ActPick.Unit || d.Pick == ActPick.Cell) Answer(b, d, d.Range, u, default(ActChoice), out far);
            else if (d.Pick == ActPick.Thing && Answer(b, d, d.Range, u, c, out far) && NextToByDefault(d, far)) far = 1;
            Answer(b, d, d.Desc, u, c, out desc);
            return new ActLabel(priced ? ap : (int?)null, stamina, (int?)far, desc as AllyText);
        }


        public static IEnumerable<BattleAction> Choices(Battle b, Unit u, ActDef d)
        {
            var a = BattleAction.Registered(d.Id, u.Id);
            ActChoice c;
            ActionQuote no;
            switch (d.Pick)
            {
                case ActPick.None: yield return a; break;
                case ActPick.Unit:
                    for (int i = 0; i < b.Units.Count; i++)
                    {
                        a.TargetId = b.Units[i].Id;
                        if (Choose(b, u, d, a, out c, out no)) yield return a;
                    }
                    break;
                case ActPick.Dir:
                case ActPick.Dir8:
                    for (int i = 0; i < LineWay.Count(d.Pick); i++) { a.Cell = u.Pos + LineWay.Vec[i]; yield return a; }
                    break;
                default:
                    bool near = d.Pick == ActPick.Near;
                    for (int i = 0, n = near ? 9 : b.Grid.Count; i < n; i++)
                    {
                        a.Cell = near ? new Pos(u.Pos.X + i % 3 - 1, u.Pos.Y + i / 3 - 1) : b.Grid.At(i);
                        if (Choose(b, u, d, a, out c, out no)) yield return a;
                    }
                    break;
            }
        }





        public static List<Pos> Cells(Battle b, BattleAction a, bool soft = false)
        {
            var l = new List<Pos>();
            ActDef d = Find(b, a.Act);
            Unit u = b.ActorOf(a);
            ActChoice c;
            ActionQuote no;
            object v;
            if (d == null || u == null || d.Cells == null || !Has(b, u, d) || !Choose(b, u, d, a, out c, out no)) return l;
            AllyText says;
            if (d.Packs != null) c.Pack = AllyItems.Held(b, d.Packs).Find(p => a.Pack != 0 ? p.No == a.Pack : AllyItems.Why(b, p, out says) == null);
            if (d.Packs != null && c.Pack == null || !Answer(b, d, d.Cells, u, c, out v) || v == null) return l;
            foreach (KeyValuePair<Pos, bool> p in (KeyValuePair<Pos, bool>[])v) if (p.Value == soft && b.Grid.InBounds(p.Key) && (soft || !l.Contains(p.Key))) l.Add(p.Key);
            return l;
        }




        private static ActDef Find(Battle b, string id) { return (b.Running.Talks != null ? b.Running.Talks.ActOf(id) : null) ?? b.Guns.Mods.ActOf(id); }

        private static bool Has(Battle b, Unit u, ActDef d)
        {
            if (u == null || !u.IsAlly || b.Guns.IsOff(d)) return false;
            if (b.IsYou(u) ? !d.Hero : !Array.Exists(d.Kinds, k => AllyRules.Fits(k, u))) return false;
            if (d.Items != null && !Carries(u, d.Items)) return false;
            if (d.Packs != null && AllyItems.Held(b, d.Packs).Count == 0) return false;
            if (d.State.Name == null) return true;
            ModStateDef s = b.Guns.Mods.StateOf(d.Source, d.State.Name);
            return s != null && d.State.Met(b.Guns.Mods, d.Source, s.BagIn(b, u.States, b.Hero.States, 0));
        }

        private static bool Carries(Unit u, HashSet<string> ids)
        {
            foreach (HeldItem h in u.Hands) if (h != null && (h.IsLight && ids.Contains(Abilities.FlashlightId) || h.Weapon != null && h.Weapon.Id != null && ids.Contains(h.Weapon.Id))) return true;
            if (u.UtilityLight && ids.Contains(Abilities.FlashlightId) || u.UtilityCrowbar && ids.Contains(Abilities.CrowbarId) || u.UtilityBlade != null && u.UtilityBlade.Id != null && ids.Contains(u.UtilityBlade.Id)) return true;
            foreach (string id in ids) if ((u.Passives & Abilities.PassiveOf(id)) != 0) return true;
            return false;
        }


        internal static ActionQuote Check(Battle b, Unit u, BattleAction a, bool picked)
        {
            ActDef d = Find(b, a.Act);
            if (d == null || !Has(b, u, d)) return ActionQuote.No("unknown");
            var c = default(ActChoice);
            ActionQuote no;
            if (picked && !Choose(b, u, d, a, out c, out no)) return no;
            if (d.Packs == null) return Price(b, u, a, d, c, picked);

            no = default(ActionQuote);
            bool asked = false;
            foreach (AllyPack p in AllyItems.Held(b, d.Packs))
            {
                if (a.Pack != 0 && p.No != a.Pack) continue;
                AllyText says;
                string why = AllyItems.Why(b, p, out says);
                c.Pack = p;
                ActionQuote q = why != null ? ActionQuote.No(why, says) : Price(b, u, a, d, c, picked);
                if (q.Allowed) return q;
                if (!asked || no.Why == "allyout") no = q;
                asked = true;
            }
            return asked ? no : ActionQuote.No("allyout");
        }


        private static ActionQuote Price(Battle b, Unit u, BattleAction a, ActDef d, ActChoice c, bool picked)
        {
            object v;
            if (!Answer(b, d, d.Can, u, c, out v)) return ActionQuote.No(Refused);
            if (v is AllyText || v is bool && !(bool)v) return ActionQuote.No(Refused, v as AllyText);
            int ap, stamina;
            if (!Fees(b, u, d, c, out ap, out stamina)) return ActionQuote.No(Refused);
            if (!picked && d.Pick != ActPick.None)
            {
                bool any = false;
                foreach (BattleAction x in Choices(b, u, d)) { any = true; break; }
                if (!any) return ActionQuote.No("target", Nobody(b, u, d));
            }
            if (u.Stamina < stamina) return ActionQuote.No("stamina", stamina, u.Stamina);
            if (u.AP < ap) return ActionQuote.No("ap", ap, u.AP);
            return ActionQuote.Yes(new ActionPlan { Do = a, Act = d, Choice = c }, new ActionPrice { Ap = ap, Stamina = stamina });
        }

        private static bool Fees(Battle b, Unit u, ActDef d, ActChoice c, out int ap, out int stamina)
        {
            ap = stamina = 0;
            if (d.TalkOf != null) return true;
            if (!Num(b, d, d.ApCost, u, c, 1, out ap) || !Num(b, d, d.StaminaCost, u, c, 0, out stamina)) return false;
            ap = b.Priced(u, Stat.Ap, Ways.PaySkill, ap, null, -1, ActionType.Registered);
            stamina = b.Priced(u, Stat.Stamina, Ways.PaySkill, stamina, null, -1, ActionType.Registered);
            return true;
        }


        private static AllyText Nobody(Battle b, Unit u, ActDef d)
        {
            const string key = "nightrun.squad.act_none_";
            object far;
            if (d.Pick == ActPick.Near) return new AllyText(key + "cell", new object[0]);
            if (!Answer(b, d, d.Range, u, default(ActChoice), out far)) return null;
            if (far == null) return d.Sight ? new AllyText(key + "sight", new object[0]) : null;
            return (int)far <= 1 ? new AllyText(key + "near", new object[0]) : new AllyText(key + "far", new object[] { far });
        }


        private static bool Choose(Battle b, Unit u, ActDef d, BattleAction a, out ActChoice c, out ActionQuote no)
        {
            c = default(ActChoice);
            no = default(ActionQuote);
            Pos at = a.Cell;
            List<Pos> span = null;
            switch (d.Pick)
            {
                case ActPick.None: return true;
                case ActPick.Dir:
                case ActPick.Dir8:
                    if (at == u.Pos) return Not("target", out no);
                    int way = LineWay.Picked(d.Pick, u.Pos, at, u.Facing);
                    if (d.Pick == ActPick.Dir) c.Dir = (Dir)way; else c.Way = way;
                    return true;
                case ActPick.Near:
                    if (!b.Grid.InBounds(at)) return Not("target", out no);
                    if (!b.Grid.Adjacent(u.Pos, at)) return Not("reach", out no);
                    if (b.UnitAt(at) != null) return Not("occupied", out no);
                    if (!AllyRules.CanPlace(b, at)) return Not("target", out no);
                    c.Cell = at;
                    return true;
                case ActPick.Unit:
                    Unit t = b.Find(a.TargetId);
                    if (t == null || !Pickable(u, d, t)) return Not("target", out no);
                    c.Target = t;
                    at = t.Pos;
                    break;
                case ActPick.Thing:
                    Row thing = b.Grid.InBounds(at) ? ThingAt(b, u, d, at) : null;
                    if (thing == null) return Not("target", out no);
                    span = PoolsState.Span(b, at);
                    if ((string)thing["kind"] == "unit") c.Target = b.Find((int)thing["id"]);
                    break;
                default:
                    if (!b.Grid.InBounds(at) || b.Grid.Get(at) == Terrain.FullCover || b.Grid.Get(at) == Terrain.Void || b.ClosedDoorAt(at)) return Not("target", out no);
                    break;
            }
            c.Cell = at;
            object far;
            if (!Answer(b, d, d.Range, u, d.Pick == ActPick.Thing ? c : default(ActChoice), out far)) return Not(Refused, out no);
            span = span ?? new List<Pos> { at };
            if (far != null && !span.Exists(q => b.Grid.Reaches(u.Pos, q, (int)far))) { no = (int)far == 1 ? ActionQuote.No("reach") : ActionQuote.No("far", (int)far); return false; }
            if (NextToByDefault(d, far) && !span.Exists(q => b.Grid.Touches(u.Pos, q))) return Not("reach", out no);
            return !d.Sight || at == u.Pos || span.Exists(q => b.CanSee(u.Pos, q)) || Not("sight", out no);
        }


        public static List<AllyPack> Packs(Battle b, ActDef d)
        {
            return d.Packs == null ? new List<AllyPack>() : AllyItems.Held(b, d.Packs).FindAll(p => p.At == PackAt.Slot);
        }


        private static bool NextToByDefault(ActDef d, object far) { return d.Pick == ActPick.Thing && far == null; }

        private static bool Not(string why, out ActionQuote no) { no = ActionQuote.No(why); return false; }

        private static bool OnSide(ActSide s, Unit t)
        {
            return s == ActSide.Any || (s == ActSide.Foe ? !t.IsAlly : t.IsAlly && (s == ActSide.Ours || AllyRules.IsFriend(t)));
        }



        private static bool Num(Battle b, ActDef d, AllyValue v, Unit u, ActChoice c, int none, out int n)
        {
            object got;
            bool ok = Answer(b, d, v, u, c, out got);
            n = got != null ? (int)got : none;
            return ok;
        }





        private static bool Answer(Battle b, ActDef d, AllyValue v, Unit u, ActChoice c, out object got)
        {
            got = null;
            if (v == null) return true;
            if (!v.Asks) { got = v.Fixed; return true; }
            if (b.Guns.IsOff(d)) return false;
            var key = new ActMemo.MemoKey { Of = v, Actor = u.Id, Target = c.Target != null ? c.Target.Id : -1, Cell = c.Cell != null ? b.Grid.Index(c.Cell.Value) : -1, Dir = c.Way ?? (c.Dir != null ? (int)c.Dir.Value : -1), Pack = c.Pack != null ? c.Pack.No : 0 };
            Dictionary<ActMemo.MemoKey, object> known = b.Guns.Busy ? null : ActMemo.For(b);
            if (known == null || !known.TryGetValue(key, out got))
            {
                got = new ActAsk(b, d, v, u, c).Run();
                if (known != null) known[key] = got;
            }
            if (!ReferenceEquals(got, ActAsk.Bad)) return true;
            got = null;
            return false;
        }


        internal static CallRow Facts(Battle b, ActDef d, Unit u, ActChoice c)
        {
            ModBook book = b.Guns.Mods;
            var r = new CallRow(24)
            {
                { "actor", ModFacts.Person(book, d.Source, u) }, { "hero", ModFacts.Hero(d.Source, b) }, { "controlled", ModFacts.Person(book, d.Source, b.Player) }, { "round", b.Round }, { "room", ModFacts.States(book, d.Source, b.States) },
                { "ap", u.AP }, { "stamina", u.Stamina },
            };
            if (c.Target != null) r["target"] = ModFacts.Person(book, d.Source, c.Target);
            if (c.Cell != null) r["cell"] = AuthorCalls.Cell(c.Cell.Value);
            if (c.Cell != null && d.Pick == ActPick.Thing) r["thing"] = ThingAt(b, u, d, c.Cell.Value);
            if (c.Dir != null || c.Way != null) r["dir"] = LineWay.Names[c.Way ?? (int)c.Dir.Value];
            if (c.Pack != null) r["item"] = AllyItems.Item(b, d.Source, c.Pack);
            if (d.Person != null) d.Person.Tell(b, r);
            return r;
        }






        internal static bool Run(Battle b, Unit u, in ActionQuote q)
        {
            ActDef d = q.Plan.Act;
            ActChoice c = q.Plan.Choice;
            object loud;
            if (!Answer(b, d, d.Noise, u, c, out loud)) return false;
            Pos from = u.Pos;
            bool calm = loud != null && b.AnyoneCalmNear(from);
            bool watched = ((IActionHost)b).CaptainWatching();
            var run = new ActCalls(b, d, u, c);
            run.Run();
            if (run.Undone)
            {
                if (b.Rehearsing) b.Rehearsal.Says = run.Says;
                return false;
            }
            if (c.Cell != null || c.Step != null) u.Facing = DirUtil.Toward(from, c.Step != null ? from + c.Step.Value : c.Cell.Value, u.Facing);
            if (watched && run.Kind != null) ((IActionHost)b).CaptainRespond(new BattleAction { Type = run.Kind.Value }, u);
            if (loud == null || (int)loud == 0 || b.IsOver) return true;
            b.Note(new ActEffect { What = "sound", UnitId = u.Id, Cell = from, Lo = (int)loud, Hi = (int)loud });
            b.MakeNoise((int)loud, from, NoiseKind.Thud, calm);
            return true;
        }





        internal static ActionForecast Forecast(Battle b, BattleAction a)
        {
            ActionQuote q = b.Quote(a);
            if (!q.Allowed) return new ActionForecast(q);
            Battle sim = b.Clone(1UL, true);
            ulong dice = sim.RngSig();
            string why;
            bool ok = ActionDesk.Try(sim, a, out why);
            DevTape.Rehearsed(sim, dice);
            var f = new ActionForecast(ok ? q : ActionQuote.No(why, sim.Rehearsal.Says));
            if (!ok) return f;
            if (!sim.IsOver) ((IActionHost)sim).Notice();
            foreach (Unit u in b.Units)
            {
                Unit now = u.Mood == Mood.Unaware && !u.IsAlly && !u.Down ? sim.Find(u.Id) : null;
                if (now != null && !now.Down && now.Mood != Mood.Unaware) f.Noticed.Add(u.Id);
            }
            foreach (LookWalk w in sim.CasingWalks) if (w.About != 0 && b.CasingWalkOf(w.UnitId) == null) f.Looking.Add(w.UnitId);
            foreach (Unit u in b.Units)
            {
                Unit now = !u.IsAlly && !u.Down ? sim.Find(u.Id) : null;
                if (now != null && !now.Down && (now.Intent.Kind != u.Intent.Kind || now.Intent.Card != u.Intent.Card || PinRules.LeftOf(now) != PinRules.LeftOf(u))) f.Reshown.Add(now);
            }
            f.Effects.AddRange(sim.Rehearsal.Effects);
            f.Chancy = sim.Rehearsal.Chancy;
            foreach (RehearsedAttack x in sim.Rehearsed) if (x.ById == a.ActorId) f.Hits.AddRange(x.Hits);
            f.Alert = b.PreviewParts(sim.Rehearsal.AlertParts());
            return f;
        }
    }


    internal sealed class ActAsk : AuthorCalls
    {

        internal static readonly object Bad = new object();

        private readonly ActDef _d;
        private readonly AllyValue _v;
        private readonly Unit _u;
        private readonly ActChoice _c;

        internal ActAsk(Battle b, ActDef d, AllyValue v, Unit u, ActChoice c) : base(b, 100) { _d = d; _v = v; _u = u; _c = c; }

        protected override string What { get { return _d.What + "（" + _v.Field + "）"; } }
        protected override void Say(string why) { ModRegistry.Say(What, why); }
        protected override bool Chance(int permille) { return false; }
        protected override void Sound(Pos at, int noise) { }

        internal object Run()
        {
            Row ctx = ActRules.Facts(B, _d, _u, _c);
            ctx["look"] = Act(LookAct);
            ctx["trip_get"] = Act(TripGetAct);
            ctx["line"] = Act(LineAct);
            ctx["blast"] = Act(BlastAct);
            ctx["ground"] = Act(a => B.ListGround(_d.Source));
            ctx["can_lay"] = Act(a => B.CanLayGround(a, _u, _d.Source));
            ctx["carried"] = Act(a => Deals.Listed(B.Guns.Pockets.Things(B)));
            ctx["cash"] = Act(a => One("value", B.Guns.Purse.Cash));
            object raw = null, got = null;

            Exception thrown = Guard(() => { raw = _v.Ask(ctx); if (raw != null) got = _v.Read(raw); });
            if (thrown != null) { B.Guns.Failed(_d, What, thrown); return Bad; }
            if (raw == null) return null;
            if (got != null) return got;
            if (ModRegistry.First(What + "坏值")) Say("函数交回 " + SiteFields.Show(raw) + "，不能用，这个按钮按不了");
            return Bad;
        }






        private Row LineAct(Row a)
        {
            Pos d;
            object v;
            bool all = a.TryGetValue("dir", out v) && v as string == "all", ok = UnitCalls.Way8(a, _c.Step, out d) || all;
            if (!ok) Say("line 的 dir 要写 all 或 " + string.Join("、", LineWay.Names));
            Pos from = _u.Pos;
            if (a.TryGetValue("from", out v))
            {
                Pos c;
                if (UnitCalls.RoomCell(B, v, out c)) from = c;
                else { ok = false; Say("line 的 from 要写房间里的一格 { x, y }"); }
            }
            Pos? start;
            if (!UnitCalls.LineStart(B, a, out start)) { ok = false; Say("line 的 start 要写房间里的一格 { x, y }"); }
            var l = new List<Pos>();
            if (ok) foreach (Pos way in all ? LineWay.Vec : new[] { d }) l.AddRange(UnitCalls.Line(B, from, way, a, start));
            return new Row(2) { { "ok", ok }, { "cells", l.ConvertAll(Cell).ToArray() } };
        }





        private Row BlastAct(Row a)
        {
            object v;
            Pos c;
            bool ok = Spot(a.TryGetValue("cell", out v) ? v : a, out c) && UnitCalls.Blastable(B, c);
            List<Pos> l = ok ? B.ThrownBlastCells(c, UnitCalls.BlastRadius(a)) : new List<Pos>();
            return new Row(2) { { "ok", ok }, { "cells", l.ConvertAll(Cell).ToArray() } };
        }
    }


    internal sealed class ActCalls : UnitCalls
    {
        private readonly ActDef _d;
        private readonly Unit _u;
        private readonly ActChoice _c;
        private bool _refused, _threw;





        internal ActionType? Kind { get; private set; }
        private bool _walked;

        protected override bool Before(ActionType kind)
        {
            bool first = kind == ActionType.Move ? !_walked : Kind != kind && Kind != ActionType.Shoot;
            if (kind == ActionType.Move) _walked = true;
            if (kind == ActionType.Shoot || Kind == null || Kind == ActionType.Move) Kind = kind;
            IActionHost h = B;
            if (!first || !h.AnyMercWatch()) return true;
            int hp = _u.Hp;
            bool stopped = h.MercBeforeAction(new BattleAction { Type = kind }, _u);
            if (stopped || _u.Hp != hp) Did = true;
            return !stopped;
        }

        protected override bool MayWalk { get { return true; } }
        protected override Dir? Chosen { get { return _c.Dir; } }
        protected override Pos? ChosenStep { get { return _c.Step; } }


        internal AllyText Says { get; private set; }

        internal bool Undone { get { return !Did && (_refused || _threw); } }

        internal ActCalls(Battle b, ActDef d, Unit u, ActChoice c) : base(b) { _d = d; _u = u; _c = c; }

        protected override string Source { get { return _d.Source; } }
        protected override string Whose { get { return _d.What; } }
        protected override SitePerson Speaker { get { return _d.Person; } }
        protected override Unit Doer { get { return _u; } }
        protected override int TellNo { get { return _d.TalkOf ?? B.Guns.Mods.NoOf(_d); } }

        internal void Run()
        {
            CallRow ctx = ActRules.Facts(B, _d, _u, _c);
            ctx.Calls = this;
            Fill(ctx);
            ctx["refuse"] = Act(Refuse);
            Exception thrown = Guard(() => _d.Do(ctx));
            _threw = thrown != null;
            if (Stopped) Say("动作调得太多，停在这里");
            else if (_threw) B.Guns.Failed(_d, Whose, thrown);
        }


        private Row Refuse(Row a)
        {
            object v;
            if (Did) { Say("已经做成过别的，refuse 不收"); return Ok(false); }
            _refused = true;
            if (Blocked != null) Says = Blocked;
            else if (a.TryGetValue("why", out v) && v != null) Says = AllyFields.Line(v);
            return Ok(true);
        }
    }
}
