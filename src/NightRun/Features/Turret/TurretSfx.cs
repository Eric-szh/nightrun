using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static class TurretSfx
    {

        private static readonly Dictionary<string, string> Borrowed = new Dictionary<string, string>
        {
            { "turret_place", "metal_machine_drop" }, { "turret_back", "metal_machine_drag" }, { "turret_speaker", "PING_SONAR" }, { "turret_marker", "scanner_activate" }, { "rat_release", "rat_happy" },
        };


        internal const string Mend = "turret_mend";


        internal static string IdOf(string source, string key)
        {
            string id;
            return source == NightRunMod.Id && Borrowed.TryGetValue(key, out id) ? id : ModHelper.GetSoundIdentifier(source, key);
        }

#if !NR_RELEASE

        internal static List<string> DevAll() { return new List<string>(Borrowed.Values) { ModHelper.GetSoundIdentifier(NightRunMod.Id, "turret_down"), ModHelper.GetSoundIdentifier(NightRunMod.Id, "turret_laser"), ModHelper.GetSoundIdentifier(NightRunMod.Id, "turret_shield"), ModHelper.GetSoundIdentifier(NightRunMod.Id, "turret_walk"), ModHelper.GetSoundIdentifier(NightRunMod.Id, "rat_bite") }; }
#endif

        private static readonly string RatKind = NightRunMod.Id + ":" + RatPackLink.AllyName, RatPartKind = NightRunMod.Id + ":" + RatPackLink.PartName;


        internal static bool Bites(Unit who) { return who != null && (who.Pest || who.Kind == RatKind || who.Kind == RatPartKind); }
    }
}
