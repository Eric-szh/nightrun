using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    internal static class RowPairs
    {

        internal static Row And(this Row row, params object[] pairs)
        {
            for (int i = 0; i < pairs.Length; i += 2) row[(string)pairs[i]] = pairs[i + 1];
            return row;
        }
    }
}
