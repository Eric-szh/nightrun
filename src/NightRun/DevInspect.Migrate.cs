#if !NR_RELEASE


using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static GameItem _mgP10, _mgP45;
        private static Dictionary<string, int[]> _mgBefore;
        private static readonly string[] MgIds = { "shotgun_ammo", "grenade_ammo", "used_casing_10", "nightrun.ammo_12g", "nightrun.grenade_25", "nightrun.casing" };

        private static void AddMigrateSteps()
        {
            _room = "migrate";
            MCheck("mg-setup", "清空，地面摆老存档里的东西：老 12 号剩 25/50、老 25 毫米榴弹、老弹壳 23 枚和 50 枚、10 毫米剩 30/50、.45 满 50/50", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                var r = new List<string>();
                GameItem s12 = MgOld("nightrun.ammo_12g", 25, r);
                GameItem g25 = GnSpawn("nightrun.grenade_25", "mg_g25");
                GameItem c23 = GnSpawn("nightrun.casing", "mg_c23");
                GameItem c50 = GnSpawn("nightrun.casing", "mg_c50");
                if (c23 != null) GameBridge.SetCasingRounds(c23, 23);
                if (c50 != null) GameBridge.SetCasingRounds(c50, 50);
                _mgP10 = MgOld("heavy_pistol_ammo", 30, r);
                _mgP45 = MgOld("nightrun.ammo_45", 50, r);
                if (s12 == null || g25 == null || c23 == null || c50 == null || _mgP10 == null || _mgP45 == null) return "不对：有东西没生成出来：" + string.Join("；", r.ToArray());
                _mgBefore = MgCount();
                return "对：" + string.Join("；", r.ToArray()) + "；弹壳 " + GameBridge.CasingRounds(c23) + " 枚、" + GameBridge.CasingRounds(c50) + " 枚；换之前 " + MgText(_mgBefore);
            });
            MCheck("mg-run", "调读档换弹药：老的三种没了；shotgun_ammo 多 4 发（1 件）、grenade_ammo 多 2 发（1 件）、旧 10 毫米弹壳多 8 把（2 件）；10 毫米那件 9/15、.45 那件 12/12", () =>
            {
                GameBridge.MigrateOldAmmo();
                Dictionary<string, int[]> now = MgCount();
                int[] d12 = MgDiff(now, "shotgun_ammo"), dg = MgDiff(now, "grenade_ammo"), dc = MgDiff(now, "used_casing_10");
                bool oldGone = now["nightrun.ammo_12g"][0] == 0 && now["nightrun.grenade_25"][0] == 0 && now["nightrun.casing"][0] == 0;
                int l10, m10, l45, m45;
                MgRounds(_mgP10, out l10, out m10);
                MgRounds(_mgP45, out l45, out m45);
                bool ok = oldGone && d12[0] == 1 && d12[1] == 4 && dg[0] == 1 && dg[1] == 2 && dc[0] == 2 && dc[1] == 8 && l10 == 9 && m10 == 15 && l45 == 12 && m45 == 12;
                _mgBefore = now;
                return (ok ? "对" : "不对") + "：换之后 " + MgText(now) + "；12 号 +" + d12[0] + " 件 +" + d12[1] + " 发（应 1、4）；榴弹 +" + dg[0] + " 件 +" + dg[1] + " 发（应 1、2）；旧弹壳 +" + dc[0] + " 件 +" + dc[1] + " 把（应 2、8）；"
                    + "10 毫米那件 " + l10 + "/" + m10 + "（应 9/15）；.45 那件 " + l45 + "/" + m45 + "（应 12/12）";
            });
            MCheck("mg-again", "再调一次（重复读档）：什么都不变", () =>
            {
                Dictionary<string, int[]> before = _mgBefore;
                int l10, m10;
                MgRounds(_mgP10, out l10, out m10);
                GameBridge.MigrateOldAmmo();
                Dictionary<string, int[]> now = MgCount();
                bool same = true;
                foreach (string id in MgIds) if (now[id][0] != before[id][0] || now[id][1] != before[id][1]) same = false;
                int l10b, m10b;
                MgRounds(_mgP10, out l10b, out m10b);
                bool ok = same && l10b == l10 && m10b == m10;
                return (ok ? "对" : "不对") + "：" + MgText(now) + "；10 毫米那件 " + l10b + "/" + m10b;
            });

            MCheck("mg-full", "地面再摆老 12 号剩 25/50、老 25 毫米榴弹、老弹壳 23 枚，店里和地面塞满，调读档换弹药：三件老的都还在", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                var r = new List<string>();
                GameItem s12 = MgOld("nightrun.ammo_12g", 25, r), g25 = GnSpawn("nightrun.grenade_25", "mg_g25"), c23 = GnSpawn("nightrun.casing", "mg_c23");
                if (s12 == null || g25 == null || c23 == null) return "不对：有东西没生成出来";
                GameBridge.SetCasingRounds(c23, 23);
                bool ok;
                Term("fillstore all", out ok);
                if (!ok) return "不对：塞不满店里";
                MgFillGround();
                GameItem probe = ModHelper.SpawnItem("used_casing_10");
                GraphUtils.EmporiumTryAdd(probe);
                if (probe.parentInventory != null) { probe.Destroy(); return "不对：店里没塞满，还放得下一把弹壳"; }
                _mgBefore = MgCount();
                GameBridge.MigrateOldAmmo();
                Dictionary<string, int[]> now = MgCount();
                bool same = true;
                foreach (string id in MgIds) if (now[id][0] != _mgBefore[id][0] || now[id][1] != _mgBefore[id][1]) same = false;
                return (same ? "对" : "不对") + "：店里全满时换弹药，老的该留着、件数发数都不变：换之前 " + MgText(_mgBefore) + "；换之后 " + MgText(now);
            });
            MCheck("mg-room", "腾出地方再调一次：三件都换成原版的，发数对得上", () =>
            {
                Term("fillstore clear");
                foreach (GameItem f in _mgFill) if (f != null && f.parentInventory != null) f.Destroy();
                _mgFill.Clear();
                GameBridge.MigrateOldAmmo();
                Dictionary<string, int[]> now = MgCount();
                int[] d12 = MgDiff(now, "shotgun_ammo"), dg = MgDiff(now, "grenade_ammo"), dc = MgDiff(now, "used_casing_10");
                bool oldGone = now["nightrun.ammo_12g"][0] == 0 && now["nightrun.grenade_25"][0] == 0 && now["nightrun.casing"][0] == 0;
                bool ok = oldGone && d12[0] == 1 && d12[1] == 4 && dg[0] == 1 && dg[1] == 2 && dc[0] == 1 && dc[1] == 3;
                return (ok ? "对" : "不对") + "：12 号 +" + d12[0] + " 件 +" + d12[1] + " 发（应 1、4）；榴弹 +" + dg[0] + " 件 +" + dg[1] + " 发（应 1、2）；旧弹壳 +" + dc[0] + " 件 +" + dc[1] + " 把（应 1、3）；" + MgText(now);
            });
            AddMigratePartStep();
            AddMigrateFrontSteps();
        }


        private static void AddMigratePartStep()
        {
            MCheck("mg-part", "一叠 3 件的老弹壳（每件 50 枚），店里只腾出一件的地方，调读档换弹药：换成 10 把，老的剩 1 件；再腾地方调一次，剩下的 5 把也换成", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                GameItem c = GnSpawn("nightrun.casing", "mg_c50x3");
                if (c == null) return "不对：老弹壳没生成出来";
                GameBridge.SetCasingRounds(c, 50);
                c.SetUnitCount(3);
                if (c.unitCount != 3) return "不对：老弹壳摆不成一叠 3 件，是 " + c.unitCount + " 件";
                bool ok;
                Term("fillstore all", out ok);
                if (!ok) return "不对：塞不满店里";
                MgFillGround();
                bool room = false;
                while (!room && _mgFill.Count > 0)
                {
                    GameItem f = _mgFill[_mgFill.Count - 1];
                    _mgFill.RemoveAt(_mgFill.Count - 1);
                    if (f != null && f.parentInventory != null) f.Destroy();
                    GameItem probe = ModHelper.SpawnItem("used_casing_10");
                    GraphUtils.EmporiumTryAdd(probe);

                    room = probe.parentInventory != null && probe.parentInventory != (GameInventory)EmporiumEntry.Instance.frontInvinvElement;
                    if (probe.parentInventory != null) probe.Destroy();
                }
                if (!room) return "不对：腾不出放一件弹壳的地方";
                _mgBefore = MgCount();
                GameBridge.MigrateOldAmmo();
                int[] half = MgDiff(MgCount(), "used_casing_10");
                int left = c.parentInventory != null ? c.unitCount : 0;
                Term("fillstore clear");
                foreach (GameItem f in _mgFill) if (f != null && f.parentInventory != null) f.Destroy();
                _mgFill.Clear();
                GameBridge.MigrateOldAmmo();
                Dictionary<string, int[]> now = MgCount();
                int[] all = MgDiff(now, "used_casing_10");
                bool good = half[0] == 1 && half[1] == 10 && left == 1 && all[0] == 2 && all[1] == 15 && now["nightrun.casing"][0] == 0;
                return (good ? "对" : "不对") + "：第一次换成 " + half[0] + " 件 " + half[1] + " 把（应 1、10），老的剩 " + left + " 件（应 1）；腾出地方后共换成 " + all[0] + " 件 " + all[1] + " 把（应 2、15），老的剩 " + now["nightrun.casing"][0] + " 件（应 0）";
            });
        }


        private static void AddMigrateFrontSteps()
        {
            MCheck("mg-front", "老 12 号、老榴弹、老弹壳在地面，别处全满、只有前台柜台有空，调读档换弹药：老的都留着，前台柜台上没有新的", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                var r = new List<string>();
                GameItem s12 = MgOld("nightrun.ammo_12g", 25, r), g25 = GnSpawn("nightrun.grenade_25", "mg_g25"), c23 = GnSpawn("nightrun.casing", "mg_c23");
                if (s12 == null || g25 == null || c23 == null) return "不对：有东西没生成出来";
                GameBridge.SetCasingRounds(c23, 23);
                bool ok;
                Term("fillstore all", out ok);
                if (!ok) return "不对：塞不满店里";
                MgFillGround();
                GameInventory front = EmporiumEntry.Instance.frontInvinvElement;
                foreach (GameItem f in _mgFill.ToArray()) if (f != null && f.parentInventory == front) { f.Destroy(); _mgFill.Remove(f); }
                GameItem probe = ModHelper.SpawnItem("used_casing_10");
                GraphUtils.EmporiumTryAdd(probe);
                bool there = probe.parentInventory == front;
                if (probe.parentInventory != null) probe.Destroy();
                if (!there) return "不对：没摆成只剩前台柜台有空";
                _mgBefore = MgCount();
                GameBridge.MigrateOldAmmo();
                Dictionary<string, int[]> now = MgCount();
                bool same = true;
                foreach (string id in MgIds) if (now[id][0] != _mgBefore[id][0] || now[id][1] != _mgBefore[id][1]) same = false;
                int onFront = 0;
                foreach (GameItem x in front.childItems) if (Array.IndexOf(MgIds, x.identifier) >= 0) onFront++;
                return (same && onFront == 0 ? "对" : "不对") + "：前台柜台上该没有新弹药，有 " + onFront + " 件；换之前 " + MgText(_mgBefore) + "；换之后 " + MgText(now);
            });
            MCheck("mg-tight", "腾空，地面摆老弹壳、老 12 号、老榴弹，四周塞满，店里有空，调读档换弹药：换成的不压旁边的、不伸出格子", () =>
            {
                Term("fillstore clear");
                MgFillClear();
                if (!GnReset()) return "不对：" + _why;
                var r = new List<string>();
                GameItem c23 = GnSpawn("nightrun.casing", "mg_c23"), s12 = MgOld("nightrun.ammo_12g", 25, r), g25 = GnSpawn("nightrun.grenade_25", "mg_g25");
                if (s12 == null || g25 == null || c23 == null) return "不对：有东西没生成出来";
                GameBridge.SetCasingRounds(c23, 23);
                GameInventory ground = EmporiumEntry.Instance.afterhourInventory;
                for (int i = 0; i < 2000; i++)
                {
                    GameItem f = ModHelper.SpawnItem("fanta_pill");
                    if (GraphUtils.TryAcceptAll(ground, f, -1) > 0 || f.parentInventory == null) { if (f.unitCount > 0) f.Destroy(); break; }
                    _mgFill.Add(f);
                }
                string sizes = MgSize(c23) + "、" + MgSize(s12) + "、" + MgSize(g25);
                _mgBefore = MgCount();
                GameBridge.MigrateOldAmmo();
                Dictionary<string, int[]> now = MgCount();
                var bad = new List<string>();
                var fresh = new List<string>();
                foreach (GameItem x in EmporiumEntry.Instance.GetAllItems())
                {
                    if (x == null || Array.IndexOf(MgIds, x.identifier) < 0 || !(x.parentInventory is GameGridInventory)) continue;
                    fresh.Add(MgSize(x) + (x.parentInventory == ground ? "在地面" : "在别处"));
                    GridShape at = x.modifiedShape, all = ((GameGridInventory)x.parentInventory).inventoryShape;
                    for (int i = at.minX; i < at.minX + at.globalWidth; i++)
                        for (int j = at.minY; j < at.minY + at.globalHeight; j++)
                        {
                            if (at.Get(i, j) == 0) continue;
                            if (all.Intersects(i, j)) bad.Add(x.identifier + " 伸出格子（" + i + "，" + j + "）");
                            foreach (GameItem y in x.parentInventory.childItems) if (y != x && y.modifiedShape.Intersects(i, j)) bad.Add(x.identifier + " 压着 " + y.identifier);
                        }
                }
                int[] dc = MgDiff(now, "used_casing_10"), d12 = MgDiff(now, "shotgun_ammo"), dg = MgDiff(now, "grenade_ammo");
                bool count = dc[1] == 3 && d12[1] == 4 && dg[1] == 2 && now["nightrun.casing"][0] == 0;
                MgFillClear();
                return (bad.Count == 0 && count ? "对" : "不对") + "：" + (bad.Count == 0 ? "没有压住、没有出界" : string.Join("；", bad.ToArray())) + "；老的占 " + sizes
                    + "；换成的 " + string.Join("、", fresh.ToArray()) + "；" + MgText(now);
            });
        }

        private static void MgFillClear()
        {
            foreach (GameItem f in _mgFill) if (f != null && f.parentInventory != null) f.Destroy();
            _mgFill.Clear();
        }

        private static string MgSize(GameItem x) { return x.identifier + " " + x.modifiedShape.globalWidth + "×" + x.modifiedShape.globalHeight; }

        private static readonly List<GameItem> _mgFill = new List<GameItem>();


        private static void MgFillGround()
        {
            for (int i = 0; i < 2000; i++)
            {
                GameItem f = ModHelper.SpawnItem("fanta_pill");
                if (f == null) return;
                GraphUtils.EmporiumTryAdd(f);
                if (f.parentInventory != null) { _mgFill.Add(f); continue; }
                if (f.unitCount > 0) return;
            }
        }


        private static GameItem MgOld(string id, int left, List<string> r)
        {
            GameItem it = GnSpawn(id, "mg_" + id);
            if (it == null) { r.Add(id + " 生成不了"); return null; }
            UseCountHelper.InitUseCountItem(it, 50, false, true, false, 0, 0);
            UseCountHelper.SetCurrentUseCount(it, left);
            int l, m;
            MgRounds(it, out l, out m);
            r.Add(id + " " + l + "/" + m);
            return it;
        }

        private static void MgRounds(GameItem it, out int left, out int max)
        {
            if (it == null || !GameBridge.RoundsLeft(it, out left, out max)) { left = it == null ? -1 : GameBridge.AmmoRounds(it); max = it == null ? -1 : GameBridge.PerItemOf(it); }
        }


        private static Dictionary<string, int[]> MgCount()
        {
            var d = new Dictionary<string, int[]>();
            foreach (string id in MgIds) d[id] = new int[2];
            EmporiumEntry e = EmporiumEntry.Instance;
            List<GameItem> all = e != null ? e.GetAllItems() : null;
            if (all == null) return d;
            foreach (GameItem it in all)
            {
                if (it == null || it.identifier == null || !d.ContainsKey(it.identifier)) continue;
                int l, m;
                int n = GameBridge.RoundsLeft(it, out l, out m) ? l : GameBridge.AmmoRounds(it);
                d[it.identifier][0] += Math.Max(1, it.unitCount);
                d[it.identifier][1] += n;
            }
            return d;
        }

        private static int[] MgDiff(Dictionary<string, int[]> now, string id)
        {
            int[] b = _mgBefore != null && _mgBefore.ContainsKey(id) ? _mgBefore[id] : new int[2];
            return new[] { now[id][0] - b[0], now[id][1] - b[1] };
        }

        private static string MgText(Dictionary<string, int[]> d)
        {
            var parts = new List<string>();
            foreach (string id in MgIds) parts.Add(id + " " + d[id][0] + " 件 " + d[id][1]);
            return string.Join("，", parts.ToArray());
        }
    }
}
#endif
