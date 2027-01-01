using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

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


        private static LootPlan Loots
        {
            get { return _trip.LootPlan ?? (_trip.LootPlan = LootPlan.Bare(_route ?? new Route(), LootSite, _alert, Cfg)); }
        }


        private static string LootSite { get { return _route != null && _route.SiteId != null ? _route.SiteId : _location != null ? _location.Id : null; } }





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
            ProbeLog.Try("取原版文本 " + mechKey, () => text = GameText.Mechanic(mechKey));
            if (string.IsNullOrEmpty(text)) { ProbeLog.Line("!! [运气] 原版文本 " + mechKey + " 取不到"); text = mechKey; }
            return text;
        }


        internal static void LuckSavedToast(string text)
        {
            ProbeLog.Line("[运气] 战斗里躲过一次受伤");
            Notify(text, false);
        }


        private static LootTrip FillTripLoot(LootTrip trip, string site, int luck)
        {
            trip.PlayerLuck = luck;
            trip.ValuePct = ModSettings.LootValuePct(site);
            if (trip.ValuePct != 100) ProbeLog.Line("[箱子] 掉落倍率 " + trip.ValuePct + "%（" + Sites.NameOf(site) + "）");
            trip.CountPct = ModSettings.LootCountPct(site);
            if (trip.CountPct != 100) ProbeLog.Line("[箱子] 每箱件数倍率 " + trip.CountPct + "%（" + Sites.NameOf(site) + "）");
            return trip;
        }






        private static void PlanBoxes(LootTrip lucky, bool tonight)
        {
            if (_route == null) return;

            ProbeLog.Try("销毁上一趟箱子里留着的物品", () => LootWindow.DropKept());
            TripFields.Clear(ClearAt.Boxes);
            int luck = ReadLuck();
            if (_state != null) { _state.Luck = luck; _state.LuckSaves = 0; }
            ulong seed = _rng.NextU64();
            ulong? night = tonight ? _rng.NextU64() : (ulong?)null;
            string site = LootSite, stored = _trip.ScoutBoxes, backpack = null;
            _trip.ScoutBoxes = null;
            int? chance = null;
            var job = new LootJob(_route, site, _alert, luck, Cfg, () => FillTripLoot(lucky ?? new LootTrip(), site, luck), seed, night, stored,
                () => backpack = DenBackpack(site, out chance), () => chance, MenluItem.Id, GameBridge.RollOriginalId, GearCase.Id, CaseDropPct, () => !CaseOwned(),
                NightRunMod.Dev ? () => DevAfterBase(site, chance != null) : (Action)null, (name, step) => ProbeLog.Try(name, step)) { TurretRoll = () => !TurretOwned(), Festival = FestivalNow() };
            _trip.LootPlan = LootPlan.Depart(job);
            ProbeLog.Try("写箱子的日志", () => LogPlan(_trip.LootPlan, stored, backpack, luck));
        }


        private static string DenBackpack(string site, out int? chance)
        {
            chance = null;
            if (LootPlan.BackpackPct(site).Never) return null;
            string find = GameBridge.EligibleBackpackFind();

            if (NightRunMod.Dev && DevForceDenSatchel)
            {
                DevForceDenSatchel = false;
                DevForceDenBackpack = false;
                chance = 100;
                ProbeLog.Line("[箱子] 开发开关：这趟贼窝挎包必出，跳过了原版的资格判断（本趟原版资格 = " + (find ?? "无") + "）；开关已用掉");
                return "satchel";
            }
            if (NightRunMod.Dev && DevForceDenBackpack)
            {
                chance = 100;
                DevForceDenBackpack = false;
                ProbeLog.Line("[箱子] 开发开关：这趟贼窝背包按 100% 掷（有资格才出；本趟资格 = " + (find ?? "无，原版说两只都出过了或已拥有") + "）；开关已用掉");
            }
            return find;
        }


        private static void DevAfterBase(string site, bool used)
        {
            if (DevDenSupplies && !LootPlan.BackpackPct(site).Never)
            {
                DevDenSupplies = false;
                used = true;
                DevPlaceDenSupplies();
            }
            if (used) DevPanel.RefreshIfOpen();
        }

        private static void LogPlan(LootPlan plan, string stored, string backpack, int luck)
        {
            LootReport p = plan.Report;
            if (plan.Restored) ProbeLog.Line("[踩点] 箱子照预先看到的放");
            else if (!string.IsNullOrEmpty(stored)) ProbeLog.Line("!! [踩点] 存的箱子和这张图对不上，照常抽");
            if (p.MenluAdded > 0) ProbeLog.Line("[箱子] 核心房目标箱多放了 " + p.MenluAdded + " 件门路");
            if (p.GiftsAdded > 0) ProbeLog.Line("[礼物] 这一趟的箱子里放了 " + p.GiftsAdded + " 只礼物");
            int points = Challenge.RewardBasis(_route, LootSite, Cfg);
            if (points > 0)
                ProbeLog.Line("[挑战] 补给按 " + points + " 点（勾 " + Challenge.Total(_route.Challenge, LootSite, Cfg) + " 点）：照挑战版表抽（" + (points >= Cfg.ChallengeOddityFromPoints ? "有奇物" : "不到 " + Cfg.ChallengeOddityFromPoints + " 点，没有奇物")
                    + "），每箱多抽 " + Challenge.ExtraMean(points, LootSite, Cfg).ToString("0.##") + " 件，这一趟 " + p.ExtraAdded + " 件（箱子放不下的不刷）");
            if (backpack != null)
                foreach (RouteNode n in _route.Nodes)
                    if (n.Boxes != null && n.Boxes.Exists(bx => bx.Exists(e => e.Id == backpack)))
                        ProbeLog.Line("[箱子] 贼窝这趟掷中了背包：" + backpack + "，放在 #" + n.Id + "（核心房目标箱）");
            if (Luck.BadEmptyPct(luck, Cfg) > 0)
                ProbeLog.Line("[运气] 运气 " + luck + "：每个箱子 " + Luck.BadEmptyPct(luck, Cfg) + "% 是空的，清空了 " + p.Emptied + " 个（" + string.Join("、", p.UnluckyBoxes.ToArray()) + "）");
            if (p.BeforeBadLuck != null) ProbeLog.Line("[运气] 清空之前：" + p.BeforeBadLuck);
            if (p.CaseNode >= 0) ProbeLog.Line("[装备箱] 这一趟 #" + p.CaseNode + " 箱子" + p.CaseBox + " 里有一只夜行装备箱");
            if (p.TurretNode >= 0)
            {
                RouteNode at = _route.Nodes.Find(n => n.Boxes != null && n.Boxes.Exists(x => x.Exists(e => e.Id == TurretLoot.Shelf)));
                ProbeLog.Line(at != null ? "[炮塔] 这一趟 #" + at.Id + " 箱子" + at.Boxes.FindIndex(x => x.Exists(e => e.Id == TurretLoot.Shelf)) + " 里有一台炮塔" : "[炮塔] 这一趟掷中了，今晚的情况把那只箱子清空了");
            }
            if (p.TonightText != null)
                ProbeLog.Line("[今晚] 箱子：" + p.TonightText + (p.TonightBoxes.Count > 0 ? "（打开时提示被带走：" + string.Join("、", p.TonightBoxes.ToArray()) + "）" : ""));
            foreach (RouteNode n in _route.Nodes)
            {
                if (n.Boxes == null) continue;
                var parts = new List<string>();
                for (int i = 0; i < n.Boxes.Count; i++)
                    parts.Add("箱子" + i + "：" + string.Join("、", n.Boxes[i].ConvertAll(b => b.Id + "(" + b.Tier + ")").ToArray()));
                ProbeLog.Line("[箱子] 出发时定好（厄运、装备箱、今晚都改过之后）#" + n.Id + " " + string.Join("；", parts.ToArray()));
            }
        }

#if !NR_RELEASE

        internal static List<string> DevRerollBox(int i)
        {
            RouteNode here = OldNode;
            if (here == null || here.Boxes == null || i < 0 || i >= here.Boxes.Count) return null;
            bool marked = BoxLoot.Marks(here.Layout)[i];
            List<BoxItem> got = Loots.Loose(LootSource.DevReroll, new LooseAsk { Node = here, Count = Loots.CountFor(here, marked, _rng), Target = marked }, _rng);
            if (got.Count == 0) return null;
            here.Boxes[i].Clear();
            here.Boxes[i].AddRange(got);
            ProbeLog.Line("[箱子] 开发：重抽 #" + here.Id + " 箱子" + i + "：" + string.Join("、", got.ConvertAll(x => x.Id).ToArray()));
            return got.ConvertAll(x => x.Id);
        }

        internal static LootPlan DevLoots { get { return Loots; } }





        internal static bool DevBoxAdd(int i, string id, int n, out string why)
        {
            RouteNode here = OldNode;
            if (!Active || _battle == null || here == null || here.Boxes == null) { why = "要在有箱子的房间里（战斗中的房间）"; return false; }
            if (i < 0 || i >= here.Boxes.Count) { why = "这间房没有第 " + i + " 个箱子（共 " + here.Boxes.Count + " 个，编号从 0 数）"; return false; }
            if (LootWindow.IsOpen) { why = "箱子窗口开着，先关上再放（关上时会拿格子里的盖掉清单）"; return false; }
            GameItem probe = ModHelper.SpawnItem(id);
            if (probe == null) { why = "生成不了：" + id + "（物品 id 不对或那个 mod 没启用）"; return false; }
            probe.Destroy();
            for (int k = 0; k < n; k++) here.Boxes[i].Add(new BoxItem { Id = id, Tier = 0 });
            ProbeLog.Line("[箱子] 开发：往 #" + here.Id + " 箱子" + i + " 放 " + id + " ×" + n);
            why = "box=" + i + " 现在清单 " + here.Boxes[i].Count + " 件（搜这只箱子时打开）";
            return true;
        }
#endif


        internal static List<BoxItem> DevBoxLeft(int i) { return BoxLoot.Of(OldNode, i); }


        internal static List<string> XrayList(int i)
        {
            if (!HasCarried(GameBridge.XrayScannerId)) return null;
            var left = new List<BoxItem>(BoxLoot.Of(NowNode, i));
            AddLocked(i, left);
            return XrayNames(left);
        }


        internal static int XrayCount(List<BoxItem> left, bool mine)
        {
            int k = 0;
            foreach (BoxItem b in left) if ((mine || !b.Foreign) && !GameBridge.CasingMissing(b.Id)) k++;
            return k;
        }


        internal static List<string> XrayNames(List<BoxItem> left)
        {

            var count = new Dictionary<string, int>();
            var value = new Dictionary<string, int>();
            foreach (BoxItem b in left)
            {
                if (GameBridge.CasingMissing(b.Id)) continue;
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


        private static void SwapLucky(RouteNode here, int containerId)
        {
            Rules.Needs needs = _battle.Hero.Needs;
            if (needs == null || needs.LuckRooms <= 0 || _route == null) return;
            foreach (KeyValuePair<string, string> s in Loots.Swap(here, containerId))
            {
                ProbeLog.Line("[好运] #" + here.Id + " 箱子" + containerId + "：" + s.Key + " 换成了 " + s.Value);
                if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.food.log_swap", ItemNameById(s.Key), ItemNameById(s.Value)));
            }
        }


        private static bool _openRemains;


        private static void OpenBox(int containerId)
        {
            RoomVisit v = _rooms.Now;
            if (_battle == null || v == null) return;
            Container c = containerId >= 0 && containerId < _battle.Containers.Count ? _battle.Containers[containerId] : null;
            if (c == null) return;


            if (LootWindow.IsOpen) LootWindow.Close();
            List<BoxItem> left = BoxLoot.Of(v.Node, containerId);
            string key = v.Id + ":" + containerId;
            _openRemains = c.Remains;
            if (c.Remains && RemainsTrip.Of(_route) != null) RemainsTrip.Of(_route).Opened = true;
            if (_boxes.BoxesOpened.Add(key))
            {
                bool plain = !c.Remains && !c.Locked && !c.Cover;
                if (plain) ProbeLog.Try("好运换货", () => SwapLucky(v.Node, containerId));
                if (plain) Loots.NoteSearched();


                if (left.Count == 0 && Loots.TookByBadLuck(v.Id, containerId)) LuckNotify("mech_scav_bad_luck_empty", true);
                else if (left.Count == 0 && Loots.TookTonight(v.Id, containerId))
                {

                    SiteDef at = _route != null ? Sites.ById(_route.SiteId) : null;
                    string text = Loc.T(at != null ? at.BoxTakenKey : "nightrun.log.box_taken_tonight");
                    ProbeLog.Line("[今晚] 打开稀稀拉拉清空的箱子 " + key + "：" + text);
                    Notify(text, true);
                    if (BattleView.IsOpen) BattleView.LogLine(text);
                }
            }
            ProbeLog.Try("头奖箱", () => NotePrizeBoxOpened(c, left));
            DevLastLoot = left.ConvertAll(b => b.Id);
            var contents = left.ConvertAll(b => b.Clone());
            left.Clear();
            LootWindow.OnForeignPut = OnForeignPut;
            LootWindow.OnForeignTaken = OnForeignTaken;
            LootWindow.OnMade = Made;
            _lootBox = v.Id * 100 + containerId + 1;
            LootWindow.FromHere = it => _loot.FromHere(it, _lootBox) || _loot.WentBack(it);
            LootWindow.Open(containerId, BattleView.BoxKindName(c) ?? Loc.T(c.Remains ? "nightrun.remains.title" : c.Cover ? "nightrun.battle.cover_title" : "nightrun.battle.box_title"), contents, c.Pos,
                (item, tier) => ProbeLog.Try("揭晓一件", () => OnBoxReveal(item, tier)),
                item => ProbeLog.Try("拿走一件", () => OnBoxTaken(item)),
                (box, rest) => ProbeLog.Try("关上箱子", () => OnBoxClosed(v, box, rest)),
                item => ProbeLog.Try("放回一件", () => OnBoxReturned(item)));
        }


        private static void OnBoxReveal(GameItem item, int tier)
        {
            Loots.NoteRevealed(tier);
            GameBridge.HookGift(item);
            HandOption o = GameBridge.RegisterHandLoot(_carried, _state, item, Cfg);
            if (o != null) _carried.Book.CopyToRoom(false);
            if (o != null) ProbeLog.Line("[箱子] " + item.identifier + " 能拿在手上，登记成第 " + (_carried.Options.Count - 1) + " 件");
            NoteMachine(item, LootWindow.Src(item) ?? item.identifier, "箱子");
        }





        private static void NoteMachine(GameItem item, string source, string tag)
        {
            if (!GameBridge.BackpackRefuses(item)) return;
            ProbeLog.Line("[" + tag + "] " + item.identifier + "（" + item.name + "）是机器，背包不收，放地面，回店时送回店里");
            _trip.Machines[item] = source;
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_machine", item.name));
        }







        private static void ReturnMachines()
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || _trip.Machines.Count == 0) { _trip.Machines.Clear(); return; }
            List<string> ids;
            List<GameItem> items = MachinesWithMe(out ids);
            List<string> goHome = Challenge.SendHomeList(ids, false);
            ProbeLog.Line("[回店] 机器奇物：记着 " + _trip.Machines.Count + " 件，还带着 " + items.Count + " 件，" + "送回 " + goHome.Count + " 件");
            for (int i = 0; i < items.Count; i++)
            {
                GameItem it = items[i];
                if (!goHome.Contains(ids[i])) continue;
                GameInventory from = it.parentInventory;
                Fixture held = SendHome.Of(it);
                if (held != null) held.Free();
                string where;
                HomeKind kind = HomeReturn.Send(HomeRoutes.Machine, it, x => x.parentInventory == from, out where);
                ProbeLog.Line("[回店] 机器奇物 " + ids[i] + (kind == HomeKind.Lost ? " 送不回店里（店里放不下）" : " 已送回（" + kind + "）：" + where));
            }
            _trip.Machines.Clear();
        }


        private static List<GameItem> MachinesWithMe(out List<string> ids)
        {
            var carried = new HashSet<GameItem>(ItemPlaces.List(PlaceRules.Machines));
            var items = new List<GameItem>();
            ids = new List<string>();
            foreach (KeyValuePair<GameItem, string> kv in _trip.Machines)
                if (kv.Key != null && (kv.Key.parentInventory != null || GroundStashed(kv.Key)) && carried.Contains(kv.Key)) { items.Add(kv.Key); ids.Add(kv.Value); }
            return items;
        }


        private static void ForgetMachines()
        {
            List<string> ids;
            if (_trip.Machines.Count > 0 && EmporiumEntry.Instance != null) ProbeLog.Line("[回店] 机器奇物：记着 " + _trip.Machines.Count + " 件，还带着 " + MachinesWithMe(out ids).Count + " 件，倒下不送");
            _trip.Machines.Clear();
        }


        private static int _lootBox;


        private static void OnBoxTaken(GameItem item)
        {
            if (item == null) return;

            if (!_loot.Take(item, _lootBox))
            {
                LootWindow.AsMine(item);

                if (!Spent(item)) OnForeignTaken(item);
                return;
            }
            RecMark("拾取");

            if (!_openRemains) MarkBackpackTaken(item);
            var got = new List<GameItem> { item };
            ProbeLog.Try("登记搜到的物品", () => BookIn(got, BookRules.BoxTaken));

            ProbeLog.Try("包里自己的备用电池", () =>
            {

                if (_carried != null && (_carried.Book.CellCameBack() || GameBridge.SelfAndKids(item, "搜到").Exists(x => GameBridge.IsCellItem(x) && !_loot.NotMine(x)))) _carried.Book.Cells(CellRules.OutOfBox);
            });
            RecFlush();
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_take", item.name));
            TellTook(item);
            if (TheftHere) Steal(item);
            SettleInside(LootWindow.BoxTops());
        }


        private static void Steal(GameItem item)
        {
            NoteFitted(item);
            long value = StolenWorth(item);
            int hot = 0;
            ProbeLog.Try("打热度", () => hot = GameBridge.MarkStolen(new List<GameItem> { item }, Cfg.TheftHeatBonus));
            _loot.Stole(item, value, hot);
            ProbeLog.Line("[盗窃] 这一趟拿走的货累计价值 " + _loot.Stolen);
        }


        private static long StolenWorth(GameItem item)
        {
            List<GameItem> kids = GameBridge.Kids(item, "算偷价");
            List<GameItem> off = _loot.NotPart(item, kids, x => GameBridge.Kids(x, "算偷价"));
            foreach (GameItem x in kids) if (_loot.PricedApart(x) && !off.Contains(x)) off.Add(x);
            return GameBridge.BaseValueWithout(item, off);
        }


        private static void NoteFitted(GameItem host)
        {
            if (GameBridge.PricesInside(host)) _loot.NoteFitted(host, _lootBox, x => GameBridge.Kids(x, "原装件"), GameBridge.InsideValue);
        }





        private static void SettleFitted(List<GameItem> tops)
        {
            if (TheftHere) foreach (GameItem top in tops) NoteFitted(top);
            if (!Active || !_loot.AnyFitted) return;
            var back = new HashSet<GameItem>(LootWindow.OwnTops());
            foreach (GameItem top in tops) back.UnionWith(GameBridge.SelfAndKids(top, "原装件"));
            var here = new HashSet<GameItem>();
            foreach (GameItem top in LootWindow.LeftItems()) here.UnionWith(GameBridge.SelfAndKids(top, "原装件"));
            long was = _loot.Stolen;
            _loot.SettleFitted(_lootBox, back, here);
            if (_loot.Stolen != was) ProbeLog.Line("[盗窃] 货里原来装着的拆走、放回：累计价值 " + was + " → " + _loot.Stolen);
        }







        private static void SettleInside(List<GameItem> tops)
        {
            List<GameItem> went = _loot.Inside;
            if (went.Count > 0) InsideOut(went);
            foreach (GameItem top in tops) foreach (GameItem x in GameBridge.Kids(top, "放回箱子")) if (_loot.FromHere(x, _lootBox)) KidBack(x); else LeftInside(x);
            SettleFitted(tops);
        }

        private static void InsideOut(List<GameItem> went)
        {
            var here = new HashSet<GameItem>();
            foreach (GameItem top in LootWindow.LeftItems()) here.UnionWith(GameBridge.SelfAndKids(top, "箱子里的"));
            foreach (GameItem x in went) if (!here.Contains(x)) KidOut(x);
        }


        private static void KidOut(GameItem item)
        {
            bool stolen;
            if (!_loot.ComeOut(item, out stolen) || Spent(item) || !_loot.Take(item)) return;
            if (!_openRemains) MarkBackpackTaken(item);
            if (stolen) Steal(item);
        }


        private static void KidBack(GameItem item)
        {
            _loot.GoInside(item);
            Untake(item);
            ProbeLog.Try("撤销登记", () => BookOut(item, BookRules.BoxBack));
            Unsteal(item);
        }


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
                ProbeLog.Try("看背包带没带回来", () => home = ItemPlaces.ReachesHome(it));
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
            BookOut(item, BookRules.OwnToBox);
            RecFlush();
            ProbeLog.Try("对货里原来装着的", () => SettleFitted(LootWindow.BoxTops()));
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_put", item.name));
        }


        private static void OnForeignTaken(GameItem item)
        {
            if (item == null) return;
            RecMark("从箱子拿回");
            BookIn(new List<GameItem> { item }, BookRules.OwnFromBox);
            RecFlush();
            ProbeLog.Try("对货里原来装着的", () => SettleFitted(LootWindow.BoxTops()));
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_take", item.name));
        }

        private static void OnBoxReturned(GameItem item)
        {
            if (item == null) return;
            RecMark("放回");
            bool was;
            bool undone = _loot.ComeOut(item, out was);
            if (!undone) Untake(item);
            ProbeLog.Try("撤销登记", () => BookOut(item, BookRules.BoxBack));
            RecFlush();
            if (!undone) Unsteal(item);
            SettleInside(LootWindow.BoxTops());
            if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.log.box_return", item.name));
        }


        private static void Untake(GameItem item)
        {
            _loot.Forget(item);
            string bp;
            if (_backpackMarked.TryGetValue(item, out bp))
            {
                _backpackMarked.Remove(item);
                ProbeLog.Try("撤销背包捡过了的标记", () => GameBridge.UnmarkBackpackFound(bp));
                ProbeLog.Line("[箱子] 背包 " + bp + " 放回了箱子，撤掉\"捡过了\"的标记");
            }
        }


        private static void Unsteal(GameItem item)
        {
            Theft t;
            if (_loot.Refund(item, out t))
            {
                ProbeLog.Line("[盗窃] 放回一件：累计价值 " + _loot.Stolen + "，热度件数 " + _loot.Hot);

                if (t.Hot > 0 && StolenHelper.IsStolenItem(item)) ProbeLog.Try("去掉赃物标记", () => StolenHelper.RemoveStolenStatus(item));
            }

            if (_loot.MixedBack(item, _lootBox, out t))
                ProbeLog.Line("[盗窃] 放回的这叠里有并进来的别组几份，一起退：累计价值 " + _loot.Stolen + "，热度件数 " + _loot.Hot);
        }


        private static void OnBoxClosed(RoomVisit v, int box, List<BoxItem> rest)
        {

            ProbeLog.Try("对箱子里包里的货", () => SettleInside(rest.Where(x => !x.Foreign && x.Kept is GameItem).Select(x => (GameItem)x.Kept).ToList()));

            RouteNode n = v.Node;
            bool same = v == _rooms.Now;
            if (n != null && n.Boxes != null && box >= 0 && box < n.Boxes.Count)
            {
                n.Boxes[box].Clear();
                n.Boxes[box].AddRange(rest);
            }
            if (_battle != null && same)
            {
                RecMark(rest.Count == 0 ? "箱子搬空" : "箱子关上");
                _battle.SetEmptied(box, rest.Count == 0);
                RecFlush();
            }
            if (BattleView.IsOpen)
            {
                bool remains = _battle != null && same && box >= 0 && box < _battle.Containers.Count && _battle.Containers[box].Remains;
                bool cover = _battle != null && same && box >= 0 && box < _battle.Containers.Count && _battle.Containers[box].Cover;
                BattleView.LogLine(rest.Count == 0 ? Loc.T(remains ? "nightrun.remains.log_empty" : cover ? "nightrun.log.cover_empty" : "nightrun.log.box_empty")
                    : remains ? Loc.TN("nightrun.remains.log_left", rest.Count, rest.Count)
                    : cover ? Loc.TN("nightrun.log.cover_left", rest.Count, rest.Count) : Loc.TN("nightrun.log.box_left", rest.Count, rest.Count));
                BattleView.DevRedraw();
            }
        }
    }
}
