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


        internal static void ForgetAmmoStack(Carried c, GameItem item)
        {
            if (c == null || item == null) return;
            foreach (KeyValuePair<int, List<GameItem>> kv in c.AmmoStacks)
                if (kv.Value.Remove(item)) return;
        }


        internal static void SetUseCountRaw(GameItem item, int left)
        {
            UseCountHelper.SetCurrentUseCount(item, left);
            if (item.IsTag(ExactCurTag)) item.ModifyTag(ExactCurTag, t => t.Enable().SetInt(-1));
        }







        public static void ConsumeAmmo(Carried c, int key, int rounds)
        {
            int start;
            if (c == null || rounds <= 0 || !c.AmmoAtStart.TryGetValue(key, out start) || start <= 0) return;
            int took = TakeRounds(c, key, Math.Min(rounds, start), true, "换弹用掉");
            c.AmmoAtStart[key] = Math.Max(0, start - took);
            if (took < rounds) ProbeLog.Line("[消耗] 换弹用掉 " + rounds + " 发" + AmmoLabel(key) + "，只扣到 " + took + " 发（登记的弹药不够或不在地面、背包、口袋里）");
        }











        private static int TakeRounds(Carried c, int key, int rounds, bool ownedOnly, string what)
        {
            List<GameItem> stacks;
            if (c == null || rounds <= 0 || !c.AmmoStacks.TryGetValue(key, out stacks)) return 0;
            int asked = rounds, j = 0;
            while (rounds > 0)
            {
                int i;
                if (ownedOnly) i = NextAmmoAt(c, key, true);
                else
                {
                    while (j < stacks.Count && stacks[j] == null) j++;
                    i = j < stacks.Count ? j : -1;
                }
                if (i < 0) break;
                GameItem item = stacks[i];
                if (item != null && !string.IsNullOrEmpty(item.identifier)) c.AmmoIds[key] = item.identifier;
                int have = AmmoRounds(item);
                if (have <= 0)
                {

                    stacks.RemoveAt(i);
                    ProbeLog.Line("[消耗] " + AmmoLabel(key) + " 登记的 " + item.identifier + "（uniqueId " + item.uniqueId + "）一发不剩，不再算备弹");
                    continue;
                }
                if (have <= rounds)
                {
                    stacks.RemoveAt(i);
                    item.Destroy();
                    rounds -= have;
                    ProbeLog.Line("[消耗] " + what + " " + have + " 发" + AmmoLabel(key) + "，扣在 uniqueId " + item.uniqueId + "，整件用完，已销毁");
                    continue;
                }
                int left, max;
                if (RoundsLeft(item, out left, out max))
                {
                    WriteRounds(item, max, have - rounds);
                }
                else if (Math.Max(1, item.unitCount) > 1)
                {
                    int per = PerItemOf(item), units = Math.Max(1, item.unitCount), whole = Math.Min(units, (rounds + per - 1) / per);
                    if (whole >= units) { stacks.RemoveAt(i); item.Destroy(); }
                    else item.SetUnitCount(units - whole);
                    ProbeLog.Line("[消耗] " + AmmoLabel(key) + " 的一叠 " + item.identifier + "（uniqueId " + item.uniqueId + "）×" + units + " 不按发计数：扣掉 " + whole
                        + " 件，零头 " + (whole * per - rounds) + " 发作废");
                }
                else
                {
                    UseCountHelper.InitUseCountItem(item, PerItemOf(item), false, true, false, 0, 0);
                    UseCountHelper.SetCurrentUseCount(item, have - rounds);
                }
                ProbeLog.Line("[消耗] " + what + " " + rounds + " 发" + AmmoLabel(key) + "，扣在 uniqueId " + item.uniqueId + "，剩 " + AmmoRounds(item) + " 发");
                rounds = 0;
            }
            if (rounds > 0 && ownedOnly) ProbeLog.Line("[消耗] " + AmmoLabel(key) + " 还差 " + rounds + " 发没扣到：登记的弹药都不在地面、背包、口袋里");
            return asked - rounds;
        }







        internal static int RefundRounds(Carried c, int key, int rounds, string gun, Dictionary<string, int> tally = null)
        {
            if (c == null || rounds <= 0) return 0;
            int asked = rounds;
            rounds = TopUpRounds(c, key, rounds, "[退还] " + gun, tally);
            string id = RoundsIdFor(c, key);
            while (rounds > 0)
            {
                int put;
                GameItem item = SpawnRounds(id, rounds, out put);
                if (item == null) { ProbeLog.Line("!! [退还] " + gun + " 弹匣里剩的 " + rounds + " 发" + AmmoLabel(key) + " 没退成：生成不了子弹（id " + (id ?? "找不到") + "）"); break; }
                rounds -= put;
                string name = HomeReturn.NameOf(item), where;


                GameItem pack = EmporiumEntry.Instance != null && EmporiumEntry.Instance.afterhourPocketSlotInvBackpack != null ? EmporiumEntry.Instance.afterhourPocketSlotInvBackpack.childItem : null;
                if (pack != null)
                {
                    try { GraphUtils.TryAcceptAll(pack, item, -1); }
                    catch (Exception e) { ProbeLog.Line("!! [退还] 放进背包出错：" + e.GetType().Name + ": " + e.Message); }
                    if (item.parentInventory != null || item.unitCount <= 0)
                    {
                        Tally(tally, name, put);
                        ProbeLog.Line("[退还] " + gun + " 弹匣里剩的 " + put + " 发" + AmmoLabel(key) + " 生成一件 " + id + " 放进背包 " + pack.identifier + "，跟背包回店");
                        continue;
                    }
                }
                HomeReturn.Kind kind = HomeReturn.SendToStore(item, it => it.parentInventory == null, true, out where);
                if (kind == HomeReturn.Kind.Lost) GraphUtils.DestroyIfUnplaced(item, "nightrun.refund");
                else { HomeReturn.NoteName(name, kind, where); Tally(tally, name, put); }
                ProbeLog.Line("[退还] " + gun + " 弹匣里剩的 " + put + " 发" + AmmoLabel(key) + " 生成一件 " + id + "（" + AmmoRounds(item) + " 发）送回店里：" + kind + " " + where);
            }
            return asked - rounds;
        }






        public static string ReturnRounds(Carried c, int key, int rounds, Action<int, int> drop)
        {
            if (c == null || rounds <= 0) return null;
            int had;
            int topped = rounds - TopUpRounds(c, key, rounds, "[换弹] 换下来的", null);
            rounds -= topped;
            c.AmmoAtStart.TryGetValue(key, out had);
            c.AmmoAtStart[key] = had + topped;
            string id = RoundsIdFor(c, key), note = null;
            EmporiumEntry e = EmporiumEntry.Instance;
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
                string where = null;
                GameItem pack = e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
                if (pack != null && GraphUtils.TryAcceptAll(pack, item, -1) <= 0) where = "背包";
                if (where == null && e != null)
                    foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                        if (pocket != null && pocket.childItem == null) { pocket.TryAcceptAll(item); if (pocket.childItem == item) { where = "口袋"; break; } }
                if (where == null)
                {
                    if (PutOnGround(item, "nightrun.ammo") > 0) { where = "地面"; note = Loc.T("nightrun.log.rounds_grounded"); }
                    else
                    {
                        string at;
                        item = SpawnRounds(id, put, out put);
                        if (item != null)
                        {
                            HomeReturn.Kind kind = HomeReturn.SendToStore(item, it => it.parentInventory == null, true, out at);
                            if (kind == HomeReturn.Kind.Lost) GraphUtils.DestroyIfUnplaced(item, "nightrun.ammo");
                            else HomeReturn.NoteName(HomeReturn.NameOf(item), kind, at);
                        }
                        if (drop != null) drop(key, put);
                        ProbeLog.Line("!! [换弹] 换下来的 " + put + " 发" + AmmoLabel(key) + " 身上、地面都放不下，送回店里");
                        continue;
                    }
                }
                c.AmmoAtStart.TryGetValue(key, out had);
                c.AmmoAtStart[key] = had + put;
                Stack(c.AmmoStacks, key).Add(item);
                ProbeLog.Line("[换弹] 换下来的 " + put + " 发" + AmmoLabel(key) + " 生成一件 " + id + " 放到" + where);
            }
            return note;
        }


        private static int TopUpRounds(Carried c, int key, int rounds, string what, Dictionary<string, int> tally)
        {
            List<GameItem> stacks;
            if (!c.AmmoStacks.TryGetValue(key, out stacks)) return rounds;
            foreach (GameItem item in stacks)
            {
                if (rounds <= 0) break;
                if (item == null || Math.Max(1, item.unitCount) > 1 || !OnBody(item)) continue;
                int left, max, have = AmmoRounds(item), per = PerItemOf(item);
                if (have <= 0 || have >= per || !RoundsLeft(item, out left, out max)) continue;
                int add = Math.Min(per - have, rounds);
                WriteRounds(item, max, have + add);
                rounds -= add;
                Tally(tally, HomeReturn.NameOf(item), add);
                ProbeLog.Line(what + " " + add + " 发" + AmmoLabel(key) + " 补回 " + item.identifier + "（uniqueId " + item.uniqueId + "）：" + have + " → " + AmmoRounds(item) + " 发");
            }
            return rounds;
        }


        private static string RoundsIdFor(Carried c, int key)
        {
            string id;
            if (c.AmmoIds.TryGetValue(key, out id) && !string.IsNullOrEmpty(id)) return id;
            return AmmoKeys.Kind(key) == AmmoKind.Standard ? AmmoIdOf(AmmoKeys.Caliber(key)) : IdOfKey(key);
        }


        private static GameItem SpawnRounds(string id, int rounds, out int put)
        {
            put = 0;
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
            foreach (KeyValuePair<string, int> kv in Ammo) if (kv.Value == key) return kv.Key;
            return null;
        }
    }
}
