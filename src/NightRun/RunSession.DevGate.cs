#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        internal static Extraction.Leave DevLeaveState(out int exitHere) { return LeaveState(out exitHere); }


        internal static bool DevLeaveButton(out string text)
        {
            text = "";
            if (_route == null) return false;
            RouteLine line = LeaveLine();
            text = line.Text ?? "";
            string label = Loc.T("nightrun.run.leave_extract");
            if (line.Buttons != null)
                foreach (RouteBtn b in line.Buttons)
                    if (b.Label == label) return b.Usable;
            return false;
        }


        internal static int DevAmbushGate { get { return _move.Amb != null ? _move.Amb.Gate : -1; } }
    }
}
#endif
