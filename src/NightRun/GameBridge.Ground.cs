using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {









        private static int PutOnGround(GameItem item, string context)
        {
            int full = Math.Max(1, item.unitCount);

            LiningArt.ApplyLogged(item, "放到地面（" + context + "）");
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || store.afterhourInventory == null) { ModHelper.MoveItemToAfterhours(item); return full; }
            int left = GraphUtils.TryAcceptAll(store.afterhourInventory, item, -1);
            if (left <= 0) return full;
            GraphUtils.DestroyIfUnplaced(item, context);
            return Math.Max(0, full - left);
        }





        public static bool TooBigForGround(GameItem item)
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (item == null || store == null || store.afterhourInventory == null) return false;
            GridShape g = store.afterhourInventory.inventoryShape, s = item.modifiedShape ?? item.shape;
            if (g == null || s == null) return false;
            bool flat = s.width <= g.width && s.height <= g.height, upright = s.height <= g.width && s.width <= g.height;
            return !flat && !upright;
        }


        private static string AmmoIdOf(int caliber)
        {
            foreach (KeyValuePair<string, int> kv in Ammo) if (kv.Value == caliber) return kv.Key;
            return ForeignAmmoOf(caliber);
        }




        public static void ForgetWater(Carried c, GameItem item) { ForgetBottle(c, ItemKind.Water, item); }


        public static void ForgetBottle(Carried c, ItemKind kind, GameItem item)
        {
            if (c == null || item == null) return;
            List<GameItem> stacks;
            if (c.ItemStacks.TryGetValue(kind, out stacks) && stacks.Remove(item))
            {
                c.ItemsAtStart[(int)kind]--;
                ProbeLog.Line("[饮水] " + item.identifier + " 喝空了：不再算作带着的" + (kind == ItemKind.Water ? "水" : "混合液") + "，瓶子留着");
            }
        }


        public static bool PlaceOnGround(GameItem item)
        {
            if (item == null) return false;
            int full = Math.Max(1, item.unitCount);
            return PutOnGround(item, "nightrun.loot") >= full;
        }


        public static void LogMixed(GameItem item, string when)
        {
            string others;
            if (item != null && Provisions.Classify(item, out others) == DrinkKind.Mixed)
                ProbeLog.Line("[饮水] " + when + "的 " + item.identifier + "（" + item.name + "）含其他成分：" + others + "，按混合液喝（手册 5.4）");
        }


        private const string UsesLeftTag = "nightrun.uses_left";


        public static int UsesLeft(GameItem item, ItemKind kind, RulesConfig cfg)
        {
            int full = ItemKinds.Uses(kind, cfg);
            if (item == null || !item.IsTag(UsesLeftTag)) return full;
            int n = item.GetTagReadonly(UsesLeftTag).GetInt();
            return n > 0 && n < full ? n : full;
        }


        public static void SetUsesLeft(GameItem item, int left)
        {
            if (item != null) item.ModifyTag(UsesLeftTag, t => t.Enable().SetInt(left));
        }


        public static void ConsumeOne(Carried c, ItemKind kind, GameItem item)
        {
            c.ItemsAtStart[(int)kind]--;
            ProbeLog.Line("[消耗] 双击用掉 1 件 " + kind);
            int have = Math.Max(1, item.unitCount);
            if (have > 1) { item.SetUnitCount(have - 1); return; }
            List<GameItem> stacks;
            if (c.ItemStacks.TryGetValue(kind, out stacks)) stacks.Remove(item);
            item.Destroy();
        }









        public static GameItem GivingItem;





        public static bool LaserPenCarried(GameItem item)
        {
            if (item == null || item.identifier != Abilities.LaserToyId || !OnBody(item) || BehindLock(item)) return false;
            GameInventory inv = item.parentInventory;
            for (int depth = 0; inv != null && depth < 12; depth++)
            {
                GameItem up = inv.GetParentItem();
                if (up == null) break;
                if (IsGunItem(up)) return false;
                inv = up.parentInventory;
            }
            return true;
        }


        public static bool HasLaserPen()
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (owned != null)
                foreach (GameItem it in owned) if (LaserPenCarried(it)) return true;
            return false;
        }





        public static int[] FabricPcts()
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            var pcts = new List<int>();
            if (owned != null)
                foreach (GameItem it in owned)
                {
                    if (it == null || it.identifier != Abilities.FabricId) continue;
                    int pct = LiningRepair.FabricPct(it);
                    for (int k = Math.Max(1, it.unitCount); pct > 0 && k > 0; k--) pcts.Add(pct);
                }
            pcts.Sort((a, b) => b.CompareTo(a));
            return pcts.ToArray();
        }

        public static int CountFabrics() { return FabricPcts().Length; }





        public static void ConsumeFabric()
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            GameItem it = null;
            if (owned != null)
            {
                int best = 0;
                foreach (GameItem x in owned)
                {
                    if (x == null || x.identifier != Abilities.FabricId) continue;
                    int pct = LiningRepair.FabricPct(x);
                    if (pct > best) { best = pct; it = x; }
                }
                if (it != null)
                {
                    int have = Math.Max(1, it.unitCount);
                    if (have > 1) it.SetUnitCount(have - 1);
                    else it.Destroy();
                    ProbeLog.Line("[修衬垫] 战斗中修衬垫，当场扣掉一份韧棉织物（uniqueId " + it.uniqueId + "，剩 " + best + "%，原有 " + have + " 份）");
                    return;
                }
            }
            ProbeLog.Line("!! [修衬垫] 战斗中修衬垫，背包、口袋、地面上找不到还有耐久的韧棉织物，没有扣到物品");
        }





        public static int[] CountKeyCards()
        {
            var n = new int[KeyCards.Slots];
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (owned != null)
                foreach (GameItem it in owned)
                {
                    if (it == null) continue;
                    if (it.identifier == HackedCardId) { AddHackedCharges(it, n); continue; }
                    int k = KeyCards.IndexOf(it.identifier);
                    if (k >= 0) n[k] += Math.Max(1, it.unitCount);
                }
            return n;
        }



        private const string HackedCardId = "hacked_blank_keycard";
        private static readonly string[] HackedLockIds = { "LOCK_ID_COMMAND", "LOCK_ID_SEC", "LOCK_ID_MED", "LOCK_ID_ENG", "LOCK_ID_SER" };

        private static void AddHackedCharges(GameItem it, int[] n)
        {
            for (int c = 0; c < KeyCards.Count; c++)
                n[KeyCards.HackedBase + c] += Math.Max(0, HackedKeycardHelper.GetCharges(it, HackedLockIds[c]));
        }

        private static bool SpendHackedCharge(GameItem it, int card)
        {
            string lockId = HackedLockIds[card - KeyCards.HackedBase];
            int have = HackedKeycardHelper.GetCharges(it, lockId);
            if (have <= 0) return false;
            HackedKeycardHelper.AddCharges(it, lockId, -1);
            it.Validate();
            ProbeLog.Line("[刷卡] 破解卡扣一次 " + lockId + "（uniqueId " + it.uniqueId + "，原有 " + have + " 次，剩 " + HackedKeycardHelper.GetCharges(it, lockId) + " 次）");
            return true;
        }


        public static void ConsumeKeyCard(int card)
        {
            bool hacked = KeyCards.IsHacked(card);
            if (card < 0 || card >= KeyCards.Slots || (!hacked && KeyCards.Ids[card] == null)) return;
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (hacked)
            {
                if (owned != null)
                    foreach (GameItem it in owned)
                        if (it != null && it.identifier == HackedCardId && SpendHackedCharge(it, card)) return;
                ProbeLog.Line("!! [刷卡] 背包、口袋、地面上找不到还有次数的破解卡（下标 " + card + "），没有扣到次数");
                return;
            }
            if (owned != null)
                foreach (GameItem it in owned)
                {
                    if (it == null || it.identifier != KeyCards.Ids[card]) continue;
                    int have = Math.Max(1, it.unitCount);
                    if (have > 1) it.SetUnitCount(have - 1);
                    else it.Destroy();
                    ProbeLog.Line("[刷卡] 当场扣掉一张 " + KeyCards.Ids[card] + "（uniqueId " + it.uniqueId + "，原有 " + have + " 张）");
                    return;
                }
            ProbeLog.Line("!! [刷卡] 背包、口袋、地面上找不到 " + KeyCards.Ids[card] + "，没有扣到物品");
        }

        public static void ConsumeGiven(Carried c, ItemKind kind)
        {
            List<GameItem> stacks;
            if (c == null || !c.ItemStacks.TryGetValue(kind, out stacks)) { ProbeLog.Line("[消耗] 给出 1 件 " + kind + "，没有登记的物品"); return; }
            List<GameItem> owned = CarriedOwned();
            int pick =GivingItem != null ? stacks.IndexOf(GivingItem) : -1;
            GivingItem = null;
            for (int j = -1; j < stacks.Count; j++)
            {
                int i = j < 0 ? pick : j;
                if (i < 0 || (j >= 0 && j == pick)) continue;
                GameItem item = stacks[i];
                if (item == null || (owned != null && !owned.Contains(item) && !GearWindow.Items().Contains(item))) continue;
                int have = Math.Max(1, item.unitCount);
                if (have > 1) item.SetUnitCount(have - 1);
                else { stacks.RemoveAt(i); item.Destroy(); }
                c.ItemsAtStart[(int)kind]--;
                ProbeLog.Line("[消耗] 给出 1 件 " + kind + "，当场扣掉 " + item.identifier + "（uniqueId " + item.uniqueId + "，原有 " + have + " 份）");
                return;
            }
            ProbeLog.Line("[消耗] 给出 1 件 " + kind + "，登记的都不在地面、背包、口袋里，没有扣到物品（一趟结束时照旧按数量扣）");
        }








        public static int LoadMagazines(Carried c)
        {
            if (c == null) return 0;
            int used = 0;
            for (int i = 0; i < c.Options.Count; i++)
            {
                HandOption o = c.Options[i];
                if (o.Held == null || o.Held.Weapon == null || !o.Held.Weapon.IsGun || o.Item == null) continue;
                if (i != c.Left && i != c.Right)
                {

                    if (!o.Held.Weapon.Cell) o.Held.Loaded = 0;
                    ProbeLog.Line("[装备] " + o.Name + " 不在手上，" + (o.Held.Weapon.Cell ? "能量枪弹匣按枪里的电池算（" + o.Held.Loaded + "/" + o.Held.Cap + " 发）" : "弹匣空着出发，不扣子弹"));
                    continue;
                }

                if (o.Held.Weapon.Cell)
                {
                    ProbeLog.Line("[装备] " + o.Name + " 是能量枪：弹匣按枪里的能量电池算（" + o.Held.Loaded + "/" + o.Held.Cap + " 发），出发时不扣备用电池");
                    continue;
                }
                int key = AmmoKeys.Key(o.Held.Weapon.Caliber, o.Held.Rounds);
                int have;
                c.Loadout.Ammo.TryGetValue(key, out have);
                if (have > 0)
                {
                    o.Held.Loaded = 0;
                    int put = Reloading.Load(o.Held, o.Held.Rounds, have, true);
                    c.Loadout.Ammo[key] = have - put;
                    ConsumeAmmo(c, key, put);
                    used++;
                    ProbeLog.Line("[装备] " + o.Name + " 出发时装上一匣 " + o.Held.Loaded + "/" + o.Held.Weapon.Magazine + " 发（扣 " + put + " 发" + AmmoLabel(key) + "，剩 " + (have - put) + " 发）");
                }
                else
                {
                    o.Held.Loaded = 0;
                    ProbeLog.Line("[装备] " + o.Name + " 没带" + AmmoLabel(key) + "，弹匣空着出发");
                }
            }
            return used;
        }





        public static GameItem TakeStolen(Carried c, ItemKind kind, out GameItem from) { return TakeStolenCore(c, kind, out from); }


        public static bool HasOnBody(Carried c, ItemKind kind)
        {
            List<GameItem> stacks;
            if (c == null || !c.ItemStacks.TryGetValue(kind, out stacks)) return false;
            List<GameItem> owned = CarriedOwned();
            foreach (GameItem item in stacks)
                if (item != null && OnBody(item) && (owned == null || owned.Contains(item) || GearWindow.Items().Contains(item))) return true;
            return false;
        }

        private static GameItem TakeStolenCore(Carried c, ItemKind kind, out GameItem from)
        {
            from = null;
            List<GameItem> stacks;
            if (c == null || !c.ItemStacks.TryGetValue(kind, out stacks)) { ProbeLog.Line("!! [偷窃] 偷走 1 件 " + kind + "，没有登记的物品"); return null; }
            List<GameItem> owned = CarriedOwned();
            for (int i = 0; i < stacks.Count; i++)
            {
                GameItem item = stacks[i];
                if (item == null || (owned != null && !owned.Contains(item) && !GearWindow.Items().Contains(item)) || !OnBody(item)) continue;
                GameItem taken = item;
                if (Math.Max(1, item.unitCount) > 1)
                {
                    taken = item.GetSplitItem(1);
                    if (taken == null) { ProbeLog.Line("!! [偷窃] " + item.identifier + " 拆不出一份"); return null; }
                    stacks.Remove(taken);
                }
                else
                {
                    ProbeLog.Try("关上被偷那件的内容窗口", () => item.CloseContentWindow(true));
                    stacks.RemoveAt(i);
                    if (item.parentInventory != null && (!item.parentInventory.Expel(item) || item.parentInventory != null))
                    {
                        stacks.Insert(i, item);
                        ProbeLog.Line("!! [偷窃] " + item.identifier + " 从格子里拿不出来");
                        return null;
                    }
                }
                from = item;
                c.ItemsAtStart[(int)kind]--;
                ProbeLog.Line("[消耗] 被偷走 1 件 " + kind + "：" + item.identifier + "（uniqueId " + item.uniqueId + "）");
                return taken;
            }
            ProbeLog.Line("!! [偷窃] 偷走 1 件 " + kind + "，登记的都不在地面、背包、口袋里");
            return null;
        }






        private static int NextAmmoAt(Carried c, int key, bool log)
        {
            List<GameItem> stacks;
            if (c == null || !c.AmmoStacks.TryGetValue(key, out stacks)) return -1;
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            for (int i = 0; i < stacks.Count; i++)
            {
                GameItem item = stacks[i];
                if (item == null) continue;
                if (owned != null && !owned.Contains(item))
                {
                    if (log) ProbeLog.Line("[消耗] 备弹 " + AmmoLabel(key) + " 登记的 " + item.identifier + "（uniqueId " + item.uniqueId + "）不在地面、背包、口袋里，跳过");
                    continue;
                }
                return i;
            }
            return -1;
        }





        internal static bool RoundsLeft(GameItem item, out int left, out int max)
        {
            left = 0; max = 0;
            if (item == null || !item.IsTag("USE_COUNT_ITEM_TAG")) return false;
            max = Tag(item, "MAX_USE_COUNT_INT");
            left = Tag(item, "CURRENT_USE_COUNT_INT");
            return max > 0;
        }
    }
}
