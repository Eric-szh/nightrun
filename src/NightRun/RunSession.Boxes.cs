using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        private static readonly HashSet<string> _boxesOpened = new HashSet<string>();


        internal static bool DevForceDenBackpack;

        internal static bool DevForceDenSatchel;

        internal static bool DevDenSupplies;

        private static void DevPlaceDenSupplies()
        {
            foreach (RouteNode n in _route.Nodes)
            {
                if (n.Boxes == null || n.Boxes.Count == 0) continue;
                SiteLootTable tbl = SiteLoot.For(n.Goods);
                foreach (string id in new[] { "flashbang_grenade", "smoke_grenade", "heavy_pistol_ammo_p" })
                    n.Boxes[0].Add(new BoxItem { Id = id, Tier = tbl != null ? Math.Max(0, tbl.TierOf(id)) : 0 });
                ProbeLog.Line("[箱子] 开发开关：#" + n.Id + " 箱子0 各放了一件闪光弹、烟雾弹、10 毫米穿甲弹（档：按这间房的货表）；开关已用掉");
                return;
            }
            ProbeLog.Line("[箱子] 开发开关：这条路线上没有带箱子的房间，战斗物资没放");
        }


        private static readonly HashSet<string> _boxesUnlucky = new HashSet<string>();





        private static readonly HashSet<string> _boxesTakenTonight = new HashSet<string>();


        private static void ApplyTonightBoxes(ulong tonightSeed)
        {
            _boxesTakenTonight.Clear();
            var before = new List<string>();
            foreach (RouteNode n in _route.Nodes)
                if (n.Boxes != null) for (int i = 0; i < n.Boxes.Count; i++) if (n.Boxes[i].Count > 0) before.Add(n.Id + ":" + i);
            string what = Tonight.ApplyBoxes(_route, new Rng(tonightSeed));
            if (what == null) return;
            foreach (string k in before)
            {
                string[] p = k.Split(':');
                RouteNode n = _route.Nodes.Find(x => x.Id.ToString() == p[0]);
                if (n != null && n.Boxes[int.Parse(p[1])].Count == 0) _boxesTakenTonight.Add(k);
            }
            ProbeLog.Line("[今晚] 箱子：" + what + (_boxesTakenTonight.Count > 0 ? "（打开时提示被带走：" + string.Join("、", new List<string>(_boxesTakenTonight).ToArray()) + "）" : ""));
        }





        private static int ReadLuck()
        {
            PlayerStore store = PlayerStore.Instance;
            if (store == null || store.healthData == null)
            {
                ProbeLog.Line("!! [运气] 读不到原版的运气（" + (store == null ? "没有 PlayerStore" : "没有 healthData") + "），这一趟按 0 算");
                return 0;
            }
            try
            {
                int luck = HealthData.GetLuck();
                ProbeLog.Line("[运气] 出发时的运气 " + luck + "（基础 " + store.healthData.luck + "，液体好运还剩 " + store.healthData.liquidLuckDaysLeft + " 天）");
                return luck;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! [运气] HealthData.GetLuck 出错：" + e.GetType().Name + ": " + e.Message + "，这一趟按 0 算");
                return 0;
            }
        }





        internal static void LuckNotify(string mechKey, bool bad)
        {
            string text = MechText(mechKey);
            ProbeLog.Line("[运气] " + mechKey + "：" + text);
            Notify(text, bad);
            if (BattleView.IsOpen) BattleView.LogLine(text);
        }


        internal static string MechText(string mechKey)
        {
            string text = null;
            ProbeLog.Try("取原版文本 " + mechKey, () => text = LocHelper.GetLocalizedMechanic(mechKey, new object[0]));
            if (string.IsNullOrEmpty(text)) { ProbeLog.Line("!! [运气] 原版文本 " + mechKey + " 取不到"); text = mechKey; }
            return text;
        }


        internal static void LuckSavedToast(string text)
        {
            ProbeLog.Line("[运气] 战斗里躲过一次受伤");
            Notify(text, false);
        }


        private static void FillTripLoot(LootTrip trip, string site, int luck)
        {
            trip.PlayerLuck = luck;
            trip.ValuePct = ModSettings.LootValuePct(site);
            if (trip.ValuePct != 100) ProbeLog.Line("[箱子] 掉落倍率 " + trip.ValuePct + "%（" + Sites.NameOf(site) + "）");
            trip.CountPct = ModSettings.LootCountPct(site);
            if (trip.CountPct != 100) ProbeLog.Line("[箱子] 每箱件数倍率 " + trip.CountPct + "%（" + Sites.NameOf(site) + "）");
        }


        private static void PlanBoxes()
        {
            if (!NRD.DirectorHost.Native)
            {
                PlanBoxesBase();
                return;
            }
            PlanBoxesBase();
            NRD.HiveFormalRun.After(_route, _devRoute, _lootTrip);
        }

        private static void PlanBoxesBase()
        {
            if (_route == null) return;

            ProbeLog.Try("销毁上一趟箱子里留着的物品", () => LootWindow.DropKept());
            _boxesOpened.Clear();
            _boxesUnlucky.Clear();
            _boxesTakenTonight.Clear();
            ResetRemainsTrip();
            _backpackMarked.Clear();
            int luck = ReadLuck();
            if (_state != null) { _state.Luck = luck; _state.LuckSaves = 0; }
            ulong seed = _rng.NextU64();
            _boxSeed = seed;
            ProbeLog.Try("定每个箱子里的东西", () =>
            {
                if (_lootTrip == null) _lootTrip = new LootTrip();

                string site = _route.SiteId ?? (_location != null ? _location.Id : null);
                FillTripLoot(_lootTrip, site, luck);

                string backpack = site == Sites.DenId ? GameBridge.EligibleBackpackFind() : null;

                int? chance = null;


                if (NightRunMod.Dev && DevForceDenSatchel && site == Sites.DenId)
                {
                    DevForceDenSatchel = false;
                    DevForceDenBackpack = false;
                    string real = backpack;
                    backpack = "satchel";
                    chance = 100;
                    ProbeLog.Line("[箱子] 开发开关：这趟贼窝挎包必出，跳过了原版的资格判断（本趟原版资格 = " + (real ?? "无") + "）；开关已用掉");
                }
                else if (NightRunMod.Dev && DevForceDenBackpack && site == Sites.DenId)
                {
                    chance = 100;
                    DevForceDenBackpack = false;
                    ProbeLog.Line("[箱子] 开发开关：这趟贼窝背包按 100% 掷（有资格才出；本趟资格 = " + (backpack ?? "无，原版说两只都出过了或已拥有") + "）；开关已用掉");
                }
                bool devUsed = chance != null;

                string scoutBoxes = _scoutBoxes;
                _scoutBoxes = null;
                if (!string.IsNullOrEmpty(scoutBoxes) && Scouting.Decode(_route, scoutBoxes)) ProbeLog.Line("[踩点] 箱子照预先看到的放");
                else
                {
                    if (!string.IsNullOrEmpty(scoutBoxes)) ProbeLog.Line("!! [踩点] 存的箱子和这张图对不上，照常抽");
                    BoxLoot.Plan(_route, site, _alert, _lootTrip, Cfg, new Rng(seed), GameBridge.RollOriginalId, backpack, chance);
                }
                if (NightRunMod.Dev && DevDenSupplies && site == Sites.DenId)
                {
                    DevDenSupplies = false;
                    devUsed = true;
                    DevPlaceDenSupplies();
                }
                if (devUsed) DevPanel.RefreshIfOpen();

                int chalPts = Challenge.RewardBasis(_route, site, Cfg);
                if (chalPts > 0)
                {
                    int added = Challenge.ApplyBoxes(_route, chalPts, _alert, _lootTrip, new Rng(seed * 0x9E3779B97F4A7C15UL + 0xC4A11E6EUL), Cfg);
                    ProbeLog.Line("[挑战] 补给按 " + chalPts + " 点（勾 " + Challenge.Total(_route.Challenge, site, Cfg) + " 点）：照挑战版表抽（" + (chalPts >= Cfg.ChallengeOddityFromPoints ? "有奇物" : "不到 " + Cfg.ChallengeOddityFromPoints + " 点，没有奇物")
                        + "），每箱多抽 " + Challenge.ExtraMean(chalPts, site, Cfg).ToString("0.##") + " 件，这一趟 " + added + " 件（箱子放不下的不刷）");
                    foreach (RouteNode n in _route.Nodes)
                        if (n.Boxes != null)
                            for (int bi = 0; bi < n.Boxes.Count; bi++)
                                ProbeLog.Line("[箱子] #" + n.Id + " 箱子" + bi + "：" + string.Join(", ", n.Boxes[bi].ConvertAll(x => x.Id).ToArray()));
                }
                if (backpack != null)
                    foreach (RouteNode n in _route.Nodes)
                        if (n.Boxes != null && n.Boxes.Exists(bx => bx.Exists(e => e.Id == backpack)))
                            ProbeLog.Line("[箱子] 贼窝这趟掷中了背包：" + backpack + "，放在 #" + n.Id + "（核心房目标箱）");


                _lootTrip.Searched = 0;
                _lootTrip.SawHot = false;

                if (Luck.BadEmptyPct(luck, Cfg) > 0)
                {
                    var before = new List<string>();
                    foreach (RouteNode n in _route.Nodes)
                        if (n.Boxes != null) for (int i = 0; i < n.Boxes.Count; i++) if (n.Boxes[i].Count > 0) before.Add(n.Id + ":" + i);
                    int emptied = Luck.EmptyBoxes(_route, luck, new Rng(seed ^ 0x9E3779B97F4A7C15UL), Cfg);
                    foreach (string k in before)
                    {
                        string[] p = k.Split(':');
                        RouteNode n = _route.Nodes.Find(x => x.Id.ToString() == p[0]);
                        if (n != null && n.Boxes[int.Parse(p[1])].Count == 0) _boxesUnlucky.Add(k);
                    }
                    ProbeLog.Line("[运气] 运气 " + luck + "：每个箱子 " + Luck.BadEmptyPct(luck, Cfg) + "% 是空的，清空了 " + emptied + " 个（" + string.Join("、", new List<string>(_boxesUnlucky).ToArray()) + "）");
                }
                UpperSecurity.ResetCabinet(_route);
                ProbeLog.Try("装备箱掉落", () => PlanCaseDrop());
                foreach (RouteNode n in _route.Nodes)
                {
                    if (n.Boxes == null) continue;
                    var parts = new List<string>();
                    for (int i = 0; i < n.Boxes.Count; i++)
                        parts.Add("箱子" + i + "：" + string.Join("、", n.Boxes[i].ConvertAll(b => b.Id + "(" + b.Tier + ")").ToArray()));
                    ProbeLog.Line("[箱子] #" + n.Id + " " + string.Join("；", parts.ToArray()));
                }
            });
        }





        internal static List<string> DevRerollBox(int i)
        {
            if (_node == null || _node.Boxes == null || i < 0 || i >= _node.Boxes.Count) return null;
            SiteLootTable site = SiteLoot.ForRun(_node.Goods, Challenge.RewardBasis(_route, _route != null ? _route.SiteId : null, Cfg), Cfg);
            if (site == null) return null;
            if (_lootTrip == null) _lootTrip = new LootTrip();
            bool marked = BoxLoot.Marks(_node.Layout)[i];
            int count = Cfg.LootPerBox(_route != null && _route.SiteId != null ? _route.SiteId : _location != null ? _location.Id : null, marked, _node.Core);
            List<string> ids = SiteLoot.Roll(site, count, _alert, _lootTrip, marked && _node.Core, _rng, Cfg);
            _node.Boxes[i].Clear();
            foreach (string id in ids) _node.Boxes[i].Add(new BoxItem { Id = id, Tier = Math.Max(0, site.TierOf(id)) });
            ProbeLog.Line("[箱子] 开发：重抽 #" + _node.Id + " 箱子" + i + "：" + string.Join("、", ids.ToArray()));
            return ids;
        }

#if !NR_RELEASE




        internal static bool DevBoxAdd(int i, string id, int n, out string why)
        {
            if (!Active || _battle == null || _node == null || _node.Boxes == null) { why = "要在有箱子的房间里（战斗中的房间）"; return false; }
            if (i < 0 || i >= _node.Boxes.Count) { why = "这间房没有第 " + i + " 个箱子（共 " + _node.Boxes.Count + " 个，编号从 0 数）"; return false; }
            if (LootWindow.IsOpen) { why = "箱子窗口开着，先关上再放（关上时会拿格子里的盖掉清单）"; return false; }
            GameItem probe = ModHelper.SpawnItem(id);
            if (probe == null) { why = "生成不了：" + id + "（物品 id 不对或那个 mod 没启用）"; return false; }
            probe.Destroy();
            for (int k = 0; k < n; k++) _node.Boxes[i].Add(new BoxItem { Id = id, Tier = 0 });
            ProbeLog.Line("[箱子] 开发：往 #" + _node.Id + " 箱子" + i + " 放 " + id + " ×" + n);
            why = "box=" + i + " 现在清单 " + _node.Boxes[i].Count + " 件（搜这只箱子时打开）";
            return true;
        }
#endif


        internal static List<BoxItem> DevBoxLeft(int i) { return BoxLoot.Of(_node, i); }


        internal static List<string> XrayList(int i)
        {
            if (!HasCarried(GameBridge.XrayScannerId)) return null;
            List<BoxItem> left = BoxLoot.Of(_node, i);

            var count = new Dictionary<string, int>();
            var value = new Dictionary<string, int>();
            foreach (BoxItem b in left)
            {
                KeyValuePair<string, int> info = GameBridge.ItemInfo(b.Id);
                int n;
                count.TryGetValue(info.Key, out n);
                count[info.Key] = n + Math.Max(1, b.Units);
                value[info.Key] = info.Value;
            }
            var names = new List<string>(count.Keys);
            names.Sort((a, b) => value[b].CompareTo(value[a]));
            return names.ConvertAll(k => k + (count[k] > 1 ? "×" + count[k] : ""));
        }


        private static ulong _boxSeed;


        private static void SwapLucky(List<BoxItem> box, int containerId)
        {
            Rules.Needs needs = _battle.Player.Needs;
            if (needs == null || needs.LuckRooms <= 0 || _route == null) return;
            string site = _route.SiteId ?? (_location != null ? _location.Id : null);
            SiteLootTable table = SiteLoot.ForRun(_node.Goods, Challenge.RewardBasis(_route, site, Cfg), Cfg);
            var rng = new Rng((_boxSeed ^ 0x6C75636B79UL) + (ulong)(_node.Id * 64 + containerId) * 0x9E3779B97F4A7C15UL);
            foreach (KeyValuePair<string, string> s in SiteLoot.LuckSwap(box, table, rng, _lootTrip, Cfg))
            {
                ProbeLog.Line("[好运] #" + _node.Id + " 箱子" + containerId + "：" + s.Key + " 换成了 " + s.Value);
                if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.food.log_swap", ItemNameById(s.Key), ItemNameById(s.Value)));
            }
        }


        private static bool _openRemains;


        private static void OpenBox(int containerId)
        {
            if (!NRD.DirectorHost.Native)
            {
                OpenBoxBase(containerId);
                return;
            }
            NRD.HiveLoot.Table hiveBoxScopeState = default;
            try
            {
                NRD.HiveBoxScope.Before(_route, _node, _battle, _abandonedRun, _devRoute, containerId, out hiveBoxScopeState);
                OpenBoxBase(containerId);
            }
            finally
            {
                NRD.HiveBoxScope.Restore(hiveBoxScopeState);
            }
        }

        private static void OpenBoxBase(int containerId)
        {
            if (_battle == null || _node == null) return;
            Container c = containerId >= 0 && containerId < _battle.Containers.Count ? _battle.Containers[containerId] : null;
            if (c == null) return;


            if (LootWindow.IsOpen) LootWindow.Close();
            List<BoxItem> left = BoxLoot.Of(_node, containerId);
            string key = _node.Id + ":" + containerId;
            _openRemains = c.Remains;
            if (c.Remains) _remainsOpened = true;
            if (_boxesOpened.Add(key))
            {
                if (!c.Remains) ProbeLog.Try("好运换货", () => SwapLucky(left, containerId));
                if (_lootTrip != null && !c.Remains) _lootTrip.Searched++;



                if (_boxesUnlucky.Contains(key) && left.Count == 0) LuckNotify("mech_scav_bad_luck_empty", true);
                else if (_boxesTakenTonight.Contains(key) && left.Count == 0)
                {

                    string text = Loc.T(_route != null && _route.SiteId == Sites.RatId ? "nightrun.log.box_taken_tonight_rat" : "nightrun.log.box_taken_tonight");
                    ProbeLog.Line("[今晚] 打开稀稀拉拉清空的箱子 " + key + "：" + text);
                    Notify(text, true);
                    if (BattleView.IsOpen) BattleView.LogLine(text);
                }
            }
            ProbeLog.Try("头奖箱", () => NotePrizeBoxOpened(c, left));
            DevLastLoot = left.ConvertAll(b => b.Id);
            var contents = left.ConvertAll(b => b.Clone());
            left.Clear();
            Node boxNode = new Node(_node);
            LootWindow.OnForeignPut = OnForeignPut;
            LootWindow.OnForeignTaken = OnForeignTaken;
            LootWindow.Open(containerId, BattleView.BoxKindName(c) ?? Loc.T(c.Remains ? "nightrun.remains.title" : "nightrun.battle.box_title"), contents, c.Pos,
                (item, tier) => ProbeLog.Try("揭晓一件", () => OnBoxReveal(item, tier)),
                item => ProbeLog.Try("拿走一件", () => OnBoxTaken(item)),
                (box, rest) => ProbeLog.Try("关上箱子", () => OnBoxClosed(boxNode.N, box, rest)),
                item => ProbeLog.Try("放回一件", () => OnBoxReturned(item)));
        }


        private sealed class Node { public readonly RouteNode N; public Node(RouteNode n) { N = n; } }


        private static void OnBoxReveal(GameItem item, int tier)
        {
            if (tier >= (int)LootTier.Hot && _lootTrip != null) _lootTrip.SawHot = true;
            HandOption o = GameBridge.RegisterHandLoot(_carried, _state, item, Cfg);
            if (o != null && Fighting) SyncCellsToBattle();
            if (o != null) ProbeLog.Line("[箱子] " + item.identifier + " 能拿在手上，登记成第 " + (_carried.Options.Count - 1) + " 件");

            if (GameBridge.BackpackRefuses(item))
            {
                ProbeLog.Line("[箱子] " + item.identifier + "（" + item.name + "）是机器，背包不收，放地面，回店时送回店里");
                _machines[item] = LootWindow.Src(item) ?? item.identifier;
                if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_machine", item.name));
            }
        }


        private static readonly Dictionary<GameItem, string> _machines = new Dictionary<GameItem, string>();







        internal static void ReturnMachines(bool down)
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || _machines.Count == 0) { _machines.Clear(); return; }
            HashSet<GameItem> carried = HomeReturn.CarriedNow();

            carried.UnionWith(GroundStashedAll());
            var items = new List<GameItem>();
            var ids = new List<string>();
            foreach (KeyValuePair<GameItem, string> kv in _machines)
                if (kv.Key != null && (kv.Key.parentInventory != null || GroundStashed(kv.Key)) && carried.Contains(kv.Key)) { items.Add(kv.Key); ids.Add(kv.Value); }
            List<string> goHome = Challenge.SendHomeList(ids, down);
            ProbeLog.Line("[回店] 机器奇物：记着 " + _machines.Count + " 件，还带着 " + items.Count + " 件，" + (down ? "倒下不送" : "送回 " + goHome.Count + " 件"));
            for (int i = 0; i < items.Count && !down; i++)
            {
                GameItem it = items[i];
                if (!goHome.Contains(ids[i])) continue;
                GameInventory from = it.parentInventory;
                Func<GameItem, bool> stillOut = x => x.parentInventory == from;
                string name = HomeReturn.NameOf(it), where;
                HomeReturn.Kind kind = HomeReturn.SendToStore(it, stillOut, true, out where);
                HomeReturn.NoteName(name, kind, where);
                ProbeLog.Line("[回店] 机器奇物 " + ids[i] + (kind == HomeReturn.Kind.Lost ? " 送不回店里（店里放不下）" : " 已送回（" + kind + "）：" + where));
            }
            _machines.Clear();
        }


        private static void OnBoxTaken(GameItem item)
        {
            if (item == null) return;
            RecMark("拾取");
            _loot.Add(item);

            if (!_openRemains) MarkBackpackTaken(item);
            var got = new List<GameItem> { item };
            ProbeLog.Try("登记搜到的物品", () => RegisterFound(got));
            RecFlush();
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_take", item.name));
            bool theft = _battle != null && _battle.Private && _location != null && _location.Owner != null;
            if (!theft) return;
            long value = (long)item.GetBaseValue();
            _stolenValue += value;
            ProbeLog.Line("[盗窃] 这一趟拿走的货累计价值 " + _stolenValue);
            int hot = 0;
            ProbeLog.Try("打热度", () => hot = GameBridge.MarkStolen(got, Cfg.TheftHeatBonus));
            _hotCount += hot;
            _boxTheft[item] = new KeyValuePair<long, int>(value, hot);
        }


        private static readonly Dictionary<GameItem, KeyValuePair<long, int>> _boxTheft = new Dictionary<GameItem, KeyValuePair<long, int>>();


        private static readonly Dictionary<GameItem, string> _backpackMarked = new Dictionary<GameItem, string>();


        private static void MarkBackpackTaken(GameItem item)
        {
            string marked = null;
            ProbeLog.Try("标背包捡过了", () => marked = GameBridge.MarkBackpackFound(item));
            if (marked != null) { _backpackMarked[item] = marked; ProbeLog.Line("[箱子] 背包 " + marked + " 拿走了，标上原版的\"垃圾场捡过了\""); }
        }








        public static void SettleBackpackMarks()
        {
            if (_backpackMarked.Count == 0) return;
            foreach (KeyValuePair<GameItem, string> kv in _backpackMarked)
            {
                bool home = false;
                GameItem it = kv.Key;
                ProbeLog.Try("看背包带没带回来", () => home = GameBridge.ComesHome(it));
                if (home) { ProbeLog.Line("[回店] 背包 " + kv.Value + " 带回来了，\"捡过了\"的标记留着"); continue; }
                string id = kv.Value;
                ProbeLog.Try("撤销背包捡过了的标记", () => GameBridge.UnmarkBackpackFound(id));
                ProbeLog.Line("[回店] 背包 " + id + " 没带回来（倒下丢了或留在地面），撤掉\"捡过了\"的标记，之后照常能出");
            }
            _backpackMarked.Clear();
        }









        private static void OnForeignPut(GameItem item)
        {
            if (item == null || _carried == null) return;
            RecMark("放进箱子");
            var all = GameBridge.SelfAndKids(item, "放进箱子");
            Battle b = _battle;
            bool cells = false;
            foreach (GameItem x in all)
            {
                if (x == null) continue;
                if (GameBridge.IsCellItem(x)) cells = true;
                GameBridge.UnregisterFound(_carried, x,
                    (kind, n) =>
                    {
                        if (_state != null) _state.Items[(int)kind] = Math.Max(0, _state.Items[(int)kind] - n);
                        if (b != null) b.Player.Items[(int)kind] = Math.Max(0, b.Player.Items[(int)kind] - n);
                    },
                    (key, n) =>
                    {
                        if (_state != null) AddAmmo(_state.Ammo, key, -n);
                        if (b != null) AddAmmo(b.Player.Ammo, key, -n);
                    },
                    "放进箱子");
            }
            if (cells && _state != null) { GameBridge.RefreshCells(_carried, _state, "电池放进箱子"); if (Fighting) SyncCellsToBattle(); }
            RecFlush();
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_put", item.name));
        }


        private static void OnForeignTaken(GameItem item)
        {
            if (item == null) return;
            RecMark("从箱子拿回");
            var all = GameBridge.SelfAndKids(item, "从箱子拿回");
            RegisterFound(all);
            bool cells = false;
            foreach (GameItem x in all) if (x != null && GameBridge.IsCellItem(x)) cells = true;
            if (cells && _carried != null && _state != null) { GameBridge.RefreshCells(_carried, _state, "电池从箱子拿回"); if (Fighting) SyncCellsToBattle(); }
            RecFlush();
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_take", item.name));
        }

        private static void OnBoxReturned(GameItem item)
        {
            if (item == null) return;
            RecMark("放回");
            _loot.Remove(item);
            string bp;
            if (_backpackMarked.TryGetValue(item, out bp))
            {
                _backpackMarked.Remove(item);
                ProbeLog.Try("撤销背包捡过了的标记", () => GameBridge.UnmarkBackpackFound(bp));
                ProbeLog.Line("[箱子] 背包 " + bp + " 放回了箱子，撤掉\"捡过了\"的标记");
            }
            ProbeLog.Try("撤销登记", () => GameBridge.UnregisterFound(_carried, item,
                (kind, n) =>
                {
                    if (_state != null) _state.Items[(int)kind] = Math.Max(0, _state.Items[(int)kind] - n);
                    if (_battle != null) _battle.Player.Items[(int)kind] = Math.Max(0, _battle.Player.Items[(int)kind] - n);
                },
                (key, n) =>
                {
                    if (_state != null) AddAmmo(_state.Ammo, key, -n);
                    if (_battle != null) AddAmmo(_battle.Player.Ammo, key, -n);
                }));
            RecFlush();
            KeyValuePair<long, int> t;
            if (_boxTheft.TryGetValue(item, out t))
            {
                _boxTheft.Remove(item);
                _stolenValue = Math.Max(0, _stolenValue - t.Key);
                _hotCount = Math.Max(0, _hotCount - t.Value);
                ProbeLog.Line("[盗窃] 放回一件：累计价值 " + _stolenValue + "，热度件数 " + _hotCount);

                if (t.Value > 0) ProbeLog.Try("去掉赃物标记", () => StolenHelper.RemoveStolenStatus(item));
            }
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_return", item.name));
        }


        private static void OnBoxClosed(RouteNode n, int box, List<BoxItem> rest)
        {
            if (n != null && n.Boxes != null && box >= 0 && box < n.Boxes.Count)
            {
                n.Boxes[box].Clear();
                n.Boxes[box].AddRange(rest);
            }
            if (_battle != null && n == _node)
            {
                RecMark(rest.Count == 0 ? "箱子搬空" : "箱子关上");
                _battle.SetEmptied(box, rest.Count == 0);
                RecFlush();
            }
            if (BattleView.IsOpen)
            {
                bool remains = _battle != null && n == _node && box >= 0 && box < _battle.Containers.Count && _battle.Containers[box].Remains;
                BattleView.LogLine(rest.Count == 0 ? Loc.T(remains ? "nightrun.remains.log_empty" : "nightrun.log.box_empty")
                    : remains ? Loc.TN("nightrun.remains.log_left", rest.Count, rest.Count) : Loc.TN("nightrun.log.box_left", rest.Count, rest.Count));
                BattleView.DevRedraw();
            }
        }
    }
}
