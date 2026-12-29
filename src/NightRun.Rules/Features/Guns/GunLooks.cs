using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRun.Rules
{



    public static class GunLooks
    {



        public static string Ask(GunBook guns, StateBag hero, HeldItem held, FireModeDef mode)
        {
            WeaponSpec w = held != null ? held.Weapon : null;
            if (w == null) return null;
            string source;
            Func<Row, string> look = guns.Table.LookOf(w.Id, out source);
            if (look == null) return null;
            var d = new Row(5) { { "id", w.Id }, { "loaded", held.Loaded }, { "mode", mode != null ? mode.Id : "" } };
            ModFacts.Mark(d, guns.Mods, source, hero, w.No);
            AuthorCalls.Enter();
            try
            {
                string name = look(d);
                if (string.IsNullOrEmpty(name)) return null;
                return name.IndexOf(':') > 0 ? name : source + ":" + name;
            }
            catch (Exception e)
            {
                string what = source + " 的 " + w.Id + " 的 look";
                if (ModRegistry.First(what + e.GetType().Name)) ModRegistry.Say(what, "出错，画原来的图：" + e.GetType().Name + " " + e.Message);
                return null;
            }
            finally { AuthorCalls.Leave(); }
        }
    }
}
