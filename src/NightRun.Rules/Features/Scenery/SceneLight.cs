namespace NightRun.Rules
{

    public enum LightFlicker { None, Broken, Fire }





    public sealed class SceneLight
    {

        public string At = "wall";

        public int Every = 4;

        public string Picture;

        public int[] Color = { 120, 120, 120 };

        public bool FloorPool;

        public int Size = 100;
        public bool Steam;
        public LightFlicker Flicker;

        public int BrokenEvery;
    }
}
