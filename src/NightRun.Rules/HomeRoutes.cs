using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum HomeSpot { First, Shop, Bay, Crate, None }





    public enum HomeKind { Origin, Store, Stay, Crate, Lost, Moved, Text }


    public enum HomeNote { All, NotLost, CrateOnly, None }


    public enum NameAt { Before, AfterFirst, After }


    public sealed class HomeRoute
    {
        public readonly string Name;

        public readonly bool First;
        public readonly HomeKind FirstAs;
        public readonly bool NoteFirst;
        public readonly HomeNote Note;
        public readonly NameAt NameAt;

        public readonly string CatchAs;

        public HomeRoute(string name, bool first, HomeKind firstAs, bool noteFirst, HomeNote note, NameAt nameAt, string catchAs)
        {
            Name = name; First = first; FirstAs = firstAs; NoteFirst = noteFirst; Note = note; NameAt = nameAt; CatchAs = catchAs;
        }

        public override string ToString() { return Name; }
    }


    public interface IHomeHost<T> where T : class
    {

        bool InStore { get; }

        bool Try(HomeSpot spot, T item, out string where);
        string Id(T item);
        string Name(T item);

        void Said(HomeKind kind, string where);
        void Note(string name, HomeKind kind, string where);

        void Nowhere(T item);
        void Guard(string name, Action act);
    }


    public static class HomeRoutes
    {

        public static readonly HomeRoute Equipped = new HomeRoute("Equipped", false, HomeKind.Lost, false, HomeNote.All, NameAt.Before, "送回 ");

        public static readonly HomeRoute Pocket = new HomeRoute("Pocket", true, HomeKind.Store, true, HomeNote.All, NameAt.Before, null);

        public static readonly HomeRoute ExtraPocket = new HomeRoute("ExtraPocket", false, HomeKind.Lost, false, HomeNote.All, NameAt.Before, null);

        public static readonly HomeRoute Preset = new HomeRoute("Preset", true, HomeKind.Origin, true, HomeNote.All, NameAt.Before, null);

        public static readonly HomeRoute Machine = new HomeRoute("Machine", false, HomeKind.Lost, false, HomeNote.All, NameAt.Before, null);

        public static readonly HomeRoute Sweep = new HomeRoute("Sweep", true, HomeKind.Origin, true, HomeNote.All, NameAt.Before, null);

        public static readonly HomeRoute Fallen = new HomeRoute("Fallen", false, HomeKind.Lost, false, HomeNote.All, NameAt.Before, "回店：捡回 ");

        public static readonly HomeRoute VanillaAdd = new HomeRoute("VanillaAdd", true, HomeKind.Origin, false, HomeNote.All, NameAt.AfterFirst, null);

        public static readonly HomeRoute Keepsake = new HomeRoute("Keepsake", false, HomeKind.Lost, false, HomeNote.NotLost, NameAt.Before, null);

        public static readonly HomeRoute OwnInLoot = new HomeRoute("OwnInLoot", true, HomeKind.Stay, false, HomeNote.NotLost, NameAt.Before, null);

        public static readonly HomeRoute Refund = new HomeRoute("Refund", true, HomeKind.Stay, false, HomeNote.NotLost, NameAt.Before, null);

        public static readonly HomeRoute SwapRounds = new HomeRoute("SwapRounds", false, HomeKind.Lost, false, HomeNote.NotLost, NameAt.After, null);

        public static readonly HomeRoute ShelfRestore = new HomeRoute("ShelfRestore", true, HomeKind.Origin, false, HomeNote.CrateOnly, NameAt.After, null);

        public static readonly HomeRoute CaseSplit = new HomeRoute("CaseSplit", false, HomeKind.Lost, false, HomeNote.None, NameAt.Before, null);

        public static readonly HomeRoute DevPlain = new HomeRoute("DevPlain", false, HomeKind.Lost, false, HomeNote.None, NameAt.Before, null);

#if !NR_RELEASE

        public static readonly IReadOnlyList<HomeRoute> All = new[]
        {
            Equipped, Pocket, ExtraPocket, Preset, Machine, Sweep, Fallen, VanillaAdd, Keepsake, OwnInLoot, Refund, SwapRounds, ShelfRestore, CaseSplit, DevPlain
        };
#endif




        private static readonly HomeSpot[] Rest = { HomeSpot.Shop, HomeSpot.Bay, HomeSpot.Crate };

        private static HomeKind KindOf(HomeRoute route, HomeSpot at)
        {
            if (at == HomeSpot.First) return route.FirstAs;
            if (at == HomeSpot.None) return HomeKind.Lost;
            return at == HomeSpot.Crate ? HomeKind.Crate : HomeKind.Store;
        }

        private static bool Noted(HomeRoute route, HomeSpot at)
        {
            if (at == HomeSpot.First) return route.NoteFirst;
            return route.Note == HomeNote.All || route.Note == HomeNote.NotLost && at != HomeSpot.None || route.Note == HomeNote.CrateOnly && at == HomeSpot.Crate;
        }


        public static HomeKind Send<T>(HomeRoute route, T item, IHomeHost<T> host, out string where) where T : class
        {
            string name = route.NameAt == NameAt.Before ? host.Name(item) : null, place = null;
            HomeSpot at = HomeSpot.None;
            if (route.CatchAs == null) at = Walk(route, item, host, ref name, ref place);
            else
            {
                string n = name, p = null;
                host.Guard(route.CatchAs + host.Id(item), () => at = Walk(route, item, host, ref n, ref p));
                name = n; place = p;
            }
            HomeKind kind = KindOf(route, at);
            where = place;
            host.Said(kind, place);
            if (Noted(route, at)) host.Note(route.NameAt == NameAt.After ? host.Name(item) : name, kind, place);
            return kind;
        }

        private static HomeSpot Walk<T>(HomeRoute route, T item, IHomeHost<T> host, ref string name, ref string where) where T : class
        {
            if (route.First && host.Try(HomeSpot.First, item, out where)) return HomeSpot.First;
            where = null;
            if (route.NameAt == NameAt.AfterFirst) name = host.Name(item);
            if (!host.InStore) return HomeSpot.None;
            foreach (HomeSpot s in Rest)
                if (host.Try(s, item, out where)) return s;
            where = null;
            host.Nowhere(item);
            return HomeSpot.None;
        }
    }
}
