using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{





    internal static partial class BattleView
    {

        private const float GruntMoveStagger = 0.07f;

        private const float GruntActStagger = 0.14f;

        private const float GruntContact = 0.10f;


        private static readonly Dictionary<int, float> _gruntCap = new Dictionary<int, float>();
        private static readonly Dictionary<int, float> _gruntFloor = new Dictionary<int, float>();


        private struct GruntRushSpan { public int From, To; public float Times; }
        private static readonly List<GruntRushSpan> _gruntRush = new List<GruntRushSpan>();

        private const float GruntRushPer = 0.9f, GruntRushMax = 5f;

        private const float GruntRushEdge = 2f;


        private static float GruntRush
        {
            get
            {
                if (_gruntRush.Count > 0 && _queueAt >= _queue.Count && _wait <= 0f) return GruntRushEdge;
                int at = _queueAt - 1;
                for (int i = 0; i < _gruntRush.Count; i++)
                    if (at >= _gruntRush[i].From && at < _gruntRush[i].To) return _gruntRush[i].Times;
                return 1f;
            }
        }


        internal static bool DevGruntSerial;

        internal static int DevGruntBatches, DevGruntBatched;


        private static void GruntBatch()
        {
            _gruntCap.Clear();
            _gruntFloor.Clear();
            _gruntRush.Clear();
            DevGruntBatches = DevGruntBatched = 0;
            foreach (ShownOrder.Batch b in _order.Batches)
            {
                GruntArrange(b.Moves, b.Rest, b.To);
                DevGruntBatches++;
                DevGruntBatched += b.Who;
            }
            if (DevGruntBatches > 0) ProbeLog.Line("[战斗] 莽夫一起播：" + DevGruntBatches + " 批、" + DevGruntBatched + " 人");
        }


        private static void GruntArrange(int movesFrom, int restFrom, int to)
        {

            int n = 0, seen = 0, lastMove = -1;
            for (int k = movesFrom; k < restFrom; k++) if (_queue[k].Type == EventType.Moved) { n++; lastMove = k; }
            float longest = 0f;
            for (int k = movesFrom; k < restFrom; k++)
            {
                BattleEvent e = _queue[k];
                if (e.Type != EventType.Moved) continue;
                float dur = Pace.WalkAndRest(_b.Find(e.UnitId), Math.Max(1, e.Amount));
                longest = Mathf.Max(longest, dur - (n - 1 - seen) * GruntMoveStagger);
                if (k != lastMove) _gruntCap[k] = GruntMoveStagger;
                seen++;
            }
            if (lastMove >= 0) _gruntFloor[lastMove] = longest;


            int last = -1;
            for (int k = restFrom; k < to; k++) if (_order.GruntAct(_queue[k])) last = _queue[k].UnitId;
            var shooters = new HashSet<int>();

            for (int k = restFrom; k < to; k++)
            {
                BattleEvent e = _queue[k];
                if (!_order.GruntAct(e)) continue;
                if (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) shooters.Add(e.UnitId);
            }
            if (shooters.Count >= 2 && restFrom > movesFrom) _gruntRush.Add(new GruntRushSpan { From = movesFrom, To = restFrom, Times = GruntRushEdge });
            if (shooters.Count >= 2)
                _gruntRush.Add(new GruntRushSpan { From = restFrom, To = to, Times = Mathf.Min(GruntRushMax, 1f + GruntRushPer * (shooters.Count - 1)) });

            int owner = -1;
            for (int k = restFrom; k < to; k++)
            {
                BattleEvent e = _queue[k];
                if (!ShownOrder.Animated(e.Type)) continue;
                if (_order.GruntAct(e)) owner = e.UnitId;
                if (owner == last) continue;
                if (e.Type == EventType.Noise) { _gruntCap[k] = 0.02f; continue; }
                if (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) continue;
                int next = k + 1;
                while (next < to && (!ShownOrder.Animated(_queue[next].Type) || _queue[next].Type == EventType.Noise)) next++;
                bool more = next < to && _order.GruntResult(_queue[next]);
                if (e.Type == EventType.EnemyHit && Slamming(e.UnitId)) _gruntCap[k] = SlamContact;
                else if (e.Type == EventType.EnemyHit || e.Type == EventType.EnemyMiss) _gruntCap[k] = more ? GruntContact : GruntActStagger;
                else _gruntCap[k] = more ? 0.04f : GruntActStagger;
            }
        }


        private static float GruntWait(int at, float t)
        {
            float v;
            if (_gruntFloor.TryGetValue(at, out v)) return Mathf.Max(t, v);
            if (_landEnd < 0 && _gruntCap.TryGetValue(at, out v)) return Mathf.Min(t, v);
            return t;
        }
    }
}
