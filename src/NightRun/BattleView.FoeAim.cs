using System.Text;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class BattleView
    {

        private static string AimWhy(Unit u)
        {
            string source, key;
            return VerdictOn(u) == _b.TargetFor(u) && FoeTargets.WhyOf(_b, u, out source, out key) ? ModText.Of(source, key) : null;
        }


        private static string AimSig()
        {
            if (!_b.Units.Exists(IsMate)) return "";
            var sb = new StringBuilder();
            foreach (Unit u in _b.Units) if (!u.IsAlly && !u.Down) sb.Append(_b.TargetFor(u).Id).Append(',');
            return sb.ToString();
        }
    }
}
