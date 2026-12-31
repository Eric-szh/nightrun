using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{




    internal struct ShotSpot
    {

        internal const float ChestLine = 0.45f, ChestHigh = 1f - ChestLine;

        internal float X, Y, High;

        internal ShotSpot(float x, float y, float high) { X = x; Y = y; High = high; }


        internal static ShotSpot Chest(float x, float y) { return new ShotSpot(x, y, ChestHigh); }
        internal static ShotSpot Chest(Pos at) { return Chest(at.X, at.Y); }


        internal Vector2 Flat { get { return new Vector2(X, Y - High); } }

        internal ShotSpot OnChest { get { return Chest(X, Y); } }

        internal static ShotSpot Level(Vector2 flat) { return Chest(flat.x, flat.y + ChestHigh); }

        internal static ShotSpot Lerp(ShotSpot a, ShotSpot b, float k) { return new ShotSpot(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, a.High + (b.High - a.High) * k); }
    }





    internal struct ShotPath
    {
        private const float Tiny = 1f / 48f;

        internal const float PeekReach = 0.5f;

        internal const float PeekOut = 0.12f, PeekBack = 0.15f;

        internal static float Peeked(float since, float back)
        {
            float k = Mathf.Min(Mathf.Clamp01(since / PeekOut), 1f - Mathf.Clamp01((since - back) / PeekBack));
            return k * k * (3f - 2f * k);
        }

        internal const float BurstGap = 0.08f;


        internal ShotSpot From, To, Who;
        internal bool Pellet, Miss, Stray;

        internal ShotPath(ShotSpot from, ShotSpot to, bool pellet = false) { this = default(ShotPath); From = from; To = to; Pellet = pellet; }


        internal float Cells { get { return Vector2.Distance(From.Flat, To.OnChest.Flat); } }

        internal bool Nothing { get { return Cells < Tiny; } }

        internal float Fly { get { return Pellet ? Mathf.Clamp(Cells / 30f, 0.06f, 0.20f) : Mathf.Clamp(Cells / 22f, 0.08f, 0.32f); } }

        internal float Passes { get { return Fly * Mathf.Clamp01(Vector2.Distance(From.Flat, Who.Flat) / Mathf.Max(Tiny, Cells)); } }

        internal float Lands { get { return Miss && !Stray ? Passes : Fly; } }




        internal static ShotSpot Start(Pos stand, Pos from)
        {
            return ShotSpot.Chest(stand.X + (from.X - stand.X) * PeekReach, stand.Y + (from.Y - stand.Y) * PeekReach);
        }




        internal static ShotSpot Muzzle(Pos stand, Pos from, Vector2? tip, int hand)
        {
            ShotSpot at = Start(stand, from);
            if (tip != null) return new ShotSpot(at.X - 0.5f + tip.Value.x, at.Y, 1f - tip.Value.y);
            if (hand >= 0) at.X += hand == 0 ? -0.18f : 0.18f;
            return at;
        }




        internal static ShotPath Of(Battle b, BattleEvent e, BattleEvent next, Func<int, Pos> where, Func<Pos, ShotSpot> muzzle)
        {
            Pos aim = e.Type == EventType.EnemyShotHit ? e.To : where(e.TargetId);
            var p = new ShotPath { From = muzzle(aim), Who = ShotSpot.Chest(aim), Miss = e.Type == EventType.ShotMiss || e.Type == EventType.EnemyShotMiss, Stray = next.Type == EventType.StrayHit };
            p.To = e.Outcome != 0 ? Stop(e) : p.Miss ? OldMiss(b, e, p.From, aim, p.Stray ? where(next.TargetId) : (Pos?)null) : p.Who;
            return p;
        }


        private static ShotSpot Stop(BattleEvent e) { return new ShotSpot(e.EndX / 1000f, e.EndY / 1000f, e.EndHigh / 1000f); }








        private static ShotSpot OldMiss(Battle b, BattleEvent e, ShotSpot a, Pos aimAt, Pos? stray)
        {
            Vector2 from = a.Flat, target = ShotSpot.Chest(aimAt).Flat;
            if (stray == null && e.To == aimAt)
            {
                Vector2 dir = (target - from).normalized;
                return ShotSpot.Level(target + dir * 0.9f + new Vector2(-dir.y, dir.x) * 0.35f);
            }
            ShotSpot stop = ShotSpot.Chest(stray ?? e.To);
            Vector2 end = stop.Flat, d = end - from;
            float len = d.magnitude;
            if (len < Tiny) return stop;
            float along = Vector2.Dot(target - from, d / len);
            if (along <= 0f || along >= len) return stop;
            Vector2 nrm = new Vector2(-d.y, d.x) / len;
            float side = Vector2.Dot(target - from, nrm);
            float want = stray != null && e.Chance > 0 ? (float)b.SizeOf(b.Find(e.TargetId)).Edge(b.Cfg) : 0.30f;
            if (Mathf.Abs(side) >= want) return stop;

            float shift = Mathf.Min((want - Mathf.Abs(side)) * len / along, stray != null ? 0.20f : 0.40f);
            return ShotSpot.Level(end + nrm * (side > 0f ? -shift : shift));
        }





        internal static ShotSpot BandEnd(Battle b, ShotSpot from, Pos at, EventType next, int n)
        {
            Vector2 chest = ShotSpot.Chest(at).Flat, d = chest - from.Flat;
            if (d.sqrMagnitude < Tiny * Tiny) return ShotSpot.Chest(at);
            Vector2 nrm = new Vector2(-d.y, d.x).normalized;
            float u = (n * 0.6180339f) % 1f, side = u * 2f - 1f;
            BodySize body = b.SizeOf(b.UnitAt(at));
            float half = (float)body.Half, edge = (float)body.Edge(b.Cfg);
            float cells = next == EventType.ShotHit ? side * half
                : next == EventType.ShotMiss ? Mathf.Sign(side) * Mathf.Lerp(edge, Mathf.Max(edge, 0.5f), Mathf.Abs(side))
                : side * 0.5f;
            return ShotSpot.Level(chest + nrm * cells);
        }




        internal static float PelletWait(int k) { return (k % 3) * 0.012f; }


        internal static ShotPath OfPellet(BattleEvent e, ShotSpot muzzle)
        {
            return new ShotPath(e.HasStart ? ShotSpot.Chest(e.StartX / 1000f, e.StartY / 1000f) : muzzle, Stop(e), true);
        }





        internal static float[] PelletLands(List<BattleEvent> pellets, ShotSpot muzzle, List<int> ids, List<bool> hit, List<ShotSpot> chest, out float longest)
        {
            longest = 0f;
            var land = new float[ids.Count];
            for (int i = 0; i < land.Length; i++) land[i] = float.MaxValue;
            for (int k = 0; k < pellets.Count; k++)
            {
                float at = PelletWait(k) + OfPellet(pellets[k], muzzle).Fly;
                longest = Mathf.Max(longest, at);
                int o = ids.IndexOf(pellets[k].TargetId);
                if (o >= 0 && hit[o]) land[o] = Mathf.Min(land[o], at);
            }
            for (int i = 0; i < land.Length; i++) if (land[i] == float.MaxValue) land[i] = new ShotPath(muzzle, chest[i], true).Fly;
            return land;
        }
    }
}
