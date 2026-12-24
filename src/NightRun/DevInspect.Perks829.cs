#pragma warning disable CS0618
#if !NR_RELEASE
using System.Linq;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private static void AddPerk829Steps()
        {
            _room = "perks829";
            MCheck("p829-defs", "罗宾汉 1 点、旧仇 0 点登记上了", () =>
            {
                StartingPerk a = StartingPerkList.GetModPerk(Perks.RobinHood), b = StartingPerkList.GetModPerk(Perks.Grudge);
                return (a != null && b != null && a.cost == 1 && b.cost == 0 ? "对" : "不对") + "：" + (a != null ? a.cost.ToString() : "无") + "、" + (b != null ? b.cost.ToString() : "无")
                    + "，" + Loc.T("nightrun.perk.robinhood_desc", RunSession.Config.RepRobinGainPct - 100, RunSession.Config.RepRobinCalmPct - 100);
            });
            MCheck("p829-den", "带旧仇去贼窝：路线图上有一间标仇家", () =>
            {
                Take829(); GivePerks(Perks.Grudge);
                if (!GoWith(Sites.DenId, TonightKind.None)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                int id = r.GrudgeNode;
                string tag = id >= 0 ? RouteMap.GrudgeTag(r, r.Nodes[id]) : null;
                return (tag != null ? "对" : "不对") + "：房间 " + id + "，牌子 " + (tag ?? "没有");
            }, 2f);
            _steps.Add(new Step
            {
                Slug = "p829-map", Name = "路线图上的仇家牌子", Look = "仇家那间的卡片上有红字“仇家”，不压别的字、不出界", Pause = 1f,
                Stage = () => true,
                Check = () => RunSession.DevRoute != null && RunSession.DevRoute.GrudgeNode >= 0 ? "对" : "不对：没有路线"
            });
            MCheck("p829-room", "进那间房：仇家拿着枪、已经敌对", () =>
            {
                Route r = RunSession.DevRoute;
                if (r == null || !RunSession.DevEnterAny(r.GrudgeNode)) return "不对：进不去";
                Battle b = RunSession.Current;
                Unit g = b.Units.FirstOrDefault(u => u.Grudge);
                bool ok = g != null && g.Gun != null && g.Mood == Mood.Hostile && BattleView.ScoutName(g).StartsWith(Loc.T("nightrun.perk.grudge_unit"));
                return (ok ? "对" : "不对") + "：" + (g == null ? "没有他" : BattleView.ScoutName(g) + "，" + g.Mood + "，在 " + g.Pos);
            }, 3f);
            MCheck("p829-down", "放倒他：不进声望，枪留下", () =>
            {
                Battle b = RunSession.Current;
                Unit g = b != null ? b.Units.FirstOrDefault(u => u.Grudge) : null;
                if (g == null) return "不对：没有他";
                b.DevKill(g);
                int n = b.Incidents().Count;
                return (g.Down && n == 0 && g.LeavesGun ? "对" : "不对") + "：倒下 " + g.Down + "、声望笔数 " + n + "、枪留下 " + g.LeavesGun;
            }, 1f);
            MCheck("p829-others", "卡特尔也标一间，鼠患没有", () =>
            {
                if (!GoWith(Sites.CartelId, TonightKind.None)) return "不对：" + _why;
                int cartel = RunSession.DevRoute.GrudgeNode;
                if (!GoWith(Sites.RatId, TonightKind.None)) return "不对：" + _why;
                int rat = RunSession.DevRoute.GrudgeNode;
                return (cartel >= 0 && rat == -1 ? "对" : "不对") + "：卡特尔 " + cartel + "、鼠患 " + rat;
            });
            MCheck("p829-robin", "罗宾汉：放倒小偷，下层区加分 ×1.5", () =>
            {
                Take829(); GivePerks(Perks.RobinHood);
                if (!GoWith(Sites.DenId, TonightKind.None)) return "不对：" + _why;
                RouteNode room = RunSession.DevRoute.Nodes.FirstOrDefault(n => !n.Boss && !n.Core && n.Layout != null && n.Kind == RoomKind.Clear)
                    ?? RunSession.DevRoute.Nodes.FirstOrDefault(n => !n.Boss && !n.Core && n.Layout != null && n.Kind != RoomKind.Rest);
                if (room == null || !RunSession.DevEnterAny(room.Id)) return "不对：进不去房间";
                Battle b = RunSession.Current;
                b.DevDownAllEnemies();
                int with = Lower829(b);
                Take829();
                int without = Lower829(b);
                GivePerks(Perks.RobinHood);
                int want = System.Math.Min(Repute.RoundAway(without * 1.5), Repute.RoundAway(RunSession.Config.RepGainCap(Factions.Lower) * 1.5));
                return (without > 0 && with == want ? "对" : "不对") + "：不带 " + without + "、带 " + with + "（应 " + want + "）";
            }, 1f);
            MCheck("p829-clean", "摘掉特质", () => { Take829(); RunSession.DevAbandonRoom(); return !Perks.Has(Perks.RobinHood) && !Perks.Has(Perks.Grudge) ? "对" : "不对"; });
        }

        private static int Lower829(Battle b)
        {
            int v;
            RunSession.RepNow(b).Final.TryGetValue(Factions.Lower, out v);
            return v;
        }

        private static void Take829()
        {
            var list = PlayerStore.Instance.startingPerks;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i] != null && (list[i].id == Perks.RobinHood || list[i].id == Perks.Grudge)) list.RemoveAt(i);
        }
    }
}
#endif
