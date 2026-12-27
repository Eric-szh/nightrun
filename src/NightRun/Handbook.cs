using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static class Handbook
    {
        public const string Id = "nightrun.handbook";

        private static readonly PaperBook Book = new PaperBook("nightrun.handbook", "手册");

        public static bool IsOpen { get { return Book.IsOpen; } }
        public static int Page { get { return Book.Page; } }

        internal static PaperUI DevPaper { get { return Book.Paper; } }


        public static GameItem Make()
        {
            GameItem item = PaperBook.NewItem(Id, Loc.T("nightrun.handbook.name"), Loc.T("nightrun.handbook.desc"), "手册：双击", () => Open(0, "双击手册"));
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, Folder.Sprite);
            item.unitValue = 0;
            return item;
        }




        private sealed class Leaf
        {
            public int Chapter;
            public List<string> Lines;
        }

        private static readonly List<Leaf> Leaves = new List<Leaf>();
        private static int[] _chapters;

        private const float TabY = 58f, BodyGap = 5f, BodyBottom = 34f;


        public static bool Open(int page, string why)
        {
            _chapters = Mentor.GivenChapters();
            Leaves.Clear();
            for (int c = 0; c < _chapters.Length; c++) Leaves.Add(new Leaf { Chapter = c, Lines = LinesOf(_chapters[c]) });
            if (!Book.Open(Fill, 0, why, true)) return false;
            Book.Paper.SetSounds(false);
            if (SplitOverflow() && !Book.Open(Fill, 0, why + "，分页后", true)) return false;
            Book.Paper.SetSounds(false);
            for (int i = 0; i < Leaves.Count; i++) { Book.Flip(i); FitLeaf(i); }
            Book.Flip(page);
            Book.Paper.SetSounds(true);
            return true;
        }

        public static void Close() { Book.Close(); }

        private static List<string> LinesOf(int chapter)
        {
            var lines = new List<string>();
            foreach (string s in Mentor.PageBody(chapter, RunSession.Config).Split('\n'))
                if (s.Trim().Length > 0) lines.Add(s.Trim());
            lines.Add(Mentor.Signature());
            return lines;
        }

        private static string LineId(int leaf, int line) { return "line_" + leaf + "_" + line; }

        private static void Fill(PaperUI p)
        {
            string header = Loc.T("nightrun.handbook.name");
            var tabs = new List<string>();
            var groups = new List<string>();
            foreach (int c in _chapters) { tabs.Add(Mentor.PageTitle(c)); groups.Add(Mentor.GroupOf(c)); }
            for (int i = 0; i < Leaves.Count; i++)
            {
                Leaf leaf = Leaves[i];
                p.AddPage(tabs[leaf.Chapter] + "_" + i);
                PaperBook.Heading(p, i, header, tabs[leaf.Chapter]);
                Rect[] at = PaperBook.Grouped(p, i, tabs, groups, TabY);
                float bodyY = PaperBook.Tabs(p, i, leaf.Chapter, tabs, at, FlipChapter) + BodyGap;
                string flow = "body_" + i;
                p.AddFlow(PaperBook.Left, bodyY, PaperBook.BodyW, PaperBook.PaperH - bodyY - BodyBottom, flow, 4f, "left");
                for (int k = 0; k < leaf.Lines.Count; k++)
                {
                    bool sign = k == leaf.Lines.Count - 1 && LastOfChapter(i);
                    p.AddFlowText(flow, leaf.Lines[k], "body", LineId(i, k), sign ? PaperBook.BodyW : 0f);
                    if (sign && p.Last != null) p.Last.align = "right";
                }
            }
        }

        private static bool LastOfChapter(int i) { return i + 1 >= Leaves.Count || Leaves[i + 1].Chapter != Leaves[i].Chapter; }


        private static void FlipChapter(int chapter)
        {
            int to = Leaves.FindIndex(l => l.Chapter == chapter);
            if (to >= 0 && Book.Flip(to)) ProbeLog.Line("[手册] 翻到第 " + (to + 1) + " 页（" + Mentor.PageTitle(_chapters[chapter]) + "）");
        }


        private static List<string> FitLeaf(int i)
        {
            var ids = new List<string>();
            for (int k = 0; k < Leaves[i].Lines.Count; k++) ids.Add(LineId(i, k));
            PaperBook.Fit(Book.Paper, "body_" + i, ids);
            return ids;
        }


        private static bool SplitOverflow()
        {
            bool split = false;
            var result = new List<Leaf>();
            for (int i = 0; i < Leaves.Count; i++)
            {
                Leaf leaf = Leaves[i];
                Book.Flip(i);
                List<string> ids = FitLeaf(i);
                List<int> starts = PaperBook.Breaks(Book.Paper, "body_" + i, ids);

                int tail = starts.Count - 1;
                if (tail > 0 && starts[tail] == leaf.Lines.Count - 1 && starts[tail] - 1 > starts[tail - 1]) starts[tail]--;
                split |= starts.Count > 1;
                for (int s = 0; s < starts.Count; s++)
                {
                    int end = s + 1 < starts.Count ? starts[s + 1] : leaf.Lines.Count;
                    result.Add(new Leaf { Chapter = leaf.Chapter, Lines = leaf.Lines.GetRange(starts[s], end - starts[s]) });
                }
            }
            if (!split) return false;
            Leaves.Clear();
            Leaves.AddRange(result);
            ProbeLog.Line("[手册] 有章一页放不下，分成 " + Leaves.Count + " 页");
            return true;
        }
    }
}
