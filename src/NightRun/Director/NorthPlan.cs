using NightRun.Rules;
namespace NightRunRatDirector {
 internal static class NorthPlan {
    internal static readonly Pos Center=new Pos(11,8),Gate=new Pos(11,12);
    internal static readonly Pos[] Posts=new Pos[]{new Pos(5,1),new Pos(9,1),new Pos(13,1),new Pos(17,1),new Pos(1,5),new Pos(21,5)};
    internal static readonly int[][][] Waves={
        new int[][]{new int[]{1,2},new int[]{},new int[]{0,3,4},new int[]{},new int[]{1,2,5}},
        new int[][]{new int[]{1,2},new int[]{0,3},new int[]{1,4},new int[]{0,2,3},new int[]{},new int[]{1,2,5}},
        new int[][]{new int[]{1,2,3},new int[]{0,2,4},new int[]{},new int[]{0,1,3},new int[]{2,5},new int[]{},new int[]{0,1,2,3}},
    };
 }
}
