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
        private static string _rpSaved;
        private static GameItem _rpPack;

        private static EmporiumEntry RpStore { get { return EmporiumEntry.Instance; } }

        private static float RpNum(GameItem r, string tag) { return r.GetTagReadonly(tag).GetFloat(); }
        private static void RpSet(GameItem r, string tag, float v) { r.ModifyTag(tag, t => t.SetFloat(v)); }
        private static int RpAge(GameItem r) { return r.GetTagReadonly(HusbandryHelper.ANIMAL_AGE_TAG).GetInt(); }

        private static GameItem RpRat(int age, float grams, float health)
        {
            GameItem r = PreBuiltItemHelper.CreateRat(HusbandryHelper.MALE, age, true);
            if (grams > 0) RpSet(r, HusbandryHelper.ANIMAL_WEIGHT_TAG, grams);
            if (health > 0) RpSet(r, HusbandryHelper.ANIMAL_HEALTH_TAG, health);
            ModHelper.MoveItemToInventory(r);
            return r;
        }


        private static string RpNos(List<GameItem> rats, params int[] at) { return string.Join(",", at.Select(i => (rats[i].uniqueId != 0 ? rats[i].uniqueId : -1 - i).ToString()).ToArray()); }

        private static string RpSign(IEnumerable<GameItem> rats)
        {
            return string.Join("，", rats.Select(r => RpAge(r) + "天/" + RpNum(r, HusbandryHelper.ANIMAL_WEIGHT_TAG).ToString("0") + "g/血"
                + RpNum(r, HusbandryHelper.ANIMAL_HEALTH_TAG).ToString("0.#")).OrderBy(s => s, StringComparer.Ordinal).ToArray());
        }

        private static string RpDrop(GameItem dragged, GameItem target)
        {
            DragLayer.Reset();
            DragLayer.Tick(1, true, dragged, false, _ => null);
            DragLayer.Tick(2, false, null, true, _ => target);
            return DragLayer.Tick(3, false, null, false, _ => null);
        }


        private static GameItem RpCaged(out GameItem pack, out string why)
        {
            pack = null;
            GameItem cage = GameBridge.DevStoreGive("animal_cage", out why);
            if (cage == null) return null;
            GameItem a = RpRat(5, 400, 100), b = RpRat(5, 400, 100);
            GraphUtils.TryAcceptAll(cage, a, -1);
            GraphUtils.TryAcceptAll(cage, b, -1);
            string got = RpDrop(a, b);
            pack = RatPackItem.PackOf(a);
            if (pack == null || pack.parentInventory == null || pack.parentInventory.GetParentItem() != cage) { why = "笼里没拼成鼠群：" + got; return null; }
            RpSet(a, HusbandryHelper.ANIMAL_HUNGER_TAG, 100);
            RpSet(b, HusbandryHelper.ANIMAL_HUNGER_TAG, HusbandryHelper.GetMaxHunger(b));
            return a;
        }


        private static GameItem RpFood(GameItem pack)
        {
            GameItem food = ModHelper.SpawnItem("cat_bar");
            GeneralHelper.SetItemOwned(food, true);
            GraphUtils.TryAcceptAll(pack.parentInventory, food, -1);
            return food;
        }

        private static List<GameItem> RpPacks()
        {
            return RpStore.GetAllItems().Where(RatPackItem.Is).ToList();
        }

        private static void RpClean()
        {
            foreach (GameItem it in RpStore.GetAllItems().ToList())
                if (!DeadItems.IsDead(it) && (RatPackItem.Is(it) || (RatPackItem.IsRat(it) && RatPackItem.PackOf(it) == null))) it.Destroy();
        }

        private static string RpOk(bool ok, string seen) { return (ok ? "对" : "不对") + "：" + seen; }

        private static void AddRatPackSteps()
        {
            _room = "ratpack";
            KeepAfterLeave = true;
            MCheck("rp-night", "夜行途中拼不了，提示只能在店里", () =>
            {
                GameItem a = RpRat(5, 400, 100), b = RpRat(5, 400, 100);
                int had = RpPacks().Count;
                string got = RpDrop(a, b);
                bool ok = got == "提示：" + Loc.T("nightrun.ratpack_item.shop") && RatPackItem.PackOf(a) == null && RatPackItem.PackOf(b) == null && RpPacks().Count == had;
                string packs = "鼠群 " + had + " → " + RpPacks().Count + "，";
                a.Destroy(); b.Destroy();
                return RpOk(ok && RunSession.Active, "夜行中 " + RunSession.Active + "，" + packs + got);
            });
            _steps.Add(new Step { Slug = "rp-home", Name = "回店", Shot = false, Pause = 5f, Stage = () => { RunSession.DevHomeDirect(); return true; } });
            MCheck("rp-given", "控制台 spawn rats= 三档都给得到店里库存，只数和血对", () =>
            {
                RpClean();
                string s = "";
                bool all = true;
                foreach (string[] k in new[] { new[] { "small", "3/54" }, new[] { "mid", "6/120" }, new[] { "big", "12/240" } })
                {
                    bool ok;
                    string said = DevConsole.RunInProcess("spawn " + RatPackItem.Id + " rats=" + k[0] + " where=inventory", out ok);
                    GameItem pack = RpPacks().FirstOrDefault();
                    int[] hp = new int[0], max, weight, slot;
                    if (pack != null) RatPackRats.Read(pack, out hp, out max, out weight, out slot);
                    string got = hp.Length + "/" + hp.Sum();
                    all &= ok && got == k[1];
                    s += k[0] + " " + got + (ok ? "；" : "（" + said + "）；");
                    if (pack != null) pack.Destroy();
                }
                return RpOk(all, s);
            }, 2.5f);
            GameItem a1 = null, b1 = null, c1 = null;
            string before = null;
            MCheck("rp-setup", "店里三只活老鼠", () =>
            {
                RpClean();
                a1 = RpRat(5, 400, 100); b1 = RpRat(5, 420, 90); c1 = RpRat(5, 440, 80);
                before = RpSign(new[] { a1, b1, c1 });
                return RpOk(a1.parentInventory != null && b1.parentInventory != null && c1.parentInventory != null, before);
            }, 2.5f);
            MCheck("rp-join","老鼠拖到老鼠上拼成鼠群、再拖一只上去：三只都在里面，年纪体重健康不变", () =>
            {
                bool hooked = DragRules.Has(b1);
                int x = b1.modifiedShape.minX, y = b1.modifiedShape.minY;
                string first = RpDrop(a1, b1);
                List<GameItem> packs = RpPacks();
                if (packs.Count != 1) return "不对：第一下以后鼠群 " + packs.Count + " 件，" + first;
                _rpPack = packs[0];
                string at = _rpPack.modifiedShape.minX + "," + _rpPack.modifiedShape.minY;
                string second = RpDrop(c1, _rpPack);
                List<GameItem> rats = RatPackRats.Rats(_rpPack);
                bool ok = hooked && first == "做了" && second == "做了" && rats.Count == 3 && RpSign(rats) == before && _rpPack.unitValue == 0 && !_rpPack.IsTag("CONTAINER_TAG")
                    && _rpPack.modifiedShape.globalWidth == 3 && _rpPack.modifiedShape.globalHeight == 3 && ModShapes.Cells(_rpPack.shape) == 9
                    && GeneralHelper.IsItemOwned(_rpPack) && _rpPack.uniqueId != 0 && ((GameInventory)RpStore.invElement).MayHaveValidInventorySlot(_rpPack);
                return RpOk(ok, "老鼠套上回调 " + hooked + "；" + first + "、" + second + "；里面 " + rats.Count + " 只：" + RpSign(rats) + "；目标原在 " + x + "," + y + "，鼠群在 " + at
                    + "；单价 " + _rpPack.unitValue + "；占 " + _rpPack.modifiedShape.globalWidth + "×" + _rpPack.modifiedShape.globalHeight);
            }, 1.5f);
            MCheck("rp-filter", "格子收老鼠、粪便、食物，不收绷带、罐头、鼠群、客人的东西", () =>
            {
                if (_rpPack == null) return "不对：前面没拼成";
                var p = new RpProbe();
                p.Add("粪便", ModHelper.SpawnItem("feces_small"), true);
                GameItem bar = ModHelper.SpawnItem("cat_bar");
                GeneralHelper.SetItemOwned(bar, true);
                p.Add("猫条", bar, true);
                GameItem guestBar = ModHelper.SpawnItem("cat_bar"), guestRat = PreBuiltItemHelper.CreateRat(HusbandryHelper.MALE, 5, true);
                GeneralHelper.SetItemOwned(guestBar, false);
                GeneralHelper.SetItemOwned(guestRat, false);
                p.Add("客人的猫条", guestBar, false);
                p.Add("客人的老鼠", guestRat, false);
                GameItem can = ModHelper.SpawnItem("cat_bar");
                can.EnableTag("CANNED_FOOD_TAG", false);
                GeneralHelper.SetItemOwned(can, true);
                p.Add("罐头", can, false);
                p.Add("绷带", ModHelper.SpawnItem("bandage_item"), false);
                p.Add("鼠群", ModHelper.SpawnItem(RatPackItem.Id), false);
                return RpOk(p.Ok, p.Seen);
            });
            MCheck("rp-cage", "动物笼里的老鼠拖到笼里另一只上：拼成的鼠群留在笼里目标那格（笼子收它）", () =>
            {
                string why;
                GameItem cage = GameBridge.DevStoreGive("animal_cage", out why);
                if (cage == null) return "不对：" + why;
                GameItem a = RpRat(5, 400, 100), b = RpRat(5, 400, 100);
                GraphUtils.TryAcceptAll(cage, a, -1);
                GraphUtils.TryAcceptAll(cage, b, -1);
                bool inCage = a.parentInventory != null && a.parentInventory.GetParentItem() == cage && b.parentInventory != null && b.parentInventory.GetParentItem() == cage;
                string aim = b.modifiedShape.minX + "," + b.modifiedShape.minY;
                string got = RpDrop(a, b);
                GameItem pack = RatPackItem.PackOf(a);
                bool ok = inCage && pack != null && pack != _rpPack && RatPackItem.PackOf(b) == pack && pack.parentInventory != null && pack.parentInventory.GetParentItem() == cage
                    && pack.modifiedShape.minX + "," + pack.modifiedShape.minY == aim;
                string seen = "进了笼子 " + inCage + "；" + got + "；目标在 " + aim + "，鼠群" + (pack == null ? "没有" : (pack.parentInventory != null && pack.parentInventory.GetParentItem() == cage ? "在笼里 " : "不在笼里 ") + pack.modifiedShape.minX + "," + pack.modifiedShape.minY);
                if (pack != null) pack.Destroy();
                cage.Destroy();
                return RpOk(ok, seen);
            }, 1f);
            MCheck("rp-full", "库存里没有空的 3×3：不拼、提示原因，两只老鼠还在原处（在库存里、在动物笼里各一回）", () =>
            {
                GameItem a = RpRat(5, 400, 100), b = RpRat(5, 400, 100);
                string why;
                GameItem cage = GameBridge.DevStoreGive("animal_cage", out why);
                if (cage == null) return "不对：" + why;
                GameItem c = RpRat(5, 400, 100), d = RpRat(5, 400, 100);
                GraphUtils.TryAcceptAll(cage, c, -1);
                GraphUtils.TryAcceptAll(cage, d, -1);
                var fill = new List<GameItem>();
                for (int i = 0; i < 2000; i++)
                {
                    GameItem f = ModHelper.SpawnItem("nuts_metal");
                    if (!OverflowCrate.PlaceOnGrid(f, RpStore.invElement)) { f.Destroy(); break; }
                    fill.Add(f);
                }
                for (int i = 0; i < 200; i++)
                {
                    GameItem f = ModHelper.SpawnItem("nuts_metal");
                    if (c.parentInventory == null || !OverflowCrate.PlaceOnGrid(f, c.parentInventory)) { f.Destroy(); break; }
                    fill.Add(f);
                }
                GameInventory pa = a.parentInventory, pb = b.parentInventory;
                string at = a.modifiedShape.minX + "," + a.modifiedShape.minY + "/" + b.modifiedShape.minX + "," + b.modifiedShape.minY;
                int packs = RpPacks().Count;
                string got = RpDrop(a, b);
                string now = a.modifiedShape.minX + "," + a.modifiedShape.minY + "/" + b.modifiedShape.minX + "," + b.modifiedShape.minY;
                bool ok = a.parentInventory == pa && b.parentInventory == pb && now == at && RpPacks().Count == packs && Toast.DevLast == Loc.T("nightrun.ratpack_item.no_room");
                string seen = "填了 " + fill.Count + " 件；" + got + "；提示条'" + Toast.DevLast + "'；位置 " + at + " → " + now + "；鼠群 " + packs + " → " + RpPacks().Count;
                Toast.Bad("-");
                Func<GameItem, string> spot = r => r.parentInventory == null ? "没了" : (r.parentInventory.GetParentItem() == cage ? "笼" : "别处") + r.modifiedShape.minX + "," + r.modifiedShape.minY;
                string cageAt = spot(c) + "/" + spot(d);
                string cageGot = RpDrop(c, d), cageNow = spot(c) + "/" + spot(d);
                ok &= cageAt == cageNow && cageNow.Split('/').All(x => x.StartsWith("笼")) && RpPacks().Count == packs && Toast.DevLast == Loc.T("nightrun.ratpack_item.no_room");
                seen += "；笼里：" + cageGot + "，" + cageAt + " → " + cageNow + "，提示条'" + Toast.DevLast + "'";
                foreach (GameItem f in fill) f.Destroy();
                a.Destroy(); b.Destroy(); c.Destroy(); d.Destroy(); cage.Destroy();
                return RpOk(ok, seen);
            }, 1f);
            GameItem e1 = null, e2 = null, empty = null;
            MCheck("rp-blink", "里面的东西挪出去又马上放回（原版搬动途中）：鼠群不销毁", () =>
            {
                e1 = RpRat(5, 400, 100); e2 = RpRat(5, 400, 100);
                RpDrop(e1, e2);
                empty = RatPackItem.PackOf(e1);
                if (empty == null) return "不对：没拼成";
                e1.parentInventory.Expel(e1); e2.parentInventory.Expel(e2);
                GraphUtils.TryAcceptAll(empty, e1, -1); GraphUtils.TryAcceptAll(empty, e2, -1);
                return RpOk(RatPackRats.Rats(empty).Count == 2, "里面 " + RatPackRats.Rats(empty).Count + " 只");
            }, 1f);
            MCheck("rp-one-left", "还在；拿出一只，剩一只也还在", () =>
            {
                bool alive = !DeadItems.IsDead(empty) && empty.parentInventory != null;
                e1.parentInventory.Expel(e1); ModHelper.MoveItemToInventory(e1);
                return RpOk(alive && RatPackRats.Rats(empty).Count == 1, "挪回以后还在 " + alive);
            }, 1f);
            MCheck("rp-emptying", "拿走最后一只", () =>
            {
                bool alive = !DeadItems.IsDead(empty) && empty.parentInventory != null;
                e2.parentInventory.Expel(e2); ModHelper.MoveItemToInventory(e2);
                return RpOk(alive, "剩一只时还在 " + alive);
            }, 1f);
            MCheck("rp-emptied", "拿空以后鼠群没了", () =>
            {
                bool gone = empty.parentInventory == null && !RpPacks().Contains(empty);
                e1.Destroy(); e2.Destroy();
                return RpOk(gone, "还在库存 " + !gone);
            });
            MCheck("rp-bag", "鼠群放得进背包；存档", () =>
            {
                string why;
                GameItem bag = GameBridge.DevStoreGive("backpack_large", out why);
                if (bag == null) return "不对：" + why;
                GraphUtils.TryAcceptAll(bag, _rpPack, -1);
                bool inBag = _rpPack.parentInventory != null && _rpPack.parentInventory.GetParentItem() == bag;
                _rpSaved = RpSign(RatPackRats.Rats(_rpPack));
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·鼠群] " + t), out saved);
                return RpOk(inBag && saved, "进了背包 " + inBag + "；存的 " + _rpSaved + "；" + s);
            }, 1f);
        }

        private sealed class RpProbe
        {
            public bool Ok = true;
            public string Seen = "";

            public void Add(string name, GameItem it, bool want)
            {
                if (it == null) { Ok = false; Seen += name + "没生成 "; return; }
                bool says = RatPackItem.Accepts(it);
                GraphUtils.TryAcceptAll(_rpPack, it, -1);
                bool inside = RatPackItem.PackOf(it) == _rpPack;
                it.Destroy();
                Ok &= says == want && inside == want;
                Seen += name + (says ? "过滤收、" : "过滤不收、") + (inside ? "放进了 " : "没放进 ");
            }
        }

        private static void AddRatPackReloadSteps()
        {
            _room = "ratpack";
            KeepAfterLeave = true;
            _steps.Add(new Step { Slug = "rr-home", Name = "回店", Shot = false, Pause = 5f, Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; } });
            GameItem hungry = null, young = null, food = null;
            var rats = new List<GameItem>();
            var ages = new List<int>();
            var hungers = new List<float>();
            MCheck("rr-loaded", "读档后：鼠群还在背包里，三只，年纪体重健康一样", () =>
            {
                List<GameItem> packs = RpPacks();
                if (packs.Count != 1) return "不对：鼠群 " + packs.Count + " 件";
                _rpPack = packs[0];
                rats = RatPackRats.Rats(_rpPack);
                GameItem bag = _rpPack.parentInventory != null ? _rpPack.parentInventory.GetParentItem() : null;
                return RpOk(rats.Count == 3 && RpSign(rats) == _rpSaved && bag != null, "在 " + (bag != null ? bag.identifier : "库存") + " 里，" + RpSign(rats) + "（存的 " + _rpSaved + "）");
            });
            MCheck("rr-before", "一只饿着、里面放一根猫条、再加一只小的（长得快，会拉粪便）", () =>
            {
                if (rats.Count != 3) return "不对：前面没读到三只";
                hungry = rats[0];
                foreach (GameItem r in rats) RpSet(r, HusbandryHelper.ANIMAL_HUNGER_TAG, HusbandryHelper.GetMaxHunger(r));
                RpSet(hungry, HusbandryHelper.ANIMAL_HUNGER_TAG, 100);
                food = ModHelper.SpawnItem("cat_bar");
                GeneralHelper.SetItemOwned(food, true);
                GraphUtils.TryAcceptAll(_rpPack, food, -1);
                young = RpRat(1, 0, 0);
                RpDrop(young, _rpPack);
                rats = RatPackRats.Rats(_rpPack);
                foreach (GameItem r in rats) { ages.Add(RpAge(r)); hungers.Add(RpNum(r, HusbandryHelper.ANIMAL_HUNGER_TAG)); }
                return RpOk(rats.Count == 4 && RatPackItem.PackOf(food) == _rpPack, rats.Count + " 只，猫条进了 " + (RatPackItem.PackOf(food) == _rpPack) + "；" + RpSign(rats));
            });

            GameItem loose = null, spare = null, dispenser = null;
            GameItem caged = null, fed = null;
            int stored = 0;
            MCheck("rr-outside", "两个动物笼里各一群鼠群（里面没吃的）：一个笼里散放一根猫条，一个挂装了料的饲料机；背包里鼠群旁边再放一根猫条", () =>
            {
                string why;
                GameItem a = RpCaged(out caged, out why);
                if (a == null) return "不对：" + why;
                loose = RpFood(caged);
                bool looseIn = loose.parentInventory != null && loose.parentInventory == caged.parentInventory;
                GameItem b = RpCaged(out fed, out why);
                if (b == null) return "不对：" + why;
                GameItem cage = fed.parentInventory.GetParentItem();
                dispenser = ModHelper.SpawnItem("livestock_feed_dispenser");
                GeneralHelper.SetItemOwned(dispenser, true);
                GraphUtils.TryAcceptAll(AnimalCage.GetDispenserSlot(cage), dispenser, -1);
                GameItem feed = ModHelper.SpawnItem("cat_bar");
                GeneralHelper.SetItemOwned(feed, true);
                MachineFeedDispenser.TryBlendItem(dispenser, feed);
                stored = MachineFeedDispenser.GetAnimalKcal(dispenser);
                bool hung = AnimalCage.GetSlottedDispenser(fed.parentInventory) == dispenser;
                spare = ModHelper.SpawnItem("cat_bar");
                GeneralHelper.SetItemOwned(spare, true);
                GraphUtils.TryAcceptAll(_rpPack.parentInventory, spare, -1);
                bool beside = spare.parentInventory == _rpPack.parentInventory;
                return RpOk(looseIn && hung && stored > 0 && beside, "猫条进了笼子 " + looseIn + "；饲料机挂上 " + hung + "、料 " + stored + " 千卡；背包里旁边那根放进了 " + beside);
            });
            _steps.Add(new Step
            {
                Slug = "rr-sleep", Name = "睡一晚（原版'结束这一天'）", Shot = false, Pause = 12f,
                Stage = () =>
                {
                    EndOfDayUIManager.Instance.OpenUI();
                    EndOfDayUIManager.Instance.OnEndDayButtonClick();
                    return true;
                }
            });
            MCheck("rr-slept", "每只长大一天、饱食掉了；饿着的那只吃了猫条；拉了粪便", () =>
            {
                List<GameItem> now = RatPackRats.Rats(_rpPack);
                var seen = new List<string>();
                bool ok = now.Count == 4;
                for (int i = 0; i < rats.Count; i++)
                {
                    GameItem r = rats[i];
                    int age = RpAge(r);
                    float h = RpNum(r, HusbandryHelper.ANIMAL_HUNGER_TAG);
                    ok &= RatPackItem.PackOf(r) == _rpPack && age == ages[i] + 1 && (r == hungry || h < hungers[i]);
                    seen.Add(ages[i] + "→" + age + "天 饱食" + hungers[i].ToString("0") + "→" + h.ToString("0") + (r == hungry ? "(饿)" : ""));
                }
                bool ate = RatPackItem.PackOf(food) != _rpPack && RpNum(hungry, HusbandryHelper.ANIMAL_HUNGER_TAG) > 35;
                int feces = GameBridge.Kids(_rpPack, "鼠群测试").Count(k => k.IsTag(HusbandryHelper.ANIMAL_FECES_TAG));
                return RpOk(ok && ate && feces > 0, string.Join("；", seen.ToArray()) + "；吃了 " + ate + "；粪便 " + feces + " 件");
            });
            MCheck("rr-outside-slept", "笼里散放的猫条被吃了、饲料机里的料少了；自己格子里有吃的那群没动背包里旁边那根", () =>
            {
                if (spare == null) return "不对：前面没摆好";
                bool ate = DeadItems.IsDead(loose) || loose.parentInventory == null;
                int left = MachineFeedDispenser.GetAnimalKcal(dispenser);
                bool kept = !DeadItems.IsDead(spare) && spare.parentInventory == _rpPack.parentInventory;
                string seen = "散放的吃了 " + ate + "；饲料机 " + stored + "→" + left + "；旁边那根还在 " + kept;
                foreach (GameItem pack in new[] { caged, fed }) { GameItem cage = pack.parentInventory.GetParentItem(); pack.Destroy(); cage.Destroy(); }
                if (!DeadItems.IsDead(spare)) spare.Destroy();
                return RpOk(ate && left < stored && kept, seen);
            });
            _steps.Add(new Step
            {
                Slug = "rr-window", Name = "打开鼠群", Pause = 1f,
                Look = "一个'鼠群'窗口，9×4 的格子里四只老鼠和粪便，没压住没出界",
                Stage = () => { RunSession.OpenShelf(); _rpPack.contentWindow.Show(); _rpPack.contentWindow.Center(); return true; },
                Check = () => RpOk(_rpPack.contentWindow.IsVisible() && _rpPack.contentWindow.titleString == _rpPack.name, "标题'" + _rpPack.contentWindow.titleString + "'，窗口 " + _rpPack.contentWindow.widthPixels + "×" + _rpPack.contentWindow.heightPixels)
            });
            MCheck("rr-read", "读数：400g/100 是 20，800g 40，599g/150 是 50，350g 是 18；不到 200g 不算；两只返回假", () =>
            {
                _rpPack.contentWindow.Hide();
                StoreShelf.Close("测试");
                rats = RatPackRats.Rats(_rpPack);
                if (rats.Count != 4) return "不对：里面 " + rats.Count + " 只";
                float[,] set = { { 400, 100 }, { 800, 100 }, { 599, 150 }, { 150, 100 } };
                for (int i = 0; i < 4; i++) { RpSet(rats[i], HusbandryHelper.ANIMAL_WEIGHT_TAG, set[i, 0]); RpSet(rats[i], HusbandryHelper.ANIMAL_HEALTH_TAG, set[i, 1]); }
                int[] hp, max, weight, slot;
                bool three = RatPackRats.Read(_rpPack, out hp, out max, out weight, out slot);
                string s1 = string.Join(",", hp) + " | " + string.Join(",", max) + " | " + string.Join(",", weight) + " | " + string.Join(",", slot);
                bool ok = three && s1 == "20,40,50 | 20,40,50 | 100,200,158 | " + RpNos(rats, 0, 1, 2);
                RpSet(rats[0], HusbandryHelper.ANIMAL_WEIGHT_TAG, 350);
                RatPackRats.Read(_rpPack, out hp, out max, out weight, out slot);
                int light = hp.Length > 0 ? hp[0] : -1;
                ok &= light == 18;
                RpSet(rats[0], HusbandryHelper.ANIMAL_WEIGHT_TAG, 150);
                bool two = RatPackRats.Read(_rpPack, out hp, out max, out weight, out slot);
                ok &= !two && hp.Length == 2;
                return RpOk(ok, s1 + "；350g：" + light + "；两只返回 " + two);
            });
            MCheck("rr-write", "写回：死一只、折一只、满血不动；连写两次不折两次", () =>
            {
                for (int i = 0; i < 4; i++) { RpSet(rats[i], HusbandryHelper.ANIMAL_WEIGHT_TAG, 400); RpSet(rats[i], HusbandryHelper.ANIMAL_HEALTH_TAG, 100); }
                int[] hp, max, weight, slot;
                RatPackRats.Read(_rpPack, out hp, out max, out weight, out slot);
                if (hp.Length != 4) return "不对：读到 " + hp.Length + " 只";
                hp[0] = 0; hp[1] = 10;
                RatPackRats.WriteBack(_rpPack, hp, max, slot);
                RatPackRats.WriteBack(_rpPack, hp, max, slot);
                List<GameItem> after = RatPackRats.Rats(_rpPack);
                string s = string.Join("，", after.Select(r => (HusbandryHelper.IsAnimalDead(r) ? "死" : "活") + RpNum(r, HusbandryHelper.ANIMAL_HEALTH_TAG).ToString("0.#")).ToArray());
                bool ok = after.SequenceEqual(rats) && s == "死0，活50，活100，活100";
                int[] hp2, max2, w2, s2;
                bool three = RatPackRats.Read(_rpPack, out hp2, out max2, out w2, out s2);
                string again = string.Join(",", hp2) + " | " + string.Join(",", s2);
                ok &= three && again == "10,20,20 | " + RpNos(rats, 1, 2, 3);
                return RpOk(ok, s + "；再读 " + again);
            });
            MCheck("rr-empty", "里面全拿走（老鼠、粪便）", () =>
            {
                foreach (GameItem k in GameBridge.Kids(_rpPack, "鼠群测试")) k.Destroy();
                return RpOk(true, "销毁了里面的");
            }, 1f);
            MCheck("rr-gone", "拿空后鼠群没了", () =>
            {
                int n = RpPacks().Count;
                KeepAfterLeave = false;
                return RpOk(n == 0, "鼠群 " + n + " 件");
            });
        }
    }
}
#endif
