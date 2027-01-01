using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        private sealed class WeaponTally { internal int Id, N; internal string Name; }

        private sealed class TripScore
        {

            internal long Start;

            internal readonly Dictionary<int, long> AmmoPrice = new Dictionary<int, long>();

            internal readonly Dictionary<int, int> AmmoPer = new Dictionary<int, int>();

            internal readonly Dictionary<GameItem, long> SentGoods = new Dictionary<GameItem, long>();
            internal long SentOwn;

            internal readonly Dictionary<GameItem, long> ArmorPrice = new Dictionary<GameItem, long>();

            internal long Cash;
            internal readonly BattleStats Stats = new BattleStats();


            internal readonly HashSet<RouteNode> Spotted = new HashSet<RouteNode>();
            private readonly Dictionary<RouteNode, int> _witnesses = new Dictionary<RouteNode, int>(), _knew = new Dictionary<RouteNode, int>();

            internal bool BareSeen;

            internal int ScarfFrom = -1, ScarfNow;

            internal readonly List<WeaponTally> Downed = new List<WeaponTally>();

            internal void Watched(RouteNode node, int n, bool knew)
            {
                _witnesses[node] = Math.Max(n, _witnesses.TryGetValue(node, out int was) ? was : 0);
                if (knew) _knew[node] = Math.Max(n, _knew.TryGetValue(node, out int k) ? k : 0);
            }

            internal int Witnesses { get { return _witnesses.Values.Sum(); } }
            internal int Knew { get { return _knew.Values.Sum(); } }
        }


        private struct BodyWorth
        {
            internal long Goods, Own, BestWorth;
            internal int Count;
            internal GameItem Best;

            internal void Found(GameItem it, long worth)
            {
                Goods += worth;
                Counted(it, worth);
            }


            internal void Counted(GameItem it, long worth)
            {
                Count++;
                if (Best == null || worth > BestWorth) { Best = it; BestWorth = worth; }
            }

            public override string ToString() { return Goods + "/" + Own + "/" + Count; }
        }

        private static void ScoreDepart()
        {
            var score = new TripScore();
            foreach (GameItem it in Aftermath.Carried(true, true))
            {
                score.Start += GameBridge.Worth(it);
                if (ArmorDefs.FullValue(it.identifier) > 0) score.ArmorPrice[it] = GameBridge.Worth(it, 1);
                int key;
                if (GameBridge.AmmoKeyOf(it, out key))
                {
                    score.AmmoPrice[key] = it.unitValue;
                    score.AmmoPer[key] = GameBridge.PerItemOf(it);
                }
            }
            _trip.Score = score;
            ProbeLog.Line("[收支] 出发时带着的一共值 " + score.Start);
        }





        private static BodyWorth OnBody()
        {
            var w = new BodyWorth();
            var seen = new HashSet<GameItem>();
            HashSet<GameItem> lose = Active ? TripEnd.WouldLose() : new HashSet<GameItem>();
            var owed = new Dictionary<GameItem, int>();
            if (Active) foreach (KeyValuePair<GameItem, int> o in _carried.Book.Owed()) owed[o.Key] = o.Value;
            foreach (GameItem it in Aftermath.Carried(true, false))
            {
                seen.Add(it);
                if (lose.Contains(it)) continue;
                long worth = GameBridge.Worth(it);
                int gone;
                if (owed.TryGetValue(it, out gone)) worth -= GameBridge.Worth(it, gone);
                if (_loot.Has(it)) w.Found(it, worth);
                else if (_loot.NotMine(it)) w.Goods += worth;
                else w.Own += worth;
            }

            if (_trip.Machines.Count > 0 && !_end.Down)
                foreach (GameItem m in MachinesWithMe(out _))
                    if (!lose.Contains(m) && seen.Add(m)) w.Found(m, GameBridge.Worth(m) + GameBridge.Kids(m, "数带着的值多少").Where(seen.Add).Sum(GameBridge.Worth));

            Dictionary<GameItem, long> sent = _trip.Score.SentGoods;
            var inside = new HashSet<GameItem>(sent.Keys.SelectMany(k => GameBridge.Kids(k, "数送回店的值多少")));
            foreach (KeyValuePair<GameItem, long> kv in sent)
                if (!inside.Contains(kv.Key) && seen.Add(kv.Key))
                    w.Counted(kv.Key, kv.Value + GameBridge.Kids(kv.Key, "数送回店的值多少").Where(k => sent.ContainsKey(k) && seen.Add(k)).Sum(k => sent[k]));

            foreach (IGrouping<int, HandOption> g in LoadedGuns().Where(o => !lose.Contains(o.Item)).GroupBy(o => AmmoKeys.Key(o.Held.Weapon.Caliber, o.Held.Rounds)))
                w.Own += GameBridge.RefundItems(_carried, g.Key, g.Select(o => o.Held.Loaded), AmmoPerOf(g.Key)) * AmmoPriceOf(g.Key);
            return w;
        }

        private static long AmmoPriceOf(int key)
        {
            long v;
            if (_trip.Score.AmmoPrice.TryGetValue(key, out v)) return v;
            AmmoDef d = AmmoDefs.Stock(AmmoKeys.Caliber(key), AmmoKeys.Kind(key));
            return d != null ? d.Value : 0;
        }

        private static int AmmoPerOf(int key)
        {
            int v;
            return _trip.Score.AmmoPer.TryGetValue(key, out v) ? v : GameBridge.PerOfKey(key);
        }


        private static long GearLeft()
        {
            var all = new HashSet<GameItem>(Aftermath.Carried(true, true));
            all.UnionWith(GroundStashedAll());
            return all.Where(x => !DeadItems.IsDead(x) && !_loot.NotMine(x)).Sum(GameBridge.Worth);
        }


        internal static Action<HomeKind> Sending(GameItem item)
        {
            var goods = new Dictionary<GameItem, long>();
            long own = 0;
            foreach (GameItem x in new[] { item }.Concat(GameBridge.Kids(item, "数送回店的值多少")))
                if (_loot.NotMine(x) || _trip.Machines.ContainsKey(item)) goods[x] = GameBridge.Worth(x); else own += GameBridge.Worth(x);
            return kind =>
            {
                if (kind != HomeKind.Origin && kind != HomeKind.Store && kind != HomeKind.Crate) return;
                foreach (KeyValuePair<GameItem, long> kv in goods) _trip.Score.SentGoods[kv.Key] = kv.Value;
                _trip.Score.SentOwn += own;
            };
        }


        internal static void NoteDowned(int uniqueId, string name)
        {
            WeaponTally t = _trip.Score.Downed.Find(x => x.Id == uniqueId);
            if (t == null) _trip.Score.Downed.Add(t = new WeaponTally { Id = uniqueId, Name = name });
            t.N++;
        }


        private static TripGain GainNow(BodyWorth body)
        {
            long bounty = _end.BountyPaid;
            int heads, perHead;
            if (Active && TripEnd.BountyDue(out heads, out perHead))
                bounty = Aftermath.BountyAmounts(heads, perHead).Sum();
            TripScore s = _trip.Score;
            return new TripGain(new GainFacts
            {
                Start = s.Start, Goods = body.Goods, Own = body.Own, SentGoods = s.SentGoods.Values.Sum(), SentOwn = s.SentOwn,
                Wear = s.ArmorPrice.Sum(a => Math.Max(0, a.Value - GameBridge.Worth(a.Key, 1)) * Math.Max(1, a.Key.unitCount)),
                Lost = _end.LostWorth, Fee = _trip.FeePaid, Bounty = bounty, Cash = s.Cash,
            });
        }
    }
}
