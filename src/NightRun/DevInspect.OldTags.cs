#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static int _otRounds;

        private static string OtLine(string s) { ProbeLog.Line("[oldtags] " + s); return s; }

        private static List<GameItem> OtFind(string id)
        {
            var found = new List<GameItem>();
            var seen = new HashSet<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            foreach (List<GameItem> list in new[] { e.GetAllItems(), e.GetAllAfterhourOwnedItems() })
                foreach (GameItem it in list)
                    if (it != null && it.identifier == id && seen.Add(it)) found.Add(it);
            return found;
        }

        private static int OtRounds(GameItem box)
        {
            GameInventory inv = GameBridge.CartonInventory(box);
            int n = 0;
            if (inv != null) foreach (GameItem k in inv.childItems) if (k != null) n += GameBridge.AmmoRounds(k);
            return n;
        }

        private static string OtSave()
        {
            bool saved;
            string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[oldtags] " + t), out saved);
            return saved ? "" : "存档没成：" + s;
        }

        private static void AddOldTagsSteps(string suite)
        {
            _room = "oldtags";
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "ot-home", Name = "回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });
            if (suite == "oldtags") MCheck("ot-make", "摆出三只装满的盒子和一只药盒，摘掉类型，存档", OtMake, 1f);
            else MCheck("ot-check", "读档后：类型补上了、储藏区收、子弹没少、不算备弹，再存档", () => OtCheck(suite == "oldtags-again"), 1f);
        }

        private static string OtMake()
        {
            foreach (string id in new[] { ModItems.AmmoCarton, ModItems.CartelPillbox })
                foreach (GameItem it in OtFind(id)) it.Destroy();
            string w;
            GameItem bay = GameBridge.DevStoreGive("storage_bay_gun", out w);
            if (bay == null) return "不对：" + w;

            GameItem pack = GameBridge.DevStoreGive("backpack_large", out w);
            if (pack == null) return "不对：" + w;
            var boxes = new[] { GameBridge.DevStoreGive(ModItems.AmmoCarton, out w), GameBridge.DevGiveInto(bay, ModItems.AmmoCarton, out w), GameBridge.DevGiveInto(pack, ModItems.AmmoCarton, out w) };
            _otRounds = 0;
            foreach (GameItem box in boxes)
            {
                if (box == null) return "不对：盒子没摆出来：" + w;
                for (int i = 0; i < ModItems.CartonCount; i++)
                {
                    GameItem a = GameBridge.SpawnById("heavy_pistol_ammo");
                    GraphUtils.TryAcceptAll(GameBridge.CartonInventory(box), a, -1);
                }
                _otRounds += OtRounds(box);
            }
            GameItem pill = GameBridge.DevStoreGive(ModItems.CartelPillbox, out w);
            if (pill == null) return "不对：" + w;

            foreach (string id in new[] { TurretParts.TurretId, "nightrun.tp_plate", "nightrun.tp_gun" }) foreach (GameItem it in OtFind(id)) it.Destroy();
            GameItem turret = GameBridge.DevStoreGive(TurretParts.TurretId, out w), plate = GameBridge.DevStoreGive("nightrun.tp_plate", out w), gun = GameBridge.SpawnById("nightrun.tp_gun");
            if (turret == null || plate == null || !TurretItem.Stock(turret, gun)) return "不对：炮塔、零件没摆出来：" + w;
            foreach (GameItem it in new[] { plate, gun })
            {
                foreach (string t in TurretItem.TypesOf(it.identifier)) OtStrip(it, t);
                it.SetGameItemType("TOOL");
            }
            OtStrip(turret, "MODDABLE");
            foreach (GameItem box in boxes) OtStrip(box, "AMMUNITION");
            OtStrip(pill, "MEDICAL");
            GameInventory bi = GameBridge.CartonInventory(bay);
            bool refused = !bi.mayInventoryAddItemFunc(boxes[0], bi);
            string bad = OtSave();
            bool ok = refused && bad == "" && _otRounds > 0;
            return OtLine((ok ? "对" : "不对") + "：三只盒子共 " + _otRounds + " 发；摘掉类型后储藏区不收 " + refused + "；" + (bad == "" ? "已存档" : bad));
        }

        private static void OtStrip(GameItem it, string type)
        {
            it.itemTypes.Remove(type);
            it.ModifyTag(type, t => t.Disable());
            it.ValidateShapeState();
        }

        private static string OtCheck(bool again)
        {
            List<GameItem> boxes = OtFind(ModItems.AmmoCarton), pills = OtFind(ModItems.CartelPillbox);
            string w;
            GameItem bay = null;
            foreach (GameItem it in EmporiumEntry.Instance.GetAllItems())
                if (it != null && it.identifier == "storage_bay_gun" && bay == null) bay = it;
            if (bay == null) return "不对：读档后没有枪械师储藏区";
            GameInventory bi = GameBridge.CartonInventory(bay);
            int typed = 0, taken = 0, asAmmo = 0, rounds = 0, key;
            foreach (GameItem box in boxes)
            {
                if (box.IsGameItemType("AMMUNITION") && box.IsTag("AMMUNITION")) typed++;
                if (bi.mayInventoryAddItemFunc(box, bi)) taken++;
                if (GameBridge.AmmoKeyOf(box, out key)) asAmmo++;
                rounds += OtRounds(box);
            }
            bool pillOk = pills.Count == 1 && pills[0].IsGameItemType("MEDICAL") && pills[0].IsTag("MEDICAL");
            bool ok = boxes.Count == 3 && typed == 3 && taken == 3 && asAmmo == 0 && rounds == _otRounds && pillOk;

            int want = again ? 0 : 7;
            foreach (string id in new[] { TurretParts.TurretId, "nightrun.tp_plate", "nightrun.tp_gun" })
            {
                List<GameItem> l = OtFind(id);
                if (id == "nightrun.tp_gun") foreach (GameItem t in OtFind(TurretParts.TurretId)) foreach (KeyValuePair<TurretPart, GameItem> kv in TurretItem.Parts(t)) if (!l.Contains(kv.Value)) l.Add(kv.Value);
                string[] types = TurretItem.TypesOf(id);
                bool right = l.Count == 1 && types.All(t => l[0].IsGameItemType(t) && l[0].IsTag(t)) && (types.Contains("TOOL") || !l[0].IsGameItemType("TOOL") && !l[0].IsTag("TOOL"));
                if (!right) OtLine("不对：" + id + " " + l.Count + " 件，类别 " + (l.Count > 0 ? string.Join("、", l[0].itemTypes.ToArray()) : ""));
                ok &= right;
            }
            ok &= ItemTypesOnLoad.LastFixed == want;
            OtLine("读档时补了 " + ItemTypesOnLoad.LastFixed + " 件（应是 " + want + "）");
            string bad = OtSave();
            return OtLine((ok && bad == "" ? "对" : "不对") + "：盒子 " + boxes.Count + " 只，有弹药类型 " + typed + "，储藏区收 " + taken + "，当成备弹 " + asAmmo
                + "，子弹 " + rounds + " 发（存前 " + _otRounds + "）；药盒 " + pills.Count + " 只、有药品类型 " + pillOk + "；" + (bad == "" ? "又存了档" : bad));
        }
    }
}
#endif
