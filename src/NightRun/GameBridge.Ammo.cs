using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{








    internal static partial class GameBridge
    {

        internal const string RoundsPerItemTag = "nightrun.rounds_per_item";





        internal static int PerItemOf(GameItem item)
        {
            if (item == null) return PerOfCaliber(0);
            if (item.IsTag(RoundsPerItemTag))
            {
                int v = Tag(item, RoundsPerItemTag);
                if (v >= 1 && v <= 999) return v;
            }
            int key;
            if (AmmoKeyOf(item, out key)) return PerOfCaliber(AmmoKeys.Caliber(key));
            return PerOfCaliber(item.IsTag("GUN_CALIBER_TAG") ? Tag(item, "GUN_CALIBER_TAG") : 0);
        }


        internal static int PerOfKey(int key) { return PerOfCaliber(AmmoKeys.Caliber(key)); }





        internal static int PerOfCaliber(int cal)
        {
            RulesConfig cfg = RunSession.Config ?? DefaultCfg;
            int asCal;
            if (cal > 0 && !Calibers.IsBuiltin(cal) && _declaredAs.TryGetValue(cal, out asCal)) cal = asCal;
            return Calibers.RoundsPerItem(cal, cfg);
        }

        private static readonly RulesConfig DefaultCfg = new RulesConfig();


        internal static int AmmoRounds(GameItem item) { return item == null ? 0 : AmmoRounds(item, item.unitCount); }


        internal static int AmmoRounds(GameItem item, int units)
        {
            if (item == null) return 0;
            int left, max;
            if (RoundsLeft(item, out left, out max)) return ScaledRounds(item, left, max);
            return Math.Max(1, units) * PerItemOf(item);
        }







        internal const string ExactRoundsTag = "nightrun.ammo_rounds";
        internal const string ExactCurTag = "nightrun.ammo_rounds_cur";





        internal static int ScaledRounds(GameItem item, int left, int max)
        {
            int per = PerItemOf(item);
            if (left <= 0 || max <= 0) return 0;
            if (left > max) left = max;
            if (max == per) return left;
            if (item != null && item.IsTag(ExactRoundsTag) && item.IsTag(ExactCurTag) && Tag(item, ExactCurTag) == left)
            {
                int exact = Tag(item, ExactRoundsTag);
                if (exact > 0 && exact <= per) return exact;
            }
            return Math.Max(1, (int)((long)left * per / max));
        }





        private static void WriteRounds(GameItem item, int max, int rounds)
        {
            int per = PerItemOf(item);
            if (max == per) { UseCountHelper.SetCurrentUseCount(item, rounds); return; }
            int cur = (int)(((long)rounds * max + per - 1) / per);
            if (cur < 1) cur = 1;
            if (cur > max) cur = max;
            UseCountHelper.SetCurrentUseCount(item, cur);
            int exact = rounds, now = Tag(item, "CURRENT_USE_COUNT_INT");
            item.ModifyTag(ExactRoundsTag, t => t.Enable().SetInt(exact));
            item.ModifyTag(ExactCurTag, t => t.Enable().SetInt(now));
        }





        internal static void SetAmmoRounds(GameItem item, int n)
        {
            if (item == null || n < 1) return;
            int left, max, per = PerItemOf(item);
            if (!RoundsLeft(item, out left, out max))
            {
                if (n >= per) return;
                UseCountHelper.InitUseCountItem(item, per, false, true, false, 0, 0);
                max = per;
            }
            WriteRounds(item, max, Math.Min(n, per));
        }


        internal static void ForgetAmmoStack(Carried c, GameItem item) { if (c != null) c.Book.Poured(item); }


        internal static void SetUseCountRaw(GameItem item, int left)
        {
            UseCountHelper.SetCurrentUseCount(item, left);
            if (item.IsTag(ExactCurTag)) item.ModifyTag(ExactCurTag, t => t.Enable().SetInt(-1));
        }







        public static void ConsumeAmmo(Carried c, int key, int rounds) { if (c != null) c.Book.SpendRounds(key, rounds); }









        internal static bool TakeRoundsOff(GameItem item, int rounds, int key)
        {
            int left, max, have = AmmoRounds(item), units = Math.Max(1, item.unitCount), per = PerItemOf(item);
            if (RoundsLeft(item, out left, out max)) { WriteRounds(item, max, have - rounds); return false; }
            if (units <= 1)
            {
                UseCountHelper.InitUseCountItem(item, per, false, true, false, 0, 0);
                UseCountHelper.SetCurrentUseCount(item, have - rounds);
                return false;
            }
            int whole = Math.Min(units, (rounds + per - 1) / per);
            if (whole < units) item.SetUnitCount(units - whole);
            ProbeLog.Line("[消耗] " + AmmoLabel(key) + " 的一叠 " + item.identifier + "（uniqueId " + item.uniqueId + "）×" + units + " 不按发计数：扣掉 " + whole
                + " 件，零头 " + (whole * per - rounds) + " 发作废");
            return whole >= units;
        }







        internal static int RefundRounds(Carried c, int key, int rounds, string gun, Dictionary<string, int> tally = null)
        {
            if (c == null || rounds <= 0) return 0;
            int asked = rounds, lost = 0;
            rounds = TopUpRounds(c, key, rounds, "[退还] " + gun, tally);
            string id = RoundsIdFor(c, key);
            while (rounds > 0)
            {
                int put;
                GameItem item = SpawnRounds(id, rounds, out put);
                if (item == null) { ProbeLog.Line("!! [退还] " + gun + " 弹匣里剩的 " + rounds + " 发" + AmmoLabel(key) + " 没退成：生成不了子弹（id " + (id ?? "找不到") + "）"); break; }
                rounds -= put;
                string name = HomeReturn.NameOf(item), where;


                GameItem packed = null;
                HomeReturn.FirstTry inPack = (out string w) =>
                {
                    w = null;
                    GameItem pack = EmporiumEntry.Instance != null && EmporiumEntry.Instance.afterhourPocketSlotInvBackpack != null ? EmporiumEntry.Instance.afterhourPocketSlotInvBackpack.childItem : null;
                    if (pack == null) return false;
                    try { GraphUtils.TryAcceptAll(pack, item, -1); }
                    catch (Exception e) { ProbeLog.Line("!! [退还] 放进背包出错：" + e.GetType().Name + ": " + e.Message); }
                    if (item.parentInventory == null && item.unitCount > 0) return false;
                    packed = pack;
                    w = pack.identifier;
                    return true;
                };
                HomeKind kind = HomeReturn.Send(HomeRoutes.Refund, item, it => it.parentInventory == null, out where, inPack);
                if (kind == HomeKind.Lost)
                {
                    lost += put;
                    GraphUtils.DestroyIfUnplaced(item, "nightrun.refund");
                    ProbeLog.Line("!! [退还] " + gun + " 弹匣里剩的 " + put + " 发" + AmmoLabel(key) + " 没退成：背包、店里、临时储藏区都放不下，留在弹匣里");
                    continue;
                }
                Tally(tally, name, put);
                if (packed != null)
                {
                    ProbeLog.Line("[退还] " + gun + " 弹匣里剩的 " + put + " 发" + AmmoLabel(key) + " 生成一件 " + id + " 放进背包 " + packed.identifier + "，跟背包回店");
                    continue;
                }
                ProbeLog.Line("[退还] " + gun + " 弹匣里剩的 " + put + " 发" + AmmoLabel(key) + " 生成一件 " + id + "（" + AmmoRounds(item) + " 发）送回店里：" + kind + " " + where);
            }
            return asked - rounds - lost;
        }






        public static string ReturnRounds(Carried c, int key, int rounds, Action<int, int> drop)
        {
            if (c == null || rounds <= 0) return null;
            int topped = rounds - TopUpRounds(c, key, rounds, "[换弹] 换下来的", null);
            rounds -= topped;
            c.Book.GiveBackRounds(key, topped, null);
            string id = RoundsIdFor(c, key), note = null;
            while (rounds > 0)
            {
                int put;
                GameItem item = SpawnRounds(id, rounds, out put);
                if (item == null)
                {
                    ProbeLog.Line("!! [换弹] 换下来的 " + rounds + " 发" + AmmoLabel(key) + " 没放回：生成不了子弹（id " + (id ?? "找不到") + "）");
                    if (drop != null) drop(key, rounds);
                    break;
                }
                rounds -= put;
                BodySpot spot = PutOnBody(item);
                string where = spot != BodySpot.None ? BodyName(spot) : null;
                if (where == null)
                {
                    if (PutOnGround(item, "nightrun.ammo") > 0) { where = "地面"; note = Loc.T("nightrun.log.rounds_grounded"); }
                    else
                    {
                        string at;
                        int want = put;
                        bool sent = false;
                        item = SpawnRounds(id, want, out put);
                        if (item != null)
                        {
                            sent = HomeReturn.Send(HomeRoutes.SwapRounds, item, it => it.parentInventory == null, out at) != HomeKind.Lost;
                            if (!sent) GraphUtils.DestroyIfUnplaced(item, "nightrun.ammo");
                        }
                        if (drop != null) drop(key, want);
                        ProbeLog.Line("!! [换弹] 换下来的 " + want + " 发" + AmmoLabel(key) + " 身上、地面都放不下，" + (sent ? "送回店里" : "店里也没放成，没了"));
                        continue;
                    }
                }
                c.Book.GiveBackRounds(key, put, item);
                ProbeLog.Line("[换弹] 换下来的 " + put + " 发" + AmmoLabel(key) + " 生成一件 " + id + " 放到" + where);
            }
            return note;
        }


        private static int TopUpRounds(Carried c, int key, int rounds, string what, Dictionary<string, int> tally)
        {
            return c.Book.TopUp(key, rounds, (item, want) =>
            {
                int max, have, add = RoomIn(item, want, out have, out max);
                if (add <= 0) return 0;
                WriteRounds(item, max, have + add);
                Tally(tally, HomeReturn.NameOf(item), add);
                ProbeLog.Line(what + " " + add + " 发" + AmmoLabel(key) + " 补回 " + item.identifier + "（uniqueId " + item.uniqueId + "）：" + have + " → " + AmmoRounds(item) + " 发");
                return add;
            });
        }


        private static int RoomIn(GameItem item, int want, out int have, out int max)
        {
            int left, per = PerItemOf(item);
            have = AmmoRounds(item);
            return !RoundsLeft(item, out left, out max) || have <= 0 || have >= per ? 0 : Math.Min(per - have, want);
        }





        internal static int RefundItems(Carried c, int key, IEnumerable<int> mags, int per)
        {
            var added = new Dictionary<GameItem, int>();
            int items = 0, have, max;
            foreach (int rounds in mags)
            {
                int rest = c.Book.TopUp(key, rounds, (item, want) =>
                {
                    int had;
                    added.TryGetValue(item, out had);
                    int add = Math.Min(want, RoomIn(item, int.MaxValue, out have, out max) - had);
                    if (add <= 0) return 0;
                    added[item] = had + add;
                    return add;
                });
                items += (rest + per - 1) / per;
            }
            return items;
        }


        private static string RoundsIdFor(Carried c, int key)
        {
            string id;
            if (c.Book.AmmoIds.TryGetValue(key, out id) && !string.IsNullOrEmpty(id)) return id;
            return AmmoKeys.Kind(key) == AmmoKind.Standard ? AmmoIdOf(AmmoKeys.Caliber(key)) : IdOfKey(key);
        }


        private static GameItem SpawnRounds(string id, int rounds, out int put)
        {
            put = 0;
            id = Fallback101(id);
            GameItem item = id != null ? ModHelper.SpawnItem(id) : null;
            if (item == null) return null;
            int per = PerItemOf(item), left, max;
            put = Math.Min(per, rounds);
            if (RoundsLeft(item, out left, out max)) { if (put < per) WriteRounds(item, max, put); }
            else if (put < per)
            {
                UseCountHelper.InitUseCountItem(item, per, false, true, false, 0, 0);
                UseCountHelper.SetCurrentUseCount(item, put);
            }
            return item;
        }


        private static void Tally(Dictionary<string, int> tally, string name, int n)
        {
            if (tally == null || string.IsNullOrEmpty(name) || n <= 0) return;
            int had;
            tally.TryGetValue(name, out had);
            tally[name] = had + n;
        }


        private static string IdOfKey(int key)
        {
            AmmoDef d = AmmoDefs.Stock(AmmoKeys.Caliber(key), AmmoKeys.Kind(key));
            return d != null ? d.Id : null;
        }
    }
}
