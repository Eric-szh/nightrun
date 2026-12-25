namespace NightRun.Rules
{

    internal readonly struct StopArea
    {

        internal readonly int[] Dist;
        private readonly Grid _grid;
        private readonly int _half;
        private readonly Pos _from, _toward;

        internal StopArea(Grid grid, int[] dist, int half, Pos from, Pos toward) { _grid = grid; Dist = dist; _half = half; _from = from; _toward = toward; }

        internal bool Has(int cell) { return Dist[cell] >= 0 && (_half < 0 || Battle.InCone(_from, _toward, _grid.At(cell), _half)); }
    }
}
