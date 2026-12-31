using UnityEngine;

namespace NightRun
{




    internal struct Shot3D
    {

        internal Vector3 At;
        internal float Yaw, Pitch;

        internal float Ppu;

        internal float Near;

        internal float Solid;

        internal Vector2 Shift;

        private const float BoardPitch = 55f;

        private const float DarkFar = 18f;


        internal static Shot3D Board(Vector3 at, float ppu) { return new Shot3D { At = at, Pitch = BoardPitch, Ppu = ppu }; }


        internal bool OnBoard { get { return Near == 0f && Solid == 0f; } }

        internal Vector3 Forward { get { float y = Yaw * Mathf.Deg2Rad, p = Pitch * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(y) * Mathf.Cos(p), -Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p)); } }
        internal Vector3 Right { get { float y = Yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(y), 0f, -Mathf.Sin(y)); } }
        internal Vector3 Up { get { return Vector3.Cross(Forward, Right); } }

        private float HighBy { get { return Mathf.Lerp(1f / Mathf.Cos(BoardPitch * Mathf.Deg2Rad), 1f, Solid); } }
        private float DeepBy { get { return Mathf.Lerp(1f / Mathf.Sin(BoardPitch * Mathf.Deg2Rad), 1f, Solid); } }


        internal Vector3 Local(Vector3 p) { return new Vector3(p.x - At.x, (p.y - At.y) * HighBy, (p.z - At.z) * DeepBy); }

        internal static Shot3D Mix(Shot3D a, Shot3D b, float t)
        {
            return new Shot3D
            {
                At = Vector3.LerpUnclamped(a.At, b.At, t), Yaw = Mathf.LerpUnclamped(a.Yaw, b.Yaw, t), Pitch = Mathf.LerpUnclamped(a.Pitch, b.Pitch, t),
                Ppu = Mathf.Exp(Mathf.LerpUnclamped(Mathf.Log(a.Ppu), Mathf.Log(b.Ppu), t)), Near = Mathf.LerpUnclamped(a.Near, b.Near, t),
                Solid = Mathf.LerpUnclamped(a.Solid, b.Solid, t), Shift = Vector2.LerpUnclamped(a.Shift, b.Shift, t),
            };
        }


        internal Matrix4x4 Matrix(int w, int h)
        {
            Vector3 r = Right, u = Up, d = Forward;
            var row3 = new Vector4(Near * d.x, Near * d.y, Near * d.z, 1f);
            var m = new Matrix4x4();
            m.SetRow(0, new Vector4(r.x, r.y, r.z, 0f) * (Ppu * 2f / w) + row3 * (Shift.x * 2f / w));
            m.SetRow(1, new Vector4(u.x, u.y, u.z, 0f) * (Ppu * 2f / h) + row3 * (Shift.y * 2f / h));
            m.SetRow(2, row3 - new Vector4(0f, 0f, 0f, 0.06f));
            m.SetRow(3, row3);
            return m;
        }


        internal Vector3 Project(Vector3 p)
        {
            Vector3 v = Local(p);
            float w = 1f + Near * Vector3.Dot(v, Forward);
            return new Vector3(Ppu * Vector3.Dot(v, Right) / w + Shift.x, Ppu * Vector3.Dot(v, Up) / w + Shift.y, w);
        }


        internal Vector3 Back(Vector2 p, float w) { return At + Forward * ((w - 1f) / Near) + Right * ((p.x - Shift.x) * w / Ppu) + Up * ((p.y - Shift.y) * w / Ppu); }


        internal float Far(Vector3 foot)
        {
            Vector3 v = Local(foot), d = Forward;
            return 2f * (v.x * d.x + v.z * d.z) + Near * (v.x * v.x + v.z * v.z);
        }


        internal bool Sees(Vector3 at, Vector3 outward)
        {
            return Vector3.Dot(Local(at) * Near + Forward, new Vector3(outward.x, outward.y / HighBy, outward.z / DeepBy)) < 0f;
        }


        internal float Lit(Vector3 p)
        {
            return Mathf.Lerp(1f, Mathf.Clamp01(1.05f - Mathf.Max(0f, Vector3.Dot(Local(p), Forward)) / DarkFar), Solid);
        }
    }
}
