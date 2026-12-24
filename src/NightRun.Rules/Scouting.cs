using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightRun.Rules
{





    public static partial class Scouting
    {

        public static ulong RoomSeed(ulong tripSeed, int nodeId)
        {
            return Placements.Mix(tripSeed ^ 0x5C0D7EA5UL, (ulong)(nodeId + 1));
        }


        public static string SeedText(ulong seed) { return seed.ToString(CultureInfo.InvariantCulture); }

        public static ulong? ParseSeed(string s)
        {
            ulong v;
            return !string.IsNullOrEmpty(s) && ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : (ulong?)null;
        }
    }
}
