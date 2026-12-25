using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal static class BeamLooks
    {

        internal delegate float Draw(RectTransform layer, Vector2 from, Vector2 to, List<Vector2> hits, float cell);

        private static readonly Dictionary<string, Draw> All = new Dictionary<string, Draw>
        {
            { "laser", BeamFx.Spawn },
        };


        internal static Draw Of(HurtNote note)
        {
            Draw d;
            return note != null && note.Look != null && All.TryGetValue(note.Look, out d) ? d : null;
        }
    }
}
