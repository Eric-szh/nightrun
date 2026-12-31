using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightRun
{

    internal static class StrikeShots
    {
        private const float Back = 2f, Side = 0.42f, Eye = 1.36f, Chest = 0.82f;

        internal static float Facing(Vector3 me, Vector3 him) { return Mathf.Atan2(him.x - me.x, him.z - me.z) * Mathf.Rad2Deg; }


        internal static Shot3D Shoulder(Vector3 me, Vector3 him, float scale, float turn = 0f)
        {
            float a = (Facing(me, him) + turn) * Mathf.Deg2Rad;
            var ahead = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var right = new Vector3(ahead.z, 0f, -ahead.x);
            Vector3 eye = me - ahead * Back + right * Side + Vector3.up * Eye, at = me + ahead * Vector3.Distance(me, him) + Vector3.up * Chest, v = at - eye;
            return new Shot3D
            {
                At = at, Yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, Pitch = Mathf.Asin(-v.y / v.magnitude) * Mathf.Rad2Deg,
                Ppu = 96f * scale, Near = 1f / v.magnitude, Solid = 1f, Shift = new Vector2(42f, -14f) * scale,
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


        internal static Shot3D High(List<Vector3> feet, float yaw, float scale, float wide)
        {
            const float left = 40f, up = 50f, down = 32f;
            Vector3 at = Vector3.up * (Tall / 2f);
            foreach (Vector3 f in feet) at += f / feet.Count;
            var s = new Shot3D { At = at, Yaw = yaw, Pitch = 31f, Ppu = 100f * scale, Near = 1f / 6.5f, Solid = 1f };
            return Fit(s, feet, Rect.MinMaxRect(left - wide / 2f, down - 135f, wide / 2f - left, 135f - up), scale);
        }

        private const float SidePpu = 104f, SideEye = 0.8f;
        private const float Tall = 1.75f;


        private static Shot3D Fit(Shot3D s, List<Vector3> feet, Rect room, float scale)
        {
            var points = new List<Vector3>();
            foreach (Vector3 f in feet) { points.Add(f); points.Add(f + Vector3.up * Tall); }
            s.Shift = Vector2.zero;
            Vector2 lo = Vector2.zero, hi = Vector2.zero;
            for (int i = 0; i < 60; i++)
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
            return rooms.Select(room => Fit(side, new List<Vector3> { me - half, him + half }, room, scale)).OrderByDescending(s => s.Ppu).First();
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
