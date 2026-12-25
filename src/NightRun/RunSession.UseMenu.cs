using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {




        private static bool OpenUseMenu(ItemKind kind, GameItem item, List<UseChoice> menu, int ap, Func<Usage, bool> use)
        {
            bool fighting = _battle != null && !_battle.IsOver;
            bool board = !fighting && _route == null;
            if (fighting && !BattleView.ReadyForUseMenu(kind, item.name)) return false;
            var labels = new List<string>();
            var picks = new List<Action>();
            foreach (UseChoice c in menu)
            {
                Usage u = c.Use;
                string what = Loc.T(u == Usage.Quench ? "nightrun.run.use_quench" : u == Usage.Fill ? "nightrun.run.use_fill" : kind == ItemKind.Food ? "nightrun.run.use_eat_all" : "nightrun.run.use_drink_all");
                labels.Add(c.Ml > 0 ? Loc.T("nightrun.run.use_row_ml", what, c.Ml, SignedGain(c.Fed), SignedGain(c.Water)) : Loc.T("nightrun.run.use_row", what, SignedGain(c.Fed), SignedGain(c.Water)));
                picks.Add(() =>
                {
                    SettleNow(item);
                    use(u);
                });
            }
            var battle = _battle;
            var route = _route;
            LocationCard card = board ? TargetBoard.Selected : null;

            Func<string> nums = () =>
            {
                Needs n = fighting ? battle.Hero.Needs : _state.Needs;
                return (fighting ? battle.Hero.AP + " " + battle.Hero.Hp : "") + " " + (n == null ? "" : n.Fed + " " + n.Water);
            };
            string opened = nums();
            Func<bool> stillHere = () => Active && nums() == opened && _carried != null && (_carried.Book.Has(item, kind) || ItemPlaces.Is(PlaceRules.DangerStill, item))
                && ReferenceEquals(_battle, battle) && (_battle != null && !_battle.IsOver) == fighting && ReferenceEquals(_route, route)
                && (!board || TargetBoard.IsOpen && TargetBoard.Selected == card);
            UseMenu.Open(fighting && ap >= 0 ? Loc.T("nightrun.run.use_title", item.name, BattleView.CostWord(ap)) : item.name, labels, picks, stillHere);
            ProbeLog.Line("[吃喝菜单] 双击 " + item.identifier + "（uniqueId " + item.uniqueId + "）：有得选，弹菜单");
            return false;
        }

        private static string SignedGain(int n) { return n < 0 ? n.ToString() : "+" + n; }
    }
}
