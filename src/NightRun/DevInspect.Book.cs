#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static RouteNode _bkPriv, _bkB, _bkC;
        private static int _bkRows;
        private static bool _bkStacking;
        private static long _bkStolenBefore, _bkPourGain;
        private static int _bkBoxId, _bkMineUnits, _bkBoxUnits;

        private static readonly List<GameItem> _bkOther = new List<GameItem>();

        private static void BkLine(string s) { ProbeLog.Line("[账快照] " + Clean2(s)); _bkRows++; }

        private static string BkName(GameItem it)
        {
            if (it == null) return "空";
            string n = null;
            foreach (KeyValuePair<string, GameItem> kv in _ft) if (kv.Value == it) { n = kv.Key; break; }
            if (n == null)
            {
                if (!_bkOther.Contains(it)) _bkOther.Add(it);
                n = "别的" + _bkOther.IndexOf(it) + ":" + it.identifier;
            }
            if (FtDead(it)) return n + "(没了)";
            if (GameBridge.IsCellItem(it)) return n + "(电" + GameBridge.ChargeOf(it, RunSession.DevCfg).Energy + ")";
            int key;
            return n + "(" + it.unitCount + (GameBridge.AmmoKeyOf(it, out key) ? "/" + GameBridge.AmmoRounds(it) + "发" : "") + ")";
        }

        private static void BkSnap(string step)
        {
            foreach (KeyValuePair<string, string> kv in RunSession.DevBookNow(BkName)) BkLine("账|" + step + "|" + kv.Key + "|" + kv.Value);
        }

        private static void BkDo(string slug, string name, Action act, Till till = null)
        {
            FtCheck("bk-" + slug, name, till ?? TillQuiet, () => { DevBookSpy.Scene(slug); try { act(); } finally { BkSnap(slug + "|当下"); } });
            FtCheck("bk-" + slug + "-z", name + "：过一会", 0f, () => { RunSession.DevLooseTick(); BkSnap(slug + "|过后"); });
        }


        private static void BkPut(string key, GraphNodeStorage to)
        {
            GameItem it = Ft(key);
            if (it == null || to == null) { _ftBad.Add(key + " 没有东西或没有地方可放"); return; }
            GameInventory was = it.parentInventory;
            GraphUtils.TryAcceptAll(to, it, -1);
            if (FtDead(it)) { BkLine("注|" + key + " 并进了别的一叠"); return; }
            if (it.parentInventory == null || it.parentInventory == was) _ftBad.Add(key + "（" + it.identifier + "）放不进去");
        }





        private static void BkStack(GameItem it, int n)
        {
            if (it == null) return;
            it.mayStackItemFunc = (a, b) => _bkStacking && a != null && b != null && a.identifier == b.identifier;
            it.maxSlotAmountItemFunc = (a, inv, slot) => 10;
            if (n > 0) it.SetUnitCount(n);
        }


        private static void BkSplit(string from, int n, string key, GraphNodeStorage to)
        {
            GameItem it = Ft(from);
            GameItem piece = it != null ? it.GetSplitItem(n) : null;
            if (piece == null || piece == it) { _ftBad.Add(from + " 拆不出来"); return; }
            BkStack(piece, 0);
            _ft[key] = piece;
            BkPut(key, to);
        }


        private static void BkMerge(string key, string into)
        {
            GameItem to = Ft(into), from = Ft(key);
            int was = to.unitCount;
            _bkStacking = true;
            try { U8DropOn(to, from); } finally { _bkStacking = false; }
            FtNeed(to.unitCount > was, key + " 没并进 " + into);
        }


        private static void BkPour(string key, string into, int n)
        {
            GameItem from = Ft(key), to = Ft(into);
            int had = from.unitCount, was = to.unitCount;
            new SlotMarker { item = from, targetItem = to, numTransfer = n }.TryAcceptOnce(n);
            FtNeed(from.unitCount == had - n && to.unitCount == was + n, key + " 没并 " + n + " 份到 " + into);
        }

        private static GraphNodeStorage BkBag { get { return Ft("背包"); } }
        private static GraphNodeStorage BkBox { get { return LootWindow.IsOpen ? LootWindow.DevGrid : null; } }
        private static GraphNodeStorage BkCap { get { return CaptureWindow.DevGrid; } }


        private static void BkOpenBox(params BoxItem[] what)
        {
            Battle b = RunSession.Current;
            if (b == null) { _ftBad.Add("不在房间里"); return; }
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
            foreach (Container c in b.Containers)
            {
                Pos stand;
                if (!Beside(b, c.Pos, out stand)) continue;
                c.Searched = false; c.Emptied = false;
                _bkBoxId = c.Id;
                List<BoxItem> left = RunSession.DevBoxLeft(c.Id);
                left.Clear();
                left.AddRange(what);
                Ready(b);
                Teleport(b, stand);
                BattleView.DevReset();
                FtNeed(BattleView.DevDo(BattleAction.Search(c.Id)) && LootWindow.IsOpen, "箱子搜不开");
                return;
            }
            _ftBad.Add("这间房没有旁边能站人的箱子");
        }





        private static void BkReopenBox(params string[] mix)
        {
            Battle b = RunSession.Current;
            if (b == null || !LootWindow.IsOpen) { _ftBad.Add("箱子没开着，没法关上再开"); return; }
            var keep = new HashSet<GameItem>();
            foreach (string k in mix) if (Ft(k) != null) keep.Add(Ft(k));
            var held = new Dictionary<GameItem, Func<GameItem, GameItem, bool>>();
            foreach (GameItem x in LootWindow.DevItems()) if (x != null && !keep.Contains(x)) { held[x] = x.mayStackItemFunc; x.mayStackItemFunc = (p, q) => false; }
            LootWindow.Close();
            Ready(b);
            BattleView.DevReset();
            _bkStacking = true;
            try { FtNeed(BattleView.DevDo(BattleAction.Search(_bkBoxId)) && LootWindow.IsOpen, "箱子再开不开"); }
            finally
            {
                _bkStacking = false;
                foreach (KeyValuePair<GameItem, Func<GameItem, GameItem, bool>> kv in held) kv.Key.mayStackItemFunc = kv.Value;
            }
        }


        private static void BkNameIn(List<GameItem> items, string id, string key)
        {
            GameItem it = items.FirstOrDefault(x => x != null && x.identifier == id && !_ft.ContainsValue(x));
            if (it == null) _ftBad.Add("窗口里没有 " + id); else _ft[key] = it;
        }

        private static void AddBookSteps()
        {
            KeepAfterLeave = true;
            _room = "book";
            MCheck("bk-list", "记下店里原有的", () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                _bkRows = 0;
                _bkOther.Clear();
                DevBookSpy.Set(true, "book");
                return "对";
            });
            BkBoard();
            BkPrivateRoom();
            BkFightRoom();
            BkCapture();
            BkLeave();
        }




        private static bool BkEmpty(string room)
        {
            FtNeed(RunSession.Active, "没到夜行地点");
            if (!GnReset()) { _ftBad.Add(_why); return false; }
            _room = room;
            CampPlainNight();
            TakePerks();
            EmporiumEntry e = FtE;
            foreach (GameSlotInventory s in new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
            {
                GameItem c = s.childItem;
                if (c == null) continue;
                if (_ftShop.Contains(c)) GraphUtils.TryAcceptAll(e.invElement, c, -1);
                if (s.childItem != null) s.childItem.Destroy();
            }
            UnityEngine.Random.InitState(1083);
            RunSession.DevFateSeed(1083);
            _ftExtra = new GameSlotInventory();
            var row = e.afterhourPocketSlotInvLeft.parent as MachineryPanelRow;
            FtNeed(row != null && row.Attach(_ftExtra) && DevSpots.ExtraPockets().Contains(_ftExtra), "额外口袋挂不上");
            return true;
        }

        private static void BkBoard()
        {
            BkDo("kit", "清空身上，摆带出门的，重读一遍（到店登记）", () =>
            {
                if (!BkEmpty("book")) return;
                EmporiumEntry e = FtE;
                e.selectedBackpack = FtOwn("背包", "backpack_large", e.afterhourPocketSlotInvBackpack);
                GameItem bands = FtOwn("自己的绷带", "bandage_item", null);
                BkStack(bands, 4);
                FtInto("自己的绷带", BkBag);
                FtOwn("自己的啤酒", "red_beer", BkBag);
                FtOwn("自己的零嚼", Abilities.ZeroChewId, BkBag);
                FtOwn("自己的咖啡因片", "caffeine_pill", BkBag);
                FtOwn("自己的零食", "li_eat_snackbar", BkBag);
                SetRounds(FtOwn("子弹甲", "small_pistol_ammo", BkBag), 5);
                SetRounds(FtOwn("子弹乙", "small_pistol_ammo", BkBag), 9);
                FtOwn("整盒子弹", "small_pistol_ammo", BkBag);
                FtOwn("穿甲弹", "heavy_pistol_ammo_p", BkBag);
                FtEnergy(FtOwn("备用电池", "energy_credit_ext", BkBag), 130);

                string why;
                GameItem gun = FtOwn("自己的手枪", "handmade_pistol", null);
                if (gun != null && GameBridge.DevFitMod(gun, "silencer", out why)) _ft["自己的消音器"] = GameBridge.SelfAndKids(gun, "账快照").FirstOrDefault(x => x.identifier == "silencer");
                else _ftBad.Add("消音器装不上");
                FtGround("自己的手枪");
                GameItem zap = FtOwn("自己的电击枪", "stun_gun", null), cell = FtOwn("电击枪里的电池", "energy_credit", null);
                GameSlotInventory slot;
                if (zap != null && cell != null && ShockSlots.DevCellSlots.TryGetValue(zap, out slot)) FtInto("电击枪里的电池", slot); else _ftBad.Add("电击枪没有电池槽");
                FtGround("自己的电击枪");
                FtOwn("背心", Abilities.FirstAidVestId, null); FtGround("背心");
                RunSession.DevReloadCarried();
            });
            BkDo("wear", "枪、电击枪上手，背心进护甲格", () =>
            {
                FtGear("自己的手枪", 0);
                FtGear("自己的电击枪", 1);
                FtGear("背心", GearWindow.FirstArmorSlot);
            });
            BkDo("split", "背包里的绷带拆出一份，放进背心的格子", () => BkSplit("自己的绷带", 1, "拆出来的绷带", FtVest(Ft("背心"))));
            BkDo("merge", "拆出来的并回原来那叠", () => BkMerge("拆出来的绷带", "自己的绷带"));
            BkDo("rounds", "两盒零散子弹并成一盒", () => FtNeed(RoundsMerge.Merge(Ft("子弹甲"), Ft("子弹乙")), "并不了：" + RoundsMerge.WhyNot(Ft("子弹甲"), Ft("子弹乙"))));
            BkDo("util-in", "零嚼、穿甲弹进辅助格", () => { FtGear("自己的零嚼", GearWindow.FirstUtilitySlot); FtGear("穿甲弹", GearWindow.FirstUtilitySlot + 1); });
            BkDo("util-out", "零嚼、穿甲弹从辅助格拿回背包", () => { FtInto("自己的零嚼", BkBag); FtInto("穿甲弹", BkBag); });
            BkDo("pocket", "绷带从背包挪到口袋、零食挪到额外口袋", () => { FtInto("自己的绷带", FtE.afterhourPocketSlotInvLeft); FtInto("自己的零食", _ftExtra); });
            BkDo("pocket2", "绷带放到地上、零食挪回背包", () => { FtGround("自己的绷带"); FtInto("自己的零食", BkBag); });
            BkDo("pocket3", "绷带拿回背包", () => FtInto("自己的绷带", BkBag));
            BkDo("hand-off", "手枪从手上拿回背包", () => FtInto("自己的手枪", BkBag));
            BkDo("hand-on", "手枪再拿到手上", () => FtGear("自己的手枪", 0));
            BkDo("shelf-take", "开库存窗口，拿绷带、子弹、电池、刀到背包", () =>
            {
                string why;
                foreach (string[] k in new[] { new[] { "库存的绷带", "bandage_item" }, new[] { "库存的子弹", "small_pistol_ammo" }, new[] { "库存的电池", "energy_credit_ext" }, new[] { "库存的刀", "combat_knife" }, new[] { "库存的药膏", "salve" } })
                {
                    GameItem it = GameBridge.DevStoreGive(k[1], out why);
                    _ft[k[0]] = it;
                    FtNeed(it != null, k[0] + "：" + why);
                }
                BkStack(Ft("库存的绷带"), 3);
                FtEnergy(Ft("库存的电池"), 90);
                RunSession.OpenShelf();
                FtNeed(StoreShelf.IsOpen, "库存窗口没开");
                foreach (string k in new[] { "库存的绷带", "库存的子弹", "库存的电池", "库存的刀", "库存的药膏" }) FtInto(k, BkBag);
            });
            BkDo("shelf-split", "库存的绷带在背包里拆出一份放口袋", () => BkSplit("库存的绷带", 1, "库存绷带拆出来的", FtE.afterhourPocketSlotInvLeft));
            BkDo("shelf-back", "库存的药膏放回库存", () => FtInto("库存的药膏", FtE.invElement));
            BkDo("shelf-close", "关库存窗口", () => RunSession.DevCloseShelf());
            BkDo("shelf-again", "再开库存，子弹放回去，关窗口", () =>
            {
                RunSession.OpenShelf();
                FtNeed(StoreShelf.IsOpen, "库存窗口没开");
                FtInto("库存的子弹", FtE.invElement);
                RunSession.DevCloseShelf();
            });
            BkDo("go", "出发去拾荒客营地", () =>
            {
                FtGo(new FtTrip { Id = "book", Stealth = true });
                if (RunSession.DevRoute == null) return;
                List<RouteNode> rooms = Tonight.Order(RunSession.DevRoute).OrderBy(n => n.Core ? 1 : 0).Where(n => n.Layout != null).ToList();
                _bkPriv = rooms.FirstOrDefault(n => n.Layout.Private && n.ShownKind == RoomKind.Trade) ?? rooms.FirstOrDefault(n => n.Layout.Private);
                _bkB = rooms.FirstOrDefault(n => n != _bkPriv && n.ShownKind != RoomKind.Trade);
                _bkC = rooms.FirstOrDefault(n => n != _bkPriv && n != _bkB);
                FtNeed(_bkPriv != null && _bkB != null && _bkC != null, "没有私人的房或不到三间");
                if (_bkPriv != null) BkLine("注|私人的房是 " + _bkPriv.ShownKind);
            });
        }



        private static void BkPrivateRoom()
        {
            BkDo("a-enter", "进私人的房（库存拿来的备用电池认没认）", () => FtEnter(_bkPriv));
            BkDo("a-box", "搜箱子", () => BkOpenBox(new BoxItem { Id = "bandage_item", Units = 1 }, new BoxItem { Id = "bandage_item", Units = 1 }, new BoxItem { Id = "satchel", Units = 1 }, new BoxItem { Id = "small_pistol_ammo", Units = 1 }));
            FtWait("bk-a-wait", TillBox);
            BkDo("a-shown", "揭晓完", () =>
            {
                BkNameIn(LootWindow.DevItems(), "bandage_item", "箱里的绷带");
                BkNameIn(LootWindow.DevItems(), "bandage_item", "箱里的另一叠绷带");
                BkStack(Ft("箱里的另一叠绷带"), 2);
                BkNameIn(LootWindow.DevItems(), "satchel", "箱里的挎包");
                BkNameIn(LootWindow.DevItems(), "small_pistol_ammo", "箱里的子弹");
                BkStack(Ft("箱里的绷带"), 5);
                FtNeed(Ft("箱里的绷带") != null && Ft("箱里的绷带").unitCount == 5, "箱里的绷带不是五份");
            });
            BkDo("a-part", "箱子里那叠直接拆一份到口袋", () => BkSplit("箱里的绷带", 1, "直接拖出来的绷带", FtE.afterhourPocketSlotInvRight));
            BkDo("a-part-back", "那一份放回箱子", () => BkPut("直接拖出来的绷带", BkBox));
            BkDo("a-take", "拿那叠绷带", () => BkPut("箱里的绷带", BkBag));
            BkDo("a-split", "拆两份出来放口袋", () => BkSplit("箱里的绷带", 2, "搜来拆的绷带", FtE.afterhourPocketSlotInvRight));
            BkDo("a-back1", "拆的两份放回箱子", () => BkPut("搜来拆的绷带", BkBox));
            BkDo("a-again1", "再拿出来", () => BkLiveTo("搜来拆的绷带", FtE.afterhourPocketSlotInvRight));
            BkDo("a-back2", "两件都放回箱子", () => { BkLiveTo("搜来拆的绷带", BkBox); BkPut("箱里的绷带", BkBox); });
            BkDo("a-take2", "再拿那叠，拆两份", () => { BkLiveTo("箱里的绷带", BkBag); BkSplit("箱里的绷带", 2, "第二次拆的绷带", FtE.afterhourPocketSlotInvRight); });
            BkDo("a-merge2", "拆的并回去", () =>
            {

                FtNeed(RunSession.DevStolenValue > 0, "两份赃物都在身上，盗窃是 0");
                BkMerge("第二次拆的绷带", "箱里的绷带");
            });
            BkDo("a-back3", "整叠放回箱子", () => BkPut("箱里的绷带", BkBox));
            BkDo("a-part4", "箱子里那叠再拆一份到口袋", () => BkSplit("箱里的绷带", 1, "第三次拆的绷带", FtE.afterhourPocketSlotInvRight));
            BkDo("a-merge4", "那一份直接并回箱子里那叠", () => BkMerge("第三次拆的绷带", "箱里的绷带"));
            BkDo("a-inbox", "箱子里单放着的一份并到那叠上", () => BkMerge("直接拖出来的绷带", "箱里的绷带"));

            BkDo("a-pour", "箱子里那叠直接叠两份到自己的绷带上", () =>
            {
                _bkStolenBefore = RunSession.DevStolenValue;
                BkPour("箱里的绷带", "自己的绷带", 2);
                FtNeed(RunSession.DevStolenValue > _bkStolenBefore, "叠走两份，盗窃该比 " + _bkStolenBefore + " 多，现在 " + RunSession.DevStolenValue);
                _bkPourGain = RunSession.DevStolenValue - _bkStolenBefore;
            });

            BkDo("a-pour-back", "自己的绷带并一份回箱子里那叠", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 1);
                long want = _bkStolenBefore + _bkPourGain - _bkPourGain / 2;
                FtNeed(RunSession.DevStolenValue == want, "叠走两份并回一份，盗窃该是 " + want + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-pour-back2", "再并一份回去，叠走的全部并回", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 1);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "叠走的全部并回，盗窃该回到 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-mine-in", "自己的绷带放进箱子", () => { BkPut("自己的绷带", BkBox); _bkStolenBefore = RunSession.DevStolenValue; });
            BkDo("a-mine-pour", "箱子里那叠并一份到箱子里自己的绷带上", () =>
            {
                BkPour("箱里的绷带", "自己的绷带", 1);
                FtNeed(RunSession.DevStolenValue > _bkStolenBefore, "并进箱子里自己那叠，盗窃该比 " + _bkStolenBefore + " 多，现在 " + RunSession.DevStolenValue);
                _bkPourGain = RunSession.DevStolenValue - _bkStolenBefore;
            });
            BkDo("a-mine-back", "箱子里自己的绷带并一份回去", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 1);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "并回去，盗窃该回到 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });
            BkDo("a-mine-pour2", "再并一份进来，整叠拿回背包", () =>
            {
                BkPour("箱里的绷带", "自己的绷带", 1);
                BkPut("自己的绷带", BkBag);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore + _bkPourGain, "整叠拿回，盗窃该是 " + (_bkStolenBefore + _bkPourGain) + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-mine-return", "身上自己的绷带并一份回箱子里那叠", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 1);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "并回去，盗窃该回到 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-mine-reopen", "自己的绷带放进箱子，箱里那叠并一份进来，关箱再开", () =>
            {
                BkPut("自己的绷带", BkBox);
                _bkStolenBefore = RunSession.DevStolenValue;
                BkPour("箱里的绷带", "自己的绷带", 1);
                _bkPourGain = RunSession.DevStolenValue - _bkStolenBefore;
                _bkMineUnits = Ft("自己的绷带").unitCount; _bkBoxUnits = Ft("箱里的绷带").unitCount;
                BkReopenBox("自己的绷带", "箱里的绷带");
                FtNeed(!FtDead(Ft("自己的绷带")) && !FtDead(Ft("箱里的绷带")) && Ft("自己的绷带").unitCount == _bkMineUnits && Ft("箱里的绷带").unitCount == _bkBoxUnits,
                    "再开时两叠该各自 " + _bkMineUnits + "、" + _bkBoxUnits + " 份，现在 " + Ft("自己的绷带").unitCount + "、" + Ft("箱里的绷带").unitCount);
                FtNeed(_bkPourGain > 0 && RunSession.DevStolenValue == _bkStolenBefore + _bkPourGain, "关箱再开，盗窃该是 " + (_bkStolenBefore + _bkPourGain) + "，现在 " + RunSession.DevStolenValue);
            });
            BkDo("a-mine-reopen-out", "再开后从自己那叠拆一份到背包", () =>
            {
                BkSplit("自己的绷带", 1, "再开拖出的绷带", BkBag);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore + _bkPourGain, "从你那叠拖一份到身上，盗窃该不变 " + (_bkStolenBefore + _bkPourGain) + "，现在 " + RunSession.DevStolenValue);
            });
            BkDo("a-mine-reopen-back", "那一份并回自己那叠，再并一份回箱里那叠", () =>
            {
                BkMerge("再开拖出的绷带", "自己的绷带");
                BkPour("自己的绷带", "箱里的绷带", 1);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "并回去，盗窃该回到 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-mine-deposit", "自己那叠并一份进箱里那叠，再并一份回来，整叠拿回背包", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 1);
                BkPour("箱里的绷带", "自己的绷带", 1);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "存一份再拿一份，盗窃该不变 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
                BkPut("自己的绷带", BkBag);
            });

            BkDo("a-body-deposit", "背包里自己的绷带叠一份到箱里那叠，再叠一份回来", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 1);
                BkPour("箱里的绷带", "自己的绷带", 1);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "身上存一份再拿一份，盗窃该不变 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-split-deposit", "背包里自己的绷带叠一份到箱里那叠，再从那叠拆一份到背包", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 1);
                BkSplit("箱里的绷带", 1, "拆出的存份", BkBag);
            });

            BkDo("a-split-deposit-mine", "自己的绷带叠一份到拆出来的那份上", () =>
            {
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "存一份再拆一份出来，盗窃该不变 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
                BkPour("自己的绷带", "拆出的存份", 1);
            });
            BkDo("a-split-deposit-in", "拆出来的那份放回箱子", () => BkPut("拆出的存份", BkBox));
            BkDo("a-split-deposit-again", "再拿回背包", () => BkPut("拆出的存份", BkBag));
            BkDo("a-split-deposit-back", "拆出来的并回自己的绷带", () =>
            {

                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "拆出来的存份叠上自己的、放回再拿，盗窃该不变 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
                BkMerge("拆出的存份", "自己的绷带");
            });

            BkDo("a-mix-take", "箱里的两叠绷带都拿到背包", () =>
            {
                _bkStolenBefore = RunSession.DevStolenValue;
                BkPut("箱里的另一叠绷带", BkBag);
                BkPut("箱里的绷带", BkBag);
            });
            BkDo("a-mix", "另一叠整叠并进那叠", () =>
            {

                FtNeed(RunSession.DevStolenValue > _bkStolenBefore, "拿了两叠货，盗窃没涨");
                long had = RunSession.DevStolenValue;
                BkMerge("箱里的另一叠绷带", "箱里的绷带");
                FtNeed(RunSession.DevStolenValue == had, "身上两叠货互并，盗窃该不变（" + had + "），现在 " + RunSession.DevStolenValue);
            });
            BkDo("a-mix-back", "并好的那叠整叠放回箱子", () =>
            {
                BkPut("箱里的绷带", BkBox);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "混着两组货的一叠放回，盗窃该回到拿之前 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-slot", "箱里那叠拆两份放在箱子空格里", () => BkSplit("箱里的绷带", 2, "箱内拆的绷带", BkBox));
            BkDo("a-slot-reopen", "关箱再开，两叠自动叠回一叠", () =>
            {
                _bkBoxUnits = Ft("箱里的绷带").unitCount + Ft("箱内拆的绷带").unitCount;
                BkReopenBox("箱里的绷带", "箱内拆的绷带");
                if (FtDead(Ft("箱里的绷带"))) _ft["箱里的绷带"] = Ft("箱内拆的绷带");
                FtNeed(!FtDead(Ft("箱里的绷带")) && Ft("箱里的绷带").unitCount == _bkBoxUnits, "再开时两叠没叠回一叠（该 " + _bkBoxUnits + " 份）");
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "什么都没拿、关箱再开，盗窃该不变 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-slot2", "再拆两份放在箱子空格里", () => BkSplit("箱里的绷带", 2, "箱内又拆的绷带", BkBox));
            BkDo("a-slot-take", "那两份整叠叠到背包里自己的绷带上", () => BkMerge("箱内又拆的绷带", "自己的绷带"));
            BkDo("a-slot-return", "从自己的绷带并两份回箱里那叠", () =>
            {

                FtNeed(RunSession.DevStolenValue > _bkStolenBefore, "箱内拆开再整叠拖走，盗窃该比 " + _bkStolenBefore + " 多，现在 " + RunSession.DevStolenValue);
                BkPour("自己的绷带", "箱里的绷带", 2);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "两份都并回去，盗窃该回到 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-fast", "箱里拆两份放空格，拿到背包马上叠到自己的绷带上", () =>
            {
                BkSplit("箱里的绷带", 2, "马上叠的绷带", BkBox);
                BkPut("马上叠的绷带", BkBag);
                BkMerge("马上叠的绷带", "自己的绷带");
                FtNeed(RunSession.DevStolenValue > _bkStolenBefore, "拿到背包马上叠掉，盗窃该比 " + _bkStolenBefore + " 多，现在 " + RunSession.DevStolenValue);
            });
            BkDo("a-fast-return", "从自己的绷带并两份回箱里那叠", () =>
            {
                BkPour("自己的绷带", "箱里的绷带", 2);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "两份都并回去，盗窃该回到 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
            });

            BkDo("a-pair", "箱里拆两个一份放空格，先拿一份到背包，另一份马上叠上去", () =>
            {
                BkSplit("箱里的绷带", 1, "先拿的绷带", BkBox);
                BkSplit("箱里的绷带", 1, "后拿的绷带", BkBox);
                BkPut("先拿的绷带", BkBag);
                BkMerge("后拿的绷带", "先拿的绷带");
            });
            BkDo("a-pair-back", "叠好的整叠放回箱子，并回箱里那叠", () =>
            {
                FtNeed(RunSession.DevStolenValue > _bkStolenBefore, "两份都拿走了，盗窃该比 " + _bkStolenBefore + " 多，现在 " + RunSession.DevStolenValue);
                BkPut("先拿的绷带", BkBox);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore, "整叠放回，盗窃该回到 " + _bkStolenBefore + "，现在 " + RunSession.DevStolenValue);
                BkMerge("先拿的绷带", "箱里的绷带");
            });

            BkDo("a-bag-take", "箱里的挎包装着子弹拿到地上", () =>
            {
                SetRounds(FtOwn("挎包里的子弹", "small_pistol_ammo", Ft("箱里的挎包")), 7);
                FtGround("箱里的挎包");
            });
            BkDo("a-bag-back", "挎包整个放回箱子", () => BkPut("箱里的挎包", BkBox));
            BkDo("a-bag-cell", "再拿出来，把自己的备用电池放进去", () => { FtGround("箱里的挎包"); FtInto("备用电池", Ft("箱里的挎包")); });
            BkDo("a-bag-cell-back", "装着备用电池的挎包放回箱子", () => BkPut("箱里的挎包", BkBox));

            BkDo("a-swap", "同一间房里点电击枪换电池", () => { BkSwap(); GameSlotInventory slot; if (Ft("备用电池") != null && ShockSlots.DevCellSlots.TryGetValue(Ft("自己的电击枪"), out slot) && Ft("备用电池").parentInventory == slot) _ftBad.Add("换上了放回箱子里的备用电池"); });

            BkDo("a-bag-out", "挎包拿出来，里面的备用电池拿回背包", () =>
            {
                FtGround("箱里的挎包");
                FtInto("备用电池", BkBag);
            });
            BkDo("a-own-in", "自己的咖啡因片、子弹放进箱子", () =>
            {

                FtNeed(RunSession.DevSpareHas(Ft("备用电池")), "备用电池拿回背包，没算回备用电池");
                BkPut("自己的咖啡因片", BkBox);
                BkPut("子弹乙", BkBox);
            });
            BkDo("a-own-out", "又拿出来", () => { BkPut("自己的咖啡因片", BkBag); BkPut("子弹乙", BkBag); });

            BkDo("a-own-bag", "自己的挎包装着绷带和电池，放地上", () =>
            {
                FtOwn("自己的挎包", "satchel", null);
                FtOwn("自己挎包里的绷带", "bandage_item", Ft("自己的挎包"));
                FtEnergy(FtOwn("自己挎包里的电池", "energy_credit_ext", Ft("自己的挎包")), 60);
                FtGround("自己的挎包");
            });
            BkDo("a-own-bag-in", "这只挎包整个放进箱子", () => BkPut("自己的挎包", BkBox));
            BkDo("a-own-bag-out", "又整个拿出来", () => FtGround("自己的挎包"));
            BkNest();
            BkDo("a-all", "全部转移，关窗口", () => { LootWindow.DevTakeAll(); LootWindow.Close(); });
            BkDo("a-ground", "绷带、备用电池放地上留在这间", () => { FtGround("自己的绷带"); FtGround("备用电池"); });
            BkDo("a-leave", "做完，离开", () => { FtDone(); FtLeaveRoom(); RunSession.DevCloseCapture(); });
        }

        private static int _bkCountBefore;
        private static long _bkNestStolen;


        private static void BkNest()
        {
            Func<string> now = () => "现在盗窃 " + RunSession.DevStolenValue + "、搜到 " + RunSession.DevLootCount + " 件";
            BkDo("a-nest-in", "搜来的挎包先放回箱子", () => BkPut("箱里的挎包", BkBox));
            BkDo("a-nest-take", "挎包和箱里的绷带都拿出来，绷带装进挎包", () =>
            {
                _bkStolenBefore = RunSession.DevStolenValue;
                _bkCountBefore = RunSession.DevLootCount;
                FtGround("箱里的挎包");
                FtInto("箱里的绷带", Ft("箱里的挎包"));
            });
            BkDo("a-nest-back", "装着绷带的挎包整个放回箱子", () =>
            {
                _bkNestStolen = RunSession.DevStolenValue;
                FtNeed(_bkNestStolen > _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore + 2, "拿了挎包和绷带，该多两件、盗窃该涨：" + now());
                BkPut("箱里的挎包", BkBox);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore, "包连里面的货一起放回，盗窃该回到 " + _bkStolenBefore + "、搜到该回到 " + _bkCountBefore + " 件，" + now());
            });
            BkDo("a-nest-again", "整包再拿出来", () => FtGround("箱里的挎包"));
            BkDo("a-nest-back2", "看两件又都算上了，再整包放回", () =>
            {
                FtNeed(RunSession.DevStolenValue == _bkNestStolen && RunSession.DevLootCount == _bkCountBefore + 2, "包连货再拿出来，盗窃该是 " + _bkNestStolen + "、搜到该是 " + (_bkCountBefore + 2) + " 件，" + now());
                BkPut("箱里的挎包", BkBox);
            });

            BkDo("a-nest-merge", "自己的绷带并一份到箱子里挎包装着的那叠上", () =>
            {
                int had = RunSession.DevItemsNow(ItemKind.BasicBandage);
                BkPour("自己的绷带", "箱里的绷带", 1);

                int now2 = RunSession.DevItemsNow(ItemKind.BasicBandage);
                FtNeed(now2 == had - 1, "并进箱子里的包一份，带着的绷带该从 " + had + " 减到 " + (had - 1) + "，现在 " + now2);
            });
            BkDo("a-nest-split", "从箱子里挎包装着的那叠拆一份到背包", () =>
            {
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore, "只是并了一份进去，盗窃该还是 " + _bkStolenBefore + "、搜到该还是 " + _bkCountBefore + " 件，" + now());
                BkSplit("箱里的绷带", 1, "包里拆的绷带", BkBag);
            });
            BkDo("a-nest-split-back", "拆的那份放回箱子", () =>
            {
                FtNeed(RunSession.DevStolenValue > _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore + 1, "从箱子里的包拆走一份，盗窃该涨、搜到该是 " + (_bkCountBefore + 1) + " 件，" + now());
                BkPut("包里拆的绷带", BkBox);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore, "拆的那份放回，盗窃该回到 " + _bkStolenBefore + "、搜到该回到 " + _bkCountBefore + " 件，" + now());
            });

            BkDo("a-nest-pull", "从箱子里的挎包掏出绷带放进背包", () => FtInto("箱里的绷带", BkBag));
            BkDo("a-nest-pick", "箱子没关就该算上，再关箱重开", () =>
            {
                FtNeed(RunSession.DevStolenValue > _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore + 1, "箱子没关，掏走的货该已经算上：" + now());
                BkReopenBox();
                FtNeed(RunSession.DevStolenValue > _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore + 1, "从箱子里的包掏走货，盗窃该涨、搜到该是 " + (_bkCountBefore + 1) + " 件，" + now());
            });
            BkDo("a-nest-rest", "掏出来的绷带放回箱子", () =>
            {
                BkPut("箱里的绷带", BkBox);
                FtNeed(RunSession.DevStolenValue == _bkStolenBefore && RunSession.DevLootCount == _bkCountBefore, "掏出来的货放回，盗窃该回到 " + _bkStolenBefore + "、搜到该回到 " + _bkCountBefore + " 件，" + now());
            });

            BkDo("a-nest-whole", "自己的绷带拆两份，直接拖进箱子里的挎包", () =>
            {
                _bkMineUnits = RunSession.DevItemsNow(ItemKind.BasicBandage);
                BkSplit("自己的绷带", 2, "拖进挎包的绷带", BkBag);
                FtInto("拖进挎包的绷带", Ft("箱里的挎包"));
            });
            BkDo("a-nest-whole-back", "从挎包里并回自己的绷带", () =>
            {
                int inside = RunSession.DevItemsNow(ItemKind.BasicBandage);
                FtNeed(inside == _bkMineUnits - 2, "两份拖进了箱子里的包，带着的绷带该是 " + (_bkMineUnits - 2) + "，现在 " + inside);
                BkMerge("拖进挎包的绷带", "自己的绷带");
                int back = RunSession.DevItemsNow(ItemKind.BasicBandage);
                FtNeed(back == _bkMineUnits, "两份并回来，带着的绷带该回到 " + _bkMineUnits + "，现在 " + back);
            });
            BkDo("a-nest-own", "挎包拿出来", () => FtGround("箱里的挎包"));
            BkDo("a-nest-own-in", "自己的备用电池装进挎包，整包放回箱子", () =>
            {
                _bkNestStolen = RunSession.DevStolenValue;
                FtNeed(_bkNestStolen > _bkStolenBefore, "拿了挎包，盗窃该涨：" + now());
                FtInto("备用电池", Ft("箱里的挎包"));
                BkPut("箱里的挎包", BkBox);
            });
            BkDo("a-nest-own-out", "整包再拿出来", () => FtGround("箱里的挎包"));
            BkDo("a-nest-own-end", "备用电池拿回背包", () =>
            {
                FtNeed(RunSession.DevStolenValue == _bkNestStolen, "偷来的包里装着自己的电池，盗窃该还是 " + _bkNestStolen + "，" + now());
                FtInto("备用电池", BkBag);
            });
        }


        private static void BkLiveTo(string key, GraphNodeStorage to)
        {
            if (Ft(key) == null || FtDead(Ft(key))) { BkLine("注|" + key + " 已经没了，这一步不做"); return; }
            BkPut(key, to);
        }


        private static void BkSwap()
        {
            Battle b = RunSession.Current;
            if (b == null || b.Player.Hands[1] == null) { _ftBad.Add("右手没有电击枪"); return; }
            Ready(b);
            b.Player.Hands[1].Loaded = Math.Max(0, b.Player.Hands[1].Loaded - 1);
            BattleView.DevHandReload(1);
            BattleView.DevSettle();
        }



        private static void BkFightRoom()
        {
            BkDo("b-enter", "进第二间", () => FtEnter(_bkB));
            BkDo("b-shoot", "开一枪", () => { HeldItem g = RunSession.Current.Player.Hands[0]; FtStrike(RunSession.Current, "开枪", u => BattleAction.Shoot(0, u.Id), () => g.Loaded); });
            BkDo("b-reload", "点换弹", () => { Ready(RunSession.Current); BattleView.DevHandReload(0); BattleView.DevSettle(); });
            BkDo("b-return", "换下来三发放回身上", () => BkReturn(3));
            BkDo("b-return2", "换下来一整盒多放回身上", () => BkReturn(40));
            BkDo("b-zap", "电两下", () =>
            {
                for (int i = 0; i < 2; i++) FtStrike(RunSession.Current, "电", u => BattleAction.Zap(1, u.Id), () => RunSession.Current.Player.Hands[1].Loaded);
            });
            BkDo("b-box", "搜箱子，里面有一把刀和一块电池", () => BkOpenBox(new BoxItem { Id = "combat_knife", Units = 1 }, new BoxItem { Id = "energy_credit", Units = 1 }, new BoxItem { Id = "stun_baton", Units = 1 }));
            FtWait("bk-b-wait", TillBox);
            BkDo("b-shown", "刀揭晓了", () => { BkNameIn(LootWindow.DevItems(), "combat_knife", "箱里的刀"); BkNameIn(LootWindow.DevItems(), "energy_credit", "箱里的电池"); BkNameIn(LootWindow.DevItems(), "stun_baton", "箱里的警棍"); });
            BkDo("b-trash", "备用电池放进销毁格", () => BkTrash("电击枪里的电池"));
            BkDo("b-untrash", "备用电池从销毁格拿回", () => FtInto("电击枪里的电池", BkBag));
            BkDo("b-take", "拿箱里的刀和电池，关窗口", () => { BkPut("箱里的刀", BkBag); BkPut("箱里的电池", BkBag); LootWindow.Close(); });
            BkDo("b-trash2", "物资箱装着子弹、啤酒进销毁格", () =>
            {
                FtOwn("销毁格的箱子", "sec_box", null);
                FtInto("自己的啤酒", Ft("销毁格的箱子"));
                FtInto("子弹乙", Ft("销毁格的箱子"));
                BkTrash("销毁格的箱子");
            });
            BkDo("b-untrash2", "箱子从销毁格拿到地上，啤酒、子弹拿回背包", () => { FtGround("销毁格的箱子"); FtInto("自己的啤酒", BkBag); FtInto("子弹乙", BkBag); });
            BkDo("b-use", "双击用一卷绷带", () =>
            {
                Battle b = RunSession.Current;
                Ready(b);
                b.Player.States.Put(new BleedState(true, 0));
                string why;
                FtNeed(RunSession.DevUseThis(Ft("库存的绷带"), out why), "双击没用成：" + why);
                BattleView.DevSettle();
                b.Player.States.Drop<BleedState>();
            });
            BkDo("b-rule", "规则里直接用掉一卷", () =>
            {
                Battle b = RunSession.Current;
                Ready(b);
                b.Player.States.Put(new BleedState(true, 0));
                b.Apply(BattleAction.Use(ItemKind.BasicBandage));
                BattleView.DevSettle();
                b.Player.States.Drop<BleedState>();
            });
            BkDo("b-give", "啤酒给人", () => GameBridge.ConsumeGiven(RunSession.DevCarriedNow, ItemKind.RedBeer));
            BkDo("b-stolen", "被偷一卷绷带", () =>
            {
                Battle b = RunSession.Current;
                Unit u = BkFoe(0);
                if (u == null) return;
                b.Player.Items[(int)ItemKind.BasicBandage]--;
                u.Stolen = (int)ItemKind.BasicBandage;
                RunSession.TakeStolen(u.Id, ItemKind.BasicBandage);
                _ft["被偷的绷带"] = RunSession.DevDisarmedItem(u.Id);
                FtNeed(Ft("被偷的绷带") != null, "没偷走");
            });
            BkDo("b-disarm", "左手的枪被夺走", () =>
            {
                Battle b = RunSession.Current;
                Unit u = BkFoe(1);
                if (u == null) return;
                u.Grabbed = b.Player.Hands[0];
                b.Player.Hands[0] = null;
                RunSession.TakeDisarmed(u.Id, 0);
                FtNeed(RunSession.DevDisarmedItem(u.Id) == Ft("自己的手枪"), "没夺走");
            });
            BkDo("b-held", "换来的几件等着进缴获窗口", () =>
            {
                string why;
                GameItem gun = FtOwn("缴获的枪", "handmade_pistol", null);
                if (gun != null && GameBridge.DevFitMod(gun, "silencer", out why)) _ft["缴获枪上的消音器"] = GameBridge.SelfAndKids(gun, "账快照").FirstOrDefault(x => x.identifier == "silencer");
                else _ftBad.Add("缴获的枪装不上消音器");
                FtOwn("缴获的电池", "energy_credit_ext", null);
                GameItem band = FtOwn("缴获的绷带", "bandage_item", null);
                BkStack(band, 4);
                GameItem box = FtOwn("缴获的封箱", "sec_box", null);
                FtOwn("封箱里的药膏", "salve", box);
                FtOwn("封箱里的子弹", "small_pistol_ammo", box);
                foreach (string k in new[] { "缴获的枪", "缴获的电池", "缴获的绷带", "缴获的封箱" }) if (Ft(k) != null) RunSession.DevFateBarter(Ft(k));
            });
            BkDo("b-leave", "放倒全屋，离开，开缴获窗口", () =>
            {
                FtDone();
                DevCmds.DownAll(false);
                FtLeaveRoom();
                FtNeed(CaptureWindow.IsOpen, "缴获窗口没开");
            });
            FtWait("bk-cap-wait", TillCapture);
        }

        private static void BkReturn(int n)
        {
            HeldItem g = RunSession.Current.Player.Hands[0];
            if (g == null) { _ftBad.Add("左手没有枪"); return; }
            GameBridge.ReturnRounds(RunSession.DevCarriedNow, AmmoKeys.Key(g.Weapon.Caliber, g.Rounds), n, RunSession.DropRounds);
        }

        private static Unit BkFoe(int i)
        {
            List<Unit> l = RunSession.Current.Units.Where(u => !u.IsAlly && !u.Down).ToList();
            if (i >= l.Count) { _ftBad.Add("这间房没有第 " + (i + 1) + " 个人"); return null; }
            return l[i];
        }

        private static void BkTrash(string key)
        {
            string why = "没有这件";
            if (Ft(key) == null || !TrashWindow.DevPut(Ft(key), out why)) _ftBad.Add(key + " 进不了销毁格：" + why);
        }



        private static void BkCapture()
        {
            BkDo("c-shown", "揭晓完", () =>
            {
                int i = 0;
                foreach (GameItem x in CaptureWindow.DevItems()) if (x != null && !_ft.ContainsValue(x)) { if (x.identifier.StartsWith("used_casing")) GameBridge.SetReloadUses(x, 2); _ft["掉的" + (i++)] = x; }
                foreach (string k in new[] { "自己的手枪", "被偷的绷带", "缴获的枪", "缴获的电池", "缴获的绷带", "缴获的封箱" }) FtNeed(CaptureWindow.DevItems().Contains(Ft(k)), k + " 没进缴获窗口");
            });
            BkDo("c-part", "缴获窗口里那叠直接拆一份到口袋", () => BkSplit("缴获的绷带", 1, "缴获里直接拖的绷带", FtE.afterhourPocketSlotInvRight));
            BkDo("c-take", "拿缴获的绷带", () => BkPut("缴获的绷带", BkBag));
            BkDo("c-back", "放回缴获窗口", () => BkLiveTo("缴获的绷带", BkCap));
            BkDo("c-gun", "拿回自己的枪", () => BkPut("自己的手枪", BkBag));
            BkDo("c-band", "拿回被偷的绷带", () => BkPut("被偷的绷带", BkBag));
            BkDo("c-cell", "拿缴获的电池", () => BkPut("缴获的电池", BkBag));
            BkDo("c-loot", "拿带消音器的缴获枪、封箱", () => { BkPut("缴获的枪", BkBag); FtGround("缴获的封箱"); });
            BkDo("c-inner", "封箱里的东西取出来", () => { FtInto("封箱里的药膏", BkBag); FtInto("封箱里的子弹", BkBag); });
            BkDo("c-close", "关窗口，其余落地", () => RunSession.DevCloseCapture());
            BkDo("c-unfit", "自己的枪拿到手上，拆下自己的消音器", () =>
            {
                FtGear("自己的手枪", 0);
                FtInto("自己的消音器", BkBag);
            });

            BkDo("c-fit", "缴获枪上的消音器装到手上自己的枪上", () =>
            {
                GameItem gun = Ft("自己的手枪"), sil = Ft("缴获枪上的消音器");
                if (gun == null || sil == null) { _ftBad.Add("自己的手枪或缴获枪上的消音器没有"); return; }
                GraphUtils.TryAcceptAll(gun, sil, -1);
                FtNeed(sil.parentInventory != null && sil.parentInventory.GetParentItem() == gun, "缴获的消音器装不上自己的枪");
            });
            BkDo("c-route", "路线图上换弹", () => RunSession.DevServiceHand(0));
            BkDo("d-enter", "进下一间（缴获的电池认没认）", () => FtEnter(_bkC));
            BkDo("d-swap", "换电池", BkSwap);
            BkDo("d-leave", "做完，离开", () => { FtDone(); FtLeaveRoom(); RunSession.DevCloseCapture(); });
            BkDo("e-enter", "回私人的房（地上存着绷带、电池）", () => FtEnter(_bkPriv));
            BkDo("e-pick", "地上的绷带、电池拿回背包", () => { FtInto("自己的绷带", BkBag); FtInto("备用电池", BkBag); });
            BkDo("e-leave", "离开", () => { FtDone(); FtLeaveRoom(); RunSession.DevCloseCapture(); });
        }



        private static void BkLeave()
        {
            FtPress("bk", Loc.T("nightrun.run.leave_abandon"));
            FtCheck("bk-sum", "结算：哪些还在", 0f, () =>
            {
                FtNeed(!RunSession.Active && SummaryView.IsOpen, "没走到结算窗口");
                foreach (KeyValuePair<string, GameItem> kv in _ft) BkLine("末|" + kv.Key + "|" + (kv.Value == null ? "没摆上" : BkName(kv.Value)));
                FtNeed(Ft("自己的消音器") != null && !FtDead(Ft("自己的消音器")), "自己的消音器没了");
                FtNeed(Ft("自己的手枪") != null && !FtDead(Ft("自己的手枪")), "装着缴获消音器的自己的手枪跟着丢了");

                foreach (string k in new[] { "缴获枪上的消音器", "封箱里的药膏", "封箱里的子弹" })
                    FtNeed(Ft(k) == null || FtDead(Ft(k)), k + "放弃后还在");
                BkSnap("sum|当下");
            });
            BkHome("book");
        }

        private static void BkHome(string room)
        {
            FtBack("bk");
            Pk("bk-settle", "等回店收完", () => true, TillLedger);
            FtCheck("bk-end", "收拾", TillCleaned, () =>
            {
                FtNeed(!RunSession.Active && EmporiumEntry.Instance != null, "没回到店里");
                BkSnap("home|当下");
                ProbeLog.Line("[账快照] 完|" + _bkRows);
                DevBookSpy.Set(false);
                FtClean();
                CurrentSuite = room;
                TargetBoard.DevTonight.Clear();
                TakePerks();
            });
        }
    }
}
#endif
