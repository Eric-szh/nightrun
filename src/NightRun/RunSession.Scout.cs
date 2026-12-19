using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{








    internal static partial class RunSession
    {

        private static ulong? _scoutSeed;

        private static string _scoutBoxes;

        private static Dictionary<int, List<string>> _scoutPeople;

        private static string ScoutSeedKey(LocationCard card) { return card.Id + ".scout_seed"; }
        private static string ScoutBoxesKey(LocationCard card) { return card.Id + ".scout_boxes"; }


        internal static ulong? ScoutSeedOf(LocationCard card)
        {
            if (card == null) return null;
            return Scouting.ParseSeed(ModHelper.GetModData(NightRunMod.Id, ScoutSeedKey(card), ""));
        }


        private static void SetScoutSeed(LocationCard card)
        {
            ulong seed = Placements.Mix((ulong)DateTime.Now.Ticks, (ulong)card.Id.Length * 0x9E3779B97F4A7C15UL);
            ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), Scouting.SeedText(seed));
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _previewKey = null;
            ProbeLog.Line("[踩点] " + card.Name + " 下一趟提前掷好：种子 " + seed);
        }





        private static Route RollTrip(LocationCard card, int alert, List<string> challenge, Rng rng)
        {
            SiteDef site = Sites.ById(card.Id);
            Route r = Sites.GenerateNet(site, rng, alert, Cfg);
            ProbeLog.Try("开局特质", () => Perks.Fill(r, site.Id));

            ProbeLog.Try("按预算生成房间", () =>
            {
                RoomBudget.Assign(r, Challenge.DifficultyOf(Challenge.Effective(challenge, site.Id)), Cfg);
                foreach (RouteNode n in r.Nodes)
                    if (n.Budget != null)
                        ProbeLog.Line((n.Budget.Fallback ? "[预算] budget_fallback " : "[预算] ") + "房间 " + n.Id + "：预算 " + n.Budget.Budget.ToString("0.0") + "，难度 " + n.Budget.Cost.ToString("0.0")
                            + "，" + n.Budget.People + " 人（拿枪 " + n.Budget.Guns + "），第 " + n.Budget.Tries + " 次" + (n.Budget.Fallback ? "，退回手摆：" + n.Budget.Why : ""));
            });

            ProbeLog.Try("今晚的特殊情况", () =>
            {
                string newsId;
                Tonight.Apply(r, TargetBoard.TonightOf(card, Cfg, out newsId), site, Cfg);

                Challenge.Apply(r, challenge, site, Cfg);
                r.ChallengeCap = ChallengeCapAt(card.Id);
            });
            ProbeLog.Try("定每间房的货", () => RoomGoods.Assign(r, n => TablesOf(card), rng));
            ulong alarmSeed = rng.NextU64();
            ProbeLog.Try("定每间房的警报", () => Alarms.Assign(r, Cfg, new Rng(alarmSeed)));
            return r;
        }


        private static string[] TablesOf(LocationCard card)
        {
            string[] t = card != null ? card.LootTables : null;
            return t != null && t.Length > 0 ? t : GameBridge.LootTables;
        }


        private static void ScoutBegin(LocationCard card)
        {
            _scoutSeed = null;
            _scoutBoxes = null;
            _scoutPeople = null;
            ulong? seed = ScoutSeedOf(card);
            if (seed == null) return;
            _scoutSeed = seed;
            _scoutBoxes = ModHelper.GetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _rng = new Rng(seed.Value);
            ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), "");
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _previewKey = null;
            ProbeLog.Line("[踩点] " + card.Name + " 照踩点时掷好的种子 " + seed.Value + " 出发" + (string.IsNullOrEmpty(_scoutBoxes) ? "（箱子没预先看过，出发时抽）" : "（箱子照预先看到的放）"));
        }


        private static void ScoutPeopleOnDepart(LocationCard card, int alert, List<string> challenge)
        {
            if (_scoutSeed == null) return;
            Route copy = RollTrip(card, alert, challenge, new Rng(_scoutSeed.Value));
            _scoutPeople = PeopleOf(copy, _scoutSeed.Value);
            foreach (KeyValuePair<int, List<string>> kv in _scoutPeople)
                ProbeLog.Line("[踩点] #" + kv.Key + " 里的人：" + (kv.Value.Count > 0 ? string.Join("、", kv.Value.ToArray()) : "没有"));
        }





        private static Dictionary<int, List<string>> PeopleOf(Route r, ulong tripSeed)
        {
            var all = new Dictionary<int, List<string>>();
            ProbeLog.Try("认别人 mod 的枪", () => GameBridge.EnsureForeignGuns(Cfg));
            foreach (RouteNode n in r.Nodes)
            {
                if (n.Layout == null || n.Kind == RoomKind.Rest) continue;
                RouteNode node = n;
                var list = new List<string>();
                ProbeLog.Try("踩点：数 #" + n.Id + " 里的人", () =>
                {
                    Battle b = new Battle(RoomSetupFor(r, node, new NightRun.Rules.Loadout(), false), Cfg, Scouting.RoomSeed(tripSeed, node.Id));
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





        private static string ItemNameById(string id)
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
                {
                    GameItem g = GameBridge.SpawnById(id);
                    if (g == null) return;
                    try { string d = g.GetDisplayName(); name = !string.IsNullOrEmpty(d) ? d : !string.IsNullOrEmpty(g.name) ? g.name : null; }
                    finally { try { g.Destroy(); } catch (Exception e) { ProbeLog.Line("!! 销毁临时 " + id + " 出错：" + e.Message); } }
                });
            _itemNames[id] = name ?? id;
            return _itemNames[id];
        }


        private static List<string> BoxNames(RouteNode n)
        {
            var list = new List<string>();
            if (n.Boxes == null) return list;
            foreach (List<BoxItem> box in n.Boxes) foreach (BoxItem x in box) if (!x.Foreign) list.Add(BoxItemName(x));
            return list;
        }

        private static int BoxCount(RouteNode n)
        {
            int k = 0;
            if (n.Boxes != null) foreach (List<BoxItem> box in n.Boxes) foreach (BoxItem x in box) if (!x.Foreign) k++;
            return k;
        }




        internal static bool ScoutTrip { get { return _scoutPeople != null; } }


        internal static string ScoutCardLine(RouteNode n)
        {
            List<string> people;
            if (_scoutPeople == null || n == null || n.Done || !_scoutPeople.TryGetValue(n.Id, out people)) return null;
            return Loc.T("nightrun.scout.card_line", people.Count, BoxCount(n));
        }


        internal static string ScoutCardTip(RouteNode n)
        {
            List<string> people;
            if (_scoutPeople == null || n == null || n.Done || !_scoutPeople.TryGetValue(n.Id, out people)) return null;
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
            string key = card.Id + "|" + seed.Value + "|" + alert + "|" + today + "|" + string.Join(",", chal.ToArray()) + "|" + Tonight.KeyOf(tonight);
            if (key == _previewKey) return _preview;
            ScoutView v = null;
            ProbeLog.Try("踩点：预先看这一趟", () =>
            {
                var rng = new Rng(seed.Value);
                Route r = RollTrip(card, alert, chal, rng);
                ulong boxSeed = rng.NextU64();
                string stored = ModHelper.GetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
                if (!Scouting.Decode(r, stored))
                {
                    if (!string.IsNullOrEmpty(stored)) ProbeLog.Line("!! [踩点] " + card.Name + " 存的箱子和这张图对不上，重新抽");
                    string site = r.SiteId ?? card.Id;
                    LootTrip trip = LuckFile.Load(DevInspect.Running || DevAutoTest.Active).BeginTrip(Cfg);
                    FillTripLoot(trip, site, ReadLuck());
                    BoxLoot.Plan(r, site, alert, trip, Cfg, new Rng(boxSeed), GameBridge.RollOriginalId, site == Sites.DenId ? GameBridge.EligibleBackpackFind() : null);
                    AddMenluBoxes(r, boxSeed);
                    ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), Scouting.Encode(r));
                    ProbeLog.Line("[踩点] " + card.Name + " 箱子抽好存下：" + Scouting.Encode(r));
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

#if !NR_RELEASE

        internal static ulong DevSetScoutSeed(LocationCard card) { SetScoutSeed(card); SetScouted(card, true); return ScoutSeedOf(card).Value; }

        internal static Dictionary<int, List<string>> DevScoutPeople { get { return _scoutPeople; } }

        internal static string DevBoxesNow
        {
            get
            {

                return System.Text.RegularExpressions.Regex.Replace(Scouting.Encode(_route), System.Text.RegularExpressions.Regex.Escape(GearCase.Id) + @"\*[^,;]*,?", "");
            }
        }

        internal static string DevStoredBoxes(LocationCard card) { return ModHelper.GetModData(NightRunMod.Id, ScoutBoxesKey(card), ""); }

        internal static Dictionary<int, List<string>> DevPeopleNow { get { return _route != null && _scoutSeed != null ? PeopleOf(_route, _scoutSeed.Value) : null; } }
#endif
    }
}
