namespace NightRun.Rules
{




    public sealed class SiteZone
    {
        public string Id, NameKey;

        public bool? Spotted;

        public bool? Deaths;

        public bool? Crowd;

        public bool? Lookout;

        public bool? Scarf;

        public string Swap;

        public static readonly SiteZone Whole = new SiteZone { Id = "", NameKey = "", Spotted = true, Deaths = true, Crowd = true, Lookout = true, Scarf = true };
    }
}
