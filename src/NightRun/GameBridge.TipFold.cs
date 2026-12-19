using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{







    internal sealed class TipSink
    {

        public const int FoldOver = 4;

        private sealed class Row
        {
            public string Prefix;
            public string Text;
            public RenderHandler.ColorPalette? Color;
            public int Gap;
            public bool Keep;
            public bool Home;
        }

        private readonly List<Row> _rows = new List<Row>();
        private string _prefix;


        public void Add(string text) { _prefix += text; }

        public void AddLine(string text, RenderHandler.ColorPalette? color = null, bool keep = false, bool home = false)
        {
            _rows.Add(new Row { Prefix = _prefix, Text = text ?? "", Color = color, Keep = keep, Home = home });
            _prefix = null;
        }

        public void AddEmptyLine(int size) { _rows.Add(new Row { Gap = size }); }


        public void Flush(RichTextBuilder b, bool fold)
        {
            string head = Loc.T("nightrun.tip.gun_head");
            bool shop = GameBridge.TipInShop;
            Func<Row, bool> stays = r => (r.Prefix ?? r.Text).StartsWith(head) || (shop ? r.Home : r.Keep);
            int lines = 0, hidden = 0, last = -1;
            foreach (Row r in _rows)
            {
                if (r.Text == null) continue;
                lines++;
                if (!stays(r)) hidden++;
            }

            fold = fold && hidden > 0 && hidden < lines && (shop || lines > FoldOver);
            var shown = new List<Row>();
            foreach (Row r in _rows)
            {
                if (fold && r.Text != null && !stays(r)) continue;
                if (r.Text != null) last = shown.Count;
                shown.Add(r);
            }
            for (int i = 0; i < shown.Count; i++)
            {
                Row r = shown[i];
                if (r.Text == null) b.AddEmptyLine(r.Gap);
                else
                {
                    if (r.Prefix != null) b.Add(r.Prefix);
                    if (r.Color.HasValue) b.AddLine(r.Text, color: r.Color.Value);
                    else b.AddLine(r.Text);
                }
                if (fold && i == last) b.AddLine(Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail)), color: RenderHandler.ColorPalette.Gray);
            }
        }
    }

    internal static partial class GameBridge
    {

        internal static bool DevTipFold = false;


        internal static bool DevTipFull;


        internal static bool TipFolded
        {
            get { return _devText ?? (!DevTipFull && !ModSettings.DetailPinned && (BattleView.RealInputBlocked ? DevTipFold : !KeyBinds.Held(KeyBinds.Detail))); }
        }

        private static bool? _devText;


        internal static bool DevTipShop = false;


        internal static bool TipInShop { get { return DevTipShop || !RunSession.Active; } }


        public static string DevTooltipText(GameItem item, bool fold)
        {
            var b = new RichTextBuilder();
            _devText = fold;
            try { Tooltip(b, item); }
            finally { _devText = null; }
            return b.IsEmpty() ? "" : b.Build().nakedText;
        }
    }
}
