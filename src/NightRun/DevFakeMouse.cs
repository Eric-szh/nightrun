#if !NR_RELEASE
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NightRun
{

    internal static class DevFakeMouse
    {
        internal enum Read { Position, Held, Down, Up }

        internal static void Each(Action<Read, Func<MethodBase>> patch)
        {
            var key = new[] { typeof(KeyCode) };
            patch(Read.Position, () => AccessTools.PropertyGetter(typeof(Input), "mousePosition"));
            patch(Read.Held, () => AccessTools.Method(typeof(Input), "GetKey", key));
            patch(Read.Down, () => AccessTools.Method(typeof(Input), "GetKeyDown", key));
            patch(Read.Up, () => AccessTools.Method(typeof(Input), "GetKeyUp", key));

            patch(Read.Down, () => AccessTools.Method(typeof(InputActionManager), "GetMouseKeyDown"));
            patch(Read.Up, () => AccessTools.Method(typeof(InputActionManager), "GetMouseKeyUp"));
        }
    }
}
#endif
