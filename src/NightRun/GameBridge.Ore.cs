using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {

        public static bool TryMeleeClass(string id, out WeaponClass cls) { return Melee.TryGetValue(id, out cls); }
    }
}
