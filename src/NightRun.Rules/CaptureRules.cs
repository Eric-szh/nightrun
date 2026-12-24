using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum CaptureStep { GunsAndAmmo, Throwables, Plates, Menlu, Stolen, TakenBack, Goods, Casings, RatMeat, Crates, Bartered, BigHere, Prize, Vest }





    public static class CaptureRules
    {

        public static readonly IReadOnlyList<Step<CaptureStep>> Order = new[]
        {
            new Step<CaptureStep>(CaptureStep.GunsAndAmmo, "生成缴获"),
            new Step<CaptureStep>(CaptureStep.Throwables, "生成缴获的闪光弹烟雾弹"),
            new Step<CaptureStep>(CaptureStep.Plates, "生成敌人身上的护甲板"),
            new Step<CaptureStep>(CaptureStep.Menlu, "生成打晕的人身上的门路"),
            new Step<CaptureStep>(CaptureStep.Stolen, "生成被偷走又夺回的物品"),
            new Step<CaptureStep>(CaptureStep.TakenBack, "偷走、夺走的：拿回的放进缴获"),
            new Step<CaptureStep>(CaptureStep.Goods, "生成扒手身上的货"),
            new Step<CaptureStep>(CaptureStep.Casings, "生成拿枪的人身上的弹壳"),
            new Step<CaptureStep>(CaptureStep.RatMeat, "生成老鼠掉的肉"),
            new Step<CaptureStep>(CaptureStep.Crates, "生成搬运工扔下的封箱"),
            new Step<CaptureStep>(CaptureStep.Bartered, null),
            new Step<CaptureStep>(CaptureStep.BigHere, "这间房里留着的比地面大的缴获"),
            new Step<CaptureStep>(CaptureStep.Prize, "难关房头奖放进缴获"),
            new Step<CaptureStep>(CaptureStep.Vest, "难关房头奖多掉的背心"),
        };

#if !NR_RELEASE


        public static string Name(CaptureStep s)
        {
            switch (s)
            {
                case CaptureStep.GunsAndAmmo: return "枪弹";
                case CaptureStep.Throwables: return "消耗品";
                case CaptureStep.Plates: return "护甲板";
                case CaptureStep.Menlu: return "门路";
                case CaptureStep.Stolen: return "偷走又夺回";
                case CaptureStep.TakenBack: return "夺走拿回的";
                case CaptureStep.Goods: return "扒手的货";
                case CaptureStep.Casings: return "弹壳";
                case CaptureStep.RatMeat: return "老鼠肉";
                case CaptureStep.Crates: return "封箱";
                case CaptureStep.Bartered: return "换来的";
                case CaptureStep.BigHere: return "留着的大件";
                case CaptureStep.Prize: return "头奖";
                case CaptureStep.Vest: return "背心";
                default: throw new System.ArgumentOutOfRangeException("s", s, "缴获的这一步没有名字");
            }
        }
#endif
    }
}
