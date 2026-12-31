using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.SiteDraft>;


    public static partial class SiteFields
    {

        private static AuthorField<SiteDraft>[] Scenery(bool inZone)
        {
            string at = inZone ? "SiteZone." : "";
            return new[]
            {
                Opt("ambient", at + "Ambient", inZone ? "这一块整间乘什么颜色，盖过地点的 ambient" : "整间乘什么颜色，写成 #RRGGBB，白色是不变；不写不变暗",
                    inZone ? "Colour the rooms of this zone are multiplied by, overriding the site's ambient" : "Colour the whole room is multiplied by, written #RRGGBB, white changes nothing; no darkening if left out", (d, v, w) =>
                {
                    int rgb = GroundKind.Rgb(v as string);
                    if (rgb < 0) d.Fail(w + "：要写成 #529A97 这样，给的是 " + Show(v));
                    else if (inZone) d.Zone.Ambient = rgb; else d.Def.Ambient = rgb;
                }),
                Opt("lights", at + "Lights", inZone ? "这一块的灯，盖过地点的 lights，写法一样" : "一串灯和漏汽的管子，一样一个字典，见下；不写没有。look 写 upper 开头的地点自带灯，这一栏不画",
                    inZone ? "Lights of this zone, overriding the site's lights, same format" : "Lamps and leaking pipes, one dictionary each, see below; none if left out. Sites whose look starts with upper have their own lights and ignore this", (d, v, w) =>
                {
                    var list = new List<SceneLight>();
                    foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, w))
                    {
                        d.Light = new SceneLight();
                        Lights.Read(d, r.Value, r.Key + ".");
                        list.Add(d.Light);
                    }
                    if (inZone) d.Zone.Lights = list.ToArray(); else d.Def.Lights = list.ToArray();
                }),
                Opt("entry_door", at + "EntryDoor", inZone ? "这一块入口的门，盖过地点的 entry_door" : "进房开场时入口那扇门：slide 有门、滑开（不写就是）；none 是个洞口，只走进来；或者两张图名 [侧面的, 正面的]，照 slide 滑开",
                    inZone ? "Entry door of this zone, overriding the site's entry_door" : "The door at the entry in the room's opening: slide, a door that slides open (default); none, an opening you just walk through; or two picture names [side, front] that slide the same way", (d, v, w) =>
                {
                    string[] door = null;
                    var s = v as string;
                    if (s == "slide" || s == "none") door = new[] { s };
                    else if (!(v is string)) Texts(d, v, w, x => { if (x.Length == 2) door = x; });
                    if (door == null) d.Fail(w + "：要 slide、none，或两张图名，给的是 " + Show(v));
                    else if (inZone) d.Zone.EntryDoor = door; else d.Def.EntryDoor = door;
                }),
            };
        }

        public static readonly SiteSection Lights = Sec("lights", "一盏灯", "One light",
            Opt("at", "Lights", "挂在哪：wall 房间上边的墙（不写就是），每隔几格挂一盏；或者布局里的一个字（地形、箱子、门的字），那个字在哪就挂在哪；或者地上东西的名字 \"模组 id:名字\"（register_ground 登记过的），摆在哪就挂在哪", "Where it hangs: wall, the top wall of the room (default), one every few tiles; or one character of the layout (a terrain, container or door character), and it hangs wherever that character is; or a ground thing \"mod_id:name\" (from register_ground), and it hangs wherever one is placed", (d, v, w) =>
            {
                var s = v as string;
                if (s == "wall" || s != null && s.Length == 1 && Array.Exists(MapChars, m => m.Ch == s[0] && !m.Person) || s != null && s.IndexOf(':') > 0) d.Light.At = s;
                else d.Fail(w + "：要 wall、布局里不是人的一个字，或地上东西的名字，给的是 " + Show(v));
            }),
            Opt("every", "Lights", "at 写 wall 时隔几格一盏，不写是 4", "With at wall, one light every this many tiles, default 4", (d, v, w) => Int(d, v, w, 1, 40, x => d.Light.Every = x)),
            Opt("picture", "Lights", "灯的图名，先找你模组的图，再找长夜现成的；不写不画灯，只有地上的光", "Picture of the lamp, your mod's first, then The Long Night's; only the light on the floor if left out", (d, v, w) => Text(d, v, w, x => d.Light.Picture = x)),
            Opt("color", "Lights", "灯下的地面乘多少，int[] 红绿蓝三个百分数：100 是地板原来的颜色，能大于 100；不写是 [120, 120, 120]。整间调得暗时，灯下最亮只到 ambient 那么亮", "What the floor under the light is multiplied by, int[] of red, green and blue percentages: 100 is the floor's own colour, more is allowed; default [120, 120, 120]. In a darkened room the light can be no brighter than the ambient colour", (d, v, w) =>
            {
                var a = v as int[];
                if (a == null || a.Length != 3 || Array.Exists(a, x => x < 0 || x > 1000)) d.Fail(w + "：要 int[] 三个数，0 到 1000，给的是 " + Show(v));
                else d.Light.Color = a;
            }),
            Opt("pool", "Lights", "光斑用哪张：wall 墙灯的（不写就是），floor 落地灯的", "Shape of the patch of light: wall, a wall lamp's (default), or floor, a standing lamp's", (d, v, w) => Pick(d, v, w, x => d.Light.FloorPool = x, new[] { "wall", "floor" }, new[] { false, true })),
            Opt("size", "Lights", "光斑放大百分之几，不写是 100；0 是不发光（管子用）", "Size of the patch of light in percent, default 100; 0 gives no light (for pipes)", (d, v, w) => Int(d, v, w, 0, 400, x => d.Light.Size = x)),
            Flag("steam", "Lights", "写真：从这里冒一股汽，隔几秒喷一次", "true: a puff of steam comes out of it every few seconds", (d, x) => d.Light.Steam = x),
            Opt("flicker", "Lights", "none 不闪（不写就是）、broken 坏灯、fire 火（停电时照亮）", "none (default), broken for a failing lamp, or fire (still lit during a blackout)", (d, v, w) => Pick<LightFlicker>(d, v, w, x => d.Light.Flicker = x, "none", "broken", "fire")),
            Opt("broken_every", "Lights", "每几盏坏一盏，不写不坏", "One lamp in this many is broken, none if left out", (d, v, w) => Int(d, v, w, 0, 40, x => d.Light.BrokenEvery = x)));
    }
}
