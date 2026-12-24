using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed class ModStep
    {
        internal const string RoundStart = "round_start", TurnStart = "turn_start", TurnEnd = "turn_end", Acting = "acting", Acted = "acted", RoundEnd = "round_end",
            UnitEnd = "unit_end", Stepped = "stepped", BeforeDown = "before_down", Downed = "downed", CardPlayed = "card_played";
        private static readonly string[] Names = { RoundStart, TurnStart, TurnEnd, Acting, Acted, RoundEnd, UnitEnd, Stepped, BeforeDown, Downed, CardPlayed };

        internal readonly string Source, Name, Moment;
        internal string Id { get { return Source + ":" + Name; } }
        internal string What { get { return Source + " 的 " + Name; } }
        internal readonly Action<Dictionary<string, object>> Act;
        private Func<Dictionary<string, object>, bool> _when;
        private ModStats.StateNeed _state;

        private int _walks;

        private ModStep(string source, string name, string moment, Action<Dictionary<string, object>> act) { Source = source; Name = name; Moment = moment; Act = act; }

        internal static ModStep Make(string source, string name, string moment, Dictionary<string, object> options, Action<Dictionary<string, object>> act)
        {
            string what = source + " 的 " + name;
            int at = Array.IndexOf(Names, moment);
            if (at < 0 || act == null) { ModRegistry.Say(what, act == null ? "没给函数，不收" : "没有 " + (moment ?? "null") + " 这个时机，只有 " + string.Join("、", Names) + "，不收"); return null; }
            var m = new ModStep(source, name, Names[at], act);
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

        private static readonly string[] WalkNames = Array.ConvertAll(Enum.GetNames(typeof(Walks)), ModStats.Snake);

        internal MomentStep<BattleCtx> ToStep() { return new MomentStep<BattleCtx>(Id, Run, Name, false, Look, null, Source); }



        private bool Live(BattleCtx c)
        {
            Battle b = c.B;
            if (b.IsOver || ReferenceEquals(c.ModStop, Moment) || b.Guns.IsOff(this)) return false;
            if (c.U != null && c.U.Down && Moment != Downed) return false;
            if (_state.Name == null) return true;
            ModStateDef d = b.Guns.Mods.StateOf(Source, _state.Name);
            return d != null && _state.Met(b.Guns.Mods, Source, d.Room ? b.States : c.U != null ? c.U.States : null);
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
            var d = new Dictionary<string, object>(24) { { "moment", Moment }, { "round", c.B.Round }, { "room", ModFacts.States(book, Source, c.B.States) } };
            if (c.U != null) d["who"] = ModFacts.Person(book, Source, c.U, Moment != BeforeDown);
            if (Moment == CardPlayed)
            {
                ModCard card = ModCards.Of(c.U.Intent.Card);
                d["card"] = card != null ? card.Id : "";
                d["hit"] = ((List<int>)c.Found).ToArray();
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

                c.Cut = calls.Halted || b.IsOver || u.Down || u.StunTurns > 0 || (u.FeelsPain && u.Pain >= b.Cfg.PainMax && !b.IsNumb(u));
                if (c.Cut && !u.Down) u.WaylayCut = b.Round;
            }
        }
    }


    internal sealed class ModCalls : AuthorCalls
    {

        private const int MostActs = 100;

        private readonly ModStep _s;
        private readonly BattleCtx _c;


        internal bool Halted { get; private set; }

        internal ModCalls(ModStep s, BattleCtx c) : base(c.B, MostActs) { _s = s; _c = c; }

        protected override void Say(string why) { ModRegistry.Say(_s.What, why); }
        protected override string What { get { return "跑 " + _s.What + " "; } }

        internal void Run()
        {
            Dictionary<string, object> ctx = _s.Facts(_c);
            ctx["preview"] = B.IsCopy;
            ctx["look"] = Act(LookAct);
            ctx["get_state"] = Act(GetState);
            ctx["roll"] = Does(Roll);
            ctx["sound"] = Does(SoundAct);
            ctx["set_state"] = Does(SetState);
            ctx["drop_state"] = Does(DropState);
            ctx["heal"] = Does(Heal);
            ctx["lose_hp"] = Does(LoseHp);
            ctx["add_pain"] = Does(AddPain);
            ctx["add_ap"] = Does(AddAp);
            ctx["stop"] = Does(Stop);
            ctx["tell"] = Does(Tell);
            if (_s.Moment == ModStep.BeforeDown) ctx["revive"] = Does(Revive);
            Exception thrown = Guard(() => _s.Act(ctx));
            if (Stopped) Say("动作调得太多，停在这里");
            else if (thrown != null) B.Guns.Failed(_s, _s.What, thrown);
        }


        private Func<Dictionary<string, object>, Dictionary<string, object>> Does(Func<Dictionary<string, object>, Dictionary<string, object>> f)
        {
            return Act(a => { _c.Acted = true; return f(a); });
        }


        private Unit Target(Dictionary<string, object> a) { object v; return a.TryGetValue("target", out v) ? Person(v) : _c.U; }

        private static Dictionary<string, object> Ok(bool ok) { return One("ok", ok); }

        protected override bool Chance(int permille) { return B.ModRoll(permille); }
        protected override void Sound(Pos at, int noise) { B.MakeNoise(noise, at, NoiseKind.Thud, B.AnyoneCalmNear(at)); }




        private ModStateDef State(Dictionary<string, object> a, out StateBag bag)
        {
            object v;
            string name = a.TryGetValue("name", out v) ? v as string : null;
            ModStateDef d = B.Guns.Mods.StateOf(_s.Source, name);
            bag = null;
            if (d == null) { Say("没登记过状态 " + (name ?? "null") + "，不做"); return null; }
            Unit t = d.Room ? null : Target(a);
            bag = d.Room ? B.States : t != null ? t.States : null;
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
            ModStateDef d = State(a, out bag);
            if (d == null) return Ok(false);
            Dictionary<string, object> vars = a.TryGetValue("vars", out v) ? ModRegistry.Table(v) : null;
            if (v != null && vars == null) Say("set_state 的 vars 要一张“名字 → 整数”的表，变量没写");
            ModState.Write(bag, d, vars);
            return Ok(true);
        }

        private Dictionary<string, object> DropState(Dictionary<string, object> a)
        {
            StateBag bag;
            ModStateDef d = State(a, out bag);
            return Ok(d != null && bag.Drop(d.Id));
        }



        private const int MostPoints = 9999;

        private Dictionary<string, object> Heal(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            if (t == null || t.Down) return One("done", 0);
            int n = Math.Min(Clamp(Num(a, "amount", 0), 0, MostPoints), t.MaxHp - t.Hp);
            if (n <= 0) return One("done", 0);
            t.Hp += n;
            if (t.IsAlly) B.Emit(EventType.Healed, t.Id, 0, n, t.Pos, t.Pos);
            return One("done", n);
        }


        private Dictionary<string, object> Revive(Dictionary<string, object> a)
        {
            Unit u = _c.U;
            u.Hp = Clamp(Num(a, "hp", 1), 1, Math.Max(1, u.MaxHp));
            return Ok(true);
        }

        private Dictionary<string, object> LoseHp(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            int n = Clamp(Num(a, "amount", 0), 0, MostPoints);
            if (t == null || t.Down || B.IsOver || n == 0) return Ok(false);
            B.LoseHp(t, n, HpLoss.Mod);
            return Ok(true);
        }

        private Dictionary<string, object> AddPain(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            return One("done", t == null || t.Down ? 0 : AttackResolver.ModPain(B, t, Clamp(Num(a, "amount", 0), -MostPoints, MostPoints)));
        }


        private Dictionary<string, object> AddAp(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            if (t == null || t.Down || !t.IsAlly) return One("done", 0);
            int n = Clamp(t.AP + Clamp(Num(a, "amount", 0), -GunFields.MaxAp, GunFields.MaxAp), 0, GunFields.MaxAp) - t.AP;
            ApLedger.Adjust(B, t, n, 0, 0, ApWhy.Mod);
            return One("done", n);
        }




        private Dictionary<string, object> Stop(Dictionary<string, object> a)
        {
            Halted = true;
            _c.ModStop = _s.Moment;
            if (_s.Moment == ModStep.Acting) _c.Idle = true;
            return Ok(true);
        }


        private Dictionary<string, object> Tell(Dictionary<string, object> a)
        {
            object v;
            Unit t = a.TryGetValue("target", out v) ? Person(v) : null;
            B.EmitFeature(B.Guns.Mods.NoOf(_s), _c.U, t, Num(a, "amount", 0));
            return Ok(true);
        }
    }
}
