using UnityEngine;

namespace NightRun
{
    internal static partial class BattleView
    {
        private const float TurnPer90 = 0.2f;
        private static float TurnExtra(float from, float to) { return TurnPer90 * Mathf.Abs(Mathf.DeltaAngle(from, to)) / 90f; }

        private static float Ease(float x) { return Mathf.SmoothStep(0f, 1f, x); }
        private static float Ease5(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (x * 6f - 15f) + 10f); }





        private abstract class StrikeMove
        {
            internal static readonly StrikeMove Full = new FullMove(), Quick = new QuickMove();

            private const float NearAt = 0.4f;
            protected static float NearBy(float gone) { return (gone - NearAt) / (1f - NearAt); }
            protected static float NearOff(float had, float gone) { return had - gone / (1f - NearAt); }


            internal virtual StrikeAsk Frames(StrikeAsk ask) { return ask; }


            internal virtual bool Fades { get { return false; } }


            internal abstract float InFor(StrikeAsk ask, float yaw);

            internal virtual float PushFor { get { return 0.35f; } }
            internal abstract float TurnFor(float from, float to);

            internal abstract float OutFor(float from);


            internal abstract Shot3D In(StrikeAsk ask, Shot3D from, Shot3D close, Shot3D hold, float t, float all);
            internal abstract Shot3D Turn(Shot3D from, Shot3D to, float t, float all);
            internal abstract Shot3D Out(Shot3D from, Shot3D board, float t, float all);


            internal abstract float InAlpha(float t, float all);
            internal abstract float TurnAlpha(float had, float t);
            internal abstract float OutAlpha(float had, float t, float all);


            internal abstract float NearIn(float t, float all);
            internal abstract float NearTurn(float had, float t, float all);
            internal abstract float NearOut(float had, float t, float all);

            internal abstract float TellAt { get; }


            internal abstract float Grown(float t, float all);


            internal abstract float Smear { get; }


            internal abstract void Swings(float yaw, out float lo, out float hi);
        }


        private sealed class FullMove : StrikeMove
        {
            private const float CloseFor = 0.62f, FadeFor = 0.12f;

            internal override float InFor(StrikeAsk ask, float yaw)
            {
                return ask.Shoulder ? 1f : ask.High ? 0.5f : (ask.Runs ? SideRunIn : SideIn) + TurnExtra(0f, yaw);
            }
            internal override float TurnFor(float from, float to) { return 0.32f + 0.16f * Mathf.Abs(Mathf.DeltaAngle(from, to)) / 90f; }
            internal override float OutFor(float from) { return 0.4f + TurnExtra(from, 0f); }

            internal override Shot3D In(StrikeAsk ask, Shot3D from, Shot3D close, Shot3D hold, float t, float all)
            {
                if (!ask.Shoulder) return Shot3D.Mix(from, hold, Ease5(t / all));
                close.Ppu *= 1f + 6f / 112f * Ease((t - 0.15f) / 0.6f);
                return Shot3D.Mix(Shot3D.Mix(from, close, Ease5(t / 0.42f)), hold, Swung(t, all));
            }
            internal override Shot3D Turn(Shot3D from, Shot3D to, float t, float all) { return Shot3D.Mix(from, to, Ease5(t / all)); }
            internal override Shot3D Out(Shot3D from, Shot3D board, float t, float all)
            {
                Shot3D s = Shot3D.Mix(from, board, Ease5(t / all));
                if (t < 0.3f) s.Ppu *= 1f + 0.04f * (1f - Ease(t / 0.3f)) * Ease(t / 0.05f);
                return s;
            }

            internal override float InAlpha(float t, float all) { return Mathf.Clamp01(t / FadeFor); }
            internal override float TurnAlpha(float had, float t) { return 1f; }
            internal override float OutAlpha(float had, float t, float all) { return Mathf.Clamp01((all - t) / FadeFor); }

            internal override float NearIn(float t, float all) { return NearBy(Swung(t, all)); }
            internal override float NearTurn(float had, float t, float all) { return 1f; }
            internal override float NearOut(float had, float t, float all) { return NearOff(had, Ease5(t / all)); }
            internal override float TellAt { get { return 1f; } }
            internal override float Grown(float t, float all) { return Ease((t - CloseFor) / (all - CloseFor)); }
            internal override float Smear { get { return 3f; } }

            internal override void Swings(float yaw, out float lo, out float hi)
            {
                float near = StrikeShots.CloseYaw(yaw);
                lo = Mathf.Min(0f, near, yaw); hi = Mathf.Max(0f, near, yaw);
            }


            private static float Swung(float t, float all) { return Ease5((t - CloseFor) / (all - CloseFor)); }
        }


        private sealed class QuickMove : StrikeMove
        {
            private const float FadeIn = 0.15f, FadeOut = 0.16f;
            private const float InFrom = 0.95f;
            private const float TurnLeast = 0.45f, TurnPer = 0.4f, TurnMost = 1f;

            internal override StrikeAsk Frames(StrikeAsk ask) { return ask.Shoulder && ModSettings.QuickHigh ? FromAbove(ask) : ask; }
            internal override bool Fades { get { return true; } }

            internal override float InFor(StrikeAsk ask, float yaw) { return FadeIn; }
            internal override float PushFor { get { return 0f; } }
            internal override float TurnFor(float from, float to) { return Mathf.Min(TurnMost, TurnLeast + TurnPer * Mathf.Abs(Mathf.DeltaAngle(from, to)) / 90f); }
            internal override float OutFor(float from) { return FadeOut; }

            internal override Shot3D In(StrikeAsk ask, Shot3D from, Shot3D close, Shot3D hold, float t, float all) { hold.Ppu *= Mathf.Lerp(InFrom, 1f, Ease5(t / all)); return hold; }
            internal override Shot3D Turn(Shot3D from, Shot3D to, float t, float all) { return Shot3D.Mix(from, to, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / all), 4f)); }
            internal override Shot3D Out(Shot3D from, Shot3D board, float t, float all) { return from; }

            internal override float InAlpha(float t, float all) { return Ease(t / all); }
            internal override float TurnAlpha(float had, float t) { return Mathf.Lerp(had, 1f, Ease(t / FadeIn)); }
            internal override float OutAlpha(float had, float t, float all) { return had * (1f - Ease(t / all)); }

            internal override float NearIn(float t, float all) { return 1f; }
            internal override float NearTurn(float had, float t, float all) { return had > 0f ? 1f : NearBy(Ease5(t / all)); }
            internal override float NearOut(float had, float t, float all) { return had; }
            internal override float TellAt { get { return 0.7f; } }
            internal override float Grown(float t, float all) { return 1f; }
            internal override float Smear { get { return 0f; } }

            internal override void Swings(float yaw, out float lo, out float hi) { lo = hi = yaw; }
        }
    }
}
