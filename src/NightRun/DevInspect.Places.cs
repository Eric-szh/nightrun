#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly List<KeyValuePair<string, GameItem>> _pl = new List<KeyValuePair<string, GameItem>>();
        private static readonly Dictionary<string, Func<GameItem>> _plMake = new Dictionary<string, Func<GameItem>>();
        private static readonly List<string> _plKinds = new List<string>();
        private static readonly List<KeyValuePair<string, Func<string>>> _plAsk = new List<KeyValuePair<string, Func<string>>>();
        private static readonly List<GameItem> _plStashed = new List<GameItem>();
        private static GameSlotInventory _plExtra;
        private static int _plRows;
        private static string _plFacts;
        private static readonly HashSet<string> _plFits = new HashSet<string>();
        private static readonly List<GameItem> _plOther = new List<GameItem>();


        private static readonly string[] PlBoard =
        {
            "手0", "手1", "甲1", "甲2", "背心格", "辅1", "辅2", "背包槽", "包里", "口袋1", "口袋2", "额外口袋", "额外口袋包里", "锁箱里", "地面", "地面包里", "店里", "悬空"
        };

        private static readonly string[] PlRoom = { "手0", "包里", "地面", "地面包里", "别房地上", "别房地上包里", "被夺", "销毁格", "箱窗", "箱窗包里" };
        private static readonly string[] PlCapture = { "缴窗", "缴窗包里", "包里" };


        private static void AddPlacesSteps(bool light)
        {
            string room = light ? "placeslight" : "places";
            KeepAfterLeave = true;
            _room = room;
            MCheck("pl-list", "记下店里原有的", () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                PlInit(light);
                _plRows = 0;
                _plFacts = null;
                _plFits.Clear();
                _plOther.Clear();
                PlLine("组|" + room);
                _plRows++;
                return "对：" + _plKinds.Count + " 种东西，" + _plAsk.Count + " 个问法";
            });
            FtCheck("pl-board", "清空身上，摆目标板", 1.5f, PlSetup);
            FtCheck("pl-none", "哪儿都没摆", 0f, () => { PlClear(); PlBase("目标板", "哪儿都没摆"); });
            foreach (string spot in PlBoard) { string s = spot; FtCheck("pl-1-" + s, "单摆：" + s, 0.1f, () => PlSingle("目标板", s)); }
            FtCheck("pl-all", "全摆：每种东西每个位置各一件", 0.1f, () => { foreach (string k in _plKinds) PlEverywhere(k); });
            FtCheck("pl-mix", "混摆：每种东西各一件，都在背包里或地上", 0.1f, PlMix);
            if (!light) FtCheck("pl-pair", "两两：先挑哪一件", 0.1f, PlPairs);
            FtCheck("pl-go", "出发", 2f, () => { PlClear(); FtGo(new FtTrip { Id = "places" }); });
            FtCheck("pl-room", "进一间房", 1f, () => { FtEnter(_ftA); if (RunSession.Current != null) FtOpenBox(new[] { "toolbox", "nuts_metal", "blood_bag", "red_beer" }); });
            Step wait = new Step { Slug = "pl-boxwait", Name = "等箱子里的揭晓完", Shot = false };
            wait.Stage = () => { wait.Pause = LootWindow.IsOpen ? LootWindow.DevSecondsLeft + 1.5f : 0.1f; return true; };
            _steps.Add(wait);
            FtCheck("pl-rnone", "房间里：哪儿都没摆", 0f, () => { PlClear(); PlBase("房间", "哪儿都没摆"); });
            foreach (string spot in PlRoom) { string s = spot; FtCheck("pl-2-" + s, "房间里单摆：" + s, 0.1f, () => PlSingle("房间", s)); }
            if (!light) FtCheck("pl-real", "房间里：会动东西的几个入口真跑一遍", 0.1f, PlReal);
            FtCheck("pl-down", "放倒一个带枪的，离开，开缴获窗口", 1.5f, () =>
            {
                LootWindow.Close();
                PlClear();
                FtDone();
                DevCmds.DownAll(false);
                RunSession.DevFateBarter(FtOwn("换来的小垃圾", "nuts_metal", null));
                FtLeaveRoom();
                FtNeed(CaptureWindow.IsOpen, "缴获窗口没开");
            });
            Step wait2 = new Step { Slug = "pl-capwait", Name = "等缴获揭晓完", Shot = false };
            wait2.Stage = () => { wait2.Pause = CaptureWindow.IsOpen ? CaptureWindow.DevSecondsLeft + 1.5f : 0.1f; return true; };
            _steps.Add(wait2);
            foreach (string spot in PlCapture) { string s = spot; FtCheck("pl-3-" + s, "缴获窗口开着单摆：" + s, 0.1f, () => PlSingle("缴获", s)); }
            FtCheck("pl-end", "收拾", 0.5f, () =>
            {
                PlClear();
                PlLine("完|" + _plRows);
                RunSession.DevCloseCapture();
                RunSession.DevAbandonRoom();
                if (_plExtra != null && _plExtra.parent != null) _plExtra.RemoveParent(_plExtra.parent);
                _plExtra = null;
                FtClean();
                CurrentSuite = room;
                TargetBoard.DevTonight.Clear();
                TakePerks();
            });
        }



        private static void PlKind(string name, string id) { PlKind(name, () => ModHelper.SpawnItem(id)); }

        private static void PlKind(string name, Func<GameItem> make) { _plKinds.Add(name); _plMake[name] = make; }

        private static GameItem PlGunWith(string gun, string mod)
        {
            GameItem g = ModHelper.SpawnItem(gun);
            string why;
            if (!GameBridge.DevFitMod(g, mod, out why)) _ftBad.Add(gun + " 装不上 " + mod + "：" + why);
            return g;
        }

        private static GameItem PlKnifeWith(string on, string id)
        {
            GameItem knife = ModHelper.SpawnItem(on), it = ModHelper.SpawnItem(id);
            GameItem cell = it != null ? GameBridge.CellIn(it) : null;
            if (cell != null) cell.Destroy();
            for (int i = 0; i < 8 && it != null && it.parentInventory == null; i++) PlKnifePut(knife, i, it);
            if (it != null && it.parentInventory == null) it.Destroy();
            if (!knife.FindAllChildItems().Any(x => x != null && x.identifier == id)) _ftBad.Add(on + " 装不上 " + id);
            return knife;
        }


        private static void PlKnifePut(GameItem knife, int i, GameItem it)
        {
            GameSlotInventory s = KnifeSlots.Night ? KnifeSlots.DevSlot(knife, i) : null;
            if (s == null) { Put(knife, i, it); return; }
            var may = s.mayInventoryAddItemFunc;
            s.mayInventoryAddItemFunc = null;
            try { Put(knife, i, it); }
            finally { s.mayInventoryAddItemFunc = may; }
        }





        private static GameItem PlStuff(string on, string id, Func<GameItem, GameInventory> slot)
        {
            GameItem host = ModHelper.SpawnItem(on), it = ModHelper.SpawnItem(id);
            GameInventory s = slot(host);
            if (s != null)
            {
                var may = s.mayInventoryAddItemFunc;
                var max = s.maxSlotAddItemFunc;
                var end = s.onSlotAddItemEndFunc;
                s.mayInventoryAddItemFunc = null;
                s.maxSlotAddItemFunc = null;
                s.onSlotAddItemEndFunc = null;
                try { PlInto(it, s as GraphNodeStorage); }
                finally { s.mayInventoryAddItemFunc = may; s.maxSlotAddItemFunc = max; s.onSlotAddItemEndFunc = end; }
            }
            if (it.parentInventory == null) { _ftBad.Add(on + " 里塞不进 " + id); it.Destroy(); }
            return host;
        }

        private static GameInventory PlGunSlot(GameItem gun)
        {
            string why;
            if (!GameBridge.DevFitMod(gun, "silencer", out why)) return null;
            GameItem mod = gun.FindAllChildItems().FirstOrDefault(x => x != null && x.identifier == "silencer");
            GameInventory s = mod != null ? mod.parentInventory : null;
            if (mod != null) mod.Destroy();
            return s;
        }

        private static GameItem PlShock()
        {
            GameItem zap = ModHelper.SpawnItem("tazer"), cell = ModHelper.SpawnItem("energy_credit");
            GameSlotInventory s;
            if (ShockSlots.DevCellSlots.TryGetValue(zap, out s)) { if (s.childItem != null) s.childItem.Destroy(); s.TryAcceptAll(cell); }
            if (cell.parentInventory == null) { _ftBad.Add("电击枪装不上电池"); cell.Destroy(); }
            return zap;
        }

        private static void PlInit(bool light)
        {
            _plKinds.Clear();
            _plMake.Clear();
            if (light)
            {
                PlKind("枪带战术灯", () => PlGunWith("smg", GameBridge.TacticalLightId));
                PlKind("手电", Abilities.FlashlightId);
                PlAsks();
                return;
            }
            PlKind("手枪弹", "small_pistol_ammo");
            PlKind("霰弹", "shotgun_ammo");
            PlKind("榴弹", Abilities.Grenade25Id);
            PlKind("电池", "energy_credit_ext");
            PlKind("枪带消音器", () => PlGunWith("handmade_pistol", "silencer"));
            PlKind("枪带激光笔", () => PlGunWith("smg", Abilities.LaserToyId));
            PlKind("电击枪带电池", PlShock);
            PlKind("匕首带织物", () => PlKnifeWith("combat_knife", LiningRepair.FabricId));
            PlKind("枪里塞着子弹", () => PlStuff("handmade_pistol", "small_pistol_ammo", PlGunSlot));
            PlKind("匕首里塞着子弹", () => PlStuff("combat_knife", "small_pistol_ammo", k => KnifeSlots.DevSlot(k, 0)));
            PlKind("匕首里塞着电池", () => PlStuff("combat_knife", "energy_credit_ext", k => KnifeSlots.DevSlot(k, 0)));
            PlKind("匕首带线缆", () => PlKnifeWith("combat_knife", "wire"));
            PlKind("警棍带脉冲卫士", () => PlKnifeWith(MeleeDefs.StunBatonId, "tazer"));
            PlKind("钥匙卡", KeyCards.Ids[0]);
            PlKind("门禁卡", KeyCards.PassId);
            PlKind("织物", LiningRepair.FabricId);
            PlKind("弹壳", () => { GameItem c = ModHelper.SpawnItem(Abilities.UsedCasing45); if (c != null) GameBridge.SetReloadUses(c, 2); return c; });
            PlKind("激光笔", Abilities.LaserToyId);
            PlKind("枪械零件", GameBridge.GunPartId);
            PlKind("撬棍", Abilities.CrowbarId);
            PlKind("线缆", "wire");
            PlKind("剪线钳", Alarms.WireCutterId);
            PlKind("X光", GameBridge.XrayScannerId);
            PlKind("手电", Abilities.FlashlightId);
            PlKind("零食", "li_eat_snackbar");
            PlKind("啤酒", "red_beer");
            PlKind("绷带", "bandage_item");
            PlKind("药膏", "salve");
            PlKind("手术工具", "surgery_tool");
            PlKind("小垃圾", "nuts_metal");
            PlKind("装备箱", GearCase.Id);
            PlKind("光谱仪", "chem_scanner");
            PlKind("储藏区", "makeshift_storage_bay");
            PlKind("头巾", Repute.HeadscarfId);
            PlKind("衬垫", GearWindow.ArmorId);
            PlKind("义体左臂", Abilities.HandId);
            PlKind("倒下不丢的左轮", () => { GameItem g = ModHelper.SpawnItem("revolver"); Keepsake.Mark(g); return g; });
            PlKind("挎包里有绷带", () =>
            {
                GameItem bag = ModHelper.SpawnItem("satchel"), b = ModHelper.SpawnItem("bandage_item");
                GraphUtils.TryAcceptAll(bag, b, -1);
                return bag;
            });
            PlAsks();
        }


        private static GameItem PlSpawn(string name, string kind)
        {
            GameItem it = null;
            try { it = _plMake[kind](); }
            catch (Exception e) { PlLine("注|" + kind + " 生成出错 " + e.GetType().Name); }
            if (it == null) return null;
            PlName(name, it);
            return it;
        }

        private static void PlName(string name, GameItem it)
        {
            PlReg(name, it);
            foreach (GameItem c in GameBridge.Kids(it, "位置快照")) if (c != null) PlReg(name + "/" + c.identifier, c);
        }

        private static void PlReg(string name, GameItem it)
        {
            string n = name;
            for (int i = 2; _pl.Any(x => x.Key == n); i++) n = name + "#" + i;
            _pl.Add(new KeyValuePair<string, GameItem>(n, it));
        }



        private static GameItem PlHolder(string name, string id, Func<GameItem, bool> put)
        {
            GameItem c = ModHelper.SpawnItem(id);
            if (c == null) { _ftBad.Add("底：" + id + " 生成不了"); return null; }
            PlName(name, c);
            if (!put(c)) _ftBad.Add("底：" + name + " 摆不上");
            return c;
        }

        private static bool PlInto(GameItem it, GraphNodeStorage to)
        {
            if (it == null || to == null) return false;
            GameInventory was = it.parentInventory;
            try { GraphUtils.TryAcceptAll(to, it, -1); } catch (Exception e) { PlLine("注|放东西出错 " + e.GetType().Name); return false; }
            return it.parentInventory != null && it.parentInventory != was;
        }

        private static bool PlGear(GameItem it, int slot)
        {
            string why = "";
            bool force = GearWindow.DevForce;
            GearWindow.DevForce = true;
            Battle b = RunSession.Current;
            if (b != null && b.Player != null) b.Player.AP = b.Cfg.ActionPoints;
            try { return GearWindow.DevPut(slot, it, out why) && GearWindow.Items().Contains(it); }
            finally { GearWindow.DevForce = force; }
        }

        private static bool PlGround(GameItem it) { return it != null && GameBridge.DevToGround(it, _pl.Select(x => x.Value).ToArray()); }

        private static GameItem PlBag()
        {
            GameItem have = FtE.afterhourPocketSlotInvBackpack.childItem;
            return have ?? PlHolder("底-背包", "backpack_large", c => PlInto(c, FtE.afterhourPocketSlotInvBackpack));
        }


        private static GameItem PlPrepare(string spot)
        {
            switch (spot)
            {
                case "背心格": return PlHolder("底-背心", Abilities.FirstAidVestId, c => PlGear(c, GearWindow.FirstArmorSlot));
                case "包里": return PlBag();
                case "额外口袋包里": return PlHolder("底-额外口袋里的背包", "backpack_medium_military", c => PlInto(c, _plExtra));
                case "地面包里": return PlHolder("底-地上的挎包", "satchel", PlGround);
                case "别房地上包里":
                    return PlHolder("底-别房的挎包", "satchel", c => { PlGround(c); bool ok = RunSession.DevPlStash(c); if (ok) _plStashed.Add(c); return ok; });
                case "箱窗包里": return PlHolder("底-箱窗里的挎包", "satchel", c => PlInto(c, LootWindow.IsOpen ? LootWindow.DevGrid : null));
                case "缴窗包里": return PlHolder("底-缴窗里的挎包", "satchel", PlSneakIn);
                case "锁箱里": return PlHolder("底-锁箱", "sec_box", c => PlInto(c, FtE.afterhourPocketSlotInvRight) || PlGround(c));
            }
            return PlPrepareMore(spot);
        }


        private static bool PlSneakIn(GameItem it)
        {
            while (!CaptureWindow.DevSneakIn(it))
            {
                GameItem old = CaptureWindow.IsOpen ? CaptureWindow.DevGrid.childItems.FirstOrDefault(x => x != null && PlNameOf(x) == null) : null;
                if (old == null) return false;
                old.Destroy();
                if (old.parentInventory == (GameInventory)CaptureWindow.DevGrid) return false;
            }
            return true;
        }

        private static bool PlPut(string spot, GameItem it, GameItem holder)
        {
            EmporiumEntry e = FtE;
            string why;
            switch (spot)
            {
                case "手0": return PlGear(it, 0);
                case "手1": return PlGear(it, 1);
                case "甲1": return PlGear(it, GearWindow.FirstArmorSlot);
                case "甲2": return PlGear(it, GearWindow.FirstArmorSlot + 1);
                case "辅1": return PlGear(it, GearWindow.FirstUtilitySlot);
                case "辅2": return PlGear(it, GearWindow.FirstUtilitySlot + 1);
                case "背心格": return holder != null && PlInto(it, FtVest(holder));
                case "背包槽": return PlInto(it, e.afterhourPocketSlotInvBackpack);
                case "口袋1": return PlInto(it, e.afterhourPocketSlotInvLeft);
                case "口袋2": return PlInto(it, e.afterhourPocketSlotInvRight);
                case "额外口袋": return PlInto(it, _plExtra);
                case "锁箱里":
                    if (holder == null) return false;
                    if (DevSpots.LockedShut(holder)) LockHelper.UnlockContainer(holder);
                    bool ok = PlInto(it, holder);
                    LockHelper.LockUpContainer(holder);
                    return ok && DevSpots.BehindLock(it);
                case "地面": return PlGround(it);
                case "店里": return PlInto(it, e.invElement);
                case "悬空": return true;
                case "销毁格": return TrashWindow.DevPut(it, out why);
                case "箱窗": return PlInto(it, LootWindow.IsOpen ? LootWindow.DevGrid : null);
                case "缴窗": return PlSneakIn(it);
                case "别房地上":
                    PlGround(it);
                    if (!RunSession.DevPlStash(it)) return false;
                    _plStashed.Add(it);
                    return true;
                case "被夺":
                    PlGround(it);
                    RunSession.DevFateTakeAway(it, 90001);
                    return it.parentInventory == null;
                default: return holder != null && PlPutMore(spot, it, holder);
            }
        }

        private static bool PlDead(GameItem it) { return it == null || FtDead(it); }

        private static void PlDrop(string name)
        {
            foreach (KeyValuePair<string, GameItem> kv in _pl.Where(x => x.Key == name || x.Key.StartsWith(name + "/", StringComparison.Ordinal)).ToList())
            {
                _pl.Remove(kv);
                PlKill(kv.Value);
            }
        }

        private static void PlKill(GameItem it)
        {
            if (it == null) return;
            if (_plStashed.Remove(it)) RunSession.DevPlUnstash(it);
            RunSession.DevPlForgetTaken(it);
            if (FtDead(it)) return;
            ProbeLog.Try("位置快照：删掉", () => it.Destroy());
        }

        private static void PlClear()
        {
            foreach (KeyValuePair<string, GameItem> kv in _pl.AsEnumerable().Reverse().ToList()) PlKill(kv.Value);
            _pl.Clear();
            EmporiumEntry e = FtE;
            foreach (GameSlotInventory s in new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight, _plExtra })
                if (s != null && s.childItem != null) _ftBad.Add("清不干净：" + s.childItem.identifier);
            if (GearWindow.Items().Count > 0) _ftBad.Add("装备格清不干净：" + string.Join("、", GearWindow.Items().Select(x => x.identifier).ToArray()));
        }

        private static void PlSetup()
        {
            FtNeed(RunSession.Active, "没到夜行地点");
            if (!GnReset()) { _ftBad.Add(_why); return; }
            _room = "places";
            RatPlainNight();
            TakePerks();
            EmporiumEntry e = FtE;
            foreach (GameSlotInventory s in new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
            {
                GameItem c = s.childItem;
                if (c == null) continue;
                if (_ftShop.Contains(c)) GraphUtils.TryAcceptAll(e.invElement, c, -1);
                if (s.childItem != null) s.childItem.Destroy();
            }
            e.selectedBackpack = null;
            UnityEngine.Random.InitState(1083);
            RunSession.DevFateSeed(1083);
            _plExtra = new GameSlotInventory();
            var row = e.afterhourPocketSlotInvLeft.parent as MachineryPanelRow;
            FtNeed(row != null && row.Attach(_plExtra) && DevSpots.ExtraPockets().Contains(_plExtra), "额外口袋挂不上");
            RunSession.DevReloadCarried();
            e.Validate(true);
        }



        private static void PlLine(string s) { ProbeLog.Line("[位置快照] " + Clean2(s)); }
        private static string Clean2(string s) { return (s ?? "").Replace('\r', ' ').Replace('\n', ' '); }

        private static string PlNameOf(GameItem it)
        {
            foreach (KeyValuePair<string, GameItem> kv in _pl) if (kv.Value == it) return kv.Key;
            return null;
        }


        private static string PlNames(IEnumerable<GameItem> items)
        {
            if (items == null) return "空表(null)";
            return string.Join(",", items.Where(x => x != null).Select(PlNameOf).Where(n => n != null).ToArray());
        }

        private static string PlSorted(IEnumerable<GameItem> items)
        {
            var set = new HashSet<GameItem>(items);
            return string.Join(",", _pl.Where(x => set.Contains(x.Value)).Select(x => x.Key).ToArray());
        }

        private static Func<GameItem, bool> Rule(PlaceRule ask) { return it => ItemPlaces.Is(ask, it); }
        private static void S(string row, Func<GameItem, bool> ask) { T(row, () => string.Join(",", _pl.Where(x => !PlDead(x.Value) && ask(x.Value)).Select(x => x.Key).ToArray())); }
        private static void B(string row, Func<IEnumerable<GameItem>> ask) { T(row, () => PlNames(ask())); }
        private static void H(string row, Func<IEnumerable<GameItem>> ask) { T(row, () => PlSorted(ask())); }
        private static void T(string row, Func<string> ask) { _plAsk.Add(new KeyValuePair<string, Func<string>>(row, ask)); }

        private static List<GameItem> PlVanilla() { return FtE.GetAllAfterhourOwnedItems() ?? new List<GameItem>(); }

        private static void PlAsks()
        {
            _plAsk.Clear();
            T("在哪", () => string.Join(",", _pl.Where(x => !PlDead(x.Value)).Select(x => x.Key + ":" + GameBridge.DevPlWhere(x.Value)).ToArray()));

            S("GunShown", RunSession.DevPlGunShown);
            S("MagRefund", Rule(PlaceRules.MagRefund));
            S("GunOnBoard", Rule(PlaceRules.GunOnBoard));
            S("GunCareBack", Rule(PlaceRules.GunCareBack));
            S("CareRedraw", it => RunSession.DevPlCareRedraw(it, "结算窗口"));
            S("CareRedrawBoard", it => RunSession.DevPlCareRedraw(it, "目标板"));
            S("RoundsTopUp", GameBridge.DevPlTopUp);
            S("ShelfIn", Rule(PlaceRules.ShelfIn));
            S("ShelfKeep", Rule(PlaceRules.ShelfKeep));
            S("PresetFromStore", Rule(PlaceRules.PresetFromStore));
            S("CleanOnBody", Rule(PlaceRules.CleanOnBody));
            S("CleanAnywhere", Rule(PlaceRules.CleanAnywhere));
            S("CasePageBack", Rule(PlaceRules.CasePageBack));
            S("ShelfSweep", Rule(PlaceRules.ShelfSweep));
            S("CellTakenOut", Rule(PlaceRules.CellTakenOut));
            S("NotLocked", Rule(PlaceRules.NotLocked));
            S("NotLockedMain", Rule(PlaceRules.NotLockedMain));
            S("ShockSlotFree", Rule(PlaceRules.ShockSlotFree));
            S("ReleaseQuiet", Rule(PlaceRules.ReleaseQuiet));
            S("PresetDone", Rule(PlaceRules.PresetDone));
            S("RescueHolder", Rule(PlaceRules.RescueHolder));
            S("Stealable", it => { Carried c = GameBridge.DevPlBook(new[] { it }); return c.Book.Kinds.Any(k => GameBridge.HasOnBody(c, k)); });
            S("GiveOne", Rule(PlaceRules.GiveOne));
            S("CutPick", Rule(PlaceRules.CutPick));
            S("GoodsInside", Rule(PlaceRules.GoodsInside));
            S("PackGone", Rule(PlaceRules.PackGone));
            S("CasingUse", GameBridge.DevPlCasing);
            S("LaserUse", GameBridge.LaserPenCarried);
            S("DoubleUse", Rule(PlaceRules.DoubleUse));
            S("ReturnSpot", Rule(PlaceRules.ReturnSpot));
            S("ShelfOnGround", Rule(PlaceRules.ShelfOnGround));
            S("OwnerOnGround", Rule(PlaceRules.OwnerOnGround));
            S("AmmoNext", it => GameBridge.DevPlNextAmmo(GameBridge.DevPlBook(new[] { it })).Count > 0);
            S("DangerStill", Rule(PlaceRules.DangerStill));
            S("回得来", DevSpots.ComesHome);

            B("KitAtDoor", () => ItemPlaces.Ask(PlaceRules.KitAtDoor).List(GameBridge.Countable));
            H("StartSet", () => ItemPlaces.List(PlaceRules.StartSet));
            S("FoundNow", GameBridge.DevPlFound);
            B("LooseNow", () => ItemPlaces.Ask(PlaceRules.LooseNow).List(GameBridge.Countable));
            B("Bottles", () => ItemPlaces.List(PlaceRules.Bottles));
            T("Fabric", () => string.Join(",", GameBridge.FabricPcts().Select(x => x.ToString()).ToArray()));
            T("KeyCard", () => string.Join(",", GameBridge.CountKeyCards().Select(x => x.ToString()).ToArray()));
            T("Grenade25", () => string.Join(",", GameBridge.CountGrenades25By().Select(x => x.ToString()).ToArray()));
            foreach (KeyValuePair<string, string> t in PlTools())
            {
                string id = t.Value;
                B("RubbleTool:" + t.Key, () => new[] { RunSession.DevPlLoose(id) });
                T("Tool:" + t.Key, () => RunSession.DevPlHas(id) ? "有" : "没有");
            }
            B("SpareCell", GameBridge.DevPlCells);
            B("PartsOnTrip", () => new[] { GameBridge.FindGunPart(true) });
            T("PartsOnTrip:数", () => GameBridge.CountCarriedGunParts().ToString());
            T("PartsInStore:挑", () => PlNameOf(GameBridge.FindGunPart()) ?? "没有或店里原有的");
            T("PartsInStore:数", () => GameBridge.CountGunParts().ToString());
            B("Casings", GameBridge.DevPlCasings);
            T("Casings:数", () => GameBridge.CountCasings().ToString());
            T("ClimbLight", () => RunSession.DevPlLight() ?? "没有");
            T("LaserPens", () => GameBridge.HasLaserPen() ? "有" : "没有");
            T("MissOther:未携带", PlMissing);
            T("AnyGear", () => GameBridge.CarriesGear() ? "有" : "没有");
            T("PresetSave", () => string.Join(",", GameBridge.CarriedEntries().Select(x => x.Id + "@" + x.Slot + "x" + x.Count).ToArray()));
            T("CaseOwned", () => ItemPlaces.Ask(PlaceRules.CaseOwned).First(GearCase.Is) != null ? "有" : "没有");
            B("Scanners", () => ItemPlaces.List(PlaceRules.Scanners));
            T("StorageBay", () => RunSession.DevPlBayLetsGo() ? "放行" : "不让");
            T("ScarfEver", () => ScarfSeller.ScarfAnywhere() ? "有" : "没有");
            B("LiningScan", () => ItemPlaces.List(PlaceRules.LiningScan));
            T("Premium", () => Aftermath.CarriedValue().ToString());
            H("KeepsakeRoots", RunSession.DevPlRoots);
            B("GatePass", () => ItemPlaces.Ask(PlaceRules.GatePass).List(x => x.identifier == KeyCards.PassId));
            H("KeepsakeOnGround", () => ItemPlaces.List(PlaceRules.KeepsakeOnGround));
            H("KitHeld", () => ItemPlaces.List(PlaceRules.KitHeld));
            H("AllyPacks", () => ItemPlaces.List(PlaceRules.AllyPacks));
            H("ToyHeld", () => ItemPlaces.List(PlaceRules.ToyHeld));
            H("HonedOut", () => ItemPlaces.List(PlaceRules.HonedOut));
            H("Machines", () => ItemPlaces.List(PlaceRules.Machines));
            B("ShelfBaseline", () => ItemPlaces.List(PlaceRules.ShelfBaseline));
            B("DataRecItems", () => ItemPlaces.List(PlaceRules.DataRecItems));
            B("FateOutside", () => ItemPlaces.List(PlaceRules.FateOutside));
            B("LoadFix", () => ItemPlaces.List(PlaceRules.LoadFix));
            B("ArmOwned", MyArm.Everything);
            B("DevList", () => ItemPlaces.List(PlaceRules.DevList));
            B("MentorPapers", () => ItemPlaces.List(PlaceRules.MentorPapers));
        }

        private static List<KeyValuePair<string, string>> PlTools()
        {
            var l = new List<KeyValuePair<string, string>>();
            foreach (string[] k in new[] { new[] { "撬棍", Abilities.CrowbarId }, new[] { "线缆", "wire" }, new[] { "剪线钳", Alarms.WireCutterId }, new[] { "X光", GameBridge.XrayScannerId },
                new[] { "手电", Abilities.FlashlightId }, new[] { "小垃圾", "nuts_metal" }, new[] { "织物", LiningRepair.FabricId } })
                l.Add(new KeyValuePair<string, string>(k[0], k[1]));
            return l;
        }

        private static string PlMissing() { return string.Join("/", GameBridge.MissingKit(true, Sites.All.First(s => s.Bring.Ids.Length > 0).Bring).ToArray()); }

        private static List<string> PlAnswers()
        {
            var l = new List<string>();
            foreach (KeyValuePair<string, Func<string>> q in _plAsk)
            {
                string a;
                try { a = q.Value() ?? "空"; }
                catch (Exception e) { a = "!" + e.GetType().Name; }
                l.Add(q.Key + "=" + a);
            }
            return l;
        }




        private static void PlFacts(string head)
        {
            string s = string.Join(";", FcRead(PlFactName, _pl.Select(x => x.Value).ToList(), true).Select(x => x.Key + "=" + x.Value).ToArray());
            PlLine("实|" + head + (s == _plFacts ? "同上" : s));
            _plFacts = s;
            _plRows++;
        }

        private static string PlFactName(GameItem it)
        {
            string n = PlNameOf(it);
            if (n != null) return n;
            int at = _plOther.IndexOf(it);
            if (at < 0) { at = _plOther.Count; _plOther.Add(it); }
            return "原有" + at;
        }

        private static List<string> PlBase(string where, string spot)
        {
            PlFacts("底|" + where + "|" + spot + "|");
            List<string> l = PlAnswers();
            PlLine("底|" + where + "|" + spot + "|" + string.Join(";", l.ToArray()));
            _plRows++;
            return l;
        }


        private static void PlSingle(string where, string spot)
        {
            PlClear();
            GameItem holder = PlPrepare(spot);
            List<string> floor = PlBase(where, spot);
            bool first = true;
            GridShape room = null;
            foreach (string kind in _plKinds)
            {
                if (spot.EndsWith("锁箱里", StringComparison.Ordinal) && !first)
                {
                    PlClear();
                    holder = PlPrepare(spot);
                }
                first = false;
                string head = "单|" + where + "|" + spot + "|" + kind + "|";
                GameItem it = PlSpawn(kind, kind);
                if (it == null) { PlLine(head + "生成不了"); _plRows++; continue; }
                if (!PlPut(spot, it, holder))
                {
                    if (spot.EndsWith("锁箱里", StringComparison.Ordinal) && holder != null && holder.parentInventory != null && (it.modifiedShape ?? it.shape).width * (it.modifiedShape ?? it.shape).height == 1) _ftBad.Add("锁箱里放不进只占一格的 " + kind);
                    if (_plFits.Contains(spot + "|" + kind)) _ftBad.Add(spot + " 原来放得进 " + kind + "，这次放不进");
                    if (holder != null) PlLine("注|放不进|" + spot + "|" + kind + "|它占 " + GameBridge.DevShapeText(it.modifiedShape ?? it.shape) + "|里面 " + GameBridge.DevShapeText(room));
                    PlLine(head + "放不进");
                    _plRows++;
                    PlDrop(kind);
                    continue;
                }
                _plFits.Add(spot + "|" + kind);
                GameGridInventory grid = holder != null ? it.parentInventory as GameGridInventory : null;
                if (grid != null) room = grid.inventoryShape;
                PlFacts(head);
                PlLine(head + string.Join(";", PlAnswers().Where(a => !floor.Contains(a)).ToArray()));
                _plRows++;
                if ((kind == "手枪弹" || kind == "电池") && GearWindow.Items().Count == 0) PlWithGuns(where, spot, kind);
                if (!PlDead(it) && (kind == "绷带" || kind == "零食" || kind == "零嚼" || kind == "能量饮料")) PlTakeOne("单扣|" + where + "|" + spot + "|" + kind + "|", new[] { it });
                PlDrop(kind);
            }
            PlClear();
        }


        private static void PlWithGuns(string where, string spot, string kind)
        {
            GameItem gun = ModHelper.SpawnItem("handmade_pistol"), zap = ModHelper.SpawnItem("tazer");
            PlName("手上的枪", gun);
            PlName("手上的电击枪", zap);
            bool ok = PlGear(gun, 0) & PlGear(zap, 1);
            if (!ok) _ftBad.Add(where + " " + spot + "：枪拿不到手上");
            PlFacts("单带枪|" + where + "|" + spot + "|" + kind + "|");
            PlLine("单带枪|" + where + "|" + spot + "|" + kind + "|" + (ok ? PlMissing() : "枪拿不到手上"));
            _plRows++;
            PlDrop("手上的枪");
            PlDrop("手上的电击枪");
        }


        private static void PlTakeOne(string head, IList<GameItem> order)
        {
            foreach (GameItem it in order) it.SetUnitCount(2);
            Carried c = GameBridge.DevPlBook(order);
            if (c.Book.Kinds.Count == 0) return;
            ItemKind kind = c.Book.Kinds.First();
            PlFacts(head);
            GameBridge.GivingItem = null;
            GameBridge.ConsumeGiven(c, kind);
            string gave = string.Join(",", order.Where(x => PlDead(x) || x.unitCount != 2).Select(PlNameOf).ToArray());
            foreach (GameItem it in order) if (!PlDead(it)) it.SetUnitCount(2);
            string picked = "";
            if (order.Count > 1)
            {
                GameBridge.GivingItem = order[1];
                GameBridge.ConsumeGiven(GameBridge.DevPlBook(order), kind);
                GameBridge.GivingItem = null;
                picked = "GiveOne点后面=" + string.Join(",", order.Where(x => PlDead(x) || x.unitCount != 2).Select(PlNameOf).ToArray()) + ";";
                foreach (GameItem it in order) if (!PlDead(it)) it.SetUnitCount(2);
            }
            GameItem from, got = GameBridge.TakeStolen(GameBridge.DevPlBook(order), kind, out from);
            PlLine(head + "GiveOne=" + gave + ";" + picked + "Stealable=" + (from == null ? "" : PlNameOf(from)));
            _plRows++;
            if (got != null && !order.Contains(got)) PlKill(got);
        }





        private static void PlReal()
        {
            var asks = new List<KeyValuePair<string[], Func<GameItem, string>>>();
            Action<string, string[], Func<GameItem, string>> add = (ask, kinds, run) => { foreach (string k in kinds) asks.Add(new KeyValuePair<string[], Func<GameItem, string>>(new[] { k, ask }, run)); };
            add("PlanCaseDrop", new[] { "装备箱", "撬棍" }, it => RunSession.DevPlCaseDrop() ? "放" : "不放");
            add("RescueHolder", new[] { "挎包里有绷带", "枪带消音器" }, it => RunSession.DevPlRescue(it) ? "挪" : "不挪");
            add("MagRefund", new[] { "枪带消音器" }, PlRefund);
            add("ShelfIn", new[] { "绷带", "匕首带织物" }, it => RunSession.DevPlShelfReal(it) ? "登记" : "不登记");
            add("LoseAll", new[] { "绷带", "门禁卡", "枪带消音器", "挎包里有绷带" }, it => { RunSession.DevPlLoseCarried(); return "留下 " + PlAlive(); });
            add("GatePass", new[] { "绷带", "门禁卡" }, it => { RunSession.DevPlCollectPasses(); return "留下 " + PlAlive(); });
            foreach (string spot in PlBoard.Concat(PlRoom).Distinct())
                foreach (KeyValuePair<string[], Func<GameItem, string>> a in asks)
                {
                    PlClear();
                    GameItem holder = PlPrepare(spot), it = PlSpawn(a.Key[0], a.Key[0]);
                    if (it == null) continue;
                    if (!PlPut(spot, it, holder))
                    {
                        if (_plFits.Contains(spot + "|" + a.Key[0])) _ftBad.Add("真跑：" + spot + " 原来放得进 " + a.Key[0] + "，这次放不进");
                        continue;
                    }

                    if (spot == "锁箱里" && a.Key[0] == "枪带消音器" && a.Key[1] == "RescueHolder") continue;
                    string head = "真|" + spot + "|" + a.Key[0] + "|" + a.Key[1] + "|";
                    PlFacts(head);
                    string got;
                    try { got = a.Value(it); } catch (Exception e) { got = "!" + e.GetType().Name; _ftBad.Add(head + e.Message); }
                    PlLine(head + got);
                    _plRows++;
                }
            PlClear();
        }


        private static string PlRefund(GameItem gun)
        {
            var was = new HashSet<GameItem>(PlVanilla());
            bool back = RunSession.DevPlRefund(gun);
            foreach (GameItem it in PlVanilla()) if (it != null && !was.Contains(it)) it.Destroy();
            return back ? "退" : "不退";
        }

        private static void PlEverywhere(string kind)
        {
            int n = PlFill(kind);
            PlFacts("全|" + kind + "|");
            PlLine("全|" + kind + "|摆上 " + n + "|" + string.Join(";", PlAnswers().ToArray()));
            _plRows++;
            PlPeel(kind);
            PlFill(kind);
            PlFacts("全扣|" + kind + "|LoseAll|");
            RunSession.DevPlLoseCarried();
            PlLine("全扣|" + kind + "|LoseAll 留下|" + PlAlive());
            _plRows++;
            if (kind == "门禁卡")
            {
                PlFill(kind);
                PlFacts("全扣|" + kind + "|GatePass|");
                RunSession.DevPlCollectPasses();
                PlLine("全扣|" + kind + "|GatePass 留下|" + PlAlive());
                _plRows++;
            }
            PlClear();
        }

        private static string PlAlive() { return string.Join(",", _pl.Where(x => !PlDead(x.Value)).Select(x => x.Key).ToArray()); }

        private static int PlFill(string kind)
        {
            PlClear();
            int n = 0;
            foreach (string spot in PlBoard)
            {

                if (spot == "背包槽" || spot == "额外口袋" || spot == "甲1" || spot == "悬空") continue;
                GameItem holder = PlPrepare(spot);
                GameItem it = PlSpawn(spot + "的" + kind, kind);
                if (it == null) continue;
                if (PlPut(spot, it, holder)) n++; else PlDrop(spot + "的" + kind);
            }
            return n;
        }


        private static void PlPeel(string kind)
        {
            Action act = null;
            string tool = PlTools().Where(x => x.Key == kind).Select(x => x.Value).FirstOrDefault();
            if (kind == "织物") act = GameBridge.ConsumeFabric;
            else if (kind == "钥匙卡") act = () => GameBridge.ConsumeKeyCard(0);
            else if (kind == "榴弹") act = () => GameBridge.ConsumeGrenade25((AmmoKind)Math.Max(0, Array.FindIndex(GameBridge.CountGrenades25By(), x => x > 0)));
            else if (kind == "弹壳") act = () => GameBridge.ConsumeCasings(Abilities.CasingsPerHandful);
            else if (kind == "枪械零件") act = () => { GameItem p = GameBridge.FindGunPart(true); if (p != null) p.Destroy(); };
            else if (tool != null) act = () => { GameItem p = RunSession.DevPlLoose(tool); if (p != null) p.Destroy(); };
            if (act == null) return;
            var order = new List<string>();
            for (int i = 0; i < 60; i++)
            {
                List<string> was = PlState();
                act();
                List<string> now = PlState();
                string diff = string.Join("+", was.Except(now).Select(x => x.Substring(0, x.LastIndexOf('×'))).Distinct().ToArray());
                if (diff == "") break;
                if (order.Count == 0 || order[order.Count - 1] != diff) order.Add(diff);
            }
            PlLine("剥|" + kind + "|" + string.Join(" > ", order.ToArray()) + "|剩 " + PlAlive());
            _plRows++;
        }

        private static List<string> PlState()
        {
            return _pl.Where(x => !PlDead(x.Value)).Select(x => x.Key + "×" + x.Value.unitCount + "/" + PlUses(x.Value)).ToList();
        }

        private static string PlUses(GameItem it)
        {
            int left, max;
            return (GameBridge.RoundsLeft(it, out left, out max) ? left.ToString() : "") + (it.identifier == LiningRepair.FabricId ? "%" + LiningRepair.FabricPct(it) : "") + "把" + GameBridge.Handfuls(it);
        }


        private static void PlMix()
        {
            for (int from = 0; from < _plKinds.Count; from += 12)
            {
                PlClear();
                GameItem bag = PlBag();
                foreach (string kind in _plKinds.Skip(from).Take(12))
                {
                    GameItem it = PlSpawn(kind, kind);
                    if (it != null && !PlInto(it, bag) && !PlGround(it)) { _ftBad.Add("混摆放不下 " + kind); PlDrop(kind); }
                }
                PlFacts("混|" + from + "|");
                PlLine("混|" + from + "|" + string.Join(";", PlAnswers().ToArray()));
                _plRows++;
            }
            PlClear();
        }

        private static void PlPairs()
        {
            string[] spots = { "手0", "辅1", "背心格", "包里", "口袋1", "额外口袋", "锁箱里", "地面", "店里" };
            foreach (string kind in new[] { "手枪弹", "绷带", "零食", "撬棍" })
                for (int i = 0; i < spots.Length; i++)
                    for (int j = i + 1; j < spots.Length; j++)
                    {
                        PlClear();
                        var at = new List<GameItem>();
                        foreach (string spot in new[] { spots[i], spots[j] })
                        {
                            GameItem holder = PlPrepare(spot), it = PlSpawn(spot, kind);
                            if (it != null && PlPut(spot, it, holder)) at.Add(it); else PlDrop(spot);
                        }
                        if (at.Count < 2) continue;
                        foreach (GameItem[] order in new[] { new[] { at[0], at[1] }, new[] { at[1], at[0] } })
                        {
                            string head = "两两|" + kind + "|" + PlNameOf(order[0]) + " 先于 " + PlNameOf(order[1]) + "|";
                            if (kind == "手枪弹" || kind == "撬棍") PlFacts(head);
                            if (kind == "手枪弹") { PlLine(head + "AmmoNext=" + PlNames(GameBridge.DevPlNextAmmo(GameBridge.DevPlBook(order)))); _plRows++; }
                            else if (kind == "撬棍") { PlLine(head + "RubbleTool=" + PlNames(new[] { RunSession.DevPlLoose(Abilities.CrowbarId) })); _plRows++; }
                            else PlTakeOne(head, order);
                        }
                    }
            PlClear();
        }
    }
}
#endif
