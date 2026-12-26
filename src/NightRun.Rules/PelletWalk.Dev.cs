#if !NR_RELEASE
namespace NightRun.Rules
{

    public static class PelletTally
    {
        public static int Walks, Enumerations, Pairs;
    }

    internal sealed partial class PelletWalk
    {
        static partial void TallyWalk() { PelletTally.Walks++; }
        static partial void TallyPair() { PelletTally.Pairs++; }
        static partial void TallyEnumeration() { PelletTally.Enumerations++; }
    }
}
#endif
