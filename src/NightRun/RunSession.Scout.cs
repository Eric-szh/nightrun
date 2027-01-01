using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{








    internal static partial class RunSession
    {
        private static string ScoutSeedKey(LocationCard card) { return card.SaveId + ".scout_seed"; }
        private static string ScoutBoxesKey(LocationCard card) { return card.SaveId + ".scout_boxes"; }

        private static string ScoutPrintKey(LocationCard card) { return card.SaveId + ".scout_print"; }


        internal static ulong? ScoutSeedOf(LocationCard card)
        {
            if (card == null) return null;
            ulong? seed = Scouting.ParseSeed(ModHelper.GetModData(NightRunMod.Id, ScoutSeedKey(card), ""));
            string print = seed != null ? SiteApi.PrintOf(card.Id) : null;
            if (print == null || print == ModHelper.GetModData(NightRunMod.Id, ScoutPrintKey(card), "")) return seed;
            ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), "");
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            ProbeLog.Line("[踩点] " + card.Name + " 的内容和踩点时不一样了，当没踩过");
            return null;
        }


        internal static void ScoutForget() { _previewKey = null; }


        private static void SetScoutSeed(LocationCard card)
        {
            ulong seed = Placements.Mix((ulong)DateTime.Now.Ticks, (ulong)card.Id.Length * 0x9E3779B97F4A7C15UL);
            ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), Scouting.SeedText(seed));
            string print = SiteApi.PrintOf(card.Id);
            if (print != null) ModHelper.SetModData(NightRunMod.Id, ScoutPrintKey(card), print);
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _previewKey = null;
            ProbeLog.Line("[踩点] " + card.Name + " 下一趟提前掷好：种子 " + seed);
        }






        private static Route RollTrip(LocationCard card, int alert, List<string> challenge, Rng rng, bool preview)
        {
            return TripBuild.Roll(new TripAsk
            {
                Site = Sites.Find(card.Id), Alert = alert, Picked = challenge, Cfg = Cfg, Rng = rng, Guard = ProbeLog.Try, Log = ProbeLog.Line,
                Perks = r => Perks.Fill(r, card.Id),
                Night = () => { string newsId; return TargetBoard.TonightOf(card, Cfg, out newsId); },
                ChallengeCap = () => ChallengeCapAt(card.Id),
                Preview = preview, Facts = r => FactsNow(card.Id, r.Difficulty), TryIt = MomentTry, FactionName = Aftermath.FactionName,
            });
        }


        private const string JobsKey = "nightrun.jobs";


        private static TripFacts FactsNow(string siteId, RunDifficulty d)
        {
            var f = new TripFacts { Difficulty = d };
            ProbeLog.Try("出发时的声望", () =>
            {
                Action<string, string> rep = (key, vanilla) =>
                {
                    StoreReputation r = StoreReputation.GetStoreReputation(vanilla);
                    if (r != null) f.Rep[key] = r.GetReputation();
                };
                rep(Factions.Lower, StoreReputation.FACTION_LOWER_LEVEL);
                rep(Factions.Upper, StoreReputation.FACTION_UPPER_LEVEL);
                rep(Factions.Security, StoreReputation.FACTION_SECURITY);
                rep(Factions.BlackMarket, StoreReputation.FACTION_BLACK_MARKET);
                rep(Factions.Revolution, StoreReputation.FACTION_REVOLUTION);
                f.BossCleared = BossClearedAt(siteId);
                if (SiteJobs.Any) f.Jobs = ModHelper.GetModData(NightRunMod.Id, JobsKey, "");
                f.Day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            });
            return f;
        }


        private static string[] TablesOf(LocationCard card)
        {
            string[] t = card != null ? card.LootTables : null;
            return t != null && t.Length > 0 ? t : GameBridge.LootTables;
        }


        private static void ScoutBegin(LocationCard card)
        {
            _trip.ScoutSeed = null;
            _trip.ScoutBoxes = null;
            _trip.ScoutPeople = null;
            ulong? seed = ScoutSeedOf(card);
            if (seed == null) return;
            _trip.ScoutSeed = seed;
            _trip.ScoutBoxes = ModHelper.GetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _rng = new Rng(seed.Value);
            ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), "");
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _previewKey = null;
            ProbeLog.Line("[踩点] " + card.Name + " 照踩点时掷好的种子 " + seed.Value + " 出发" + (string.IsNullOrEmpty(_trip.ScoutBoxes) ? "（箱子没预先看过，出发时抽）" : "（箱子照预先看到的放）"));
        }


        private static void ScoutPeopleOnDepart(LocationCard card, int alert, List<string> challenge)
        {
            if (_trip.ScoutSeed == null) return;
            Route copy = RollTrip(card, alert, challenge, new Rng(_trip.ScoutSeed.Value), true);
            _trip.ScoutPeople = PeopleOf(copy, _trip.ScoutSeed.Value);
            foreach (KeyValuePair<int, List<string>> kv in _trip.ScoutPeople)
                ProbeLog.Line("[踩点] #" + kv.Key + " 里的人：" + (kv.Value.Count > 0 ? string.Join("、", kv.Value.ToArray()) : "没有"));
        }





        private static Dictionary<int, List<string>> PeopleOf(Route r, ulong tripSeed)
        {
            var all = new Dictionary<int, List<string>>();
            ProbeLog.Try("认别人 mod 的枪", () => GameBridge.ReadyGuns(Cfg));
            foreach (RouteNode n in r.Nodes)
            {
                if (n.Layout == null || !RoomKinds.Fights(n.Kind)) continue;
                RouteNode node = n;
                var list = new List<string>();
                ProbeLog.Try("踩点：数 #" + n.Id + " 里的人", () =>
                {
                    Battle b = new Battle(RoomEntry.SetupFor(r, node, new NightRun.Rules.Loadout(), false, null, true), Cfg, Scouting.RoomSeed(tripSeed, node.Id), GunBook.Trial(Cfg));
                    foreach (Unit u in b.Units) if (!u.IsAlly) list.Add(BattleView.ScoutName(u));
                });
                all[n.Id] = list;
            }
            return all;
        }


        internal static string Tally(List<string> names)
        {
            var order = new List<string>();
            var count = new Dictionary<string, int>();
            foreach (string s in names)
            {
                int c;
                if (count.TryGetValue(s, out c)) count[s] = c + 1;
                else { count[s] = 1; order.Add(s); }
            }
            var parts = new List<string>();

            foreach (string s in order) parts.Add("<nobr>" + (count[s] > 1 ? Loc.T("nightrun.scout.times", s, count[s]) : s) + "</nobr>");
            return string.Join(Loc.T("nightrun.scout.sep"), parts.ToArray());
        }


        private static string BoxItemName(BoxItem x)
        {
            string name = ItemNameById(x.Id);
            return x.Units > 1 ? Loc.T("nightrun.scout.times", name, x.Units) : name;
        }

        private static readonly Dictionary<string, string> _itemNames = new Dictionary<string, string>();
#if !NR_RELEASE
        internal static void DevForgetItemNames() { _itemNames.Clear(); }
        internal static List<string> DevBoxNames(RouteNode n) { return BoxNames(n); }
#endif





        internal static string ItemNameById(string id)
        {
            string name;
            if (string.IsNullOrEmpty(id)) return "";
            if (_itemNames.TryGetValue(id, out name)) return name;
            name = ModItems.NameOf(id);
            if (name == null)
            {
                string v = GameBridge.VanillaItemName(id);
                if (!string.IsNullOrEmpty(v) && v != id) name = v;
            }
            if (name == null)
                ProbeLog.Try("踩点：取物品名 " + id, () =>
                    GameBridge.ReadTemp(GameBridge.SpawnById(id), id, g =>
                    {
                        string d = g.GetDisplayName();
                        name = !string.IsNullOrEmpty(d) ? d : !string.IsNullOrEmpty(g.name) ? g.name : null;
                    }));
            _itemNames[id] = name ?? id;
            return _itemNames[id];
        }

        private static readonly Dictionary<string, int> _itemPrices = new Dictionary<string, int>();


        internal static int ItemPriceById(string id)
        {
            int price;
            if (_itemPrices.TryGetValue(id, out price)) return price;
            ProbeLog.Try("取物品价 " + id, () => GameBridge.ReadTemp(GameBridge.SpawnById(id), id, g => price = (int)g.GetBaseValue()));
            return _itemPrices[id] = price;
        }


        private static bool Listed(BoxItem x) { return !x.Foreign && !GameBridge.CasingMissing(x.Id); }


        private static List<string> BoxNames(RouteNode n)
        {
            var list = new List<string>();
            if (n.Boxes == null) return list;
            foreach (List<BoxItem> box in n.Boxes) foreach (BoxItem x in box) if (Listed(x)) list.Add(BoxItemName(x));
            return list;
        }

        private static int BoxCount(RouteNode n)
        {
            int k = 0;
            if (n.Boxes != null) foreach (List<BoxItem> box in n.Boxes) k += XrayCount(box, false);
            return k;
        }




        internal static string ScoutCardLine(RouteNode n)
        {
            List<string> people;
            if (_trip.ScoutPeople == null || n == null || n.Done || !_trip.ScoutPeople.TryGetValue(n.Id, out people)) return null;
            return Loc.T("nightrun.scout.card_line", people.Count, BoxCount(n));
        }


        internal static string ScoutCardTip(RouteNode n)
        {
            List<string> people;
            if (_trip.ScoutPeople == null || n == null || n.Done || !_trip.ScoutPeople.TryGetValue(n.Id, out people)) return null;
            List<string> items = BoxNames(n);
            return Loc.T("nightrun.scout.tip_people", people.Count > 0 ? Tally(people) : Loc.T("nightrun.scout.none"))
                + "\n" + Loc.T("nightrun.scout.tip_items", items.Count > 0 ? Tally(items) : Loc.T("nightrun.scout.none"));
        }




        internal sealed class ScoutView
        {
            public int People, Items;

            public readonly List<string> Rooms = new List<string>();
        }

        private static ScoutView _preview;
        private static string _previewKey;





        internal static ScoutView ScoutPreview(LocationCard card, int alert)
        {
            ulong? seed = ScoutSeedOf(card);
            if (seed == null || !card.Open) return null;
            List<string> chal = ChallengeKeysFor(card);
            string newsId;
            TonightKind tonight = TargetBoard.TonightOf(card, Cfg, out newsId);
            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            string key = card.Id + "|" + seed.Value + "|" + alert + "|" + today + "|" + string.Join(",", chal.ToArray()) + "|" + tonight.Key
                + "|" + FactsNow(card.Id, RunDifficulty.Normal).Key();
            if (key == _previewKey) return _preview;
            ScoutView v = null;
            ProbeLog.Try("踩点：预先看这一趟", () =>
            {
                var rng = new Rng(seed.Value);
                Route r = RollTrip(card, alert, chal, rng, true);
                ulong boxSeed = rng.NextU64();
                string stored = ModHelper.GetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
                string site = r.SiteId ?? card.Id;
                LootPlan plan = LootPlan.Preview(new LootJob(r, site, alert, 0, Cfg, () => FillTripLoot(LuckFile.Load(DevInspect.Running || DevAutoTest.Active).BeginTrip(Cfg), site, ReadLuck()), boxSeed, null, stored,
                    () => !LootPlan.BackpackPct(site).Never ? GameBridge.EligibleBackpackFind() : null, () => null, MenluItem.Id, GameBridge.RollOriginalId, null, 0, null, null, null) { Festival = FestivalNow() });
                if (!plan.Restored)
                {
                    if (!string.IsNullOrEmpty(stored)) ProbeLog.Line("!! [踩点] " + card.Name + " 存的箱子和这张图对不上，重新抽");
                    ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), plan.Saved);
                    if (plan.Report.MenluAdded > 0) ProbeLog.Line("[箱子] 核心房目标箱多放了 " + plan.Report.MenluAdded + " 件门路");
                    ProbeLog.Line("[踩点] " + card.Name + " 箱子抽好存下：" + plan.Saved);
                }
                Dictionary<int, List<string>> people = PeopleOf(r, seed.Value);
                v = new ScoutView();
                foreach (RouteNode n in r.Nodes)
                {
                    List<string> who;
                    if (!people.TryGetValue(n.Id, out who)) continue;
                    List<string> items = BoxNames(n);
                    v.People += who.Count;
                    v.Items += items.Count;
                    v.Rooms.Add(Loc.T("nightrun.scout.board_room", KindName(n), who.Count > 0 ? Tally(who) : Loc.T("nightrun.scout.none"), items.Count > 0 ? Tally(items) : Loc.T("nightrun.scout.none")));
                }
            });
            _preview = v;
            _previewKey = key;
            return v;
        }


        internal static bool OnRoute { get { return Active && _route != null; } }

#if !NR_RELEASE

        internal static ulong DevSetScoutSeed(LocationCard card) { SetScoutSeed(card); SetScouted(card, true); return ScoutSeedOf(card).Value; }

        internal static Dictionary<int, List<string>> DevScoutPeople { get { return _trip.ScoutPeople; } }

        internal static string DevBoxesNow
        {
            get
            {

                return System.Text.RegularExpressions.Regex.Replace(LootPlan.BoxText(_route), "(" + System.Text.RegularExpressions.Regex.Escape(GearCase.Id) + "|" + System.Text.RegularExpressions.Regex.Escape(TurretLoot.Shelf) + ")" + @"\*[^,;]*,?", "");
            }
        }

        internal static string DevStoredBoxes(LocationCard card) { return LootPlan.DevBoxesOf(ModHelper.GetModData(NightRunMod.Id, ScoutBoxesKey(card), "")); }

        internal static Dictionary<int, List<string>> DevPeopleNow { get { return _route != null && _trip.ScoutSeed != null ? PeopleOf(_route, _trip.ScoutSeed.Value) : null; } }
#endif
    }
}
