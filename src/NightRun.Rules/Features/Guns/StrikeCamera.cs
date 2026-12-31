using System;

namespace NightRun.Rules
{

    public enum StrikeCamera { None, Shoulder, High, Side }


    public static class StrikeCameras
    {
        internal static readonly string[] Names = { "none", "shoulder", "high", "side" };
        internal const string Zh = "none 不切，shoulder 切到主角肩后、画准星的圈，high 切到高一点的镜头、把你和选中的人都收进来，side 切到侧面",
            En = "none: stays on the board; shoulder: over the shoulder with the aiming circle; high: a higher view that keeps you and everyone picked in frame; side: from the side";

        internal static string Read(object v, Action<StrikeCamera> put) { return FieldRead.Pick(v, Names, new[] { StrikeCamera.None, StrikeCamera.Shoulder, StrikeCamera.High, StrikeCamera.Side }, put); }


        public static StrikeCamera Of(WeaponSpec w, FireModeDef mode)
        {
            return mode.Ground || w.Shotgun || w.FiresGrenade ? StrikeCamera.None : mode.Camera ?? StrikeCamera.Shoulder;
        }


        public static StrikeCamera Of(ActDef act, bool gun) { return !gun && act.Camera != StrikeCamera.Side ? StrikeCamera.None : act.Camera; }
    }
}
