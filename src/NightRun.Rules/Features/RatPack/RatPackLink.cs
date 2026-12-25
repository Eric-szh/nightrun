using System;
using System.Collections.Generic;
using NightRunBuiltIn;

namespace NightRun.Rules
{

    public static class RatPackLink
    {
        public const string Item = "nightrun.ratpack", AllyName = OwnRatPack.Kind;
        public static Func<object, Dictionary<string, object>> FromItem { get { return OwnRatPack.FromItem; } set { OwnRatPack.FromItem = value; } }
        public static Action<object, Dictionary<string, object>> ToItem { get { return OwnRatPack.ToItem; } set { OwnRatPack.ToItem = value; } }
    }
}
