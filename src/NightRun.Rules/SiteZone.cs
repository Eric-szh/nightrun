namespace NightRun.Rules
{




    public sealed class SiteZone
    {
        public string Id;

        public string NameKey;

        public int? Color;

        public bool? Spotted;

        public bool? Deaths;

        public bool? Crowd;

        public bool? Lookout;

        public bool? Scarf;

        public bool? ScarfAnytime;

        public bool? Alarm;

        public bool? Needs;

        public string Tiles;

        public SiteLootTable Table;

        public string Swap;

        public string[] Ambush;


        public int? Ambient;
        public SceneLight[] Lights;
        public string[] EntryDoor;

        internal SiteZone Copy() { return (SiteZone)MemberwiseClone(); }

        public static readonly SiteZone Whole = new SiteZone { Id = "", NameKey = "", Spotted = true, Deaths = true, Crowd = true, Lookout = true, Scarf = true, ScarfAnytime = false, Alarm = true, Needs = true };
    }
}
