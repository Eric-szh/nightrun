namespace NightRun
{




    internal static class FigureWounds
    {
        private static readonly string[] Splat = { ".##..", "####+", "+####", ".+##+", "..#..", "..+.." };
        private static readonly string[] Big = { "..##...", ".#####.", "######+", "+#####+", ".+###+.", "..##...", "..+#...", "...+..." };
        private static readonly string[] Small = { ".#.", "###", "+#+", ".+." };
        private static readonly string[] Drip = { "###", "##+", "#+.", "#..", "+.." };

        private static readonly string[] Hole = { "**....**..*", ".*o*.*oo**.", "..*oopooo*.", "*ooopPppo*.", ".*opPPPpoo*", "..*opPpoo*.", ".*oo*op*oo*", "**o*.*o*.**", ".**...**..." };
        private static readonly string[] Shard = { "**..", "*oo*", ".*o*", "..**" };

        private struct Mark
        {
            internal string Part; internal string[] Art; internal double X, Y;
            internal Mark(string part, string[] art, double x, double y) { Part = part; Art = art; X = x; Y = y; }
        }


        private static readonly Mark[][] Blood =
        {
            new[] { new Mark("torso", Big, -1, -10), new Mark("head", Drip, 4, -15), new Mark("thigh", Splat, -5, 0.5), new Mark("uarm", Small, 1, -1.5) },
            new[] { new Mark("torso", Big, -5, -12), new Mark("head", Drip, 4, -16), new Mark("legR", Splat, -1.5, 3), new Mark("farmR", Small, 2, -1) },
            new[] { new Mark("torso", Big, -3.5, -14), new Mark("head", Drip, 3.5, -14), new Mark("legL", Splat, -2.5, 2), new Mark("farmL", Small, -8, -1) },
        };
        private static readonly Mark[][] Cracks =
        {
            new[] { new Mark("torso", Hole, -3, -10), new Mark("uarm", Shard, 0, -3.5) },
            new[] { new Mark("torso", Hole, -6, -15), new Mark("uarmR", Shard, 1, -2), new Mark("uarmL", Shard, -6, -2) },
            new[] { new Mark("torso", Hole, -5.5, -16) },
        };

        internal static void Paint(int facing, string name, FigureParts.Piece p, bool bloody, bool cracked)
        {
            if (cracked) Put(Cracks[facing], name, p);
            if (bloody) Put(Blood[facing], name, p);
        }


        private static void Put(Mark[] marks, string name, FigureParts.Piece p)
        {
            foreach (Mark m in marks)
            {
                if (m.Part != name) continue;
                int x0 = (int)(p.A[0] + m.X), y0 = (int)(p.A[1] + m.Y);
                for (int j = 0; j < m.Art.Length; j++)
                    for (int i = 0; i < m.Art[j].Length; i++)
                    {
                        uint c = Color(m.Art[j][i]);
                        if (c != 0 && p.Get(x0 + i, y0 + j) != 0) p.Put(x0 + i, y0 + j, c);
                    }
            }
        }

        private static uint Color(char c)
        {
            switch (c)
            {
                case '#': return FigureParts.Rgb(0x8e, 0x26, 0x2e);
                case '+': return FigureParts.Rgb(0x5c, 0x18, 0x2c);
                case '*': return FigureParts.Rgb(0xe8, 0xe4, 0xd6);
                case 'o': return FigureParts.Ink;
                case 'P': return FigureParts.Rgb(0xd8, 0xa8, 0x48);
                case 'p': return FigureParts.Rgb(0x9a, 0x6e, 0x30);
                default: return 0;
            }
        }
    }
}
