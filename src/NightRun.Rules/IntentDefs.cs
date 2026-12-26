using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum IntentWalk
    {

        No,
        Yes,

        ToDest,

        ByCard
    }





    internal sealed class IntentDef
    {
        internal readonly IntentKind Kind;
        internal readonly IntentWalk Walk;

        private readonly Func<Battle, Unit, List<Pos>> _path;

        private IntentDef(IntentKind kind, IntentWalk walk, Func<Battle, Unit, List<Pos>> path) { Kind = kind; Walk = walk; _path = path; }


        internal static bool Walks(Battle b, Unit u)
        {
            switch (Of(u.Intent.Kind).Walk)
            {
                case IntentWalk.Yes: return true;
                case IntentWalk.ToDest: return u.Intent.Dest != u.Pos;
                case IntentWalk.ByCard:
                    CardWalk w = CardWalk.Of(u.Intent.Card);
                    if (w != null && w.OnlyToDest) return u.Intent.Dest != u.Pos;
                    CardDef c = b.CurrentCard(u);
                    return c != null && c.Walks;
            }
            return false;
        }


        internal static List<Pos> PathOf(Battle b, Unit u)
        {
            Func<Battle, Unit, List<Pos>> path = Of(u.Intent.Kind)._path;
            return (path != null ? path(b, u) : null) ?? new List<Pos>();
        }

        internal static IntentDef Of(IntentKind k) { return All[(int)k]; }




        private static Func<Battle, Unit, List<Pos>> To(Func<Battle, Unit, Pos> cell) { return (b, u) => b.CellsOnWay(u, cell(b, u)); }

        private static readonly Func<Battle, Unit, List<Pos>>
            ToHim = To((b, u) => { bool reaches; return b.PursuePreview(u, out reaches); }),
            ToDest = To((b, u) => u.Intent.Dest),

            CardOnly = (b, u) => { CardWalk w = CardWalk.Of(u.Intent.Card); return w != null && w.Path != null ? w.Path(b, u) : null; },

            Released = (b, u) => { CardWalk w = CardWalk.Of(u.Intent.Card); return w != null && w.Path != null ? w.Path(b, u) : b.CellsOnWay(u, b.UnleashLanding(u, b.CurrentCard(u))); };

        private static IntentDef Stays(IntentKind k) { return new IntentDef(k, IntentWalk.No, null); }
        private static IntentDef Goes(IntentKind k, Func<Battle, Unit, List<Pos>> path, IntentWalk walk = IntentWalk.Yes) { return new IntentDef(k, walk, path); }

        private static readonly IntentDef[] All = Sorted(
            Stays(IntentKind.None),
            Stays(IntentKind.Stunned),
            Goes(IntentKind.Pursue, ToHim),
            Goes(IntentKind.Charge, (b, u) => b.RunAhead(u, u.Intent.Dir, b.ChargeOf(u))),
            Stays(IntentKind.Sweep),
            Stays(IntentKind.Wait),
            Stays(IntentKind.Challenge),
            Stays(IntentKind.Fire),
            Goes(IntentKind.Reposition, To((b, u) => b.RepositionPreview(u))),
            Stays(IntentKind.Reload),
            Stays(IntentKind.ClearJam),
            Goes(IntentKind.AlarmRun, To((b, u) => { int steps; return b.AlarmStep(u, out steps); })),
            Stays(IntentKind.AlarmPull),
            Stays(IntentKind.Throw),
            Goes(IntentKind.Dash, ToDest),
            Goes(IntentKind.Investigate, null),
            Goes(IntentKind.Devour, ToDest, IntentWalk.ToDest),
            Goes(IntentKind.LockOn, ToHim),
            Goes(IntentKind.Zone, CardOnly, IntentWalk.ByCard),
            Goes(IntentKind.WindUp, null, IntentWalk.ByCard),
            Goes(IntentKind.Unleash, Released, IntentWalk.ByCard),
            Goes(IntentKind.Snatch, ToHim),
            Goes(IntentKind.Flee, To((b, u) => b.FleeStep(u))),
            Stays(IntentKind.Truce),
            Goes(IntentKind.Shutter, ToDest),
            Goes(IntentKind.Haul, ToDest),
            Stays(IntentKind.Lever),
            Stays(IntentKind.Call),
            Stays(IntentKind.OpenDoor),
            Stays(IntentKind.Push),
            Goes(IntentKind.Relocate, ToDest),
            Goes(IntentKind.TipShelf, ToDest),
            Stays(IntentKind.Struggle));


        private static IntentDef[] Sorted(params IntentDef[] rows)
        {
            var all = new IntentDef[Enum.GetValues(typeof(IntentKind)).Length];
            foreach (IntentDef d in rows)
            {
                if (all[(int)d.Kind] != null) throw new InvalidOperationException("意图 " + d.Kind + " 写了两行");
                all[(int)d.Kind] = d;
            }
            for (int i = 0; i < all.Length; i++) if (all[i] == null) throw new InvalidOperationException("意图 " + (IntentKind)i + " 在 IntentDefs 里没有一行");
            return all;
        }
    }





    internal sealed class CardWalk
    {
        internal readonly CardKind Kind;

        internal bool Moves;

        internal bool OnlyToDest;

        internal Func<Battle, Unit, List<Pos>> Path;

        private CardWalk(CardKind kind) { Kind = kind; }

        internal static CardWalk Of(CardKind k) { return Array.Find(All, w => w.Kind == k); }

        private static readonly CardWalk[] All =
        {
            new CardWalk(CardKind.RatBurrow) { Moves = true },
            new CardWalk(CardKind.RatSwarm)
            {
                Moves = true,
                Path = (b, u) => { List<Pos> line = u.Cards != null ? u.Cards.WindUpCells : null; return line != null && line.Count > 0 ? b.RunAhead(u, Battle.SwarmDir(u, line), b.ChargeOf(u)) : null; }
            },
            new CardWalk(CardKind.GrenadeShot)
            {
                OnlyToDest = true,
                Path = (b, u) => { bool fires; return b.CellsOnWay(u, b.SeekGrenade(u, b.TargetFor(u).Pos, out fires)); }
            },
            new CardWalk(CardKind.Pounce)
            {
                Path = (b, u) => { Pos to; b.PounceLanding(u, b.CurrentCard(u), b.TargetFor(u).Pos, u.Cards != null ? u.Cards.PinAt : u.Intent.PlanAt, out to); return b.CellsOnWay(u, to); }
            },
            new CardWalk(CardKind.MercSmoke)
            {
                Path = (b, u) => { bool reaches; Pos at = b.TargetFor(u).Pos; return b.CellsOnWay(u, b.LandingCore(u, b.CardMove(u, b.CurrentCard(u)), -1, u.Pos, at, at, out reaches)); }
            },
        };
    }
}
