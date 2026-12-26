namespace NightRun.Rules
{




    public static class LineHead
    {

        public const string Never = "，。、；：？！）】》」』〉”’";





        public static int Hang(string[] layers)
        {
            int removed = 0;
            string seen = layers[0];

            for (int k = Count(seen) - 1; k >= 0; k--)
            {
                int at = NewLine(seen, k), j = Next(seen, at + 1), n = 0;
                while (j < seen.Length && Never.IndexOf(seen[j]) >= 0) { n++; j = Next(seen, j + 1); }
                if (n == 0) continue;
                bool empty = j >= seen.Length || seen[j] == '\n';
                for (int i = 0; i < layers.Length; i++) layers[i] = Move(layers[i], NewLine(layers[i], k), n, empty);
                seen = layers[0];
                if (empty) removed++;
            }
            return removed;
        }


        public static int Width(string line)
        {
            int n = 0;
            for (int i = Next(line, 0); i < line.Length; i = Next(line, i + 1)) n++;
            return n;
        }


        private static int Next(string s, int i)
        {
            while (i < s.Length && s[i] == '<')
            {
                int close = s.IndexOf('>', i);
                if (close < 0) break;
                i = close + 1;
            }
            return i;
        }

        private static int Count(string s)
        {
            int n = 0;
            foreach (char c in s) if (c == '\n') n++;
            return n;
        }


        private static int NewLine(string s, int k)
        {
            for (int i = 0; i < s.Length; i++) if (s[i] == '\n' && k-- == 0) return i;
            return -1;
        }


        private static string Move(string s, int at, int n, bool drop)
        {
            if (at < 0) return s;
            if (drop) return s.Remove(at, 1);
            int j = at + 1;
            while (n-- > 0)
            {
                j = Next(s, j);
                if (j >= s.Length || s[j] == '\n') return s;
                j++;
            }
            return s.Remove(at, 1).Insert(j - 1, "\n");
        }
    }
}
