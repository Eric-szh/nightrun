#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static readonly string[] PlMoreLocked = { "地面锁箱里", "额外口袋锁箱里" };
        private const string PlFarLocked = "别房锁箱里", PlVest2 = "甲2背心格";

        private static void AddPlacesMoreSteps()
        {
            KeepAfterLeave = true;
            _room = "placesmore";
            MCheck("pl-list", "记下店里原有的", () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                PlMoreKinds();
                _plRows = 0;
                _plFacts = null;
                _plFits.Clear();
                _plOther.Clear();
                PlLine("组|placesmore");
                _plRows++;
                return "对：" + _plKinds.Count + " 种东西，" + _plAsk.Count + " 个问法";
            });
            FtCheck("pl-board", "清空身上，摆目标板", 1.5f, () => { PlSetup(); _room = "placesmore"; });
            FtCheck("pl-none", "哪儿都没摆", 0f, () => { PlClear(); PlBase("目标板", "哪儿都没摆"); });
            foreach (string spot in PlBoard) { string s = spot; FtCheck("pl-1-" + s, "单摆：" + s, 0.1f, () => PlSingle("目标板", s)); }
            FtCheck("pl-all", "全摆：每种东西每个位置各一件", 0.1f, () => { foreach (string k in _plKinds) PlEverywhere(k); });
            foreach (string spot in PlMoreLocked.Concat(new[] { PlVest2 })) { string s = spot; FtCheck("pl-4-" + s, "单摆：" + s, 0.1f, () => PlMoreAt("目标板", s)); }
            FtCheck("pl-bags", "锁箱进不进得了各种背包", 0.1f, PlBoxInBags);
            FtCheck("pl-go", "出发", 2f, () => { PlClear(); FtGo(new FtTrip { Id = "places" }); });
            FtCheck("pl-room", "进一间房", 1f, () => { FtEnter(_ftA); if (RunSession.Current != null) FtOpenBox(new[] { "toolbox", "nuts_metal", "blood_bag", "red_beer" }); });
            Step wait = new Step { Slug = "pl-boxwait", Name = "等箱子里的揭晓完", Shot = false };
            wait.Stage = () => { wait.Pause = LootWindow.IsOpen ? LootWindow.DevSecondsLeft + 1.5f : 0.1f; return true; };
            _steps.Add(wait);
            FtCheck("pl-rnone", "房间里：哪儿都没摆", 0f, () => { PlClear(); PlMoreKinds(); PlBase("房间", "哪儿都没摆"); });
            foreach (string spot in PlRoom) { string s = spot; FtCheck("pl-2-" + s, "房间里单摆：" + s, 0.1f, () => PlSingle("房间", s)); }
            foreach (string spot in PlMoreLocked.Concat(new[] { PlFarLocked, PlVest2 })) { string s = spot; FtCheck("pl-5-" + s, "房间里单摆：" + s, 0.1f, () => PlMoreAt("房间", s)); }
            FtCheck("pl-end", "收拾", 0.5f, () =>
            {
                LootWindow.Close();
                PlClear();
                PlLine("完|" + _plRows);
                RunSession.DevAbandonRoom();
                if (_plExtra != null && _plExtra.parent != null) _plExtra.RemoveParent(_plExtra.parent);
                _plExtra = null;
                FtClean();
                CurrentSuite = "placesmore";
                TargetBoard.DevTonight.Clear();
                TakePerks();
            });
        }

        private static void PlMoreKinds()
        {
            _plKinds.Clear();
            _plMake.Clear();
            PlKind("零嚼", Abilities.ZeroChewId);
            PlKind("能量饮料", Abilities.EnergyDrinkId);
            PlKind("穿甲弹", "small_pistol_ammo_p");
            PlKind("枪带消音器和弹匣", () =>
            {
                GameItem g = PlGunWith("handmade_pistol", "silencer");
                string why;
                if (!GameBridge.DevFitMod(g, "mag_22", out why)) _ftBad.Add("枪装不上弹匣：" + why);
                return g;
            });
            PlKind("物资箱里有绷带", () =>
            {
                GameItem box = ModHelper.SpawnItem("sec_box"), b = ModHelper.SpawnItem("bandage_item");
                GraphUtils.TryAcceptAll(box, b, -1);
                if (b.parentInventory == null) { _ftBad.Add("绷带放不进物资箱"); b.Destroy(); }
                return box;
            });
            PlAsks();
        }


        private static void PlMoreAt(string where, string spot)
        {
            _plKinds.Clear();
            _plMake.Clear();
            PlKind("绷带", "bandage_item");
            PlKind("药膏", "salve");
            if (spot != PlVest2)
            {
                PlKind("手枪弹", "small_pistol_ammo");
                PlKind("电池", "energy_credit_ext");
                PlKind("枪带消音器", () => PlGunWith("handmade_pistol", "silencer"));
                PlKind("门禁卡", KeyCards.PassId);
                PlKind("钥匙卡", KeyCards.Ids[0]);
                PlKind("织物", LiningRepair.FabricId);
                PlKind("弹壳", () => { GameItem c = ModHelper.SpawnItem(Abilities.UsedCasing45); if (c != null) GameBridge.SetReloadUses(c, 2); return c; });
                PlKind("撬棍", Abilities.CrowbarId);
                PlKind("枪械零件", GameBridge.GunPartId);
                PlKind("零嚼", Abilities.ZeroChewId);
                PlKind("头巾", Repute.HeadscarfId);
                PlKind("倒下不丢的左轮", () => { GameItem g = ModHelper.SpawnItem("revolver"); Keepsake.Mark(g); return g; });
            }
            PlSingle(where, spot);
        }





        private static void PlBoxInBags()
        {
            foreach (string id in new[] { "backpack_small", "backpack_medium", "backpack_large", "backpack_medium_military", "backpack_large_military" })
            {
                PlClear();
                GameItem bag = PlHolder("底-背包", id, c => PlInto(c, FtE.afterhourPocketSlotInvBackpack));
                GameItem roll = ModHelper.SpawnItem("bandage_item"), box = ModHelper.SpawnItem("sec_box");
                PlName("绷带", roll);
                bool takes = PlInto(roll, bag);
                PlDrop("绷带");
                PlName("锁箱", box);
                bool went = PlInto(box, bag);
                PlLine("注|锁箱进背包|" + id + "|绷带" + (takes ? "放得进" : "放不进") + "|锁箱" + (went ? "放得进" : "放不进"));
                if (!takes || went) _ftBad.Add(id + "：绷带" + (takes ? "放得进" : "放不进") + "、锁箱" + (went ? "放得进" : "放不进") + "，要的是绷带进、锁箱不进");
            }
            PlClear();
        }

        private static GameItem PlPrepareMore(string spot)
        {
            switch (spot)
            {
                case PlVest2: return PlHolder("底-第二件背心", Abilities.FirstAidVestId, c => PlGear(c, GearWindow.FirstArmorSlot + 1));
                case "地面锁箱里": return PlHolder("底-锁箱", "sec_box", PlGround);
                case "额外口袋锁箱里": return PlHolder("底-锁箱", "sec_box", c => PlInto(c, _plExtra));
                case PlFarLocked: return PlHolder("底-锁箱", "sec_box", PlGround);
            }
            return null;
        }

        private static bool PlPutMore(string spot, GameItem it, GameItem holder)
        {
            if (spot == PlVest2) return PlInto(it, FtVest(holder));
            if (!spot.EndsWith("锁箱里", StringComparison.Ordinal)) return PlInto(it, holder);
            if (!PlInto(it, holder)) return false;
            LockHelper.LockUpContainer(holder);
            if (spot == PlFarLocked)
            {
                if (!RunSession.DevPlStash(holder)) return false;
                _plStashed.Add(holder);
            }
            return DevSpots.BehindLock(it);
        }
    }
}
#endif
