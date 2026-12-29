using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class PonderBeat
    {
        public readonly PonderStep Step;

        public readonly List<PonderAct> Acts = new List<PonderAct>();

        public Battle Now;

        internal Battle Before, After;

        internal int Shots;
        internal List<PonderHit> Hits;

        internal PonderHit Hit { get { return Hits != null && Hits.Count > 0 ? Hits[0] : null; } }

        internal int Count;

        internal PonderBeat(PonderStep step) { Step = step; }
    }


    internal sealed class PonderHit
    {
        internal int Victim, HpBefore, HpAfter, Temp;

        internal ShotReport Shot;

        internal int Through { get { return HpBefore - HpAfter + Temp; } }

        internal static List<PonderHit> All(Battle before, List<BattleEvent> events)
        {
            var all = new List<PonderHit>();
            for (int i = 0; i < events.Count; i++)
                if (events[i].Type == EventType.MeleeHit || events[i].Type == EventType.ShotHit && events[i].Report != null && events[i].Report.Hurt) all.Add(Read(before, events, i));
            return all;
        }

        private static PonderHit Read(Battle before, List<BattleEvent> events, int i)
        {
            ShotReport s = events[i].Report;
            if (s != null) return new PonderHit { Shot = s, Victim = s.VictimId, HpBefore = s.HpBefore, HpAfter = s.HpAfter, Temp = s.TempSoak };
            int id = events[i].TargetId, hp = before.Find(id).Hp;
            var h = new PonderHit { Victim = id, HpBefore = hp, HpAfter = hp };
            foreach (BattleEvent e in events.GetRange(i, events.Count - i))
            {
                if (e.UnitId != id) continue;
                if (e.Type == EventType.TempSoak) h.Temp += e.Amount;
                if (e.Type == EventType.Damaged) { h.HpAfter = Math.Max(0, hp - e.Amount); break; }
            }
            return h;
        }
    }


    public sealed class PonderAct
    {
        public BattleAction Do;

        public bool Filler;
        public List<BattleEvent> Events;
        public Battle After;
    }


    public sealed class PonderShow
    {
        public readonly PonderDef Def;
        public readonly List<PonderBeat> Beats = new List<PonderBeat>();

        public readonly Dictionary<string, int> Ids = new Dictionary<string, int>(StringComparer.Ordinal) { { PonderDef.You, Battle.HeroId } };
        public Battle Start;
        public string Problem;
        internal RulesConfig Cfg;

        internal PonderShow(PonderDef def) { Def = def; }


        public string Line(int i) { return PonderNumbers.Fill(Loc.T(Beats[i].Step.What), this, new List<string>()); }
    }





    public static class PonderStage
    {
        internal const int MostTimes = 99;

        private const int MostSeeds = 500;
        private const ulong FirstSeed = 1553;

        private const int FirstFoe = 101;


        public static PonderShow Run(PonderDef def, RulesConfig cfg)
        {
            var show = new PonderShow(def);
            string why = new Player(show, cfg).Play();
            if (why == null)
            {
                var bad = new List<string>();
                foreach (PonderBeat b in show.Beats) if (b.Step.Kind == PonderKind.Say) PonderNumbers.Fill(Loc.T(b.Step.What), show, bad);
                if (bad.Count > 0) why = string.Join("；", bad.ToArray());
            }
            if (why != null) ModRegistry.Say(def.What, why + "，这一段不收");
            show.Problem = why;
            return show;
        }

        private sealed class Player
        {
            private readonly PonderShow _show;
            private readonly PonderDef _def;
            private readonly RulesConfig _c;
            private readonly Dictionary<string, Unit> _fresh = new Dictionary<string, Unit>(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _hits = new Dictionary<string, int>(StringComparer.Ordinal);
            private Battle _b;
            private ulong _seed = FirstSeed;

            internal Player(PonderShow show, RulesConfig cfg)
            {
                _show = show; _def = show.Def;
                _c = show.Cfg = cfg.Clone();
                _c.MaxRounds = 0;
            }

            internal string Play()
            {
                string why = Open();
                for (int i = 0; why == null && i < _def.Steps.Length; i++)
                {
                    var beat = new PonderBeat(_def.Steps[i]);
                    why = Step(beat);
                    beat.Now = _b;
                    _show.Beats.Add(beat);
                    if (why != null) why = "steps[" + i + "]：" + why;
                }
                return why;
            }



            private string Open()
            {
                GunBook guns = GunBook.Show(_c, _def.Source);
                PonderSide you = _def.Hero;
                var lo = new Loadout();
                if (you.Gun != null)
                {
                    WeaponSpec w = guns.Spec(you.Gun, null) ?? Array.Find(guns.Bare.Guns, x => x.Id == you.Gun);
                    if (w == null) return "没有 " + you.Gun + " 这把枪";
                    w = w.Clone();
                    if (you.Mode != null)
                    {
                        w.Mode = FireModes.NumberOf(you.Mode);
                        if (w.ModeNow != w.Mode) return you.Gun + " 没有 " + you.Mode + " 这一档";
                    }
                    lo.Left = HeldItem.Of(w);
                    lo.Left.Rounds = you.Ammo;
                    if (you.Loaded != null) lo.Left.Loaded = you.Loaded.Value;
                    for (int k = 0; k < you.Spare.Length; k++) if (you.Spare[k] > 0) lo.Ammo[AmmoKeys.Key(w.Caliber, (AmmoKind)k)] = you.Spare[k];
                }
                if (you.Melee != null)
                {
                    MeleeItemDef m = MeleeDefs.Of(you.Melee);
                    if (m == null) return "没有 " + you.Melee + " 这件近战武器";
                    HeldItem blade = HeldItem.Of(Weapons.Melee(m.Id, m.Class, _c));
                    if (lo.Left == null) lo.Left = blade; else lo.Right = blade;
                }
                string why = null;
                lo.Worn = Armor(you, ref why);
                _b = SmallRoom.Open(_def.Map, lo, guns, FirstSeed);
                foreach (KeyValuePair<string, PonderSide> f in _def.Foes)
                {
                    MapFoe who = MapFoes.Written(f.Value.Look);
                    if (who == null) return "没有 " + f.Value.Look + " 这种敌人";
                    Unit u = Made(who, f.Value, guns);
                    _show.Ids[f.Key] = u.Id = FirstFoe + _fresh.Count;
                    if (f.Value.Hp != null) u.Hp = u.MaxHp = f.Value.Hp.Value;
                    if (f.Value.Armor != null) ArmorKit.Wear(u, Armor(f.Value, ref why), _c);
                    _fresh[f.Key] = u;
                    if (!Array.Exists(_def.Steps, s => s.Kind == PonderKind.Show && s.What == f.Key)) _b.Units.Add(u.Clone());
                }
                _show.Start = _b;
                return why;
            }

            private static Unit Made(MapFoe who, PonderSide f, GunBook guns)
            {
                var map = new string[f.At.Y + 2];
                for (int y = 0; y < map.Length; y++) map[y] = new string('.', f.At.X + 1);
                map[f.At.Y] = new string('.', f.At.X) + who.Ch;
                map[f.At.Y + 1] = "P" + new string('.', f.At.X);
                return SmallRoom.Open(map, new Loadout(), guns, FirstSeed).Units.Find(u => !u.IsAlly);
            }

            private ArmorPiece[] Armor(PonderSide s, ref string why)
            {
                if (s.Armor == null) return null;
                ArmorPiece[] kit = Array.ConvertAll(s.Armor, id => ArmorDefs.New(id, _c));
                int none = Array.IndexOf(kit, null);
                if (none >= 0) why = "没有 " + s.Armor[none] + " 这件护甲";
                return Array.FindAll(kit, p => p != null);
            }



            private string Step(PonderBeat beat)
            {
                PonderStep s = beat.Step;
                if (s.Kind == PonderKind.Show || s.Kind == PonderKind.Hide)
                {
                    int id = _show.Ids[s.What];
                    _b = _b.Clone(_seed);
                    _b.Units.RemoveAll(u => u.Id == id);
                    if (s.Kind == PonderKind.Show) { _b.Units.Add(_fresh[s.What].Clone()); _hits.Remove(s.What); }
                    return null;
                }
                return s.Kind == PonderKind.Do ? Do(beat) : null;
            }

            private string Do(PonderBeat beat)
            {
                PonderStep s = beat.Step;
                PonderMove move = PonderMoves.Of(s.What);
                string want = s.Want ?? (s.Repeats ? AllHit : null);
                for (int n = 1; ; n++)
                {
                    if (s.To != null && Target(s) == null) return s.To + " 不在场上";
                    string why;
                    if (s.Repeats)
                        for (int guard = 0; guard < 10; guard++)
                        {
                            BattleAction? fill = Filler(move.Make(_b, s, Target(s)));
                            if (fill == null) break;
                            if ((why = Act(beat, fill.Value, null, true)) != null) return why;
                        }
                    if ((why = Act(beat, move.Make(_b, s, Target(s)), want, false)) != null) return why;
                    if (move.Aimed)
                    {
                        int had;
                        _hits.TryGetValue(s.To, out had);
                        beat.Count = _hits[s.To] = had + 1;
                    }
                    if (s.Until == PonderUntil.Times ? n >= s.Times : s.Until == PonderUntil.Down ? Target(s).Down : beat.Hits.Exists(h => h.Through > 0)) return null;
                    if (Target(s) != null && Target(s).Down) return "第 " + n + " 次他就倒了，后面的做不了";
                    if (n >= MostTimes) return "做了 " + n + " 次还没到";
                }
            }

            private Unit Target(PonderStep s) { return s.To != null ? _b.Find(_show.Ids[s.To]) : null; }


            private BattleAction? Filler(BattleAction next)
            {
                string why;
                if (_b.CanApply(next, out why)) return null;
                BattleAction? ready = SmallRoom.Ready(why, next.Hand);
                if (ready != null) _b.CanApply(ready.Value, out why);
                return why == "ap" ? BattleAction.EndTurn() : ready;
            }


            private string Act(PonderBeat beat, BattleAction a, string want, bool filler)
            {
                string why;
                if (!_b.CanApply(a, out why)) return (beat.Step.What ?? "") + " 做不了：" + why;
                Battle first = null, got = null;
                for (ulong k = 0; k < MostSeeds && got == null; k++)
                {
                    Battle b = _b.Clone(_seed + k);
                    b.RecordEvents = true;
                    b.Apply(a);
                    if (Fits(b.Events, want)) got = b;
                    first = first ?? b;
                }
                if (got == null) ModRegistry.Say(_def.What, "试了 " + MostSeeds + " 次都没有 " + (want ?? "不卡壳、不暴击") + " 这样的一下，用头一次的");
                got = got ?? first;
                _seed += MostSeeds;
                beat.Acts.Add(new PonderAct { Do = a, Filler = filler, Events = got.Events, After = got });
                if (!filler)
                {
                    beat.Before = _b; beat.After = got;
                    beat.Shots = got.Events.FindAll(e => e.Report != null && (e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss)).Count;
                    beat.Hits = PonderHit.All(beat.Before, got.Events);
                }
                _b = got;
                return null;
            }


            private const string AllHit = "+";


            private static bool Fits(List<BattleEvent> events, string want)
            {
                int n = 0;
                foreach (BattleEvent e in events)
                    switch (e.Type)
                    {
                        case EventType.Jammed: case EventType.Misfire: case EventType.Critical: case EventType.StrayHit: return false;
                        case EventType.ShotHit: case EventType.MeleeHit: if (want != null && At(want, n++) != '1') return false; break;
                        case EventType.ShotMiss: case EventType.MeleeMiss: if (want != null && At(want, n++) != '0') return false; break;
                    }
                return want == null || want == AllHit || n == want.Length;
            }

            private static char At(string want, int n) { return want == AllHit ? '1' : n < want.Length ? want[n] : ' '; }
        }
    }
}
