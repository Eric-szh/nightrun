#pragma warning disable CS0618
namespace NightRun.Rules
{

    public enum RemainsMark { Leave, Again, Gone }


    public sealed class RemainsTrip : TripState
    {

        public int FirstRoom = -1;

        public bool Placed;

        public bool Opened;

        public int Art = 1;

        public override string Id { get { return "rat.remains"; } }
        public override void Visit(RecVisitor v)
        {
            FirstRoom = v.I("FirstRoom", FirstRoom);
            Placed = v.B("Placed", Placed);
            Opened = v.B("Opened", Opened);
            Art = v.I("Art", Art);
        }


        public static RemainsTrip Of(Route r) { return r != null ? r.State<RemainsTrip>() : null; }


        public static RemainsMark After(EndWay way, bool opened)
        {
            switch (way)
            {
                case EndWay.DownInsured: case EndWay.DownBare: return RemainsMark.Again;
                case EndWay.Abandon: return RemainsMark.Leave;
                case EndWay.Out: case EndWay.NoRoom: case EndWay.Shed: return opened ? RemainsMark.Gone : RemainsMark.Leave;
                default: throw new System.ArgumentOutOfRangeException("way", way, "没写这样结束时遗骸怎么记");
            }
        }
    }


    public static class RatRules
    {
        public const string Site = Sites.RatId;


        internal static void KingDown(TripCtx c)
        {
            if (!c.Battle.RatsRouted || c.Route.NoAmbush) return;
            c.Notes.Add("nightrun.log.rats_routed");
            int n = Rout(c.Route);
            c.Log("[鼠王] 肉鼠都倒下了，老鼠逃散：别的房间算做完 " + n + " 间，核心房做完 " + c.Route.Finished);
        }





        public static int Rout(Route r)
        {
            if (r.SiteId != Site) return 0;
            r.NoAmbush = true;
            int n = 0;
            foreach (RouteNode node in r.Nodes)
            {
                if (node.Done || !RoomKinds.Fights(node.Kind) || node.Layout == null) continue;
                node.Done = true;
                node.Routed = true;
                n++;
            }
            return n;
        }
    }
}
