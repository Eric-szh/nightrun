using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class TripFacts
    {

        public readonly Dictionary<string, int> Rep = new Dictionary<string, int>();
        public bool BossCleared;
        public int Day;
        public RunDifficulty Difficulty;

        public string Jobs;

        public int RepOf(string faction) { int v; return Rep.TryGetValue(faction, out v) ? v : 0; }


        public string Key()
        {
            var parts = new List<string>();
            foreach (KeyValuePair<string, int> kv in Rep) parts.Add(kv.Key + "=" + kv.Value);
            parts.Sort(string.CompareOrdinal);
            return string.Join(",", parts.ToArray()) + "|" + BossCleared + "|" + Day + "|" + Difficulty + (Jobs == null ? "" : "|" + Jobs);
        }
    }
}
