using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed partial class LootPlan
    {

        private const ulong ConditionSalt = 0x1A3C5E7F0D2B4F61UL, PuritySalt = 0x375A9D1C4E6B2F83UL, BossSalt = 0xB055E7A5UL, PlaceSalt = 0x7E3A91C5D2B4F608UL, CaseSalt = 0xCA5E0314UL, TurretSalt = 0x70443E7711UL, GiftSalt = 0x61F7B0C5UL;


        private int Points { get { int p = Challenge.RewardBasis(_r, _site, _c); GivenPoints(ref p); return p; } }

        partial void GivenPoints(ref int points);

        private int CountPct { get { return _trip != null ? _trip.CountPct : 100; } }






        private bool IsTargetRoom(RouteNode n)
        {
            if (n == null) return false;
            SiteDef site = Sites.ById(_site);
            LootTargetRoom where = site != null ? site.Loot.TargetRoom.Value : LootTargetRoom.Core;
            switch (where)
            {
                case LootTargetRoom.Core: return n.Vault;
                case LootTargetRoom.None: return false;
                default: throw new InvalidOperationException("保底箱放哪间，这种答法没有写：" + where);
            }
        }


        private bool CanReceive(RouteNode n, int box, LootSource s)
        {
            string[] kinds = n.Layout != null ? n.Layout.BoxKinds : null;
            if (kinds == null || box >= kinds.Length || !RoomThemes.Standing(kinds[box])) return true;
            LootRule rule = LootSources.Of(s);
            return rule.Yes(rule.Cabinet);
        }


        private List<RouteNode> Order()
        {
            var order = new List<RouteNode>();
            foreach (RouteNode n in _r.Nodes) if (!IsTargetRoom(n) && !n.Boss) order.Add(n);
            foreach (RouteNode n in _r.Nodes) if (IsTargetRoom(n)) order.Add(n);
            foreach (RouteNode n in _r.Nodes) if (n.Boss && !IsTargetRoom(n)) order.Add(n);
            return order;
        }





        private int BoxCount(RouteNode n, string row, bool marked, bool vault, Rng rng)
        {
            int count = !vault && IsBoss(n) ? _c.LootPerBossBox(row) : _c.LootPerBox(row, marked, n.Vault || n.Boss);
            return LootCountMult.Apply(Economy.LootCount(count, _alert, rng, _c), CountPct, rng);
        }

        private static bool IsBoss(RouteNode n) { return n.Boss && !n.Core; }



        private struct TablePick
        {

            public SiteLootTable Table;

            public string Row;

            public int TierPct;
        }


        private SiteLootTable TableOf(RouteNode n, string goods)
        {
            if (goods == null) return null;
            return Sites.ZoneOf(_r != null ? _r.SiteId : null, n).Table ?? SiteLoot.For(goods);
        }


        private TablePick Pick(LootSource s, RouteNode n, int gate, bool noChallenge = false)
        {
            LootRule rule = LootSources.Of(s);
            var p = new TablePick { TierPct = 100 };
            switch (rule.Table)
            {
                case LootTableOf.Site:
                    p.Table = TableOf(n, n.Goods);
                    p.Row = _site;
                    break;
                case LootTableOf.Room:
                    p.Table = n.Theme != null ? RoomThemes.Get(n.Theme).Table : TableOf(n, n.Goods ?? _site);
                    p.Row = _site;
                    break;
                case LootTableOf.Theme:
                {
                    RoomTheme th = RoomThemes.Get(n.Theme);
                    p.Table = th.Table;
                    p.Row = th.Table.Id;
                    break;
                }
                case LootTableOf.Vault:
                {
                    RoomTheme th = RoomThemes.Get(n.Theme);
                    p.Table = th.VaultTable;
                    p.Row = th.VaultTable.Id;
                    break;
                }
                case LootTableOf.Pickpocket:
                    p.Row = _r != null && SiteLoot.For(_r.SiteId) != null ? _r.SiteId : Tonight.SiteOf(TonightKind.Pickpockets);
                    p.Table = SiteLoot.For(p.Row);
                    break;
                case LootTableOf.ExitRoom:
                    p.Row = n != null && n.Goods != null ? n.Goods : _r.SiteId;
                    p.Table = SiteLoot.For(p.Row);
                    break;
                case LootTableOf.GateTheme:
                    p.Table = UpperSecurity.MissTable(gate);
                    p.Row = p.Table.Id;
                    break;
                default: throw new InvalidOperationException("掉落来源 " + s + " 不抽四档表");
            }
            if (rule.Yes(rule.Challenge) && !noChallenge) p.Table = ForRun(p.Table, Points, _c);
            if (rule.Discount == LootCell.Yes) p.TierPct = BoxLoot.RoomTierPct(n, p.Row, _c);
            return p;
        }


        private static SiteLootTable ForRun(SiteLootTable t, int points, RulesConfig c)
        {
            if (t == null || points <= 0) return t;
            return Challenge.TableFor(t, points >= c.ChallengeOddityFromPoints, c);
        }







        private void BaseBoxes(Rng rng, string backpack, int? backpackChance)
        {
            var bossRng = new Rng(rng.State ^ BossSalt);
            var condRng = new Rng(rng.State ^ ConditionSalt);
            var pureRng = new Rng(rng.State ^ PuritySalt);
            foreach (RouteNode n in Order()) RoomBoxes(n, LootSource.Box, rng);
            SiteNum pct = BackpackPct(_site);
            if (!pct.Never) Backpack(backpack, backpackChance ?? pct.Of(_c), rng);
            BossGoods(bossRng);
            Conditions(Order(), condRng);
            Purity(_r.Nodes, pureRng);
        }


        private void RoomBoxes(RouteNode n, LootSource plain, Rng rng)
        {
            n.Boxes = null;
            List<bool> marks = BoxLoot.Marks(n.Layout);
            if (marks.Count == 0) return;
            if (n.Theme != null || (n.Layout != null && n.Layout.BoxKinds != null))
            {
                ThemedBoxes(n, marks, rng);
                BoxLoot.MarkNoBoxes(n);
                return;
            }
            n.Boxes = new List<List<BoxItem>>();
            TablePick p = Pick(plain, n, 0);

            int[] bossHot = IsBoss(n) ? BoxLoot.SpreadHot(_c.BossHotItems(p.Row), marks.Count) : null;
            for (int i = 0; i < marks.Count; i++)
            {
                int count = BoxCount(n, p.Row, marks[i], false, rng);
                n.Boxes.Add(p.Table != null ? Draw(LootSources.Of(plain), p, count, _alert, _trip, marks[i] && IsTargetRoom(n), rng, _c, null, bossHot != null ? bossHot[i] : -1)
                    : plain == LootSource.Box ? OtherBox(n.Goods, count) : new List<BoxItem>());
            }
        }


        private List<BoxItem> OtherBox(string goods, int count)
        {
            var box = new List<BoxItem>();
            if (goods == null || _job.RollOther == null) return box;
            for (int i = 0; i < count; i++)
            {
                string id = _job.RollOther(goods);
                if (id != null) box.Add(new BoxItem { Id = id });
            }
            return box;
        }





        private void ThemedBoxes(RouteNode n, List<bool> marks, Rng rng)
        {
            BoxLoot.CheckKinds(n);
            RoomTheme th = RoomThemes.Get(n.Theme);
            LootRule rule = LootSources.Of(LootSource.ThemeBox);
            TablePick p = Pick(LootSource.ThemeBox, n, 0);
            string[] kinds = n.Layout.BoxKinds;
            bool target = marks.Contains(true) && IsTargetRoom(n);

            int roomHot = th.Loot.RoomHot.Of(_c), hotItems = IsBoss(n) ? _c.BossHotItems(p.Row) : !target && roomHot > 0 ? roomHot : -1;
            n.Boxes = new List<List<BoxItem>>();
            if (kinds == null)
            {
                int[] hot = hotItems >= 0 ? BoxLoot.SpreadHot(hotItems, marks.Count) : null;
                for (int i = 0; i < marks.Count; i++)
                {
                    int count = BoxCount(n, p.Row, marks[i], false, rng);
                    n.Boxes.Add(Draw(rule, p, count, _alert, _trip, marks[i] && target, rng, _c, null, hot != null ? hot[i] : -1));
                }
                return;
            }
            int total = 0;
            var apart = new bool[marks.Count];
            for (int i = 0; i < marks.Count; i++) apart[i] = IsVault(th, kinds[i]) || !CanReceive(n, i, LootSource.ThemeBox);
            for (int i = 0; i < marks.Count; i++) if (!apart[i]) total += BoxCount(n, p.Row, marks[i], false, rng);
            List<BoxItem> goods = Draw(rule, p, total, _alert, _trip, target, rng, _c, null, hotItems);
            var boxes = new List<BoxItem>[marks.Count];
            for (int i = 0; i < boxes.Length; i++) boxes[i] = new List<BoxItem>();
            ByKind(goods, th, kinds, boxes, apart, new Rng(rng.State ^ PlaceSalt));

            if (th.VaultKind != null && Array.IndexOf(kinds, th.VaultKind) >= 0)
            {
                TablePick v = Pick(LootSource.VaultBox, n, 0);
                for (int i = 0; i < boxes.Length; i++)
                    if (IsVault(th, kinds[i]))
                        boxes[i].AddRange(Draw(LootSources.Of(LootSource.VaultBox), v, BoxCount(n, v.Row, marks[i], true, rng), _alert, _trip, false, rng, _c, null, -1));
            }
            n.Boxes.AddRange(boxes);
        }

        private static bool IsVault(RoomTheme th, string kind) { return th.VaultKind != null && kind == th.VaultKind; }


        private void ByKind(List<BoxItem> goods, RoomTheme th, string[] kinds, List<BoxItem>[] boxes, bool[] apart, Rng place)
        {
            var loose = new List<BoxItem>();
            foreach (BoxItem x in goods)
            {
                if (x.Filler) continue;
                string kind = RoomThemes.KindOf(th, x.Id);
                var cand = new List<int>();
                if (kind != null) for (int i = 0; i < kinds.Length; i++) if (kinds[i] == kind) cand.Add(i);
                if (cand.Count == 0) loose.Add(x);
                else boxes[PickBox(cand, boxes, x.Id, _c, place)].Add(x);
            }
            foreach (BoxItem x in loose) boxes[MostBox(boxes, apart)].Add(x);
            foreach (BoxItem x in goods) if (x.Filler) boxes[MostBox(boxes, apart)].Add(x);
        }

        private static int MostBox(List<BoxItem>[] boxes, bool[] skip)
        {
            int most = -1;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (skip[i]) continue;
                if (most < 0 || boxes[i].Count > boxes[most].Count) most = i;
            }
            return most < 0 ? 0 : most;
        }


        private static int PickBox(List<int> cand, List<BoxItem>[] boxes, string id, RulesConfig c, Rng rng)
        {
            var ok = new List<int>();
            foreach (int bi in cand)
            {
                int same = 0;
                foreach (BoxItem it in boxes[bi]) if (it.Id == id) same++;
                if (c.LootBoxSameMax <= 0 || same < c.LootBoxSameMax) ok.Add(bi);
            }
            if (ok.Count == 0) ok = cand;
            int min = int.MaxValue;
            foreach (int bi in ok) min = Math.Min(min, boxes[bi].Count);
            var least = new List<int>();
            foreach (int bi in ok) if (boxes[bi].Count == min) least.Add(bi);
            return least[least.Count == 1 ? 0 : rng.Next(least.Count)];
        }


        public static SiteNum BackpackPct(string siteId) { SiteDef s = Sites.ById(siteId); return s != null ? s.Loot.BackpackPct : 0; }





        private void Backpack(string find, int chance, Rng rng)
        {
            if (string.IsNullOrEmpty(find) || chance <= 0 || !rng.Percent(chance)) return;
            foreach (RouteNode n in _r.Nodes)
            {
                if (!IsTargetRoom(n) || n.Boxes == null) continue;
                int i = BoxLoot.Marks(n.Layout).IndexOf(true);
                if (i < 0 || i >= n.Boxes.Count || !CanReceive(n, i, LootSource.Backpack)) continue;
                n.Boxes[i].Add(new BoxItem { Id = find, Tier = 0, Fixed = true });
                return;
            }
        }


        private void BossGoods(Rng rng)
        {
            foreach (RouteNode n in _r.Nodes)
            {
                if (!n.Boss || n.Boxes == null || n.Boxes.Count == 0 || SiteLoot.For(n.Goods) == null) continue;
                List<int> into = Receiving(n, LootSource.BossGoods);
                if (into.Count == 0) throw new InvalidOperationException(_site + " 的难关房没有箱子收必出的东西");
                foreach (string id in BossExtras(_site, _c, rng))
                    BeforeFillers(n.Boxes[into[rng.Next(into.Count)]], new BoxItem { Id = id, Tier = 0, Fixed = true });
            }
        }


        private static List<string> BossExtras(string siteId, RulesConfig c, Rng rng)
        {
            var list = new List<string>();
            SiteDef site = Sites.ById(siteId);
            if (site != null) foreach (BossDrop d in site.Boss.Extras) d.Roll(list, c, rng);
            string[] mods = LootGone.Keep(BoxLoot.BossGunMods(siteId));
            if (mods != null && mods.Length > 0) list.Add(mods[rng.Next(mods.Length)]);
            return list;
        }


        private List<int> Receiving(RouteNode n, LootSource s)
        {
            var l = new List<int>();
            for (int i = 0; i < n.Boxes.Count; i++) if (CanReceive(n, i, s)) l.Add(i);
            return l;
        }


        private static void BeforeFillers(List<BoxItem> box, BoxItem x)
        {
            int at = box.FindIndex(b => b.Filler);
            box.Insert(at < 0 ? box.Count : at, x);
        }


        private int MenluGoods(string itemId, Rng rng)
        {
            int added = 0;
            foreach (RouteNode n in _r.Nodes)
            {
                if (!IsTargetRoom(n) || n.Boxes == null) continue;
                List<bool> marks = BoxLoot.Marks(n.Layout);
                for (int i = 0; i < n.Boxes.Count && i < marks.Count; i++)
                {
                    if (!marks[i] || !CanReceive(n, i, LootSource.Menlu) || n.Boxes[i].Exists(b => b.Id == itemId) || !rng.Percent(_c.MenluTargetBoxPct)) continue;
                    n.Boxes[i].Add(new BoxItem { Id = itemId, Tier = 0, Fixed = true });
                    added++;
                }
            }
            return added;
        }




        private int GiftGoods(Rng rng)
        {
            if (LootGone.Has(Festival.GiftId)) return 0;
            var at = new List<KeyValuePair<List<BoxItem>, int>>();
            foreach (RouteNode n in _r.Nodes)
                for (int i = 0; n.Boxes != null && i < n.Boxes.Count; i++)
                {
                    int k = CanReceive(n, i, LootSource.FestivalGift) ? GiftSpot(n, n.Boxes[i]) : -1;
                    if (k >= 0) at.Add(new KeyValuePair<List<BoxItem>, int>(n.Boxes[i], k));
                }
            int want = GiftCount(rng, _c), added = 0;
            for (; added < want && at.Count > 0; added++)
            {
                int k = rng.Next(at.Count);
                at[k].Key[at[k].Value] = new BoxItem { Id = Festival.GiftId, Tier = 0 };
                at.RemoveAt(k);
            }
            return added;
        }


        private static int GiftCount(Rng rng, RulesConfig c)
        {
            int[] w = c.FestivalGiftWeights;
            int total = 0;
            foreach (int v in w) total += v;
            int x = rng.Next(total), k = 0;
            while (x >= w[k]) x -= w[k++];
            return k + 1;
        }


        private int GiftSpot(RouteNode n, List<BoxItem> box)
        {
            int best = -1;
            for (int i = 0; i < box.Count; i++)
            {
                BoxItem x = box[i];
                if (x.Tier > (int)LootTier.Good || x.Fixed || JunkIn(n, x) || KeyCards.IndexOf(x.Id) >= 0) continue;
                if (best < 0 || SiteLoot.Price(x.Id) > SiteLoot.Price(box[best].Id)) best = i;
            }
            return best;
        }


        private bool JunkIn(RouteNode n, BoxItem x)
        {
            if (x.Filler || x.Id == SiteLoot.JunkId) return true;
            RoomTheme th = n.Theme != null ? RoomThemes.Get(n.Theme) : null;
            foreach (SiteLootTable t in new[] { TableOf(n, n.Goods), th != null ? th.Table : null, th != null ? th.VaultTable : null })
                if (t != null && t.IsJunk(x.Id)) return true;
            return false;
        }







        private void Conditions(IEnumerable<RouteNode> nodes, Rng rng)
        {
            foreach (RouteNode n in nodes)
                if (n.Boxes != null) foreach (List<BoxItem> box in n.Boxes) Conditions(box, rng, _c);
        }

        private static void Conditions(List<BoxItem> box, Rng rng, RulesConfig c)
        {
            int[] w = c.ImmunivaxConditionWeights;
            if (w == null) return;
            int total = 0;
            foreach (int v in w) total += Math.Max(0, v);
            if (total <= 0) return;
            foreach (BoxItem it in box)
            {
                if (it.Id != SiteLoot.ImmunivaxId || it.Condition != 0 || it.Foreign) continue;
                int x = rng.Next(total), k = 0;
                for (; k < w.Length - 1; k++) { x -= Math.Max(0, w[k]); if (x < 0) break; }
                it.Condition = k + 1;
            }
        }


        private bool SitePurity { get { SiteDef s = Sites.ById(_site); return s != null && s.Loot.Purity == true; } }


        private void Purity(IEnumerable<RouteNode> nodes, Rng rng)
        {
            if (!SitePurity) return;
            foreach (RouteNode n in nodes)
                if (n.Boxes != null) foreach (List<BoxItem> box in n.Boxes) Purity(box, rng, _c);
        }

        private static void Purity(List<BoxItem> box, Rng rng, RulesConfig c)
        {
            int span = c.CartelPurityMax - c.CartelPurityMin;
            if (span <= 0) return;
            foreach (BoxItem it in box)
                if (SiteLoot.HasBoxPurity(it.Id) && it.Purity == 0 && !it.Foreign) it.Purity = c.CartelPurityMin + rng.Next(span);
        }







        private int Extras(Rng rng, Func<string, int> cells, int capacity)
        {
            var condRng = new Rng(rng.State ^ ConditionSalt);
            var pureRng = new Rng(rng.State ^ PuritySalt);
            int added = 0, points = Points;
            foreach (RouteNode n in Order()) if (n.Boxes != null) added += RoomExtras(n, points, rng, cells, capacity);
            Conditions(Order(), condRng);
            Purity(_r.Nodes, pureRng);
            return added;
        }


        private int RoomExtras(RouteNode n, int points, Rng rng, Func<string, int> cells, int capacity)
        {
            int added = 0, dropped, pct = Challenge.ExtraPct(points, _site, _c) * CountPct / 100;
            TablePick p = Pick(LootSource.Extra, n, 0);
            RoomTheme th = n.Theme != null ? RoomThemes.Get(n.Theme) : null;
            string[] kinds = n.Layout != null ? n.Layout.BoxKinds : null;
            var apart = new bool[n.Boxes.Count];
            if (th != null && kinds != null)
            {

                var pool = new List<BoxItem>();
                int total = 0, boxes = 0;
                for (int i = 0; i < apart.Length; i++)
                {
                    apart[i] = IsVault(th, kinds[i]) || !CanReceive(n, i, LootSource.Extra);
                    if (apart[i]) continue;
                    total += PartCount(pct, rng);
                    pool.AddRange(n.Boxes[i]);
                    boxes++;
                }
                List<BoxItem> goods = ExtraItems(p, total, _alert, _trip, pool, cells, capacity * boxes, rng, _c, out dropped);
                foreach (BoxItem it in goods) if (!it.Filler) added++;
                ByKind(goods, th, kinds, n.Boxes.ToArray(), apart, new Rng(rng.State ^ PlaceSalt));
                for (int i = 0; i < apart.Length; i++) if (!apart[i]) FillersLast(n.Boxes[i]);
            }
            for (int i = 0; i < n.Boxes.Count; i++)
            {
                if (th != null && kinds != null && !apart[i] || !CanReceive(n, i, LootSource.Extra)) continue;
                List<BoxItem> box = n.Boxes[i];
                foreach (BoxItem it in ExtraItems(p, PartCount(pct, rng), _alert, _trip, box, cells, capacity, rng, _c, out dropped)) { box.Add(it); if (!it.Filler) added++; }
                FillersLast(box);
            }
            return added;
        }


        private static int PartCount(int hundredths, Rng rng)
        {
            if (hundredths <= 0) return 0;
            int n = hundredths / 100, frac = hundredths % 100;
            if (frac > 0 && rng.Percent(frac)) n++;
            return n;
        }





        private static List<BoxItem> ExtraItems(TablePick p, int count, int alert, LootTrip trip, List<BoxItem> box, Func<string, int> cells, int capacity, Rng rng, RulesConfig c, out int dropped)
        {
            dropped = 0;
            var got = new List<BoxItem>();
            if (p.Table == null || count <= 0) return got;
            if (trip == null) trip = new LootTrip();
            int used = 0;
            var inBox = new List<string>();
            if (box != null) foreach (BoxItem b in box) { if (b.Filler) continue; inBox.Add(b.Id); if (cells != null) used += cells(b.Id); }
            LootRule rule = LootSources.Of(LootSource.Extra);
            for (int i = 0; i < count; i++)
            {
                List<BoxItem> one = Draw(rule, p, 1, alert, trip, false, rng, c, inBox, 0);
                int need = 0;
                if (cells != null) foreach (BoxItem x in one) if (!x.Filler) need += cells(x.Id);
                if (cells != null && used + need > capacity) { dropped++; continue; }
                used += need;
                foreach (BoxItem x in one)
                {
                    x.ChallengeKind = 2;
                    got.Add(x);
                    if (!x.Filler) inBox.Add(x.Id);
                }
            }
            return got;
        }


        private static void FillersLast(List<BoxItem> box)
        {
            if (box == null) return;
            List<BoxItem> keep = box.FindAll(b => !b.Filler);
            if (keep.Count == box.Count) return;
            keep.AddRange(box.FindAll(b => b.Filler));
            box.Clear();
            box.AddRange(keep);
        }




        private int EmptyBoxes(int luck, Rng rng)
        {
            int pct = Luck.BadEmptyPct(luck, _c), emptied = 0;
            if (pct <= 0) return 0;
            foreach (RouteNode n in _r.Nodes) emptied += EmptyRoom(n, pct, rng);
            return emptied;
        }

        private static int EmptyRoom(RouteNode n, int pct, Rng rng)
        {
            int emptied = 0;
            if (n.Boxes == null) return 0;
            foreach (List<BoxItem> box in n.Boxes)
            {
                if (box.Count == 0 || !rng.Percent(pct)) continue;
                box.Clear();
                emptied++;
            }
            return emptied;
        }


        private static void ResetCabinet(Route r)
        {
            int i = UpperSecurity.BoxIndex(r);
            if (i < 0) return;
            List<List<BoxItem>> boxes = r.Nodes[GateTrip.SecurityRoomOf(r)].Boxes;
            if (boxes == null || i >= boxes.Count) return;
            boxes[i].Clear();
            if (GateTrip.DroppedOf(r)) boxes[i].Add(new BoxItem { Id = KeyCards.PassId, Tier = 0 });
        }


        private void CaseStep(Func<int, int> dice, bool force)
        {
            if (!force && dice(100) >= _job.CasePct) return;
            PutAnywhere(LootSource.GearCase, _job.CaseItem, dice, ref _caseNode, ref _caseBox);
        }


        private void TurretStep(Func<int, int> dice, bool force)
        {
            if (LootGone.Has(TurretLoot.Shelf) || !force && dice(100) >= TurretLoot.ShelfPct) return;
            PutAnywhere(LootSource.Turret, TurretLoot.Shelf, dice, ref _turretNode, ref _turretBox);
        }


        private void PutAnywhere(LootSource source, string id, Func<int, int> dice, ref int node, ref int at)
        {
            var rooms = new List<RouteNode>();
            foreach (RouteNode n in _r.Nodes) if (n.Boxes != null && n.Boxes.Count > 0 && Receiving(n, source).Count > 0) rooms.Add(n);
            if (rooms.Count == 0) return;
            RouteNode room = rooms[dice(rooms.Count)];
            List<int> into = Receiving(room, source);
            int box = into[dice(into.Count)];
            room.Boxes[box].Insert(0, new BoxItem { Id = id, Tier = 2 });
            node = room.Id;
            at = box;
        }







        private string TonightGoods(Rng rng)
        {
            TonightDef d = _r != null ? Tonight.Of(_r.Tonight) : null;
            if (d == null) return null;
            List<RouteNode> order = Tonight.Order(_r);
            var did = new List<string> { d.PackGoods ? Packed(order, Placements.Default) : null, OneMore(order, LootGone.Keep(d.Goods), rng), d.EmptyBox ? EmptyOne(order) : null };
            did.RemoveAll(x => x == null);
            return did.Count > 0 ? string.Join("；", did.ToArray()) : null;
        }

        private string OneMore(List<RouteNode> order, string[] add, Rng rng)
        {
            if (add == null || add.Length == 0) return null;
            foreach (RouteNode n in order)
            {
                if (n.Boxes == null || n.Boxes.Count == 0) continue;
                int i = FirstTarget(n);
                if (!CanReceive(n, i, LootSource.TonightMore)) continue;
                string id = add[rng.Next(add.Length)];
                n.Boxes[i].Add(new BoxItem { Id = id, Tier = 0 });
                return "#" + n.Id + " 第 " + i + " 个箱子多一件 " + id;
            }
            return null;
        }

        private static string EmptyOne(List<RouteNode> order)
        {
            foreach (RouteNode n in order)
            {
                if (n.Boxes == null) continue;
                List<bool> marks = BoxLoot.Marks(n.Layout);
                for (int i = 0; i < n.Boxes.Count && i < marks.Count; i++)
                {
                    if (marks[i] || n.Boxes[i].Count == 0) continue;
                    int was = n.Boxes[i].Count;
                    n.Boxes[i].Clear();
                    return "#" + n.Id + " 第 " + i + " 个箱子清空（原有 " + was + " 件）";
                }
            }
            return null;
        }


        private static int FirstTarget(RouteNode n)
        {
            int i = BoxLoot.Marks(n.Layout).IndexOf(true);
            return i < 0 || i >= n.Boxes.Count ? 0 : i;
        }





        private string Packed(List<RouteNode> order, RulesConfig c)
        {
            RouteNode front = Tonight.PackedRoom(_r);
            if (front == null || front.Boxes == null || front.Boxes.Count == 0) return null;
            int to = FirstTarget(front), moved = 0;
            if (!CanReceive(front, to, LootSource.TonightPacked)) return null;
            foreach (RouteNode n in order)
            {
                if (n == front || n.Boxes == null) continue;
                foreach (List<BoxItem> box in n.Boxes)
                {
                    int real = 0;
                    foreach (BoxItem it in box) if (!it.Filler) real++;
                    int take = real * c.TonightPackedPct / 100;
                    for (int i = box.Count - 1; i >= 0 && take > 0 && moved < c.TonightPackedMax; i--)
                    {
                        if (box[i].Filler) continue;
                        BeforeFillers(front.Boxes[to], box[i]);
                        box.RemoveAt(i);
                        take--; moved++;
                    }
                }
            }
            return moved > 0 ? "货已装箱：搬了 " + moved + " 件到 #" + front.Id + " 第 " + to + " 个箱子" : null;
        }
    }
}
