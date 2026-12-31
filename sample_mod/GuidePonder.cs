using System;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 两段按住 W 的讲解：一段讲样板步枪的点射，一段演示呼叫支援按钮。和《附属模组指南》“思索”一页的例子是同一份。
    /// Two hold-W explanations: the sample rifle's double tap and the call support button. Same code as the example on the guide's Ponder page.
    /// </summary>
    public static class GuidePonder
    {
        // 指南的思索从这里开始 | The guide's ponder starts here
        static Row Tap()
        {
            return new Row
            {
                { "title", "yourmod:ponder_tap" },
                { "on", new[] { "item:yourmod.rifle" } },     // 指着这把枪按住 W | hold W while pointing at this gun
                { "you", new Row { { "gun", "yourmod.rifle" }, { "mode", "yourmod.tap" } } },
                { "foes", new Row { { "dummy", new Row { { "at", new[] { 4, 1 } }, { "hp", 500 } } } } },
                { "steps", new[]
                    {
                        new Row { { "say", "yourmod:ponder_tap_1" }, { "at", "hand.mode" } },
                        new Row { { "do", "shoot" }, { "to", "dummy" }, { "want", "11" }, { "as", "s1" } },
                        new Row { { "say", "yourmod:ponder_tap_2" }, { "at", "dummy.hp" } },
                    }
                },
            };
        }

        static Row Support()
        {
            return new Row
            {
                { "title", "yourmod:ponder_support" },
                { "on", new[] { "button:support" } },         // 指着你登记的那个按钮 | the button you registered
                { "foes", new Row
                    {
                        { "one", new Row { { "at", new[] { 4, 1 } }, { "hp", 200 } } },
                        { "two", new Row { { "at", new[] { 5, 1 } }, { "hp", 200 } } },
                    }
                },
                { "steps", new[]
                    {
                        new Row { { "say", "yourmod:ponder_support_1" }, { "at", "one" } },
                        // 走的是平时按这个按钮的同一条路 | the same path as pressing the button in a real fight
                        new Row { { "do", "button:support" }, { "cell", new[] { 4, 1 } } },
                        new Row { { "say", "yourmod:ponder_support_2" }, { "at", "one.hp" } },
                    }
                },
            };
        }

        public static void Register(Func<string, object> lookup)
        {
            var ponder = (Action<string, string, Row>)lookup("register_ponder");
            if (ponder == null) return;   // 接口版本 15 起 | interface version 15 and later
            ponder("yourmod", "tap", Tap());
            ponder("yourmod", "support", Support());
        }
        // 指南的思索到这里 | The guide's ponder ends here
    }
}
