using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRun.Rules
{





    internal static class PinRules
    {
        internal const int MostTurns = 99;


        internal static bool Stuck(Unit u) { return u != null && u.State<PinnedState>() != null; }


        internal static bool Holds(Battle b, int byId) { return b.Units.Exists(u => u.State<PinnedState>() != null && u.State<PinnedState>().LeftOf(byId) > 0); }


        internal static int LeftOf(Unit u) { PinnedState s = u.State<PinnedState>(); return s != null ? s.Left : 0; }




        internal static void Put(Battle b, Unit by, Unit t, int turns)
        {
            foreach (Unit o in b.Units) if (o != t) Let(b, o, by.Id);
            PinnedState s = t.State<PinnedState>();
            bool fresh = s == null, calm = t.Mood != Mood.Hostile && !t.Pest, coming = calm && t.Intent.Kind == IntentKind.Investigate;
            if (fresh) PinnedState.On(t, s = PinnedState.Before(b, t, calm));
            s.Add(by.Id, turns);
            b.Emit(EventType.Pinned, t.Id, by.Id, turns, t.Pos, by.Pos);
            if (!t.Pest) b.OnPlayerAttacked(t, by);
            if (b.IsOver) return;
            if (calm && t.StunTurns <= 0 && b.AnyoneCalmNear(t.Pos, t))
            {
                if (b.PainStuck(t)) t.ShoutOwed = true; else b.CallOut(t, by);
            }
            if (fresh && !b.IsOver) Reshow(b, t, calm, coming);
        }


        private static void Reshow(Battle b, Unit t, bool calm, bool coming)
        {
            if (t.Down || t.StunTurns > 0 || t.Id == b._actingUnitId || !coming && (calm || t.Intent.Kind == IntentKind.None)) return;
            if (coming)
            {
                if (b.PainStuck(t)) return;
                Struggle(t, t.State<PinnedState>());
                t.State<PinnedState>().Show(b, t);
                t.State<PinnedState>().Untouch();
                b.EmitIntent(t);
                return;
            }
            if (Stands(b, t) && Ask(b, t) != Break) return;
            if (AnyInReach(b, t)) FoeTargets.Choose(b, t);
            FoeTargets.Reaim(b, t);
            t.State<PinnedState>().Untouch();
        }


        internal static bool Let(Battle b, Unit u, int byId)
        {
            PinnedState s = u.State<PinnedState>();
            if (s == null || !s.Remove(byId)) return false;
            Unit by = b.Find(byId);
            b.Emit(EventType.Unpinned, u.Id, byId, s.Left, u.Pos, by != null ? by.Pos : u.Pos);
            if (s.Blank) Free(b, u, s);
            return true;
        }


        internal static void LetGo(Battle b)
        {
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                PinnedState s = u.State<PinnedState>();
                if (s == null) continue;
                if (u.Down) { PinnedState.Off(u); continue; }
                foreach (int id in s.By)
                {
                    Unit by = b.Find(id);
                    if (by == null || by.Down || by.Escaped || by.StunTurns > 0 || !b.Grid.Adjacent(by.Pos, u.Pos)) Let(b, u, id);
                }
                if (!b.IsOver && Stuck(u)) StillReaches(b, u);
            }
        }


        private static void StillReaches(Battle b, Unit u)
        {
            Unit t = b.TargetFor(u);
            if (!FoeTargets.Follows(u.Intent.Kind) || t.Down || t.Escaped || b._actingUnitId >= 0 || Does(b, u)) return;
            if (AnyInReach(b, u)) FoeTargets.Choose(b, u);
            FoeTargets.Reaim(b, u);
        }





        private static void Free(Battle b, Unit u, PinnedState s)
        {
            PinnedState.Off(u);
            if (b.IsOver || u.Down || u.StunTurns > 0 || u.Id == b._actingUnitId || !s.Showing(u)) return;
            if (!s.CanReturn(b))
            {
                if (u.Intent.Kind != IntentKind.Struggle && Stands(b, u)) return;
                b.Replan(u);
                if (u.Intent.Kind != IntentKind.Struggle) return;
                u.Intent = new Intent();
                b.EmitIntent(u);
                return;
            }
            bool called = s.Return(u);
            if ((u.Intent.Kind == IntentKind.AlarmRun || u.Intent.Kind == IntentKind.AlarmPull) && (u.Id != b.AlarmRunnerId || !b.AlarmArmed)) u.Intent = new Intent();
            if (u.Intent.Kind == IntentKind.None) { b.EmitIntent(u); return; }
            if (called) FoeTargets.Reaim(b, u);
            else if (s.Touched) b.Replan(u);
            else { if (b.Grid.InBounds(u.Intent.Dest)) b._claimed.Add(b.Grid.Index(u.Intent.Dest)); b.EmitIntent(u); }
        }




        private static bool Walks(CardDef c)
        {
            return c != null && (c.Move > 0 || c.Mode == CardMode.Charge || c.Mode == CardMode.Flee || c.Kind == CardKind.RatBurrow || c.Kind == CardKind.RatSwarm);
        }


        internal static bool Allows(Battle b, Unit u, CardKind k) { return !Stuck(u) || !Walks(b.CardDefOf(u.Cards != null ? u.Cards.Deck : DeckKind.None, k)); }


        internal static bool Plan(Battle b, Unit u, HashSet<int> claimed, CardKind same)
        {
            PinnedState s = u.State<PinnedState>();
            if (s == null) return false;
            if (u.Panicked || !u.Pest && u.Mood != Mood.Hostile || Ask(b, u) == Break) Struggle(u, s);
            else
            {
                if (u.Id == b.AlarmRunnerId) b.PlanAlarm(u, claimed);
                else
                {
                    CardState c = u.Cards;
                    if (c != null && c.WindUp != 0 && Walks(b.CardDefOf(c.Deck, (CardKind)c.WindUp))) { c.WindUp = 0; c.WindUpCells = null; }
                    if (same != CardKind.None) b.ApplyCard(u, same, claimed);
                    else u.Brain.Plan(b, u, claimed);
                    if (u.Intent.Kind == IntentKind.Dash) { u.Intent = new Intent(); u.Brain.Plan(b, u, claimed); }
                }
                if (!Does(b, u)) Struggle(u, s);
            }
            s.Show(b, u);
            claimed.Add(b.Grid.Index(u.Pos));
            return true;
        }

        private static void Struggle(Unit u, PinnedState s)
        {
            CardState c = u.Cards;
            if (c != null) { c.WindUp = 0; c.WindUpCells = null; c.Line2 = null; }
            u.JustBit = false;
            u.Intent = new Intent { Kind = IntentKind.Struggle, From = u.Pos, Dest = u.Pos, TargetId = s.By[0] };
        }


        private static bool Stands(Battle b, Unit u)
        {
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue: case IntentKind.LockOn: case IntentKind.Snatch: case IntentKind.Reposition: case IntentKind.Charge: case IntentKind.Flee:
                case IntentKind.AlarmRun: case IntentKind.Haul: case IntentKind.Dash: case IntentKind.Investigate: case IntentKind.Relocate: case IntentKind.TipShelf: case IntentKind.Shutter:
                    return false;
                case IntentKind.Devour: return u.Intent.Dest == u.Pos;
                case IntentKind.Zone: case IntentKind.WindUp: case IntentKind.Unleash:
                    return u.Intent.Card == CardKind.GrenadeShot ? u.Intent.Dest == u.Pos : !Walks(b.CurrentCard(u));
            }
            return true;
        }


        private static bool Does(Battle b, Unit u)
        {
            Intent it = u.Intent;
            if (it.Kind == IntentKind.None) return false;
            if (it.Kind == IntentKind.Wait) return it.Card != CardKind.None || b.IsCaptain(u);
            if (it.Card == CardKind.GrenadeShot) return it.Dest == u.Pos && b.CanShoot(u, u.Pos, b.TargetFor(u).Pos);
            if (Stands(b, u)) return true;
            if (it.Kind == IntentKind.Pursue || it.Kind == IntentKind.LockOn || it.Kind == IntentKind.Snatch) return b.Grid.Adjacent(u.Pos, b.TargetFor(u).Pos);
            bool fires;
            return it.Kind == IntentKind.Reposition && it.Card != CardKind.None && b.SeekStand(u, b.TargetFor(u).Pos, out fires) == u.Pos && fires;
        }


        internal static bool Reaches(Battle b, Unit u, Unit t)
        {
            return Battle.GunHasRounds(u) ? b.CanShoot(u, u.Pos, t.Pos) && b.PelletsReach(u, u.Pos, t.Pos) : b.Grid.Adjacent(u.Pos, t.Pos);
        }

        private static bool AnyInReach(Battle b, Unit u) { return b.Units.Exists(t => t.IsAlly && !t.Down && Reaches(b, u, t)); }




        internal static bool Act(Battle b, Unit u)
        {
            if (u.Intent.Kind != IntentKind.Struggle) return false;
            if (!u.Panicked && b.PainBreaks(u) && !b.IsNumb(u)) { b.Flee(u); return true; }
            PinnedState s = u.State<PinnedState>();
            if (s == null) return true;
            Unit by = b.Find(s.By[0]);
            if (by != null) u.Facing = DirUtil.Toward(u.Pos, by.Pos, u.Facing);
            if (u.Cards != null) u.Cards.Shielded = false;
            s.Shake();
            b.Emit(EventType.Struggled, u.Id, by != null ? by.Id : -1, s.Left, u.Pos, by != null ? by.Pos : u.Pos);
            if (s.Blank) PinnedState.Off(u);
            return true;
        }


        internal static void Forget(Unit u) { PinnedState s = u.State<PinnedState>(); if (s != null) s.Forget(); }



        private const string Break = "break", Fight = "fight";


        private static string Ask(Battle b, Unit u)
        {
            foreach (TargetRule r in b.Guns.Mods.HoldRules)
            {
                if (!r.Covers(b, u) || b.Guns.IsOff(r)) continue;
                object back;
                Row facts = Facts(b, u, r.Source);
                AuthorCalls.Enter();
                try { back = r.Pick(facts); }
                catch (Exception e) { b.Guns.Failed(r, r.What, e); continue; }
                finally { AuthorCalls.Leave(); }
                if (back == null) continue;
                var pick = back as string;
                if (pick == Break || pick == Fight) return pick;
                if (ModRegistry.First(r.What + "怎么选")) ModRegistry.Say(r.What, "只收 break、fight 或者空，这一次不算");
            }
            return null;
        }


        private static Row Facts(Battle b, Unit u, string source)
        {
            ModBook book = b.Guns.Mods;
            PinnedState s = u.State<PinnedState>();
            var by = new List<Row>();
            foreach (int id in s.By)
            {
                Unit x = b.Find(id);
                if (x == null) continue;
                Row d = ModFacts.Person(book, source, x);
                d["turns"] = s.LeftOf(id);
                by.Add(d);
            }
            return new Row(5) { { "round", b.Round }, { "room", ModFacts.States(book, source, b.States) }, { "foe", FoeTargets.FoeRow(b, u, source) }, { "by", by.ToArray() }, { "can_hit", AnyInReach(b, u) } };
        }
    }
}
