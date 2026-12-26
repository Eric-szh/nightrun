#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        internal static void DevFateSeed(ulong seed) { _rng = new Rng(seed); }


        internal static bool DevIsLoot(GameItem item) { return item != null && _loot.Has(item); }


        internal static bool DevSameLot(GameItem a, GameItem b) { return _loot.SameGroup(a, b); }


        internal static bool DevFateGun(GameItem gun, int loaded, int care)
        {
            int at = _carried == null ? -1 : _carried.OptionOf(gun);
            if (at < 0 || !_carried.Options[at].IsGun) return false;
            HeldItem h = _carried.Options[at].Held;
            h.Loaded = Math.Min(loaded, h.Capacity);
            h.Weapon.Care = care;
            return true;
        }


        internal static void DevFateTakeAway(GameItem item, int unitId)
        {
            bool loot = _loot.Has(item);
            if (item.parentInventory != null) item.parentInventory.Expel(item);
            RoomVisit o = _rooms.Old;
            int room = o != null ? o.Id : -1;

            TakenItems.Book.Remove(room, unitId);
            TakenItems.Hold(room, unitId, item, loot);
        }


        internal static void DevFateBarter(GameItem item) { Made(item); _barterHeld.Add(item); }


        internal static void DevFateBig(int room, GameItem item) { RoomGround.BigLeft.Put(room, new[] { item }); }


        internal static void DevFateSeen(bool seen)
        {
            _route.Spotted = seen;
            if (seen) return;
            _trip.HurtAny = false;
            _trip.Incidents.Clear();
        }


        internal static Dictionary<GameItem, string> DevFateHidden()
        {
            var d = new Dictionary<GameItem, string>();
            foreach (KeyValuePair<GameItem, string> kv in DevFateByRoom(RoomGround.Rooms)) if (GroundStashed(kv.Key)) d[kv.Key] = "别的房间地上" + kv.Value;
            foreach (GameItem it in TakenItems.Book.Items()) if (it != null) d[it] = "被夺走";
            foreach (KeyValuePair<GameItem, string> kv in DevFateByRoom(RoomGround.BigLeft)) d[kv.Key] = "留在别的房间（比地面大）" + kv.Value;
            foreach (GameItem it in RoomGround.BigHere) if (it != null) d[it] = "留在这间房（比地面大）";
            foreach (GameItem it in _barterHeld) if (it != null) d[it] = "换来的等着放";

            if (_route != null)
                foreach (RouteNode n in _route.Nodes)
                    if (n.Boxes != null)
                        for (int i = 0; i < n.Boxes.Count; i++)
                            foreach (BoxItem b in n.Boxes[i])
                            {
                                GameItem it = b.Kept as GameItem;
                                if (it != null) d[it] = "留在箱子里#" + n.Id + "-" + i;
                            }
            return d;
        }


        private static List<KeyValuePair<GameItem, string>> DevFateByRoom(RoomStash<GameItem> stash)
        {
            var l = new List<KeyValuePair<GameItem, string>>();
            var seen = new HashSet<GameItem>();
            if (_route != null)
                foreach (RouteNode n in _route.Nodes)
                {
                    if (stash.Count(n.Id) == 0) continue;
                    List<GameItem> here = stash.Take(n.Id);
                    stash.Put(n.Id, here);
                    foreach (GameItem it in here) if (it != null && seen.Add(it)) l.Add(new KeyValuePair<GameItem, string>(it, "#" + n.Id));
                }
            foreach (GameItem it in stash.All()) if (it != null && seen.Add(it)) l.Add(new KeyValuePair<GameItem, string>(it, "#?"));
            return l;
        }


        internal sealed class FateBooks
        {
            public HashSet<GameItem> Owned, Now, Roots, Guns, BodyGuns;
            public Dictionary<GameItem, string> Hidden;
        }

        internal static FateBooks DevFateBooksNow()
        {
            List<HandOption> guns = CarriedGuns();
            return new FateBooks
            {
                Owned = new HashSet<GameItem>(DevSpots.CarriedOwned() ?? new List<GameItem>()),
                Now = DevSpots.CarriedNow() ?? new HashSet<GameItem>(),
                Roots = new HashSet<GameItem>(DevPlRoots()),
                Guns = new HashSet<GameItem>(guns.Select(o => o.Item)),
                BodyGuns = new HashSet<GameItem>(OnBodyGuns(guns).Select(o => o.Item)),
                Hidden = DevFateHidden()
            };
        }


        internal static string DevFateBooks(GameItem it, FateBooks b)
        {
            var s = new List<string>();
            if (DevSpots.OnBody(it)) s.Add("身上");
            if (DevSpots.OnGround(it)) s.Add("地面");
            if (DevSpots.StillHere(it)) s.Add("还在");
            if (DevSpots.InExtraPocket(it)) s.Add("额外口袋");
            if (DevSpots.ComesHome(it)) s.Add("回得来");
            if (DevSpots.BehindLock(it)) s.Add("锁着");
            if (HomeReturn.DevHasSpot(it)) s.Add("记着原处");
            if (b.Owned.Contains(it)) s.Add("带着的");
            if (b.Now.Contains(it)) s.Add("去向账带着的");
            if (b.Roots.Contains(it)) s.Add("倒下要找的");
            if (b.Guns.Contains(it)) s.Add("枪在");
            if (b.BodyGuns.Contains(it)) s.Add("枪在身上");
            if (_loot.Has(it)) s.Add("货");
            if (_carried != null)
            {

                foreach (ItemKind k in _carried.Book.Kinds.OrderBy(x => (int)x)) if (_carried.Book.Of(k).Contains(it)) s.Add("登记" + k);
                foreach (int k in _carried.Book.AmmoKeyList.OrderBy(x => x)) if (_carried.Book.OfRounds(k).Contains(it)) s.Add("登记弹药" + k);
            }
            if (_carried != null && _carried.OptionOf(it) >= 0) s.Add("能拿");
            if (_trip.Pulled.Contains(it)) s.Add("预设");
            if (_trip.Machines.ContainsKey(it)) s.Add("机器");
            if (TakenItems.Book.IsLoot(it)) s.Add("夺的是货");
            if (RoomCapture.Own.Contains(it)) s.Add("夺回的自己的");
            if (_loot.Thefts.Any(x => x.Key == it)) s.Add("偷的");
            if (Keepsake.Is(it)) s.Add("不丢");
            if (GeneralHelper.IsItemOwned(it)) s.Add("归你");
            return s.Count == 0 ? "-" : string.Join("+", s.ToArray());
        }


        internal static string DevFateCounts()
        {
            List<string> weapons;
            int n = DevSpots.CountCarriedWeapons(out weapons);
            weapons.Sort(StringComparer.Ordinal);
            EndItems<GameItem> kit = DevEndItems();
            kit.Do(EndStep.Kit);
            bool own = kit.OwnKit, found = kit.FoundKit;
            var s = new List<string> { "总价 " + Aftermath.CarriedValue(), "武器 " + n + " [" + string.Join("、", weapons.ToArray()) + "]" };
            foreach (string id in new[] { Abilities.CrowbarId, "wire", "wire_spool", Alarms.WireCutterId, Abilities.FlashlightId, GameBridge.XrayScannerId, LiningRepair.FabricId })
                if (HasCarried(id)) s.Add("有 " + id);
            s.Add("手术工具 自己 " + own + " 搜到 " + found);
            s.Add("枪械零件 " + GameBridge.CountCarriedGunParts());
            s.Add("弹壳 " + GameBridge.CountCasings());
            s.Add("织物 [" + string.Join("/", GameBridge.FabricPcts().Select(x => x.ToString()).ToArray()) + "]");
            s.Add("门禁卡 " + string.Join("/", GameBridge.CountKeyCards().Select(x => x.ToString()).ToArray()));
            if (_state != null)
            {
                s.Add("规则物品 " + string.Join("/", _state.Items.Select(x => x.ToString()).ToArray()));
                s.Add("规则备弹 " + string.Join("/", _state.Ammo.Where(x => x.Value != 0).OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value).ToArray()));
            }
            if (_state != null) s.Add("规则备用电池 " + (_state.Cells == null ? "不建" : "[" + string.Join("、", _state.Cells.Select(x => x.ToString() + " 电量 " + x.Energy).ToArray()) + "]"));
            if (_carried != null)
            {

                s.Add("出发时物品 " + string.Join("/", _carried.Book.ItemsAtStart.Select(x => x.ToString()).ToArray()));
                s.Add("出发时备弹 " + string.Join("/", _carried.Book.AmmoAtStart.Where(x => x.Value != 0).OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value).ToArray()));
            }
            s.Add("货 " + _loot.All.Count(x => x != null));
            return string.Join("，", s.ToArray());
        }


        internal static string DevFateLedgers()
        {
            return "预设 " + _trip.Pulled.Count + "，机器 " + _trip.Machines.Count + "，货 " + _loot.All.Count + "，夺走的 " + TakenItems.Book.Count + "，夺的是货 " + TakenItems.Book.LootCount + "，夺回的自己的 " + RoomCapture.Own.Count
                + "，缴获的枪 " + RoomCapture.Guns.Count + "，偷的 " + _loot.Thefts.Count() + "，换来的 " + _barterHeld.Count + "，背包标记 " + _backpackMarked.Count + "，地上存着的 " + RoomGround.Rooms.All().Count
                + "，比地面大的 " + (RoomGround.BigLeft.All().Count + RoomGround.BigHere.Count) + "/枪 " + RoomGround.BigDrops.Count + "，有原处的库存 " + HomeReturn.DevSpotInvs().Count + "，能拿的 " + (_carried != null ? _carried.Options.Count : 0)
                + "，盗窃 " + _loot.Stolen + "/热 " + _loot.Hot
                + (PlayerStore.Instance != null ? "，挎包捡过 " + PlayerStore.Instance.dumpingGroundSatchelFound + "，童包捡过 " + PlayerStore.Instance.dumpingGroundKidsBackpackFound : "");
        }


        internal static void DevFateCare() { GameBridge.WriteCareBack(_end.CareGuns, Cfg); }


        internal static List<HandOption> DevSummaryCareGuns() { return OnBodyGuns(_end.CareGuns); }


        internal static bool DevFateGate(int j)
        {
            if (_move.Amb == null || _route == null || j < 0 || j >= _route.Exits.Count || _route.Exits[j].Room != _move.Amb.A) return false;
            _move.Amb.Gate = j;
            return true;
        }


        internal static string DevFateNums()
        {
            var care = new List<string>();
            foreach (HandOption o in _end.CareGuns)
                care.Add((o.Item != null ? o.Item.identifier : "?") + " " + o.CareAtStart + "→" + (o.Held != null && o.Held.Weapon != null ? o.Held.Weapon.Care : -1));
            care.Sort(StringComparer.Ordinal);
            return "投保 " + _trip.Insured + "，保费 " + _trip.FeePaid + "，搜到 " + _end.Loot + "，放弃丢 " + _end.AbandonLost + "，丢自己的 " + _end.LostGear
                + "，手术工具带回 " + _end.KitKept + "，伤势 +" + _end.WoundPoints + "，撤离点给 " + _end.ExitGoodsGot + "/丢 " + _end.ExitGoodsLost + "，盗窃 " + _loot.Stolen + "/热 " + _loot.Hot
                + "，有人抽成 " + (_end.Cut ?? "无") + "，脱壳 " + _end.Shed + "，要写的保养 [" + string.Join("；", care.ToArray()) + "]";
        }
    }
}
#endif
