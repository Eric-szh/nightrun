using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        internal static bool DevSetHere(int id)
        {
            if (!Active || _route == null || _battle != null || id < 0 || id >= _route.Nodes.Count) return false;
            _route.Nodes[id].Done = true;
            _route.Enter(_route.Nodes[id]);
            ShowRoute();
            return true;
        }


        internal static bool DevSetEntry()
        {
            if (!Active || _route == null || _battle != null || _route.Entry < 0) return false;
            _route.AtEntry = true;
            ShowRoute();
            return true;
        }


        internal static int DevWalkFar()
        {
            if (!Active || _route == null || _battle != null) return -1;
            return RouteMap.DevWalkFar(_route, EnterFromMap);
        }
    }
}
