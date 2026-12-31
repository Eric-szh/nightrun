using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {
        private const string ShelfDownKey = "nr_shelf_down";


        private static bool HalfAt(Pos p) { return _b.Grid.InBounds(p) && _b.Grid.Get(p) == Terrain.HalfCover; }

        private static void DrawShelf(int x, int y, float px, float py)
        {
            Pos above = new Pos(x, y - 1), below = new Pos(x, y + 1);
            char up = _b.IsShelf(above) ? 's' : IsWall(x, y - 1) || DoorAt(above) || HalfAt(above) ? 'w' : 'o';
            char down = _b.IsShelf(below) ? 's' : IsWall(x, y + 1) || DoorAt(below) ? 'w' : 'f';
            string key = "nr_shelf_" + up + down + (_b.IsShelf(new Pos(x - 1, y)) ? "1" : "0") + (_b.IsShelf(new Pos(x + 1, y)) ? "1" : "0");
            if (!Sprite(_objectLayer, key, px, py, false)) Wall(x, y, px, py);
            else if (down == 'f') FootLine(x, y, px, py);
        }
    }
}
