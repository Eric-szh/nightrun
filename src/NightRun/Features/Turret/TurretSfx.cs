using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static class TurretSfx
    {

        private static readonly Dictionary<string, string> Borrowed = new Dictionary<string, string>
        {
            { "turret_speaker", "PING_SONAR" }, { "turret_marker", "scanner_activate" }, { "rat_release", "rat_happy" },
        };


        internal static string IdOf(string source, string key)
        {
            string id;
            return source == NightRunMod.Id && key != null && Borrowed.TryGetValue(key, out id) ? id : null;
        }

#if !NR_RELEASE

        internal static List<string> DevAll() { return new List<string>(Borrowed.Values) { "metal_machine_drop", "metal_machine_drag", Own("turret_down"), Own("turret_laser"), Own("rat_bite") }; }
#endif


        private static readonly string TurretKind = NightRunMod.Id + ":" + TurretBuild.AllyName, RatKind = NightRunMod.Id + ":" + RatPackLink.AllyName, RatPartKind = NightRunMod.Id + ":" + RatPackLink.PartName;

        private static string Own(string key) { return ModHelper.GetSoundIdentifier(NightRunMod.Id, key); }


        internal static bool Bites(Unit who) { return who != null && (who.Pest || who.Kind == RatKind || who.Kind == RatPartKind); }


        internal static bool Metal(Unit who) { return who != null && who.Kind == TurretKind; }


        internal static string IdOf(BattleEvent e, Unit who)
        {
            if (!Metal(who)) return null;
            switch (e.Type)
            {
                case EventType.AllyPlaced: return "metal_machine_drop";
                case EventType.AllyTaken: return "metal_machine_drag";
                case EventType.UnitDown: return Own("turret_down");
                default: return null;
            }
        }
    }
}
