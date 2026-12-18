#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static string U8Line(string s) { ProbeLog.Line("[upper883] " + s); return s; }


        private static Step U8TipStep(string slug, string key, string look)
        {
            return new Step
            {
                Slug = slug, Name = "提示框：" + key, Look = look,
                Stage = () => { GnTipOff(); GameItem it = Gn(key); return it == null ? Fail(key + " 没生成") : GnTipShow(it); },
                Check = () => U8TipCheck(key)
            };
        }

        private static string U8TipCheck(string key)
        {
            GameItem it = Gn(key);
            if (it == null) return "不对：没有物品";
            PixelWindow w = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;
            bool shown = w != null && w.IsVisible();
            bool ok = shown && !string.IsNullOrEmpty(it.name);
            return U8Line((ok ? "对" : "不对") + "：提示框" + (shown ? "开着" : "没开") + "；" + it.name + "（字看截图）");
        }


        private static void U8CaliberSteps(string tag, string ammoId, int caliber)
        {
            string key = "u8_carton_" + tag;
            MCheck("u8-carton-" + tag, "盒装子弹改装 " + ammoId, () =>
            {
                if (!GnReset()) return "不对：" + _why;
                GameItem box = GnSpawn(ModItems.AmmoCarton, key);
                GameInventory inv = GameBridge.CartonInventory(box);
                if (inv == null) return "不对：盒装子弹生成不了";
                foreach (GameItem k in new List<GameItem>(inv.childItems)) k.Destroy();
                for (int i = 0; i < ModItems.CartonCount; i++)
                {
                    GameItem a = GameBridge.SpawnById(ammoId);
                    if (a == null) return "不对：" + ammoId + " 生成不了";
                    GraphUtils.TryAcceptAll(inv, a, -1);
                }
                return U8Line("对：盒里换成 " + inv.childItems.Count + " 件 " + ammoId);
            }, 1f);
            _steps.Add(U8TipStep("u8-carton-" + tag + "-tip", key, "盒装子弹的提示框：说明写口径和发数"));
            MCheck("u8-carton-" + tag + "-desc", "盒装子弹说明：" + ammoId, () =>
            {
                GameItem box = Gn(key);
                if (box == null) return "不对：没有盒子";
                int total = 0;
                foreach (GameItem k in GameBridge.CartonInventory(box).childItems) total += GameBridge.AmmoRounds(k);
                string want = caliber == 12 ? Loc.T("nightrun.item.carton_desc_12", total) : Loc.T("nightrun.item.carton_desc", GameBridge.CaliberName(caliber), total);

                string wantName = Loc.T("nightrun.item.carton_name_cal", GameBridge.CaliberName(caliber));
                string wantSprite = GameBridge.CartonSpriteFor(caliber);
                bool ok = total > 0 && box.shortDescription == want && box.name == wantName && box.spritePath == wantSprite && box.useSpriteFromMod;
                GnTipOff();
                return U8Line((ok ? "对" : "不对") + "：说明「" + box.shortDescription + "」，应是「" + want + "」；名字「" + box.name + "」，应是「" + wantName + "」；图 " + box.spritePath + "，应是 " + wantSprite);
            }, 1f);
        }

        private static int U8Cur(GameItem it) { return it.GetTagReadonly("CURRENT_USE_COUNT_INT").GetInt(); }

        private static void AddUpper883Steps()
        {
            _room = "upper883";
            KeepAfterLeave = true;
            MCheck("u8-carton", "盒装子弹：盒里 6 件同一种子弹，抽 40 盒口径都在表里", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                GameItem box = GnSpawn(ModItems.AmmoCarton, "u8_carton");
                if (box == null) return "不对：盒装子弹生成不了";
                GameInventory inv = GameBridge.CartonInventory(box);
                if (inv == null) return "不对：盒子里没有放子弹的格子";
                List<GameItem> kids = new List<GameItem>(inv.childItems);
                string id = kids.Count > 0 ? kids[0].identifier : "";
                bool same = true, rounds = true;
                foreach (GameItem k in kids) { if (k.identifier != id) same = false; if (GameBridge.AmmoRounds(k) <= 0) rounds = false; }
                if (kids.Count != ModItems.CartonCount || !same || !rounds)
                    return U8Line("不对：盒里 " + kids.Count + " 件（要 " + ModItems.CartonCount + "），同一种 " + same + "，都有发数 " + rounds);
                int total = 0;
                foreach (GameItem k in kids) total += GameBridge.AmmoRounds(k);

                GameItem one = kids[0];
                GraphUtils.TryAcceptAll(PPack(), one, -1);
                bool less = inv.childItems.Count == ModItems.CartonCount - 1 && one.parentInventory != inv;

                int bad = 0;
                var seen = new HashSet<string>();
                for (int i = 0; i < 40; i++)
                {
                    GameItem b = GameBridge.SpawnById(ModItems.AmmoCarton);
                    GameInventory bi = GameBridge.CartonInventory(b);
                    if (bi == null || bi.childItems.Count != ModItems.CartonCount) { bad++; }
                    else { string first = bi.childItems[0].identifier; seen.Add(first); if (Array.IndexOf(UpperStorage.CartonAmmoPool, first) < 0) bad++; }
                    if (b != null) b.Destroy();
                }
                return U8Line((less && bad == 0 ? "对" : "不对") + "：盒里 " + kids.Count + " 件 " + id + "，一共 " + total + " 发；拿出一件后盒里少一件 " + less + "；抽 40 盒有 " + bad + " 盒不对，出过 " + seen.Count + " 种（" + string.Join("、", new List<string>(seen).ToArray()) + "）");
            });
            _steps.Add(U8TipStep("u8-carton-tip", "u8_carton", "盒装子弹的提示框：名字、说明、盒里的东西"));

            MCheck("u8-tipoff", "收起盒子的提示框", () => { GnTipOff(); return U8Line("对：收起上一张提示框"); }, 1f);

            MCheck("u8-carton-bay", "盒装子弹放得进枪械师储藏区、盒里不收盒子", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                GameItem bay = GameBridge.SpawnById("storage_bay_gun");
                GameItem box = GameBridge.SpawnById(ModItems.AmmoCarton), box2 = GameBridge.SpawnById(ModItems.AmmoCarton);
                if (bay == null || box == null || box2 == null) return "不对：生成不了（储藏区 " + (bay != null) + "，盒子 " + (box != null) + "）";
                GraphUtils.TryAcceptAll(PPack(), bay, -1); GraphUtils.TryAcceptAll(PPack(), box, -1); GraphUtils.TryAcceptAll(PPack(), box2, -1);
                GameInventory bi = GameBridge.CartonInventory(bay), ci = GameBridge.CartonInventory(box);
                if (bi == null || ci == null || bi.mayInventoryAddItemFunc == null) return "不对：找不到储藏区或盒子的格子";
                bool bayTakes = bi.mayInventoryAddItemFunc(box, bi), cartonTakesCarton = ci.mayInventoryAddItemFunc(box2, ci);
                GameItem bullet = GameBridge.SpawnById("heavy_pistol_ammo");
                bool cartonTakesBullet = bullet != null && ci.mayInventoryAddItemFunc(bullet, ci);
                int key; bool asAmmo = GameBridge.AmmoKeyOf(box, out key);
                return U8Line((bayTakes && !cartonTakesCarton && cartonTakesBullet && !asAmmo ? "对" : "不对") + "：储藏区收盒子 " + bayTakes + "，盒子收盒子 " + cartonTakesCarton + "，盒子收子弹 " + cartonTakesBullet + "，盒子被当成备弹 " + asAmmo);
            }, 1f);
            MCheck("u8-syringe","自动补充的赛纳普斯注射器：戒一种成瘾、变空、三觉后充满", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                if (ps == null || ps.healthData == null) return "不对：没有 PlayerStore";
                ps.startingPerks.Add(StartingPerkList.NicotineAddiction());
                ps.startingPerks.Add(StartingPerkList.AlcoholAddiction());
                GameItem sy = GnSpawn(ModItems.SynapsAuto, "u8_syringe");
                if (sy == null) return "不对：注射器生成不了";
                int before = ps.healthData.GetAddictions().Count;
                bool can = sy.canActivateSlotItemFunc != null && sy.canActivateSlotItemFunc(sy, null, null);
                int cur0 = U8Cur(sy);
                sy.onActivateSlotItemFunc(sy, null, null);
                int after = ps.healthData.GetAddictions().Count, cur1 = U8Cur(sy);
                bool canEmpty = sy.canActivateSlotItemFunc(sy, null, null);
                UseCountHelper.OnNight(); int n1 = U8Cur(sy);
                UseCountHelper.OnNight(); int n2 = U8Cur(sy);
                UseCountHelper.OnNight(); int n3 = U8Cur(sy);
                sy.onActivateSlotItemFunc(sy, null, null);
                int after2 = ps.healthData.GetAddictions().Count;
                bool ok = can && before == 2 && cur0 == 1 && after == 1 && cur1 == 0 && !canEmpty && n1 == 0 && n2 == 0 && n3 == 1 && after2 == 0;
                return U8Line((ok ? "对" : "不对") + "：成瘾 " + before + " → " + after + " → " + after2 + "；针数 " + cur0 + " → " + cur1 + "，空了还能用 " + canEmpty + "；睡一、二、三觉后针数 " + n1 + "、" + n2 + "、" + n3);
            }, 2f);
            _steps.Add(U8TipStep("u8-syringe-tip", "u8_syringe", "自动补充的赛纳普斯注射器的提示框：名字、说明、剩几针、几天补一次"));
            MCheck("u8-tipoff2", "收起注射器的提示框", () => { GnTipOff(); return U8Line("对：收起上一张提示框"); }, 1f);
            U8CaliberSteps("10", "heavy_pistol_ammo", 10);
            U8CaliberSteps("12", "shotgun_ammo", 12);
            string[][] tips = {
                new[] { "vest", Abilities.FirstAidVestId, "急救背心的提示框：小字" },
                new[] { "ram", ModItems.HydraulicRam, "液压破门器的提示框：小字" },
                new[] { "shield", ModItems.RiotShield, "防暴盾的提示框：小字" },
            };
            foreach (string[] t in tips)
            {
                string slug = t[0], id = t[1];
                MCheck("u8-" + slug, "摆出 " + id, () => !GnReset() || GnSpawn(id, "u8_" + slug) == null ? "不对：" + id + " 摆不出来" : U8Line("对：摆出 " + id), 1f);
                _steps.Add(U8TipStep("u8-" + slug + "-tip", "u8_" + slug, t[2]));
                MCheck("u8-" + slug + "-off", "收起提示框", () => { GnTipOff(); return U8Line("对：收起上一张提示框"); }, 1f);
            }
            AddVestGridSteps();
            AddVestStackSteps();
            AddWineSteps();
        }


        private static void AddWineSteps()
        {
            MCheck("u8-wine", "荧光莓果酿：在酒窖的表里，各抽 40 瓶看品质和陈化天数", () =>
            {
                UpperStorage.Register();
                RoomTheme t = RoomThemes.Get(UpperStorage.ThemeSer);
                if (t == null || t.VaultTable == null) return "不对：没有服务区主题房或它的隔间表";
                Func<SiteLootTable, LootTier, string, bool> has = (tab, tier, id) =>
                {
                    foreach (KeyValuePair<string, int> e in tab.Tier(tier)) if (e.Key == id && e.Value > 0) return true;
                    return false;
                };
                bool ok = has(t.Table, LootTier.Good, UpperWine.Aged) && has(t.Table, LootTier.Hot, UpperWine.Cellar) && has(t.VaultTable, LootTier.Hot, UpperWine.Cellar);
                var said = new List<string> { "主题房好货、主题房抢手货、隔间抢手货都有 " + ok };
                foreach (string id in new[] { UpperWine.Aged, UpperWine.Cellar })
                {
                    bool cellar = id == UpperWine.Cellar;
                    int lo = cellar ? UpperWine.CellarDaysMin : UpperWine.AgedDaysMin, hi = cellar ? UpperWine.CellarDaysMax : UpperWine.AgedDaysMax;
                    int bad = 0, minD = int.MaxValue, maxD = 0;
                    long minV = long.MaxValue, maxV = 0;
                    var scores = new SortedDictionary<int, int>();
                    for (int i = 0; i < 40; i++)
                    {
                        GameItem w = GameBridge.SpawnById(id);
                        if (w == null) { bad++; continue; }
                        int score = w.GetTagReadonly("WINE_SCORE_INT").GetInt(), days = AgableHelper.HasAged(w) ? AgableHelper.GetAge(w) : 0;
                        if (w.identifier != "wine_bottle" || !WineHelper.IsFinishedWine(w) || w.IsTag("WINE_COUNTERFEIT_TAG") || days < lo || days > hi || score < 2 || score > 6 || w.unitValue != 100 + 3 * days)
                        {
                            bad++;
                            U8Line("  这瓶不对：" + w.identifier + " 酒分 " + score + " 天数 " + days + " 价 " + w.unitValue + " 酿好 " + WineHelper.IsFinishedWine(w));
                        }
                        int n; scores.TryGetValue(score, out n); scores[score] = n + 1;
                        minD = Math.Min(minD, days); maxD = Math.Max(maxD, days);
                        minV = Math.Min(minV, w.unitValue); maxV = Math.Max(maxV, w.unitValue);
                        w.Destroy();
                    }
                    var parts = new List<string>();
                    foreach (KeyValuePair<int, int> e in scores) parts.Add(e.Key + "×" + e.Value);
                    ok &= bad == 0 && scores.Count >= 2 && maxD > minD;
                    said.Add((cellar ? "抢手货" : "好货") + " 40 瓶：不对 " + bad + "，陈化 " + minD + "~" + maxD + " 天，酒分 " + string.Join(" ", parts.ToArray()) + "，底价 " + minV + "~" + maxV);
                }
                return U8Line((ok ? "对" : "不对") + "：" + string.Join("；", said.ToArray()));
            }, 2f);
            foreach (string[] t in new[] { new[] { "a", UpperWine.Aged, "好货那一档的一瓶" }, new[] { "b", UpperWine.Cellar, "抢手货那一档的一瓶" } })
            {
                string slug = "wine-" + t[0], id = t[1], key = "u8_wine_" + t[0];
                MCheck("u8-" + slug, "摆出 " + id, () => !GnReset() || GnSpawn(id, key) == null ? "不对：" + id + " 摆不出来" : U8Line("对：摆出 " + id), 1f);
                _steps.Add(U8TipStep("u8-" + slug + "-tip", key, t[2] + "的提示框：荧光莓果酿、品质那一行、陈化期几天、价"));
                MCheck("u8-" + slug + "-off", "收起提示框", () => { GnTipOff(); return U8Line("对：收起上一张提示框"); }, 1f);
            }
        }


        private static int U8DropOn(GameItem target, GameItem dragged)
        {
            MedStack.OnDrag(null);
            MedStack.OnDrag(dragged);
            if (!target.MayStack(dragged)) return 0;
            SlotMarker slot = target.GetStackSlot(dragged);
            int n = slot == null ? 0 : slot.TryAcceptOnce(-1);
            if (dragged.unitCount <= 0 && dragged.parentInventory == null) dragged.Destroy();
            return n;
        }


        private static void AddVestStackSteps()
        {
            GameItem vest = null, stack = null;
            GameGridInventory grid = null;
            MCheck("u8-stack", "医疗品格里绷带叠到 3 件，第四件不并进去", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                vest = GnSpawn(Abilities.FirstAidVestId, "u8_vest905");
                if (vest == null || vest.contentWindow == null) return "不对：背心没生成或没有内容窗口";
                foreach (GameGridInventory g in GraphUtils.FindAllChildrenType<GameGridInventory>(vest.contentWindow)) { grid = g; break; }
                if (grid == null) return "不对：内容窗口里没有格子";
                string tog = "", why;
                if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, vest, out why)) return "不对：背心放不进护甲格：" + why;
                stack = GameBridge.SpawnById("bandage_item");
                GraphUtils.TryAcceptAll(grid, stack, -1);
                if (stack.parentInventory != grid) return "不对：第一条绷带放不进格里";
                var said = new List<string>();
                for (int i = 2; i <= 4; i++)
                {
                    GameItem b = GameBridge.SpawnById("bandage_item");
                    int n = U8DropOn(stack, b);
                    said.Add("第 " + i + " 条并进 " + n + "，这一格 " + stack.unitCount + " 件");
                    if (b.unitCount > 0 && b.parentInventory == null) b.Destroy();
                }
                return U8Line((stack.unitCount == MedStack.Max ? "对" : "不对") + "：" + string.Join("；", said.ToArray()));
            }, 2.5f);
            _steps.Add(new Step
            {
                Slug = "u8-stack-window", Name = "储物格里叠着的绷带", Look = "急救背心的储物格：一格里叠着三条绷带，格上有件数 3",
                Stage = () => { if (vest == null || vest.contentWindow == null) return Fail("没有背心"); vest.contentWindow.Show(); vest.contentWindow.ToFront(); return true; },
                Check = () => U8Line((vest.contentWindow.IsVisible() ? "对" : "不对") + "：储物格窗口" + (vest.contentWindow.IsVisible() ? "开着" : "没开"))
            });
            MCheck("u8-stack-out", "从叠着的三条里拖一下到地面：出来一条单的，格里剩两条", () =>
            {
                if (stack == null || grid == null) return "不对：前面没摆成";
                vest.contentWindow.Hide();
                GameInventory ground = EmporiumEntry.Instance.afterhourInventory;
                var before = new HashSet<GameItem>(ground.childItems);
                SlotMarker slot = ground.TryFindOneValidInventorySlot(stack);
                if (slot == null) return "不对：地面放不下";
                int n = slot.TryAcceptOnce(-1);
                GameItem piece = null;
                foreach (GameItem k in ground.childItems) if (!before.Contains(k) && k.identifier == "bandage_item") piece = k;
                bool ok = n == 1 && stack.parentInventory == grid && stack.unitCount == 2 && piece != null && piece != stack && piece.unitCount == 1;
                string said = "搬走 " + n + " 件，格里剩 " + stack.unitCount + "，地面新出 " + (piece == null ? "无" : piece.unitCount + " 件");
                if (piece != null)
                {

                    GameItem other = GameBridge.SpawnById("bandage_item");
                    int merged = U8DropOn(piece, other);
                    ok &= merged == 0 && piece.unitCount == 1;
                    said += "；地面上往它身上叠：并进 " + merged;
                    other.Destroy();
                    piece.Destroy();
                }
                return U8Line((ok ? "对" : "不对") + "：" + said);
            }, 1.5f);
            MCheck("u8-stack-uses", "药膏：用过一次的不和满的叠，满的叠得上", () =>
            {
                if (grid == null) return "不对：没有格子";
                foreach (GameItem k in new List<GameItem>(grid.childItems)) k.Destroy();
                GameItem full = GameBridge.SpawnById("salve"), used = GameBridge.SpawnById("salve"), more = GameBridge.SpawnById("salve");
                if (full == null || used == null || more == null) return "不对：药膏生成不了";
                GraphUtils.TryAcceptAll(grid, full, -1);
                if (full.parentInventory != grid) return "不对：药膏放不进格里";
                GameBridge.SetUsesLeft(used, 1);
                int a = U8DropOn(full, used);
                int b = U8DropOn(full, more);
                GameBridge.SetUsesLeft(full, 2);
                GameItem last = GameBridge.SpawnById("salve");
                int c = U8DropOn(full, last);
                bool ok = a == 0 && b == 1 && c == 0 && full.unitCount == 2;
                used.Destroy(); last.Destroy();
                return U8Line((ok ? "对" : "不对") + "：用过的往满的上叠并进 " + a + "，满的往满的上并进 " + b + "，满的往用过的上并进 " + c);
            }, 1f);
        }


        private static void AddVestGridSteps()
        {
            GameItem vest = null, late = null;
            GameGridInventory grid = null;
            MCheck("u8-grid", "急救背心储物格：3×2，收绷带、血袋、嗅盐，不收厨刀", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                vest = GnSpawn(Abilities.FirstAidVestId, "u8_vest902");
                if (vest == null || vest.contentWindow == null) return "不对：背心没生成或没有内容窗口";
                grid = null;
                foreach (GameGridInventory g in GraphUtils.FindAllChildrenType<GameGridInventory>(vest.contentWindow)) { grid = g; break; }
                if (grid == null) return "不对：内容窗口里没有格子";
                var said = new List<string>();
                bool ok = grid.inventoryShape.width == 3 && grid.inventoryShape.height == 2;
                said.Add(grid.inventoryShape.width + "×" + grid.inventoryShape.height);
                string[] ids = { "bandage_item", "blood_bag", "smelling_salt", "kitchen_knife" };
                foreach (string id in ids)
                {
                    GameItem it = GameBridge.SpawnById(id);
                    if (it == null) return "不对：" + id + " 生成不了";
                    bool fits = grid.TryFindOneValidInventorySlot(it) != null, want = id != "kitchen_knife";
                    if (fits != want) ok = false;
                    said.Add(id + (fits ? " 收" : " 不收"));
                    it.Destroy();
                }
                return U8Line((ok ? "对" : "不对") + "：" + string.Join("，", said.ToArray()));
            }, 1f);
            MCheck("u8-grid-wear", "穿上背心，往格里放一条绷带", () =>
            {
                if (grid == null) return "不对：没有格子";
                string tog = "", why;
                if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, vest, out why)) return "不对：背心放不进护甲格：" + why;
                late = GameBridge.SpawnById("bandage_item");
                if (late == null) return "不对：绷带生成不了";
                GraphUtils.TryAcceptAll(grid, late, -1);
                bool inGrid = late.parentInventory == grid;
                bool vanilla = EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(late);
                bool ours = GameBridge.CarriedOwned().Contains(late), body = GameBridge.OnBody(late);
                return U8Line((inGrid && !vanilla && ours && body ? "对" : "不对") + "：在格里 " + inGrid + "，原版清单里有 " + vanilla + "，长夜算带着 " + ours + "，算在身上 " + body);
            }, 2.5f);
            MCheck("u8-grid-use", "格里的绷带登记成这一趟带着的、接上了双击", () =>
            {
                Carried c = RunSession.DevCarried;
                if (c == null) return "不对：不在夜行里";
                bool reg = late != null && GameBridge.IsRegistered(c, late), hooked = GameBridge.IsHookedLive(late);
                return U8Line((reg && hooked ? "对" : "不对") + "：登记 " + reg + "，双击接上 " + hooked);
            }, 1f);
            MCheck("u8-grid-preset", "补齐装备：背心格里的绷带算带着（看板 953）", () =>
            {
                if (late == null) return "不对：前面没摆成";
                int lack = GameBridge.StillNeeded(GameBridge.DecodeEntries("bandage_item=1")).Count;
                int lack2 = GameBridge.StillNeeded(GameBridge.DecodeEntries("bandage_item=2")).Count;
                return U8Line((lack == 0 && lack2 == 1 ? "对" : "不对") + "：要 1 条还缺 " + lack + " 样（预期 0），要 2 条还缺 " + lack2 + " 样（预期 1）");
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "u8-grid-window", Name = "储物格窗口", Look = "急救背心打开的储物格：标题“医疗品”，3×2 的格子里有一条绷带",
                Stage = () => { if (vest == null || vest.contentWindow == null) return Fail("没有背心"); vest.contentWindow.Show(); vest.contentWindow.ToFront(); return true; },
                Check = () => U8Line((vest.contentWindow.IsVisible() ? "对" : "不对") + "：储物格窗口" + (vest.contentWindow.IsVisible() ? "开着" : "没开"))
            });
            MCheck("u8-grid-off", "脱下背心：绷带还在格里", () =>
            {
                if (vest == null || late == null) return "不对：前面没摆成";
                vest.contentWindow.Hide();
                if (!GameBridge.DevToGround(vest)) return "不对：背心放不到地面";
                bool worn = GearWindow.Items().Contains(vest), still = late.parentInventory == grid;
                return U8Line((!worn && still ? "对" : "不对") + "：还穿着 " + worn + "，绷带还在格里 " + still);
            }, 1f);
        }
    }
}
#endif
