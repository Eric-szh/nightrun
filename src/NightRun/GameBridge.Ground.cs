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
            int put = AcceptOnGround(item, context);
            if (put < full) GraphUtils.DestroyIfUnplaced(item, context);
            return put;
        }


        private static int AcceptOnGround(GameItem item, string context)
        {
            int full = Math.Max(1, item.unitCount);

            LiningArt.ApplyLogged(item, "放到地面（" + context + "）");
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || store.afterhourInventory == null) { ModHelper.MoveItemToAfterhours(item); return full; }
            int left = GraphUtils.TryAcceptAll(store.afterhourInventory, item, -1);
            return left <= 0 ? full : Math.Max(0, full - left);
        }





        public static List<GameItem> DropKeeping(GameItem item, string context, out int put, out GameItem rest)
        {
            var before = new HashSet<GameItem>(ItemPlaces.GroundTops());
            int full = Math.Max(1, item.unitCount);
            put = AcceptOnGround(item, context);
            rest = put < full ? item : null;
            return ItemPlaces.GroundTops().FindAll(it => it != null && !before.Contains(it));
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
            AmmoDef d = AmmoDefs.Stock(caliber, AmmoKind.Standard);
            return d != null ? d.Id : ForeignAmmoOf(caliber);
        }




        public static void ForgetWater(Carried c, GameItem item) { ForgetBottle(c, ItemKind.Water, item); }


        public static void ForgetBottle(Carried c, ItemKind kind, GameItem item) { if (c != null) c.Book.Drained(item, kind); }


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


        public static int StackUses(GameItem item, ItemKind kind, RulesConfig cfg)
        {
            return UsesLeft(item, kind, cfg) + (Math.Max(1, item.unitCount) - 1) * ItemKinds.Uses(kind, cfg);
        }


        public static void SetUsesLeft(GameItem item, int left)
        {
            if (item == null) return;
            item.ModifyTag(UsesLeftTag, t => t.Enable().SetInt(left));
            RefreshUsesValue(item);
        }


        private const string FullPriceTag = "nightrun.full_price";


        public static long FullPrice(GameItem item)
        {
            return item.IsTag(FullPriceTag) ? item.GetTagReadonly(FullPriceTag).GetInt() : item.unitValue;
        }





        public static void RefreshUsesValue(GameItem item)
        {
            if (item == null || !item.IsTag(UsesLeftTag)) return;
            ItemKind kind;
            if (!MedKindOf(item.identifier, out kind)) return;
            RulesConfig cfg = RunSession.Config;
            int uses = ItemKinds.Uses(kind, cfg);
            long full = FullPrice(item);
            item.ModifyTag(FullPriceTag, t => t.Enable().SetInt((int)full));
            int count = Math.Max(1, item.unitCount);
            long value = (long)Math.Round((double)full * StackUses(item, kind, cfg) / (uses * count), MidpointRounding.AwayFromZero);
            if (item.unitValue == value) return;
            ProbeLog.Line("[几次价] " + item.identifier + "（" + item.uniqueId + "）还剩 " + UsesLeft(item, kind, cfg) + "/" + uses + " 次，价 " + item.unitValue + " → " + value);
            item.unitValue = value;
        }


        public static void ConsumeOne(Carried c, ItemKind kind, GameItem item)
        {
            GameItem from;
            c.Book.SpendOne(kind, item, SpendRules.Used, out from);
        }


        public static void ConsumeInto(Carried c, ItemKind kind, GameItem item, string leftId)
        {
            GameInventory inv = item != null ? item.parentInventory : null;
            GameItem rest = null;

            ProbeLog.Try("生成剩下的 " + leftId, () =>
            {
                rest = ModHelper.SpawnItem(leftId);
                if (rest == null) { ProbeLog.Line("[装备] " + leftId + " 生成失败"); return; }
                RunSession.LootLeft(item, rest);
                CopyHeat(item, rest);
            });
            ConsumeOne(c, kind, item);
            if (rest == null) return;
            ProbeLog.Try("换成剩下的 " + leftId, () =>
            {
                int left = inv != null ? GraphUtils.TryAcceptAll(inv, rest, -1) : 1;
                string where = left <= 0 ? "原来的物品栏" : PlaceOnGround(rest) ? "地面" : "（放不下，照原版销毁）";
                ProbeLog.Line("[装备] 用掉 " + kind + "，换成 " + leftId + "，放在" + where);
            });
        }









        public static GameItem GivingItem;





        public static bool LaserPenCarried(GameItem item)
        {
            return item != null && item.identifier == Abilities.LaserToyId && ItemPlaces.Is(PlaceRules.LaserUse, item);
        }


        public static bool HasLaserPen()
        {
            return ItemPlaces.Ask(PlaceRules.LaserPens).First(it => it.identifier == Abilities.LaserToyId) != null;
        }





        public static int[] FabricPcts()
        {
            var pcts = new List<int>();
            foreach (GameItem it in ItemPlaces.Ask(PlaceRules.Fabric).List(x => x.identifier == Abilities.FabricId))
            {
                int pct = LiningRepair.FabricPct(it);
                for (int k = Math.Max(1, it.unitCount); pct > 0 && k > 0; k--) pcts.Add(pct);
            }
            pcts.Sort((a, b) => b.CompareTo(a));
            return pcts.ToArray();
        }

        public static int CountFabrics() { return FabricPcts().Length; }





        public static void ConsumeFabric()
        {
            GameItem it = null;
            int best = 0;
            foreach (GameItem x in ItemPlaces.Ask(PlaceRules.Fabric).List(x => x.identifier == Abilities.FabricId))
            {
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
            ProbeLog.Line("!! [修衬垫] 战斗中修衬垫，背包、口袋、地面上找不到还有耐久的韧棉织物，没有扣到物品");
        }





        public static int[] CountKeyCards()
        {
            var n = new int[KeyCards.Slots];
            foreach (GameItem it in ItemPlaces.List(PlaceRules.KeyCard))
            {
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
            string id = hacked ? HackedCardId : KeyCards.Ids[card];
            List<GameItem> cards = ItemPlaces.Ask(PlaceRules.KeyCard).List(x => x.identifier == id);
            if (hacked)
            {
                foreach (GameItem it in cards) if (SpendHackedCharge(it, card)) return;
                ProbeLog.Line("!! [刷卡] 背包、口袋、地面上找不到还有次数的破解卡（下标 " + card + "），没有扣到次数");
                return;
            }
            foreach (GameItem it in cards)
            {
                int have = Math.Max(1, it.unitCount);
                if (have > 1) it.SetUnitCount(have - 1);
                else it.Destroy();
                ProbeLog.Line("[刷卡] 当场扣掉一张 " + id + "（uniqueId " + it.uniqueId + "，原有 " + have + " 张）");
                return;
            }
            ProbeLog.Line("!! [刷卡] 背包、口袋、地面上找不到 " + id + "，没有扣到物品");
        }

        public static void ConsumeGiven(Carried c, ItemKind kind)
        {
            if (c == null || !c.Book.Knows(kind)) { ProbeLog.Line("[消耗] 给出 1 件 " + kind + "，没有登记的物品"); return; }
            GameItem picked = GivingItem, from;
            GivingItem = null;
            c.Book.SpendOne(kind, picked, SpendRules.Given, out from);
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
                    c.Book.FilledAtDoor(key, put);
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





        public static GameItem TakeStolen(Carried c, ItemKind kind, out GameItem from)
        {
            from = null;
            if (c != null && c.Book.Knows(kind)) return c.Book.SpendOne(kind, null, SpendRules.Stolen, out from);
            ProbeLog.Line("!! [偷窃] 偷走 1 件 " + kind + "，没有登记的物品");
            return null;
        }


        public static bool HasOnBody(Carried c, ItemKind kind) { return c != null && c.Book.Any(kind, PlaceRules.Stealable); }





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
