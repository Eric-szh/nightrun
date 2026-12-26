using System;

namespace NightRun.Rules
{

    public sealed class FestivalToy
    {
        public readonly string Id;

        public readonly bool OnlyOne;
        public FestivalToy(string id, bool onlyOne = false) { Id = id; OnlyOne = onlyOne; }
    }





    public static class Festival
    {

        public const string GiftId = "gift";


        public static readonly FestivalToy[] Toys =
        {
            new FestivalToy(Popper.ItemId),
            new FestivalToy(GiftFx.ItemId),
            new FestivalToy(SantaHatState.ItemId, onlyOne: true),
            new FestivalToy(CandyCane.ItemId),
        };


        public static bool InSeason(int month, int day) { return month == 12 && day >= 17 || month == 1 && day <= 2; }


        public static bool On(bool content, bool anyDate, int month, int day) { return content && Toys.Length > 0 && (anyDate || InSeason(month, day)); }





        public static string Open(ulong trip, ulong gift, Func<string, bool> have)
        {
            ulong own = Placements.Mix(trip, gift), least = ulong.MaxValue;
            string got = null;
            for (int i = 0; i < Toys.Length; i++)
            {
                ulong at = Placements.Mix(own, (ulong)i + 1);
                if (got != null && at >= least || Toys[i].OnlyOne && have(Toys[i].Id)) continue;
                least = at;
                got = Toys[i].Id;
            }
            return got;
        }
    }
}
