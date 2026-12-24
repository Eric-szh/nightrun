#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static int _a7Store0, _a7Left;
        private const int A7Captured = 4, A7Reloaded = 5;

        private static string A7Line(string s) { ProbeLog.Line("[ammo761] " + s); return s; }

        private static HeldItem A7Held(GameItem gun)
        {
            Carried c = RunSession.DevCarriedNow;
            int opt = c != null ? c.OptionOf(gun) : -1;
            return opt >= 0 ? c.Options[opt].Held : null;
        }

        private static void A7IntoPack(GameItem it)
        {
            GameItem pack = PPack();
            if (it != null && pack != null) GraphUtils.TryAcceptAll(pack, it, -1);
        }


        private static List<GameItem> A7Carried(string id)
        {
            var list = new List<GameItem>();
            foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems()) if (it != null && it.identifier == id) list.Add(it);
            return list;
        }


        private static void AddSafeGun1004Steps()
        {
            LayoutEntry room = LayoutCatalog.All().Where(x => x.Site == LayoutCatalog.DenSite).OrderByDescending(x => BoxLoot.Marks(x.Layout).Count).First();
            ExpEnter(room.Slug, "开箱子拿步枪");
            Container box = null;
            GameItem gun = null, mag = null;
            var got = new System.Text.StringBuilder();
            _steps.Add(new Step
            {
                Slug = "sg-open", Name = "箱子里放步枪和 30 发弹匣，搜索", Frames = 8, IntervalMs = 250, Pause = 3f, Look = "箱子窗口开着",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
                    foreach (Container c in b.Containers)
                    {
                        Pos s;
                        if (box != null || !Beside(b, c.Pos, out s)) continue;
                        box = c; c.Searched = false; c.Emptied = false;
                        List<BoxItem> left = RunSession.DevBoxLeft(c.Id);
                        left.Clear();
                        foreach (string id in new[] { OwnGuns.Rifle, OwnMags.High }) left.Add(new BoxItem { Id = id, Units = 1 });
                        Teleport(b, s);
                        BattleView.DevReset();
                    }
                    return box != null;
                },
                Act = () => BattleView.DevDo(BattleAction.Search(box.Id)),
                Check = () => LootWindow.IsOpen ? "对：箱子窗口开着" : "不对：没开"
            });
            Step wait = new Step { Slug = "sg-wait", Name = "等揭晓完", Shot = false };
            wait.Stage = () => { if (!LootWindow.IsOpen) return false; wait.Pause = LootWindow.DevSecondsLeft + 0.5f; return true; };
            _steps.Add(wait);
            MCheck("sg-safe", "保险柜开出的步枪：拿出来、放进右手、再装弹匣", () =>
            {
                Carried c = RunSession.DevCarriedNow;
                LootWindow.DevTakeAll();
                foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems())
                {
                    if (it == null) continue;
                    if (it.identifier == OwnGuns.Rifle) gun = it;
                    if (it.identifier == OwnMags.High) mag = it;
                }
                if (gun == null || mag == null) return "不对：拿出来以后身上、地面找不到枪或弹匣";
                HeldItem h = A7Held(gun);
                got.Append("揭晓后 " + (h == null ? "没登记" : h.Loaded + "/" + h.Weapon.Magazine));
                string why;
                if (Cur() != null) Cur().Player.AP = Cur().Cfg.ActionPoints;
                if (!GearWindow.DevPut(1, gun, out why)) return "不对：放不进右手：" + why + "　" + got;
                h = A7Held(gun);
                got.Append("；拿上右手 " + h.Loaded + "/" + h.Weapon.Magazine);
                bool fitted = GraphUtils.TryAcceptAll(gun, mag, -1) <= 0;
                RunSession.RefreshGun(gun);
                h = A7Held(gun);
                got.Append("；拿在手上时拖弹匣（装进去 " + fitted + "）" + h.Loaded + "/" + h.Weapon.Magazine);
                if (!fitted)
                {
                    if (!GameBridge.DevToGround(gun, mag)) return "不对：枪放不回地面";
                    fitted = GraphUtils.TryAcceptAll(gun, mag, -1) <= 0;
                    if (!fitted) { PreBuiltItemHelper.FitGunMod(gun, OwnMags.High); fitted = GameBridge.MagOf(gun) != null; }
                    RunSession.RefreshGun(gun);
                    if (Cur() != null) Cur().Player.AP = Cur().Cfg.ActionPoints;
                if (!GearWindow.DevPut(1, gun, out why)) return "不对：装完放不回右手：" + why + "　" + got + "；装上 " + fitted;
                    h = A7Held(gun);
                    got.Append("；放下装弹匣（装上 " + fitted + "）再拿上手 " + h.Loaded + "/" + h.Weapon.Magazine);
                }
                if (!GameBridge.DevToGround(gun, mag)) return "不对：枪放不回地面";
                ProbeLog.Line("[safegun1004] 保险柜：" + got);
                return ((got.ToString().StartsWith("揭晓后 15/15") && got.ToString().EndsWith("再拿上手 15/30")) ? "对：" : "不对：") + got;
            });
            MCheck("sg-never", "没在箱子里亮过相的步枪（已经装着 30 发弹匣）直接拿上手", () =>
            {
                GameItem early = ModHelper.SpawnItem(OwnGuns.Rifle);
                if (early == null) return "不对：步枪生成不了";
                PreBuiltItemHelper.FitGunMod(early, OwnMags.High);
                A7IntoPack(early);
                string where = early.parentInventory != null ? "背包" : "地面";
                if (early.parentInventory == null && !GameBridge.DevToGround(early)) return "不对：放不下";
                string why;
                if (Cur() != null) Cur().Player.AP = Cur().Cfg.ActionPoints;
                if (!GearWindow.DevPut(0, early, out why) && !GearWindow.DevPut(1, early, out why)) return "不对：放不进手格：" + why;
                HeldItem h = A7Held(early);
                string line = "从" + where + "拿上手 " + (h == null ? "没登记" : h.Loaded + "/" + h.Weapon.Magazine);
                ProbeLog.Line("[safegun1004] 没亮过相的：" + line);
                return (h != null && h.Loaded == 15 && h.Weapon.Magazine == 30 ? "对：" : "不对：") + line;
            });
            MCheck("sg-found", "箱子里揭晓时就装着弹匣配件的步枪：照旧装满", () =>
            {
                Carried c = RunSession.DevCarriedNow;
                GameItem found = ModHelper.SpawnItem(OwnGuns.Rifle);
                if (found == null) return "不对：步枪生成不了";
                PreBuiltItemHelper.FitGunMod(found, OwnMags.High);
                GameBridge.RegisterHandLoot(c, RunSession.DevStateNow, found, RunSession.Config);
                HeldItem h = A7Held(found);
                string line = h == null ? "没登记" : h.Loaded + "/" + h.Weapon.Magazine;
                found.Destroy();
                return (h != null && h.Loaded == 30 ? "对：" : "不对：") + line;
            });
        }

        private static void AddAmmo761Steps()
        {
            _room = "ammo761";
            KeepAfterLeave = true;
            int rifle = AmmoKeys.Key(762, AmmoKind.Standard);
            MCheck("a7-setup", "清空，数店里的 7.62", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                if (PPack() == null) return "不对：背包没有";
                _a7Store0 = RfStoreRounds(rifle);
                return A7Line("对：店里原有 7.62 " + _a7Store0 + " 发");
            });
            MCheck("a7-guns", "出发后拿到三把 7.62：搜到的两把、缴获的一把", () =>
            {
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Carried c = RunSession.DevCarriedNow;
                GameItem found = ModHelper.SpawnItem(OwnGuns.Rifle), loaded = ModHelper.SpawnItem(OwnGuns.Rifle), taken = ModHelper.SpawnItem(OwnGuns.Rifle);
                if (found == null || loaded == null || taken == null) return "不对：步枪生成不了";
                foreach (GameItem g in new[] { found, loaded, taken }) A7IntoPack(g);
                foreach (GameItem g in new[] { found, loaded }) if (c.OptionOf(g) < 0) GameBridge.RegisterHandLoot(c, RunSession.DevStateNow, g, RunSession.Config);
                GameBridge.RegisterCapturedGun(c, taken, new GunDrop { GunId = OwnGuns.Rifle, Loaded = A7Captured }, RunSession.Config);
                HeldItem f = A7Held(found), l = A7Held(loaded), t = A7Held(taken);
                if (f == null || l == null || t == null) return "不对：没登记上";
                bool ok = f.Loaded == f.Weapon.Magazine && l.Loaded == l.Weapon.Magazine && t.Loaded == A7Captured;
                l.Loaded = 2;
                Reloading.Load(l, l.Rounds, A7Reloaded);
                l.Loaded -= 1;
                _a7Left = f.Loaded + t.Loaded + l.Loaded;
                return A7Line((ok ? "对" : "不对") + "：不动的弹匣 " + f.Loaded + " 发，缴获的 " + t.Loaded + " 发，装过的 " + l.Loaded + " 发");
            });
            MCheck("a7-calibers", "各口径：退什么子弹、出什么壳", () =>
            {
                string[] guns = { "handmade_pistol", "heavy_handmade_pistol", "double_barrel_shotgun", OwnGuns.Rifle, OwnGuns.Sniper, OwnGuns.Mg, null, null };
                int[] calibers = { 22, 10, 12, 762, 762, 762, 45, 556 };
                string[] casings = { Abilities.UsedCasing22, Abilities.UsedCasing10, Abilities.UsedCasing12, Abilities.UsedCasing762, Abilities.UsedCasing762, Abilities.UsedCasing762, Abilities.UsedCasing45, Abilities.UsedCasing762 };
                var bad = new List<string>();
                var seen = new System.Text.StringBuilder();
                for (int i = 0; i < guns.Length; i++)
                {
                    int cal = calibers[i];
                    if (guns[i] != null)
                    {
                        GameItem g = ModHelper.SpawnItem(guns[i]);
                        WeaponSpec w = g != null ? GameBridge.GunSpec(g, RunSession.Config) : null;
                        if (w == null || w.Caliber != cal) bad.Add(guns[i] + " 口径读成 " + (w != null ? w.Caliber.ToString() : "读不出"));
                        if (g != null) g.Destroy();
                        if (w != null) cal = w.Caliber;
                    }
                    foreach (GameItem old in A7Carried(casings[i])) old.Destroy();
                    GameBridge.BeginCasingTrip();
                    GameBridge.GainCasings(new Dictionary<int, int> { { cal, Abilities.CasingsPerHandful } });
                    if (A7Carried(casings[i]).Count != 1) bad.Add("口径 " + cal + " 打 10 发后身上没有 " + casings[i]);
                    foreach (GameItem made in A7Carried(casings[i])) { seen.Append(" " + cal + "→" + made.identifier); made.Destroy(); }

                    if (cal == 556) continue;
                    int key = AmmoKeys.Key(cal, AmmoKind.Standard), got = GameBridge.RefundRounds(new Carried(), key, 3, "测试 " + cal), inPack = 0, k;
                    var back = new List<GameItem>();
                    foreach (GameItem it in GameBridge.Kids(PPack(), "761")) if (it != null && GameBridge.AmmoKeyOf(it, out k) && k == key) { inPack += GameBridge.AmmoRounds(it); back.Add(it); }
                    if (got != 3 || inPack != 3) bad.Add("口径 " + cal + " 退 3 发，背包里这个口径 " + inPack + " 发");
                    foreach (GameItem it in back) { seen.Append(" 弹 " + it.identifier); it.Destroy(); }
                }
                GameBridge.BeginCasingTrip();
                return A7Line((bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "：" + seen);
            });
            _steps.Add(new Step
            {
                Slug = "a7-back", Name = "回店（原版回店流程）：提示条写弹匣里退回几发", Shot = true, Pause = 3f,
                Stage = () => { RunSession.DevHomeDirect(); return true; }
            });
            MCheck("a7-shop", "回到店里：7.62 多三把弹匣里剩的", () =>
            {
                int now = RfStoreRounds(rifle), want = _a7Store0 + _a7Left;
                string toast = Loc.T("nightrun.home.refund", Loc.T("nightrun.item.ammo762_name"), _a7Left);
                bool said = HomeReturn.DevLastLines.Contains(toast);
                ProbeLog.Flush();
                return A7Line((!RunSession.Active && now == want && said ? "对" : "不对") + "：提示条 " + (said ? "弹了“" + toast + "”" : "没弹“" + toast + "”，实际：" + string.Join(" / ", HomeReturn.DevLastLines.ToArray())) + "；店里 7.62 " + _a7Store0 + " → " + now + " 发（预期 " + want + " = 原有 + 三把弹匣里剩的 " + _a7Left + "）");
            });
        }
    }
}
#endif
