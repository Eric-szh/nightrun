#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static readonly string[] Old100 = { "shotgun_ammo", "shotgun_ammo_p", "shotgun_ammo_nl", "grenade_ammo", "grenade_ammo_p", "grenade_ammo_nl", "grenade_ammo_s",
            "used_casing_22", "used_casing_10", "casing_box_10", "casing_box_12" };

        private static string O1(List<string> bad, string seen)
        {
            string s = (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "：" + seen;
            ProbeLog.Line("[ammo100] " + s);
            return s;
        }


        private static string O1Sweep(List<string> bad, string what)
        {
            var ids = new List<string>();
            foreach (GameItem it in GameBridge.Kids(PPack(), "ammo100").ToList())
            {
                if (it == null) continue;
                ids.Add(it.identifier);
                if (System.Array.IndexOf(Old100, it.identifier) >= 0) bad.Add(what + " 背包里有 " + it.identifier);
                it.Destroy();
            }
            return string.Join("、", ids.ToArray());
        }

        private static void AddAmmo100Steps()
        {
            _room = "ammo100";
            MCheck("o1-setup", "清空；装成 1.0.0：十一件当作没有", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                if (PPack() == null) return "不对：背包没有";
                foreach (string id in Old100) GameBridge.DevMissing.Add(id);
                GameBridge.DevForgetNames();
                return "对";
            });
            MCheck("o1-seller", "军需官摆 12 号三种、四种榴弹：柜台上是长夜自己的", () =>
            {
                var bad = new List<string>();
                var seen = new List<string>();
                foreach (string id in Old100.Take(7))
                {
                    HashSet<GameItem> before = SellerAmmo.CounterItems();
                    if (!SellerAmmo.DevPut(id)) { bad.Add(id + " 没摆上"); continue; }
                    foreach (GameItem it in SellerAmmo.CounterItems())
                    {
                        if (before.Contains(it)) continue;
                        seen.Add(it.identifier);
                        if (it.identifier != AmmoDefs.Resolve(id, GameBridge.HasItem) || it.identifier == id) bad.Add(id + " 摆出来是 " + it.identifier);
                        it.Destroy();
                    }
                }
                if (seen.Count != 7) bad.Add("摆出 " + seen.Count + " 件，要 7 件");
                return O1(bad, string.Join("、", seen.ToArray()));
            });
            MCheck("o1-run", "出发后：缴获霰弹枪的备弹、退 12 号剩弹、问名字", () =>
            {
                TargetBoard.DevTonight.Clear();
                string site = Sites.All[0].Id;
                TargetBoard.DevTonight[site] = TonightKind.None;
                if (!RunSession.DevGo(site)) return "不对：出发不了";
                var bad = new List<string>();
                GameItem gun;
                List<GameItem> ammo = GameBridge.SpawnCaptureGun(new GunDrop { UnitId = 0, GunId = "double_barrel_shotgun", Caliber = 12, SpareMags = 2 }, RunSession.Config, out gun);
                if (ammo.Count != 2 || ammo.Any(a => a.identifier != AmmoDefs.Id12Old)) bad.Add("缴获的备弹不是两件长夜的 12 号");
                string seen = "缴获 " + string.Join("、", ammo.Select(a => a.identifier).ToArray());
                foreach (GameItem a in ammo) a.Destroy();
                if (gun != null) gun.Destroy();
                O1Sweep(bad, "出发");
                int back = GameBridge.RefundRounds(new Carried(), AmmoKeys.Key(12, AmmoKind.Standard), 3, "测试 12");
                int left = GameBridge.Kids(PPack(), "ammo100").Where(it => it != null).Sum(it => GameBridge.AmmoRounds(it));
                if (back != 3 || left != 3) bad.Add("退 3 发 12 号，退了 " + back + "，背包里 " + left);
                seen += "；退回 " + O1Sweep(bad, "退弹");
                foreach (string id in Old100.Take(7))
                {
                    string want = ModItems.NameOf(AmmoDefs.Resolve(id, GameBridge.HasItem)), got = GameBridge.ItemInfo(id).Key;
                    if (string.IsNullOrEmpty(want) || got != want) bad.Add("问 " + id + " 的名字答 " + got);
                }
                return O1(bad, seen);
            });
            MCheck("o1-casings", "旧弹壳：箱子里、敌人身上、开枪攒的都不给；透视仪、踩点不列", () =>
            {
                var bad = new List<string>();
                foreach (string id in new[] { SiteLoot.UsedCasingLoot, "used_casing_22", "used_casing_10", "casing_box_10", "casing_box_12" })
                {
                    GameItem it = GameBridge.SpawnById(id);
                    if (it != null) { bad.Add(id + " 造出了 " + it.identifier); it.Destroy(); }
                }
                foreach (int cal in new[] { 22, 10, 50 })
                {
                    GameItem it = GameBridge.GunmanCasing(cal, RunSession.Config);
                    if (it != null) { bad.Add("口径 " + cal + " 的人身上有 " + it.identifier); it.Destroy(); }
                }
                GameBridge.BeginCasingTrip();
                foreach (int cal in new[] { 22, 10, 12, 45, 762 })
                {
                    int ground = GameBridge.GainCasings(new Dictionary<int, int> { { cal, Abilities.CasingsPerHandful } });
                    if (ground != 0) bad.Add("口径 " + cal + " 打 10 发说有 " + ground + " 把落地");
                }
                string pack = O1Sweep(bad, "开枪");
                if (pack != "") bad.Add("开枪攒出了 " + pack);
                List<string> now = O1Lists(), names = null;
                GameBridge.DevMissing.Clear();
                GameBridge.DevForgetNames();
                try { names = O1Lists(); }
                finally { foreach (string id in Old100) GameBridge.DevMissing.Add(id); GameBridge.DevForgetNames(); }
                var casing = new List<BoxItem> { new BoxItem { Id = SiteLoot.UsedCasingLoot, Units = 1 }, new BoxItem { Id = "casing_box_10", Units = 1 } };
                int hidden = RunSession.XrayCount(casing, true);
                GameBridge.DevMissing.Clear();
                int shown = RunSession.XrayCount(casing, true);
                foreach (string id in Old100) GameBridge.DevMissing.Add(id);
                if (hidden != 0 || shown != 2) bad.Add("路线图卡片数箱子里两件弹壳：没有时数 " + hidden + "（要 0），有时数 " + shown + "（要 2）");
                if (now.Count != 2) bad.Add("装成没有时两张名单一共列了 " + now.Count + " 件，要各列绷带 1 件");
                if (names.Count != 8) bad.Add("有的时候两张名单一共列 " + names.Count + " 件，要 8 件");
                return O1(bad, "没有时 " + string.Join("、", now.ToArray()) + "；有时 " + string.Join("、", names.ToArray()));
            });
            MCheck("o1-back", "还原", () =>
            {
                GameBridge.DevMissing.Clear();
                GameBridge.DevForgetNames();
                GameItem it = GameBridge.SpawnById("shotgun_ammo");
                bool ok = it != null && it.identifier == "shotgun_ammo";
                if (it != null) it.Destroy();
                return ok ? "对" : "不对：还原以后 12 号还是换掉的";
            });
        }


        private static List<string> O1Lists()
        {
            var box = new List<BoxItem>();
            foreach (string id in new[] { "bandage_item", SiteLoot.UsedCasingLoot, "casing_box_10", "casing_box_12" }) box.Add(new BoxItem { Id = id, Units = 1 });
            List<string> all = RunSession.XrayNames(box);
            all.AddRange(RunSession.DevBoxNames(new RouteNode { Boxes = new List<List<BoxItem>> { box } }));
            return all;
        }
    }
}
#endif
