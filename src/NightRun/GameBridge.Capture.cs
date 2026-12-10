using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal static partial class GameBridge
    {





        public static List<GameItem> SpawnCaptureGun(GunDrop d, RulesConfig cfg, out GameItem gun)
        {
            gun = null;
            if (!d.GunLeft) ProbeLog.Line("[缴获] " + d.GunId + " 没留下（几率 " + cfg.GunDropChance + "%），只留下备弹");
            else
            {
                gun = ModHelper.SpawnItem(d.GunId);
                if (gun == null) ProbeLog.Line("[缴获] " + d.GunId + " 生成失败（SpawnItem 返回 null）");
                else
                {
                    GameItem g = gun;

                    if (GunMods.Gun(d.GunId) != null) ProbeLog.Try("缴获的枪设成良好品相", () => GunHelper.SetEquipmentCondition(g, ItemFeatureList.EquipmentCondition.Good));

                    ProbeLog.Try("记下缴获的枪的保养度", () => WriteCare(g, d.Care));

                    if (d.Mods != null)
                        foreach (string modId in d.Mods)
                        {
                            string m = modId;
                            GameItem fitted = null;
                            ProbeLog.Try("缴获的枪装配件 " + m, () => { fitted = PreBuiltItemHelper.FitGunMod(g, m); });
                            ProbeLog.Line("[缴获] " + d.GunId + " 装配件 " + m + "：" + (fitted != null ? "装上了（" + fitted.identifier + "）" : "没装上（FitGunMod 返回 null）"));
                        }
                }
            }
            var ammo = new List<GameItem>();
            string ammoId = CaptureAmmoId(d, cfg);
            for (int i = 0; i < d.SpareMags && ammoId != null; i++)
            {
                GameItem a = ModHelper.SpawnItem(ammoId);
                if (a == null) { ProbeLog.Line("[缴获] " + ammoId + " 生成失败"); break; }
                ammo.Add(a);
            }
            ProbeLog.Line("[缴获] #" + d.UnitId + " 留下：" + (gun != null ? gun.identifier + "（" + gun.name + "，弹匣 " + d.Loaded + (d.Jammed ? "，卡壳" : "") + "）" : "没有枪")
                + "，备弹 " + ammo.Count + " 件" + (ammoId != null ? " " + ammoId : ""));
            return ammo;
        }





        private static string CaptureAmmoId(GunDrop d, RulesConfig cfg)
        {
            string id = AmmoIdOf(d.Caliber);
            if (!OwnGuns.Gated(id) || OwnGuns.Find(d.GunId) != null) return id;
            return ForeignAmmoOf(d.Caliber) ?? (OwnGuns.Allowed(id, cfg) ? id : null);
        }


        public static GameItem SpawnCaptureItem(ItemKind kind)
        {
            string id = null;
            foreach (KeyValuePair<string, ItemKind> kv in Consumables) if (kv.Value == kind) { id = kv.Key; break; }
            if (id == null) { ProbeLog.Line("[缴获] " + kind + " 没有对应的原版物品"); return null; }
            GameItem item = ModHelper.SpawnItem(id);
            if (item == null) ProbeLog.Line("[缴获] " + id + " 生成失败（SpawnItem 返回 null）");
            return item;
        }






        public static HandOption RegisterCapturedGun(Carried c, GameItem gun, GunDrop d, RulesConfig cfg)
        {
            if (c == null || gun == null) return null;
            int at = c.OptionOf(gun);
            if (at >= 0) return c.Options[at];
            WeaponSpec w = GunSpec(gun, cfg);
            if (w == null)
            {
                w = GunMods.Gun(d.GunId) != null ? GunMods.Spec(d.GunId, d.Mods, cfg) : Enemies.Nestfire(cfg);
                w.Care = d.Care;
                ProbeLog.Line("[缴获] " + d.GunId + " 的标签读不出枪的属性，用规则层的数");
            }
            HeldItem held = HeldItem.Of(w);
            held.Loaded = Math.Max(0, Math.Min(d.Loaded, w.Magazine));
            held.Jammed = d.Jammed;
            var o = new HandOption { Item = gun, Name = gun.name, Held = held, CareAtStart = w.Care, Detail = GunDetail(w) };
            c.Options.Add(o);
            if (_gunUse != null && _gunActive != null) HookGun(gun, _gunUse, _gunActive);
            ProbeLog.Line("[缴获] " + d.GunId + "（" + gun.name + "）登记成能拿的 #" + (c.Options.Count - 1) + "：单价 " + gun.unitValue
                + "，火力 " + Tag(gun, "GUN_CURRENT_FIREPOWER_TAG") + " 精准度 " + Tag(gun, "GUN_CURRENT_ACCURACY_TAG")
                + " 可靠性 " + Tag(gun, "GUN_CURRENT_RELIABILITY_TAG") + " 人机工效 " + Tag(gun, "GUN_CURRENT_ERGONOMICS_TAG")
                + "；弹匣 " + held.Loaded + "/" + w.Magazine + (held.Jammed ? "，卡壳" : "") + "，保养度千分之 " + w.Care);
            return o;
        }






        public static void ForgetCapturedGun(Carried c, GameItem gun)
        {
            if (c == null || gun == null) return;
            int at = c.OptionOf(gun);
            if (at < 0) return;
            if (c.Forget(gun)) ProbeLog.Line("[缴获] " + gun.identifier + " 没放下，从能拿的里去掉（原来是 #" + at + "，一共剩 " + c.Options.Count + " 项）");
            else ProbeLog.Line("!! [缴获] " + gun.identifier + " 没放下，能拿的 #" + at + " 拿在手上，留着");
        }







        public static int CaptureToGround(GameItem item, out bool whole)
        {
            whole = false;
            if (item == null) return 0;
            int full = Math.Max(1, item.unitCount);
            LiningArt.ApplyLogged(item, "放到地面（缴获）");
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || store.afterhourInventory == null) { ModHelper.MoveItemToAfterhours(item); whole = item.parentInventory != null; return full; }
            int left = GraphUtils.TryAcceptAll(store.afterhourInventory, item, -1);
            if (left <= 0)
            {

                whole = item.parentInventory != null;
                return full;
            }
            ProbeLog.Line("[缴获] 地面已满，" + item.identifier + " 只放下 " + (full - left) + "/" + full + " 份，其余照原版销毁");
            ProbeLog.Try("销毁放不下的缴获", item.Destroy);
            return Math.Max(0, full - left);
        }





        public static bool RegisterCaptureUnits(Carried c, GameItem item, int units, Action<ItemKind, int> addItem, Action<int, int> addAmmo)
        {
            if (c == null || item == null || units <= 0) return false;
            ItemKind kind; int key, n;
            if (!CountOf(item, out kind, out key, out n)) return false;
            if (key >= 0)
            {
                int rounds = AmmoRounds(item, units);
                if (addAmmo != null) addAmmo(key, rounds);
                int have;
                c.AmmoAtStart.TryGetValue(key, out have);
                c.AmmoAtStart[key] = have + rounds;
                ProbeLog.Line("[缴获] " + item.identifier + " ×" + units + " 并进了地上的一叠：记进备弹 " + AmmoLabel(key) + " " + rounds + " 发");
            }
            else
            {
                if (addItem != null) addItem(kind, units);
                c.ItemsAtStart[(int)kind] += units;
                ProbeLog.Line("[缴获] " + item.identifier + " ×" + units + " 并进了地上的一叠：记进 " + ItemKinds.Name(kind));
            }
            return true;
        }
    }
}
