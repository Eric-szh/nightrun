using NightRun.Rules;

namespace NightRun
{
    internal static partial class BattleView
    {

        private static bool AllyHit(BattleEvent e)
        {
            return Battle.IsComrade(_b.Find(e.UnitId), _b.Find(e.TargetId));
        }
    }
}
