using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum LootSource
    {

        Box, ThemeBox, VaultBox, Extra, LuckSwap, Corridor, Pickpocket, Exit, Consolation, Carton, Rest, DevReroll, Fallback, Author, LockedBox, CoverFind,

        Backpack, BossGoods, Menlu, FestivalGift, GearCase, Turret, TonightMore, TonightPacked
    }


    internal enum LootTableOf
    {

        Site,

        Theme, Vault,

        Room,

        Pickpocket,

        ExitRoom,

        GateTheme,

        Fixed
    }


    internal enum LootCell { No, Yes, NA }


    internal enum LootLedger { Trip, FreshEach, None }


    internal sealed class LootRule
    {
        public readonly LootSource Source;
        public readonly LootTableOf Table;

        public readonly LootCell Challenge;

        public readonly LootCell Discount;

        public readonly LootCell Gated;

        public readonly LootCell Cabinet;

        public readonly LootCell Searched, Saw;
        public readonly LootLedger Ledger;

        public readonly LootCell Condition, Purity;

        public LootRule(LootSource source, LootTableOf table, LootCell challenge, LootCell discount, LootCell gated, LootCell cabinet,
            LootCell searched, LootCell saw, LootLedger ledger, LootCell condition, LootCell purity)
        {
            Source = source; Table = table; Challenge = challenge; Discount = discount; Gated = gated; Cabinet = cabinet;
            Searched = searched; Saw = saw; Ledger = ledger; Condition = condition; Purity = purity;
        }


        public bool Yes(LootCell cell)
        {
            if (cell == LootCell.NA) throw new InvalidOperationException("掉落来源 " + Source + " 这一格写的是碰不到，却问到了");
            return cell == LootCell.Yes;
        }
    }





    internal static class LootSources
    {
        private const LootCell Y = LootCell.Yes, N = LootCell.No, X = LootCell.NA;

        internal static readonly LootRule[] All =
        {

            new LootRule(LootSource.Box, LootTableOf.Site,               Y, Y, Y, N, Y, Y, LootLedger.Trip, Y, Y),
            new LootRule(LootSource.ThemeBox, LootTableOf.Theme,         Y, Y, Y, N, Y, Y, LootLedger.Trip, Y, Y),

            new LootRule(LootSource.VaultBox, LootTableOf.Vault,         N, N, Y, N, Y, Y, LootLedger.Trip, Y, Y),
            new LootRule(LootSource.Extra, LootTableOf.Room,             Y, Y, Y, N, N, N, LootLedger.Trip, Y, Y),
            new LootRule(LootSource.LuckSwap, LootTableOf.Room,          Y, X, Y, X, N, N, LootLedger.Trip, Y, N),
            new LootRule(LootSource.Corridor, LootTableOf.Site,          Y, Y, Y, X, N, N, LootLedger.Trip, Y, Y),
            new LootRule(LootSource.Pickpocket, LootTableOf.Pickpocket,  Y, N, Y, X, N, N, LootLedger.Trip, N, N),
            new LootRule(LootSource.Exit, LootTableOf.ExitRoom,          Y, N, Y, X, N, N, LootLedger.FreshEach, Y, Y),
            new LootRule(LootSource.Consolation, LootTableOf.GateTheme,  N, X, Y, X, N, N, LootLedger.None, Y, Y),
            new LootRule(LootSource.Carton, LootTableOf.Fixed,           X, X, Y, X, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.Rest, LootTableOf.Fixed,             X, X, X, X, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.DevReroll, LootTableOf.Site,         Y, N, Y, X, Y, Y, LootLedger.Trip, N, N),
            new LootRule(LootSource.Fallback, LootTableOf.Site,          N, N, Y, X, Y, Y, LootLedger.Trip, N, N),

            new LootRule(LootSource.Author, LootTableOf.ExitRoom,        Y, N, Y, X, N, N, LootLedger.Trip, Y, Y),

            new LootRule(LootSource.LockedBox, LootTableOf.Room,         Y, Y, Y, X, N, N, LootLedger.FreshEach, Y, Y),

            new LootRule(LootSource.CoverFind, LootTableOf.Room,         Y, N, Y, X, N, N, LootLedger.FreshEach, Y, Y),

            new LootRule(LootSource.Backpack, LootTableOf.Fixed,         X, X, X, N, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.BossGoods, LootTableOf.Fixed,        X, X, X, N, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.Menlu, LootTableOf.Fixed,            X, X, X, N, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.FestivalGift, LootTableOf.Fixed,     X, X, X, N, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.GearCase, LootTableOf.Fixed,         X, X, X, N, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.Turret, LootTableOf.Fixed,           X, X, X, N, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.TonightMore, LootTableOf.Fixed,      X, X, X, N, X, X, LootLedger.None, X, X),
            new LootRule(LootSource.TonightPacked, LootTableOf.Fixed,    X, X, X, N, X, X, LootLedger.None, X, X),
        };

        private static readonly Dictionary<LootSource, LootRule> _by = Index();

        private static Dictionary<LootSource, LootRule> Index()
        {
            var by = new Dictionary<LootSource, LootRule>();
            foreach (LootRule r in All) by.Add(r.Source, r);
            foreach (LootSource s in Enum.GetValues(typeof(LootSource)))
                if (!by.ContainsKey(s)) throw new InvalidOperationException("掉落来源 " + s + " 在 LootSources 里没有写一行");
            return by;
        }

        internal static LootRule Of(LootSource s) { return _by[s]; }
    }
}
