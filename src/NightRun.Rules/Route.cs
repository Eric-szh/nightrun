using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum RoomKind { Clear, Fetch, Rest, Sneak, Trade }


    public sealed class RoomLayout
    {
        public readonly string[] Map;
        public readonly int Reinforcements;

        public readonly int[][] Patrols;




        public bool Private;




        public string[] BoxKinds;

        public bool Dummies;

        public bool Corridor;

        public bool GateDoor;

        public int[] GateCarrier;

        public int[] GateCaptain;

        public RoomLayout Origin;




        public PersonSlots[] People;




        public ChainBatch[] Chains;




        public int[][] Switches;

        public bool Fold;




        public BudgetSlot[] Slots;


        internal RoomLayout Budget(params BudgetSlot[] extra)
        {
            Slots = RoomBudget.SlotsOf(this, extra);
            return this;
        }


        internal RoomLayout WithBoxKinds(params string[] kinds)
        {
            BoxKinds = kinds;
            return this;
        }


        internal RoomLayout With(params PersonSlots[] people)
        {
            People = people;
            foreach (PersonSlots p in people)
            {
                PersonSpot o = p.Spots[0];
                if (Patrols != null)
                    foreach (int[] r in Patrols)
                        if (r[0] == o.Pos.X && r[1] == o.Pos.Y) o.Patrol = r;
                if (o.Patrol == null) o.Can &= ~TraitMask.Patrol;
            }
            return this;
        }


        internal RoomLayout WithChains(params ChainBatch[] batches)
        {
            Chains = batches;
            return this;
        }

        public RoomLayout(int reinforcements, params string[] map)
        {
            Map = map;
            Reinforcements = reinforcements;
        }

        public RoomLayout(int reinforcements, int[][] patrols, params string[] map)
        {
            Map = map;
            Reinforcements = reinforcements;
            Patrols = patrols;
        }


        public static RoomObjective ObjectiveOf(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Fetch: return RoomObjective.Fetch;
                case RoomKind.Sneak: return RoomObjective.Sneak;
                case RoomKind.Trade: return RoomObjective.Trade;
                default: return RoomObjective.Clear;
            }
        }
    }

    public sealed class RouteNode
    {
        public int Id;
        public int Layer;
        public float Row;
        public RoomKind Kind;

        public bool NoTrade;
        public RoomKind ShownKind { get { return NoTrade ? RoomKind.Sneak : Kind; } }
        public int Danger;
        public bool Core;
        public bool Side;

        public bool Boss;

        public string Theme;




        public int[] EliteAffixes;
        public bool Done;
        public RoomLayout Layout;
        public int Extra;
        public RoomMemory Memory;




        public RoomPlacement Placement;

        public ulong PlaceSeed;




        public RoomLayout HandLayout;

        public string[] BudgetGuns;

        public BudgetRoll Budget;

        public int[] MachinePhases;

        public int[] ShutterPhases, LedgerSpawns;




        public string Goods;




        public RoomAlarm Alarm;

        public int AlarmExtra;

        public bool AlarmExtraGiven;

        public bool CartelReported;



        public bool PrizeJudged;

        public bool Routed;




        public List<List<BoxItem>> Boxes;

        public int[] NoBoxes;


        public int TonightExtra, TonightFewer, TonightToGun, TonightToPipe, TonightReturners;

        public int TonightExtraGoods;

        public int TonightRats;

        public int ChallengeArmored;


        public bool Fought;

        public int LoudShots;

        public bool AlarmHere;

        public int LeaveAlert;
    }


    public sealed class RouteExit
    {
        public int Index;
        public int Col, Row;
        public int Room;
        public string Goods;

        public bool Closed;

        public bool Passed;

        public bool Blocked { get { return Closed && !Passed; } }




        public int Entry = -1;
        public bool FromEntry { get { return Entry >= 0; } }
    }


    public sealed class BoxItem
    {
        public string Id;
        public int Units;
        public int Tier;

        public bool Seen;





        public object Kept;

        public bool Filler;



        public int ChallengeKind;



        public bool Foreign;




        public int Condition;

        public int Purity;
        public BoxItem Clone() { return (BoxItem)MemberwiseClone(); }
    }







    public static class BoxLoot
    {

        public static List<bool> Marks(RoomLayout layout)
        {
            var list = new List<bool>();
            if (layout == null || layout.Map == null) return list;
            foreach (string row in layout.Map)
                foreach (char ch in row)
                    if (ch == 'C') list.Add(false);
                    else if (ch == 'M') list.Add(true);
            return list;
        }





        public static void Plan(Route route, string siteId, int alert, LootTrip trip, RulesConfig c, Rng rng, Func<string, string> rollOther, string backpackFind = null, int? backpackChanceOverride = null)
        {
#if NIGHTRUN_HOST
            if (NRD.DirectorHost.Native && !NRD.HivePlan.Allow(route, siteId, alert, trip, c, rng)) return;
#endif
            if (route == null) return;
            var bossRng = new Rng(rng.State ^ 0xB055E7A5UL);
            var condRng = new Rng(rng.State ^ 0x1A3C5E7F0D2B4F61UL);
            var pureRng = new Rng(rng.State ^ 0x375A9D1C4E6B2F83UL);

            var order = new List<RouteNode>();
            foreach (RouteNode n in route.Nodes) if (!n.Core && !n.Boss) order.Add(n);
            foreach (RouteNode n in route.Nodes) if (n.Core) order.Add(n);
            foreach (RouteNode n in route.Nodes) if (n.Boss && !n.Core) order.Add(n);

            int chalPts = Challenge.RewardBasis(route, siteId, c);
            foreach (RouteNode n in order)
            {
                n.Boxes = null;
                List<bool> marks = Marks(n.Layout);
                if (marks.Count == 0) continue;
                if (n.Theme != null || (n.Layout != null && n.Layout.BoxKinds != null))
                {
                    PlanThemed(n, alert, trip, c, rng);
                    MarkNoBoxes(n);
                    continue;
                }
                n.Boxes = new List<List<BoxItem>>();
                SiteLootTable site = SiteLoot.ForRun(n.Goods, chalPts, c);

                int tierPct = RoomTierPct(n, siteId, c);
                bool boss = n.Boss && !n.Core;
                int[] bossHot = boss ? SpreadHot(c.BossHotItems(siteId), marks.Count) : null;
                for (int bi = 0; bi < marks.Count; bi++)
                {
                    bool marked = marks[bi];

                    int count = Economy.LootCount(boss ? c.LootPerBossBox(siteId) : c.LootPerBox(siteId, marked, n.Core || n.Boss), alert, rng, c);
                    count = LootCountMult.Apply(count, trip != null ? trip.CountPct : 100, rng);
                    var box = new List<BoxItem>();
                    if (site != null)
                    {
                        var filler = new List<bool>();
                        List<string> ids = SiteLoot.Roll(site, count, alert, trip, marked && n.Core, rng, c, filler, null, boss ? bossHot[bi] : -1, tierPct);
                        for (int k = 0; k < ids.Count; k++)
                            box.Add(new BoxItem { Id = ids[k], Tier = Math.Max(0, site.TierOf(ids[k])), Filler = filler[k] });
                    }
                    else if (n.Goods != null && rollOther != null)
                        for (int i = 0; i < count; i++)
                        {
                            string id = rollOther(n.Goods);
                            if (id != null) box.Add(new BoxItem { Id = id });
                        }
                    n.Boxes.Add(box);
                }
            }





            int backpackChance = backpackChanceOverride ?? c.DenBackpackChance;
            if (siteId == Sites.DenId && !string.IsNullOrEmpty(backpackFind) && backpackChance > 0 && rng.Percent(backpackChance))
            {
                foreach (RouteNode n in route.Nodes)
                {
                    if (!n.Core || n.Boxes == null) continue;
                    int mi = Marks(n.Layout).IndexOf(true);
                    if (mi < 0 || mi >= n.Boxes.Count) continue;
                    n.Boxes[mi].Add(new BoxItem { Id = backpackFind, Tier = 0 });
                    break;
                }
            }



            foreach (RouteNode n in route.Nodes)
            {
                if (!n.Boss || n.Boxes == null || n.Boxes.Count == 0 || SiteLoot.For(n.Goods) == null) continue;
                foreach (string id in BossExtras(siteId, c, bossRng))
                {
                    List<BoxItem> box = n.Boxes[bossRng.Next(n.Boxes.Count)];
                    int at = box.FindIndex(x => x.Filler);
                    box.Insert(at < 0 ? box.Count : at, new BoxItem { Id = id, Tier = 0 });
                }
            }
            AssignConditions(route, condRng, c);
            AssignPurity(route, pureRng, c);
        }




        public static void CheckKinds(RouteNode n)
        {
            string[] kinds = n.Layout != null ? n.Layout.BoxKinds : null;
            if (n.Theme != null) RoomThemes.Get(n.Theme);
            if (kinds == null) return;
            if (n.Theme == null) throw new ArgumentException("房间 #" + n.Id + " 的布局写了箱子种类，但这间房没有主题");
            int count = Marks(n.Layout).Count;
            if (kinds.Length != count) throw new ArgumentException("房间 #" + n.Id + " 的布局有 " + count + " 只箱子，却写了 " + kinds.Length + " 个种类");
            foreach (string k in kinds) RoomThemes.Kind(k);
        }


        public static bool BoxShown(RouteNode n, int i)
        {
            if (n == null || n.Layout == null || n.Layout.BoxKinds == null || n.Boxes == null || i < 0 || i >= n.Boxes.Count) return true;
            if (i < n.Layout.BoxKinds.Length && n.Layout.BoxKinds[i] == UpperSecurity.BoxKind) return true;
            List<bool> marks = Marks(n.Layout);
            if (i < marks.Count && marks[i]) return true;
            return n.Boxes[i].Count > 0;
        }





        public static void MarkNoBoxes(RouteNode n)
        {
            n.NoBoxes = null;
            if (n.Boxes == null) return;
            var no = new List<int>();
            for (int i = 0; i < n.Boxes.Count; i++) if (!BoxShown(n, i)) no.Add(i);
            if (no.Count > 0) n.NoBoxes = no.ToArray();
        }





        public static int[] NoBoxesNow(RouteNode n)
        {
            if (n == null || n.NoBoxes == null || n.Boxes == null) return null;
            var no = new List<int>();
            foreach (int i in n.NoBoxes) if (i < n.Boxes.Count && n.Boxes[i].Count == 0) no.Add(i);
            n.NoBoxes = no.Count > 0 ? no.ToArray() : null;
            return n.NoBoxes;
        }







        private static void PlanThemed(RouteNode n, int alert, LootTrip trip, RulesConfig c, Rng rng)
        {
            CheckKinds(n);
            List<bool> marks = Marks(n.Layout);
            n.Boxes = null;
            if (marks.Count == 0) return;
            RoomTheme th = RoomThemes.Get(n.Theme);
            string tid = th.Table.Id;
            c.EnsureSite(tid, th.Row);
            string[] kinds = n.Layout.BoxKinds;
            int tierPct = RoomTierPct(n, tid, c);
            bool boss = n.Boss && !n.Core;
            n.Boxes = new List<List<BoxItem>>();
            if (kinds == null)
            {
                int[] bh = boss ? SpreadHot(c.BossHotItems(tid), marks.Count) : null;
                for (int bi = 0; bi < marks.Count; bi++)
                {
                    int cnt = Economy.LootCount(boss ? c.LootPerBossBox(tid) : c.LootPerBox(tid, marks[bi], n.Core || n.Boss), alert, rng, c);
                    cnt = LootCountMult.Apply(cnt, trip != null ? trip.CountPct : 100, rng);
                    var fl = new List<bool>();
                    List<string> got = SiteLoot.Roll(th.Table, cnt, alert, trip, marks[bi] && n.Core, rng, c, fl, null, boss ? bh[bi] : -1, tierPct);
                    var one = new List<BoxItem>();
                    for (int k = 0; k < got.Count; k++) one.Add(MakeItem(th.Table, got[k], fl[k]));
                    n.Boxes.Add(one);
                }
                return;
            }
            int total = 0;
            var vault = new bool[marks.Count];
            for (int bi = 0; bi < marks.Count; bi++) vault[bi] = (th.VaultKind != null && kinds[bi] == th.VaultKind) || kinds[bi] == UpperSecurity.BoxKind;
            for (int bi = 0; bi < marks.Count; bi++)
            {
                if (vault[bi]) continue;
                int cnt = Economy.LootCount(boss ? c.LootPerBossBox(tid) : c.LootPerBox(tid, marks[bi], n.Core || n.Boss), alert, rng, c);
                total += LootCountMult.Apply(cnt, trip != null ? trip.CountPct : 100, rng);
            }
            bool coreTarget = n.Core && marks.Contains(true);
            var filler = new List<bool>();
            int hotArg = boss ? c.BossHotItems(tid) : th.Row.RoomHot > 0 ? th.Row.RoomHot : -1;
            List<string> ids = SiteLoot.Roll(th.Table, total, alert, trip, coreTarget, rng, c, filler, null, hotArg, tierPct);
            var place = new Rng(rng.State ^ 0x7E3A91C5D2B4F608UL);
            var boxes = new List<BoxItem>[marks.Count];
            for (int i = 0; i < boxes.Length; i++) boxes[i] = new List<BoxItem>();
            var loose = new List<int>();
            for (int k = 0; k < ids.Count; k++)
            {
                if (filler[k]) continue;
                string kind = RoomThemes.KindOf(th, ids[k]);
                var cand = new List<int>();
                if (kind != null) for (int bi = 0; bi < kinds.Length; bi++) if (kinds[bi] == kind) cand.Add(bi);
                if (cand.Count == 0) { loose.Add(k); continue; }
                boxes[PickBox(cand, boxes, ids[k], c, place)].Add(MakeItem(th.Table, ids[k], false));
            }
            foreach (int k in loose) boxes[MostBox(boxes, vault)].Add(MakeItem(th.Table, ids[k], false));

            for (int k = 0; k < ids.Count; k++)
                if (filler[k]) boxes[MostBox(boxes, vault)].Add(MakeItem(th.Table, ids[k], true));

            if (th.VaultKind != null && Array.IndexOf(vault, true) >= 0)
            {
                string vid = th.VaultTable.Id;
                c.EnsureSite(vid, th.VaultRow);
                for (int bi = 0; bi < boxes.Length; bi++)
                {
                    if (!vault[bi] || kinds[bi] != th.VaultKind) continue;
                    int cnt = Economy.LootCount(c.LootPerBox(vid, marks[bi], n.Core || n.Boss), alert, rng, c);
                    cnt = LootCountMult.Apply(cnt, trip != null ? trip.CountPct : 100, rng);
                    var fl = new List<bool>();
                    List<string> got = SiteLoot.Roll(th.VaultTable, cnt, alert, trip, false, rng, c, fl, null, -1, 100);
                    for (int k = 0; k < got.Count; k++) boxes[bi].Add(MakeItem(th.VaultTable, got[k], fl[k]));
                }
            }
            foreach (List<BoxItem> b in boxes) n.Boxes.Add(b);
        }

        private static int MostBox(List<BoxItem>[] boxes, bool[] skip)
        {
            int most = -1;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (skip != null && skip[i]) continue;
                if (most < 0 || boxes[i].Count > boxes[most].Count) most = i;
            }
            return most < 0 ? 0 : most;
        }

        private static BoxItem MakeItem(SiteLootTable t, string id, bool filler)
        {
            return new BoxItem { Id = id, Tier = Math.Max(0, t.TierOf(id)), Filler = filler };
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





        public static void AssignPurity(Route route, Rng rng, RulesConfig c)
        {
            if (route == null || route.SiteId != Sites.CartelId) return;
            int span = c.CartelPurityMax - c.CartelPurityMin;
            if (span <= 0) return;
            foreach (RouteNode n in route.Nodes)
            {
                if (n.Boxes == null) continue;
                foreach (List<BoxItem> box in n.Boxes)
                    foreach (BoxItem it in box)
                        if (SiteLoot.HasBoxPurity(it.Id) && it.Purity == 0 && !it.Foreign) it.Purity = c.CartelPurityMin + rng.Next(span);
            }
        }


        public static int RoomTierPct(RouteNode n, string siteId, RulesConfig c)
        {
            return n == null || n.Core || n.Boss ? 100 : c.LootNormalTierPct(siteId);
        }


        public static int[] SpreadHot(int hot, int boxes)
        {
            var a = new int[Math.Max(0, boxes)];
            for (int i = 0; i < hot && boxes > 0; i++) a[i % boxes]++;
            return a;
        }






        public static void AssignConditions(Route route, Rng rng, RulesConfig c)
        {
            if (route == null || c.ImmunivaxConditionWeights == null) return;
            int total = 0;
            foreach (int w in c.ImmunivaxConditionWeights) total += Math.Max(0, w);
            if (total <= 0) return;
            var order = new List<RouteNode>();
            foreach (RouteNode n in route.Nodes) if (!n.Core && !n.Boss) order.Add(n);
            foreach (RouteNode n in route.Nodes) if (n.Core) order.Add(n);
            foreach (RouteNode n in route.Nodes) if (n.Boss && !n.Core) order.Add(n);
            foreach (RouteNode n in order)
            {
                if (n.Boxes == null) continue;
                foreach (List<BoxItem> box in n.Boxes)
                    foreach (BoxItem it in box)
                    {
                        if (it.Id != SiteLoot.ImmunivaxId || it.Condition != 0 || it.Foreign) continue;
                        int x = rng.Next(total), k = 0;
                        for (; k < c.ImmunivaxConditionWeights.Length - 1; k++) { x -= Math.Max(0, c.ImmunivaxConditionWeights[k]); if (x < 0) break; }
                        it.Condition = k + 1;
                    }
            }
        }








        public const string ScavScannerId = "metal_scanner";


        public static readonly string[] DenBossChips = { "crypto_module_cmd", "crypto_module_sec", "crypto_module_med", "crypto_module_eng", "crypto_module_ser" };

        public static readonly string[] DenBossKeycards = { "cmd_keycard", "sec_keycard", "med_keycard", "eng_keycard", "ser_keycard" };

        public static List<string> BossExtras(string siteId, RulesConfig c, Rng rng)
        {
            var list = new List<string>();
            if (siteId == Sites.RatId)
            {
                int lo = Math.Max(0, c.BossMeatMin), hi = Math.Max(lo, c.BossMeatMax);
                int meat = lo + rng.Next(hi - lo + 1);
                for (int i = 0; i < meat; i++) list.Add(c.RatMeatId);
                for (int i = 0; i < c.BossTraps; i++) list.Add(Abilities.RatTrapId);
            }
            else if (siteId == Sites.ScavId)
            {
                list.Add(Abilities.ArmorLiningId);
                if (rng.Percent(c.BossCrowbarChance)) list.Add(Abilities.CrowbarId);
                if (rng.Percent(c.BossScannerChance)) list.Add(ScavScannerId);
            }
            else if (siteId == Sites.DenId)
            {
                string[] pick = rng.Percent(50) ? DenBossChips : DenBossKeycards;
                list.Add(pick[rng.Next(pick.Length)]);
            }

            string[] mods = BossGunMods(siteId);
            if (mods != null) list.Add(mods[rng.Next(mods.Length)]);
            return list;
        }





        public static string[] BossGunMods(string siteId)
        {
            switch (siteId)
            {

                case Sites.RatId: return RatBossMods;

                case Sites.ScavId: return ScavBossMods;

                case Sites.DenId: return DenBossMods;

                case Sites.CartelId: return CartelBossMods;
                default: return null;
            }
        }
        public static readonly string[] RatBossMods = { "rds_makeshift", "silencer_makeshift", "laser_toy", "mag_22_high", "internal_springs_improved" };
        public static readonly string[] ScavBossMods = { "rds", "match_barrel", "pistol_switch", "mag_22_ext", "laser" };
        public static readonly string[] DenBossMods = { "silencer", "compensator", "trigger_group", "mag_10mm_high", "mag_10mm_ext" };
        public static readonly string[] CartelBossMods = { "silencer2", "laser2", "ammo_display", "grip_gel", "internal_springs" };


        public static List<BoxItem> Of(RouteNode n, int i)
        {
            return n != null && n.Boxes != null && i >= 0 && i < n.Boxes.Count ? n.Boxes[i] : new List<BoxItem>();
        }
    }







    public static class RoomGoods
    {

        public static void Assign(Route route, Func<RouteNode, string[]> tablesFor, Rng rng)
        {
            foreach (RouteNode n in route.Nodes)
            {
                n.Goods = null;
                if (n.Layout == null || !HasContainers(n.Layout)) continue;
                string[] t = tablesFor(n);
                if (t == null || t.Length == 0) continue;
                n.Goods = t[rng.Next(t.Length)];
            }
        }

        public static bool HasContainers(RoomLayout layout)
        {
            if (layout == null || layout.Map == null) return false;
            foreach (string row in layout.Map)
                if (row.IndexOf('C') >= 0 || row.IndexOf('M') >= 0) return true;
            return false;
        }






        public static string Name(string table)
        {
            if (SiteLoot.For(table) != null) return null;
            switch (table)
            {
                case "materialTable": return Loc.T("nightrun.term.goods_material");
                case "householdTable": return Loc.T("nightrun.term.goods_household");
                case "junkTable": return Loc.T("nightrun.term.goods_junk");
                case "packedFoodTable": return Loc.T("nightrun.term.goods_food");
                case "medicalTable": return Loc.T("nightrun.term.goods_medical");
                case "toolTable": return Loc.T("nightrun.term.goods_tool");
                default: return Loc.T("nightrun.term.goods_misc");
            }
        }
    }


    public enum EdgeKind
    {
        Normal,
        Rubble,
        Known
    }


    public sealed class RouteEdge
    {
        public int A, B;
        public EdgeKind Kind;
        public bool Cleared;
    }












    public sealed class Route
    {
        public readonly List<RouteNode> Nodes = new List<RouteNode>();
        public readonly List<RouteEdge> Edges = new List<RouteEdge>();
        public int Layers;
        public int Current = -1;

        public bool ShortcutOpen;

        public bool AlarmRaised;

        public TonightKind Tonight;




        public readonly List<string> Challenge = new List<string>();

        public bool ChallengeWary;
        public int ChallengeHpPct = 100, ChallengeDamagePct = 100;

        public int ChallengeHitBonus;

        public int ChallengeHealPct = 100, ChallengeMoveBonus;
        public bool ChallengeEnemyFirst;

        public bool PerkNoPain;
        public bool PerkNightBlind;
        public bool PerkGunShy;
        public bool PerkShed;
        public int GrudgeNode = -1;

        public int ChallengeCap = int.MaxValue;

        public RunDifficulty Difficulty;

        public int ChallengeFirepower;


        public string SiteId, MapId, MapName;




        public string ShortcutKey;





        public bool Net;
        public int Entry = -1;
        public readonly List<NetPoint> Entries = new List<NetPoint>();
        public readonly List<RouteExit> Exits = new List<RouteExit>();


        public ulong Seed;

        public int CartelGifts;

        internal Rng AmbushRngCache;




        public readonly Dictionary<long, CorridorVisit> CorridorVisits = new Dictionary<long, CorridorVisit>();




        public bool AtEntry;






        public void SetEntry(int entry)
        {
            Entry = entry;
            Exits.RemoveAll(x => x.FromEntry);
            for (int i = 0; i < Entries.Count; i++)
            {
                if (i == entry) continue;
                int er = RouteNet.EntryRef(i), room = -1;
                foreach (RouteEdge e in Edges)
                {
                    if (e.A == er && e.B >= 0) { room = e.B; break; }
                    if (e.B == er && e.A >= 0) { room = e.A; break; }
                }
                if (room < 0 || room >= Nodes.Count) continue;
                Exits.Add(new RouteExit { Index = Exits.Count, Col = Entries[i].Col, Row = Entries[i].Row, Room = room, Goods = null, Entry = i });
            }
        }


        public int CardsSwiped;

        public int SecurityRoom = -1;

        public bool SecurityDropped;


        public readonly List<ChaserSquad> Chasers = new List<ChaserSquad>();
        public int ChaserSeq;


        public bool GateRun { get { return Net && SiteId == Sites.UpperId; } }





        public int CaptainGate
        {
            get
            {
                int n = MapExitCount;
                if (!GateRun || n <= 0) return -1;
                return (int)(Placements.Mix(Seed, 0x4341505441494EUL) % (ulong)n);
            }
        }





        public int DropGate(int room)
        {
            if (!GateRun) return -1;
            CardsSwiped++;
            int best = WouldDrop(room);
            if (best >= 0) Exits[best].Closed = true;
            if (best >= 0 && best == CaptainGate) UpperSecurity.Arm(this);
            return best;
        }


        public int WouldDrop(int room)
        {
            if (!GateRun) return -1;
            int closed = 0;
            foreach (RouteExit x in Exits) if (x.Closed) closed++;
            if (closed >= 2) return -1;

            int cg = CaptainGate;
            if (closed == 1 && cg >= 0 && cg < Exits.Count && !Exits[cg].Closed && !Exits[cg].FromEntry) return cg;
            int best = -1, bestDist = int.MaxValue;
            foreach (RouteExit x in Exits)
            {
                if (x.Closed || x.FromEntry) continue;
                int d = RouteNet.RoomDistance(this, room, x.Room);
                if (d < 0) continue;
                if (d < bestDist) { best = x.Index; bestDist = d; }
            }
            return best;
        }


        public int MapExitCount { get { int n = 0; foreach (RouteExit x in Exits) if (!x.FromEntry) n++; return n; } }

        public RouteNode CurrentNode { get { return Current < 0 ? null : Nodes[Current]; } }

        public RouteNode Core
        {
            get { foreach (RouteNode n in Nodes) if (n.Core) return n; return null; }
        }


        public bool Finished { get { RouteNode c = Core; return c != null && c.Done; } }


        public bool RatsRouted;


        public int RatMeatDry;





        public int RoutRats()
        {
            if (SiteId != Sites.RatId) return 0;
            RatsRouted = true;
            int n = 0;
            foreach (RouteNode node in Nodes)
            {
                if (node.Done || node.Kind == RoomKind.Rest || node.Layout == null) continue;
                node.Done = true;
                node.Routed = true;
                n++;
            }
            return n;
        }


        public bool Usable(RouteEdge e)
        {
            return e.Kind == EdgeKind.Normal || e.Kind == EdgeKind.Rubble || (e.Kind == EdgeKind.Known && ShortcutOpen);
        }




        public RouteEdge RubbleGate(RouteNode n)
        {
            if (n.Done || !CanEnter(n)) return null;
            RouteEdge gate = null;
            foreach (RouteEdge e in Edges)
            {
                if (!Usable(e)) continue;
                bool touches = (e.A == n.Id && Reached(e.B)) || (e.B == n.Id && Reached(e.A));
                if (!touches) continue;
                if (e.Kind == EdgeKind.Rubble && !e.Cleared) gate = e;
                else return null;
            }
            return gate;
        }




        public bool Reached(int id)
        {
            if (id == -1) return true;
            if (id < 0) return Net && RouteNet.IsEntry(id) && RouteNet.EntryIndex(id) == Entry;
            return Nodes[id].Done;
        }





        public bool CanEnter(RouteNode n)
        {
            if (n.Done) return true;
            foreach (RouteEdge e in Edges)
            {
                if (!Usable(e)) continue;
                if (e.A == n.Id && Reached(e.B)) return true;
                if (e.B == n.Id && Reached(e.A)) return true;
            }
            return false;
        }


        public List<RouteNode> Choices()
        {
            var list = new List<RouteNode>();
            foreach (RouteNode n in Nodes) if (!n.Done && CanEnter(n)) list.Add(n);
            return list;
        }

        public void Enter(RouteNode node) { Current = node.Id; AtEntry = false; }





        public void DevNet()
        {
            if (Net) return;
            Net = true;
            Entry = 0;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (RouteEdge e in Edges) if (e.A == -1 && e.B >= 0 && e.B < Nodes.Count) { lo = Math.Min(lo, Nodes[e.B].Row); hi = Math.Max(hi, Nodes[e.B].Row); }
            float row = lo <= hi ? (lo + hi) / 2f : 1f;
            Entries.Add(new NetPoint(0, (int)Math.Round(row)));
            foreach (RouteNode n in Nodes) n.Layer += 1;
            Layers += 1;
            foreach (RouteEdge e in Edges) if (e.A == -1) e.A = RouteNet.EntryRef(0);
        }

        internal RouteNode Add(int layer, float row, RoomKind kind, int danger, RoomLayout layout)
        {
            var n = new RouteNode { Id = Nodes.Count, Layer = layer, Row = row, Kind = kind, Danger = danger, Layout = layout };
            Nodes.Add(n);
            if (layer + 1 > Layers) Layers = layer + 1;
            return n;
        }


        internal void Link(RouteNode a, RouteNode b, EdgeKind kind = EdgeKind.Normal)
        {
            Edges.Add(new RouteEdge { A = a == null ? -1 : a.Id, B = b.Id, Kind = kind });
        }


        internal void LinkRef(int a, int b, EdgeKind kind = EdgeKind.Normal)
        {
            Edges.Add(new RouteEdge { A = a, B = b, Kind = kind });
        }
    }















    public static class RatStorage
    {

        internal static readonly RoomLayout[] ClearEasy =
        {
            new RoomLayout(1,
                "........",
                "..h...o.",
                "P....C.r",
                "..h.....",
                ".....r.."),
            new RoomLayout(1,
                ".......",
                ".h...o.",
                "P.....r",
                "....C..",
                ".h.....",
                "....r.."),

            new RoomLayout(1,
                "  .......",
                " ..h...o.",
                "P.......r",
                "...C.....",
                "..h...r..",
                "........."),
        };


        internal static readonly RoomLayout[] ClearMid =
        {
            new RoomLayout(3,
                "......C..",
                "..h....o.",
                "P...#...r",
                "....#.C..",
                "..h....o.",
                "......r.."),
            new RoomLayout(3,
                "..........",
                "..h...C..o",
                "P....#...r",
                "..h..C...o",
                ".......r.."),

            new RoomLayout(2,
                ".....#...",
                "..h..#.o.",
                "P....D..r",
                ".....#.C.",
                "..h..#.o.",
                ".....#r.."),

            new RoomLayout(3,
                "...........",
                "..h..#..o..",
                "P.......r..",
                "..#.....C..",
                "..h..#..o..",
                "......r...."),

            new RoomLayout(4,
                "......................",
                "..h.....#.......o.....",
                "........#.............",
                "P.......#.....h....r..",
                ".............C........",
                "...h..........#.......",
                "..............#....r..",
                ".....o........#.......",
                "..C...........h.......",
                "...........o.........."),
        };


        internal static readonly RoomLayout[] FetchMid =
        {
            new RoomLayout(1,
                "....    ",
                ".h..    ",
                "P.......",
                "....#.r.",
                ".h....oM",
                "...C..r."),
            new RoomLayout(1,
                "...........",
                "P..h..#..rM",
                "...h..C.o..",
                ".......r..."),

            new RoomLayout(1,
                "P....#.....",
                "..h..#..r..",
                ".....#.....",
                "..C.....#.M",
                "........#o.",
                "   ...r...."),
        };


        internal static readonly RoomLayout[] FetchCore =
        {
            new RoomLayout(4,
                "..........",
                "..h....o.C",
                "....#....r",
                "P...#...M.",
                "....#....r",
                "..h....o.C",
                ".........."),
            new RoomLayout(4,
                "  .....  ",
                " ..h.o.C ",
                "....#...r",
                "P...#.M..",
                "....#...r",
                " ..h.o.C ",
                "  .....  "),

            new RoomLayout(4,
                "..........",
                "..h...####",
                "......#.C.",
                "P.....D.MC",
                "......#...",
                "..h.o.####",
                "....r....."),

            new RoomLayout(4,
                "   ######   ",
                "   #.C.M#   ",
                "   #....#   ",
                "...##D###...",
                "..h.......o.",
                "P....r......",
                "..h.....#...",
                "....o...#.r."),
        };







        internal static readonly RoomLayout[] Boss =
        {

            new RoomLayout(12,
                "....r.......",
                ".o.h....hh..",
                "..r........C",
                "P....R......",
                "..r....R...o",
                ".o.hh.......",
                "....r.....C.",
                "..........C."),

            new RoomLayout(12,
                "  ....r.....",
                " .o.hh..hh..",
                "...r.......C",
                "P...R.......",
                "..h...R..C..",
                "...r........",
                ".o..hh..hh.o",
                "....r.....C."),
        };





        public static Route Generate(Rng rng, int alert) { return Sites.Generate(Sites.Rat, rng, alert); }
    }


    public sealed class LayoutEntry
    {
        public string Site;
        public string Name;
        public string Slug;
        public RoomKind Kind;
        public int Danger;
        public bool Core;

        public bool Boss;
        public RoomLayout Layout;
    }




    public static class LayoutCatalog
    {
        public const string RatSite = Sites.RatId;
        public const string ScavSite = Sites.ScavId;
        public const string DenSite = Sites.DenId;





        public static List<LayoutEntry> Dev()
        {
            var videoRooms = VideoRooms.Entries(DenSite);
            var list = new List<LayoutEntry>
            {
                new LayoutEntry { Site = DenSite, Name = "开发 · 视野链测试房", Slug = "dev-chains-1", Kind = RoomKind.Fetch, Danger = 3, Layout = ChainRooms.Test },

                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔机器罩", Slug = "dev-cartel-hood", Kind = RoomKind.Sneak, Danger = 1, Layout = CartelStash.DevHood },
                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔卷帘门", Slug = "dev-cartel-shutter", Kind = RoomKind.Sneak, Danger = 1, Layout = CartelStash.DevShutter },
                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔罩里的开关", Slug = "dev-cartel-switch", Kind = RoomKind.Sneak, Danger = 1, Layout = CartelStash.DevHoodSwitch },

                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔旧潜行 1", Slug = "dev-cartel-sneak-old-1", Kind = RoomKind.Sneak, Danger = 2, Layout = CartelStash.Retired[0] },
                new LayoutEntry { Site = Sites.CartelId, Name = "开发 · 卡特尔旧潜行 2", Slug = "dev-cartel-sneak-old-2", Kind = RoomKind.Sneak, Danger = 2, Layout = CartelStash.Retired[1] },
            };
            list.AddRange(videoRooms);
            return list;
        }


        public static LayoutEntry BySlug(string slug)
        {
            foreach (LayoutEntry e in All()) if (e.Slug == slug) return e;
            foreach (LayoutEntry e in Dev()) if (e.Slug == slug) return e;
            return null;
        }

        public static List<LayoutEntry> All()
        {
            var list = new List<LayoutEntry>();
            foreach (SiteDef site in Sites.All)
                foreach (LayoutGroup g in site.Groups)
                    for (int i = 0; i < g.Layouts.Length; i++)
                        list.Add(new LayoutEntry
                        {
                            Site = site.Id, Name = site.Name + " · " + g.Name + " " + (i + 1), Slug = g.Slug + "-" + (i + 1),
                            Kind = g.Kind, Danger = g.Danger, Core = g.Core, Boss = g.Boss, Layout = g.Layouts[i]
                        });
            return list;
        }






        public static List<LayoutEntry> Corridors()
        {
            var list = new List<LayoutEntry>();
            foreach (SiteDef site in Sites.All)
            {
                CorridorDef[] defs = NightRun.Rules.Corridors.For(site.Id);
                if (defs == null) continue;
                AmbushKind kind = site.Id == Sites.ScavId ? AmbushKind.Sneak : AmbushKind.Fight;
                for (int i = 0; i < defs.Length; i++)
                    list.Add(new LayoutEntry
                    {
                        Site = site.Id, Name = site.Name + " · 过道（" + KindWord(kind) + "）" + (i + 1), Slug = defs[i].Slug,
                        Kind = RoomKind.Sneak, Danger = NightRun.Rules.Corridors.Danger(kind),
                        Layout = NightRun.Rules.Corridors.Build(site.Id, i, kind, 3).Layout
                    });
            }
            return list;
        }


        public static string KindWord(AmbushKind k)
        {
            switch (k)
            {
                case AmbushKind.Sneak: return "潜行";
                case AmbushKind.Fight: return "开打";
                case AmbushKind.Question: return "盘问";
                default: return "过路";
            }
        }
    }
}
