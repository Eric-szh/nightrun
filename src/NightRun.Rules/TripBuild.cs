using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class TripAsk
    {
        public SiteDef Site;

        public RouteMapDef Map;
        public int Alert;

        public List<string> Picked = new List<string>();
        public RulesConfig Cfg;
        public Rng Rng;

        public Action<Route> Perks;

        public Func<TonightKind> Night = () => TonightKind.None;

        public Func<int> ChallengeCap;

        public Action<string, Action> Guard;
        public Action<string> Log;

        public bool Preview;

        public Func<Route, TripFacts> Facts;

        public Action<string, Action> TryIt;
        public Func<string, string> FactionName;
    }






    public static class TripBuild
    {
        public static Route Roll(TripAsk a)
        {
            SiteDef site = a.Site;
            RulesConfig c = a.Cfg;
            Action<string, Action> step = a.Guard ?? ((name, act) => act());

            Route r = a.Map != null ? Sites.BuildNet(site, a.Map, a.Rng, a.Alert, c) : Sites.GenerateNet(site, a.Rng, a.Alert, c);
            if (a.Perks != null) step("开局特质", () => a.Perks(r));

            step("按预算生成房间", () =>
            {
                RoomBudget.Assign(r, Challenge.DifficultyOf(Challenge.Effective(a.Picked, site.Id)), c);
                if (a.Log == null) return;
                foreach (RouteNode n in r.Nodes)
                    if (n.Budget != null)
                        a.Log((n.Budget.Fallback ? "[预算] budget_fallback " : "[预算] ") + "房间 " + n.Id + "：预算 " + n.Budget.Budget.ToString("0.0") + "，难度 " + n.Budget.Cost.ToString("0.0")
                            + "，" + n.Budget.People + " 人（拿枪 " + n.Budget.Guns + "），第 " + n.Budget.Tries + " 次" + (n.Budget.Fallback ? "，退回手摆：" + n.Budget.Why : ""));
            });

            step("今晚的特殊情况", () =>
            {
                Tonight.Apply(r, a.Night(), site, c);

                Challenge.Apply(r, a.Picked, site, c);
                if (a.ChallengeCap != null) r.ChallengeCap = a.ChallengeCap();
            });
            step("定每间房的货", () => RoomGoods.Assign(r, n => new[] { site.Id }, a.Rng));
            ulong alarmSeed = a.Rng.NextU64();
            step("定每间房的警报", () => Alarms.Assign(r, c, new Rng(alarmSeed)));
            if (a.Facts != null) r.Facts = a.Facts(r);
            var depart = new TripCtx(r, c) { Preview = a.Preview, LogTo = a.Log, TryIt = a.TryIt };
            if (a.FactionName != null) depart.FactionName = a.FactionName;
            TripMoments.Depart.Run(depart);
            return r;
        }
    }
}
