using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed class ModStep
    {
        internal const string RoundStart = "round_start", TurnStart = "turn_start", TurnEnd = "turn_end", Acting = "acting", Acted = "acted", RoundEnd = "round_end",
            UnitEnd = "unit_end", Stepped = "stepped", BeforeDown = "before_down", Downed = "downed", CardPlayed = "card_played",
            Fired = "fired", Reloaded = "reloaded", Hurt = "hurt", Cleared = "cleared", Dropped = "dropped", Struck = "struck", Dodged = "dodged";
        private static readonly string[] Names = { RoundStart, TurnStart, TurnEnd, Acting, Acted, RoundEnd, UnitEnd, Stepped, BeforeDown, Downed, CardPlayed, Fired, Reloaded, Hurt, Cleared, Dropped, Struck, Dodged };

        private static string[] NamesFor(string source) { return Array.FindAll(Names, x => Trials.Open(Trials.Moments, x, source)); }

        internal readonly string Source, Name, Moment;
        internal string Id { get { return Source + ":" + Name; } }
        internal string What { get { return Source + " 的 " + Name; } }
        internal readonly Action<Dictionary<string, object>> Act;
        private Func<Dictionary<string, object>, bool> _when;
        private ModStats.StateNeed _state;

        private int _walks;

        internal string Who { get; private set; }
        private static readonly string[] WhoMoments = { TurnStart, UnitEnd, Stepped, BeforeDown, Downed, Hurt, Struck };

        private static readonly string[] MidAttack = { Hurt, Struck };
        internal bool Mid { get { return Array.IndexOf(MidAttack, Moment) >= 0; } }
        private static readonly string[] GunMoments = { Downed, Fired, Reloaded, Hurt, Struck };

        private ModStep(string source, string name, string moment, Action<Dictionary<string, object>> act) { Source = source; Name = name; Moment = moment; Act = act; }

        internal static ModStep Make(string source, string name, string moment, Dictionary<string, object> options, Action<Dictionary<string, object>> act)
        {
            string what = source + " 的 " + name;
            string[] names = NamesFor(source);
            int at = Array.IndexOf(names, moment);
            if (at < 0 || act == null) { ModRegistry.Say(what, act == null ? "没给函数，不收" : "没有 " + (moment ?? "null") + " 这个时机，只有 " + string.Join("、", names) + "，不收"); return null; }
            var m = new ModStep(source, name, names[at], act);
            foreach (KeyValuePair<string, object> kv in options ?? new Dictionary<string, object>())
                switch (kv.Key)
                {
                    case "state":
                        if (!m._state.Read(kv.Value)) { ModRegistry.Say(what, "state 要状态名，或 [状态名, 变量, 等于几]，不收"); return null; }
                        break;
                    case "when":
                        m._when = kv.Value as Func<Dictionary<string, object>, bool>;
                        if (m._when == null) { ModRegistry.Say(what, "when 要 Func<Dictionary<string, object>, bool>，不收"); return null; }
                        break;
                    case "who":
                        var kind = kv.Value as string;
                        if (string.IsNullOrEmpty(kind)) { ModRegistry.Say(what, "who 要 " + AllyRules.Any + "，或一种友方的登记名，不收"); return null; }
                        if (Array.IndexOf(WhoMoments, moment) < 0) { ModRegistry.Say(what, moment + " 轮不到友方，who 只有 " + string.Join("、", WhoMoments) + " 收，不收"); return null; }
                        m.Who = kind == AllyRules.Any || kind.IndexOf(':') >= 0 ? kind : AllyDef.Key(source, kind);
                        break;
                    case "walks":
                        if (moment != Stepped) { ModRegistry.Say(what, "walks 只有 stepped 有，不看它"); break; }
                        foreach (string w in kv.Value as string[] ?? new string[0])
                        {
                            int bit = Array.FindIndex(WalkNames, x => x == w);
                            if (bit > 0) m._walks |= 1 << bit; else ModRegistry.Say(what, "没有 " + (w ?? "null") + " 这种走法，丢掉");
                        }
                        if (m._walks == 0) { ModRegistry.Say(what, "walks 一种都不剩，不收"); return null; }
                        break;
                    default: ModRegistry.Say(what, "没有 " + kv.Key + " 这一项，不看它"); break;
                }
            if (m._when == null && (moment == Stepped || moment == BeforeDown)) { ModRegistry.Say(what, moment + " 必填 when：先问清要不要动手才走得到函数，不收"); return null; }
            return m;
        }


        internal void CheckNobody(ModBook book)
        {
            if (_state.Name == null) return;
            ModStateDef d = book.StateOf(Source, _state.Name);
            if (d == null) return;
            if (d.On == StateOn.Gun && Array.IndexOf(GunMoments, Moment) < 0) ModRegistry.Say(What, Moment + " 没有枪，" + _state.Name + " 是挂在枪上的状态，这个条件永远不成立");
            if (d.On == StateOn.Unit && (Moment == RoundStart || Moment == TurnEnd || Moment == RoundEnd || Moment == Cleared)) ModRegistry.Say(What, Moment + " 没有人，" + _state.Name + " 是挂在人身上的状态，这个条件永远不成立");
        }

        private static readonly string[] WalkNames = Array.ConvertAll(Enum.GetNames(typeof(Walks)), ModStats.Snake);

        internal MomentStep<BattleCtx> ToStep() { return new MomentStep<BattleCtx>(Id, Run, Name, false, Look, null, Source); }



        private bool Live(BattleCtx c)
        {
            Battle b = c.B;
            if (b.IsOver || ReferenceEquals(c.ModStop, Moment) || b.Guns.IsOff(this)) return false;
            if (c.U != null && c.U.Down && Moment != Downed && Moment != Dropped && !Mid) return false;
            if (Who != null ? !AllyRules.Fits(Who, c.U) : AllyRules.IsFriend(c.U)) return false;
            if (_state.Name == null) return true;
            ModStateDef d = b.Guns.Mods.StateOf(Source, _state.Name);
            return d != null && _state.Met(b.Guns.Mods, Source, d.BagIn(b, c.U != null ? c.U.States : null, b.Hero.States, GunIn(c).No));
        }


        internal GunRef GunIn(BattleCtx c)
        {
            if (c.News != null) return c.News.Gun;
            StruckState s = Moment == Downed && c.U.LastHitByPlayer ? c.U.State<StruckState>() : null;
            return s != null ? s.Gun : default(GunRef);
        }

        private bool When(BattleCtx c)
        {
            if (_when == null) return true;
            AuthorCalls.Enter();
            try { return _when(Facts(c)); }
            catch (Exception e) { c.B.Guns.Failed(this, What + "（when）", e); return false; }
            finally { AuthorCalls.Leave(); }
        }


        private object Look(BattleCtx c)
        {
            if (_walks != 0 && (_walks & 1 << (int)c.Walk) == 0) return null;
            return Live(c) && (c.Whole || When(c)) ? c : null;
        }


        internal Dictionary<string, object> Facts(BattleCtx c)
        {
            ModBook book = c.B.Guns.Mods;
            Dictionary<string, object> d = ModFacts.Room(new Dictionary<string, object>(24) { { "moment", Moment } }, c.B, Source);
            if (c.U != null) d["who"] = ModFacts.Person(book, Source, c.U, Moment != BeforeDown);
            GunRef gun = GunIn(c);
            if (gun.No != 0) d["gun"] = ModFacts.Gun(book, Source, c.B.Hero.States, gun);
            if (c.News != null) c.News.Write(d, book, Source);
            if (Moment == CardPlayed)
            {
                ModCard card = ModCards.Of(c.U.Intent.Card);
                d["card"] = card != null ? card.Id : "";
                d["hit"] = ((List<int>)c.Found).ToArray();
            }
            if (Moment == Dropped) d["carries"] = (object)c.U.Def.Theirs.CarriesItem ?? c.U.Def.Theirs.CarriesMoney;
            if (Moment == Downed && !c.U.IsAlly)
            {
                Unit by = StruckState.Of(c.B, c.U);
                if (by != null) d["by"] = ModFacts.Person(book, Source, by);
            }
            if (Moment == TurnStart && Who != null)
            {
                if (Trials.Open(Trials.Keys, "turn_start 的 ap", Source)) d["ap"] = c.U.AP;
                if (Trials.Open(Trials.Keys, "turn_start 的 stunned", Source)) d["stunned"] = c.U.StunnedRound == c.B.Round;
            }
            if (Moment != Stepped) return d;
            d["from"] = AuthorCalls.Cell(c.From);
            d["to"] = AuthorCalls.Cell(c.To);
            d["cell"] = c.Cell;
            d["walk"] = WalkNames[(int)c.Walk];
            return d;
        }



        private void Run(BattleCtx c)
        {
            bool asked = Moment == Stepped || Moment == BeforeDown;
            if (!Live(c) || (!asked && !When(c))) return;
            var calls = new ModCalls(this, c);
            calls.Run();
            Battle b = c.B;
            Unit u = c.U;
            if (Moment == BeforeDown && u.Hp > 0) c.Stop = true;
            if (Moment == Stepped && !u.IsAlly && !c.Cut)
            {

                c.Cut = calls.Halted || b.IsOver || b.Halts(u);
                if (c.Cut && !u.Down) u.WaylayCut = b.Round;
            }
        }
    }


    internal sealed class ModCalls : UnitCalls
    {
        private readonly ModStep _s;
        private readonly BattleCtx _c;


        internal bool Halted { get; private set; }

        internal ModCalls(ModStep s, BattleCtx c) : base(c.B) { _s = s; _c = c; }

        protected override string Source { get { return _s.Source; } }
        protected override string Whose { get { return _s.What; } }
        protected override bool Live { get { return _s.Moment != ModStep.BeforeDown; } }
        protected override Unit Doer { get { return _c.U; } }
        protected override GunRef GunNow { get { return _s.GunIn(_c); } }
        protected override int TellNo { get { return B.Guns.Mods.NoOf(_s); } }

        protected override Unit Dying { get { return _s.Moment == ModStep.Downed ? _c.U : null; } }

        protected override void Acting() { _c.Acted = true; }

        internal void Run()
        {
            Dictionary<string, object> ctx = _s.Facts(_c);
            if (_s.Mid) FillLooks(ctx); else Fill(ctx);
            if (_s.Moment == ModStep.Struck) ctx["add_stamina"] = Does(AddStamina);
            ctx["stop"] = Does(Stop);
            if (_s.Moment == ModStep.BeforeDown) ctx["revive"] = Does(Revive);
            Exception thrown = Guard(() => _s.Act(ctx));
            if (Stopped) Say("动作调得太多，停在这里");
            else if (thrown != null) B.Guns.Failed(_s, _s.What, thrown);
        }


        private Dictionary<string, object> Revive(Dictionary<string, object> a)
        {
            Unit u = _c.U;
            u.Hp = Clamp(Num(a, "hp", 1), 1, Math.Max(1, u.MaxHp));
            return Ok(true);
        }


        private Dictionary<string, object> Stop(Dictionary<string, object> a)
        {
            Halted = true;
            _c.ModStop = _s.Moment;
            if (_s.Moment == ModStep.Acting) _c.Idle = true;
            return Ok(true);
        }
    }




    internal abstract partial class UnitCalls : TripCalls
    {

        private const int MostActs = 100;

        protected UnitCalls(Battle b) : base(b, MostActs) { }


        protected abstract string Source { get; }
        protected abstract string Whose { get; }

        protected virtual bool Live { get { return true; } }
        protected abstract Unit Doer { get; }

        protected virtual GunRef GunNow { get { return default(GunRef); } }
        protected abstract int TellNo { get; }

        protected virtual void Acting() { }


        protected bool Did { get; set; }


        protected AllyText Blocked { get; set; }

        protected override void Say(string why) { ModRegistry.Say(Whose, why); }
        protected override string What { get { return "跑 " + Whose + " "; } }


        protected void FillLooks(Dictionary<string, object> ctx)
        {
            ctx["preview"] = B.IsCopy;
            ctx["hero"] = ModFacts.Hero(Source, B, Live);
            ctx["controlled"] = ModFacts.Person(B.Guns.Mods, Source, B.Player, Live);
            ctx["look"] = Act(LookAct);
            ctx["get_state"] = Act(GetState);
            ctx["set_state"] = Does(SetState);
            ctx["drop_state"] = Does(DropState);
            ctx["tell"] = Does(Tell);
        }

        protected void Fill(Dictionary<string, object> ctx)
        {
            FillLooks(ctx);
            ctx["roll"] = Does(Roll);
            ctx["sound"] = Does(SoundAct);
            ctx["heal"] = Does(Heal);
            ctx["lose_hp"] = Does(LoseHp);
            ctx["add_pain"] = Does(AddPain);
            ctx["add_ap"] = Does(AddAp);
            ctx["add_stamina"] = Does(AddStamina);
            ctx["break_attack"] = Does(BreakAttack);
            ctx["turn_hostile"] = Does(TurnHostile);
            FillTrip(ctx, true);

            ctx["place"] = Does(Place);
            ctx["take_back"] = Does(TakeBack);
            Fill(ctx, "mark", LeaveMark);
            Fill(ctx, "alert", AlertAct);
            Fill(ctx, "lure", LureAct);
            Fill(ctx, "drain", Drain);
            Fill(ctx, "swap_cell", SwapCell);
            Fill(ctx, "mend_armor", MendArmor);
            FillStrikes(ctx);
            FillHolds(ctx);
            FillGround(ctx);
        }


        protected override Dictionary<string, object> LookAct(Dictionary<string, object> a)
        {
            Dictionary<string, object> r = base.LookAct(a);
            if (!Trials.Open(Trials.Options, "look 的 armor_dur", Source)) return r;
            var units = (Dictionary<string, object>[])r["units"];
            for (int i = 0; i < units.Length; i++)
            {
                Unit u = B.Units[i];
                if (!u.IsAlly) continue;
                units[i]["ap"] = u.AP;
                units[i]["stunned"] = u.StunTurns > 0 || u.StunnedRound == B.Round;
                if (u.Kit != null) units[i]["armor_dur"] = Array.ConvertAll(u.Kit.Pieces, p => p.Dur);
            }
            return r;
        }


        private void Fill(Dictionary<string, object> ctx, string name, Func<Dictionary<string, object>, Dictionary<string, object>> f)
        {
            ctx[name] = Trials.Open(Trials.Acts, name, Source) ? Does(f)
                : Act(a => { if (ModRegistry.First(What + name + "没开放")) Say(Trials.Why(name) + "，不做"); return Deals.No("closed"); });
        }


        private bool Shut(string option)
        {
            if (Trials.Open(Trials.Options, option, Source)) return false;
            Say(Trials.Why(option) + "，不做");
            return true;
        }


        protected Func<Dictionary<string, object>, Dictionary<string, object>> Does(Func<Dictionary<string, object>, Dictionary<string, object>> f)
        {
            return Change(a => { Acting(); Dictionary<string, object> r = f(a); Did |= Changed(r); return r; });
        }


        private static bool Changed(Dictionary<string, object> r)
        {
            object v;
            return r.TryGetValue("ok", out v) ? (bool)v : r.TryGetValue("done", out v) ? (int)v != 0 : !r.ContainsKey("yes");
        }


        private Unit Target(Dictionary<string, object> a) { object v; return a.TryGetValue("target", out v) ? Person(v) : Doer; }

        protected static Dictionary<string, object> Ok(bool ok) { return One("ok", ok); }

        protected override bool Chance(int permille)
        {
            if (permille > 0 && permille < 1000) { Did = true; B.NoteChance(); }
            return B.ModRoll(permille);
        }
        protected override void Sound(Pos at, int noise)
        {
            if (noise > 0) B.Note(new ActEffect { What = "sound", UnitId = Doer != null ? Doer.Id : -1, Cell = at, Lo = noise, Hi = noise });
            B.MakeNoise(noise, at, NoiseKind.Thud, B.AnyoneCalmNear(at));
        }

        private void Note(string what, Unit on, int n = 0, string id = null)
        {
            if (B.Rehearsing) B.Note(new ActEffect { What = what, UnitId = on != null ? on.Id : -1, Cell = on != null ? on.Pos : default(Pos), Lo = n, Hi = n, Id = id });
        }


        private Dictionary<string, object> TurnHostile(Dictionary<string, object> a)
        {
            Unit one = Target(a);
            bool ok = false;
            foreach (Unit u in Yes(a, "all") ? B.Units.ToArray() : new[] { one })
            {
                if (u == null || u.IsAlly || u.Down || u.Mood == Mood.Hostile) continue;
                B.BecomeHostile(u);
                Note("turn_hostile", u);
                ok |= u.Mood == Mood.Hostile;
            }
            return ok ? Ok(true) : new Dictionary<string, object>(2) { { "ok", false }, { "why", "target" } };
        }




        private bool At(Dictionary<string, object> a, out Pos c) { object v; return Spot(a.TryGetValue("cell", out v) ? v : a, out c); }







        private Dictionary<string, object> Place(Dictionary<string, object> a)
        {
            object v;
            Pos c;
            string kind = a.TryGetValue("kind", out v) ? v as string : null, why = null;
            Unit u = null;
            var bag = new StateBag();
            long no;
            if (a.TryGetValue("item", out v) && v != null)
            {
                if (Shut("place 的 item")) why = "closed";
                else if (!PackNo(v, out no)) why = "item";
                else if (B.IsOver || !At(a, out c)) why = "cell";
                else u = AllyItems.Place(B, no, c, out why);
            }
            else if (string.IsNullOrEmpty(kind)) why = "kind";
            else if (B.IsOver || !At(a, out c)) why = "cell";
            else if (a.TryGetValue("states", out v) && v != null && !Bag(v, bag)) why = "state";
            else
            {
                Unit whole = null;
                if (a.TryGetValue("part_of", out v) && v != null)
                {
                    if (Shut("place 的 part_of")) why = "closed";
                    else if (!AllyItems.Splits(B, whole = Person(v))) why = "part";
                }
                if (why == null) u = AllyRules.Place(B, AllyDef.Full(Source, kind), c, out why, bag, Clamp(Num(a, "hp", -1), -1, int.MaxValue), Clamp(Num(a, "ap", -1), -1, int.MaxValue));
                if (u != null && whole != null) AllyItems.Split(B, whole, u, a.TryGetValue("rest", out v) ? ModRegistry.Table(v) : null);
            }
            if (u == null) return new Dictionary<string, object>(2) { { "ok", false }, { "why", why } };
            Note("place", u, 0, u.Kind);
            B.Emit(EventType.AllyPlaced, u.Id, Doer != null ? Doer.Id : Battle.RoomUnit, 0, Doer != null ? Doer.Pos : u.Pos, u.Pos);
            return new Dictionary<string, object>(2) { { "ok", true }, { "id", u.Id } };
        }


        internal static bool PackNo(object v, out long no)
        {
            var d = v as Dictionary<string, object>;
            if (d != null) d.TryGetValue("no", out v);
            no = v is long ? (long)v : v is int ? (int)v : 0;
            return no != 0;
        }


        private AllyPack PackFor(Dictionary<string, object> a, out Unit u)
        {
            object v;
            long no;
            u = Target(a);
            if (a.TryGetValue("item", out v) && v != null) return PackNo(v, out no) ? AllyPacksState.Of(B.Hero.States, no) : null;
            return u != null ? AllyItems.PackOf(B, u) : null;
        }


        private Dictionary<string, object> Drain(Dictionary<string, object> a)
        {
            Unit u;
            AllyPack p = B.IsOver ? null : PackFor(a, out u);
            return Left(One("done", p == null || p.At == PackAt.Room ? 0 : AllyItems.Drain(p, Num(a, "amount", 0))), p);
        }


        private Dictionary<string, object> SwapCell(Dictionary<string, object> a)
        {
            Unit u = Target(a);
            AllyPack p = B.IsOver || u == null || u.Escaped ? null : AllyItems.PackOf(B, u);
            bool ok = p != null && AllyItems.SwapCell(B, u, p);
            if (ok) Note("swap_cell", u, 0, u.Kind);
            else if (p != null && p.CellStuck != null && AllyItems.BestCell(B.Hero.Cells, p) >= 0) Blocked =new AllyText("nightrun.battle.cell_no_room", new object[] { p.CellStuck });
            return Left(Ok(ok), p);
        }

        private static Dictionary<string, object> Left(Dictionary<string, object> r, AllyPack p)
        {
            r["left"] = p != null ? p.Cell.Energy : 0;
            r["max"] = p != null ? p.Cell.MaxEnergy : 0;
            return r;
        }

        private bool Bag(object v, StateBag into)
        {
            var all = v as Dictionary<string, object>;
            if (all == null) { Say("place 的 states 要一张“状态名 → 变量表”，没放"); return false; }
            foreach (KeyValuePair<string, object> kv in all)
            {
                ModStateDef d = B.Guns.Mods.StateOf(Source, kv.Key);
                if (d == null || d.On != StateOn.Unit) { Say("place 的 states 里 " + kv.Key + " 不是你登记过的、挂在人身上的状态，没放"); return false; }
                ModState.Write(into, d, ModRegistry.Table(kv.Value));
            }
            return true;
        }


        private Dictionary<string, object> TakeBack(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            if (B.IsOver || !AllyRules.IsFriend(t) || t.Escaped) return Ok(false);
            var r = new Dictionary<string, object>(3) { { "ok", true }, { "who", ModFacts.Leaving(B.Guns.Mods, Source, t) }, { "ap", t.AP } };
            AllyRules.TakeBack(B, t);
            Note("take_back", t, 0, t.Kind);
            B.Emit(EventType.AllyTaken, t.Id, Doer != null ? Doer.Id : Battle.RoomUnit, 0, t.Pos, Doer != null ? Doer.Pos : t.Pos);
            return r;
        }


        private Dictionary<string, object> AlertAct(Dictionary<string, object> a)
        {
            object v;
            int lo = Clamp(Num(a, "lo", 0), 0, B.Cfg.AlertBarMax), hi = Clamp(Num(a, "hi", lo), lo, B.Cfg.AlertBarMax);
            bool soft = !a.TryGetValue("soft", out v) || !(v is bool) || (bool)v;
            if (B.IsOver || hi == 0 || !B.AlertShown) return Ok(false);
            if (B.Rehearsing) B.Note(new ActEffect { What = "alert", Lo = lo, Hi = hi, Soft = soft });
            B.AuthorAlert(lo, hi, soft);
            return Ok(true);
        }






        private Dictionary<string, object> LureAct(Dictionary<string, object> a)
        {
            object v;
            Pos c;
            Unit t = null, about = null;
            if (a.TryGetValue("about", out v) && ((about = Person(v)) == null || !about.IsAlly || B.IsYou(about) || !Battle.InPlay(about))) return Ok(false);
            if (about != null) c = about.Pos;
            else if (!At(a, out c)) return Ok(false);
            if (B.IsOver || a.TryGetValue("target", out v) && (t = Person(v)) == null) return Ok(false);
            LookWalk w = B.AuthorLure(c, t, Clamp(Num(a, "range", 0), 0, MostPoints), about);
            if (w == null) return Ok(false);
            if (B.Rehearsing) B.Note(new ActEffect { What = "lure", UnitId = w.UnitId, Cell = c, Path = w.Path });
            return new Dictionary<string, object>(2) { { "ok", true }, { "id", w.UnitId } };
        }







        private ModStateDef State(Dictionary<string, object> a, out StateBag bag, bool make = false)
        {
            object v;
            string name = a.TryGetValue("name", out v) ? v as string : null;
            ModStateDef d = B.Guns.Mods.StateOf(Source, name);
            bag = null;
            if (d == null) { Say("没登记过状态 " + (name ?? "null") + "，不做"); return null; }
            Unit t = d.On == StateOn.Unit ? Target(a) : null;
            long gun = GunNow.No;
            if (d.On == StateOn.Gun && (a.TryGetValue("gun", out v) ? !PackNo(v, out gun) || gun != (int)gun : gun == 0)) { Say("状态 " + name + " 挂在枪上，要写 gun：枪的编号，不做"); return null; }
            bag = d.On == StateOn.Gun && make ? GunStatesState.Open(B.Hero.States, (int)gun) : d.BagIn(B, t != null ? t.States : null, B.Hero.States, (int)gun);
            return bag != null ? d : null;
        }

        private Dictionary<string, object> GetState(Dictionary<string, object> a)
        {
            StateBag bag;
            ModStateDef d = State(a, out bag);
            Dictionary<string, object> vars = d != null ? ModState.Read(bag, d) : null;
            return new Dictionary<string, object>(2) { { "has", vars != null }, { "vars", vars ?? new Dictionary<string, object>() } };
        }

        private Dictionary<string, object> SetState(Dictionary<string, object> a)
        {
            StateBag bag;
            object v;
            ModStateDef d = State(a, out bag, true);
            if (d == null) return Ok(false);
            Dictionary<string, object> vars = a.TryGetValue("vars", out v) ? ModRegistry.Table(v) : null;
            if (v != null && vars == null) Say("set_state 的 vars 要一张“名字 → 整数”的表，变量没写");
            if (d.On != StateOn.Unit) ModState.Write(bag, d, vars);
            else if (!ModState.Hang(B, Target(a), d, vars)) return Ok(false);
            Note("set_state", d.On != StateOn.Unit ? null : Target(a), 0, d.Id);
            return Ok(true);
        }

        private Dictionary<string, object> DropState(Dictionary<string, object> a)
        {
            StateBag bag;
            ModStateDef d = State(a, out bag);
            bool ok = d != null && bag.Drop(d.Id);
            if (ok && d.On == StateOn.Gun) GunStatesState.Tidy(B.Hero.States);
            if (ok) Note("drop_state", d.On != StateOn.Unit ? null : Target(a), 0, d.Id);
            return Ok(ok);
        }



        private const int MostPoints = 9999;


        private Dictionary<string, object> Heal(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            bool up = t != null && t.Down && Yes(a, "fallen") && t.IsAlly && !B.IsYou(t) && !t.Escaped && !B.IsOver && !Shut("heal 的 fallen");
            if (t == null || t.Down && !up) return One("done", 0);
            if (up && B.IsOccupied(t.Pos)) { Dictionary<string, object> no = No("cell"); no["done"] = 0; return no; }
            int n = Math.Min(Clamp(Num(a, "amount", 0), 0, MostPoints), t.MaxHp - t.Hp);
            if (n <= 0) return One("done", 0);
            HurtTold told = OwnHurt.Ask(B, t, n, new HitSource(Doer, HitFrom.Mod, false, 0), true, !B.IsCopy);
            if (told != null) n = Math.Min(told.Points, t.MaxHp - t.Hp);
            t.Hp += n;
            if (up && n > 0) { t.Down = false; ApLedger.Adjust(B, t, -t.AP, 0, 0, ApWhy.Mod); }
            OwnHurt.Settle(B, t, told);
            Note("heal", t, n);
            if (t.IsAlly) B.Emit(EventType.Healed, t.Id, 0, n, t.Pos, t.Pos);
            return One("done", n);
        }


        private Dictionary<string, object> MendArmor(Dictionary<string, object> a)
        {
            object v;
            Unit t = Target(a);
            ArmorPiece[] on = t == null || !t.IsAlly || t.Id == Battle.HeroId || t.Escaped || t.Kit == null ? new ArmorPiece[0] : t.Kit.Pieces;
            var caps = a.TryGetValue("cap", out v) ? v as int[] : null;
            if (v != null && caps == null && ModRegistry.Whole(v) == null) { Say("mend_armor 的 cap 要一个整数，或一串整数（int[]），没补"); on = new ArmorPiece[0]; }
            Func<int, int> room = i => Math.Min(on[i].Max, caps != null ? i < caps.Length ? caps[i] : 0 : Num(a, "cap", on[i].Max)) - on[i].Dur;
            int at = Num(a, "piece", -1);
            if (!a.ContainsKey("piece"))
                for (int i = 0; i < on.Length; i++) if (room(i) > 0 && (at < 0 || on[i].Dur * on[at].Max < on[at].Dur * on[i].Max)) at = i;
            int n = at < 0 || at >= on.Length ? 0 : Math.Max(0, Math.Min(Clamp(Num(a, "amount", 0), 0, MostPoints), room(at)));
            if (n > 0) { ArmorKit k = t.Kit.Clone(); k.Pieces[at].Dur += n; t.Kit = k; Note("mend_armor", t, n); B.Emit(EventType.ArmorMended, t.Id, 0, n, t.Pos, t.Pos); }
            Dictionary<string, object> r = One("done", n);
            r["piece"] = n > 0 ? at : -1;
            return r;
        }

        private Dictionary<string, object> LoseHp(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            int n = Clamp(Num(a, "amount", 0), 0, MostPoints);
            if (t == null || t.Down || B.IsOver || n == 0) return Ok(false);
            if (B.Rehearsing) Note("lose_hp", t, OwnHurt.Shown(B, t, n, new HitSource(Doer, HitFrom.Mod, false, 0)));
            if (Doer != null && Doer.IsAlly) OwnHurt.Struck(t, Doer, GunNow);
            B.LoseHp(t, n, HpLoss.Mod, by: Doer);
            return Ok(true);
        }

        private Dictionary<string, object> AddPain(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            int n = t == null || t.Down ? 0 : AttackResolver.ModPain(B, t, Clamp(Num(a, "amount", 0), -MostPoints, MostPoints));
            if (n != 0) Note("add_pain", t, n);
            return One("done", n);
        }


        private Dictionary<string, object> AddAp(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            if (t == null || t.Down || !t.IsAlly) return One("done", 0);
            int n = Clamp(t.AP + Clamp(Num(a, "amount", 0), -GunFields.MaxAp, GunFields.MaxAp), 0, Math.Max(t.AP, AllyRules.MostAp(B, t))) - t.AP;
            ApLedger.Adjust(B, t, n, 0, 0, ApWhy.Mod);
            if (n != 0) Note("add_ap", t, n);
            return One("done", n);
        }


        protected Dictionary<string, object> AddStamina(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            if (t == null || t.Down || t.Id != Battle.HeroId) return One("done", 0);
            int n = Clamp(t.Stamina + Clamp(Num(a, "amount", 0), -MostStamina, MostStamina), 0, Math.Max(t.Stamina, B.StaminaCapOf(t))) - t.Stamina;
            ApLedger.Adjust(B, t, 0, n, 0, ApWhy.Mod);
            if (n != 0) Note("add_stamina", t, n);
            return One("done", n);
        }
        private const int MostStamina = 999;




        private Dictionary<string, object> Tell(Dictionary<string, object> a)
        {
            object v;
            Unit t = a.TryGetValue("target", out v) ? Person(v) : null;
            B.EmitFeature(TellNo, Doer, t, Num(a, "amount", 0));
            return Ok(true);
        }
    }
}
