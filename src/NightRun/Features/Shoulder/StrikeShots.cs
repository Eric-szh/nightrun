using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightRun
{

    internal static class StrikeShots
    {
        private const float Back = 2f, Side = 0.42f, Eye = 1.36f, Chest = 0.82f;

        internal static float Facing(Vector3 me, Vector3 him) { return Mathf.Atan2(him.x - me.x, him.z - me.z) * Mathf.Rad2Deg; }

        private const float FullSize = 4.06f;


        internal static Shot3D Shoulder(Vector3 me, Vector3 him, float scale, float turn = 0f)
        {
            float a = (Facing(me, him) + turn) * Mathf.Deg2Rad;
            var ahead = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var right = new Vector3(ahead.z, 0f, -ahead.x);
            Vector3 eye = me - ahead * Back + right * Side + Vector3.up * Eye, at = me + ahead * Vector3.Distance(me, him) + Vector3.up * Chest, v = at - eye;
            return new Shot3D
            {
                At = at, Yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, Pitch = Mathf.Asin(-v.y / v.magnitude) * Mathf.Rad2Deg,
                Ppu = 96f * Mathf.Min(1f, FullSize / v.magnitude) * scale, Near = 1f / v.magnitude, Solid = 1f, Shift = new Vector2(42f, -14f) * scale,
            };
        }


        internal static float SideYaw(float facing, System.Func<float, float> blocked)
        {
            float a = Mathf.DeltaAngle(0f, facing - 90f), b = Mathf.DeltaAngle(0f, facing + 90f);
            if (Mathf.Abs(Mathf.Abs(a) - Mathf.Abs(b)) > 1f) return Mathf.Abs(a) < Mathf.Abs(b) ? a : b;
            return blocked != null && blocked(b) < blocked(a) ? b : a;
        }


        internal static Shot3D Beside(Vector3 me, Vector3 him, float gap, System.Func<float, float> blocked, float scale, float wide)
        {
            return new Shot3D
            {
                At = (me + him) / 2f + Vector3.up * SideEye, Yaw = SideYaw(Facing(me, him), blocked), Pitch = Mathf.Min(38f, 14f + 9f * Mathf.Max(0f, gap - 1.5f)),
                Ppu = SidePpu * Mathf.Min(1f, (wide / SidePpu - 2f) / gap) * scale, Near = 1f / 4.5f, Solid = 1f, Shift = new Vector2(0f, -24f) * scale,
            };
        }


        private static float ByGap(Vector3 me, Vector3 him, float near, float far) { return Mathf.Lerp(near, far, Mathf.InverseLerp(2f, 7f, Vector3.Distance(me, him))); }


        private static float AboveOff(Vector3 me, Vector3 him) { return ByGap(me, him, 30f, 18f); }

        internal static float AboveYaw(Vector3 me, Vector3 him) { return Mathf.DeltaAngle(0f, Facing(me, him) - AboveOff(me, him)); }





        internal static Shot3D Above(Vector3 me, Vector3 him, IEnumerable<Vector3> others, float scale, float wide)
        {
            const float big = 1.65f, knee = 0.55f;
            float pitch = ByGap(me, him, 34f, 21f), deep = Vector3.Distance(me, him) * Mathf.Cos(pitch * Mathf.Deg2Rad) * Mathf.Cos(AboveOff(me, him) * Mathf.Deg2Rad);
            var s = new Shot3D { At = him + Vector3.up * (Tall / 2f), Yaw = AboveYaw(me, him), Pitch = pitch, Ppu = 84f * scale, Near = 1f / Mathf.Max(4.5f, deep * big / (big - 1f)), Solid = 1f };
            List<Vector3> points = Whole(others.Concat(new[] { him }));
            points.Add(me + Vector3.up * knee); points.Add(me + Vector3.up * Tall);
            return Fit(s, points, new Rect(40f - wide / 2f, 58f - 135f, wide - 80f, 270f - 58f - 48f), scale);
        }


        internal static Shot3D High(List<Vector3> feet, float yaw, float scale, float wide)
        {
            Vector3 at = Vector3.up * (Tall / 2f);
            foreach (Vector3 f in feet) at += f / feet.Count;
            var s = new Shot3D { At = at, Yaw = yaw, Pitch = 31f, Ppu = 100f * scale, Near = 1f / 6.5f, Solid = 1f };
            return Fit(s, Whole(feet), new Rect(40f - wide / 2f, 32f - 135f, wide - 80f, 270f - 32f - 50f), scale);
        }

        private const float SidePpu = 104f, SideEye = 0.8f;
        private const float Tall = 1.75f;


        private static List<Vector3> Whole(IEnumerable<Vector3> feet) { return feet.SelectMany(f => new[] { f, f + Vector3.up * Tall }).ToList(); }


        private static Shot3D Fit(Shot3D s, List<Vector3> points, Rect room, float scale)
        {
            s.Shift = Vector2.zero;
            Vector2 lo = Vector2.zero, hi = Vector2.zero;

            for (int i = 0; i < 200; i++)
            {
                lo = Vector2.one * float.MaxValue; hi = -lo;
                foreach (Vector3 p in points) { Vector3 q = s.Project(p) / scale; lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                if (hi.x - lo.x <= room.width && hi.y - lo.y <= room.height) break;
                s.Ppu *= 0.98f;
            }
            s.Shift = (room.center - (lo + hi) / 2f) * scale;
            return s;
        }


        internal static Shot3D Talk(Shot3D side, Vector3 me, Vector3 him, IEnumerable<Rect> rooms, float scale)
        {
            side.Ppu = SidePpu * scale;
            Vector3 half = (him - me).normalized * 0.5f;
            return rooms.Select(room => Fit(side, Whole(new[] { me - half, him + half }), room, scale)).OrderByDescending(s => s.Ppu).First();
        }


        internal static float Between(float a, float b)
        {
            float d = Mathf.DeltaAngle(a, b);
            return Mathf.Abs(d) > 130f ? 0f : Mathf.DeltaAngle(0f, a + d / 2f);
        }


        internal static float CloseYaw(float yaw) { return yaw < 0f ? -24f : 24f; }


        internal static Shot3D Close(Vector3 him, float scale, float yaw)
        {
            return new Shot3D { At = him + new Vector3(0f, 0.62f, -0.25f), Yaw = CloseYaw(yaw), Pitch = 26f, Ppu = 112f * scale, Near = 1f / 9f, Solid = 1f };
        }
    }
}
