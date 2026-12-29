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

        internal static string DevCaptainHead(Unit u) { return ActsText(HeadLookOf(u).Acts); }
        internal static string DevCaptainTip(Unit u) { return PlainTip(EnemyTip(u)); }

        internal static float DevThinkingActsH(Unit u)
        {
            bool was = _thinking, friends = _thinkFriends;
            _thinking = true; _thinkFriends = false;
            try { DevRedraw(); HeadRow.Stack s; return _headStack.TryGetValue(u.Id, out s) ? s.Acts.H : -1f; }
            finally { _thinking = was; _thinkFriends = friends; DevRedraw(); }
        }

        internal static float DevOneActsH { get { return HeadRow.ActsH * HdK; } }
#endif


        private static bool CaptainShows(Unit u)
        {
            return _b != null && _b.IsCaptain(u) && !u.Down && u.Mood == Mood.Hostile && _b.CaptainMask != 0
                && !_b.StunReplacesIntent(u) && !_b.AttackBroken(u);
        }

        private static string CaptainAnswerIcon(CaptainCard c)
        {
            return c == CaptainCard.Steps ? "nr_icon_fire" : c == CaptainCard.Fire ? "nr_icon_charge" : "nr_icon_rally";
        }


        private static bool CaptainReckonShows(Unit u)
        {
            return _b != null && _b.IsCaptain(u) && !u.Down && u.Mood == Mood.Hostile && _b.CaptainReckoning && !_b.StunReplacesIntent(u);
        }





        private static bool CaptainOwnActs(Unit u, List<HeadAct> acts)
        {
            if (_b == null || !_b.IsCaptain(u) || u.Down || u.Mood != Mood.Hostile) return false;
            if (CaptainReckonShows(u))
            {
                acts.Add(new HeadAct { Icon = "nr_icon_fire", Text = "×" + _b.CaptainCount, IconColor = HdHot, TextColor = HdWhite, Struck = _b.AttackBroken(u) });
                return true;
            }
            if (u.Intent.Card != CardKind.None || u.Intent.Kind == IntentKind.Stunned) return false;
            IntentKind k = u.Intent.Kind;
            if (k == IntentKind.Reload || k == IntentKind.ClearJam) acts.Add(new HeadAct { Icon = "nr_icon_reload", Text = k == IntentKind.ClearJam ? "!" : "", IconColor = HdYellow, TextColor = HdYellow });
            else if (k == IntentKind.Reposition) acts.Add(new HeadAct { Icon = "nr_icon_move", Text = "", IconColor = HdYellow, TextColor = HdWhite });
            if (CaptainShows(u)) CaptainActs(u, acts);
            return true;
        }





        private static void CaptainActs(Unit u, List<HeadAct> acts)
        {
            List<CaptainCard> cards = Battle.CaptainCardsOf(_b.CaptainMask);
            acts.Add(new HeadAct { Icon = "nr_icon_witness", IconColor = HdYellow, TextColor = HdYellow, NewRow = acts.Count > 0 });
            foreach (CaptainCard c in cards)
                acts.Add(new HeadAct { Icon = CaptainAnswerIcon(c), Text = cards.Count == 1 && c == CaptainCard.Steps && Battle.GunHasRounds(u) ? CounterDamageText(u) : "", IconColor = HdHot, TextColor = HdWhite });
        }

        private static string CounterDamageText(Unit u)
        {
            int shots, dmg = _b.CaptainCounterShot(u, out shots);
            return shots > 1 ? dmg + "×" + shots : dmg.ToString();
        }


        private static List<string> CaptainCounterLines(Unit u)
        {
            var rows = new List<string>();
            foreach (CaptainCard c in Battle.CaptainCardsOf(_b.CaptainMask))
            {
                rows.Add(Hot(Loc.T("nightrun.captain.card" + (int)c)));
                rows.Add(Loc.T("nightrun.captain.fx" + (int)c, _b.CaptainRushCellsNow));
            }
            rows.Add(_b.CaptainCanHit(u, _b.Player.Pos) ? Red(Loc.T("nightrun.captain.sees")) : Gray(Whom(_b.Player, "nightrun.captain.blind")));
            return rows;
        }


        private static void CaptainBox(Unit u, float cx, float top)
        {
            List<CaptainCard> cards = Battle.CaptainCardsOf(_b.CaptainMask);
            List<string> rows = CaptainCounterLines(u);
            string verdict = rows[rows.Count - 1];
            rows.RemoveAt(rows.Count - 1);
            Rect r;
            SmallCard(_tipLayer, "nr_icon_witness", cards.Count == 1 ? CaptainAnswerIcon(cards[0]) : null, Ui.Warn, false, string.Join("\n", rows.ToArray()), verdict, cx, top, false, 0f, out r);
        }


        private static List<string> CaptainRows(Unit u)
        {
            if (CaptainShows(u)) return CaptainCounterLines(u);
            var rows = new List<string>();
            CardDef c = CaptainReckonShows(u) ? _b.CurrentCard(u) : null;
            if (c == null) return rows;
            rows.Add(Hot(CardName(u, c.Kind)));
            rows.AddRange(CardEffects(u, c));
            rows.Add(CardVerdict(u, c));
            return rows;
        }
    }
}
