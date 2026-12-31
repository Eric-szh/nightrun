using System.Collections.Generic;

namespace NightRun
{

    internal sealed class EndResult
    {

        internal bool Down;

        internal bool Shown;

        internal int Loot;

        internal int AbandonLost = -1;

        internal int LostGear;
        internal long LostWorth;

        internal int ScarfSaved;

        internal long HomeStolen;

        internal bool ScarfHome;

        internal string Cut;

        internal IReadOnlyList<string> Left = new string[0];

        internal bool Shed;


        internal string ExitGoodsClass;
        internal int ExitGoodsGot, ExitGoodsLost;

        internal bool PerfectMenlu;

        internal int WoundPoints, WoundNow;

        internal bool KitKept;


        internal int BountyHeads, BountyPaid, BountyEach = -1;

        internal int ThievesKilled, MercsDown;


        internal readonly List<HandOption> CareGuns = new List<HandOption>();
    }
}
