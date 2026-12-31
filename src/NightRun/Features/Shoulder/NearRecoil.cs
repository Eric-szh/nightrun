using UnityEngine;

namespace NightRun
{




    internal sealed class NearRecoil
    {
        private const float BackBy = 17f, RiseBy = 4.5f, RiseMost = 9f, PushBy = 0.9f;
        private const float BackFor = 0.055f, RiseFor = 0.16f, PushFor = 0.03f, NodFor = 0.08f;
        private const float Plain = 18f;


        internal float Back { get; private set; }
        internal float Push { get; private set; }
        internal float Nod { get; private set; }
        internal float Rise { get; private set; }
        internal float Lean { get { return Push * 0.35f; } }

        internal void Fire(int recoil)
        {
            float k = Mathf.Clamp(Mathf.Pow(recoil / Plain, 0.7f), 0.12f, 2f);
            Back += BackBy * k;
            Rise = Mathf.Min(RiseMost * Mathf.Max(1f, k), Rise + RiseBy * k);
        }

        internal void Tick(float dt)
        {
            Push = Mathf.Lerp(Push, Back * PushBy, 1f - Mathf.Exp(-dt / PushFor));
            Nod = Mathf.Lerp(Nod, Push * 0.6f, 1f - Mathf.Exp(-dt / NodFor));
            Back *= Mathf.Exp(-dt / BackFor);
            Rise *= Mathf.Exp(-dt / RiseFor);
        }
    }
}
