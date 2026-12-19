
using System.Collections.Generic;
using System;
using NightRun.Rules;
#if !NR_RELEASE
using NightRunShared;
#endif
using UnityEngine.EventSystems;
using UnityEngine;

namespace NightRun
{


















    internal static partial class DevInspect
    {
        private static GameItem _shMachete, _shShiv, _shKnife, _shBandage, _shAmmo, _shSnack, _shBay, _shPack;
        private static GameInventory _shShivInv, _shKnifeInv, _shMacheteInv;
        private static int _shShivX, _shShivY, _shKnifeX, _shKnifeY, _shMacheteX, _shMacheteY;
        private static Func<GameItem, GameInventory, bool> _shGroundFunc, _shPocketFunc, _shBackpackSlotFunc;
        private static bool _shRefuseOk, _shPutBackOk, _shBayOk;
        private static string _shBayNote = "";
        private static Vector2 _shMainPos;
        private static GameItem _shTank;
        private static string _shTankNote = "", _shTankSpot = "";

        private static readonly List<KeyValuePair<GameItem, string>> _shOthers = new List<KeyValuePair<GameItem, string>>();
        private static string _shRefuseNote = "", _shJuggleWhere = "";
        private static Dictionary<string, int> _shBaseFull, _shBaseStore;
        private static GameItem _shGun, _shSpare, _shMag, _shBox, _shFanny, _shPlain2, _shLate;
        private static string _shBoxNote = "", _shBoxNote2 = "", _shLateNote = "";
        private static bool _shBoxOk, _shLateOk;
        private static readonly List<KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>>> _shBoxInner = new List<KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>>>();
        private static int _shFreed;
        private static string _shGunWhere = "", _shMagNote = "";
        private static bool _shMagOk;
        private static List<KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>>> _shGunInner;

        private static bool InStore(GameItem it)
        {
            return it != null && new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false)).Contains(it);
        }

        private static bool OnGround(GameItem it) { return it != null && EmporiumEntry.Instance.afterhourInventory.childItems.Contains(it); }

        private static bool OnBody(GameItem it) { return it != null && new List<GameItem>(EmporiumEntry.Instance.GetAllAfterhourOwnedItems()).Contains(it); }


        private static bool UnderMain(GameItem it)
        {
            GameGridInventory main = EmporiumEntry.Instance.invElement;
            GameInventory inv = it != null ? it.parentInventory : null;
            for (int d = 0; inv != null && d < 12; d++)
            {
                if (inv == (GameInventory)main) return true;
                GameItem owner = inv.GetParentItem();
                if (owner == null) return false;
                inv = owner.parentInventory;
            }
            return false;
        }


        private static bool InShelf(GameItem it) { return it != null && StoreShelf.IsOpen && UnderMain(it); }


        private static bool ShelfClearOfBag()
        {
            PixelWindow w = StoreShelf.DevWindow, bag = EmporiumEntry.Instance.afterhourWindow;
            return w != null && w.rectTransform.anchoredPosition.y - w.heightPixels >= bag.rectTransform.anchoredPosition.y - 0.5f;
        }

        private static string ShSpot(GameItem it)
        {
            GameInventory inv = it.parentInventory;
            return (inv != null ? inv.GetHashCode().ToString() : "无") + "@" + StoreShelf.PosX(it) + "," + StoreShelf.PosY(it);
        }


        private static string ShChain(GameItem it)
        {
            var parts = new List<string>();
            GameInventory inv = it != null ? it.parentInventory : null;
            for (int d = 0; inv != null && d < 12; d++)
            {
                GameItem owner = inv.GetParentItem();
                if (owner == null) { parts.Add(HomeReturn.PlaceName(inv) + (inv == (GameInventory)EmporiumEntry.Instance.invElement ? "=主库存" : "")); break; }
                parts.Add(owner.identifier);
                inv = owner.parentInventory;
            }
            return "在 " + string.Join(" ← ", parts.ToArray());
        }


        private static void ShSnapOthers()
        {
            _shTankSpot = _shTank != null ? ShSpot(_shTank) : "";
            _shOthers.Clear();
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                if (it != null && it.parentInventory != null && !UnderMain(it)) _shOthers.Add(new KeyValuePair<GameItem, string>(it, ShSpot(it)));
        }


        private static string ShOthersStill(out bool ok)
        {
            var moved = new List<string>();
            foreach (KeyValuePair<GameItem, string> kv in _shOthers)
            {
                GameItem it = kv.Key;
                if (it == null) { moved.Add("(没了)"); continue; }
                if (ShSpot(it) != kv.Value) moved.Add(it.identifier + " " + kv.Value + "→" + ShSpot(it));
            }

            bool tankStill = _shTank != null && ShSpot(_shTank) == _shTankSpot && !OnBody(_shTank);
            ok = moved.Count == 0 && _shOthers.Count > 0 && tankStill;
            return "机器里的水：" + _shTankNote + "，现在" + (_shTank != null ? ShChain(_shTank) : "没了") + "，一格没动 " + tankStill + "；主库存以外的 " + _shOthers.Count + " 件" + (moved.Count == 0 ? "一件没动" : "!!挪了 " + moved.Count + " 件：" + string.Join("、", moved.GetRange(0, Math.Min(8, moved.Count)).ToArray()));
        }


        private static Dictionary<string, int> ShCounts(bool storeOnly)
        {
            var d = new Dictionary<string, int>();
            var seen = new HashSet<GameItem>();
            Action<GameItem> add = null;
            add = it =>
            {
                if (it == null || !seen.Add(it)) return;
                if (GameBridge.CanEquip(it)) { int n; d.TryGetValue(it.identifier, out n); d[it.identifier] = n + Math.Max(1, it.unitCount); }
                foreach (GameItem c in it.FindAllChildItems()) add(c);
            };
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, !storeOnly)) add(it);
            if (!storeOnly)
            {
                foreach (GameItem it in GearWindow.Items()) add(it);
                foreach (GameItem it in StoreShelf.DevItems()) add(it);
            }
            return d;
        }

        private static string ShDiff(Dictionary<string, int> want, Dictionary<string, int> now)
        {
            var bad = new List<string>();
            foreach (KeyValuePair<string, int> kv in want) { int n; now.TryGetValue(kv.Key, out n); if (n != kv.Value) bad.Add(kv.Key + " 原 " + kv.Value + " 现 " + n); }
            foreach (KeyValuePair<string, int> kv in now) if (!want.ContainsKey(kv.Key)) bad.Add(kv.Key + " 原 0 现 " + kv.Value);
            return bad.Count == 0 ? "" : string.Join("；", bad.ToArray());
        }


        private static string ShConserve(bool storeOnly, out bool ok)
        {
            string diff = ShDiff(storeOnly ? _shBaseStore : _shBaseFull, ShCounts(storeOnly));
            ok = diff == "";
            return "物品守恒（" + (storeOnly ? "只数店里" : "店里加外出加装备格加窗口") + "，" + (storeOnly ? _shBaseStore : _shBaseFull).Count + " 种编号）" + (ok ? "逐编号相等" : "!!不等：" + diff);
        }

        private static bool ShSamePlace(GameItem it, GameInventory inv, int x, int y)
        {
            return it != null && it.parentInventory == inv && StoreShelf.PosX(it) == x && StoreShelf.PosY(it) == y;
        }


        private static bool ShSetup()
        {
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            string w;

            foreach (GameItem g0 in new List<GameItem>(EmporiumEntry.Instance.afterhourInventory.childItems)) if (g0 != null) g0.Destroy();
            if (EmporiumEntry.Instance.afterhourInventory.childItems.Count > 0) return Fail("地面清不空");
            RunSession.DevReloadCarried();
            _shShiv = GameBridge.DevStoreGive("glass_shard_shiv", out w); if (_shShiv == null) return Fail(w);
            _shBandage = GameBridge.DevStoreGive("bandage_item", out w); if (_shBandage == null) return Fail(w);
            _shAmmo = GameBridge.DevStoreGive("small_pistol_ammo", out w); if (_shAmmo == null) return Fail(w);
            _shSnack = GameBridge.DevStoreGive("li_eat_snackbar", out w); if (_shSnack == null) return Fail(w);
            _shBay = GameBridge.DevStoreGive("storage_bay", out w) ?? GameBridge.DevStoreGive("makeshift_storage_bay", out w);
            if (_shBay == null) return Fail(w);
            _shKnife = GameBridge.DevGiveInto(_shBay, "kitchen_knife", out w); if (_shKnife == null) return Fail(w);

            _shMachete = GameBridge.DevStoreGive("kitchen_cleaver", out w); if (_shMachete == null) return Fail(w);
            _shShivInv = _shShiv.parentInventory; _shShivX = StoreShelf.PosX(_shShiv); _shShivY = StoreShelf.PosY(_shShiv);
            _shKnifeInv = _shKnife.parentInventory; _shKnifeX = StoreShelf.PosX(_shKnife); _shKnifeY = StoreShelf.PosY(_shKnife);
            _shMacheteInv = _shMachete.parentInventory; _shMacheteX = StoreShelf.PosX(_shMachete); _shMacheteY = StoreShelf.PosY(_shMachete);
            EmporiumEntry e = EmporiumEntry.Instance;
            _shMainPos = e.invWindow.rectTransform.anchoredPosition;

            _shFreed = 0;
            _shBoxInner.Clear();
            _shPack = ModHelper.SpawnItem("backpack_medium");
            if (_shPack == null) return Fail("背包生成失败");
            e.afterhourPocketSlotInvBackpack.TryAcceptAll(_shPack);
            if (e.afterhourPocketSlotInvBackpack.childItem != _shPack) return Fail("背包放不进背包槽");
            _shGun = ModHelper.SpawnItem("handmade_pistol");
            if (_shGun == null) return Fail("测试枪生成失败");
            if (!GameBridge.DevToGround(_shGun)) return Fail("测试枪放不到地面上");
            _shGunWhere = "地面";
            if (!OnBody(_shGun)) return Fail("测试枪放不下");
            foreach (GameItem c in new List<GameItem>(_shGun.FindAllChildItems()))
                if (c.identifier.StartsWith("mag_")) { GraphUtils.TryAcceptAll(_shPack, c, -1); }
            _shSpare = ModHelper.SpawnItem("mag_22");
            if (_shSpare == null) return Fail("备用弹匣生成失败");
            GraphUtils.TryAcceptAll(_shPack, _shSpare, -1);
            _shMag = GameBridge.DevStoreGive("mag_22", out w); if (_shMag == null) return Fail(w);

            _shBox = ModHelper.SpawnItem("med_box"); _shFanny = ModHelper.SpawnItem("fanny_pack");
            if (_shBox == null || _shFanny == null) return Fail("容器生成失败");
            GameBridge.DevToGround(_shBox, _shFanny); GameBridge.DevToGround(_shFanny, _shBox);
            _shBoxNote = "医疗舱物资箱" + (OnGround(_shBox) ? "在地面" : "!!没放上地面") + "，腰包" + (OnGround(_shFanny) ? "在地面" : "!!没放上地面");
            if (!OnGround(_shBox) && !OnGround(_shFanny)) return Fail("两个容器都放不上地面");
            _shPlain2 = ModHelper.SpawnItem("bandage_item");
            if (_shPlain2 == null) return Fail("对照绷带生成失败");
            GraphUtils.TryAcceptAll(_shPack, _shPlain2, -1);
            foreach (GameItem c in new[] { _shBox, _shFanny }) if (c != null) foreach (GameInventory gi in StoreShelf.DevInner(c)) _shBoxInner.Add(new KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>>(gi, gi.mayInventoryAddItemFunc));
            ProbeLog.Line("[开发] " + _shBoxNote + "；容器里的格子 " + _shBoxInner.Count + " 个");
            _shGunInner = new List<KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>>>();
            foreach (GameInventory gi in StoreShelf.DevInner(_shGun)) _shGunInner.Add(new KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>>(gi, gi.mayInventoryAddItemFunc));
            _shGroundFunc = e.afterhourInventory.mayInventoryAddItemFunc;
            _shPocketFunc = e.afterhourPocketSlotInvLeft.mayInventoryAddItemFunc;
            _shBackpackSlotFunc = e.afterhourPocketSlotInvBackpack.mayInventoryAddItemFunc;


            _shTank = null; _shTankNote = "";
            var machines = new List<GameItem>();
            var seenM = new List<string>();

            foreach (GameItem c in e.GetAllOwnedItems(false, false))
            {
                if (c == null || c.parentInventory == null) continue;
                GameItem m = c.parentInventory.GetParentItem();
                if (m == null || !m.IsGameItemType("MACHINE")) continue;
                if (!machines.Contains(m)) { machines.Add(m); seenM.Add(m.identifier + (UnderMain(m) ? "(在主库存底下)" : "")); }
                if (_shTank == null && c.IsTag("LIQUID_CONTAINER_TAG") && GameBridge.ShelfCategory(c) >= 0)
                {
                    _shTank = c;
                    _shTankNote = m.name + "（" + m.identifier + "，" + ShChain(m) + "）里本来装着" + c.name + "（" + c.identifier + "，" + Provisions.Ml(c) + " 毫升，旧库存会把它归第 " + GameBridge.ShelfCategory(c) + " 类）";
                }
            }
            ProbeLog.Line("[开发] 店里装着东西的机器：" + string.Join("、", seenM.ToArray()));
            foreach (GameItem m in machines)
            {
                if (_shTank != null) break;
                foreach (string tid in new[] { "water_tank", "ras_water_tank" })
                {
                    GameItem t = ModHelper.SpawnItem(tid);
                    if (t == null) continue;
                    if (t.IsTag("LIQUID_CONTAINER_TAG")) WaterHelper.FillWithBaseWater(t);
                    GraphUtils.TryAcceptAll(m, t, -1);
                    if (t.parentInventory == null || t.parentInventory.GetParentItem() != m) { t.Destroy(); continue; }
                    _shTank = t;
                    _shTankNote = m.name + "（" + m.identifier + "，" + ShChain(m) + "）里装了" + t.name + "（" + tid + "，" + Provisions.Ml(t) + " 毫升，旧库存会把它归第 " + GameBridge.ShelfCategory(t) + " 类，-1 是不收）";
                    break;
                }
            }
            if (_shTank == null) return Fail("店里主库存以外找不到能装水箱的机器（试了 " + machines.Count + " 台）");
            ProbeLog.Line("[开发] " + _shTankNote);
            _shBaseFull = ShCounts(false);
            _shBaseStore = ShCounts(true);
            ShSnapOthers();

            foreach (GameItem pi in _shPack.FindAllChildItems())
                if (GameBridge.CanEquip(pi)) { int n; _shBaseStore.TryGetValue(pi.identifier, out n); _shBaseStore[pi.identifier] = n + Math.Max(1, pi.unitCount); }
            ProbeLog.Line("[开发] 地面腾地方挪进背包 " + _shFreed + " 件，测试枪在" + _shGunWhere);
            return true;
        }

        private static bool _shLockOk;
        private static string _shLockNote = "";









        private static bool ShLockStage()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            var made = new List<GameItem>();
            string w = "";
            var sb = new System.Text.StringBuilder();
            bool ok = true, done = false;
            try
            {
                GameItem shopBox = GameBridge.DevStoreGive("sec_box", out w);
                string shopWhere = "主库存";
                if (shopBox == null) { shopBox = GameBridge.DevGiveInto(_shBay, "sec_box", out w); shopWhere = "储藏区里"; }
                if (shopBox == null) return Fail("治安部物资箱放不进店里：" + w);
                made.Add(shopBox);
                GameItem lockedKnife = GameBridge.DevGiveInto(shopBox, "combat_knife", out w); if (lockedKnife == null) return Fail(w);
                GameItem lockedLight = GameBridge.DevGiveInto(shopBox, "flashlight", out w); if (lockedLight == null) return Fail(w);
                LockHelper.LockUpContainer(shopBox);
                GameItem openKnife = GameBridge.DevGiveInto(_shBay, "combat_knife", out w); if (openKnife == null) return Fail(w);
                made.Add(openKnife);
                GameItem openLight = GameBridge.DevGiveInto(_shBay, "flashlight", out w); if (openLight == null) return Fail(w);
                made.Add(openLight);
                GameItem bodyBox = ModHelper.SpawnItem("sec_box");
                if (bodyBox == null) return Fail("治安部物资箱生成失败");
                made.Add(bodyBox);
                GameItem bodyKnife = GameBridge.DevGiveInto(bodyBox, "combat_knife", out w); if (bodyKnife == null) return Fail(w);
                GameItem bodyBandage = GameBridge.DevGiveInto(bodyBox, "bandage_item", out w); if (bodyBandage == null) return Fail(w);
                LockHelper.LockUpContainer(bodyBox);
                GameBridge.DevToGround(bodyBox, _shBox, _shFanny);
                string bodyWhere = "地面";
                if (!OnGround(bodyBox)) { GraphUtils.TryAcceptAll(_shPack, bodyBox, -1); bodyWhere = "背包"; }
                if (!OnBody(bodyBox)) return Fail("身上那个治安部物资箱放不上地面也放不进背包");
                bool shut = GameBridge.LockedShut(shopBox) && GameBridge.LockedShut(bodyBox);
                ok &= shut;
                sb.Append("店里的治安部物资箱在").Append(shopWhere).Append("、身上的在").Append(bodyWhere).Append("，两个都锁着 ").Append(shut)
                  .Append("（LOCK_STATUS、内容窗口锁住）");


                RunSession.OpenShelf();
                if (!StoreShelf.IsOpen) return Fail("库存没打开");
                bool rLocked = StoreShelf.DevIsRestricted(lockedKnife) || StoreShelf.DevIsRestricted(lockedLight) || StoreShelf.DevIsRestricted(bodyKnife);
                bool rOpen = StoreShelf.DevIsRestricted(openKnife) && StoreShelf.DevIsRestricted(openLight);
                ok &= !rLocked && rOpen;
                sb.Append("；开着库存：锁着的匕首、手电筒、身上箱子里的匕首算库存来的").Append(rLocked ? " !!是" : " 否").Append("，储藏区里的两件算库存来的 ").Append(rOpen);
                RunSession.DevCloseShelf();
                bool openBack = openKnife.parentInventory != null && openKnife.parentInventory.GetParentItem() == _shBay
                    && openLight.parentInventory != null && openLight.parentInventory.GetParentItem() == _shBay;
                bool lockedStay = lockedKnife.parentInventory != null && lockedKnife.parentInventory.GetParentItem() == shopBox
                    && lockedLight.parentInventory != null && lockedLight.parentInventory.GetParentItem() == shopBox;
                ok &= openBack && lockedStay && !StoreShelf.IsOpen;
                sb.Append("；关库存后储藏区里的两件还在储藏区 ").Append(openBack).Append("、锁着的两件还在箱子里 ").Append(lockedStay);


                GameItem freshBox = ModHelper.SpawnItem("sec_box");
                if (freshBox == null) return Fail("治安部物资箱（没锁上的）生成失败");
                made.Add(freshBox);
                GameItem freshBandage = GameBridge.DevGiveInto(freshBox, "bandage_item", out w); if (freshBandage == null) return Fail(w);
                Carried cr = GameBridge.Read(RunSession.Config);
                bool knifeOpt = cr.OptionOf(bodyKnife) >= 0, gunOpt = cr.OptionOf(_shGun) >= 0;
                List<GameItem> bandages;
                cr.ItemStacks.TryGetValue(NightRun.Rules.ItemKind.BasicBandage, out bandages);
                bool lockedBandage = bandages != null && bandages.Contains(bodyBandage), plainBandage = bandages != null && bandages.Contains(_shPlain2);
                bool freshCounted = !GameBridge.BehindLock(freshBandage);
                ok &= !knifeOpt && gunOpt && !lockedBandage && plainBandage && freshCounted && !GameBridge.LockedShut(freshBox);
                sb.Append("；没锁上的新生成封箱：里面的绷带").Append(freshCounted ? "算带着" : "!!不算带着");
                sb.Append("；重读带出门的东西：身上箱子里的战斗匕首").Append(knifeOpt ? "!!能拿在手上" : "不能拿在手上").Append("（对照：测试枪").Append(gunOpt ? "能拿" : "!!不能拿")
                  .Append("）、箱子里的绷带").Append(lockedBandage ? "!!算带着" : "不算带着").Append("（对照：背包里的绷带").Append(plainBandage ? "算带着" : "!!不算带着").Append("）");
                done = true;
                return true;
            }
            finally
            {


                if (StoreShelf.IsOpen) RunSession.DevCloseShelf();
                foreach (GameItem m in made)
                {
                    if (m == null) continue;
                    var gone = new List<GameItem>(m.FindAllChildItems());
                    gone.Add(m);
                    StoreShelf.Unrestrict(gone);
                    foreach (GameItem g in gone) HomeReturn.Forget(g);
                    foreach (GameItem ch in gone) if (ch != null && ch != m) ch.Destroy();
                    m.Destroy();
                }
                RunSession.DevReloadCarried();
                _shLockOk = ok && done;
                _shLockNote = sb.ToString();
            }
        }

        private static bool _shToolOk;
        private static string _shToolNote = "";





        private static bool ShToolStage()
        {
            var probes = new List<KeyValuePair<string, Func<int>>>
            {
                new KeyValuePair<string, Func<int>>("welder", () => RunSession.DevLooseSeen("welder") ? 1 : 0),
                new KeyValuePair<string, Func<int>>("wire_cutter", () => RunSession.DevCarriedSeen("wire_cutter") ? 1 : 0),
                new KeyValuePair<string, Func<int>>(GameBridge.XrayScannerId, () => RunSession.DevCarriedSeen(GameBridge.XrayScannerId) ? 1 : 0),
                new KeyValuePair<string, Func<int>>(NightRun.Rules.KeyCards.Ids[0], () => { int t = 0; foreach (int n in GameBridge.CountKeyCards()) t += n; return t; }),
                new KeyValuePair<string, Func<int>>(NightRun.Rules.Abilities.FabricId, () => GameBridge.CountFabrics()),
                new KeyValuePair<string, Func<int>>(NightRun.Rules.Abilities.Grenade25Id, () => { int t = 0; foreach (int n in GameBridge.CountGrenades25By()) t += n; return t; }),
            };
            var sb = new System.Text.StringBuilder();
            bool ok = true;
            foreach (KeyValuePair<string, Func<int>> p in probes)
            {
                GameItem box = null, inside = null;
                try
                {
                    int before = p.Value();
                    box = ModHelper.SpawnItem("sec_box");
                    if (box == null) return Fail("治安部物资箱生成失败");
                    string w;
                    inside = GameBridge.DevGiveInto(box, p.Key, out w);
                    if (inside == null) return Fail(p.Key + " 放不进箱子：" + w);
                    GameBridge.DevToGround(box, _shBox, _shFanny);
                    if (!OnGround(box)) GraphUtils.TryAcceptAll(_shPack, box, -1);
                    if (!OnBody(box)) return Fail("治安部物资箱放不上地面也放不进背包");
                    int open = p.Value();
                    LockHelper.LockUpContainer(box);
                    bool shut = GameBridge.LockedShut(box);
                    int locked = p.Value();
                    bool one = shut && open > before && locked == before;
                    ok &= one;
                    sb.Append(one ? "；" : "；!!").Append(p.Key).Append(" 没放 ").Append(before).Append("、没锁 ").Append(open).Append("、锁上 ").Append(locked).Append(shut ? "" : "（箱子没锁上）");
                }
                finally
                {
                    if (inside != null) inside.Destroy();
                    if (box != null) box.Destroy();
                }
            }
            RunSession.DevReloadCarried();
            _shToolOk = ok;
            _shToolNote = "认到的数" + sb;
            return true;
        }

        private static void AddShelfSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "shelf-board", Name = "目标板（店里放切肉刀、玻璃刀、储藏区里一把厨刀，另有绷带、弹药、能量棒）",
                Look = "目标板右栏'保险'一块里有'库存'按钮，在'补齐装备'下面",
                Stage = ShSetup,
                Check = () =>
                {
                    bool ok = InStore(_shMachete) && InStore(_shShiv) && InStore(_shKnife) && !StoreShelf.IsOpen && TargetBoard.DevShown;
                    return (ok ? "对" : "不对") + "：切肉刀、玻璃刀、储藏区里的厨刀都在店里 " + (InStore(_shMachete) && InStore(_shShiv) && InStore(_shKnife)) + "；玻璃刀原位 (" + _shShivX + "," + _shShivY + ")，厨刀在储藏区里 "
                        + (_shKnifeInv != null && _shKnifeInv.GetParentItem() == _shBay) + " 位置 (" + _shKnifeX + "," + _shKnifeY + ")；库存窗口开着 " + StoreShelf.IsOpen + "（预期 False）；基线 " + _shBaseFull.Count + " 种编号";
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-lock",
#if !NR_RELEASE
                NoPic = true,
#endif
                Name = "锁着的箱子里的东西不进库存、出门不算带着（看板 001）：店里一个上锁的治安部物资箱（里面战斗匕首、手电筒），储藏区里另放一把战斗匕首、一个手电筒做对照；身上再带一个上锁的治安部物资箱（里面战斗匕首、绷带）；开库存看武器、辅助两类，再读一遍带出门的东西；做完删掉这几件",
                Stage = ShLockStage,
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    return (_shLockOk && c ? "对" : "不对") + "：" + _shLockNote + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-lock-tools",
#if !NR_RELEASE
                NoPic = true,
#endif
                Name = "锁着的箱子里的清理工具、剪线钳、扫描仪、钥匙卡、韧棉织物、榴弹不算带着（看板 1054）：每样装一个治安部物资箱放在身上，没锁时认得到、锁上认不到",
                Stage = ShToolStage,
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    return (_shToolOk && c ? "对" : "不对") + "：" + _shToolNote + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-cycle", Name = "开关库存三次（同一帧里开、关），每次关了东西回原处",
                Look = "目标板还在、库存窗口没有",
                Stage = () =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        RunSession.OpenShelf();
                        if (!StoreShelf.IsOpen) return Fail("第 " + (i + 1) + " 次没打开");
                        RunSession.DevCloseShelf();
                    }
                    return true;
                },
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    bool back = ShSamePlace(_shShiv, _shShivInv, _shShivX, _shShivY) && ShSamePlace(_shKnife, _shKnifeInv, _shKnifeX, _shKnifeY) && ShSamePlace(_shMachete, _shMacheteInv, _shMacheteX, _shMacheteY);
                    bool o;
                    string others = ShOthersStill(out o);
                    EmporiumEntry e = EmporiumEntry.Instance;
                    bool mainHidden = !e.invWindow.rectTransform.gameObject.activeSelf && (e.invWindow.rectTransform.anchoredPosition - _shMainPos).sqrMagnitude < 0.01f;
                    bool ok = c && back && o && mainHidden && !StoreShelf.IsOpen && TargetBoard.DevShown;
                    return (ok ? "对" : "不对") + "：" + cons + "；切肉刀、玻璃刀、厨刀都在原库存原位置 " + back + "；" + others + "；主库存窗口藏回去、位置还原 " + mainHidden + "；窗口开着 " + StoreShelf.IsOpen + "；目标板看得见 " + TargetBoard.DevShown;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-open", Name = "点目标板的'库存'（和真按钮同一个函数）",
                Look = "原版主库存窗口（'你的库存'）在装备、地面窗口正上方，里面是店里主库存原样的东西（切肉刀、玻璃刀、储藏区、绷带、弹药、能量棒……）；目标板藏起来，屏幕上方小窗口里只有'关闭库存'",
                Pause = 1f,
                Stage = () => { RunSession.OpenShelf(); return StoreShelf.IsOpen || Fail("库存没打开"); },
                Check = () =>
                {
                    bool has = InShelf(_shMachete) && InShelf(_shShiv) && InShelf(_shKnife) && InShelf(_shBandage) && InShelf(_shAmmo) && InShelf(_shSnack) && InShelf(_shBay);
                    bool still = ShSamePlace(_shShiv, _shShivInv, _shShivX, _shShivY) && ShSamePlace(_shKnife, _shKnifeInv, _shKnifeX, _shKnifeY) && ShSamePlace(_shMachete, _shMacheteInv, _shMacheteX, _shMacheteY);
                    bool c, o;
                    string cons = ShConserve(false, out c);
                    string others = ShOthersStill(out o);
                    bool isMain = StoreShelf.DevWindow == EmporiumEntry.Instance.invWindow;
                    bool ok = has && still && c && o && isMain && StoreShelf.WindowActive && !TargetBoard.DevShown && ShelfClearOfBag() && StoreShelf.DevWrapped >= 1;
                    return (ok ? "对" : "不对") + "：窗口就是原版主库存 " + isMain + "；切肉刀、玻璃刀、储藏区（连里面的厨刀）、绷带、弹药、能量棒都在里面 " + has + "；三把刀一格没挪 " + still + "；" + others + "；" + cons + "；窗口激活 " + StoreShelf.WindowActive
                        + "；目标板看得见 " + TargetBoard.DevShown + "（预期 False）；没压住地面窗口 " + ShelfClearOfBag() + "；包住的格子 " + StoreShelf.DevWrapped + " 个；" + StoreShelf.Describe();
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-bay", Name = "打开主库存里储藏区的内容窗口（原版双击走的同一个 Show），里面看得到厨刀",
                Look = "储藏区的窗口开着，里面一把厨刀；主库存窗口、背包窗口都还在",
                Pause = 0.6f,
                Stage = () =>
                {
                    if (_shBay.contentWindow == null) return Fail("储藏区没有内容窗口");
                    _shBay.contentWindow.Show();
                    _shBay.contentWindow.ToFront();
                    return true;
                },
                Check = () =>
                {
                    bool vis = _shBay.contentWindow != null && _shBay.contentWindow.IsVisible() && _shBay.contentWindow.rectTransform.gameObject.activeInHierarchy;
                    bool knife = _shKnife.parentInventory == _shKnifeInv && StoreShelf.DevIsRestricted(_shKnife);
                    _shBayOk = vis && knife;
                    _shBayNote = "储藏区内容窗口看得见 " + vis + "；厨刀在里面、算库存来的 " + knife;
                    return (_shBayOk ? "对" : "不对") + "：" + _shBayNote + "（真鼠标双击能不能开留给发版 QA）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-pack", Name = "背包槽里放一个背包（再等一下，库存窗口自己把地上东西里面的格子也包上）", Shot = false, Pause = 1f,
                Stage = () =>
                {

                    return EmporiumEntry.Instance.afterhourPocketSlotInvBackpack.childItem == _shPack || Fail("背包不在背包槽");
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-refuse", Name = "把窗口里的东西往地面拖都被拒收；拖进背包收得下、再拖回窗口放得回（原版格子的收东西判断）",
                Look = "屏幕上方小窗口里写着'无法将……放到地面：库存中的物品不能放到地面。'；三件东西还在库存窗口里",
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    bool all = true;
                    string got = "";
                    foreach (GameItem it in new[] { _shShiv, _shMachete, _shKnife })
                    {
                        GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1);
                        bool stayed = InShelf(it) && !OnBody(it);
                        all &= stayed;
                        if (!stayed) got += "!!" + it.identifier + "被地面收下了 ";
                    }
                    got += "地面拒收 ";

                    GraphUtils.TryAcceptAll(_shPack, _shShiv, -1);
                    bool inPack = _shShiv.parentInventory != null && _shShiv.parentInventory.GetParentItem() == _shPack;
                    got += inPack ? "；背包收下玻璃刀" : "；!!背包没收玻璃刀";
                    all &= inPack;
                    if (inPack)
                    {

                        GameInventory oi; GridShape os;
                        bool back = HomeReturn.TryGetOrigin(_shShiv, out oi, out os) && HomeReturn.TryPlaceAt(_shShiv, oi, os, 1, "[开发]") && ShSamePlace(_shShiv, _shShivInv, _shShivX, _shShivY);
                        got += back ? "，拖回主库存原格子放得回" : "，!!拖回主库存原格子放不回";
                        all &= back;
                    }

                    GameItem plain = ModHelper.SpawnItem("bandage_item");
                    GraphUtils.TryAcceptAll(_shPack, plain, -1);
                    bool plainOk = plain.parentInventory != null && plain.parentInventory.GetParentItem() == _shPack;
                    got += "；背包里放无关的绷带" + (plainOk ? "照常收 " : "!!也被拒了 ");
                    _shRefuseOk = all && plainOk;
                    _shRefuseNote = got;
                    return true;
                },
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    bool ok = _shRefuseOk && StoreShelf.DevHint != "" && c && InShelf(_shShiv) && InShelf(_shMachete) && InShelf(_shKnife);
                    return (ok ? "对" : "不对") + "：" + _shRefuseNote + "；提示行 '" + StoreShelf.DevHint + "'；三件还在窗口里 " + (InShelf(_shShiv) && InShelf(_shMachete) && InShelf(_shKnife)) + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-mag", Name = "库存里的弹匣：往地面、地上那把枪的弹匣位放都被拒收；放辅助格收得下、拖回窗口放得回；不是库存来的备用弹匣照常装得进枪",
                Look = "辅助格最后是空的；提示行写拒收",
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    string note = "";
                    bool ok = InShelf(_shMag);
                    note += "弹匣在主库存里 " + InShelf(_shMag) + "；";
                    GraphUtils.TryAcceptAll(e.afterhourInventory, _shMag, -1);
                    bool groundRefused = InShelf(_shMag) && !OnBody(_shMag);
                    ok &= groundRefused;
                    note += "地面" + (groundRefused ? "拒收 " : "!!收下了 ");

                    int magsBefore = 0, magsAfter = 0;
                    foreach (GameItem c in _shGun.FindAllChildItems()) if (c.identifier.StartsWith("mag_")) magsBefore++;
                    GraphUtils.TryAcceptAll(_shGun, _shMag, -1);
                    foreach (GameItem c in _shGun.FindAllChildItems()) if (c.identifier.StartsWith("mag_")) magsAfter++;
                    bool gunOnGround = OnGround(_shGun);
                    bool gunRefused = InShelf(_shMag) && magsAfter == magsBefore;
                    bool gunOk = gunOnGround ? gunRefused : true;
                    if (!gunRefused) GraphUtils.TryAcceptAll(StoreShelf.DevGrid, _shMag, -1);
                    ok &= gunOk && InShelf(_shMag);
                    note += "；枪（在" + _shGunWhere + "，弹匣位里原有 " + magsBefore + " 个）" + (gunRefused ? "拒收库存弹匣，枪里还是 " + magsAfter + " 个" : (gunOnGround ? "!!" : "") + "收下了库存弹匣（" + (gunOnGround ? "枪在地上，不该收" : "枪在背包里，收得下") + "），已拖回窗口 " + InShelf(_shMag));

                    GraphUtils.TryAcceptAll(_shGun, _shSpare, -1);
                    bool spareIn = _shSpare.parentInventory != null && _shSpare.parentInventory.GetParentItem() == _shGun;
                    note += "；备用弹匣" + (spareIn ? "照常装进了枪" : "!!装不进枪（弹匣型号不配或弹匣位被拦了）");
                    ok &= spareIn;
                    if (spareIn) GraphUtils.TryAcceptAll(_shPack, _shSpare, -1);

                    bool util = GearWindow.DevPut(4, _shMag, out _why);
                    note += "；放辅助格" + (util ? "收得下" : "!!收不下：" + _why);
                    GraphUtils.TryAcceptAll(StoreShelf.DevGrid, _shMag, -1);
                    bool back = InShelf(_shMag) && GearWindow.ItemIn(4) == null;
                    note += "；拖回窗口" + (back ? "放得回" : "!!放不回");
                    bool weapons = InShelf(_shShiv) && InShelf(_shMachete) && InShelf(_shKnife);
                    note += "；三把刀还在主库存里 " + weapons;
                    _shMagOk = ok && util && back && weapons;
                    _shMagNote = note;
                    return true;
                },
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    return (_shMagOk && c ? "对" : "不对") + "：" + _shMagNote + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-box", Name = "库存的玻璃刀往地上的容器（医疗舱物资箱、腰包）里放，被拒收；身上本来带的绷带照常放得进",
                Look = "玻璃刀还在库存窗口里",
                Stage = () =>
                {
                    string note = _shBoxNote + "；";
                    bool ok = true;
                    foreach (GameItem box in new[] { _shBox, _shFanny })
                    {
                        if (box == null || !OnGround(box)) continue;
                        GraphUtils.TryAcceptAll(box, _shShiv, -1);
                        bool refused = InShelf(_shShiv) && !OnBody(_shShiv);
                        GraphUtils.TryAcceptAll(box, _shPlain2, -1);
                        bool plainIn = _shPlain2.parentInventory != null && _shPlain2.parentInventory.GetParentItem() == box;
                        if (plainIn) GraphUtils.TryAcceptAll(_shPack, _shPlain2, -1);
                        ok &= refused && plainIn;
                        note += box.identifier + (refused ? "：库存的刀拒收" : "：!!库存的刀被收下了") + (plainIn ? "，本来带的绷带照常收" : "，!!绷带也放不进（对照不成立）") + "；";
                    }
                    _shBoxOk = ok;
                    _shBoxNote2 = note;
                    return true;
                },
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    return (_shBoxOk && c ? "对" : "不对") + "：" + _shBoxNote2 + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-late", Name = "窗口开着的中途，地上才出现一个新容器（挎包）：马上试、等 0.4 秒补包之后再试，库存的刀都要被拒收",
                Look = "玻璃刀还在库存窗口里", Pause = 0.6f,
                Stage = () =>
                {
                    _shLate = ModHelper.SpawnItem("satchel");
                    if (_shLate == null) return Fail("挎包生成失败");
                    GameBridge.DevToGround(_shLate, _shShiv);
                    if (!OnGround(_shLate)) return Fail("挎包放不上地面");
                    GraphUtils.TryAcceptAll(_shLate, _shShiv, -1);
                    bool gapIn = !InShelf(_shShiv);
                    _shLateNote = "刚放上去还没补包就试：" + (gapIn ? "库存的刀放进去了（0.3 秒空窗）" : "已经拒收");
                    if (gapIn) { GameInventory oi; GridShape os; if (HomeReturn.TryGetOrigin(_shShiv, out oi, out os)) HomeReturn.TryPlaceAt(_shShiv, oi, os, 1, "[开发]"); }
                    _shLateOk = true;
                    return true;
                },
                Check = () =>
                {
                    GraphUtils.TryAcceptAll(_shLate, _shShiv, -1);
                    bool refused = InShelf(_shShiv) && !OnBody(_shShiv);
                    bool c;
                    string cons = ShConserve(false, out c);
                    return (_shLateOk && refused && c ? "对" : "不对") + "：" + _shLateNote + "；等 0.6 秒补包之后再试" + (refused ? "：拒收，刀仍在窗口里" : "：!!收下了") + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-hand", Name = "切肉刀拖到左手、厨刀拖到右手；厨刀再拖回窗口，再拖到右手",
                Look = "装备窗口左手格是切肉刀，右手格是厨刀；库存窗口里只剩玻璃刀",
                Stage = () =>
                {
                    if (!GearWindow.DevPut(0, _shMachete, out _why)) return Fail("切肉刀进不了左手：" + _why);
                    if (!GearWindow.DevPut(1, _shKnife, out _why)) return Fail("厨刀进不了右手：" + _why);
                    GraphUtils.TryAcceptAll(StoreShelf.DevGrid, _shKnife, -1);
                    _shPutBackOk = InShelf(_shKnife) && GearWindow.ItemIn(1) == null;
                    if (!GearWindow.DevPut(1, _shKnife, out _why)) return Fail("厨刀拖回后再进右手失败：" + _why);
                    return true;
                },
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    bool ok = GearWindow.ItemIn(0) == _shMachete && RunSession.DevHandId(0) == "kitchen_cleaver" && GearWindow.ItemIn(1) == _shKnife && RunSession.DevHandId(1) == "kitchen_knife"
                        && _shPutBackOk && InShelf(_shShiv) && !InShelf(_shMachete) && c;
                    return (ok ? "对" : "不对") + "：左手格是切肉刀 " + (GearWindow.ItemIn(0) == _shMachete) + "，规则里左手 '" + RunSession.DevHandId(0) + "'；右手格是厨刀 " + (GearWindow.ItemIn(1) == _shKnife) + "，规则里右手 '" + RunSession.DevHandId(1)
                        + "'；厨刀拖回窗口放得回 " + _shPutBackOk + "；玻璃刀还在窗口里 " + InShelf(_shShiv) + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-close", Name = "点'关闭库存'（和真按钮同一个函数）",
                Look = "目标板回来了，库存窗口和上方小窗口都没了；装备窗口里还是切肉刀和厨刀",
                Pause = 1f,
                Stage = () => { RunSession.DevCloseShelf(); return true; },
                Check = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    bool shivBack = ShSamePlace(_shShiv, _shShivInv, _shShivX, _shShivY);
                    bool restored = e.afterhourInventory.mayInventoryAddItemFunc == _shGroundFunc && e.afterhourPocketSlotInvLeft.mayInventoryAddItemFunc == _shPocketFunc
                        && e.afterhourPocketSlotInvBackpack.mayInventoryAddItemFunc == _shBackpackSlotFunc;
                    bool gunBack = _shGunInner.Count > 0;
                    foreach (KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>> kv in _shGunInner) gunBack &= kv.Key.mayInventoryAddItemFunc == kv.Value;
                    restored &= gunBack;
                    bool boxBack = _shBoxInner.Count > 0;
                    foreach (KeyValuePair<GameInventory, Func<GameItem, GameInventory, bool>> kv in _shBoxInner) boxBack &= kv.Key.mayInventoryAddItemFunc == kv.Value;
                    restored &= boxBack;
                    bool c, o;
                    string cons = ShConserve(false, out c);
                    string others = ShOthersStill(out o);
                    bool mainHidden = !e.invWindow.rectTransform.gameObject.activeSelf && (e.invWindow.rectTransform.anchoredPosition - _shMainPos).sqrMagnitude < 0.01f;
                    bool bayHidden = _shBay.contentWindow == null || !_shBay.contentWindow.IsVisible();
                    bool ok = !StoreShelf.IsOpen && !StoreShelf.WindowActive && TargetBoard.DevShown && shivBack && restored && StoreShelf.DevWrapped == 0 && c && o && mainHidden && bayHidden && GearWindow.ItemIn(0) == _shMachete && GearWindow.ItemIn(1) == _shKnife;
                    return (ok ? "对" : "不对") + "：库存窗口开着 " + StoreShelf.IsOpen + "、激活 " + StoreShelf.WindowActive + "（预期都 False）；主库存窗口藏回去、位置还原 " + mainHidden + "；储藏区窗口收起 " + bayHidden + "；" + others + "；目标板看得见 " + TargetBoard.DevShown + "；玻璃刀在原库存原位置 " + shivBack
                        + "（现 (" + StoreShelf.PosX(_shShiv) + "," + StoreShelf.PosY(_shShiv) + ")，原 (" + _shShivX + "," + _shShivY + ")）；地面、口袋、背包槽的收东西判断原样还了 " + restored + "；还包着的格子 " + StoreShelf.DevWrapped + " 个（预期 0）；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-juggle", Name = "倒手：厨刀从右手挪到地面（地面满了就挪到背包里），库存已关、原版格子照收；再开库存不关", Pause = 1f,
                Look = "装备窗口左手切肉刀、右手空；库存窗口开着",
                Stage = () =>
                {

                    GraphUtils.TryAcceptAll(_shBox, _shKnife, -1);
                    _shJuggleWhere = "地上的物资箱里";
                    if (!(_shKnife.parentInventory != null && _shKnife.parentInventory.GetParentItem() == _shBox)) { GameBridge.DevToGround(_shKnife, _shBox); _shJuggleWhere = "地面"; }
                    if (!OnGround(_shKnife) && _shJuggleWhere == "地面") { GraphUtils.TryAcceptAll(_shPack, _shKnife, -1); _shJuggleWhere = "背包"; }
                    if (!OnBody(_shKnife)) return Fail("厨刀没落到地面也没进背包");
                    if (!ShUsedPut()) return false;
                    RunSession.OpenShelf();
                    if (!StoreShelf.IsOpen) return Fail("库存没再打开");
                    return ShUsedUse();
                },
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    return (c && OnBody(_shKnife) && StoreShelf.IsOpen ? "对" : "不对") + "：厨刀落在" + _shJuggleWhere + "、在身上 " + OnBody(_shKnife) + "；库存窗口开着 " + StoreShelf.IsOpen + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-go", Name = "出发（目标板'出发'走的同一个函数；库存窗口还开着）",
                Look = "路线图；库存窗口不在屏幕上；装备窗口左手是切肉刀",
                Pause = 1f,
                Stage = () => RunSession.AutoRouteStep() || Fail("出发不了"),
                Check = () =>
                {
                    bool c, gone;
                    string cons = ShConserve(false, out c);
                    string used = ShUsedGone(out gone);
                    bool ok = RunSession.DevRoute != null && !StoreShelf.IsOpen && !StoreShelf.WindowActive && StoreShelf.DevWrapped == 0 && RunSession.DevHandId(0) == "kitchen_cleaver" && GearWindow.ItemIn(0) == _shMachete
                        && !OnBody(_shKnife) && ShSamePlace(_shKnife, _shKnifeInv, _shKnifeX, _shKnifeY) && c && gone;
                    return (ok ? "对" : "不对") + "：" + used + "；在路线图 " + (RunSession.DevRoute != null) + "；库存窗口开着 " + StoreShelf.IsOpen + "、激活 " + StoreShelf.WindowActive + "（预期都 False）；规则里左手 '"
                        + RunSession.DevHandId(0) + "'；倒到" + _shJuggleWhere + "的厨刀还在身上 " + OnBody(_shKnife) + "（预期 False）、回到储藏区原格子 " + ShSamePlace(_shKnife, _shKnifeInv, _shKnifeX, _shKnifeY) + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-back", Name = "回店（原版回店流程，不弹地面确认）", Shot = false, Pause = 5f,
                Stage = () => { ModHelper.ReturnFromAfterhour(false); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "shelf-shop", Name = "回到店里",
                Look = "店里的画面，原版库存窗口在原位",
                Stage = () => true,
                Check = () =>
                {
                    bool c, o;
                    string cons = ShConserve(true, out c);
                    string others = ShOthersStill(out o);


                    bool mach = _shMachete != null && _shMachete.parentInventory == _shMacheteInv, knife = ShSamePlace(_shKnife, _shKnifeInv, _shKnifeX, _shKnifeY), shiv = ShSamePlace(_shShiv, _shShivInv, _shShivX, _shShivY);
                    bool ok = !RunSession.Active && mach && knife && shiv && !StoreShelf.IsOpen && c && o;
                    return (ok ? "对" : "不对") + "：还在夜行 " + RunSession.Active + "；切肉刀回主库存 " + mach + (ShSamePlace(_shMachete, _shMacheteInv, _shMacheteX, _shMacheteY) ? "（原格子）" : ShWhere()) + "；厨刀在储藏区原格子 " + knife + "；玻璃刀在原格子 " + shiv + "；" + others + "；" + cons;
                }
            });
        }


        private static string ShWhere()
        {
            var sb = new System.Text.StringBuilder("（原 (" + _shMacheteX + "," + _shMacheteY + ")，现在 (" + StoreShelf.PosX(_shMachete) + "," + StoreShelf.PosY(_shMachete) + ")；原库存里：");
            var grid = _shMacheteInv as GameGridInventory;
            if (grid != null && grid.childItems != null)
                foreach (GameItem g in grid.childItems) if (g != null) sb.Append(g.identifier + "(" + StoreShelf.PosX(g) + "," + StoreShelf.PosY(g) + ") ");
            return sb.Append("）").ToString();
        }



        private static void AddShelfSkipSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "skip-board", Name = "目标板（店里放切肉刀、玻璃刀、储藏区里一把厨刀）", Stage = ShSetup,
                Check = () => (InStore(_shMachete) && InStore(_shShiv) && InStore(_shKnife) ? "对" : "不对") + "：三件都在店里；基线 " + _shBaseFull.Count + " 种编号"
            });
            _steps.Add(new Step
            {
                Slug = "skip-open", Name = "开库存，切肉刀拖到左手，玻璃刀、厨刀留在窗口里",
                Look = "库存窗口开着，装备窗口左手是切肉刀",
                Pause = 1f,
                Stage = () =>
                {
                    if (!ShUsedPut()) return false;
                    RunSession.OpenShelf();
                    if (!StoreShelf.IsOpen) return Fail("库存没打开");
                    if (!ShUsedUse()) return false;
                    return GearWindow.DevPut(0, _shMachete, out _why) || Fail("切肉刀进不了左手：" + _why);
                },
                Check = () =>
                {
                    bool c;
                    string cons = ShConserve(false, out c);
                    return (c && StoreShelf.IsOpen && InShelf(_shShiv) && InShelf(_shKnife) && GearWindow.ItemIn(0) == _shMachete ? "对" : "不对") + "：窗口开着 " + StoreShelf.IsOpen + "；玻璃刀、厨刀在窗口里 " + (InShelf(_shShiv) && InShelf(_shKnife)) + "；切肉刀在左手 " + (GearWindow.ItemIn(0) == _shMachete) + "；" + cons;
                }
            });
            _steps.Add(new Step
            {
                Slug = "skip-go", Name = "库存开着点目标板'今晚不外出'（和真按钮同一个函数）",
                Look = "库存窗口已收起；地面有东西时原版确认框",
                Stage = () => RunSession.DevSkipTonight() || Fail("目标板没开着"),
                Check = () => (!StoreShelf.IsOpen && !StoreShelf.WindowActive ? "对" : "不对") + "：库存窗口开着 " + StoreShelf.IsOpen + "、激活 " + StoreShelf.WindowActive + "（预期都 False）；确认框 '" + ConfirmBody().Replace("\n", " ") + "'"
            });
            _steps.Add(new Step
            {
                Slug = "skip-confirm", Name = "确认框开着就点'离开'（不截图）", Shot = false, Pause = 4f,
                Stage = () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "skip-shop", Name = "回到店里：每件东西只有一份，玻璃刀、厨刀回原位",
                Look = "店里的画面",
                Stage = () => true,
                Check = () =>
                {
                    bool c, o, gone;
                    string cons = ShConserve(true, out c);
                    string others = ShOthersStill(out o);
                    string used = ShUsedGone(out gone);
                    bool mach = ShSamePlace(_shMachete, _shMacheteInv, _shMacheteX, _shMacheteY);
                    bool ok = !RunSession.Active && mach && ShSamePlace(_shShiv, _shShivInv, _shShivX, _shShivY) && ShSamePlace(_shKnife, _shKnifeInv, _shKnifeX, _shKnifeY) && c && o && !StoreShelf.IsOpen && gone;
                    return (ok ? "对" : "不对") + "：" + used + "；还在夜行 " + RunSession.Active + "；切肉刀回主库存原格子 " + mach + "；玻璃刀、厨刀在原位 " + (ShSamePlace(_shShiv, _shShivInv, _shShivX, _shShivY) && ShSamePlace(_shKnife, _shKnifeInv, _shKnifeX, _shKnifeY)) + "；" + others + "；" + cons;
                }
            });
        }
    }
}

namespace NightRun
{






    internal static partial class DevInspect
    {
        private const string ShUsedBandageId = "bandage_item";
        private static GameItem _shLuck, _shBurnt;
        private static int _shLuckCount, _shBurntCount, _shLuckDays;
        private static string _shUsedNote = "";


        private static int ShCopies(string id)
        {
            var seen = new HashSet<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            foreach (GameItem it in e.GetAllOwnedItems(false, false)) if (it != null) seen.Add(it);
            foreach (GameItem it in HomeReturn.CarriedNow()) if (it != null) seen.Add(it);
            int n = 0;
            foreach (GameItem it in seen) if (it.identifier == id) n += System.Math.Max(1, it.unitCount);
            return n;
        }


        private static bool ShUsedPut()
        {
            string why;
            _shLuck = GameBridge.DevStoreGive(LiquidLuckHelper.IDENTIFIER, out why);
            if (_shLuck == null) return Fail(why);
            _shBurnt = GameBridge.DevStoreGive(ShUsedBandageId, out why);
            if (_shBurnt == null) return Fail(why);
            _shLuckCount = ShCopies(LiquidLuckHelper.IDENTIFIER);
            _shBurntCount = ShCopies(ShUsedBandageId);
            return true;
        }


        private static bool ShUsedUse()
        {
            if (!InShelf(_shLuck) || !InShelf(_shBurnt)) return Fail("液体好运、绷带不在库存窗口里");
            if (_shLuck.onActivateSlotItemFunc == null) return Fail("液体好运没有使用回调");
            HealthData h = PlayerStore.Instance.healthData;
            _shLuckDays = h.liquidLuckDaysLeft;
            int units = _shLuck.unitCount;
            _shLuck.onActivateSlotItemFunc(_shLuck, _shLuck.parentInventory, null);
            _shBurnt.Destroy();
            _shUsedNote = "喝之前叠内 " + units + "，喝之后叠内 " + _shLuck.unitCount + "、在格子里 " + (_shLuck.parentInventory != null) + "，好运天数 " + _shLuckDays + " → " + h.liquidLuckDaysLeft;
            ProbeLog.Line("[巡检] 库存里用掉东西：" + _shUsedNote);
            return (h.liquidLuckDaysLeft == _shLuckDays + 3 && _shLuck.parentInventory == null && _shBurnt.parentInventory == null) || Fail("没用掉：" + _shUsedNote);
        }


        private static string ShUsedGone(out bool ok)
        {
            int luck = ShCopies(LiquidLuckHelper.IDENTIFIER), burnt = ShCopies(ShUsedBandageId);
            bool luckOut = _shLuck.parentInventory == null, burntOut = _shBurnt.parentInventory == null;
            ok = luckOut && burntOut && luck == _shLuckCount - 1 && burnt == _shBurntCount - 1;
            return "喝掉的液体好运" + (luckOut ? "不在任何格子里" : "!!又回来了（" + ShChain(_shLuck) + "）") + "，总数 " + luck + "（预期 " + (_shLuckCount - 1) + "）；销毁的绷带"
                + (burntOut ? "不在任何格子里" : "!!又回来了（" + ShChain(_shBurnt) + "）") + "，总数 " + burnt + "（预期 " + (_shBurntCount - 1) + "）；" + _shUsedNote;
        }
    }
}

namespace NightRun
{










    internal static partial class DevInspect
    {
        private static GameItem _hlSmg, _hlPistol, _hlCrate, _hlBag;
        private static int _hlFill, _hlBagFill;
        private static GameSlotInventory _hlExtra;
        private static GameItem _hlExtraCrate;
        private const string HlFiller = "nuts_metal";

        private static bool HlInStore(GameItem it)
        {
            return it != null && new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems(false, false)).Contains(it);
        }


        private static bool HlKept(GameItem it)
        {
            if (HlInStore(it)) return true;
            EmporiumEntry e = EmporiumEntry.Instance;
            GameInventory p = it != null ? it.parentInventory : null;
            return p != null && (p == (GameInventory)e.afterhourPocketSlotInvLeft || p == (GameInventory)e.afterhourPocketSlotInvRight || p == (GameInventory)e.afterhourPocketSlotInvBackpack);
        }


        private static string HlWhere(GameItem it)
        {
            if (it == null) return "（没有这件）";
            EmporiumEntry e = EmporiumEntry.Instance;
            GameInventory p = it.parentInventory;
            string at = p == null ? "不在任何格子里"
                : p == (GameInventory)e.backInvinvElement ? "后台柜台"
                : p == (GameInventory)e.invElement ? "主库存"
                : p == (GameInventory)e.showcaseElement ? "展示柜"
                : p == (GameInventory)e.frontInvinvElement ? "前台柜台"
                : p == (GameInventory)e.afterhourInventory ? "外出的地面"
                : p == (GameInventory)e.afterhourPocketSlotInvLeft ? "口袋 #1"
                : p == (GameInventory)e.afterhourPocketSlotInvRight ? "口袋 #2"
                : p == (GameInventory)e.afterhourPocketSlotInvBackpack ? "背包槽"
                : p.GetParentItem() != null ? p.GetParentItem().identifier + " 里面"
                : "别的格子";
            return it.identifier + " 在" + at + "，店里清单里 " + HlInStore(it);
        }


        private static GameItem HlPocket(GameSlotInventory pocket, string id)
        {
            if (pocket.childItem != null) { ProbeLog.Line("[homeload] 口袋里原来的 " + pocket.childItem.identifier + " 删掉"); pocket.childItem.Destroy(); }
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) { Fail(id + " 生成失败"); return null; }
            pocket.TryAcceptAll(it);
            if (pocket.childItem != it) { Fail(id + " 放不进口袋"); return null; }
            return it;
        }


        private static int HlFillUp(GraphNodeStorage node)
        {
            int n = 0;
            for (int i = 0; i < 800; i++)
            {
                GameItem f = ModHelper.SpawnItem(HlFiller);
                if (f == null) break;
                GraphUtils.TryAcceptAll(node, f, -1);
                if (f.parentInventory == null) { f.Destroy(); break; }
                n++;
            }
            return n;
        }

        private static bool HlSetup()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || !RunSession.Active) return Fail("没到夜行地点");
            string why;

            foreach (GameItem g0 in new List<GameItem>(e.afterhourInventory.childItems)) if (g0 != null) g0.Destroy();
            RunSession.DevReloadCarried();


            int freed = 0;
            foreach (GameItem g1 in new List<GameItem>(e.backInvinvElement.childItems)) if (g1 != null) { g1.Destroy(); freed++; }
            ProbeLog.Line("[homeload] 后台柜台里原来的 " + freed + " 件删掉，腾出位置");

            if (!RunSession.DevHoldGunId("smg", "“和平使者”冲锋枪", out why)) return Fail("冲锋枪拿不到手上：" + why);
            _hlSmg = GearWindow.ItemIn(1) != null && GearWindow.ItemIn(1).identifier == "smg" ? GearWindow.ItemIn(1) : GearWindow.ItemIn(0);
            if (_hlSmg == null || _hlSmg.identifier != "smg") return Fail("装备窗口手上不是冲锋枪");

            _hlBag = e.afterhourPocketSlotInvBackpack.childItem;
            if (_hlBag == null)
            {
                _hlBag = ModHelper.SpawnItem("backpack_large");
                if (_hlBag == null) return Fail("backpack_large 生成失败");
                e.afterhourPocketSlotInvBackpack.TryAcceptAll(_hlBag);
                if (e.afterhourPocketSlotInvBackpack.childItem != _hlBag) return Fail("大背包放不进背包槽");
            }
            _hlBagFill = HlFillUp(_hlBag);

            _hlCrate = HlPocket(e.afterhourPocketSlotInvLeft, "loot_crate_medical"); if (_hlCrate == null) return false;
            _hlPistol = HlPocket(e.afterhourPocketSlotInvRight, "handmade_pistol"); if (_hlPistol == null) return false;


            var row = e.afterhourPocketSlotInvLeft.parent as MachineryPanelRow;
            if (row == null) return Fail("口袋 #1 的上一级不是 MachineryPanelRow：" + e.afterhourPocketSlotInvLeft.parent);
            _hlExtra = new GameSlotInventory();
            if (!row.Attach(_hlExtra)) return Fail("额外口袋挂不进口袋 #1 那一行");
            if (!GameBridge.ExtraPockets().Contains(_hlExtra)) return Fail("挂上的额外口袋没认出来（认到 " + GameBridge.ExtraPockets().Count + " 个）");
            _hlExtraCrate = HlPocket(_hlExtra, "loot_crate_medical"); if (_hlExtraCrate == null) return false;

            _hlFill = HlFillUp(e.invElement);
            ProbeLog.Line("[homeload] 摆好：手上 " + HlWhere(_hlSmg) + "；背包 " + _hlBag.identifier + " 里塞了 " + _hlBagFill + " 件螺丝；主库存塞了 " + _hlFill + " 件螺丝");
            ProbeLog.Flush();
            return true;
        }


        private static string LayoutAll()
        {
#if !NR_RELEASE
            return DevLayoutExport.DevConsoleRun("0");
#else
            return "";
#endif
        }


        private static string StateText()
        {
#if !NR_RELEASE
            return DevConsole.DevStateText();
#else
            return "";
#endif
        }


        private static string LayoutLine(string head)
        {
            foreach (string l in LayoutAll().Split('\n'))
                if (l.StartsWith(head, System.StringComparison.Ordinal)) return l;
            return "";
        }

        private static void AddHomeLoadSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "homeload-pack", Name = "右手冲锋枪、背包槽大背包（塞满）、口袋箱子和手枪，店里主库存塞满",
                Look = "装备窗口右手格是'和平使者'冲锋枪；背包槽是背包；口袋 #1 是物资箱、口袋 #2 是手枪",
                Stage = HlSetup,
                Check = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    bool ok = GearWindow.Items().Contains(_hlSmg) && e.afterhourPocketSlotInvLeft.childItem == _hlCrate && e.afterhourPocketSlotInvRight.childItem == _hlPistol
                        && e.afterhourPocketSlotInvBackpack.childItem == _hlBag && _hlFill > 0;
                    return (ok ? "对" : "不对") + "：冲锋枪在装备窗口 " + GearWindow.Items().Contains(_hlSmg) + "；口袋 #1 " + (e.afterhourPocketSlotInvLeft.childItem == _hlCrate ? "物资箱" : "不是物资箱")
                        + "；口袋 #2 " + (e.afterhourPocketSlotInvRight.childItem == _hlPistol ? "手枪" : "不是手枪") + "；背包槽 " + _hlBag.identifier + "（塞了 " + _hlBagFill + " 件螺丝）；主库存塞了 " + _hlFill + " 件螺丝";
                }
            });

            _steps.Add(new Step
            {
                Slug = "homeload-tip", Name = "装备窗口里的冲锋枪弹原版提示框：layout 的 tooltip original 开着", Shot = false, Pause = 1f,
                Stage = () => { bool ok; string s = DevTip(_hlSmg, out ok); return ok || Fail(s); },
                Check = () =>
                {

                    bool shownOk; DevTip(_hlSmg, out shownOk);
                    string line = LayoutLine("tooltip|original|");
                    bool ok = line != "" && !line.EndsWith("closed");
                    bool o; DevTip(null, out o);
                    return (ok ? "对" : "不对") + "：" + line;
                }
            });
            _steps.Add(new Step
            {
                Slug = "homeload-back", Name = "回店（原版回店流程，不弹地面确认）", Shot = false, Pause = 5f,
                Stage = () => { ModHelper.ReturnFromAfterhour(false); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "homeload-shop", Name = "回到店里：冲锋枪、手枪、物资箱、背包一件不少",
                Look = "店里的画面；冲锋枪在后台柜台、主库存、展示柜、储藏区里、背包里、空口袋或前台柜台的某一处；过一会儿左上弹提示条写它放到了哪",
                Stage = () => true,
                Check = () =>
                {




                    bool extraOk = _hlExtra.childItem == null && HlInStore(_hlExtraCrate) && _hlExtraCrate.parentInventory != (GameInventory)EmporiumEntry.Instance.frontInvinvElement;
                    bool ok = !RunSession.Active && HlKept(_hlSmg) && HlKept(_hlPistol) && HlKept(_hlCrate) && HlInStore(_hlBag) && extraOk;
                    string line = (ok ? "对" : "不对") + "：还在夜行 " + RunSession.Active + "；冲锋枪 " + HlWhere(_hlSmg) + "；手枪 " + HlWhere(_hlPistol)
                        + "；物资箱 " + HlWhere(_hlCrate) + "；背包 " + HlWhere(_hlBag) + "；额外口袋的箱子 " + HlWhere(_hlExtraCrate);
                    ProbeLog.Line("[homeload] " + line);
                    ProbeLog.Flush();
                    return line;
                }
            });

            AddOverflowSteps();
        }
    }
}

namespace NightRun
{










    internal static partial class DevInspect
    {
        private const string OvBox = "loot_crate_medical";
        private static readonly List<GameItem> _ovBoxes = new List<GameItem>();
        private static readonly List<HomeReturn.Kind> _ovKinds = new List<HomeReturn.Kind>();
        private static string _ovFillNote = "", _ovGridBefore = "";
        private static bool _ovBoxFits;
        private static int _ovCleared = -1;
        private static GameItem _ovPut, _ovBag, _ovBagInner, _ovGateOn, _ovGateOff, _ovLedgerKept;
        private static string _ovMoved, _ovMovedWant;

        private static bool OvFill()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || RunSession.Active) return Fail("不在店里");
            OverflowCrate.ClearAll("测试开头");
            int back = HlFillUp(e.backInvinvElement), inv = HlFillUp(e.invElement), show = HlFillUp(e.showcaseElement), bays = 0;
            foreach (GameItem bay in new List<GameItem>(e.GetAllOwnedItemsShallow(false)))
                if (bay != null && bay.IsGameItemType("STORAGE")) bays += HlFillUp(bay);
            GameItem test = ModHelper.SpawnItem(OvBox);
            if (test == null) return Fail(OvBox + " 生成失败");
            e.TryAddToPlayerInv(test);
            _ovBoxFits = test.parentInventory != null;
            test.Destroy();
            _ovFillNote = "塞了螺丝：后台柜台 " + back + "、主库存 " + inv + "、展示柜 " + show + "、储藏区 " + bays;
            ProbeLog.Line("[overflow] " + _ovFillNote + "；6×4 封箱店里放得下 " + _ovBoxFits);
            return true;
        }

        private static bool OvSend(int count)
        {
            _ovKinds.Clear();
            for (int i = 0; i < count; i++)
            {
                GameItem b = ModHelper.SpawnItem(OvBox);
                if (b == null) return Fail(OvBox + " 生成失败");
                if (b.parentInventory != null) return Fail(OvBox + " 生成出来就在格子里了（" + HomeReturn.PlaceName(b.parentInventory) + "）");
                string where;
                HomeReturn.Kind k = HomeReturn.SendToStore(b, x => x.parentInventory == null, false, out where);
                if (k != HomeReturn.Kind.Lost) HomeReturn.Note(b, k, where);
                _ovBoxes.Add(b); _ovKinds.Add(k);
                ProbeLog.Line("[overflow] 一只封箱：" + k + "，" + where);
            }
            HomeReturn.DevFlushNow();
            return true;
        }

        private static string OvAllInside()
        {
            int inside = 0;
            foreach (GameItem b in _ovBoxes) if (b != null && b.parentInventory == OverflowCrate.Inner()) inside++;
            return inside + "/" + _ovBoxes.Count;
        }

        private static void AddOverflowSteps()
        {
            _steps.Add(new Step
            {
                Slug = "overflow-fill", Name = "店里四处塞满", Shot = false,
                Stage = OvFill,
                Check = () => (!_ovBoxFits ? "对" : "不对") + "：" + _ovFillNote + "；6×4 封箱店里放得下 " + _ovBoxFits
            });


            _steps.Add(new Step
            {
                Slug = "overflow-bagslot", Name = "背包槽里的大背包店里放不下：不留在背包槽，进临时储藏区（看板 546）",
                Look = "店里画面右上'临时储藏区'窗口里一只大背包",
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    GameSlotInventory slot = e.afterhourPocketSlotInvBackpack;
                    if (slot == null) return Fail("没有背包槽");
                    if (slot.childItem != null) { ProbeLog.Line("[overflow] 背包槽里原来的 " + slot.childItem.identifier + " 删掉"); slot.childItem.Destroy(); }
                    _ovBag = ModHelper.SpawnItem("backpack_large");
                    if (_ovBag == null) return Fail("backpack_large 生成失败");
                    slot.TryAcceptAll(_ovBag);
                    if (slot.childItem != _ovBag) return Fail("大背包放不进背包槽");


                    _ovBagInner = ModHelper.SpawnItem("bandage");
                    if (_ovBagInner != null) GraphUtils.TryAcceptAll(_ovBag, _ovBagInner, -1);
                    if (_ovBagInner != null && _ovBagInner.parentInventory == null) { ProbeLog.Line("[overflow] 绷带当场放不进刚生成的背包，这步不核对背包里的东西"); _ovBagInner.Destroy(); _ovBagInner = null; }
                    ProbeLog.Line("[overflow] 绷带放进背包后在 " + (_ovBagInner != null ? GameBridge.WhereIs(_ovBagInner) ?? "哪儿都不在" : "没生成") + "；背包里 " + GameBridge.Kids(_ovBag, "临时储藏区测试").Count + " 件");
                    GearWindow.TransferPocketsFirst();
                    ProbeLog.Line("[overflow] 搬完绷带在 " + (_ovBagInner != null ? GameBridge.WhereIs(_ovBagInner) ?? "哪儿都不在" : "没生成") + "；背包里 " + GameBridge.Kids(_ovBag, "临时储藏区测试").Count + " 件");
                    HomeReturn.DevFlushNow();
                    return true;
                },
                Check = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    bool inCrate = _ovBag != null && _ovBag.parentInventory == OverflowCrate.Inner();
                    bool innerKept = _ovBagInner == null || _ovBag != null && GameBridge.Kids(_ovBag, "临时储藏区测试").Contains(_ovBagInner);
                    bool ok = inCrate && innerKept && e.afterhourPocketSlotInvBackpack.childItem == null;
                    string tip = string.Join(" | ", HomeReturn.DevLastLines.ToArray());
                    string line = (ok ? "对" : "不对") + "：背包在临时储藏区 " + inCrate + "，背包槽空了 " + (e.afterhourPocketSlotInvBackpack.childItem == null)
                        + "，绷带还在背包里 " + innerKept + "；提示条：" + tip;

                    if (_ovBag != null) { if (_ovBag.parentInventory != null) _ovBag.parentInventory.Expel(_ovBag); _ovBag.Destroy(); _ovBag = null; }
                    return line;
                }
            });


            _steps.Add(new Step
            {
                Slug = "overflow-gate", Name = "回店时原版放不下要销毁的进临时储藏区；不在回店时照原版销毁", Shot = false,
                Stage = () =>
                {

                    _ovGateOff = ModHelper.SpawnItem("bandage");
                    if (_ovGateOff != null) GraphUtils.DestroyIfUnplaced(_ovGateOff, "测试：不在回店");
                    HomeReturn.OpenReturnGate();
                    _ovGateOn = ModHelper.SpawnItem("bandage");
                    if (_ovGateOn == null) return Fail("bandage 生成失败");
                    bool placed = GraphUtils.DestroyIfUnplaced(_ovGateOn, "测试：回店");
                    ProbeLog.Line("[overflow] 回店时交给原版销毁的绷带：返回 " + placed + "，在 " + (GameBridge.WhereIs(_ovGateOn) ?? "哪儿都不在") + "；门开着 " + HomeReturn.ReturnGate);
                    HomeReturn.DevFlushNow();
                    return true;
                },
                Check = () =>
                {
                    bool offGone = _ovGateOff == null || _ovGateOff.parentInventory == null && (_ovGateOff as GameItemElement) != null && ((GameItemElement)_ovGateOff).IsDestroyed();
                    bool onCrate = _ovGateOn != null && _ovGateOn.parentInventory == OverflowCrate.Inner();
                    bool ok = offGone && onCrate;
                    string line = (ok ? "对" : "不对") + "：回店时那卷绷带在临时储藏区 " + onCrate + "；不在回店时那卷照原版销毁了 " + offGone
                        + "；提示条：" + string.Join(" | ", HomeReturn.DevLastLines.ToArray());
                    if (_ovGateOn != null) { if (_ovGateOn.parentInventory != null) _ovGateOn.parentInventory.Expel(_ovGateOn); _ovGateOn.Destroy(); _ovGateOn = null; }
                    return line;
                }
            });


            _steps.Add(new Step
            {
                Slug = "overflow-front", Name = "回店时原版兜底放不下的不上前台柜台，进临时储藏区", Shot = false,
                Stage = () =>
                {
                    HomeReturn.OpenReturnGate();
                    _ovGateOn = ModHelper.SpawnItem("backpack_large");
                    if (_ovGateOn == null) return Fail("backpack_large 生成失败");
                    GraphUtils.EmporiumTryAdd(_ovGateOn);
                    HomeReturn.DevFlushNow();
                    return true;
                },
                Check = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    bool onCrate = _ovGateOn != null && _ovGateOn.parentInventory == OverflowCrate.Inner();
                    bool onFront = _ovGateOn != null && _ovGateOn.parentInventory == (GameInventory)e.frontInvinvElement;
                    bool ok = onCrate && !onFront;
                    string line = (ok ? "对" : "不对") + "：大背包在临时储藏区 " + onCrate + "，在前台柜台 " + onFront + "；提示条：" + string.Join(" | ", HomeReturn.DevLastLines.ToArray());
                    if (_ovGateOn != null) { if (_ovGateOn.parentInventory != null) _ovGateOn.parentInventory.Expel(_ovGateOn); _ovGateOn.Destroy(); _ovGateOn = null; }
                    return line;
                }
            });

            _steps.Add(new Step
            {
                Slug = "overflow-ledger", Name = "回店去向账：放进临时储藏区的写临时储藏区，销毁的写没了", Shot = false,
                Stage = () =>
                {
                    ReturnLedger.DevClear();
                    _ovLedgerKept = ModHelper.SpawnItem("bandage_item");
                    GameItem lost = ModHelper.SpawnItem("bandage_item");
                    if (_ovLedgerKept == null || lost == null) return Fail("bandage_item 生成失败");
                    ReturnLedger.DevTrack(_ovLedgerKept, "口袋1");
                    ReturnLedger.DevTrack(lost, "背包槽");
                    if (OverflowCrate.TryPut(_ovLedgerKept, x => x.parentInventory == null) == null) return Fail("绷带放不进临时储藏区");
                    lost.Destroy();
                    ReturnLedger.DevFinishNow();
                    return true;
                },
                Check = () =>
                {
                    var l = ReturnLedger.DevLastLines;
                    bool ok = l.Count == 2 && l[0].Contains("口袋1 → 临时储藏区") && l[1].Contains("背包槽 → 没了");
                    string line = (ok ? "对" : "不对") + "：" + string.Join(" | ", l.ToArray());
                    if (_ovLedgerKept != null) { if (_ovLedgerKept.parentInventory != null) _ovLedgerKept.parentInventory.Expel(_ovLedgerKept); _ovLedgerKept.Destroy(); _ovLedgerKept = null; }
                    return line;
                }
            });
            _steps.Add(new Step
            {
                Slug = "overflow-send", Name = "三只封箱走回店送东西的路：进临时储藏区窗口",
                Look = "店里画面右上一个'临时储藏区'窗口，没有关闭按钮，里面三只医疗舱物资箱；左上提示条'店内空间不足，……已放入临时储藏区。结束这一天时……'",
                Stage = () => { _ovBoxes.Clear(); return OvSend(3); },
                Check = () =>
                {
                    bool allCrate = _ovKinds.Count == 3 && _ovKinds.TrueForAll(k => k == HomeReturn.Kind.Crate);
                    string tip = string.Join(" | ", HomeReturn.DevLastLines.ToArray());
                    bool ok = allCrate && OverflowCrate.IsOpen && OvAllInside() == "3/3" && tip.Contains(Loc.T("nightrun.item.overflow_name"));
                    _ovGridBefore = OverflowCrate.DevGridSize;
                    return (ok ? "对" : "不对") + "：去处 " + string.Join("、", _ovKinds.ConvertAll(k => k.ToString()).ToArray()) + "；窗口开着 " + OverflowCrate.IsOpen
                        + "，格子 " + OverflowCrate.DevGridSize + "，在里面 " + OvAllInside() + "；提示条：" + tip;
                }
            });
            _steps.Add(new Step
            {
                Slug = "overflow-layout", Name = "界面清单：有临时储藏区的窗口行，里面的东西写 overflow，店里主库存叫 inventory", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    string win = LayoutLine("window|" + Loc.T("nightrun.item.overflow_name") + "|");
                    string all = LayoutAll();
                    bool inside = all.Contains(",overflow,"), grid = LayoutLine("grid|overflow|") != "", inv = LayoutLine("grid|inventory|") != "";
                    bool ok = win != "" && inside && grid && inv;
                    return (ok ? "对" : "不对") + "：窗口行 " + (win != "") + "，物品写 overflow " + inside + "，格子 overflow " + grid + "，格子 inventory " + inv;
                }
            });
            _steps.Add(new Step
            {
                Slug = "overflow-grow", Name = "再来五只：格子撑大，八只都在",
                Look = "临时储藏区窗口变大，八只医疗舱物资箱都在里面，窗口没伸出画面",
                Stage = () => OvSend(5),
                Check = () =>
                {
                    bool ok = _ovKinds.TrueForAll(k => k == HomeReturn.Kind.Crate) && OvAllInside() == "8/8" && OverflowCrate.DevGridSize != _ovGridBefore;
                    return (ok ? "对" : "不对") + "：格子 " + _ovGridBefore + " → " + OverflowCrate.DevGridSize + "，在里面 " + OvAllInside();
                }
            });
            _steps.Add(new Step
            {
                Slug = "overflow-noput", Name = "只能往外拖：往临时储藏区里放一件螺丝（和拖进去同一个格子判断）被拒", Shot = false,
                Stage = () =>
                {
                    GameInventory inv = OverflowCrate.Inner();
                    if (inv == null) return Fail("临时储藏区没开");
                    _ovPut = ModHelper.SpawnItem(HlFiller);
                    if (_ovPut == null) return Fail(HlFiller + " 生成失败");
                    GraphUtils.TryAcceptAll(inv, _ovPut, -1);
                    return true;
                },
                Check = () =>
                {
                    bool refused = _ovPut != null && _ovPut.parentInventory == null;
                    string line = (refused ? "对" : "不对") + "：螺丝" + (refused ? "没放进去" : "放进去了");
                    if (_ovPut != null) _ovPut.Destroy();
                    return line;
                }
            });
            _steps.Add(new Step
            {
                Slug = "overflow-empty", Name = "拿空就消失：八只一件件挪到外出地面，最后一件拿走后窗口关掉", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    foreach (GameItem b in OverflowCrate.Items())
                    {
                        if (b.parentInventory != null) b.parentInventory.Expel(b);
                        GraphUtils.TryAcceptAll(e.afterhourInventory, b, -1);
                        if (b.parentInventory == null) b.Destroy();
                    }
                    return true;
                },
                Check = () =>
                {
                    bool ok = !OverflowCrate.IsOpen;
                    foreach (GameItem b in _ovBoxes) if (b != null) b.Destroy();
                    _ovBoxes.Clear();
                    return (ok ? "对" : "不对") + "：拿空以后窗口开着 " + OverflowCrate.IsOpen;
                }
            });
            _steps.Add(new Step
            {
                Slug = "overflow-sleep", Name = "睡觉清空：再放两只，窗口连同里面的东西一起清掉", Shot = false,
                Stage = () =>
                {
                    if (!OvSend(2)) return false;
                    _ovCleared = OverflowCrate.ClearAll("测试");
                    return true;
                },
                Check = () => (_ovCleared == 2 && !OverflowCrate.IsOpen ? "对" : "不对") + "：清掉 " + _ovCleared + " 件，窗口开着 " + OverflowCrate.IsOpen
            });

            _steps.Add(new Step
            {
                Slug = "overflow-moved", Name = "回店放好后被挪进别的容器：提示条和去向账写收进了哪，玩家拖过的、没动的不提", Pause = 1f,
                Look = "提示条一条：绷带被其他模组收进了大背包的名字。",
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    ReturnLedger.DevClear();
                    GameItem box = ModHelper.SpawnItem("backpack_large");
                    GameItem[] b = { ModHelper.SpawnItem("bandage_item"), ModHelper.SpawnItem("bandage_item"), ModHelper.SpawnItem("bandage_item") };
                    if (box == null || b[0] == null || b[1] == null || b[2] == null) return Fail("生成失败");

                    foreach (GameItem old in new List<GameItem>(e.backInvinvElement.childItems)) if (old != null) { e.backInvinvElement.Expel(old); old.Destroy(); }
                    e.TryAddToPlayerInv(box);
                    foreach (GameItem it in b) { e.TryAddToPlayerInv(it); ReturnLedger.DevTrack(it, "背包槽"); }
                    if (box.parentInventory == null || b[0].parentInventory == null || b[1].parentInventory == null) return Fail("店里放不下");
                    ReturnLedger.DevSettleNow();
                    GraphUtils.TryAcceptAll(box, b[0], -1);
                    ReturnLedger.PlayerHolds(b[1]);
                    GraphUtils.TryAcceptAll(box, b[1], -1);
                    string boxName = box.name;
                    ReturnLedger.DevFinishNow();
                    HomeReturn.DevFlushNow();
                    _ovMoved = string.Join(" | ", HomeReturn.DevLastLines.ToArray());
                    _ovMovedWant = Loc.T("nightrun.home.moved", HomeReturn.NameOf(b[2]), boxName);
                    foreach (GameItem it in new[] { b[0], b[1], b[2], box })
                        if (it != null && it.unitCount > 0) { if (it.parentInventory != null) it.parentInventory.Expel(it); it.Destroy(); }
                    return true;
                },
                Check = () =>
                {
                    var l = ReturnLedger.DevLastLines;
                    int marked = 0;
                    foreach (string x in l) if (x.Contains("被挪走")) marked++;
                    bool ok = marked == 1 && _ovMoved == _ovMovedWant;
                    return (ok ? "对" : "不对") + "：提示条 " + _ovMoved + "（要 " + _ovMovedWant + "）；账 " + string.Join(" | ", l.ToArray());
                }
            });
        }
    }
}

#if !NR_RELEASE


namespace NightRun
{











    internal static partial class DevInspect
    {
        private const string WhMod = "yexiaoyang.InteriorExpansion";
        private const string WhReceiverId = "yexiaoyang.WarehouseReceiver";
        private static GameItem _whReceiver, _whStored;
        private static string _whStoredFrom;

        private static void AddWarehouseSteps(bool setup)
        {
            KeepAfterLeave = true;
            if (setup)
            {
                SsAct("wh239-skip", "目标板点'今晚不外出'回店", () => RunSession.DevSkipTonight() || Fail("目标板没开着"), 1.5f);
                SsAct("wh239-skip-confirm", "原版确认框开着就点'离开'", () =>
                {
                    if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                    return true;
                }, 4f);
                SsCheck("wh239-room", "把领地与革命的储物室写成已建好 1 级，存档", (j, s) =>
                {
                    if (!WhRunning(j)) return;
                    string was = ModHelper.GetModData(WhMod, "rooms.v1", "");
                    s.Add("原来 rooms.v1 = " + (string.IsNullOrEmpty(was) ? "（没有）" : was.Length > 300 ? was.Substring(0, 300) + "…" : was));
                    const string room = "{\"DefName\":\"yexiaoyang.StorageRoom\",\"CompletedLevel\":1,\"TargetLevel\":1}";
                    string now;
                    if (string.IsNullOrEmpty(was)) now = "{\"Version\":1,\"Rooms\":[" + room + "]}";
                    else if (was.Contains("\"yexiaoyang.StorageRoom\"")) now = null;
                    else if (was.Contains("\"Rooms\":[]")) now = was.Replace("\"Rooms\":[]", "\"Rooms\":[" + room + "]");
                    else if (was.Contains("\"Rooms\":[")) now = was.Replace("\"Rooms\":[", "\"Rooms\":[" + room + ",");
                    else now = "";

                    const string zero = "{\"DefName\":\"yexiaoyang.StorageRoom\",\"CompletedLevel\":0,\"TargetLevel\":0,";
                    const string one = "{\"DefName\":\"yexiaoyang.StorageRoom\",\"CompletedLevel\":1,\"TargetLevel\":1,";
                    if (!string.IsNullOrEmpty(was) && was.Contains(zero)) now = was.Replace(zero, one);
                    if (!string.IsNullOrEmpty(was) && was.Contains(one)) { s.Add("储物室已经是 1 级，不改"); return; }
                    j.Want(now != "" && now != null, "rooms.v1 认得出格式、储物室还没建", was);
                    if (string.IsNullOrEmpty(now)) return;


                    DevSaveModData.Set(WhMod, "rooms.v1", now);
                    bool ok;
                    string saved = GameCmds.SaveGame(() => "", x => ProbeLog.Line("[仓库测试] 存档 " + x), out ok);
                    DevSaveModData.Off();
                    s.Add("存档：" + saved);
                    j.Want(ok, "存上了", saved);
                    string after = ModHelper.GetModData(WhMod, "rooms.v1", "");
                    j.Want(after.Contains("{\"DefName\":\"yexiaoyang.StorageRoom\",\"CompletedLevel\":1,"), "存档后 rooms.v1 里储物室是 1 级", after.Length > 300 ? after.Substring(0, 300) : after);
                });
                SsAct("wh239-setup-end", "收尾", () => { KeepAfterLeave = false; return true; }, 0.5f);
                return;
            }

            SsCheck("wh239-shop", "读档后在目标板上：生成仓库接收器、背上背包、接收器放进背包，往接收器上放一卷绷带（进仓库）", (j, s) =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null) { j.Want(false, "有店", "没有 EmporiumEntry"); return; }
                if (!WhRunning(j)) return;
                s.Add("rooms.v1 = " + ModHelper.GetModData(WhMod, "rooms.v1", "（没有）"));
                _whReceiver = ModHelper.SpawnItem(WhReceiverId);
                j.Want(_whReceiver != null, "接收器生成得出来", "SpawnItem 返回空（领地与革命没启用？）");
                if (_whReceiver == null) return;
                GameSlotInventory packSlot = e.afterhourPocketSlotInvBackpack;
                if (packSlot != null && packSlot.childItem == null)
                {
                    GameItem pack = ModHelper.SpawnItem("backpack_large");
                    if (pack != null) packSlot.TryAcceptAll(pack);
                }
                GameItem bag = packSlot != null ? packSlot.childItem : null;
                j.Want(bag != null, "背包槽里有背包", "没有");
                if (bag == null) return;
                GraphUtils.TryAcceptAll(bag, _whReceiver, -1);
                s.Add("接收器在 " + GameBridge.DevWhere(_whReceiver));
                _whStored = ModHelper.SpawnItem("bandage");
                if (_whStored == null) _whStored = ModHelper.SpawnItem("bottled_water");
                j.Want(_whStored != null, "绷带生成得出来", "没有");
                if (_whStored == null) return;
                GeneralHelper.SetItemOwned(_whStored);
                GameBridge.DevToGround(_whStored);
                int left = GraphUtils.TryAcceptAll(_whReceiver, _whStored, -1);
                _whStoredFrom = GameBridge.DevWhere(_whStored);
                s.Add(_whStored.identifier + " 往接收器上放：剩 " + left + " 份，现在在 " + _whStoredFrom + "（父库存 " + InvName(_whStored.parentInventory) + "）");
                j.Want(left == 0 && _whStored.parentInventory != null && _whStored.parentInventory != e.invElement, "进了仓库", _whStoredFrom);
            });
            SsAct("wh239-go", "目标板选贼窝出发", () => RunSession.DevGo(NightRun.Rules.Sites.DenId) || Fail("贼窝出发不了"), 3f);
            BdStep("wh239-open", "夜里双击背包里的接收器打开仓库", "仓库窗口画出来没有、在不在最上层、有没有被夜行的界面盖住", () =>
            {
                if (_whReceiver == null) return Fail("没有接收器");
                try { _whReceiver.ActivateSlotItem(); }
                catch (Exception ex) { return Fail("打开出错 " + ex.GetType().Name + ": " + ex.Message); }
                return true;
            }, () => WhState("打开后"), true, 2f);
            SsCheck("wh239-take", "夜里仓库里的绷带：拿不拿得出来、照玩家拖放放到地面", (j, s) =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (_whStored == null || e == null) { j.Want(false, "有绷带", "没有"); return; }
                s.Add(WhState("放之前"));
                bool mayRemove = false;
                try { mayRemove = _whStored.MayRemove(); } catch (Exception) { }
                bool owned = GeneralHelper.IsItemEffectivelyOwned(_whStored);
                bool may = GeneralHelper.MayPlayerInsertInto(e.afterhourInventory);
                string from = GameBridge.DevWhere(_whStored);
                int left = GraphUtils.TryAcceptAll(e.afterhourInventory, _whStored, -1);
                string now = GameBridge.DevWhere(_whStored);
                s.Add("MayRemove " + mayRemove + "，算玩家的 " + owned + "，地面让放 " + may + "；" + from + " → " + now + "，剩 " + left + " 份");
                j.Want(mayRemove && left == 0 && _whStored.parentInventory == e.afterhourInventory, "拿得出来、落到地面", now);
            });

            SsCheck("wh239-again", "夜里把绷带从地面放回接收器（又进仓库）", (j, s) =>
            {
                if (_whStored == null || _whReceiver == null) { j.Want(false, "有绷带和接收器", "没有"); return; }
                int left = GraphUtils.TryAcceptAll(_whReceiver, _whStored, -1);
                s.Add("剩 " + left + " 份；" + WhPlace());
                j.Want(left == 0 && WhInWarehouse(), "进了仓库", WhPlace());
            });
            SsAct("wh239-room-in", "进一间房", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 2f);
            SsAct("wh239-down", "没保险倒下", () => { RunSession.DevDown(); return true; }, 8f);
            SsCheck("wh239-lost", "倒下后：背包里的接收器和别的携带物一样没了，仓库里的绷带还在", (j, s) =>
            {
                bool owned = EmporiumEntry.Instance.GetAllOwnedItems(false, false).Contains(_whReceiver);
                s.Add("结算开着 " + SummaryView.IsOpen + "；接收器在 " + GameBridge.DevWhere(_whReceiver) + "；" + WhPlace());
                j.Want(SummaryView.IsOpen, "结算窗口开着", "没开");
                j.Want(!owned && _whReceiver.parentInventory == null, "接收器没了", GameBridge.DevWhere(_whReceiver));
                j.Want(WhInWarehouse(), "仓库里的绷带还在", WhPlace());
            });
            SsAct("wh239-back", "返回店铺", () => { SummaryView.DevBack(); return true; }, 5f);
            SsCheck("wh239-home", "回店后仓库里的绷带还在", (j, s) =>
            {
                s.Add("还在外面 " + RunSession.Active + "；" + WhPlace());
                j.Want(!RunSession.Active && WhInWarehouse(), "回到店里、绷带在仓库", WhPlace());
            });
            SsAct("wh239-end", "收尾", () => { KeepAfterLeave = false; return true; }, 0.5f);
        }






        internal static class DevSaveModData
        {
            private const string HarmonyId = "nightrun.dev.savemoddata";
            private static HarmonyLib.Harmony _h;
            private static string _mod, _key, _value;

            public static void Set(string mod, string key, string value)
            {
                _mod = mod; _key = key; _value = value;
                if (_h != null) return;
                _h = new HarmonyLib.Harmony(HarmonyId);
                _h.Patch(HarmonyLib.AccessTools.Method(typeof(PlayerStore), "SaveGame"),
                    prefix: new HarmonyLib.HarmonyMethod(typeof(DevSaveModData), nameof(Prefix)) { priority = HarmonyLib.Priority.Last });
            }

            public static void Off()
            {
                _value = null;
                if (_h == null) return;
                _h.UnpatchAll(HarmonyId);
                _h = null;
            }

            private static void Prefix()
            {
                if (_value == null) return;
                ModHelper.SetModData(_mod, _key, _value);
                ProbeLog.Line("[仓库测试] 存档前写 " + _mod + ":" + _key);
            }
        }

        private static bool WhInWarehouse()
        {
            return _whStored != null && _whStored.parentInventory != null && InvName(_whStored.parentInventory).Contains("Warehouse");
        }

        private static string WhPlace()
        {
            return _whStored == null ? "没有绷带" : "绷带在 " + GameBridge.DevWhere(_whStored) + "（父库存 " + InvName(_whStored.parentInventory) + "）";
        }


        private static bool WhRunning(BdJudge j)
        {
            bool on = ModHelper.IsModRunning(WhMod);
            if (!on) j.Want(false, "领地与革命在跑", "没开着：先查第 1 份的 mod 启用名单和 mod-audit.log（running=True trust=Match）");
            return on;
        }

        private static string InvName(GameInventory inv)
        {
            if (inv == null) return "空";
            GameItem owner = null;
            try { owner = GraphUtils.FindParentType<GameItem>(inv, null, null); } catch (Exception) { }
            return (owner != null ? owner.identifier : "（顶层）") + "/" + inv.GetType().Name;
        }


        private static string WhState(string when)
        {
            if (_whStored == null) return when + "：没有绷带";
            var sb = new System.Text.StringBuilder(when + "：绷带在 " + GameBridge.DevWhere(_whStored) + "（父库存 " + InvName(_whStored.parentInventory) + "）");
            GameItemElement el = _whStored as GameItemElement;
            RectTransform rt = el != null && el.handler != null ? el.handler.rectTransform : null;
            if (rt == null || !rt.gameObject.activeInHierarchy) { sb.Append("；图没画出来（").Append(rt == null ? "没有界面" : "没启用").Append("）"); return sb.ToString(); }
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Canvas c = rt.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 p = (RectTransformUtility.WorldToScreenPoint(cam, corners[0]) + RectTransformUtility.WorldToScreenPoint(cam, corners[2])) / 2f;
            sb.Append("；图中心 ").Append(Mathf.RoundToInt(p.x)).Append(',').Append(Mathf.RoundToInt(Screen.height - p.y));
            if (EventSystem.current == null) return sb.Append("；没有 EventSystem").ToString();
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = p }, hits);
            sb.Append("；最上层：");
            for (int i = 0; i < hits.Count && i < 3; i++)
            {
                bool ours;
                GameObject go = hits[i].gameObject;
                sb.Append(i + 1).Append(") ").Append(DevLayoutExport.DevPath(go.transform, 3)).Append(" 窗口=").Append(DevConsoleBag.Owner(go, out ours)).Append(ours ? "（我们的）" : "").Append(' ');
            }
            if (hits.Count == 0) sb.Append("没有东西接点击");
            ProbeLog.Line("[仓库测试] " + sb);
            return sb.ToString();
        }
    }
}
#endif

#if !NR_RELEASE


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static readonly Dictionary<string, GameItem> _rb = new Dictionary<string, GameItem>();
        private static readonly Dictionary<string, GameInventory> _rbFrom = new Dictionary<string, GameInventory>();
        private static List<GameItem> _rbTools, _rbCards;
        private static GameItem RbGet(string key) { GameItem it; return _rb.TryGetValue(key, out it) ? it : null; }


        private static bool RbMain(string key, string id)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            string why = "";
            for (int i = 0; i < 200; i++)
            {
                GameItem it = GameBridge.DevStoreGive(id, out why);
                if (it != null) { _rb[key] = it; return true; }
                GameItem drop = null;
                foreach (GameItem g in e.invElement.childItems) if (g != null && !_rb.ContainsValue(g)) drop = g;
                if (drop == null) break;
                drop.Destroy();
            }
            return Fail(key + "：" + why);
        }

        private static GameItem RbInto(string box, string id)
        {
            string why;
            GameItem it = GameBridge.DevGiveInto(RbGet(box), id, out why);
            if (it == null) Fail(id + " 放不进 " + box + "：" + why);
            return it;
        }


        private static bool RbPack(string key)
        {
            GameItem it = RbGet(key);
            foreach (string box in new[] { "bag", "sec", "eng" })
            {
                GameItem b = RbGet(box);
                if (b == null) continue;
                GraphUtils.TryAcceptAll(b, it, -1);
                if (it.parentInventory != null && it.parentInventory.GetParentItem() == b) return true;
            }
            return Fail(key + " 哪只包都放不下");
        }

        private static string RbHome(GameItem it, out bool ok)
        {
            ok = false;
            if (it == null) return "没生成";
            if (Gone(it)) return "没了";
            GameInventory root = it.parentInventory;
            for (int i = 0; i < 12; i++)
            {
                GameItem up = root.GetParentItem();
                if (up == null || up.parentInventory == null) break;
                root = up.parentInventory;
            }
            ok = HlInStore(it) && root != (GameInventory)EmporiumEntry.Instance.frontInvinvElement;
            return HlWhere(it);
        }

        private static void AddReturnBagSteps()
        {
            _room = "returnbag";
            KeepAfterLeave = true;
            MCheck("rb-setup", "主库存里放好几只包和里面的东西，开库存窗口拿三只包（背包槽、两个口袋），东西从别的包里挪进背包，关窗口出发", () =>
            {
                _rb.Clear(); _rbFrom.Clear();
                if (!GnReset()) return "不对：" + _why;
                EmporiumEntry e = EmporiumEntry.Instance;
                foreach (GameSlotInventory s in new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                    if (s.childItem != null) s.childItem.Destroy();
                if (!RbMain("satchel", "satchel") || !RbMain("kids", "kids_backpack") || !RbMain("toolbox", "toolbox")
                    || !RbMain("cNest", "backpack_medium") || !RbMain("cDead", "fanny_pack") || !RbMain("cFront", "backpack_small") || !RbMain("cTaken", "kids_backpack")
                    || !RbMain("cShop", "backpack_medium_military") || !RbMain("box2", "toolbox") || !RbMain("bag", "backpack_large")) return "不对：" + _why;

                _rbTools = new List<GameItem>();
                string why;
                foreach (string t in new[] { "magnifier", "screwdriver", "wire_cutter", "welder", "uv_filter", "flashlight", "crowbar" })
                {
                    GameItem x = GameBridge.DevGiveInto(RbGet("toolbox"), t, out why);
                    if (x != null) _rbTools.Add(x);
                }
                if (_rbTools.Count < 3) return "不对：工具箱只装进 " + _rbTools.Count + " 件工具";
                GraphUtils.TryAcceptAll(RbGet("satchel"), RbGet("toolbox"), -1);
                if (RbGet("toolbox").parentInventory.GetParentItem() != RbGet("satchel")) return "不对：工具箱放不进挎包";

                string wid = null, tried = "";
                foreach (string[] p in new[] { new[] { "handmade_pistol", "silencer" }, new[] { "heavy_handmade_pistol", "silencer" }, new[] { "heavy_handmade_pistol", "mag_10mm" } })
                {
                    string id = p[0];
                    GameItem w = GameBridge.DevGiveInto(RbGet("kids"), id, out why);
                    if (w == null) { tried += why + "；"; continue; }
                    GameBridge.DevGiveInto(w, p[1], out why);
                    if (GameBridge.Kids(w, "returnbag").Count == 0) { tried += why + "；"; w.Destroy(); continue; }
                    _rb["wallet"] = w; wid = id;
                    break;
                }
                if (wid == null) return "不对：儿童背包里放不进装着东西的小件：" + tried;
                _rbCards = GameBridge.Kids(RbGet("wallet"), "returnbag");

                GraphUtils.TryAcceptAll(RbGet("cNest"), RbGet("box2"), -1);
                if (RbGet("box2").parentInventory.GetParentItem() != RbGet("cNest")) return "不对：第二只工具箱放不进中背包";
                foreach (string[] p in new[] { new[] { "iNest", "box2", "screwdriver" }, new[] { "iDead", "cDead", "bandage_item" }, new[] { "iFront", "cFront", "pink_injector" },
                    new[] { "iTaken", "cTaken", "topical_bandage_item" }, new[] { "iShop", "cShop", "energy_credit" }, new[] { "iBag", "bag", "wire_cutter" } })
                {
                    GameItem x = RbInto(p[1], p[2]);
                    if (x == null) return "不对：" + _why;
                    _rb[p[0]] = x;
                    _rbFrom[p[0]] = x.parentInventory;
                }

                RunSession.OpenShelf();
                if (!StoreShelf.IsOpen) return "不对：库存窗口没打开";
                e.afterhourPocketSlotInvBackpack.TryAcceptAll(RbGet("bag"));
                e.afterhourPocketSlotInvLeft.TryAcceptAll(RbGet("satchel"));
                e.afterhourPocketSlotInvRight.TryAcceptAll(RbGet("kids"));
                e.Validate(true);
                if (e.afterhourPocketSlotInvBackpack.childItem != RbGet("bag") || e.afterhourPocketSlotInvLeft.childItem != RbGet("satchel") || e.afterhourPocketSlotInvRight.childItem != RbGet("kids"))
                    return "不对：三只包没放上身";
                foreach (string k in new[] { "iNest", "iDead", "iFront", "iTaken", "iShop" }) if (!RbPack(k)) return "不对：" + _why;
                RunSession.DevCloseShelf();
                int spots = HomeReturn.DevSpotCount;
                TargetBoard.DevTonight[Sites.RatId] = TonightKind.None;
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                bool ok = GameBridge.OnBody(RbGet("toolbox")) && GameBridge.OnBody(RbGet("wallet"));
                return (ok ? "对" : "不对") + "：工具箱装了 " + _rbTools.Count + " 件工具，钱包用 " + wid + " 代（里面 " + _rbCards.Count + " 件），记着原处 " + spots + " 件；出发后两样都在身上 " + ok;
            });
            MCheck("rb-road", "途中：中背包扔在 A 房；到 B 房，工具箱进背包、钱包进治安部箱子，挎包和儿童背包扔地上，两只箱子进口袋；另外三只容器没了、上前台、被拿走", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                var rooms = new List<RouteNode>();
                foreach (RouteNode n in Tonight.Order(RunSession.DevRoute)) if (n.Layout != null && n.Kind != RoomKind.Rest) rooms.Add(n);
                if (rooms.Count < 2) return "不对：房不到两间";
                if (!GrEnter(rooms[0])) return "不对：" + _why;
                GameBridge.DevToGround(RbGet("cNest"));
                if (!GameBridge.OnGround(RbGet("cNest"))) return "不对：中背包放不到 A 房地上";
                if (!GrEnter(rooms[1])) return "不对：" + _why;
                bool stashed = RunSession.GroundStashed(RbGet("cNest"));
                foreach (GameItem g in GrGround()) if (g != null) RunSession.DevEvictFromGround(g);
                _rb["sec"] = ModHelper.SpawnItem("sec_box");
                _rb["eng"] = ModHelper.SpawnItem("eng_box");
                GameItem sec = RbGet("sec"), eng = RbGet("eng"), satchel = RbGet("satchel"), kids = RbGet("kids");
                GameBridge.DevToGround(sec);
                GraphUtils.TryAcceptAll(RbGet("bag"), RbGet("toolbox"), -1);
                bool tb = RbGet("toolbox").parentInventory.GetParentItem() == RbGet("bag");
                GraphUtils.TryAcceptAll(sec, RbGet("wallet"), -1);
                bool wl = RbGet("wallet").parentInventory.GetParentItem() == sec;
                GameBridge.DevToGround(satchel, sec);
                e.afterhourPocketSlotInvLeft.TryAcceptAll(sec);
                GameBridge.DevToGround(kids, satchel);
                e.afterhourPocketSlotInvRight.TryAcceptAll(eng);
                e.Validate(true);
                bool bags = GameBridge.OnGround(satchel) && GameBridge.OnGround(kids) && e.afterhourPocketSlotInvLeft.childItem == sec && e.afterhourPocketSlotInvRight.childItem == eng;

                GraphUtils.TryAcceptAll(eng, RbGet("iBag"), -1);
                bool moved = RbGet("iBag").parentInventory.GetParentItem() == eng;
                RbGet("cDead").Destroy();
                e.frontInvinvElement.TryAcceptAll(RbGet("cFront"));
                bool front = RbGet("cFront").parentInventory == (GameInventory)e.frontInvinvElement;
                RbGet("cTaken").parentInventory.Expel(RbGet("cTaken"));
                bool ok = stashed && tb && wl && bags && moved && front && RbGet("cTaken").parentInventory == null;

                GameInventory inTools = _rbTools[0].parentInventory;
                string self = HomeReturn.WhyNotHome(inTools, RbGet("toolbox")), fine = HomeReturn.WhyNotHome(inTools, _rbTools[0]);
                ok &= self != null && fine == null;
                return (ok ? "对" : "不对") + "：中背包存在 A 房 " + stashed + "；工具箱在背包里 " + tb + "，钱包在治安部箱子里 " + wl + "，两只包在地上、两只箱子在口袋 " + bags
                    + "；剪线钳换到工程箱子 " + moved + "；小背包上了前台 " + front + "；另一只儿童背包不在任何格子里 " + (RbGet("cTaken").parentInventory == null)
                    + "；工具箱放进它自己里面：" + (self ?? "!!放行") + "，工具放回工具箱：" + (fine ?? "放行");
            });
            MCheck("rb-rescue", "丢地面之前的最后一遍：离开时在身上、却落在地上的和悬在格子外的捡回店里；本来扔在地上的不捡", () =>
            {
                GameItem fell = ModHelper.SpawnItem("satchel"), inner = null, loose = ModHelper.SpawnItem("screwdriver"), thrown = ModHelper.SpawnItem("wire_cutter");
                string why;
                if (fell != null) inner = GameBridge.DevGiveInto(fell, "uv_filter", out why);
                if (inner == null || loose == null || thrown == null) return "不对：东西生成不出来";
                GameBridge.DevToGround(fell, thrown, RbGet("satchel"), RbGet("kids"));
                GameBridge.DevToGround(thrown, fell, RbGet("satchel"), RbGet("kids"));
                if (!GameBridge.OnGround(fell) || !GameBridge.OnGround(thrown)) return "不对：放不到地上";
                ReturnLedger.DevClear();
                ReturnLedger.DevTrack(fell, "口袋1");
                ReturnLedger.DevTrack(loose, "背包槽");
                ReturnLedger.DevTrack(thrown, "地面");
                int n = ReturnLedger.RescueFallen("（看板 719 故意落地，无人测试预期）");
                bool a, b, c, d;
                string s = "捡回 " + n + " 件：挎包 " + RbHome(fell, out a) + "；它里面的 " + RbHome(inner, out b) + "；悬着的螺丝刀 " + RbHome(loose, out c) + "；本来扔在地上的 " + RbHome(thrown, out d);
                bool ok = n == 2 && a && b && inner.parentInventory.GetParentItem() == fell && c && !d && GameBridge.OnGround(thrown);
                ReturnLedger.DevClear();
                HomeReturn.DevFlushNow();
                foreach (GameItem x in new[] { fell, loose }) if (!Gone(x)) x.Destroy();
                return (ok ? "对" : "不对") + "：" + s;
            });
            MCheck("rb-finish", "撤离，到结算", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                RunSession.DevFinish();
                return (SummaryView.IsOpen ? "对" : "不对") + "：结算开着 " + SummaryView.IsOpen;
            }, 1f);
            MCheck("rb-back", "返回店铺（地上有东西，原版会弹确认框：走不弹框的那条）", () => { ModHelper.ReturnFromAfterhour(false); return "对：回店"; }, 7f);
            MCheck("rb-home", "回到店里：工具箱连工具、钱包连里面的、另外几件都在店里；背包里来的回了背包，店里那只包里来的回了原格子", () =>
            {
                var sb = new System.Text.StringBuilder();
                bool all = !RunSession.Active;
                foreach (string k in new[] { "toolbox", "wallet", "iNest", "iDead", "iFront", "iTaken", "iShop", "iBag", "bag", "sec", "eng" })
                {
                    bool ok;
                    string at = RbHome(RbGet(k), out ok);
                    if (!ok) { all = false; sb.Append("!!"); }
                    sb.Append(k).Append("：").Append(at).Append("；");
                }
                int tools = 0, cards = 0;
                foreach (GameItem t in _rbTools) { bool ok; RbHome(t, out ok); if (ok) tools++; }
                foreach (GameItem c in _rbCards) { bool ok; RbHome(c, out ok); if (ok) cards++; }
                bool shop = !Gone(RbGet("iShop")) && RbGet("iShop").parentInventory == _rbFrom["iShop"], bag = !Gone(RbGet("iBag")) && RbGet("iBag").parentInventory == _rbFrom["iBag"];
                string tally = "";
                foreach (string l in ReturnLedger.DevLastLines) if (l.Contains("没了（叠进")) tally += l + " | ";
                all &= tools == _rbTools.Count && cards == _rbCards.Count && shop && bag && tally == "" && !string.Join("", HomeReturn.DevLastLines.ToArray()).Contains(RbGet("toolbox").name) && ReturnLedger.DevLastLines.Count > 0;
                string res = (all ? "对" : "不对") + "：工具 " + tools + "/" + _rbTools.Count + "，钱包里的 " + cards + "/" + _rbCards.Count + "；店里那只包里来的回了原处 " + shop + "，背包里来的回了背包 " + bag
                    + "；" + sb + "去向账里没了的：" + (tally == "" ? "（没有）" : tally) + "提示条：" + string.Join(" / ", HomeReturn.DevLastLines.ToArray());
                TargetBoard.DevTonight.Clear();
                return res;
            });
        }



        private static GameItem _jug, _jugBag;
        private static int _jugMl;
        private static void AddPocketJugSteps(bool full)
        {
            _room = "pocketjug";
            KeepAfterLeave = true;
            {
                const string jugId = "water_jug";
                MCheck("pj-pack-" + jugId, "背包里装一件灌满的" + jugId + "带出门，到目标板", () =>
                {
                    if (!GnReset()) return "不对：" + _why;
                    EmporiumEntry e = EmporiumEntry.Instance;
                    foreach (GameSlotInventory s in new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                        if (s.childItem != null) s.childItem.Destroy();
                    _jugBag = ModHelper.SpawnItem("backpack_large");
                    _jug = ModHelper.SpawnItem(jugId);
                    if (_jugBag == null || _jug == null) return "不对：生成不出来";
                    WaterHelper.FillWithBaseWater(_jug);
                    e.afterhourPocketSlotInvBackpack.TryAcceptAll(_jugBag);
                    GraphUtils.TryAcceptAll(_jugBag, _jug, -1);
                    e.Validate(true);
                    _jugMl = Provisions.Ml(_jug);
                    bool ok = _jug.parentInventory != null && _jug.parentInventory.GetParentItem() == _jugBag && _jugMl > 0;
                    return (ok ? "对" : "不对") + "：" + _jug.name + " " + _jugMl + " 毫升在背包里 " + ok;
                }, 1.5f);
                MCheck("pj-pocket-" + jugId, "目标板上从背包挪到口袋，出发，走一趟撤离", () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    _jug.parentInventory.Expel(_jug);
                    e.afterhourPocketSlotInvLeft.TryAcceptAll(_jug);
                    e.Validate(true);
                    bool pocket = e.afterhourPocketSlotInvLeft.childItem == _jug;
                    TargetBoard.DevTonight[Sites.RatId] = TonightKind.None;
                    if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                    return (pocket ? "对" : "不对") + "：口袋里 " + pocket + "，登记着 " + GrRegistered(_jug);
                }, 1.5f);
                MCheck("pj-finish-" + jugId, "撤离到结算", () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevFinish();
                    if (full) { bool filled; DevConsoleBag.FillStore(new ConsoleRequest { Seq = "in-process" }, out filled); }
                    return (SummaryView.IsOpen ? "对" : "不对") + "：结算开着 " + SummaryView.IsOpen + "；桶 " + (Gone(_jug) ? "!!没了" : HlWhere(_jug));
                }, 1f);
                MCheck("pj-leave-" + jugId, "返回店铺", () => { ModHelper.ReturnFromAfterhour(false); return "对：回店"; }, 7f);
                MCheck("pj-home-" + jugId, "桶还在，水一毫升不少，在店里或口袋里", () =>
                {
                    TargetBoard.DevTonight.Clear();
                    if (Gone(_jug)) return "不对：桶没了";
                    int ml = Provisions.Ml(_jug);

                    bool home = full ? ReturnLedger.DevLastLines.Exists(l => l.Contains(jugId) && l.Contains("临时储藏区")) : HlInStore(_jug) || GameBridge.OnBody(_jug);

                    bool dead = DeadItems.IsDead(_jug) || ReturnLedger.DevLastLines.Exists(l => l.Contains(jugId) && l.Contains("没了（"));
                    return (home && !dead && ml == _jugMl ? "对" : "不对") + "：" + HlWhere(_jug) + "，" + ml + "/" + _jugMl + " 毫升，去向账算没了 " + dead;
                });
            }
        }
    }
}
#endif
