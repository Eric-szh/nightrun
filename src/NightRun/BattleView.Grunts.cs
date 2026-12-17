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

        private static bool GruntId(int id)
        {
            Unit u = _b.Find(id);
            return Battle.IsGrunt(u);
        }


        private static bool GruntAct(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.EnemyHit: case EventType.EnemyMiss: case EventType.EnemyShotHit: case EventType.EnemyShotMiss:
                    return e.TargetId == _b.Player.Id && GruntId(e.UnitId);
                case EventType.EnemyShotVoid: case EventType.EnemyJammed: case EventType.EnemyJamCleared: case EventType.EnemyReloaded: case EventType.EnemyMisfire:
                    return GruntId(e.UnitId);
                default: return false;
            }
        }


        private static bool GruntResult(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.Damaged: case EventType.ArmorHit: case EventType.TempSoak: case EventType.LinerSoak: case EventType.BleedStart:
                    return e.UnitId == _b.Player.Id;
                default: return false;
            }
        }


        private static void GruntBatch()
        {
            _gruntCap.Clear();
            _gruntFloor.Clear();
            _gruntRush.Clear();
            DevGruntBatches = DevGruntBatched = 0;
            if (DevGruntSerial || _b == null || !_queue.Exists(e => e.Type == EventType.RoundStart)) return;
            var who = new HashSet<int>();
            var moved = new HashSet<int>();
            var acted = new HashSet<int>();
            int i = 0;
            while (i < _queue.Count)
            {
                who.Clear(); moved.Clear(); acted.Clear();
                int j = i;
                for (; j < _queue.Count; j++)
                {
                    BattleEvent e = _queue[j];
                    if (e.Type == EventType.RoundStart) break;
                    if (!Animated(e.Type)) continue;
                    if (e.Type == EventType.Moved)
                    {

                        if (!GruntId(e.UnitId) || acted.Contains(e.UnitId) || !moved.Add(e.UnitId)) break;
                        who.Add(e.UnitId);
                    }
                    else if (GruntAct(e)) { acted.Add(e.UnitId); who.Add(e.UnitId); }
                    else if (acted.Count > 0 && (GruntResult(e) || e.Type == EventType.Noise)) { }
                    else break;
                }
                if (who.Count >= 2)
                {
                    GruntArrange(i, j);
                    DevGruntBatches++;
                    DevGruntBatched += who.Count;
                }
                i = Math.Max(j, i + 1);
            }
            if (DevGruntBatches > 0) ProbeLog.Line("[战斗] 莽夫一起播：" + DevGruntBatches + " 批、" + DevGruntBatched + " 人");
        }


        private static void GruntArrange(int from, int to)
        {
            var lead = new List<BattleEvent>();
            var moves = new List<BattleEvent>();
            var rest = new List<BattleEvent>();
            List<BattleEvent> into = lead;
            for (int k = from; k < to; k++)
            {
                BattleEvent e = _queue[k];
                if (Animated(e.Type)) into = e.Type == EventType.Moved ? moves : rest;
                into.Add(e);
            }
            int at = from;
            foreach (BattleEvent e in lead) _queue[at++] = e;
            int movesFrom = at;
            foreach (BattleEvent e in moves) _queue[at++] = e;
            int restFrom = at;
            foreach (BattleEvent e in rest) _queue[at++] = e;


            int n = 0, seen = 0, lastMove = -1;
            for (int k = movesFrom; k < restFrom; k++) if (_queue[k].Type == EventType.Moved) { n++; lastMove = k; }
            float longest = 0f;
            for (int k = movesFrom; k < restFrom; k++)
            {
                BattleEvent e = _queue[k];
                if (e.Type != EventType.Moved) continue;
                float dur = Mathf.Min(0.60f, 0.13f * Math.Max(1, e.Amount)) + 0.08f;
                longest = Mathf.Max(longest, dur - (n - 1 - seen) * GruntMoveStagger);
                if (k != lastMove) _gruntCap[k] = GruntMoveStagger;
                seen++;
            }
            if (lastMove >= 0) _gruntFloor[lastMove] = longest;


            int last = -1;
            for (int k = restFrom; k < to; k++) if (GruntAct(_queue[k])) last = _queue[k].UnitId;
            var shooters = new HashSet<int>();

            for (int k = restFrom; k < to; k++)
            {
                BattleEvent e = _queue[k];
                if (!GruntAct(e)) continue;
                if (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) shooters.Add(e.UnitId);
            }
            if (shooters.Count >= 2 && restFrom > movesFrom) _gruntRush.Add(new GruntRushSpan { From = movesFrom, To = restFrom, Times = GruntRushEdge });
            if (shooters.Count >= 2)
                _gruntRush.Add(new GruntRushSpan { From = restFrom, To = to, Times = Mathf.Min(GruntRushMax, 1f + GruntRushPer * (shooters.Count - 1)) });

            int owner = -1;
            for (int k = restFrom; k < to; k++)
            {
                BattleEvent e = _queue[k];
                if (!Animated(e.Type)) continue;
                if (GruntAct(e)) owner = e.UnitId;
                if (owner == last) continue;
                if (e.Type == EventType.Noise) { _gruntCap[k] = 0.02f; continue; }
                if (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) continue;
                int next = k + 1;
                while (next < to && (!Animated(_queue[next].Type) || _queue[next].Type == EventType.Noise)) next++;
                bool more = next < to && GruntResult(_queue[next]);
                if (e.Type == EventType.EnemyHit || e.Type == EventType.EnemyMiss) _gruntCap[k] = more ? GruntContact : GruntActStagger;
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
