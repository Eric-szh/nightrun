using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static class Electronics
    {
        public const string Common = UpgradeCost.Common, Rare = UpgradeCost.Rare, Hyper = UpgradeCost.Hyper;

        private static int Rank(string id) { return id == Common ? 1 : id == Rare ? 2 : id == Hyper ? 3 : 0; }


        internal static bool StandsFor(string dragged, string need) { return Rank(need) > 0 && Rank(dragged) > Rank(need); }
    }


    internal static class MachineSound
    {
#if !NR_RELEASE

        internal static readonly List<string> DevHeard = new List<string>();
#endif

        private static void Logged(string name)
        {
#if !NR_RELEASE
            DevHeard.Add(name);
#endif
            ProbeLog.Line("[升级图] 声音 " + name);
        }


        internal static void Play(string name)
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.TryPlayOne(new[] { name });
            Logged(name);
        }


        internal static void Ratchet()
        {
            EmporiumAudioPlayer p = EmporiumAudioPlayer.Instance;
            if (p == null || p.ratchet == null) return;
            p.ratchet.Play();
            Logged("ratchet");
        }
    }
}
