using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public struct PackSeen
    {
        public long No;
        public string Item;
        public PackFrom Where;
        public object Thing;
        public CellCharge Cell;
    }





    public static class AllyItems
    {

        public static AllyItemDef DefOf(ModBook mods, AllyPack p) { return p.Item != null ? mods.AllyItemOf(p.Item) : null; }


        public static AllyPack PackOf(Battle b, Unit u)
        {
            AllyItemState s = AllyRules.IsFriend(u) ? u.States.Get<AllyItemState>() : null;
            return s != null ? AllyPacksState.Of(b.Hero.States, s.No) : null;
        }


        public static Unit UnitOf(Battle b, AllyPack p)
        {
            if (p.At != PackAt.Field) return null;
            foreach (Unit u in b.Units) if (!u.Escaped && PackOf(b, u) == p && !IsPart(u)) return u;
            return null;
        }


        internal static bool IsPart(Unit u) { AllyItemState s = u.States.Get<AllyItemState>(); return s != null && s.Part; }







        public static void Sync(StateBag bag, ModBook mods, IList<PackSeen> seen)
        {
            foreach (AllyPack p in AllyPacksState.In(bag)) if (p.Item != null) p.Handy = false;
            foreach (PackSeen s in seen)
            {
                AllyItemDef d = mods.AllyItemOf(s.Item);
                if (d == null) continue;
                AllyPack p = AllyPacksState.Of(bag, s.No);
                bool fresh = p == null;
                if (fresh) AllyPacksState.Add(bag, p = new AllyPack { No = s.No, Item = s.Item });
                p.Handy = (d.From & s.Where) != 0;
                if (p.Away) continue;
                p.Kind = d.Kind;
                p.Cell = d.Cell ? s.Cell : default(CellCharge);
                if (fresh || d.Write != null && !p.Unsaved && p.Broken == 0) Read(mods, d, p, s.Thing);
            }
        }

        private static void Read(ModBook mods, AllyItemDef d, AllyPack p, object thing)
        {
            if (d.Read == null) return;
            Row r = null;

            if (!Guard(d, "read", () => r = SiteFields.Copy(d.Read(new Row(1) { { "item", thing } })) as Row)) p.Broken |= 1;
            if (r == null) return;
            object v;
            if (r.TryGetValue("hp", out v) && ModRegistry.Whole(v) != null) p.Hp = Math.Max(0, ModRegistry.Whole(v).Value);
            if (r.TryGetValue("armor", out v) && v != null)
            {
                AllyDef a = mods.AllyOf(p.Kind);
                AllyPiece[] made = AllyFields.Pieces(v) as AllyPiece[];
                if (made != null && a != null)
                {
                    ArmorPiece[] was = p.Worn, now = Array.ConvertAll(made, x => x.Make(a.Id, _cfg ?? (_cfg = new RulesConfig())));

                    if (p.ApRound > 0 && was != null && was.Length == now.Length) for (int i = 0; i < now.Length; i++) { now[i].Temp = was[i].Temp; now[i].MidTemp = was[i].MidTemp; }
                    p.Worn = now;
                }
                else if (made == null) Bad(d, "read 的 armor");
            }
            if (r.TryGetValue("states", out v) && v != null) Read(mods, d, p.States, v, "read");
        }

        private static void Read(ModBook mods, AllyItemDef d, StateBag into, object v, string field)
        {
            var all = v as Row;
            if (all == null) { Bad(d, field + " 的 states"); return; }
            foreach (KeyValuePair<string, object> kv in all)
            {
                ModStateDef s = mods.StateOf(d.Source, kv.Key);
                if (s == null || s.On != StateOn.Unit) Bad(d, field + " 的 states 里 " + kv.Key);
                else if (kv.Value == null) into.Drop(s.Id);
                else ModState.Write(into, s, ModRegistry.Table(kv.Value));
            }
        }
        private static RulesConfig _cfg;


        public static void WriteBack(ModBook mods, AllyPack p, object thing)
        {
            if (!p.Unsaved || p.At == PackAt.Field) return;
            p.Unsaved = false;
            AllyItemDef d = DefOf(mods, p);
            if (d == null || d.Write == null || (p.Broken & 2) != 0) return;
            int[] dur = p.Worn == null ? new int[0] : Array.ConvertAll(p.Worn, x => x.Dur);
            if (!Guard(d, "write", () => d.Write(new Row(4) { { "item", thing }, { "hp", p.Hp }, { "states", ModFacts.States(mods, d.Source, p.States) }, { "armor_dur", dur } }))) p.Broken |= 2;
        }


        private static bool Guard(AllyItemDef d, string field, Action go)
        {
            AuthorCalls.Enter();
            try { go(); return true; }
            catch (Exception e) { ModRegistry.Say(d.What, field + " 出错，这一趟这一件不再叫它：" + e.GetType().Name + " " + e.Message); return false; }
            finally { AuthorCalls.Leave(); }
        }

        private static void Bad(AllyItemDef d, string what) { if (ModRegistry.First(d.What + what)) ModRegistry.Say(d.What, what + " 读不懂，不看它"); }




        internal static List<AllyPack> Held(Battle b, ICollection<string> ids)
        {
            var l = new List<AllyPack>();
            foreach (AllyPack p in AllyPacksState.In(b.Hero.States)) if (p.Item != null && ids.Contains(p.Item) && (p.Handy || p.Away) && DefOf(b.Guns.Mods, p) != null) l.Add(p);
            return l;
        }


        public static string Why(Battle b, AllyPack p, out AllyText says)
        {
            says = null;
            AllyItemDef d = DefOf(b.Guns.Mods, p);
            if (d == null || p.At != PackAt.Slot || !p.Handy) return "allyout";
            if (b.ClearedSaid) return "allyclear";
            if (b.Guns.Mods.AllyOf(p.Kind) == null)
            {
                if (ModRegistry.First(d.What + p.Kind)) ModRegistry.Say(d.What, "没登记过 " + p.Kind + " 这种友方，放不出去");
                return ActRules.Refused;
            }
            string down = p.Hp == 0 ? "allydown" : null, hid = p.Hid ? "allyhid" : null;
            if (d.Ready == null) return down ?? hid;
            object got;
            if (!Ask(b, d, d.Ready, Facts(b, d.Source, p), out got)) return ActRules.Refused;
            says = got as AllyText;
            return says != null ? ActRules.Refused : down ?? (got is bool && !(bool)got ? ActRules.Refused : hid);
        }


        private static bool Ask(Battle b, AllyItemDef d, AllyValue v, Row facts, out object got)
        {
            got = null;
            if (!v.Asks) { got = v.Fixed; return true; }
            if (b.Guns.IsOff(v)) return false;
            string what = d.What + "（" + v.Field + "）";
            object raw;
            facts["hero"] = ModFacts.Hero(d.Source, b);
            facts["round"] = b.Round;
            facts["room"] = ModFacts.States(b.Guns.Mods, d.Source, b.States);
            AuthorCalls.Enter();
            try { raw = v.Ask(facts); }
            catch (Exception e) { b.Guns.Failed(v, what, e); return false; }
            finally { AuthorCalls.Leave(); }
            if (raw == null) return true;
            got = v.Read(raw);
            if (got == null) Bad(d, v.Field);
            return got != null;
        }


        private static Row Facts(Battle b, string source, AllyPack p) { return new Row(8) { { "item", Item(b, source, p) } }; }

        internal static Row Item(Battle b, string source, AllyPack p)
        {
            Unit u = UnitOf(b, p);
            int hp = u != null ? Math.Max(0, u.Hp) : p.Hp;
            var r = new Row(8) { { "no", p.No }, { "id", p.Item }, { "states", ModFacts.States(b.Guns.Mods, source, u != null ? u.States : p.States) }, { "energy", p.Cell.Energy }, { "energy_max", p.Cell.MaxEnergy }, { "spare_cells", ModFacts.Spare(b) } };
            if (hp >= 0) r["hp"] = hp;
            return r;
        }


        public static AllyText Small(Battle b, AllyPack p) { Unit u = Shown(b, p); return u != null ? AllyRules.Head(b, u) : null; }


        public static Unit Shown(Battle b, AllyPack p)
        {
            AllyDef d = b.Guns.Mods.AllyOf(p.Kind);
            if (d == null) return null;
            Unit u = Unit.Friend(0, d.Id, b.Hero.Pos, 1);
            u.Id = AllyRules.FirstId - 1;
            u.States = p.States.Copy();
            u.MaxHp = AllyRules.FullHp(b, d, u);
            u.Hp = p.Hp < 0 ? u.MaxHp : p.Hp;
            return u;
        }




        internal static Unit Place(Battle b, long no, Pos at, out string why)
        {
            AllyPack p = AllyPacksState.Of(b.Hero.States, no);
            AllyText says;
            string bar = p == null ? "allyout" : Why(b, p, out says);
            why = bar == null ? null : bar == "allyout" ? "item" : bar == "allyclear" ? "cleared" : "ready";
            if (why != null) return null;
            AllyDef d = b.Guns.Mods.AllyOf(p.Kind);
            why = d == null ? "kind" : !AllyRules.CanPlace(b, at) ? "cell" : null;
            return why != null ? null : Out(b, d, p, at, p.ApRound == b.Round ? p.Ap : -1, p.ApRound > 0);
        }


        internal static void Hide(Battle b, Unit u)
        {
            AllyPack p = PackOf(b, u);
            if (p != null) p.Hid = true;
        }


        private static Unit Out(Battle b, AllyDef d, AllyPack p, Pos at, int ap, bool again)
        {
            Unit u = AllyRules.Put(b, d, new AllyStart { Kind = d.Id, Pos = at, Hp = p.Hp, Ap = ap, Worn = AllyPack.CopyWorn(p.Worn), States = p.States, Again = again });
            if (u.FeelsPain) u.Pain = p.Pain;
            u.StunTurns = p.Stun;
            if (p.Item != null) u.States.Put(new AllyItemState(p.No));
            p.At = PackAt.Field;
            return u;
        }


        private static void Store(Battle b, Unit u, AllyPack p)
        {
            p.Unsaved = true;
            p.Hp = Math.Max(0, u.Hp);
            p.Pain = u.Pain;
            p.Stun = u.StunTurns;
            p.Worn = u.Kit != null ? u.Kit.CopyPieces() : null;
            p.Ap = u.AP;
            p.ApRound = b.Round;
            p.States = new StateBag();
            for (int i = 0; i < u.States.Count; i++)
            {
                BattleState s = u.States[i];
                if (!StateDefs.OldKeys(s) && (s.Ends == Ends.Trip || s.Ends == Ends.Room) && !(s is AllyItemState || s is AllyPlacedState || s is AllyStaysState)) p.States.Put(s.Copy());
            }
        }


        internal static void Back(Battle b, Unit u)
        {
            AllyPack p = Off(b, u);
            if (p != null) Refund(b, p);
        }




        internal static bool Splits(Battle b, Unit u)
        {
            AllyPack p = u != null && Battle.InPlay(u) ? PackOf(b, u) : null;
            AllyItemDef d = p != null ? DefOf(b.Guns.Mods, p) : null;
            return d != null && d.Merge != null;
        }


        internal static void Split(Battle b, Unit whole, Unit part, Row rest)
        {
            AllyPack p = PackOf(b, whole);
            part.States.Put(new AllyItemState(p.No, true));
            if (rest != null) Give(b, DefOf(b.Guns.Mods, p), whole, rest, "rest");
        }


        private static void Gather(Battle b, AllyPack p)
        {
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (u.Escaped || PackOf(b, u) != p || !IsPart(u)) continue;
                if (b.IsOver) Join(b, p, u); else AllyRules.GoHome(b, u);
            }
        }


        private static void Join(Battle b, AllyPack p, Unit part)
        {
            Unit main = UnitOf(b, p);
            AllyItemDef d = DefOf(b.Guns.Mods, p);
            var facts = new Row(2) { { "main", ModFacts.Leaving(b.Guns.Mods, d.Source, main) }, { "part", ModFacts.Leaving(b.Guns.Mods, d.Source, part) } };
            part.Escaped = true;
            Row r = null;
            if (Guard(d, "merge", () => r = SiteFields.Copy(d.Merge(facts)) as Row) && r != null) Give(b, d, main, r, "merge");
        }


        private static void Give(Battle b, AllyItemDef d, Unit u, Row r, string field)
        {
            object v;
            if (r.TryGetValue("states", out v) && v != null) Read(b.Guns.Mods, d, u.States, v, field);
            u.MaxHp = AllyRules.FullHp(b, AllyRules.Of(b, u), u);
            int hp = (r.TryGetValue("hp", out v) ? ModRegistry.Whole(v) : null) ?? u.Hp;
            u.Hp = Math.Max(u.Down || u.Hp <= 0 ? 0 : 1, Math.Min(u.MaxHp, hp));
        }


        internal static List<GrenadeHit> BlastOrder(List<GrenadeHit> hits)
        {
            List<GrenadeHit> parts = hits.FindAll(h => IsPart(h.U));
            if (parts.Count == 0) return hits;
            parts.AddRange(hits.FindAll(h => !IsPart(h.U)));
            return parts;
        }


        private static AllyPack Off(Battle b, Unit u)
        {
            AllyPack p = PackOf(b, u);
            if (p == null || p.At != PackAt.Field) return null;
            if (IsPart(u)) { Join(b, p, u); return null; }
            Gather(b, p);
            Store(b, u, p);
            p.At = PackAt.Slot;
            return p;
        }


        private static void Refund(Battle b, AllyPack p)
        {
            AllyItemDef d = DefOf(b.Guns.Mods, p);
            if (d == null || d.Refund == null || p.Ap <= 0 || !p.HasCell) return;
            Row facts = Facts(b, d.Source, p);
            ((Row)facts["item"])["ap"] = p.Ap;
            p.Ap = 0;
            object got, v;
            if (!Ask(b, d, d.Refund, facts, out got) || got == null) return;
            var r = (Row)got;
            if (r.TryGetValue("energy", out v) && ModRegistry.Whole(v) != null)
            {
                CellCharge c = p.Cell;
                c.Energy += Math.Max(0, Math.Min(ModRegistry.Whole(v).Value, c.MaxEnergy - c.Energy));
                c.Shots = EnergyCells.Shots(c.Energy, c.PerShot);
                p.Cell = c;
            }
            if (r.TryGetValue("states", out v) && v != null) Read(b.Guns.Mods, d, p.States, v, "refund");
        }




        internal static void AfterAct(Battle b)
        {
            bool any = false;
            foreach (Unit u in b.Units) if (AllyRules.IsFriend(u) && !u.Escaped) { any = true; break; }
            if (b.Outcome == Outcome.Left) { if (any) Leaving(b); Settle(b); return; }
            if (!any) return;
            if (b.IsOver) { foreach (Unit u in b.Units) if (!u.Escaped) Off(b, u); return; }
            if (!b.ClearedSaid) return;
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (u.Escaped || PackOf(b, u) == null) continue;
                AllyRules.GoHome(b, u);
                b.NoUndo();
            }
        }


        private static void Leaving(Battle b)
        {
            bool back = b.Corridor || b.ShedBag || b.Cleared;
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (!AllyRules.IsFriend(u) || u.Escaped || u.States.Get<AllyStaysState>() != null) continue;
                if (u.States.Get<AllyItemState>() != null)
                {
                    AllyPack p = PackOf(b, u);
                    if (p == null) continue;
                    Gather(b, p);
                    AllyLeave go = back ? AllyLeave.Gone : ItemLeave(b, u, p);
                    Off(b, u);
                    if (go == AllyLeave.Stay || go == AllyLeave.Follow && p.Hp == 0) { p.At = PackAt.Room; Stay(u); }
                    else if (go == AllyLeave.Follow) p.At = PackAt.Next;
                    else Refund(b, p);
                    continue;
                }
                AllyDef d = AllyRules.Of(b, u);
                if (d == null || b.ShedBag || d.Leave == AllyLeave.Gone) continue;
                if (d.Leave == AllyLeave.Follow || b.Corridor)
                {
                    if (!u.Down) Follow(b, u);
                    else if (!b.Corridor) Stay(u);
                }
                else Stay(u);
            }
        }

        private static void Stay(Unit u) { u.States.Put(new AllyStaysState()); }

        private static AllyLeave ItemLeave(Battle b, Unit u, AllyPack p)
        {
            AllyItemDef d = DefOf(b.Guns.Mods, p);
            if (d == null) return AllyLeave.Gone;
            if (d.Leave == null) return AllyLeave.Stay;
            if (!d.Leave.Asks) return u.Down ? AllyLeave.Stay : (AllyLeave)d.Leave.Fixed;
            Row f = Facts(b, d.Source, p);
            f["who"] = ModFacts.Person(b.Guns.Mods, d.Source, u);
            f["distance"] = b.Grid.RangeCells(b.Hero.Pos, u.Pos);
            f["down"] = u.Down;
            f["holding"] = PinRules.Holds(b, u.Id);
            object got;
            return Ask(b, d, d.Leave, f, out got) && got != null ? (AllyLeave)got : AllyLeave.Stay;
        }


        private static void Follow(Battle b, Unit u)
        {
            long no = -1;
            foreach (AllyPack x in AllyPacksState.In(b.Hero.States)) if (x.No <= no) no = x.No - 1;
            var p = new AllyPack { No = no, Kind = u.Kind };
            Store(b, u, p);
            p.At = PackAt.Next;
            AllyPacksState.Add(b.Hero.States, p);
        }


        private static void Settle(Battle b)
        {
            foreach (AllyPack p in AllyPacksState.In(b.Hero.States))
            {
                p.ApRound = 0;
                p.Stun = 0;
                if (p.At == PackAt.Slot) p.Ap = -1;
                p.States = p.States.Carry();
            }
        }


        internal static void Remember(Battle b, RoomMemory m)
        {
            var l = new List<AllyStart>();
            foreach (Unit u in b.Units)
            {
                if (u.States.Get<AllyStaysState>() == null) continue;
                AllyPack p = PackOf(b, u);
                if (p != null) { l.Add(new AllyStart { Kind = u.Kind, Pos = u.Pos, Pack = p.No }); continue; }
                var q = new AllyPack();
                Store(b, u, q);
                l.Add(new AllyStart { Kind = u.Kind, Pos = u.Pos, Hp = q.Hp, Ap = q.Ap, Pain = q.Pain, Worn = q.Worn, States = AllyRules.Recorded(u.States.Carry()) });
            }
            foreach (AllyPack p in AllyPacksState.In(b.Hero.States)) if (p.Hid) l.Add(new AllyStart { Kind = p.Kind, Pack = p.No, Hid = true });
            m.Allies = l.Count > 0 ? l.ToArray() : null;
        }




        internal static void Start(Battle b, RoomMemory mem)
        {
            StateBag bag = b.Hero.States;
            foreach (AllyPack p in AllyPacksState.In(bag)) p.Hid = false;
            if (mem != null && mem.Allies != null)
                foreach (AllyStart s in mem.Allies)
                {
                    AllyDef d = b.Guns.Mods.AllyOf(s.Kind);
                    if (s.Hid) { AllyPack h = AllyPacksState.Of(bag, s.Pack); if (h != null) h.Hid = true; continue; }
                    if (s.Pack == 0)
                    {
                        if (d != null) Stand(b, d, s.Hp == 0 ? s.Pos : AllyRules.Nearest(b, s.Pos), s.Hp == 0, at => Out(b, d, new AllyPack { Hp = s.Hp, Pain = s.Pain, Worn = s.Worn, States = s.States }, at, s.Ap, false));
                        continue;
                    }
                    AllyPack p = AllyPacksState.Of(bag, s.Pack);
                    if (p == null || p.At != PackAt.Room) continue;
                    p.At = PackAt.Slot;
                    if (d != null && p.Handy && b.AnyoneElse) Stand(b, d, p.Hp == 0 ? s.Pos : AllyRules.Nearest(b, s.Pos), p.Hp == 0, at => Out(b, d, p, at, p.Ap, false));
                    if (p.At == PackAt.Slot) Refund(b, p);
                }
            foreach (AllyPack p in new List<AllyPack>(AllyPacksState.In(bag)))
            {
                if (p.At != PackAt.Next) continue;
                AllyDef d = b.Guns.Mods.AllyOf(p.Kind);
                Pos? at = d != null ? AllyRules.Nearest(b, b.Hero.Pos) : null;
                if (p.Item == null)
                {
                    if (at == null) continue;
                    Out(b, d, p, at.Value, p.Ap, false);
                    AllyPacksState.Drop(bag, p);
                    continue;
                }
                p.At = PackAt.Slot;
                AllyText says;
                if (at != null && b.AnyoneElse && b.Grid.Adjacent(b.Hero.Pos, at.Value) && Why(b, p, out says) == null) Out(b, d, p, at.Value, p.Ap, false);
                if (p.At == PackAt.Slot) Refund(b, p);
            }
        }

        private static void Stand(Battle b, AllyDef d, Pos? at, bool down, Func<Pos, Unit> put)
        {
            if (at == null) { ModRegistry.Say(d.What, "房里没有放得下的格子，不摆"); return; }
            Unit u = put(at.Value);
            if (!down) return;
            u.Hp = 0;
            u.Down = true;
        }




        internal static int Drain(AllyPack p, int n)
        {
            n = Math.Max(0, Math.Min(n, p.Cell.Energy));
            CellCharge c = p.Cell;
            c.Energy -= n;
            c.Shots = EnergyCells.Shots(c.Energy, c.PerShot);
            p.Cell = c;
            return n;
        }





        public static int FullestCell(List<CellCharge> spare)
        {
            int best = -1;
            for (int i = 0; spare != null && i < spare.Count; i++) if (spare[i].Energy > (best < 0 ? 0 : spare[best].Energy)) best = i;
            return best;
        }


        public static int BestCell(List<CellCharge> spare, AllyPack p)
        {
            int best = FullestCell(spare);
            return best < 0 || spare[best].Energy <= p.Cell.Energy ? -1 : best;
        }


        internal static bool SwapCell(Battle b, Unit u, AllyPack p)
        {
            AllyItemDef d = DefOf(b.Guns.Mods, p);
            List<CellCharge> spare = b.Hero.Cells;
            if (d == null || !d.Cell || p.CellStuck != null) return false;
            int best = BestCell(spare, p);
            if (best < 0) return false;
            CellCharge old = p.Cell;
            p.Cell = spare[best];
            spare.RemoveAt(best);
            if (old.Shots > 0) spare.Add(old);
            b.Emit(EventType.AllyCell, u.Id, Battle.HeroId, best, new Pos(old.Energy, 0), u.Pos);
            return true;
        }
    }
}
