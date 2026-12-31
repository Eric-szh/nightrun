using System;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 会动的人和自己的动作：僵尸拆开四肢走起来、拖着步子，主角按“挥手”做一个动作。和《附属模组指南》“人和动作”一页的例子是同一份。
    /// An animated figure and your own motions: the zombie moves limb by limb and shambles, and the hero's "wave" button plays a motion. Same code as the guide's Figures and Motions page.
    /// </summary>
    public static class GuideFigure
    {
        // 指南的人从这里开始 | The guide's figure starts here
        static Row ZombieBody()
        {
            return new Row
            {
                { "like", "nightrun:man" },                                 // 切割线、关节、动作照长夜的人 | cut lines, joints and motions follow the built-in man
                { "side", "yourmod:zombie_side" },                          // Textures/Items/zombie_side.png
                { "front_back", "yourmod:zombie_front_back" },              // 两倍宽 | twice as wide
                { "step_front", "yourmod:zombie_step_front" },              // 一张一个方向 | one view each
                { "step_back", "yourmod:zombie_step_back" },                // 一张一个方向 | one view each
                { "motions", new Row { { "walk_melee", "yourmod:lurch" } } },  // 空手走路换成自己的 | replaces the unarmed walk
            };
        }
        // 指南的人到这里 | The guide's figure ends here

        // 指南的走路从这里开始 | The guide's walk starts here
        // 一个关键帧：第几帧、那一帧的姿势 | a key frame: the frame number and the pose on it
        static object[] Key(int frame, Row pose) { return new object[] { frame, pose }; }

        // 一只脚，或一只手：[x, y] 或 [x, y, 第三个数] | a foot or a hand: [x, y] or [x, y, third number]
        static double[] P(params double[] v) { return v; }

        static Row Lurch()
        {
            return new Row
            {
                { "frames", 16 },                  // 一帧 40 毫秒 | 40 ms per frame
                { "loop", true },                  // 走路要接着放 | a walk repeats
                { "side", new[]
                {
                    Key(0, new Row { { "lean", 4 }, { "head", P(1, 2) }, { "hand", P(14, 2) }, { "off", P(12, 4) }, { "feet", new Row { { "near", P(7, 0, 0) }, { "far", P(-6, 0, 0) } } } }),
                    Key(8, new Row { { "lean", 6 }, { "head", P(2, 3) }, { "hand", P(14, 0) }, { "off", P(12, 2) }, { "feet", new Row { { "near", P(-4, 0, 0) }, { "far", P(4, -2, 10) } } } }),
                    Key(15, new Row { { "lean", 4 }, { "head", P(1, 2) }, { "hand", P(14, 2) }, { "off", P(12, 4) }, { "feet", new Row { { "near", P(6, 0, 0) }, { "far", P(-5, 0, 0) } } } }),
                } },
                { "front", Shamble() },
                { "back", Shamble() },
            };
        }

        // 正面和背面：脚写 [x, y, 抬没抬] | front and back: a foot is [x, y, lifted]
        static object[] Shamble()
        {
            return new[]
            {
                Key(0, new Row { { "lean", -2 }, { "hand", P(-2, 6) }, { "off", P(2, 6) }, { "feet", new Row { { "left", P(-5, 0, 0) }, { "right", P(5, -2, 1) } } } }),
                Key(8, new Row { { "lean", 2 }, { "hand", P(-2, 7) }, { "off", P(2, 7) }, { "feet", new Row { { "left", P(-5, -2, 1) }, { "right", P(5, 0, 0) } } } }),
                Key(15, new Row { { "lean", -2 }, { "hand", P(-2, 6) }, { "off", P(2, 6) }, { "feet", new Row { { "left", P(-5, 0, 0) }, { "right", P(5, -2, 1) } } } }),
            };
        }
        // 指南的走路到这里 | The guide's walk ends here

        // 指南的挥手从这里开始 | The guide's wave starts here
        static Row Wave()
        {
            return new Row
            {
                { "frames", 30 },
                { "side", new[]
                {
                    Key(0, new Row { { "hand", P(6, 8) }, { "off", P(3, 9) }, { "empty", true } }),   // empty：手里不画东西 | nothing drawn in hand
                    Key(6, new Row { { "hand", P(17, -6) } }),
                    Key(12, new Row { { "hand", P(19, 2) } }),
                    Key(18, new Row { { "hand", P(17, -6) } }),
                    Key(24, new Row { { "hand", P(19, 2) } }),
                    Key(29, new Row { { "hand", P(6, 8) } }),
                } },
                { "front", new[]
                {
                    Key(0, new Row { { "hand", P(2, 10) }, { "off", P(-2, 10) }, { "empty", true } }),
                    Key(6, new Row { { "hand", P(5, -11) } }),
                    Key(12, new Row { { "hand", P(10, -8) } }),
                    Key(18, new Row { { "hand", P(5, -11) } }),
                    Key(24, new Row { { "hand", P(10, -8) } }),
                    Key(29, new Row { { "hand", P(2, 10) } }),
                } },
            };
        }
        // 指南的挥手到这里 | The guide's wave ends here

        // 指南的挥手按钮从这里开始 | The guide's wave button starts here
        static Row WaveButton()
        {
            return new Row
            {
                { "name", "yourmod:wave" },
                { "desc", "yourmod:wave_desc" },
                { "who", "hero" },
                { "ap", 0 },
            };
        }

        static void DoWave(Row ctx)
        {
            // by 不写是按按钮的人；写 { "by", 编号 } 能叫别人做，敌人也行 | without by it is whoever pressed; "by" with an id makes someone else do it, enemies too
            ((Func<Row, Row>)ctx["play"])(new Row { { "motion", "yourmod:wave" } });
        }
        // 指南的挥手按钮到这里 | The guide's wave button ends here

        // 指南的人和动作登记从这里开始 | The guide's figure registration starts here
        public static void Register(Func<string, object> lookup)
        {
            var body = lookup("register_body") as Action<string, string, Row>;
            var motion = lookup("register_motion") as Action<string, string, Row>;
            var action = lookup("register_action") as Action<string, string, Row, Action<Row>>;
            // 没装长夜，或者接口版本低于 16 | The Long Night is missing, or its interface version is below 16
            if (body == null || motion == null || action == null) return;
            motion("yourmod", "lurch", Lurch());
            motion("yourmod", "wave", Wave());
            body("yourmod", "zombie", ZombieBody());
            action("yourmod", "wave", WaveButton(), DoWave);
        }
        // 指南的人和动作登记到这里 | The guide's figure registration ends here
    }
}
