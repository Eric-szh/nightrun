using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;


    public static partial class OwnTurret
    {
        private static void RegisterBoard(string source, Func<string, object> lookup)
        {
            var piece = (Action<string, string, Row>)lookup("register_board_piece");
            Action<string, int[]> add = (name, cells) => piece(source, name, new Row { { "board", "turret" }, { "name", "nightrun.turret.board_" + name }, { "cells", At(cells) } });
            add("block", new[] { 0, 0, 1, 0, 0, 1, 1, 1 });
            add("strip", new[] { 0, 0, 1, 0, 2, 0, 3, 0, 4, 0 });
            add("shards", new[] { 0, 0, 2, 0, 1, 1, 0, 2, 2, 2 });
        }


        private static Row[] At(int[] xy)
        {
            var l = new Row[xy.Length / 2];
            for (int i = 0; i < l.Length; i++) l[i] = new Row { { "x", xy[i * 2] }, { "y", xy[i * 2 + 1] } };
            return l;
        }
    }
}
