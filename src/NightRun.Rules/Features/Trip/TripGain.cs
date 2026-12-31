using System;

namespace NightRun.Rules
{

    public struct GainFacts
    {

        public long Start;

        public long Goods, Own;

        public long SentGoods, SentOwn;

        public long Lost;
        public long Fee, Bounty;

        public long Cash;
    }


    public struct TripGain
    {
        public readonly long Haul, Lost, Used, Fee, Bounty, Cash;

        public TripGain(GainFacts f)
        {
            long gone = f.Start - f.Own - f.SentOwn;

            Haul = f.Goods + f.SentGoods + Math.Max(0, -gone);
            gone = Math.Max(0, gone);
            Lost = Math.Min(f.Lost, gone);
            Used = gone - Lost;
            Fee = f.Fee; Bounty = f.Bounty; Cash = f.Cash;
        }

        public long Total { get { return Haul - Lost - Used - Fee + Bounty + Cash; } }
    }
}
