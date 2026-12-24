#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {

        internal static int DevQuoteSkills()
        {
            if (_b == null) return 0;
            int n = 0;
            foreach (SkillRow r in SkillRows())
            {
                ActionType? t = SkillAction(r);
                ActionType type = t ?? (r == SkillRow.Repair ? ActionType.FixArmor : r == SkillRow.SetTrap ? ActionType.SetTrap : ActionType.TakeTrap);
                Shown.Open("skill " + r, Mine(new BattleAction { Type = type, Hand = _hand }), _hand);
                Shown.Seal(SkillTip(r));
                n++;
            }
            return n;
        }


        internal static bool DevQuoteReload(int hand)
        {
            if (_b == null) return false;
            HeldItem held = GunOf(hand);
            if (held == null) return false;
            BattleAction a = held.Jammed ? BattleAction.ClearJam(hand) : held.Weapon.EatsCells ? BattleAction.CellIn(hand) : BattleAction.Reload(hand);
            Shown.Open(held.Jammed ? "clearjam" : held.Weapon.EatsCells ? "cellin" : "reload", Mine(a), hand);
            Shown.Seal(HandReloadTip(hand));
            return true;
        }
    }
}
#endif
