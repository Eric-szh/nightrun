using System;
using System.Collections.Generic;

namespace NightRun
{

    internal static class Electronics
    {
        public const string Common = "common_electronic", Rare = "rare_electronic", Hyper = "hypertech_electronic";

        public static bool Is(GameItem item) { return item.identifier == Common || item.identifier == Rare || item.identifier == Hyper; }

        public static string Name(string material) { return GameText.Item("item_" + material + "_name"); }


        private static List<GameItem> Stacks(string material, GameItem first)
        {
            var list = new List<GameItem>();
            if (first != null && first.identifier == material && first.parentInventory != null && GeneralHelper.IsItemEffectivelyOwned(first)) list.Add(first);
            foreach (GameItem it in MyArm.Everything())
                if (it != null && it.identifier == material && it.parentInventory != null && !list.Contains(it) && GeneralHelper.IsItemOwned(it)) list.Add(it);
            return list;
        }

        public static int Owned(string material)
        {
            int n = 0;
            foreach (GameItem it in Stacks(material, null)) n += Math.Max(1, it.unitCount);
            return n;
        }


        internal static int Take(string material, GameItem first, int need)
        {
            int left = need;
            foreach (GameItem it in Stacks(material, first))
            {
                if (left <= 0) break;
                int units = Math.Max(1, it.unitCount);
                if (units > left) { it.SetUnitCount(units - left); left = 0; }
                else { it.Destroy(); left -= units; }
            }
            return need - left;
        }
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
