namespace NightRun.Rules
{

    internal static class MapGround
    {

        internal static Terrain Of(char ch)
        {
            switch (ch)
            {
                case '#': case 'X': case RoomRuleIds.ShelfChar: return Terrain.FullCover;
                case 'h': case 'C': case 'M': case GateCorridors.PrizeChar: case Cartel.SwitchChar: return Terrain.HalfCover;
                case ' ': return Terrain.Void;
                default: return Cartel.IsMachineChar(ch) ? Terrain.HalfCover : Terrain.Floor;
            }
        }
    }
}
