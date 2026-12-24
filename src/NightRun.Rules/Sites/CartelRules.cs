#pragma warning disable CS0618
using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class CartelTrip : TripState
    {

        public int Gifts;

        public readonly SortedSet<int> LedgerRooms = new SortedSet<int>();

        public override string Id { get { return "cartel.trip"; } }
        public override void Visit(RecVisitor v)
        {
            Gifts = v.I("Gifts", Gifts);
            v.S("LedgerRooms", string.Join(",", LedgerRooms));
        }


        public static CartelTrip Of(Route r) { return r != null ? r.State<CartelTrip>() : null; }
        public static int GiftsOf(Route r) { CartelTrip t = Of(r); return t != null ? t.Gifts : 0; }
    }


    public static class CartelRules
    {
        public const string Site = Sites.CartelId;


        internal static void Gifts(TripCtx c)
        {
            c.Setup.CartelGiftsLeft = Math.Max(0, c.Cfg.CartelGiftsPerTrip - CartelTrip.Of(c.Route).Gifts);
        }


        internal static void Report(TripCtx c)
        {
            c.Setup.CartelReport = !c.Route.AlarmRaised && ReportRoom(c.Node);
        }





        public static bool ReportRoom(RouteNode n)
        {
            if (n == null || n.Layout == null || n.Layout.Dummies || n.IsCorridor) return false;
            return n.Boss || n.Kind == RoomKind.Clear || n.Kind == RoomKind.Fetch || n.Kind == RoomKind.Sneak;
        }


        internal static void CountGifts(TripCtx c)
        {
            int n = c.Battle.CartelGiftsGiven;
            if (n <= 0) return;
            CartelTrip t = CartelTrip.Of(c.Route);
            t.Gifts += n;
            c.Log("[卡特尔] 这间房收了 " + n + " 次，这一趟共 " + t.Gifts + " 次");
        }


        internal static void LedgerCleared(TripCtx c)
        {
            CartelTrip t = CartelTrip.Of(c.Route);
            if (!c.Battle.BossCleared || !t.LedgerRooms.Add(c.Node.Id)) return;
            int each = c.Cfg.RepLedgerCleared;
            c.Route.Rep.Set("cartel.ledger", Factions.BlackMarket, each * t.LedgerRooms.Count, "nightrun.rep.line_ledger", "打通账房 黑市");
            c.Log("[声望] 打通卡特尔账房，这一趟第 " + t.LedgerRooms.Count + " 次：黑市 +" + each + "（结算时算，受每趟最多加管）");
        }


        public static readonly string[] GloatFactions = { Factions.Revolution, Factions.Upper, Factions.Security };

        internal static void Gloat(TripCtx c)
        {
            RepPoint p = Gloat(c.Rep, c.MainRng, c.Cfg);
            if (p == null) return;
            int bm;
            c.Rep.Final.TryGetValue(Factions.BlackMarket, out bm);
            c.Log("[声望] 乐见卡特尔倒霉：" + c.FactionName(p.Faction) + " +" + p.Points + "（黑市本趟 " + bm + "）");
        }






        public static RepPoint Gloat(RepTrip t, Rng rng, RulesConfig c)
        {
            if (t == null || c.RepCartelGloatPct <= 0 || rng == null) return null;
            int gain = t.BlackMarketLoss < 0 ? -t.BlackMarketLoss * c.RepCartelGloatPct / 100 : 0;
            if (gain <= 0) return null;
            return t.AddAfterCap(Repute.OneOf(GloatFactions, rng), gain, "nightrun.rep.line_gloat", c);
        }
    }
}
