using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightRun.Rules
{

    public sealed class LootJob
    {
        public readonly Route Route;

        public readonly string SiteId;
        public readonly int Alert, Luck;
        public readonly RulesConfig C;

        public readonly Func<LootTrip> Trip;
        public readonly ulong BoxSeed;

        public readonly ulong? TonightSeed;

        public readonly string Saved;

        public readonly Func<string> BackpackFind;
        public readonly Func<int?> BackpackChance;

        public readonly string MenluItem;

        public readonly Func<string, string> RollOther;

        public readonly string CaseItem;
        public readonly int CasePct;

        public readonly Func<bool> CaseRoll;

        public Func<bool> TurretRoll;

        public bool Festival;

        public readonly Action AfterBase;

        public readonly Action<string, Action> Guard;

        public LootJob(Route route, string siteId, int alert, int luck, RulesConfig c, Func<LootTrip> trip, ulong boxSeed, ulong? tonightSeed, string saved,
            Func<string> backpackFind, Func<int?> backpackChance, string menluItem, Func<string, string> rollOther,
            string caseItem, int casePct, Func<bool> caseRoll, Action afterBase, Action<string, Action> guard)
        {
            Route = route; SiteId = siteId; Alert = alert; Luck = luck; C = c; Trip = trip; BoxSeed = boxSeed; TonightSeed = tonightSeed; Saved = saved;
            BackpackFind = backpackFind; BackpackChance = backpackChance; MenluItem = menluItem; RollOther = rollOther;
            CaseItem = caseItem; CasePct = casePct; CaseRoll = caseRoll; AfterBase = afterBase; Guard = guard;
        }
    }


    public sealed class LootReport
    {
        public int ValuePct, CountPct, PlayerLuck, LuckPct, Searched, Jackpots;
        public bool Guarantee, GuaranteeUsed, SawHot;

        public int MenluAdded, ExtraAdded, Emptied, CaseNode, CaseBox;

        public int GiftsAdded;

        public int TurretNode, TurretBox;
        public string TonightText;

        public string BeforeBadLuck;
        public List<string> UnluckyBoxes, TonightBoxes;
    }







    public sealed partial class LootPlan
    {
        private readonly LootJob _job;
        private readonly Route _r;
        private readonly string _site;
        private readonly int _alert, _luck;
        private readonly RulesConfig _c;
        private LootTrip _trip;
        private readonly HashSet<string> _unlucky = new HashSet<string>(), _tonight = new HashSet<string>();
        private int _menluAdded, _giftsAdded, _extraAdded, _emptied, _caseNode = -1, _caseBox = -1, _turretNode = -1, _turretBox = -1;
        private string _tonightText, _beforeBadLuck;

        private LootPlan(LootJob job)
        {
            _job = job; _r = job.Route; _site = job.SiteId; _alert = job.Alert; _luck = job.Luck; _c = job.C;
            _trip = new LootTrip();
        }




        public static LootPlan Depart(LootJob job)
        {
            var p = new LootPlan(job);
            job.Guard("定每个箱子里的东西", p.FillBoxes);
            if (job.TonightSeed != null) job.Guard("今晚的箱子", p.TonightStep);
            return p;
        }


        public static LootPlan Preview(LootJob job)
        {
            var p = new LootPlan(job);
            if (!p.Restore()) { p.ReadTrip(); p.BaseStep(job.BackpackFind(), job.BackpackChance()); }
            p.Saved = p.Restored ? job.Saved : Join(BoxText(job.Route), LedgerText(p._trip));
            return p;
        }


        public static LootPlan Bare(Route r, string siteId, int alert, RulesConfig c)
        {
            return new LootPlan(new LootJob(r, siteId, alert, 0, c, () => new LootTrip(), 0, null, null, () => null, () => null, null, null, null, 0, null, null, (name, step) => step()));
        }

        private void FillBoxes()
        {
            ReadTrip();
            string pack = _job.BackpackFind();
            int? chance = _job.BackpackChance();
            if (!Restore()) BaseStep(pack, chance);
            if (_job.AfterBase != null) _job.AfterBase();
            if (Points > 0) _extraAdded = Extras(new Rng(_job.BoxSeed * 0x9E3779B97F4A7C15UL + 0xC4A11E6EUL), null, 0);

            _trip.Searched = 0;
            _trip.SawHot = false;
            _trip.PlannedHot = false;
            List<string> full = Full(_r);
            string before = Luck.BadEmptyPct(_luck, _c) > 0 ? BoxText(_r) : null;
            _emptied = EmptyBoxes(_luck, new Rng(_job.BoxSeed ^ 0x9E3779B97F4A7C15UL));
            if (_emptied > 0) _beforeBadLuck = before;
            Took(_r, full, _unlucky);
            ResetCabinet(_r);
            _job.Guard("装备箱掉落", () => { if (_job.CaseRoll != null && _job.CaseRoll()) CaseStep(new Rng(_job.BoxSeed * 0x9E3779B97F4A7C15UL + CaseSalt).Next, false); });
            _job.Guard("炮塔掉落", () => { if (_job.TurretRoll != null && _job.TurretRoll()) TurretStep(new Rng(_job.BoxSeed * 0x9E3779B97F4A7C15UL + TurretSalt).Next, false); });
            _job.Guard("掩体里的货", () => { foreach (RouteNode n in _r.Nodes) CoverGoods(n, _job.BoxSeed); });
        }

        private const ulong CoverSalt = 0x436F766572UL;


        public void CoverGoods(RouteNode n, ulong seed)
        {
            if (n.Kind == RoomKind.Trade) return;
            List<int> cells = CoverFinds.CoverCells(n.Layout);
            if (cells.Count == 0) return;
            var rng = new Rng(seed * 0x9E3779B97F4A7C15UL + CoverSalt + (ulong)n.Id * 0xC2B2AE3D27D4EB4FUL);
            var finds = new CoverFinds();
            LootTrip ledger = _trip;
            try
            {
                foreach (int cell in cells)
                {
                    int roll = rng.Next(100);
                    _trip = new LootTrip();
                    List<BoxItem> got = Loose(LootSource.CoverFind, new LooseAsk { Node = n }, rng);
                    finds.Cells.Add(cell);
                    finds.Rolls.Add(roll);
                    finds.Goods.Add(got);
                }
            }
            finally { _trip = ledger; }
            n.Cover = finds;
        }


        private void TonightStep()
        {
            List<string> full = Full(_r);
            _tonightText = TonightGoods(new Rng(_job.TonightSeed.Value));
            if (_tonightText != null) Took(_r, full, _tonight);
        }

        private void ReadTrip() { _trip = _job.Trip() ?? new LootTrip(); }


        private bool Restore()
        {
            var was = new LootTrip();
            Restored = !string.IsNullOrEmpty(_job.Saved) && Decode(_r, _job.Saved, was);
            if (!Restored) return false;
            _trip.Jackpots = was.Jackpots;
            _trip.GuaranteeUsed = was.GuaranteeUsed;
            foreach (KeyValuePair<string, int> e in was.Seen) _trip.Seen[e.Key] = e.Value;
            return true;
        }

        private static string Join(string boxes, string ledger) { return boxes.Length > 0 ? boxes + ";" + ledger : ledger; }

        private void BaseStep(string pack, int? chance)
        {
            BaseBoxes(new Rng(_job.BoxSeed), pack, chance);
            _menluAdded = MenluGoods(_job.MenluItem, new Rng(_job.BoxSeed * 0x9E3779B97F4A7C15UL + 0x3E17UL));
            if (_job.Festival) _giftsAdded = GiftGoods(new Rng(_job.BoxSeed * 0x9E3779B97F4A7C15UL + GiftSalt));
        }


        private static List<string> Full(Route r)
        {
            var l = new List<string>();
            foreach (RouteNode n in r.Nodes)
                if (n.Boxes != null) for (int i = 0; i < n.Boxes.Count; i++) if (n.Boxes[i].Count > 0) l.Add(Key(n.Id, i));
            return l;
        }


        private static void Took(Route r, List<string> full, HashSet<string> into)
        {
            var now = new HashSet<string>(Full(r));
            foreach (string k in full) if (!now.Contains(k)) into.Add(k);
        }

        private static string Key(int node, int box) { return node + ":" + box; }




        public void Corridor(RouteNode n, Func<RouteNode, string[]> tables, Rng rng)
        {

            var only = new Route();
            only.Nodes.Add(n);
            ulong s0 = rng.State;
            CoverGoods(n, s0);
            RoomGoods.Assign(only, tables, rng);
            LootRule rule = LootSources.Of(LootSource.Corridor);
            var condRng = new Rng(rng.State ^ ConditionSalt);
            var pureRng = new Rng(rng.State ^ PuritySalt);
            RoomBoxes(n, LootSource.Corridor, rng);
            if (rule.Yes(rule.Condition)) Conditions(only.Nodes, condRng);
            if (rule.Yes(rule.Purity)) Purity(only.Nodes, pureRng);
            if (n.Boxes == null) return;
            int points = Points;
            if (points > 0)
            {

                var more = new Rng(s0 * 0x9E3779B97F4A7C15UL + 0xC4A11E6EUL);
                var cond2 = new Rng(more.State ^ ConditionSalt);
                var pure2 = new Rng(more.State ^ PuritySalt);
                RoomExtras(n, points, more, null, 0);
                Conditions(only.Nodes, cond2);
                Purity(only.Nodes, pure2);
            }

            int empty = Luck.BadEmptyPct(_luck, _c);
            if (empty <= 0) return;
            List<string> full = Full(only);
            _emptied += EmptyRoom(n, empty, new Rng(s0 ^ 0x9E3779B97F4A7C15UL));
            Took(only, full, _unlucky);
        }


        public List<KeyValuePair<string, string>> Swap(RouteNode n, int box)
        {
            var rng = new Rng((_job.BoxSeed ^ 0x6C75636B79UL) + (ulong)(n.Id * 64 + box) * 0x9E3779B97F4A7C15UL);
            var condRng = new Rng(rng.State ^ ConditionSalt);
            List<BoxItem> items = BoxLoot.Of(n, box);
            List<KeyValuePair<string, string>> done = LuckSwap(items, Pick(LootSource.LuckSwap, n, 0).Table, rng, _trip, _c);
            if (LootSources.Of(LootSource.LuckSwap).Condition == LootCell.Yes) Conditions(items, condRng, _c);
            return done;
        }


        public List<BoxItem> Loose(LootSource s, LooseAsk ask, Rng rng)
        {

            LootRule rule = LootSources.Of(s);
            var condRng = new Rng(rng.State ^ ConditionSalt);
            var pureRng = new Rng(rng.State ^ PuritySalt);
            List<BoxItem> got = LooseItems(s, ask, rng);
            if (rule.Condition == LootCell.Yes) Conditions(got, condRng, _c);
            if (rule.Purity == LootCell.Yes && SitePurity) Purity(got, pureRng, _c);
            return got;
        }

        private List<BoxItem> LooseItems(LootSource s, LooseAsk ask, Rng rng)
        {
            switch (s)
            {
                case LootSource.CoverFind:
                {
                    TablePick p = Pick(s, ask.Node, 0);
                    return p.Table == null ? new List<BoxItem>() : OneOf(LootSources.Of(s), p.Table, LootTier.Common, rng);
                }
                case LootSource.Rest: return Items(RestGoods(rng, _c));
                case LootSource.Consolation: return new List<BoxItem> { OneHot(LootSources.Of(s), Pick(s, null, ask.Gate).Table, rng, _c) };
                case LootSource.Exit:
                {
                    TablePick p = Pick(s, ask.Node, 0);
                    return p.Table == null ? new List<BoxItem>() : Items(ExitGoods(p.Table, ask.Class, _c.ExitGoodsItems(_r.SiteId), rng, _c));
                }
                case LootSource.Author:
                {
                    TablePick p = Pick(s, ask.Node, 0, ask.Draw.NoChallenge);
                    return p.Table == null ? new List<BoxItem>() : OneOf(LootSources.Of(s), p.Table, ask.Draw.Tier, rng);
                }
                case LootSource.Pickpocket:
                case LootSource.DevReroll:
                case LootSource.Fallback:
                {
                    TablePick p = Pick(s, ask.Node, 0);
                    int count = s == LootSource.Pickpocket ? _c.TonightCarried : ask.Count;
                    return p.Table == null ? new List<BoxItem>() : Draw(LootSources.Of(s), p, count, _alert, _trip, ask.Target && IsTargetRoom(ask.Node), rng, _c, null, -1);
                }
                default: throw new ArgumentOutOfRangeException("s", s, "这种来源不从这里要货");
            }
        }


        public int CountFor(RouteNode n, bool marked, Rng rng) { return BoxCount(n ?? new RouteNode(), _site, marked, false, rng); }





        public List<BoxItem> GateBox(int gate, string prizeId, int pct, int roll, ulong x)
        {
            bool won = !string.IsNullOrEmpty(prizeId) && roll < pct;
            BoxItem item = won ? new BoxItem { Id = prizeId, Tier = (int)LootTier.Jackpot }
                : Loose(LootSource.Consolation, new LooseAsk { Gate = gate }, new Rng(x ^ 0x9E3779B97F4A7C15UL))[0];
            var box = new List<BoxItem> { item };
            if (won && (int)((x >> 8) % 100UL) < _c.BossVestPct) box.Add(new BoxItem { Id = ArmorDefs.Vest, Tier = 0 });
            return box;
        }

        private static List<BoxItem> Items(List<string> ids) { return ids.ConvertAll(id => new BoxItem { Id = id }); }




        public void NoteSearched() { _trip.Searched++; }


        public void NoteRevealed(int tier) { if (tier >= (int)LootTier.Hot) _trip.SawHot = _trip.PlannedHot = true; }


        public void EndTrip(LootLuck luck, RulesConfig c) { luck.EndTrip(_trip, c); }




        public LootTrip Ledger { get { return _trip; } }


        public string Saved { get; private set; }


        public bool Restored { get; private set; }


        public bool TookByBadLuck(int node, int box) { return _unlucky.Contains(Key(node, box)); }
        public bool TookTonight(int node, int box) { return _tonight.Contains(Key(node, box)); }

        public LootReport Report
        {
            get
            {
                return new LootReport
                {
                    ValuePct = _trip.ValuePct, CountPct = _trip.CountPct, PlayerLuck = _trip.PlayerLuck, LuckPct = _trip.LuckPct, Searched = _trip.Searched, Jackpots = _trip.Jackpots,
                    Guarantee = _trip.Guarantee, GuaranteeUsed = _trip.GuaranteeUsed, SawHot = _trip.SawHot,
                    MenluAdded = _menluAdded, GiftsAdded = _giftsAdded, ExtraAdded = _extraAdded, Emptied = _emptied, CaseNode = _caseNode, CaseBox = _caseBox, TurretNode = _turretNode, TurretBox = _turretBox, TonightText = _tonightText, BeforeBadLuck = _beforeBadLuck,
                    UnluckyBoxes = new List<string>(_unlucky), TonightBoxes = new List<string>(_tonight)
                };
            }
        }




        public static string BoxText(Route route)
        {
            var sb = new StringBuilder();
            if (route == null) return "";
            foreach (RouteNode n in route.Nodes)
            {
                if (n.Boxes == null) continue;
                for (int b = 0; b < n.Boxes.Count; b++)
                {
                    if (sb.Length > 0) sb.Append(';');
                    sb.Append(n.Id).Append(':').Append(b).Append('=');
                    for (int k = 0; k < n.Boxes[b].Count; k++)
                    {
                        BoxItem x = n.Boxes[b][k];
                        if (k > 0) sb.Append(',');
                        sb.Append(x.Id).Append('*').Append(x.Units).Append('*').Append(x.Tier).Append('*').Append(x.Filler ? 1 : 0)
                          .Append('*').Append(x.Condition).Append('*').Append(x.Purity);
                    }
                }
            }
            return sb.ToString();
        }

        private const string LedgerKey = "账=";


        private static string LedgerText(LootTrip t)
        {
            var sb = new StringBuilder(LedgerKey).Append(t.Jackpots).Append('*').Append(t.GuaranteeUsed ? 1 : 0);
            var keys = new List<string>(t.Seen.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string k in keys) sb.Append('*').Append(k).Append('*').Append(t.Seen[k]);
            return sb.ToString();
        }


        private static bool ReadLedger(string part, LootTrip into)
        {
            string[] f = part.Substring(LedgerKey.Length).Split('*');
            int jack, pity;
            if (f.Length < 2 || f.Length % 2 != 0 || !Int(f[0], out jack) || !Int(f[1], out pity) || jack < 0 || pity < 0 || pity > 1) return false;
            for (int i = 2; i < f.Length; i += 2)
            {
                int n;
                if (f[i].Length == 0 || into.Seen.ContainsKey(f[i]) || !Int(f[i + 1], out n) || n <= 0) return false;
                into.Seen[f[i]] = n;
            }
            into.Jackpots = jack;
            into.GuaranteeUsed = pity == 1;
            return true;
        }





        private static bool Decode(Route route, string s, LootTrip ledger)
        {
            if (route == null || string.IsNullOrEmpty(s)) return false;
            var boxes = new Dictionary<int, SortedDictionary<int, List<BoxItem>>>();
            string[] parts = s.Split(';');
            for (int at = 0; at < parts.Length; at++)
            {
                string part = parts[at];
                if (at == parts.Length - 1 && part.StartsWith(LedgerKey, StringComparison.Ordinal)) { if (!ReadLedger(part, ledger)) return false; continue; }
                int eq = part.IndexOf('='), colon = part.IndexOf(':');
                if (eq < 0 || colon < 0 || colon > eq) return false;
                int node, box;
                if (!Int(part.Substring(0, colon), out node)) return false;
                if (!Int(part.Substring(colon + 1, eq - colon - 1), out box)) return false;
                var items = new List<BoxItem>();
                string body = part.Substring(eq + 1);
                if (body.Length > 0)
                    foreach (string it in body.Split(','))
                    {
                        string[] f = it.Split('*');
                        if (f.Length != 6) return false;
                        int units, tier, filler, cond, pure;
                        if (!Int(f[1], out units) || !Int(f[2], out tier) || !Int(f[3], out filler) || !Int(f[4], out cond) || !Int(f[5], out pure)) return false;
                        if (!LootGone.Has(f[0]))
                            items.Add(new BoxItem { Id = f[0], Units = units, Tier = tier, Filler = filler != 0, Condition = cond, Purity = pure });
                    }
                SortedDictionary<int, List<BoxItem>> m;
                if (!boxes.TryGetValue(node, out m)) boxes[node] = m = new SortedDictionary<int, List<BoxItem>>();
                m[box] = items;
            }

            foreach (RouteNode n in route.Nodes)
            {
                SortedDictionary<int, List<BoxItem>> m;
                int want = BoxLoot.Marks(n.Layout).Count;
                if (!boxes.TryGetValue(n.Id, out m)) { if (want > 0) return false; continue; }
                if (m.Count != want) return false;
                int i = 0;
                foreach (int k in m.Keys) if (k != i++) return false;
            }
            foreach (int id in boxes.Keys) if (id < 0 || id >= route.Nodes.Count) return false;
            foreach (RouteNode n in route.Nodes)
            {
                SortedDictionary<int, List<BoxItem>> m;
                if (!boxes.TryGetValue(n.Id, out m)) { n.Boxes = null; continue; }
                n.Boxes = new List<List<BoxItem>>(m.Values);
                BoxLoot.MarkNoBoxes(n);
            }
            return true;
        }

        private static bool Int(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }
    }


    public sealed class LooseAsk
    {

        public RouteNode Node;

        public int Count;

        public bool Target;

        public LootDraw Draw;

        public string Class;

        public int Gate;
    }
}
