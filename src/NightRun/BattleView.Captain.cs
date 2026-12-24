using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{






    internal static partial class BattleView
    {

        private static readonly Color ColCaptain = new Color32(232, 190, 78, 255);


        internal static int DevCaptainOutlined;

#if !NR_RELEASE

        internal static string DevCaptainHead(Unit u) { return ActsText(HeadActs(u, null, null, "", Ui.Warn, null)); }
        internal static string DevCaptainTip(Unit u) { return PlainTip(EnemyTip(u)); }
#endif


        private static bool CaptainShows(Unit u)
        {
            return _b != null && _b.IsCaptain(u) && !u.Down && u.Mood == Mood.Hostile && _b.CaptainMask != 0
                && !_b.StunReplacesIntent(u);
        }

        private static string CaptainAnswerIcon(CaptainCard c)
        {
            return c == CaptainCard.Steps ? "nr_icon_fire" : c == CaptainCard.Fire ? "nr_icon_charge" : "nr_icon_rally";
        }





        private static void CaptainActs(Unit u, List<HeadAct> acts)
        {
            IntentKind k = u.Intent.Kind;
            if (k == IntentKind.Reload || k == IntentKind.ClearJam) acts.Add(new HeadAct { Icon = "nr_icon_reload", Text = k == IntentKind.ClearJam ? "!" : "", IconColor = HdYellow, TextColor = HdYellow });
            else if (k == IntentKind.Reposition) acts.Add(new HeadAct { Icon = "nr_icon_move", Text = "", IconColor = HdYellow, TextColor = HdWhite });
            List<CaptainCard> cards = Battle.CaptainCardsOf(_b.CaptainMask);
            for (int i = 0; i < cards.Count; i++)
                acts.Add(new HeadAct { Icon = i == 0 ? "nr_icon_witness" : null, Text = Loc.T("nightrun.captain.head" + (int)cards[i]), IconColor = HdYellow, TextColor = HdYellow });
            if (cards.Count == 1)
                acts.Add(new HeadAct { Icon = CaptainAnswerIcon(cards[0]), Text = cards[0] == CaptainCard.Steps && Battle.GunHasRounds(u) ? GunDamageText(u, null) : "", IconColor = HdHot, TextColor = HdWhite });
        }


        private static void CaptainBox(Unit u, float cx, float top)
        {
            List<CaptainCard> cards = Battle.CaptainCardsOf(_b.CaptainMask);
            var lines = new List<string>();
            foreach (CaptainCard c in cards)
                lines.Add("<b><size=17>" + Loc.T("nightrun.captain.card" + (int)c) + "</size></b>\n" + Loc.T("nightrun.captain.fx" + (int)c, _b.CaptainRushCellsNow));
            bool sees = _b.CanSee(u.Pos, _b.Player.Pos);
            string verdict = sees ? Red(Loc.T("nightrun.captain.sees")) : Gray(Loc.T("nightrun.captain.blind"));
            Rect r;
            SmallCard(_tipLayer, "nr_icon_witness", cards.Count == 1 ? CaptainAnswerIcon(cards[0]) : null, Ui.Warn, false, string.Join("\n", lines.ToArray()), verdict, cx, top, false, 0f, out r);
        }


        private static List<string> CaptainRows(Unit u)
        {
            var rows = new List<string>();
            if (!CaptainShows(u)) return rows;
            foreach (CaptainCard c in Battle.CaptainCardsOf(_b.CaptainMask))
            {
                rows.Add(Hot(Loc.T("nightrun.captain.card" + (int)c)));
                rows.Add(Loc.T("nightrun.captain.fx" + (int)c, _b.CaptainRushCellsNow));
            }
            rows.Add(_b.CanSee(u.Pos, _b.Player.Pos) ? Red(Loc.T("nightrun.captain.sees")) : Gray(Loc.T("nightrun.captain.blind")));
            return rows;
        }
    }
}
