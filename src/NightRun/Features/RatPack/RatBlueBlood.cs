using System;
using NightRun.Rules;

namespace NightRun
{




    internal static class RatBlueBlood
    {
        private const string BagId = "blue_blood_bag", UsedTag = "nightrun.rat_blue";
        private const float FirstDays = 3f, FullLife = 14f;

        internal static int Used(GameItem rat) { return rat.IsTag(UsedTag) ? rat.GetTagReadonly(UsedTag).GetInt() : 0; }

        internal static void Give(GameItem rat)
        {
            int used = Used(rat);
            float want = FirstDays / (float)Math.Pow(2, used) / FullLife;
            float before = GeneticHelper.GetCurrentStat(rat, "ANIMAL_LONGEVITY_TAG");
            GeneticHelper.ModBonusValue(rat, "ANIMAL_LONGEVITY_TAG", want);

            float got = GeneticHelper.GetCurrentStat(rat, "ANIMAL_LONGEVITY_TAG") - before;
            GeneticHelper.ModBonusValue(rat, "ANIMAL_LONGEVITY_TAG", want * want / got - want);
            rat.ModifyTag(UsedTag, t => t.Enable().SetInt(used + 1));
            rat.EnableTag(HusbandryHelper.ANIMAL_NEUTERED_TAG);
        }

        internal sealed class Rule : DragRule
        {
            public override string Tag { get { return "老鼠用蓝血"; } }
            public override bool IsDragged(GameItem dragged) { return dragged.identifier == BagId; }
            public override bool IsTarget(GameItem target) { return RatPackItem.IsLiveRat(target); }
            public override bool Can(GameItem dragged, GameItem target) { return !RunSession.Active; }
            public override bool Do(GameItem dragged, GameItem target)
            {
                DragRules.UseOne(dragged);
                Give(target);
                AudioManager.Instance.Play("rat_pickup");
                return true;
            }
            public override string Refusal(GameItem dragged, GameItem target) { return RunSession.Active ? Loc.T("nightrun.rat_blue.shop") : null; }
            public override string Why(GameItem dragged, GameItem target) { return "夜行途中"; }
        }
    }
}
