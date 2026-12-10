namespace NightRun.Rules
{
    public sealed partial class Battle
    {




        public static bool IsComrade(Unit a, Unit b)
        {
            return a != null && b != null && a != b && !a.IsAlly && !b.IsAlly && !a.Pest && !b.Pest
                   && a.Identity == b.Identity && a.FactionId == b.FactionId;
        }
    }
}
