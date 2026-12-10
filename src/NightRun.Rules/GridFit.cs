using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public static class GridFit
    {

        public const int MaxW = 12;

        public const int MaxH = 24;

        public static void Fit(List<int[]> boxes, int baseW, int baseH, out int w, out int h, bool bothScans = true)
        {
            w = baseW; h = baseH;
            foreach (int[] b in boxes) { w = Math.Max(w, b[0]); h = Math.Max(h, b[1]); }
            int maxW = Math.Max(w, MaxW);
            while (!Fits(boxes, w, h, true) || (bothScans && !Fits(boxes, w, h, false)))
            {
                if (w < maxW) w++;
                else if (h < MaxH) h++;
                else return;
            }
        }






        public static bool[] BoxPlan(List<int[]> boxes, bool[] optional, int baseW, int baseH, out int w, out int h)
        {
            w = baseW; h = baseH;
            var drop = new bool[boxes.Count];
            var used = new bool[baseW, baseH];
            bool short_ = false;
            for (int k = 0; k < boxes.Count; k++)
            {
                int bw = boxes[k][0], bh = boxes[k][1];
                if (Place(used, baseW, baseH, bw, bh, true) || Place(used, baseW, baseH, bh, bw, true)) continue;
                if (optional[k]) drop[k] = true;
                else short_ = true;
            }
            if (!short_) return new bool[boxes.Count];
            var kept = new List<int[]>();
            for (int k = 0; k < boxes.Count; k++) if (!drop[k]) kept.Add(boxes[k]);
            Fit(kept, baseW, baseH, out w, out h, false);
            return drop;
        }


        public static bool Fits(List<int[]> boxes, int w, int h, bool rowFirst)
        {
            var used = new bool[w, h];
            foreach (int[] b in boxes)
                if (!Place(used, w, h, b[0], b[1], rowFirst)) return false;
            return true;
        }


        private static bool Place(bool[,] used, int w, int h, int bw, int bh, bool rowFirst)
        {
            int outer = rowFirst ? h : w, inner = rowFirst ? w : h;
            for (int o = 0; o < outer; o++)
                for (int i = 0; i < inner; i++)
                {
                    int x = rowFirst ? i : o, y = rowFirst ? o : i;
                    if (x + bw > w || y + bh > h || !Free(used, x, y, bw, bh)) continue;
                    for (int a = 0; a < bw; a++) for (int c = 0; c < bh; c++) used[x + a, y + c] = true;
                    return true;
                }
            return false;
        }

        private static bool Free(bool[,] used, int x, int y, int bw, int bh)
        {
            for (int a = 0; a < bw; a++) for (int c = 0; c < bh; c++) if (used[x + a, y + c]) return false;
            return true;
        }
    }
}
