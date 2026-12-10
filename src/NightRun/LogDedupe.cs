using System.Collections.Generic;

namespace NightRun
{




    internal static class LogDedupe
    {
        private static readonly Dictionary<string, string> _last = new Dictionary<string, string>();


        public static bool Changed(string slot, string text)
        {
            string was;
            if (_last.TryGetValue(slot, out was) && was == text) return false;
            _last[slot] = text;
            return true;
        }
    }
}
