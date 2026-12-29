using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static void ScoutDropBoxes(LocationCard card)
        {
            if (ScoutSeedOf(card) == null) return;
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _previewKey = null;
            ProbeLog.Line("[踩点] " + card.Name + " 戒备降了，存下的箱子作废");
        }
    }












    internal static class WildCalm
    {
        internal const string Prefix = "nightrun.calm.";

        private static string[] SiteIds { get { return System.Array.ConvertAll(Sites.All, s => s.Id); } }

        private static readonly System.Collections.Generic.HashSet<string> _registered = new System.Collections.Generic.HashSet<string>();

        internal static string UpgradeId(string siteId) { return Prefix + siteId; }

        private static int Today() { return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0; }

        private static int Data(string siteId, string key) { return ModHelper.GetModDataInt(NightRunMod.Id, siteId + key, 0); }


        public static void Register()
        {
            RulesConfig cfg = RunSession.Config;
            foreach (string id in _registered)
            {

                NetworkUpgrade gone = Sites.ById(id) == null ? ModHelper.GetNetworkUpgrade(UpgradeId(id)) : null;
                if (gone != null) gone.hidden = true;
            }
            foreach (string id in SiteIds)
            {
                LocationCard card = TargetBoard.ById(id);
                if (card == null) continue;
                _registered.Add(id);
                ModHelper.AddNetworkUpgrade(
                    NightRunMod.Id,
                    UpgradeId(id),
                    cfg.CalmBaseCost,
                    "nightrun",
                    () => Loc.T("nightrun.calm.title", Sites.NameOf(id)),
                    () => Description(TargetBoard.ById(id)),
                    () => ProbeLog.Try("平息风声：买下", () => Bought(TargetBoard.ById(id))),
                    iconKey: "EVIDENCE_REMOVAL",
                    subtitleLabel: () => Loc.T("nightrun.insure.subtitle"),
                    alreadyBought: () => Loc.T("nightrun.calm.quiet"));
                NetworkUpgrade back = ModHelper.GetNetworkUpgrade(UpgradeId(id));
                if (back != null) back.hidden = false;
            }
            SyncAll();
        }

        public static void SyncAll()
        {
            foreach (string id in SiteIds) Sync(TargetBoard.ById(id));
        }


        public static void Sync(LocationCard card)
        {
            if (card == null) return;
            NetworkUpgrade nu = ModHelper.GetNetworkUpgrade(UpgradeId(card.Id));
            if (nu == null) return;
            RulesConfig cfg = RunSession.Config;
            int today = Today();
            int alert = TargetBoard.ReadAlert(card, cfg);
            bool locked = alert > 0 && Calm.Locked(Data(card.SaveId, ".alert_day"), today);
            nu.cost = Calm.Price(Calm.Steps(Data(card.SaveId, ".calm_n"), Data(card.SaveId, ".calm_day"), today, cfg), locked, cfg);
            nu.cooldownDuration = 0;
            nu.cooldownCurrent = 0;
            nu.isRepeatable = true;
            nu.state = alert > 0 ? 1 : 2;
        }

        private static string Description(LocationCard card)
        {
            if (card == null) return "";
            RulesConfig cfg = RunSession.Config;
            int alert = TargetBoard.ReadAlert(card, cfg);
            string what = Loc.T("nightrun.calm.desc", card.Name);
            if (alert <= 0) return what;
            int lockLeft = Data(card.SaveId, ".alert_day") - Today();
            return what + "\n" + (lockLeft > 0 ? Loc.TN("nightrun.calm.now_locked", lockLeft, alert, lockLeft, cfg.CalmLockedPct - 100) : Loc.T("nightrun.calm.now", alert));
        }


        private static void Bought(LocationCard card)
        {
            if (card == null) return;
            RulesConfig cfg = RunSession.Config;
            int today = Today();
            int before = TargetBoard.ReadAlert(card, cfg);
            if (before > 0)
            {
                int stored, day;
                Calm.Apply(Data(card.SaveId, ".alert"), Data(card.SaveId, ".alert_day"), today, cfg, out stored, out day);
                int steps = Calm.Steps(Data(card.SaveId, ".calm_n"), Data(card.SaveId, ".calm_day"), today, cfg) + 1;
                ModHelper.SetModDataInt(NightRunMod.Id, card.SaveId + ".alert", stored);
                ModHelper.SetModDataInt(NightRunMod.Id, card.SaveId + ".alert_day", day);
                ModHelper.SetModDataInt(NightRunMod.Id, card.SaveId + ".calm_n", steps);
                ModHelper.SetModDataInt(NightRunMod.Id, card.SaveId + ".calm_day", today);
                RunSession.ScoutDropBoxes(card);
                ProbeLog.Line("[平息风声] " + card.Name + " 的戒备 " + before + " → " + TargetBoard.ReadAlert(card, cfg) + "，涨价步数 " + steps + "，记在第 " + today + " 天");
            }
            else ProbeLog.Line("!! [平息风声] " + card.Name + " 戒备本来就是 0，钱已经扣了");
            Sync(card);
            ProbeLog.Flush();
        }
    }
}
