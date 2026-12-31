using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal static class Pace
    {

        public static float Walk(Unit u, int cells)
        {
            return Steps(BattleView.FigureCell(u), cells);
        }


        public static float Steps(float perCell, int cells) { return perCell > 0f ? perCell * cells : Slide(cells); }


        public static float Slide(int cells) { return Mathf.Min(0.60f, 0.13f * cells); }


        public static float WalkAndRest(Unit u, int cells) { return Walk(u, cells) + 0.08f; }
    }
}
