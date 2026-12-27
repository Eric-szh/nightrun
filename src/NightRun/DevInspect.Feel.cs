#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
using UnityEngine.UI;
using UnityEngine;

namespace NightRun
{














    internal static partial class DevInspect
    {
        private static readonly LayoutEntry LearnRoomA = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "情境说明 · 两个没发现你的小偷", Slug = "learn-a", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "###########",
                "#.........#",
                "#P.....t..#",
                "#.........#",
                "#......t..#",
                "###########")
        };

        private static readonly LayoutEntry LearnRoomB = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "情境说明 · 一个拿枪的小偷", Slug = "learn-b", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "###########",
                "#.........#",
                "#P....C.g.#",
                "#.........#",
                "###########")
        };

        private static readonly LayoutEntry LearnRoomC = new LayoutEntry
        {
            Site = LayoutCatalog.ScavSite, Name = "情境说明 · 喝问你的拾荒客", Slug = "learn-c", Kind = RoomKind.Sneak, Danger = 2,
            Layout = new RoomLayout(0,
                "###########",
                "#.........#",
                "#P...s....#",
                "#.........#",
                "###########")
        };

        private static void AddLearnSteps()
        {
            FStep("learn-reset", "情境说明的记录从头来（内存里）：问号没点过、情境卡开启；开一份饱食和水分",
                () => { Learn.DevReset(false, true); RunSession.DevStartNeeds(); _note = Learn.DevNote(); return true; });
            PeekEnter(LearnRoomA, "第一次进战斗房间");
            _steps.Add(new Step
            {
                Slug = "learn-blink", Name = "第一间房：饱食压到饥饿档（右栏有'饥饿'小块），什么都不点",
                Look = "四张里右栏右上角'?'按钮的底色深浅不同（呼吸式地闪，青色淡淡地亮起又暗下去）；状态小块下面一张'基本操作'卡（标题条、右上角×、名词浅蓝），记录接在卡下面",
                Frames = 4, IntervalMs = 400,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Needs == null) return Fail("房间里没有饱食和水分");
                    b.Player.Needs.Fed = b.Cfg.HungryBelow - 100;
                    BattleView.DevReset();
                    _note = BattleView.DevCardNote() + "；闪 " + BattleView.DevPulse.ToString("0.00");
                    return true;
                },
                Check = () =>
                {
                    bool ok = Learn.Showing == "ops" && BattleView.DevPulse >= 0f && !Learn.HelpSeen;
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；闪到 " + BattleView.DevPulse.ToString("0.00") + "；" + Learn.DevNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-next", Name = "点'基本操作'卡的×",
                Look = "'基本操作'卡没了，换成'视野与察觉'卡（正文三段：扇形和黄色底、停在或经过即被发现、重甲和大型枪械）；'?'仍在闪",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    BattleView.DevCloseCard();
                    BattleView.DevReset();
                    _note = BattleView.DevCardNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok = Learn.Showing == "vision" && Learn.Seen("ops");
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-help-ops", Name = "点右栏右上角的'?'（操作页）",
                Look = "说明框顶边贴着状态小块的下面、整块盖住卡片和记录（看不到'记录'两字被压一半）；顶上四个页签'操作''视野''预告''要点'，'操作'亮着；每条名词浅蓝、说明白字，条目之间有空隙；最底下'再次点击问号以关闭。'；'?'不再闪",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    BattleView.DevReset();
                    BattleView.DevToggleHelp();
                    _note = BattleView.DevHelpNote();
                    return true;
                },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote();
                    bool ok = n.Contains("显示=True") && n.Contains("装得下=True") && n.Contains("页签 操作") && Learn.HelpSeen && BattleView.DevPulse < 0f && !BattleView.DevLogSpills;
                    return (ok ? "对：" : "不对：") + n + "；闪 " + BattleView.DevPulse.ToString("0.00") + "；" + BattleView.DevCardNote() + "；记录露到右栏外 " + BattleView.DevLogSpills;
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-help-vision", Name = "换到'视野'页",
                Look = "'视野'页签亮着；黄色底、脚下的黄色箭头……每条名词浅蓝，条目之间有空隙，字不出框",
                Stage = () => { if (Cur() == null) return false; BattleView.DevHelpTab(1); _note = BattleView.DevHelpNote(); return true; },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote();
                    return (n.Contains("页签 视野") && n.Contains("装得下=True") ? "对：" : "不对：") + n;
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-help-intents", Name = "换到'预告'页（2026-11-23 加）",
                Look = "'预告'页签亮着；'意图''追击''追击补步''追击的颜色''冲锋''横扫'每条名词浅蓝，条目之间有空隙，字不出框；四个页签的字都不出按钮",
                Stage = () => { if (Cur() == null) return false; BattleView.DevHelpTab(2); _note = BattleView.DevHelpNote(); return true; },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote();
                    return (n.Contains("页签 预告") && n.Contains("装得下=True") ? "对：" : "不对：") + n;
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-help-notes", Name = "换到'要点'页",
                Look = "'要点'页签亮着；一行'视野与察觉'（亮着，展开），下面是它的正文；没有'基本操作'（它就是操作页）；最底下一个按钮'初次遇到时显示：开启'",
                Stage = () => { if (Cur() == null) return false; BattleView.DevHelpTab(BattleView.NotesTab); _note = BattleView.DevHelpNote(); return true; },
                Check = () =>
                {
                    string n = BattleView.DevHelpNote();
                    return (n.Contains("页签 要点") && n.Contains("装得下=True") && Learn.On ? "对：" : "不对：") + n + "；" + Learn.DevNote();
                }
            });
            FStep("learn-help-close", "关上说明、关掉'视野与察觉'卡（不截图）", () =>
            {
                BattleView.DevHelpTab(0);
                BattleView.DevToggleHelp();
                BattleView.DevCloseCard();
                return true;
            });
            PeekEnter(LearnRoomA, "同一种房间再进一次");
            _steps.Add(new Step
            {
                Slug = "learn-again", Name = "再进一次同样的房间（两个没发现你的小偷），什么都不点",
                Look = "右栏没有卡片，记录紧接在状态小块下面；'?'不闪",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Needs != null) b.Player.Needs.Fed = b.Cfg.HungryBelow - 100;
                    BattleView.DevReset();
                    _note = BattleView.DevCardNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok = Learn.Showing == null && BattleView.DevPulse < 0f;
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            PeekEnter(LearnRoomB, "第一次碰到拿枪的人");
            _steps.Add(new Step
            {
                Slug = "learn-cover", Name = "第二间房：一个拿巢火、没发现你的小偷，中间一个箱子",
                Look = "右栏一张'掩体'卡：半掩体 -25、侧面不计、墙角、只护挨打的一方、相邻不计；没有再出'视野与察觉'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _note = BattleView.DevCardNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok = Learn.Showing == "cover";
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-off", Name = "点'?'、换到'要点'页、点底下的开关（整体关掉）",
                Look = "'要点'页列'视野与察觉''掩体'两条（'掩体'展开）；开关写'初次遇到时显示：关闭'；说明框后面的'掩体'卡已收掉",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    BattleView.DevReset();
                    BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(BattleView.NotesTab);
                    BattleView.DevToggleLearn();
                    _note = BattleView.DevHelpNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok = !Learn.On && Learn.Showing == null && Learn.Seen("cover");
                    return (ok ? "对：" : "不对：") + BattleView.DevHelpNote() + "；" + Learn.DevNote();
                }
            });
            FStep("learn-off-close", "关上说明（不截图）", () => { BattleView.DevHelpTab(0); BattleView.DevToggleHelp(); return true; });
            PeekEnter(LearnRoomC, "关着时碰到喝问");
            _steps.Add(new Step
            {
                Slug = "learn-off-room", Name = "第三间房（拾荒客营地）：拾荒客发现你、喝问你（开发直接设），情境说明关着",
                Look = "拾荒客头顶红色感叹号和回合数；右栏没有卡片",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Unit s = At(b, 5, 2);
                    if (s == null) return Fail("(5,2) 上没有拾荒客，布局变了");
                    s.Mood = Mood.Challenging;
                    s.ChallengeLeft = b.Cfg.ChallengeTurns;
                    s.Facing = Dir.Left;
                    s.Brain.Plan(b, s, new HashSet<int>());
                    BattleView.DevReset();
                    _note = Nm(s) + " " + s.Mood + "；" + BattleView.DevCardNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok = Learn.Showing == null && !Learn.Seen("challenge");
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-challenge", Name = "同一间房：把情境说明打开（要点页的开关，同一个函数）",
                Look = "右栏出'喝问与给予'卡：喝问、退出视野、到期或继续深入转为敌对；交易房；点击对方选'给予'再双击食物或水（需相邻，1 行动点）",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(BattleView.NotesTab);
                    BattleView.DevToggleLearn();
                    BattleView.DevHelpTab(0);
                    BattleView.DevToggleHelp();
                    BattleView.DevReset();
                    _note = BattleView.DevCardNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok = Learn.On && Learn.Showing == "challenge";
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            FStep("learn-challenge-close", "关掉'喝问与给予'卡（不截图）", () => { BattleView.DevCloseCard(); return true; });
            AlarmEnter(AlarmRoom, AlarmNext, "第一次碰到报警器");
            _steps.Add(new Step
            {
                Slug = "learn-alarm", Name = "装着报警器的房间，什么都不点",
                Look = "右栏一张'报警器'卡：有人发现你后冲向报警器、所有人转为敌对和增援、之后的房间人数增加；剪线钳'剪断'（1 行动点，无声，会被看见）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _note = BattleView.DevCardNote();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    bool ok = b != null && b.AlarmArmed && Learn.Showing == "alarm";
                    return (ok ? "对：" : "不对：") + "报警器装着=" + (b != null && b.AlarmArmed) + "；" + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "learn-downed", Name = "同一间房：关掉'报警器'卡，一个小偷倒地流血（开发直接设）",
                Look = "那个小偷倒在地上、头顶流血倒数；右栏一张'倒地与救治'卡：3 回合内无人包扎即死亡、钝器等只是昏迷；点击倒地的人选'包扎'再双击绷带或血袋；派系成员打死比打伤扣得多",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevCloseCard();
                    Unit v = null;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) { v = u; break; }
                    if (v == null) return Fail("房里没有能倒地的人");
                    v.Hp = 0;
                    v.Down = true;
                    v.Body = BodyState.Bleeding;
                    v.BleedOutLeft = b.Cfg.BleedOutTurns;
                    v.States.Put(new BleedState(true, 0));
                    BattleView.DevReset();
                    _note = Nm(v) + " 倒地流血；" + BattleView.DevCardNote();
                    return true;
                },
                Check = () =>
                {
                    bool ok = Learn.Showing == "downed" && Learn.Seen("alarm");
                    return (ok ? "对：" : "不对：") + BattleView.DevCardNote() + "；" + Learn.DevNote();
                }
            });
        }
    }
}

namespace NightRun
{
















    internal static partial class DevInspect
    {
        private static readonly string[] MentorExpectLines =
        {
            "哎，菜鸟。",
            "晚上出门，垃圾场可不是唯一的去处。",
            "下层区有些角落里堆着没人看管的货……或者说，看管它们的人不怎么讲道理。",
            "我在你的交通图上标了几个地方。",
            "有的地方只有老鼠和小偷；有的地方住着拾荒客，动了他们的东西，下层区的人会记住的。",
            "那可比拾荒危险得多。带上武器，多带几卷绷带。",
            "要是倒在了外面，你带去的东西多半就回不来了。王尔德那边或许有办法。",
            "*他从夹克口袋里掏出一本手册、一封信和一条头巾，放在了柜台上。*",
            "出门之前先读一读。祝你好运。",
        };


        private static void MCheck(string slug, string name, Func<string> check, float pause = 0f)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = false, Pause = pause,
                Stage = () =>
                {
                    string r = null;
                    ProbeLog.Try("巡检：核对 " + name, () => r = check());
                    if (r == null) r = "不对：核对时出错（看日志）";
                    _index.AppendLine("（不截图）" + slug + "  " + name);
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 核对：" + r);
                    return true;
                }
            });
        }

        private static string Tag(GameItem it, string key)
        {
            TagState t = it != null ? it.GetTagReadonly(key) : null;
            return t != null ? (t.GetString() ?? "") : "(没有标签)";
        }

        private static void AddMentorSteps()
        {
            KeepAfterLeave = true;
            _room = "mentor";


            MCheck("mentor-client", "造导师顾客，顺着对话链走一遍", () =>
            {
                StoreClient c = Mentor.CreateClient();
                string speaker = GameText.ClientName("name_mentor");
                string shown = GameText.ClientName("name_the_mentor");
                var bad = new List<string>();
                int n = 0;
                for (Dialogue d = c.mainDialogue; d != null && n < 20; d = d.nextDialogue, n++)
                {
                    ProbeLog.Line("[导师] 第 " + (n + 1) + " 句 说话人「" + d.title + "」：" + d.plainText + (d.endAction != null ? "　（挂了结束动作）" : ""));
                    if (!MentorEnglish && n < MentorExpectLines.Length && d.plainText != MentorExpectLines[n]) bad.Add("第 " + (n + 1) + " 句字不对");
                    if (d.title != speaker) bad.Add("第 " + (n + 1) + " 句说话人「" + d.title + "」");

                    if (d.endAction != null || d.startAction != null) bad.Add("第 " + (n + 1) + " 句挂了回调（存档 mod 会存不了）");
                }
                if (n != 9) bad.Add("共 " + n + " 句（预期 9）");
                if (c.identifier != "nightrun.mentor_nightrun") bad.Add("identifier " + c.identifier);
                if (c.displayName != shown || string.IsNullOrEmpty(shown)) bad.Add("名字「" + c.displayName + "」");
                if (c.spriteName != "mentor") bad.Add("形象 " + c.spriteName);
                if ((int)c.clientIntent != 5) bad.Add("clientIntent " + (int)c.clientIntent);
                if (c.dismissable) bad.Add("可以打发走");
                ProbeLog.Line("[导师] 顾客 " + c.identifier + "，名字「" + c.displayName + "」，形象 " + c.spriteName + "，clientIntent " + c.clientIntent + "（" + (int)c.clientIntent + "），能打发走 " + c.dismissable);
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（" + n + " 句，说话人「" + speaker + "」，顾客名「" + c.displayName + "」；逐句在 probe_log 的 [导师] 行）";
            });


            MCheck("mentor-pages", "手册七章的标题、先后、分组、正文（挪过的三段）", () =>
            {
                RulesConfig cfg = RunSession.Config;
                string sig = GameText.UI("intel_mentor_signature");
                var bad = new List<string>();
                MentorExpect[] expect = MentorExpected(cfg);
                int all = 0;
                foreach (MentorExpect e in expect) all |= e.P;
                int[] order = Mentor.ChaptersOf(all);
                if (order.Length != expect.Length) bad.Add("章数 " + order.Length);
                var distinct = new HashSet<string>();
                int total = 0;
                for (int k = 0; k < expect.Length; k++)
                {
                    MentorExpect e = expect[k];
                    if (k < order.Length && order[k] != e.P) bad.Add("第 " + (k + 1) + " 章应是 " + e.Title);
                    string title = Mentor.PageTitle(e.P), body = Mentor.PageBody(e.P, cfg);
                    string group = Loc.T(k < 3 ? "nightrun.handbook.group_depart" : "nightrun.handbook.group_ref");
                    if (Mentor.GroupOf(e.P) != group) bad.Add(e.Title + "：分在「" + Mentor.GroupOf(e.P) + "」");
                    ProbeLog.Line("[手册] " + group + " / " + title);
                    foreach (string para in body.Split('\n')) { ProbeLog.Line("[手册]   " + para); distinct.Add(para.Trim()); total++; }
                    if (title != e.Title) bad.Add(e.Title + "：标题「" + title + "」");
                    if (!body.StartsWith(" ")) bad.Add(e.Title + "：开头没有空格");
                    int paras = body.Split('\n').Length;
                    if (paras != e.Paras) bad.Add(e.Title + "：" + paras + " 段（预期 " + e.Paras + "）");
                    if (!body.TrimEnd().EndsWith(e.Tail)) bad.Add(e.Title + "：末段不是收在「" + e.Tail + "」");
                    foreach (string m in e.Must) if (!body.Contains(m)) bad.Add(e.Title + "：没有「" + m + "」");
                    if (body.Contains("{") || body.Contains("}")) bad.Add(e.Title + "：有没填的 {}");
                }

                if (distinct.Count != 42 || total != 43) bad.Add("段落共 " + total + "、去重 " + distinct.Count + "（预期 43、42）");
                string[] night = Mentor.PageBody(Mentor.PageNight, cfg).Split('\n'), stealth = Mentor.PageBody(Mentor.PageStealth, cfg).Split('\n');
                if (night.Length > 2 && stealth.Length > 3 && night[2].Trim() != stealth[3].Trim()) bad.Add("夜行第 3 段和潜行第 4 段不是同一句");
                if (Mentor.PageBody(Mentor.PageDrugs, cfg).Contains(MentorEnglish ? "Getting hit causes Pain" : "疼痛高了")) bad.Add("伤痛与药品里还有疼痛那段");
                if (MentorEnglish ? string.IsNullOrEmpty(sig) : sig != "——导师") bad.Add("署名「" + Mentor.Signature() + "」");
                if (cfg.AlcoholSafeLayers != cfg.OxymoSafeLayers || cfg.CaffeineSafeLayers != cfg.FantaSafeLayers || cfg.CigaretteSafeLayers != cfg.FantaSafeLayers || cfg.FantaHoldRounds != 2)
                    bad.Add("药品那页并成一组写的数分开了（安全层数或芬太片'两轮'），要改字");
                return bad.Count == 0 ? "对：七章先后、分组、段数、要紧的句子都在（全文在 probe_log 的 [手册] 行）" : "不对：" + string.Join("；", bad.ToArray());
            });


            MCheck("mentor-judge", "'夜行'站在不在交通图上、导师来不来、早上放哪几页", () =>
            {
                var bad = new List<string>();
                Action<string, bool, bool> eq = (what, got, want) => { if (got != want) bad.Add(what + " 得 " + got + "（预期 " + want + "）"); };

                eq("导师没讲过、没玩过", Mentor.Discovered(false, false, false), false);
                eq("导师讲过", Mentor.Discovered(false, true, false), true);
                eq("老存档玩过夜行", Mentor.Discovered(false, false, true), true);
                eq("跳过教程", Mentor.Discovered(true, false, false), true);

                eq("键 nightrun.rat_storage.alert", Mentor.PlayKey("nightrun.rat_storage.alert"), true);
                eq("键 loadout", Mentor.PlayKey("loadout"), true);
                eq("键 nightrun.den_seen", Mentor.PlayKey("nightrun.den_seen"), true);
                eq("键 nightrun.needs_intro", Mentor.PlayKey("nightrun.needs_intro"), true);
                eq("键 nightrun.went_once", Mentor.PlayKey("nightrun.went_once"), true);
                eq("键 nightrun.rat_storage.alert_day", Mentor.PlayKey("nightrun.rat_storage.alert_day"), false);
                eq("键 nightrun.dep_alcohol", Mentor.PlayKey("nightrun.dep_alcohol"), false);
                eq("键 nightrun.care.12", Mentor.PlayKey("nightrun.care.12"), false);
                eq("键 nightrun.mentor_intro", Mentor.PlayKey("nightrun.mentor_intro"), false);
                eq("键 nightrun.notes_given", Mentor.PlayKey("nightrun.notes_given"), false);
                eq("键 nightrun.pan_hint", Mentor.PlayKey("nightrun.pan_hint"), false);

                eq("第 4 天", Mentor.ShouldVisit(true, true, 4, false, false), true);
                eq("第 20 天（装 mod 时已过第 4 天）", Mentor.ShouldVisit(true, true, 20, false, false), true);
                eq("第 3 天", Mentor.ShouldVisit(true, true, 3, false, false), false);
                eq("第 6 天（装 mod 时已过第 4 天）", Mentor.ShouldVisit(true, true, 6, false, false), true);
                eq("第 7 天（原版导师自己来，顺延）", Mentor.ShouldVisit(true, true, 7, false, false), false);
                eq("第 8 天（原版导师自己来，顺延）", Mentor.ShouldVisit(true, true, 8, false, false), false);
                eq("还没讲夜间活动", Mentor.ShouldVisit(true, false, 6, false, false), false);
                eq("跳过教程", Mentor.ShouldVisit(false, true, 6, false, false), false);
                eq("讲过了", Mentor.ShouldVisit(true, true, 6, true, false), false);
                eq("玩过夜行", Mentor.ShouldVisit(true, true, 6, false, true), false);


                Action<string, int, int> eqi = (what, got, want) => { if (got != want) bad.Add(what + " 得 " + got + "（预期 " + want + "）"); };
                eqi("导师讲过、没出发过", Mentor.WantedPages(false, true, false, false), 3 | Mentor.Kit282 | Mentor.GuaranteeBit);
                eqi("导师讲过、出发过、没去过贼窝", Mentor.WantedPages(false, true, true, false), 3 | Mentor.Kit282 | Mentor.GuaranteeBit);
                eqi("导师讲过、去过贼窝", Mentor.WantedPages(false, true, true, true), 7 | Mentor.PageDrugs | Mentor.Kit282 | Mentor.GuaranteeBit);
                eqi("跳过教程、没去过贼窝", Mentor.WantedPages(true, false, false, false), 3 | Mentor.Kit282 | Mentor.GuaranteeBit);
                eqi("跳过教程、去过贼窝", Mentor.WantedPages(true, false, true, true), 7 | Mentor.PageDrugs | Mentor.Kit282 | Mentor.GuaranteeBit);
                eqi("老存档玩过夜行、没去过贼窝", Mentor.WantedPages(false, false, true, false), 3 | Mentor.Kit282 | Mentor.GuaranteeBit);
                eqi("老存档去过贼窝", Mentor.WantedPages(false, false, true, true), 7 | Mentor.PageDrugs | Mentor.Kit282 | Mentor.GuaranteeBit);
                eqi("新开局还没讲", Mentor.WantedPages(false, false, false, false), 0);

                eqi("兜底：还没讲、第 6 天", Mentor.WantedMorning(0, 6), 0);
                eqi("兜底：还没讲、第 7 天", Mentor.WantedMorning(0, 7), Mentor.GuaranteeBit);
                eqi("兜底：还没讲、第 30 天", Mentor.WantedMorning(0, 30), Mentor.GuaranteeBit);
                eqi("兜底：讲过、第 2 天", Mentor.WantedMorning(3 | Mentor.Kit282 | Mentor.GuaranteeBit, 2), 3 | Mentor.Kit282 | Mentor.GuaranteeBit);

                bool noMentor = Mentor.NoMentor(), done = Mentor.MentorDone(), played = Mentor.PlayedBefore();
                bool now = Mentor.StationShownNow();
                eq("开发版交通图", Mentor.StationShown(), true);
                eq("这个存档（跳过教程 " + noMentor + "，导师讲过 " + done + "，玩过夜行 " + played + "）", now, Mentor.Discovered(noMentor, done, played));
                AfterhourLocation loc = ModHelper.GetAfterhourLocation(NightRunMod.LocationId);
                bool listed = false;
                foreach (AfterhourLocation l in AfterhourLocation.GetDiscovered()) if (l == loc) listed = true;
                eq("原版 GetDiscovered 里有'夜行'", listed, true);
                List<string> keys = ModHelper.GetModDataKeys(NightRunMod.Id);
                ProbeLog.Line("[导师] 这个存档的 mod 数据键：" + (keys != null ? string.Join(", ", keys.ToArray()) : "(空)"));
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（这个存档：不看开发开关时交通图上" + (now ? "有" : "没有") + "'夜行'，跳过教程 " + noMentor + "、导师讲过 " + done + "、玩过夜行 " + played + "）";
            });


            _steps.Add(new Step
            {
                Slug = "transit-closed", Name = "交通图：'夜行'卡下面写今晚不开放的地点",
                Look = "'夜行'那张卡图片下面一条黄字标题'" + Loc.T("nightrun.board.closed_tag") + "'，下面'（仅限今天）'和地点名；字不出卡框、不叠",
                Stage = () =>
                {
                    TargetBoard.ForgetTonight();
                    TransitUI.Open(MapUIManager.Instance.transitPrefab);
                    return true;
                },
                Check = () =>
                {
                    AfterhourLocation loc = AfterhourLocation.Get(NightRunMod.LocationId);
                    List<string> names = TargetBoard.ClosedNames();
                    var events = loc != null ? loc.ActiveEvents : null;
                    string desc = events != null && events.Count == 1 ? events[0].GetDescription() : "";
                    bool ok = names.Count > 0 && names.TrueForAll(n => desc.Contains(n)) && loc.IsAvailable();
                    return (ok ? "对" : "不对") + "：事件 " + (events != null ? events.Count : -1) + " 条（要 1），说明'" + desc + "'，目标板灰着 " + string.Join("、", names.ToArray()) + "，'夜行'照常能去";
                }
            });


            _steps.Add(new Step { Slug = "transit-close", Name = "关掉交通图", Look = "", Shot = false, Stage = () => { TransitUI.Close(); return true; } });


            if (!MentorEnglish)
            {
            MCheck("mentor-threat", "目标板贼窝'威胁'一格的字（没去过 / 去过贼窝）、'戒备'一格还剩几天", () =>
            {
                RulesConfig cfg = RunSession.Config;
                LocationCard den = TargetBoard.ById(Sites.DenId), rat = TargetBoard.ById(Sites.RatId), scav = TargetBoard.ById(Sites.ScavId);
                var bad = new List<string>();
                Action<string, string, string> eq = (what, got, want) => { if (got != want) bad.Add(what + "「" + got + "」（预期「" + want + "」）"); };
                eq("贼窝没去过", TargetBoard.Threat(den, false, cfg), "少量手枪；路途较远，需饱食和水分");
                eq("贼窝去过", TargetBoard.Threat(den, true, cfg), "少量手枪");
                eq("鼠患没去过贼窝", TargetBoard.Threat(rat, false, cfg), "咬伤会导致流血");
                eq("营地没去过贼窝", TargetBoard.Threat(scav, false, cfg), "伤人、杀人或盗窃会降低声望");
                int k = cfg.AlertDecayDays;
                eq("戒备当天记的", TargetBoard.DevAlertDecayNote(5, 5, k), "，" + k + " 天后降 1 档");
                eq("戒备过了 " + (k - 1) + " 天", TargetBoard.DevAlertDecayNote(5, 5 + k - 1, k), "，1 天后降 1 档");
                eq("戒备刚降过一档", TargetBoard.DevAlertDecayNote(5, 5 + k, k), "，" + k + " 天后降 1 档");

                for (int passed = 0; passed < 2 * k; passed++)
                {
                    string note = TargetBoard.DevAlertDecayNote(0, passed, k);
                    int left = int.Parse(note.Substring(1, note.IndexOf(' ') - 1));
                    int before = Economy.CurrentAlert(3, 0, passed + left - 1, cfg), after = Economy.CurrentAlert(3, 0, passed + left, cfg);
                    if (after != before - 1) bad.Add("过了 " + passed + " 天写还剩 " + left + " 天，规则里那天 " + before + " → " + after);
                }
                return bad.Count == 0 ? "对：贼窝没去过写'少量手枪；路途较远，需饱食和水分'，去过只写'少量手枪'，别的地点不加；戒备还剩几天和规则层一致" : "不对：" + string.Join("；", bad.ToArray());
            });
            _steps.Add(new Step
            {
                Slug = "mentor-board", Name = "目标板选着贼窝，没去过贼窝",
                Look = "'情报'里'威胁'一行写'少量手枪；路途较远，需饱食和水分'，一行放得下、不压到左边'威胁'两个字；右边没有'饱食和水分'那一块",
                Stage = () =>
                {
                    RunSession.DevDenSeen = false;
                    if (!RunSession.DevBoardSelect(Sites.DenId)) return Fail("目标板选不了贼窝（目标板没开着？）");
                    return true;
                },
                Check = () =>
                {
                    bool has = TargetBoard.DevTexts.Contains("情报 威胁｜少量手枪；路途较远，需饱食和水分");
                    return (has ? "对" : "不对") + "：" + string.Join(" / ", TargetBoard.DevTexts.FindAll(s => s.StartsWith("情报 ")).ToArray());
                }
            });
            MCheck("mentor-board-seen", "目标板选着贼窝，去过贼窝", () =>
            {
                RunSession.DevDenSeen = true;
                if (!RunSession.DevBoardSelect(Sites.DenId)) return "不对：目标板选不了贼窝";
                bool has = TargetBoard.DevTexts.Contains("情报 威胁｜少量手枪");
                string got = string.Join(" / ", TargetBoard.DevTexts.FindAll(s => s.StartsWith("情报 威胁")).ToArray());
                RunSession.DevDenSeen = null;
                RunSession.DevBoardSelect(Sites.DenId);
                return (has ? "对" : "不对") + "：" + got;
            });

            }


            _steps.Add(new Step
            {
                Slug = "mentor-leave", Name = "回店（ModHelper.ReturnFromAfterhour(false)，地面上的测试装备照原版丢掉；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (!RunSession.Active) return Fail("不在夜行地点");
                    RunSession.DevHomeDirect();
                    return true;
                }
            });

            MCheck("georgio-scarf", "乔治奥卖头巾：来不来的判断、顾客是原版乔治奥卖家的样子、头巾放柜台后找得到", () =>
            {
                var bad = new List<string>();

                if (!ScarfSeller.ShouldVisit(true, false, false, false)) bad.Add("四样都满足却不来");
                if (ScarfSeller.ShouldVisit(false, false, false, false)) bad.Add("导师没给过也来了");
                if (ScarfSeller.ShouldVisit(true, true, false, false)) bad.Add("导师在补发也来了");
                if (ScarfSeller.ShouldVisit(true, false, true, false)) bad.Add("还有头巾也来了");
                if (ScarfSeller.ShouldVisit(true, false, false, true)) bad.Add("问过了还来");
                StoreClient c = ScarfSeller.CreateClient();
                int n = 0;
                for (Dialogue d = c.mainDialogue; d != null && n < 10; d = d.nextDialogue, n++)
                {
                    ProbeLog.Line("[乔治奥] 第 " + (n + 1) + " 句 说话人「" + d.title + "」：" + d.plainText);
                    if (string.IsNullOrEmpty(d.plainText)) bad.Add("第 " + (n + 1) + " 句没有字");
                    if (d.endAction != null || d.startAction != null) bad.Add("第 " + (n + 1) + " 句挂了回调（存档 mod 会存不了）");
                }
                if (n != ScarfSeller.LineCount) bad.Add("共 " + n + " 句（预期 " + ScarfSeller.LineCount + "）");
                if (c.identifier != ScarfSeller.ClientId) bad.Add("identifier " + c.identifier);
                if ((int)c.clientIntent != 2) bad.Add("clientIntent " + (int)c.clientIntent + "（要 2 卖家）");
                if (c.spriteName != "george") bad.Add("形象 " + c.spriteName);
                if (c.acceptDealDialogue == null || c.allDoneDialogue == null) bad.Add("缺成交、走人的对话");
                if (c.isOfferWholesale) bad.Add("货价打了折");
                GameItem scarf = Mentor.MakeScarf();
                bool placed = scarf != null && Mentor.Place(scarf);
                bool found = placed && ScarfSeller.ScarfAnywhere();
                if (!placed) bad.Add("头巾放不上柜台");
                else if (!found) bad.Add("头巾在柜台上却找不到");
                if (placed) { GameItem x = scarf; ProbeLog.Try("销毁测试放的头巾", () => x.Destroy()); }
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（" + n + " 句，顾客「" + c.displayName + "」，形象 " + c.spriteName + "，头巾放柜台后找得到 " + found + "）";
            });

            MCheck("scarf-dump", "垃圾场：乔治奥问过、店里没头巾时能搜出头巾；没问过搜不出", () =>
            {
                bool offeredWas = ModHelper.GetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, false);
                int nextWas = ModHelper.GetModDataInt(NightRunMod.Id, ScarfSeller.NextKey, 0);
                int notesWas = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                bool lostWas = ModHelper.GetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, false);
                var bad = new List<string>();
                bool any = ScarfSeller.ScarfAnywhere();
                Func<int> count = () =>
                {
                    int k = 0;
                    for (int i = 0; i < 1000; i++) if (LootRegistry.RollGroup("dumpingGroundTG") == Rules.Repute.HeadscarfId) k++;
                    return k;
                };
                int before = 0, after = 0;
                try
                {
                    ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, notesWas | Mentor.Scarf);
                    ModHelper.SetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, false);
                    ModHelper.SetModDataInt(NightRunMod.Id, ScarfSeller.NextKey, 0);
                    ModHelper.SetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, false);
                    before = count();
                    ModHelper.SetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, true);
                    after = count();
                }
                finally
                {
                    ModHelper.SetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, offeredWas);
                    ModHelper.SetModDataInt(NightRunMod.Id, ScarfSeller.NextKey, nextWas);
                    ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, notesWas);
                    ModHelper.SetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, lostWas);
                }
                if (before != 0) bad.Add("没问过也出了 " + before);
                if (any) bad.Add("开测时店里就有头巾，出不出没法验");
                else if (after < 10 || after > 70) bad.Add("问过了 1000 下出 " + after + "（3% 应在 30 上下）");
                GameItem it = ItemSpawner.Spawn(Rules.Repute.HeadscarfId);
                if (it == null || it.identifier != Rules.Repute.HeadscarfId) bad.Add("搜出来的头巾生成不出");
                else ProbeLog.Try("销毁测试头巾", () => it.Destroy());
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（没问过 " + before + "/1000，问过 " + after + "/1000）";
            });
            AddHandbookSteps();
            AddOldSaveSteps();
            AddMentorVisitSteps();
            AddScarfVisitSteps();
        }

        private static bool _gsOffered, _gsLost;
        private static int _gsNext, _gsNotes;
        private static HashSet<GameItem> _gsBefore = new HashSet<GameItem>();

        private static void GsDestroyScarves()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            var tops = new List<GameItem>(e.GetAllItems());
            tops.AddRange(e.GetAllAfterhourOwnedItems());
            var found = new List<GameItem>();
            foreach (GameItem top in tops)
                if (top != null)
                    foreach (GameItem it in GameBridge.SelfAndKids(top, "清头巾"))
                        if (it != null && it.identifier == Rules.Repute.HeadscarfId) found.Add(it);
            foreach (GameItem it in found) { GameItem x = it; ProbeLog.Try("销毁测试头巾", () => x.Destroy()); }
        }


        private static int GsQueued()
        {
            var mgr = new StoreClientManager();
            ScarfSeller.Queue(mgr, StoreStation.Instance.dayCounter);
            ScarfSeller.Queue(mgr, StoreStation.Instance.dayCounter);
            int n = 0;
            foreach (StoreClient c in mgr.clientStack) if (c != null && c.identifier == ScarfSeller.ClientId) n++;
            return n;
        }


        private static void AddScarfVisitSteps()
        {
            MCheck("georgio-queue", "乔治奥：没头巾、没问过时早上排他一个（不重复排）", () =>
            {
                _gsOffered = ModHelper.GetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, false);
                _gsLost = ModHelper.GetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, false);
                _gsNext = ModHelper.GetModDataInt(NightRunMod.Id, ScarfSeller.NextKey, 0);
                _gsNotes = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, _gsNotes | Mentor.Scarf);
                ModHelper.SetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, false);
                ModHelper.SetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, false);
                ModHelper.SetModDataInt(NightRunMod.Id, ScarfSeller.NextKey, 0);
                GsDestroyScarves();
                int n = GsQueued();
                return (n == 1 ? "对" : "不对") + "：排了 " + n + " 个（预期 1）";
            });
            _steps.Add(new Step
            {
                Slug = "georgio-walk", Name = "乔治奥排到队首，叫下一位", Shot = false, Pause = 7f,
                Stage = () =>
                {
                    PlayerStore ps = PlayerStore.Instance;
                    _gsBefore = SellerAmmo.CounterItems();
                    _mvClient = ScarfSeller.CreateClient();
                    _mvLines.Clear();
                    for (Dialogue d = _mvClient.mainDialogue; d != null && _mvLines.Count < 10; d = d.nextDialogue) _mvLines.Add(d);
                    ps.storeClientManager.AddNextClient(_mvClient);
                    if (!ps.CanNextClient()) return Fail("CanNextClient 为假");
                    ps.TryCallNextClient();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "georgio-talk", Name = "乔治奥开口后翻到第 3 句，停手，趁气泡还在截图", Pause = 2.5f,
                Look = "乔治奥第 3 句的气泡（价钱公道……扔回垃圾场），字整段在框内",
                Stage = () =>
                {
                    DialogUIManager ui = DialogUIManager.Instance;
                    if (ui == null || MvIndex(ui.currentDialog) < 0) return Fail("乔治奥走进来了，对话没开");
                    MvStartPump(ScarfSeller.LineCount - 1, 2f);
                    return true;
                }
            });

            WaitStep("georgio-offer-wait", "等乔治奥把头巾摆上柜台", new Till { What = "头巾摆上柜台", Ok = () => System.Linq.Enumerable.Any(SellerAmmo.CounterItems(), it => !_gsBefore.Contains(it) && it.identifier == Rules.Repute.HeadscarfId) });
            _steps.Add(new Step
            {
                Slug = "georgio-offer", Name = "乔治奥第 3 句：头巾摆上柜台，记下他来过了",
                Shot = false, Pause = 4f,
                Stage = () => true,
                Check = () =>
                {
                    int scarves = 0;
                    foreach (GameItem it in SellerAmmo.CounterItems()) if (!_gsBefore.Contains(it) && it.identifier == Rules.Repute.HeadscarfId) scarves++;
                    bool offered = ModHelper.GetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, false);
                    return (scarves == 1 && offered ? "对" : "不对") + "：柜台新多头巾 " + scarves + " 条，记下来过了 " + offered;
                }
            });
            _steps.Add(new Step
            {
                Slug = "georgio-leave", Name = "不买，让他走（原版 CurrentClientLeave）", Shot = false, Pause = 6f,
                Stage = () => { _mvPump++; DialogUIManager.Instance.CurrentClientLeave(0.1f); return true; }
            });
            MCheck("georgio-once", "没买之后不再排他；老记号也算来过；头巾找回来又丢了才再来一次", () =>
            {
                var bad = new List<string>();
                GsDestroyScarves();
                int after = GsQueued();
                if (after != 0) bad.Add("没买以后又排了 " + after);

                ModHelper.SetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, false);
                ModHelper.SetModDataInt(NightRunMod.Id, ScarfSeller.NextKey, 5);
                int old = GsQueued();
                if (old != 0) bad.Add("老存档还排了 " + old);
                GameItem scarf = Mentor.MakeScarf();
                if (!Mentor.Place(scarf)) bad.Add("头巾放不上柜台");
                int has = GsQueued();
                GsDestroyScarves();
                int again = GsQueued();
                if (has != 0 || again != 1) bad.Add("有头巾时排了 " + has + "、又丢了排了 " + again + "（预期 0、1）");

                ModHelper.SetModDataBool(NightRunMod.Id, ScarfSeller.OfferedKey, _gsOffered);
                ModHelper.SetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, _gsLost);
                ModHelper.SetModDataInt(NightRunMod.Id, ScarfSeller.NextKey, _gsNext);
                ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, _gsNotes);
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（没买后 " + after + "，老存档 " + old + "，有头巾 " + has + "，又丢 " + again + "）";
            });
        }

        private static bool MentorEnglish { get { return (GameText.Code() ?? "").StartsWith("en"); } }

        private sealed class MentorExpect
        {
            public int P, Paras;
            public string Title, Tail;
            public string[] Must;
        }


        private static MentorExpect[] MentorExpected(RulesConfig cfg)
        {
            Func<int, int, string, string, string[], MentorExpect> e = (p, paras, title, tail, must) => new MentorExpect { P = p, Paras = paras, Title = title, Tail = tail, Must = must };
            if (MentorEnglish)
                return new[]
                {
                    e(Mentor.PageNight, 7, "Night Run", "have Wild quiet the rumors.", new[] { "[Night Run]", "[Clear-Out]", "[Infiltration]", "challenges you", "<b>If you go down out there", "Smelling Salts" }),
                    e(Mentor.PageFight, 8, "Firefights", "except for the bosses.", new[] { "You have " + cfg.ActionPoints + " AP each turn", "handguns " + Battle.PistolShotAp(cfg) + " AP, rifle single shots " + Battle.RifleSingleAp(cfg) + " AP", "A melee sneak attack", "Wire Cutter", "Getting hit causes Pain" }),
                    e(Mentor.PageSupply, 5, "Supplies for the Road", "at other locations too.", new[] { "Food and Water", "costs " + cfg.CostOther + " AP", "<b>Water of unknown origin may be toxic.</b>", "Water Testing Strip", "Water Trading Manual" }),
                    e(Mentor.PageStealth, 5, "Stealth", "a few pieces of junk.", new[] { "a cone in front of them", "spent casings", "toy laser pointer", "Kotton Fabric", "challenges you", "drug machines" }),
                    e(Mentor.PageWitness, 8, "Witnesses", "Reputation and a bounty.", new[] { "is a witness", "an eye above their head", "<b>No one noticed you, and you attacked no one:</b>", "at most " + cfg.RepQuietLossCap() + " Reputation", "at most " + (-cfg.RepTripMax) + " per faction", "have no owner" }),
                    e(Mentor.PageGear, 6, "Gear", "restores Maintenance to 100%.", new[] { "temporary HP", "only one armor plate", "<b>Enemies wear armor too.</b>", "<b>Ordinary bullets barely hurt", "Gun Part" }),
                    e(Mentor.PageDrugs, 4, "Pain and Drugs", "will suffer for it.", new[] { "People in the Lower Levels", "Dream Dust " + cfg.DreamDustSafeLayers, "<b>Go past the safe layers", "Naloxone", "Composition Spectrometer" }),
                };
            return new[]
            {
                e(Mentor.PageNight, 7, "夜行", "托王尔德去平息风声。", new[] { "[夜行]", "[清剿]", "[潜入]", "喝问", "<b>如果在外面倒下，你将失去随身携带的全部物品，包括背包。</b>", "开通夜行保险", "嗅盐" }),
                e(Mentor.PageFight, 8, "交火", "头目除外。", new[] { "你每回合有 " + cfg.ActionPoints + " 点行动点。攻击一般消耗 " + cfg.CostAttack + " 点（手枪 " + Battle.PistolShotAp(cfg) + " 点、步枪单发 " + Battle.RifleSingleAp(cfg) + " 点），移动、搜索、开门、包扎等消耗 " + cfg.CostOther + " 点。", "从背后或侧面近战偷袭", "剪线钳", "疼痛高了" }),
                e(Mentor.PageSupply, 5, "远行补给", "也得留意这些了。", new[] { "饱食和水分", "在交火中这样做需要消耗 " + cfg.CostOther + " 点行动点", "<b>来路不明的水可能有毒。</b>", "水质检测试纸", "《水资源交易手册》" }),
                e(Mentor.PageStealth, 5, "潜行", "最好带上几件小垃圾。", new[] { "扇形", "扔出一把弹壳", "激光笔", "韧棉织物", "喝问", "制药机器" }),
                e(Mentor.PageWitness, 8, "目击者", "能得到声望和赏金。", new[] { "都是目击者", "一只眼睛", "<b>无人察觉，也没有攻击任何人：</b>", "至多损失 " + cfg.RepQuietLossCap() + " 点", "至多损失 " + (-cfg.RepTripMax) + " 点", "没有失主" }),
                e(Mentor.PageGear, 6, "装备", "保养度恢复至 100%。", new[] { "临时生命", "护甲板最多穿一块", "<b>敌人也会穿护甲。</b>", "<b>普通子弹难以对重型护甲板造成伤害</b>", "枪械零件" }),
                e(Mentor.PageDrugs, 4, "伤痛与药品", "白天的生意跟着吃亏。", new[] { "下层区的人靠酒", "梦尘 " + cfg.DreamDustSafeLayers + " 层", "<b>超过安全层数会当场损失生命并轻度中毒", "纳洛通", "成分光谱仪" }),
            };
        }



        private static int _hbNotes;
        private static bool _hbHad;
        private static GameItem _hbBook;

        private static int FiveChapters { get { return Mentor.PageNight | Mentor.PageFight | Mentor.PageGear | Mentor.PageStealth | Mentor.PageWitness; } }
        private static int SevenChapters { get { return FiveChapters | Mentor.PageSupply | Mentor.PageDrugs; } }

        private static void AddHandbookSteps()
        {
            MCheck("hb-begin", "记下 notes_given 原值", () =>
            {
                _hbHad = ModHelper.HasModData(NightRunMod.Id, Mentor.NotesKey);
                _hbNotes = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                return "记下：" + (_hbHad ? _hbNotes.ToString() : "没有这个键");
            });
            AddHandbookPages("5", "五章", () => FiveChapters, 9);
            AddHandbookPages("7", "七章", () => SevenChapters, 12);
            MCheck("hb-tab", "点页签：翻到那一章的头一页，再点回夜行", () =>
            {
                if (!Handbook.IsOpen) return "不对：手册没开着";
                PaperUI p = Handbook.DevPaper;
                p.FlipTo(0);
                var bad = new List<string>();
                CustomUIElement t = p.Get("tab_0_5");
                if (t == null || t.button == null) return "不对：第 1 页上没有第 6 个页签";
                t.button.onClick.Invoke();
                string title = HbText(p, "title_" + Handbook.Page);
                if (title != Mentor.PageTitle(Mentor.PageGear)) bad.Add("点第 6 个页签后标题「" + title + "」");
                CustomUIElement back = p.Get("tab_" + Handbook.Page + "_0");
                if (back == null || back.button == null) bad.Add("没有回夜行的页签"); else back.button.onClick.Invoke();
                if (Handbook.Page != 0) bad.Add("没回到第 1 页（在第 " + (Handbook.Page + 1) + " 页）");
                Handbook.Close();
                return bad.Count == 0 ? "对：页签点得动" : "不对：" + string.Join("；", bad.ToArray());
            });
        }

        private static string HbText(PaperUI p, string id)
        {
            CustomUIElement e = p.Get(id);
            TMPro.TMP_Text t = e != null && e.Rect != null ? e.Rect.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            return t != null ? t.text : "";
        }


        private static void AddHandbookPages(string tag, string what, Func<int> chapters, int most)
        {
            MCheck("hb-open" + tag, what + "：双击手册翻开，停在第 1 页", () =>
            {
                Handbook.Close();
                ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, chapters() | Mentor.HandbookBit);
                if (_hbBook != null) { GameItem x = _hbBook; _hbBook = null; ProbeLog.Try("销毁上一本", () => x.Destroy()); }
                _hbBook = DirectoryMaster.Item(Handbook.Id, true);
                if (_hbBook == null || _hbBook.onActivateSlotItemFunc == null) return "不对：手册造不出来或没有双击回调";
                _hbBook.onActivateSlotItemFunc(_hbBook, null, null);
                int n = Handbook.IsOpen ? Handbook.DevPaper.PageCount : 0;
                int need = Mentor.ChaptersOf(chapters()).Length;
                bool ok = Handbook.IsOpen && Handbook.Page == 0 && n >= need && n <= most && (MentorEnglish || n == need);
                return (ok ? "对" : "不对") + "：开着 " + Handbook.IsOpen + "，第 " + (Handbook.Page + 1) + " 页，共 " + n + " 页（" + need + " 章）";
            }, 1f);
            for (int i = 0; i < most; i++)
            {
                int page = i;
                _steps.Add(new Step
                {
                    Slug = "hb" + tag + "-p" + (page + 1), Name = "手册" + what + "第 " + (page + 1) + " 页",
                    Look = "线圈本：顶上蓝字'夜行手册'、章名、两行页签（出发须知、备查，两行的第一个页签对齐），正文和署名整段在纸内，底下页码和翻页箭头不压字（超过总页数的步子是最后一页，不用看）",
                    Stage = () =>
                    {
                        if (!Handbook.IsOpen) return Fail("手册没开着");
                        Handbook.DevPaper.FlipTo(Math.Min(page, Handbook.DevPaper.PageCount - 1));
                        return true;
                    },
                    Check = () =>
                    {
                        PaperUI p = Handbook.DevPaper;
                        if (!Handbook.IsOpen) return "不对：手册没开着";
                        if (page >= p.PageCount) return "对：没有这一页（共 " + p.PageCount + " 页）";
                        return HbOverflow(p, page);
                    }
                });
            }
        }


        private static string HbOverflow(PaperUI p, int page)
        {
            CustomUIElement flow = p.Get("body_" + page);
            if (flow == null || flow.Rect == null || p.Root == null) return "不对：没有正文框";
            var paper = (UnityEngine.RectTransform)p.Root.transform;
            var bad = new List<string>();
            int texts = 0, inBody = 0;
            foreach (TMPro.TMP_Text t in p.Root.GetComponentsInChildren<TMPro.TMP_Text>(false))
            {
                t.ForceMeshUpdate();
                if (t.textInfo.characterCount == 0) continue;
                texts++;
                if (t.transform.IsChildOf(flow.Rect)) inBody++;
                UnityEngine.RectTransform frame = t.transform.IsChildOf(flow.Rect) ? flow.Rect : paper;
                var c = new UnityEngine.Vector3[4];
                frame.GetWorldCorners(c);
                foreach (UnityEngine.Rect r in GlyphBoxes(t, 0, t.textInfo.characterCount - 1))
                    if (r.xMin < c[0].x - 2f || r.xMax > c[2].x + 2f || r.yMin < c[0].y - 2f || r.yMax > c[2].y + 2f) { bad.Add("「" + (t.text.Length > 16 ? t.text.Substring(0, 16) : t.text) + "」出框"); break; }
            }
            if (inBody == 0) bad.Add("正文一块字都没量到");
            return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（量了 " + texts + " 块字，共 " + p.PageCount + " 页）";
        }




        private static readonly string[] OldTitles =
        {
            "导师笔记：夜行", "导师笔记：交火", "导师笔记：装备", "导师笔记：头巾", "导师笔记：潜行", "导师笔记：目击者", "导师笔记：远行补给", "导师笔记：伤痛与药品", "导师笔记：药品",
            "Mentor's Note: Night Run", "Mentor's Note: Firefights", "Mentor's Note: Gear", "Mentor's Note: Headscarf", "Mentor's Note: Stealth", "Mentor's Note: Witnesses",
            "Mentor's Note: Supplies for the Road", "Mentor's Note: Pain and Drugs", "Mentor's Note: Drugs",
        };

        private static readonly List<GameItem> _osMade = new List<GameItem>(), _osOurs = new List<GameItem>(), _osKeep = new List<GameItem>();
        private static readonly List<string> _osBad = new List<string>();
        private static GameItem _osBook;

        private static GameItem OsItem(string id)
        {
            GameItem it = DirectoryMaster.Item(id, true);
            if (it == null) _osBad.Add(id + " 造不出来"); else _osMade.Add(it);
            return it;
        }

        private static GameItem OsPage(string title, bool ours)
        {
            GameItem it = OsItem("tutorial_page");
            if (it == null) return null;
            IntelHelper.InitTutorialPage(it, title, " 旧正文", "——导师");
            it.name = title;
            (ours ? _osOurs : _osKeep).Add(it);
            return it;
        }

        private static void OsInto(GameItem it, GameItem box, string where)
        {
            if (it == null || box == null) return;
            GraphUtils.TryAcceptAll(box, it, -1);
            if (ItemPlaces.Holder(it) != box) _osBad.Add(it.name + " 放不进" + where);
        }

        private static void OsCounter(GameItem it) { if (it != null && !Mentor.Place(it)) _osBad.Add(it.name + " 放不上柜台"); }

        private static bool OsAlive(GameItem it)
        {
            foreach (GameItem x in ItemPlaces.List(PlaceRules.MentorPapers)) if (x == it) return true;
            return false;
        }

        private static void OsClear()
        {
            _osMade.Reverse();
            foreach (GameItem it in _osMade) { GameItem x = it; if (x != null && OsAlive(x)) ProbeLog.Try("销毁老存档测试的东西", () => x.Destroy()); }
            _osMade.Clear(); _osOurs.Clear(); _osKeep.Clear(); _osBad.Clear();
        }

        private static List<GameItem> OsHandbooks() { return ItemPlaces.List(PlaceRules.MentorPapers).FindAll(x => x.identifier == Handbook.Id); }


        private static string OsCollect()
        {
            foreach (GameItem it in _osOurs) if (it != null && !OsAlive(it)) _osBad.Add("「" + it.name + "」收之前就没摆上");
            foreach (GameItem it in _osKeep) if (it != null && !OsAlive(it)) _osBad.Add("「" + it.name + "」收之前就没摆上");
            int before = OsHandbooks().Count;
            int given = Mentor.GiveHandbook(FiveChapters, FiveChapters, "无人测试");
            foreach (GameItem it in OsHandbooks()) if (!_osMade.Contains(it)) _osMade.Add(it);
            var bad = new List<string>(_osBad);
            if (given != (FiveChapters | Mentor.HandbookBit)) bad.Add("记的位 " + given);
            if (OsHandbooks().Count != before + 1) bad.Add("手册 " + before + " → " + OsHandbooks().Count);
            foreach (GameItem it in _osOurs) if (it != null && OsAlive(it)) bad.Add("没收走「" + it.name + "」");
            foreach (GameItem it in _osKeep) if (it != null && !OsAlive(it)) bad.Add("少了「" + it.name + "」");
            return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（收 " + _osOurs.Count + " 张，留 " + _osKeep.Count + " 张）";
        }

        private static void AddOldSaveSteps()
        {
            MCheck("old-scattered", "老存档一：旧纸页散在柜台、背包、口袋、档案箱、空导师手册里；改过名的、认不出标题的、原版的不动", () =>
            {
                Handbook.Close();
                if (_hbBook != null) { GameItem x = _hbBook; _hbBook = null; ProbeLog.Try("销毁翻开用的手册", () => x.Destroy()); }
                OsClear();
                EmporiumEntry em = EmporiumEntry.Instance;
                GameItem bag = ModHelper.SpawnItem("backpack_large");
                if (bag != null) _osMade.Add(bag);
                if (bag == null || em.afterhourPocketSlotInvBackpack.childItem != null) _osBad.Add("背包生成不了或背包格有东西");
                else GraphUtils.TryAcceptAll(em.afterhourPocketSlotInvBackpack, bag, -1);
                GameItem box = em.docInvElement != null ? em.docInvElement.childItem : null;
                for (int k = 0; k < OldTitles.Length; k++)
                {
                    GameItem page = OsPage(OldTitles[k], true);
                    if (page == null) continue;
                    if (k % 3 == 0) OsCounter(page);
                    else if (k % 3 == 1) OsInto(page, bag, "背包");
                    else if (box != null) OsInto(page, box, "档案箱");
                    else if (em.docInvElement != null) em.docInvElement.TryAcceptAll(page);
                }
                GameItem renamed = OsPage(OldTitles[0], false);
                if (renamed != null) { GeneralHelper.SetCustomName(renamed, "我记的账"); OsCounter(renamed); }
                OsCounter(OsPage("导师笔记：没发过的", false));
                OsCounter(OsPage(GameText.UI("intel_mentor_note_afterhours_title"), false));
                return OsCollect();
            }, 1f);
            MCheck("old-folder", "老存档二：纸页都在夜行文件夹里，收完文件夹一起收走", () =>
            {
                OsClear();
                GameItem folder = OsItem(Folder.Id);
                OsCounter(folder);
                for (int k = 0; k < 7; k++) OsInto(OsPage(OldTitles[k], true), folder, "文件夹");
                string r = OsCollect();
                return folder != null && OsAlive(folder) ? "不对：空文件夹还在；" + r : r;
            }, 1f);
            MCheck("old-mixed", "老存档三：文件夹里混着原版导师的纸，文件夹和原版的纸留着", () =>
            {
                OsClear();
                GameItem folder = OsItem(Folder.Id);
                OsCounter(folder);
                for (int k = 0; k < 3; k++) OsInto(OsPage(OldTitles[k], true), folder, "文件夹");
                GameItem vanilla = OsPage(GameText.UI("intel_mentor_note_afterhours_title"), false);
                OsInto(vanilla, folder, "文件夹");
                string r = OsCollect();
                if (folder == null || !OsAlive(folder) || ItemPlaces.Holder(vanilla) != folder) r = "不对：文件夹或里面原版的纸没了；" + r;
                return r;
            }, 1f);
            MCheck("old-full", "老存档四：柜台放满，什么都不记、纸页一张不动", () =>
            {
                OsClear();
                GameItem folder = OsItem(Folder.Id);
                OsCounter(folder);
                for (int k = 0; k < 3; k++) OsInto(OsPage(OldTitles[k], true), folder, "文件夹");
                OsCounter(OsPage(OldTitles[3], true));
                for (int k = 0; k < 200; k++)
                {
                    GameItem filler = DirectoryMaster.Item("kitchen_knife", true);
                    if (!Mentor.Place(filler)) { if (filler != null) filler.Destroy(); break; }
                    _osMade.Add(filler);
                }

                for (int k = 0; k < 100; k++)
                {
                    GameItem filler = DirectoryMaster.Item("glass_shard", true);
                    if (!Mentor.Place(filler)) { if (filler != null) filler.Destroy(); break; }
                    _osMade.Add(filler);
                }
                int before = OsHandbooks().Count;
                int given = Mentor.GiveHandbook(FiveChapters, FiveChapters, "无人测试：柜台满");
                var bad = new List<string>(_osBad);
                if (given != FiveChapters) bad.Add("记的位 " + given);
                if (OsHandbooks().Count != before) bad.Add("手册多了");
                foreach (GameItem it in _osOurs) if (!OsAlive(it)) bad.Add("少了「" + it.name + "」");
                if (folder == null || !OsAlive(folder)) bad.Add("文件夹没了");
                return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "（柜台塞了 " + _osMade.Count + " 件）";
            }, 1f);

            _steps.Add(new Step
            {
                Slug = "old-book-full", Name = "原版导师手册里放一张我们的旧纸页（收走以前）",
                Look = "下面店里的库存里一本原版导师手册（图是夹着纸的样子）和一本夜行手册",
                Stage = () =>
                {
                    OsClear();
                    _osBook = OsItem("tutorial_book");

                    GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, _osBook, -1);
                    GameItem shown = OsItem(Handbook.Id);
                    GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, shown, -1);
                    OsInto(OsPage(OldTitles[0], true), _osBook, "导师手册");
                    return true;
                },
                Check = () => (_osBad.Count == 0 ? "对" : "不对：" + string.Join("；", _osBad.ToArray())) + "：占格 " + OsShape(_osBook)
            });
            _steps.Add(new Step
            {
                Slug = "old-book-empty", Name = "收走以后原版导师手册的样子",
                Look = "同一本原版导师手册：图回到空册的样子，没有画坏、没有和旁边叠住",
                Stage = () => { _note = OsCollect(); return true; },
                Check = () => (_note.StartsWith("对") && _osBook != null && OsAlive(_osBook) ? "对" : "不对") + "：占格 " + OsShape(_osBook) + "；" + _note
            });
            MCheck("hb-lost", "丢了怎么补：没记要找不找；记了、手册还在不补；哪儿都没有就清位；放上柜台就记要找；之后有新章弹提示条", () =>
            {
                OsClear();
                var bad = new List<string>();
                                int had = FiveChapters | Mentor.HandbookBit;
                foreach (GameItem it in OsHandbooks()) { GameItem x = it; ProbeLog.Try("清掉手册", () => x.Destroy()); }
                ModHelper.SetModDataBool(NightRunMod.Id, Mentor.CheckKey, false);
                if (Mentor.LookForHandbook(had) != had) bad.Add("没倒下过也清了位");
                GameItem book = OsItem(Handbook.Id);
                OsCounter(book);
                ModHelper.SetModDataBool(NightRunMod.Id, Mentor.CheckKey, true);
                if (Mentor.LookForHandbook(had) != had) bad.Add("手册还在却清了位");
                if (book != null) book.Destroy();
                ModHelper.SetModDataBool(NightRunMod.Id, Mentor.CheckKey, true);
                if (Mentor.LookForHandbook(had) != FiveChapters) bad.Add("丢了没清位");
                if (ModHelper.GetModDataBool(NightRunMod.Id, Mentor.CheckKey, false)) bad.Add("倒下的记号没清");
                if (Mentor.GiveHandbook(SevenChapters, had, "无人测试：新章") != (SevenChapters | Mentor.HandbookBit)) bad.Add("新章没记上");

                if (Mentor.GiveHandbook(FiveChapters, 0, "无人测试：刚放上") != had) bad.Add("刚放上没记位");
                if (!ModHelper.GetModDataBool(NightRunMod.Id, Mentor.CheckKey, false)) bad.Add("刚放上没记要找");
                EmporiumEntry.Instance.ClearFrontInv();
                if (OsHandbooks().Count != 0) bad.Add("原版清完柜台手册还在");
                if (Mentor.LookForHandbook(had) != FiveChapters) bad.Add("柜台上清掉后没清位");
                int again = Mentor.GiveHandbook(FiveChapters, FiveChapters, "无人测试：第二天补一本");
                if (again != had || OsHandbooks().Count != 1) bad.Add("第二天没补上");
                foreach (GameItem it in OsHandbooks()) if (!_osMade.Contains(it)) _osMade.Add(it);
                ModHelper.SetModDataBool(NightRunMod.Id, Mentor.CheckKey, false);
                if (_hbHad) ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, _hbNotes); else ModHelper.RemoveModData(NightRunMod.Id, Mentor.NotesKey);
                OsClear();
                return bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray());
            });
        }

        private static string OsShape(GameItem it)
        {
            if (it == null) return "没有";
            var b = new GridShapeBuilder(it.shape);
            return b.width + "×" + b.height;
        }


        private static List<UnityEngine.Rect> GlyphBoxes(TMPro.TMP_Text t, int from, int to)
        {
            var r = new List<UnityEngine.Rect>();
            for (int k = from; k <= to && k < t.textInfo.characterCount; k++)
            {
                var c = t.textInfo.characterInfo[k];
                if (!c.isVisible) continue;
                UnityEngine.Vector3 a = t.transform.TransformPoint(c.bottomLeft), b = t.transform.TransformPoint(c.topRight);
                r.Add(UnityEngine.Rect.MinMaxRect(a.x, a.y, b.x, b.y));
            }
            return r;
        }



        private static StoreClient _mvClient;
        private static readonly List<Dialogue> _mvLines = new List<Dialogue>();
        private static HashSet<GameItem> _mvBefore = new HashSet<GameItem>();
        private static readonly List<GameItem> _mvNew = new List<GameItem>();
        private static bool _mvHadIntro, _mvIntro, _mvHadNotes;
        private static int _mvNotes, _mvPump;

        private static int MvIndex(Dialogue d) { return d == null ? -1 : _mvLines.IndexOf(d); }





        private static void MvPump(int serial, int target, float until, int last)
        {
            if (serial != _mvPump || !_running) return;
            DialogUIManager ui = DialogUIManager.Instance;
            int at = ui != null ? MvIndex(ui.currentDialog) : -1;
            if (at != last) ProbeLog.Line("[巡检·导师上门] 现在第 " + (at + 1) + " 句（" + (at < 0 ? "不是导师的句子 / 对话已结束" : "等翻页 " + ui.isWaitingForManualAdvance) + "）");
            if (at >= target || UnityEngine.Time.unscaledTime > until)
            {
                ProbeLog.Line("[巡检·导师上门] 推到第 " + (at + 1) + " 句停手（目标第 " + (target + 1) + " 句）");
                ProbeLog.Flush();
                return;
            }
            if (ui != null && at >= 0) ui.OnAdvancePressed();
            ModHelper.Delay(NightRunMod.Id, 0.3f, () => MvPump(serial, target, until, at));
        }

        private static void MvStartPump(int target, float seconds)
        {
            int serial = ++_mvPump;
            MvPump(serial, target, UnityEngine.Time.unscaledTime + seconds, -2);
        }

        private static string MvNewPages()
        {
            _mvNew.Clear();
            var names = new List<string>();
            foreach (GameItem it in SellerAmmo.CounterItems())
                if (!_mvBefore.Contains(it)) { _mvNew.Add(it); names.Add(it.identifier + "「" + it.name + "」"); }
            return names.Count == 0 ? "（柜台上没有新东西）" : string.Join("、", names.ToArray());
        }

        private static void AddMentorVisitSteps()
        {
            _steps.Add(new Step
            {
                Slug = "mentor-visit", Name = "导师真上门：排到队首（StoreClientManager.AddNextClient），叫下一位（PlayerStore.TryCallNextClient，原版叫顾客走进来那一条）", Shot = false, Pause = 7f,
                Stage = () =>
                {
                    PlayerStore ps = PlayerStore.Instance;
                    if (ps == null || ps.storeClientManager == null) return Fail("没有 PlayerStore / 顾客队伍");

                    _mvHadIntro = ModHelper.HasModData(NightRunMod.Id, Mentor.MentorKey);
                    _mvIntro = Mentor.MentorDone();
                    _mvHadNotes = ModHelper.HasModData(NightRunMod.Id, Mentor.NotesKey);
                    _mvNotes = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                    ModHelper.SetModDataBool(NightRunMod.Id, Mentor.MentorKey, false);
                    ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                    _mvBefore = SellerAmmo.CounterItems();
                    _mvClient = Mentor.CreateClient();
                    _mvLines.Clear();
                    for (Dialogue d = _mvClient.mainDialogue; d != null && _mvLines.Count < 20; d = d.nextDialogue) _mvLines.Add(d);
                    bool hadClient = ps.currentClientInstance != null;
                    ps.storeClientManager.AddNextClient(_mvClient);
                    bool can = ps.CanNextClient();
                    ProbeLog.Line("[巡检·导师上门] 原值 mentor_intro " + (_mvHadIntro ? _mvIntro.ToString() : "(没有这个键)") + "，notes_given " + (_mvHadNotes ? _mvNotes.ToString() : "(没有这个键)")
                        + "；已有当前顾客 " + hadClient + "，队里 " + ps.storeClientManager.clientStack.Count + " 位，CanNextClient " + can + "，柜台原有 " + _mvBefore.Count + " 件");
                    if (!can) return Fail("CanNextClient 为假（已有当前顾客 " + hadClient + "）");
                    ps.TryCallNextClient();
                    ProbeLog.Flush();
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "mentor-talk", Name = "导师开口后，照按空格的那条路（OnAdvancePressed）推到第 8 句，停手等它自己跑完", Shot = false, Pause = 16f,
                Stage = () =>
                {
                    PlayerStore ps = PlayerStore.Instance;
                    StoreClient cur = ps != null && ps.currentClientInstance != null ? ps.currentClientInstance.GetClientBlueprint() : null;
                    DialogUIManager ui = DialogUIManager.Instance;
                    int at = ui != null ? MvIndex(ui.currentDialog) : -1;
                    ProbeLog.Line("[巡检·导师上门] 走进来之后：当前顾客 " + (cur != null ? cur.identifier : "null") + "（是这一位 " + (cur == _mvClient) + "），isClientArrived " + (ps != null && ps.isClientArrived)
                        + "，对话在第 " + (at + 1) + " 句，主对话开了 " + (_mvClient != null && _mvClient.isMainDialogueStarted));
                    if (cur != _mvClient) return Fail("导师没成为当前顾客（当前 " + (cur != null ? cur.identifier : "null") + "）");
                    if (at < 0) return Fail("导师走进来了，对话没开（原版 OnNextClientArrived 没调 StartMainDialogue？）");
                    MvStartPump(Mentor.GiveLine, 14f);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "mentor-give", Name = "导师第 8 句说完（等翻页满 1.1 秒）：柜台上应多手册、头巾、担保函",
                Look = "导师站在柜台后，气泡里是第 8 句'*他从夹克口袋里掏出一本手册、一封信和一条头巾，放在了柜台上。*'；柜台上多了一本夜行手册、一条头巾和一封担保函（乔·王尔德），没有便签和文件夹",
                Stage = () =>
                {
                    DialogUIManager ui = DialogUIManager.Instance;
                    int at = ui != null ? MvIndex(ui.currentDialog) : -1;
                    _note = "对话在第 " + (at + 1) + " 句";
                    return true;
                },
                Check = () =>
                {
                    DialogUIManager ui = DialogUIManager.Instance;
                    int at = ui != null ? MvIndex(ui.currentDialog) : -1;
                    int given = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                    string got = MvNewPages();
                    bool book = false, scarf = false, letter = false;
                    foreach (GameItem it in _mvNew)
                    {
                        if (it.identifier == Handbook.Id) book = true;
                        if (it.identifier == Rules.Repute.HeadscarfId) scarf = true;
                        if (it.identifier == Guarantee.Id) letter = true;
                    }
                    int want = FiveChapters | Mentor.Scarf | Mentor.GuaranteeBit | Mentor.HandbookBit;
                    bool ok = at == Mentor.GiveLine && given == want && book && scarf && letter && _mvNew.Count == 3;
                    return (ok ? "对" : "不对") + "：对话在第 " + (at + 1) + " 句（预期 8），notes_given " + given + "（预期 " + want + "），手册 " + book + "，头巾 " + scarf + "，担保函 " + letter + "，柜台新多 " + _mvNew.Count + " 件（预期 3）：" + got;
                }
            });
            _steps.Add(new Step
            {
                Slug = "mentor-end", Name = "翻到第 9 句（末句），停手等原版自己结束对话、导师走人", Shot = false, Pause = 9f,
                Stage = () =>
                {
                    MvStartPump(Mentor.EndLine, 6f);
                    return true;
                }
            });
            MCheck("mentor-gone", "第 9 句之后：mentor_intro 为真、日志有'[导师] 讲完'、导师不再是当前顾客", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                StoreClient cur = ps != null && ps.currentClientInstance != null ? ps.currentClientInstance.GetClientBlueprint() : null;
                bool done = Mentor.MentorDone();
                ProbeLog.Flush();
                string log = ModHelper.ReadModDataFileText(NightRunMod.Id, "probe_latest.txt") ?? "";
                bool said = log.Contains("[导师] 讲完，记下 " + Mentor.MentorKey + "，走人");
                bool gone = cur == null || cur.identifier != Mentor.ClientId;
                DialogUIManager ui = DialogUIManager.Instance;
                bool talking = ui != null && MvIndex(ui.currentDialog) >= 0;
                bool ok = done && said && gone && !talking;
                return (ok ? "对" : "不对") + "：mentor_intro " + done + "，日志有'[导师] 讲完' " + said + "，当前顾客 " + (cur != null ? cur.identifier : "null") + "，导师的句子还在对话框里 " + talking;
            });

            MCheck("mentor-counter", "担保函、头巾、公告册子、重编程送的左轮和子弹放在柜台上没拿走就出门：记回没给过；用掉的、摆着卖没买的头巾不补", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                const int both = Mentor.Scarf | Mentor.GuaranteeBit;
                const string bookKey = "notice_book_given";
                e.ClearFrontInv();
                ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, Mentor.PlacePages(both, 0, "无人测试 mentor-counter"));
                ModHelper.SetModDataBool(NightRunMod.Id, bookKey, false);
                UpdateNotice.MorningBook("无人测试 mentor-counter");
                e.OnLeaveStore();
                e.OnArriveStore();
                int left = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, -1);
                bool book = ModHelper.GetModDataBool(NightRunMod.Id, bookKey);

                ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, both);
                PlayerStore.Instance.AddDirectSellingItemToTableMiddle(Mentor.MakeScarf(), false);
                e.OnLeaveStore();
                e.OnArriveStore();
                int kept = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, -1);

                MindPerks.OnAdded(Perks.OldGun);
                e.OnLeaveStore();
                e.OnArriveStore();
                bool gun = ModHelper.GetModDataBool(NightRunMod.Id, "perk_oldgun_owed", false), ammo = ModHelper.GetModDataBool(NightRunMod.Id, "perk_oldgun_ammo_owed", false);

                MindPerks.OnRemoved(Perks.OldGun);
                MindPerks.OnAdded(Perks.OldGun);
                bool again = false;
                foreach (GameItem it in e.frontInvinvElement.childItems) again |= it.IsTag(MindPerks.GiftAmmo);
                foreach (string key in new[] { "perk_oldgun_issued", "perk_oldgun_owed", "perk_oldgun_ammo_owed" }) ModHelper.RemoveModData(NightRunMod.Id, key);
                MindPerks.OnAdded(Perks.OldGun);
                foreach (GameItem it in e.frontInvinvElement.childItems) if (it.IsTag(MindPerks.GiftAmmo)) GameBridge.SetAmmoRounds(it, 1);
                e.OnLeaveStore();
                e.OnArriveStore();
                bool used = ModHelper.GetModDataBool(NightRunMod.Id, "perk_oldgun_ammo_owed", false);
                foreach (string key in new[] { "perk_oldgun_issued", "perk_oldgun_owed", "perk_oldgun_ammo_owed" }) ModHelper.RemoveModData(NightRunMod.Id, key);
                return (left == 0 && !book && kept == both && gun && ammo && !again && !used ? "对" : "不对") + "：没拿走就出门后 notes_given " + left + "、册子给过 " + book + "、欠左轮 " + gun + "、欠子弹 " + ammo + "、装回又发了 " + again + "、打过的盒子记欠 " + used + "；用掉和摆着卖之后 " + kept + "（应是 " + both + "）";
            });
            MCheck("mentor-restore", "复原：mod 数据 mentor_intro、notes_given 回到测前，销毁导师放的东西", () =>
            {
                _mvPump++;
                MvNewPages();
                int destroyed = 0;
                foreach (GameItem it in _mvNew) { GameItem x = it; if (x != null && (x.identifier == Handbook.Id || x.identifier == Rules.Repute.HeadscarfId || x.identifier == Guarantee.Id)) { ProbeLog.Try("销毁导师放的东西", () => x.Destroy()); destroyed++; } }
                if (_mvHadIntro) ModHelper.SetModDataBool(NightRunMod.Id, Mentor.MentorKey, _mvIntro); else ModHelper.RemoveModData(NightRunMod.Id, Mentor.MentorKey);
                if (_mvHadNotes) ModHelper.SetModDataInt(NightRunMod.Id, Mentor.NotesKey, _mvNotes); else ModHelper.RemoveModData(NightRunMod.Id, Mentor.NotesKey);
                bool ok = ModHelper.HasModData(NightRunMod.Id, Mentor.MentorKey) == _mvHadIntro && Mentor.MentorDone() == (_mvHadIntro && _mvIntro)
                       && ModHelper.HasModData(NightRunMod.Id, Mentor.NotesKey) == _mvHadNotes && ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0) == (_mvHadNotes ? _mvNotes : 0);
                return (ok ? "对" : "不对") + "：销毁 " + destroyed + " 件；mentor_intro " + (_mvHadIntro ? Mentor.MentorDone().ToString() : "已删键") + "，notes_given " + (_mvHadNotes ? ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0).ToString() : "已删键");
            });
        }
    }
}


namespace NightRun
{









    internal static partial class DevInspect
    {
        private const string FeelRoom = "range-half";
        private const string FeelTurnRoom = "scav-boss-1";
        private const ulong FeelSeed = 2720001UL;
        private const float FeelSlowMax = 1.2f;
        private static int _fArcs, _fShakes, _fWhite, _fSoft, _fTopples, _fCrits, _fBanners;
        private static readonly Dictionary<string, float> _feelTurn = new Dictionary<string, float>();
        private static readonly Dictionary<string, int> _feelTurnEvents = new Dictionary<string, int>();

        private static void FeelMark()
        {
            _fArcs = BattleView.DevArcs; _fShakes = BattleView.DevShakes; _fWhite = BattleView.DevFlashWhite; _fSoft = BattleView.DevFlashSoft;
            _fTopples = BattleView.DevTopples; _fCrits = BattleView.DevCritHits; _fBanners = BattleView.DevBanners;
        }

        private static string FeelDelta()
        {
            return "弧线 " + (BattleView.DevArcs - _fArcs) + "、震屏 " + (BattleView.DevShakes - _fShakes) + "、闪白 " + (BattleView.DevFlashWhite - _fWhite)
                + "、闪浅黄 " + (BattleView.DevFlashSoft - _fSoft) + "、倒下动画 " + (BattleView.DevTopples - _fTopples) + "、暴击 " + (BattleView.DevCritHits - _fCrits)
                + "、横幅 " + (BattleView.DevBanners - _fBanners);
        }


        private static bool FeelPickThrow(string id, ItemKind kind)
        {
            string why;
            if (ChainsFound(id, out why) == null) return Fail("塞不进 " + id + "：" + why);
            if (!UseVia(kind)) return false;
            return BattleView.Throwing || Fail("双击 " + id + " 后没进入选落点");
        }

        private static void FeelThrowStep(string slug, string name, string id, ItemKind kind, Pos at, System.Func<string> check)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Frames = 30, IntervalMs = 50, Look = "只看自动核对",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!FeelPickThrow(id, kind)) return false;
                    FeelMark();
                    return true;
                },
                Act = () => { BattleView.DevClick(at.X, at.Y, false); return true; },
                Check = check
            });
        }


        private static bool FeelKill(Unit t, bool crit)
        {
            Battle b = Cur();
            if (b == null || t == null || t.Down) return Fail("没有能打的木人");
            t.Hp = crit ? Mathf.Max(t.Hp, 30) : 1;
            int h = GunHand(b);
            if (h < 0) return Fail("手上没有枪");
            WeaponSpec w = b.Player.Hands[h].Weapon;
            int st = w.Style, per = b.Cfg.CritPermillePer10Style, max = b.Cfg.CritMaxPermille;
            if (crit) { w.Style = 100; b.Cfg.CritPermillePer10Style = 1000; b.Cfg.CritMaxPermille = 1000; }
            try { return ShootSure(t); }
            finally { w.Style = st; b.Cfg.CritPermillePer10Style = per; b.Cfg.CritMaxPermille = max; }
        }





        private static void FeelDownStep(string slug, bool shakeOn)
        {
            ExpEnter(FeelTurnRoom, shakeOn ? "动效：打倒" : "动效：开关关掉时打倒", FeelSeed);
            _steps.Add(new Step
            {
                Slug = slug, Frames = 40, IntervalMs = 50, LogTail = 6, Look = "只看自动核对",
                Name = shakeOn ? "冲锋枪把一个血压到 1 的人打倒：停顿、震屏、倒下动画，震完地图层回原位"
                               : "模组设置'画面震动''闪光'都关：把一个血压到 1 的人打倒，不震",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!ModSettings.DevSetFeel(shakeOn, shakeOn)) return Fail("模组设置两项没登记上");
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    Unit t; Pos s;
                    if (!LagStand(b, out t, out s)) return Fail("找不到离人 1–6 格、打得到的空格");
                    Teleport(b, s);
                    HeldItem held = b.Player.Hands[1];
                    held.Loaded = held.Weapon.Magazine;
                    held.Jammed = false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    t.Hp = 1;
                    _spT = t;
                    BattleView.DevReset();
                    FeelMark();
                    return true;
                },
                Act = () => FeelKill(_spT, false),
                Check = () =>
                {
                    ModSettings.DevSetFeel(true, true);
                    bool back = BattleView.DevPanBeforeShake == BattleView.DevPanAfterShake;
                    int shakes = BattleView.DevShakes - _fShakes, topples = BattleView.DevTopples - _fTopples;
                    bool ok = _spT.Down && topples >= 1 && (shakeOn ? shakes >= 1 && back : shakes == 0);
                    return (ok ? "对" : "不对") + "：" + FeelDelta() + "；" + Nm(_spT) + (_spT.Down ? "倒了" : "没倒")
                        + (shakeOn ? "；震前 " + BattleView.DevPanBeforeShake + "、震完 " + BattleView.DevPanAfterShake : "（两个开关已改回开）");
                }
            });
        }

        private static void AddFeelSteps()
        {
            ModSettings.DevSetFeel(true, true);
            BattleView.DevFeelOff = false;


            ExpEnter(FeelRoom, "动效：投掷");
            FeelThrowStep("feel-junk", "扔一个空啤酒瓶到 (9,5)：只飞一道弧线、落地一声", "empty_beer_bottle", ItemKind.Junk, new Pos(9, 5), () =>
            {
                int arcs = BattleView.DevArcs - _fArcs;
                return (arcs == 1 ? "对" : "不对") + "：" + FeelDelta();
            });
            FeelThrowStep("feel-flash", "扔闪光弹到 (9,5)：一道弧线、3×3 闪白", "flashbang_grenade", ItemKind.Flashbang, new Pos(9, 5), () =>
            {
                bool ok = BattleView.DevArcs - _fArcs == 1 && BattleView.DevFlashWhite - _fWhite == 1 && BattleView.DevFlashSoft == _fSoft;
                return (ok ? "对" : "不对") + "：" + FeelDelta();
            });
            FeelThrowStep("feel-smoke", "扔烟雾弹到 (7,4)：一道弧线", "smoke_grenade", ItemKind.Smoke, new Pos(7, 4), () =>
            {
                bool ok = BattleView.DevArcs - _fArcs == 1;
                return (ok ? "对" : "不对") + "：" + FeelDelta();
            });


            ExpEnter(FeelRoom, "动效：打击分档");
            _steps.Add(new Step
            {
                Slug = "feel-crit", Name = "冲锋枪打 (9,4) 的木人，这一枪必暴击：白闪、'暴击 -N'", Frames = 30, IntervalMs = 50, LogTail = 6, Look = "只看自动核对",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    _spT = At(b, 9, 4);
                    if (_spT == null) return Fail("(9,4) 上没有木人");
                    BattleView.DevReset();
                    FeelMark();
                    return true;
                },
                Act = () => FeelKill(_spT, true),
                Check = () =>
                {
                    bool ok = BattleView.DevCritHits - _fCrits >= 1;
                    return (ok ? "对" : "不对") + "：" + FeelDelta();
                }
            });

            FeelDownStep("feel-down", true);


            FeelDownStep("feel-off-down", false);
            ExpEnter(FeelRoom, "动效：开关关掉");
            _steps.Add(new Step
            {
                Slug = "feel-switch-off", Name = "模组设置'画面震动''闪光'都关", Shot = false,
                Stage = () => ModSettings.DevSetFeel(false, false) || Fail("模组设置两项没登记上")
            });
            FeelThrowStep("feel-off-flash", "开关关着：扔闪光弹到 (9,6)，不闪白、改闪浅黄", "flashbang_grenade", ItemKind.Flashbang, new Pos(9, 6), () =>
            {
                bool ok = BattleView.DevFlashWhite == _fWhite && BattleView.DevFlashSoft - _fSoft == 1;
                ModSettings.DevSetFeel(true, true);
                return (ok ? "对" : "不对") + "：" + FeelDelta() + "（两个开关已改回开）";
            });


            foreach (bool fast in new[] { false, true })
                foreach (bool off in new[] { true, false })
                {
                    bool f = fast, o = off;
                    string key = (f ? "快进" : "原速") + (o ? "、动效关" : "、动效开");
                    ExpEnter(FeelTurnRoom, "量敌人回合：" + key, FeelSeed);
                    _steps.Add(new Step
                    {
                        Slug = "feel-turn" + (f ? "-fast" : "") + (o ? "-off" : "-on"), Name = "人都转为敌对、定好意图，结束回合，量敌人回合播多久（" + key + "）",
                        Frames = 240, IntervalMs = 50, Look = "只看自动核对",
                        Stage = () =>
                        {
                            Battle b = Cur();
                            if (b == null || !Ready(b)) return false;
                            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Hostile;
                            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) PlanSure(b, u);
                            BattleView.DevReset();
                            FeelMark();
                            return true;
                        },
                        Act = () =>
                        {
                            BattleView.DevFeelOff = o;
                            BattleView.DevSetFast(f);
                            BattleView.DevDo(BattleAction.EndTurn());
                            return true;
                        },
                        Check = () =>
                        {
                            BattleView.DevFeelOff = false;
                            float sec = BattleView.DevLastPlaySec;
                            int n = BattleView.DevLastPlayEvents;
                            _feelTurn[key] = sec;
                            _feelTurnEvents[key] = n;
                            string head = key + "：播了 " + sec.ToString("0.00") + " 秒、" + n + " 件事（" + FeelDelta() + "）";
                            if (sec < 0f) return "不对：" + head + "（没自己播完，被跳到了结果）";
                            if (o) return "对：" + head + "（加之前的数）";
                            string offKey = (f ? "快进" : "原速") + "、动效关";
                            float before;
                            if (!_feelTurn.TryGetValue(offKey, out before) || before <= 0f) return "不对：" + head + "；没量到" + offKey + "的数";
                            int nb = _feelTurnEvents[offKey];
                            float k = sec / before;
                            bool ok = k <= FeelSlowMax && n == nb && (!f || BattleView.DevBanners == _fBanners);
                            return (ok ? "对" : "不对") + "：" + head + "；" + offKey + " " + before.ToString("0.00") + " 秒、" + nb + " 件事；是它的 " + k.ToString("0.00") + " 倍（上限 " + FeelSlowMax + "）"
                                + (n != nb ? "；两次事件数不一样，比不了" : "");
                        }
                    });
                }


            ExpEnter(FeelTurnRoom, "进房开场", FeelSeed);
            _steps.Add(new Step
            {
                Slug = "feel-intro", Name = "进房开场：敌人从近到远一个个放，每人弹出意图小卡、停一下、范围小红块从空中掉下来、落到落脚格扣红框，一人一段、每段 2 秒", Shot = true,
                Frames = 230, IntervalMs = 50, Look = "轮到的人和你亮着、别处压暗；他身边弹出小卡，卡停一会儿才开始掉格子；小红块一格格从上面掉下来、锥边或瞄准线跟着伸；落脚格扣红框；放完的人头顶亮图标；卡不出框、不压住他自己",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Hostile;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) PlanSure(b, u);
                    BattleView.DevReset();
                    return true;
                },
                Act = () => { BattleView.DevIntro(false); return true; },
                Check = () =>
                {
                    string line = BattleView.DevIntroLine();
                    bool ok = BattleView.DevIntroLastN > 0 && !BattleView.IntroOn && BattleView.DevIntroCards > 0 && BattleView.DevIntroLayersBack;
                    return (ok ? "对" : "不对") + "：开场 " + line + (BattleView.IntroOn ? "（还没放完）" : "（已放完）");
                }
            });


            _steps.Add(new Step
            {
                Slug = "feel-intro-wait", Name = "进房开场：第一段铺完停住等左键，不点不往下放", Shot = true,
                Frames = 8, IntervalMs = 500, Look = "第一个人的卡和范围一直留着，底下有“左键继续　右键跳过”，没有换到第二个人",
                Stage = () => { BattleView.DevReset(); return true; },
                Act = () => { BattleView.DevIntroWait(); return true; },
                Check = () =>
                {
                    string line = BattleView.DevIntroLine();
                    bool held = BattleView.IntroOn && BattleView.DevIntroIdx == 0;
                    BattleView.DevIntroClick();
                    bool went = BattleView.DevIntroGo;
                    BattleView.DevIntro(true);
                    return (held && went ? "对" : "不对") + "：停在第一段 " + held + "，点一下放行 " + went + "；" + line;
                }
            });


            _steps.Add(new Step
            {
                Slug = "feel-allcards", Name = "全部意图卡：每个亮着卡的敌人身旁一张，互相不压，不挡点击", Shot = true,
                Frames = 3, IntervalMs = 300, Look = "每个敌人身旁一张小卡，不压暗、卡不互相叠、不出框、尽量不盖人",
                Stage = () => { BattleView.DevReset(); return true; },
                Act = () => { BattleView.DevAllCards(); return true; },
                Check = () =>
                {
                    bool ok = BattleView.AllCardsOn && BattleView.DevAllCardsCount > 1 && BattleView.DevAllCardsOverlaps == 0 && BattleView.DevAllCardsPassClicks && !BattleView.IntroOn;
                    return (ok ? "对" : "不对") + "：卡 " + BattleView.DevAllCardsCount + " 张，互压 " + BattleView.DevAllCardsOverlaps + " 对，不挡点击 " + BattleView.DevAllCardsPassClicks;
                }
            });


            _steps.Add(new Step
            {
                Slug = "feel-sounds", Name = "这一局播成、没播成的声音全列出来", Shot = false, Look = "只看自动核对",
                Stage = () => true,
                Check = () =>
                {

                    var bad = BattleView.DevSoundsFailed.FindAll(s => !s.Contains("SFX_Step_"));
                    return (bad.Count == 0 ? "对" : "不对") + "：播成 " + BattleView.DevSoundsOk.Count + " 种（" + string.Join("；", BattleView.DevSoundsOk.ToArray()) + "）"
                        + "；没播成 " + BattleView.DevSoundsFailed.Count + " 种（" + string.Join("；", BattleView.DevSoundsFailed.ToArray()) + "）";
                }
            });
        }
    }
}

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddFeelUiSteps()
        {
            _steps.Add(new Step
            {
                Slug = "feelui-summary", Name = "结算窗口（摆出来的）撤离：整窗淡入、一项一项出来", Shot = false, Pause = 4f,
                Stage = () => { _room = "win"; NightSfx.DevCount.Clear(); return RunSession.DevStage("summary", 1) || Fail("摆不出结算窗口"); }
            });
            _steps.Add(new Step
            {
                Slug = "feelui-summary-done", Name = "结算窗口出完了",
                Look = "结算窗口每一行都在、不是半透明",
                Stage = () => true,
                Check = () =>
                {
                    bool ok = SfxCount("SHIP_UNDOCK") == 1 && SfxCount("click_vintage") >= 3 && SfxCount("PING_SONAR2") == 1 && SummaryIntro.DevNote.StartsWith("出完");
                    return (ok ? "对" : "不对") + "：离港 " + SfxCount("SHIP_UNDOCK") + "、嗒 " + SfxCount("click_vintage") + "、总计 " + SfxCount("PING_SONAR2") + "，" + SummaryIntro.DevNote;
                }
            });
            _steps.Add(new Step
            {
                Slug = "feelui-button", Name = "按钮：移上去、按下、压暗的按下；抢手货、头彩两个新声音各放一次", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    UnityEngine.RectTransform layer = SummaryView.TipLayer();
                    if (layer == null) return "不对：没有结算窗口";
                    NightSfx.DevCount.Clear();
                    UiButton b = Ui.Button(layer, 10f, 10f, 80f, 30f, "", 12f, null);
                    NightSfx.HoverEnd();
                    NightSfx.Hover(b.transform);
                    b.OnPointerDown(null);
                    b.Usable = false;
                    b.OnPointerDown(null);
                    bool loaded = NightSfx.Mine("抢手货", "fx_loot_hot") & NightSfx.Mine("头彩", "fx_loot_jackpot");
                    UnityEngine.Object.Destroy(b.gameObject);
                    bool ok = SfxCount("interface_click") == 1 && SfxCount("fx_deny") == 1 && loaded;
                    return (ok ? "对" : "不对") + "：移上去 " + SfxCount("light_click") + "、按下 " + SfxCount("interface_click") + "、短哔 " + SfxCount("fx_deny") + "、抢手货和头彩读" + (loaded ? "进来了" : "不进来");
                }
            });
        }

        private static int SfxCount(string key)
        {
            int n;
            NightSfx.DevCount.TryGetValue(key, out n);
            return n;
        }
    }
}


namespace NightRun
{







    internal static partial class DevInspect
    {
        private static int _muStamp;
        private static Unit _muT;
        private static string _muSurgeHow = "";


        private static void MuStamp() { _muStamp = ProbeLog.DevTail(0, "").Count; }


        private static List<string> MuSince(string grep)
        {
            List<string> all = ProbeLog.DevTail(0, "");
            var r = new List<string>();
            for (int i = _muStamp; i < all.Count; i++) if (all[i].IndexOf(grep, StringComparison.Ordinal) >= 0) r.Add(all[i]);
            return r;
        }

        private static bool MuEver(string grep) { return ProbeLog.DevTail(0, grep).Count > 0; }

        private static string MuLast(List<string> l) { return l.Count > 0 ? l[l.Count - 1].Substring(Math.Min(14, l[l.Count - 1].Length)) : "没有"; }

        private static void MuStep(string slug, string name, float pause, Func<bool> stage, Func<string> check)
        {
            _steps.Add(new Step { Slug = slug, Name = name, Shot = false, Pause = pause, Stage = stage, Check = check });
        }

        private static string MuV(bool ok, string text) { return (ok ? "对" : "不对") + "：" + text; }

        private static List<Unit> MuPeople(Battle b)
        {
            return b.Units.Where(u => !u.IsAlly && !u.Down && !u.Pest).ToList();
        }

        private static string _muRadio = "";


        private static string MuEnsureTape()
        {
            GameGridInventory inv = MachineCassettePlayer.GetCassetteInventory();
            if (inv == null) return "店里没有磁带机的磁带格";
            if (MachineCassettePlayer.GetTrackListFromCassette(inv).Count > 0) return "原来就有磁带";
            GameItem tape = DirectoryMaster.Item("cassette1", false);
            if (tape == null) return "造不出 cassette1";
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 6; x++)
                {
                    GridShape at = new GridShapeBuilder(tape.modifiedShape).SetTransform(x, y, false, 0);
                    if (HomeReturn.TryPlaceAt(tape, inv, at, 1, "[351]")) return "放进一盘 cassette1（" + x + "," + y + "）";
                }
            return "磁带格放不下 cassette1";
        }

        private static int MuTapeState()
        {
            GameItem cp = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.cassettePlayer : null;
            if (cp == null) return -1;
            TagState t = cp.GetTagReadonly("CASETTE_PLAYER_STATE_INT");
            return t != null ? t.GetInt() : 0;
        }

        private static void MuPlayTape()
        {
            if (MuTapeState() != 1) MachineCassettePlayer.OnPlayButtonPressed(EmporiumEntry.Instance.cassettePlayer, MachineCassettePlayer.GetCassetteInventory());
        }

        private static string MuTape()
        {
            return "磁带机在出声 " + NightMusic.CassetteSounding() + "，状态 " + MuTapeState() + "（1 在放、2 暂停）";
        }

        private static bool MuMuted()
        {
            return AudioManager.Exists && AudioManager.Instance.audioSourceMusic.mute;
        }


        private static string MuOver(bool over)
        {
            string st = NightMusic.DevState;
            bool ok = NightMusic.CassetteSounding() && MuTapeState() == 1 && MuMuted() == over
                && (over ? st.StartsWith("在放") && !st.Contains("让给收音机") : st.StartsWith("没放") && st.Contains("让给收音机"));
            return MuV(ok, MuTape() + "；静音 " + MuMuted() + "；DevState「" + st + "」；日志：" + MuLast(MuSince("[配乐]")));
        }

        private static void AddMusicSteps()
        {

            MuStep("music-radio-on", "（看板 525）先当回到店里，磁带机放一盘磁带：原版音乐音源在出声、状态是在放", 1.5f,
                () =>
                {
                    NightMusic.End();
                    if (EmporiumEntry.Instance == null || EmporiumEntry.Instance.cassettePlayer == null) return Fail("测试档店里没有磁带机");
                    ModSettings.DevSetMusicOverRadio(false);
                    _muRadio = MuEnsureTape();
                    MuPlayTape();
                    return true;
                },
                () => MuV(NightMusic.CassetteSounding() && MuTapeState() == 1, _muRadio + "；" + MuTape()));

            MuStep("music-radio-out", "（看板 525）出门：磁带机照样在放，夜行配乐不放", 1.5f,
                () => { MuStamp(); NightMusic.Begin(); return true; },
                () =>
                {
                    string st = NightMusic.DevState;
                    bool ok = NightMusic.CassetteSounding() && MuTapeState() == 1 && st.StartsWith("没放") && st.Contains("让给收音机") && MuSince("[配乐] 换到").Count == 0;
                    return MuV(ok, MuTape() + "；DevState「" + st + "」；日志：" + MuLast(MuSince("[配乐]")));
                });

            MuStep("music-radio-stop", "（看板 525）夜行里磁带机暂停了：配乐从路线图段起", 1.5f,
                () => { MuStamp(); MachineCassettePlayer.PauseForGameOver(); return true; },
                () =>
                {
                    string st = NightMusic.DevState;
                    bool ok = !NightMusic.CassetteSounding() && MuTapeState() == 2 && st.StartsWith("在放") && st.Contains("段=路线图") && !st.Contains("让给收音机");
                    return MuV(ok, MuTape() + "；DevState「" + st + "」；日志：" + MuLast(MuSince("[配乐]")));
                });

            MuStep("music-radio-again", "（看板 525、351）磁带机又放起来：配乐停，只剩磁带机", 1.5f,
                () => { MuStamp(); MuPlayTape(); return true; },
                () =>
                {
                    string st = NightMusic.DevState;
                    bool ok = NightMusic.CassetteSounding() && MuTapeState() == 1 && st.StartsWith("没放") && st.Contains("让给收音机");
                    return MuV(ok, MuTape() + "；DevState「" + st + "」；日志：" + MuLast(MuSince("[配乐]")));
                });


            MuStep("music-over-on", "（看板 1071）夜行里打开设置：配乐放起来，磁带机静音但状态还是在放", 1.5f,
                () => { MuStamp(); return ModSettings.DevSetMusicOverRadio(true) != null || Fail("设置项没登记上"); },
                () => MuOver(true));

            MuStep("music-over-home", "（看板 1071）回店：磁带机恢复声音，还在放", 1.5f,
                () => { MuStamp(); NightMusic.End(); return true; },
                () => MuV(NightMusic.CassetteSounding() && MuTapeState() == 1 && !MuMuted(), MuTape() + "；静音 " + MuMuted()));

            MuStep("music-over-out", "（看板 1071）设置开着出门：配乐在放，磁带机静音", 1.5f,
                () => { MuStamp(); NightMusic.Begin(); return true; },
                () => MuOver(true));


            bool swapped = false;
            string swap = "";
            MuStep("music-over-newsource", "（看板 1071）回主菜单再进来换了原版音源：出门时新音源照样静音，旧的放开", 1.5f,
                () =>
                {
                    AudioManager am = AudioManager.Instance;
                    AudioSource old = am.audioSourceMusic, fresh = am.gameObject.AddComponent<AudioSource>();
                    try
                    {
                        am.audioSourceMusic = null;
                        NightMusic.End();
                        bool freed = !old.mute;
                        am.audioSourceMusic = fresh;
                        NightMusic.Begin();
                        swapped = freed && fresh.mute;
                        swap = "旧音源放开 " + freed + "，新音源静音 " + fresh.mute;
                        NightMusic.End();
                    }
                    finally
                    {
                        am.audioSourceMusic = old;
                        old.mute = false;
                        UnityEngine.Object.Destroy(fresh);
                    }
                    NightMusic.Begin();
                    return true;
                },
                () => MuV(swapped, swap));

            MuStep("music-over-off","（看板 1071）夜行里关掉设置：配乐停，磁带机恢复声音（和没这项时一样）", 1.5f,
                () => { MuStamp(); ModSettings.DevSetMusicOverRadio(false); return true; },
                () => MuOver(false));

            MuStep("music-arrive", "磁带机停着：配乐在放，段=路线图，bgm1_map 读到了", 1.5f,
                () => { MuStamp(); _room = "route"; _roomOk = false; MachineCassettePlayer.PauseForGameOver(); return true; },
                () =>
                {
                    string st = NightMusic.DevState;
                    bool bad = MuEver("[声音] 配乐 bgm1_map 没播成");
                    bool good = MuEver("[声音] 配乐 bgm1_map 播了");
                    bool ok = st.StartsWith("在放") && st.Contains("段=路线图") && good && !bad;
                    return MuV(ok, "DevState「" + st + "」；bgm1_map " + (good ? "播了" : bad ? "没播成" : "日志里没有") + "；模组设置 夜行配乐 " + ModSettings.NightMusic);
                });

            MuStep("music-depart", "目标板选拾荒客营地出发：日志有 [环境音] 那行，段还是路线图", 1f,
                () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    TargetBoard.DevTonight.Clear();
                    TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                    MuStamp();
                    if (!RunSession.DevGo(Sites.ScavId)) return Fail("出发不了");
                    Refill();
                    return true;
                },
                () =>
                {
                    List<string> amb = MuSince("[环境音]");
                    bool arrow = amb.Any(x => x.Contains(Sites.ScavId + " → "));
                    string st = NightMusic.DevState;
                    return MuV(arrow && st.Contains("段=路线图"), "环境音行：" + MuLast(amb) + "；DevState「" + st + "」");
                });

            MuStep("music-sneak", "进一间有人的潜行房：段变成潜行", 1.5f,
                () =>
                {
                    Route r = RunSession.DevRoute;
                    if (r == null) return Fail("没有路线");
                    RouteNode node = r.Nodes.FirstOrDefault(n => n.Kind == RoomKind.Sneak && n.Layout != null);
                    if (node == null) return Fail("这一趟没有潜行房");
                    MuStamp();
                    if (!RunSession.DevEnterAny(node.Id)) return Fail("进不了 #" + node.Id);
                    BattleView.DevSettle();
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("进了却没有战斗");
                    _muT = MuPeople(b).FirstOrDefault();
                    if (_muT == null) return Fail("房里没人");
                    return true;
                },
                () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：不在房间里";
                    string moods = string.Join("、", MuPeople(b).Select(u => u.Mood.ToString()).ToArray());
                    bool ok = NightMusic.DevState.Contains("段=潜行");
                    List<string> sw = MuSince("[配乐] 换到潜行");
                    return MuV(ok && sw.Count > 0, "DevState「" + NightMusic.DevState + "」；房里的人 " + moods + "；日志：" + MuLast(sw));
                });

            MuStep("music-suspect", "让一个人喝问（Challenging）：段变成起疑", 1.5f,
                () => { MuStamp(); _muT.Mood = Mood.Challenging; return true; },
                () =>
                {
                    List<string> sw = MuSince("[配乐] 换到起疑");
                    return MuV(NightMusic.DevState.Contains("段=起疑") && sw.Count > 0, "DevState「" + NightMusic.DevState + "」；日志：" + MuLast(sw));
                });

            MuStep("music-dwell", "他立刻不喝问了：2 小节内不往松了换，还是起疑", 1.5f,
                () => { MuStamp(); _muT.Mood = Mood.Unaware; return true; },
                () =>
                {
                    List<string> sw = MuSince("[配乐] 换到");
                    return MuV(NightMusic.DevState.Contains("段=起疑") && sw.Count == 0, "DevState「" + NightMusic.DevState + "」；这段时间新换段的行 " + sw.Count + " 条");
                });

            MuStep("music-loosen", "再等 7 秒（过了 2 小节）：往松了换回潜行", 7f,
                () => { MuStamp(); return true; },
                () =>
                {
                    List<string> sw = MuSince("[配乐] 换到潜行");
                    return MuV(NightMusic.DevState.Contains("段=潜行") && sw.Count == 1 && sw[0].Contains("往松了换"), "DevState「" + NightMusic.DevState + "」；日志：" + MuLast(sw));
                });

            MuStep("music-fight", "房里的人全部翻脸（Hostile）：段变成开打", 1.5f,
                () =>
                {
                    MuStamp();
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在房间里");
                    foreach (Unit u in MuPeople(b)) u.Mood = Mood.Hostile;
                    return true;
                },
                () =>
                {
                    Battle b = RunSession.Current;
                    string alarm = b != null && b.Alarm != null ? b.Alarm.State.ToString() : "没有报警器";
                    List<string> sw = MuSince("[配乐] 换到开打");
                    bool boss = b != null && b.Boss;
                    return MuV(NightMusic.DevState.Contains("段=开打") && sw.Count > 0 && sw[0].Contains("往紧了换"),
                        "DevState「" + NightMusic.DevState + "」；报警器 " + alarm + "，难关房 " + boss + "；日志：" + MuLast(sw));
                });

            MuStep("music-surge", "拉响警报（房里没有报警器就当难关房）：段变成加紧", 1.5f,
                () =>
                {
                    MuStamp();
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在房间里");
                    if (b.Alarm != null) { b.Alarm.State = AlarmState.Rung; _muSurgeHow = "直接把报警器状态改成拉响"; }
                    else { b.Boss = true; _muSurgeHow = "房里没有报警器，直接标成难关房"; }
                    return true;
                },
                () =>
                {
                    List<string> sw = MuSince("[配乐] 换到加紧");
                    return MuV(NightMusic.DevState.Contains("段=加紧") && sw.Count > 0, _muSurgeHow + "；DevState「" + NightMusic.DevState + "」；日志：" + MuLast(sw));
                });

            MuStep("music-clear", "放倒全部、从入口离开：先放打完的收尾句，再回路线图段", 1.5f,
                () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在房间里");
                    MuStamp();
                    DevCmds.DownAll(false);
                    b.Player.AP = 3;
                    Pos at = b.Entry;
                    string why;
                    if (b.Player.Pos != at) { if (b.UnitAt(at) != null) return Fail("入口上站着人"); Teleport(b, at); }
                    BattleView.DevReset();
                    if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    return true;
                },
                () =>
                {
                    List<string> all = MuSince("[配乐]");
                    int a = all.FindIndex(x => x.Contains("换到打完")), z = all.FindIndex(x => x.Contains("打完的收尾句后回路线图段"));
                    bool ok = a >= 0 && z > a && RunSession.Current == null && NightMusic.DevState.Contains("段=路线图");
                    return MuV(ok, "DevState「" + NightMusic.DevState + "」；打完 " + (a >= 0 ? "有" : "没有") + "，回路线图段 " + (z >= 0 ? "有" : "没有") + "，先后对 " + (a >= 0 && z > a)
                        + "；房间已退出 " + (RunSession.Current == null) + "；最后一条：" + MuLast(all));
                });

            MuStep("music-exit", "结算（撤离）：日志有换到撤离，之后这一趟不再换段", 3f,
                () => { MuStamp(); RunSession.DevFinish(); return true; },
                () =>
                {
                    List<string> sw = MuSince("[配乐] 换到撤离");
                    return MuV(sw.Count > 0 && NightMusic.DevState.Contains("段=撤离") && NightMusic.DevState.Contains("已收尾"), "DevState「" + NightMusic.DevState + "」；日志：" + MuLast(sw));
                });

            MuStep("music-back", "点结算窗口的返回店铺", 1.5f,
                () => { MuStamp(); if (SummaryView.DevBack == null) return Fail("没有返回店铺"); SummaryView.DevBack(); return true; },
                () => "对：点了返回店铺，原版确认框" + (ConfirmOpen() ? "开着" : "没弹"));

            MuStep("music-home", "回店（确认框开着就点离开）：段=无、环境音换回店里的；磁带机照旧停着（我们不碰它）", 6f,
                () =>
                {
                    if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                    return true;
                },
                () =>
                {
                    List<string> amb = MuSince("[环境音] 回店换回店里的");
                    string st = NightMusic.DevState;
                    bool ok = !RunSession.Active && st.StartsWith("没放") && st.Contains("段=无") && amb.Count == 1 && !NightMusic.CassetteSounding() && MuTapeState() == 2;
                    return MuV(ok, "还在外面 " + RunSession.Active + "；DevState「" + st + "」；回店环境音 " + amb.Count + " 行；" + MuTape());
                });
        }
    }
}


namespace NightRun
{







    internal static partial class DevInspect
    {
        private static int _noApWas;

        private static Step NoApStep(string slug, string name, string look, System.Action<Battle> set, string icon, int want, string head)
        {
            return new Step
            {
                Slug = slug, Name = name, Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    set(b);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    int was = BattleView.DevApDeniedCount;
                    string line;
                    if (icon.StartsWith("hover:")) line = BattleView.DevHoverBar(icon.Substring(6));
                    else
                    {
                        if (!BattleView.DevPressBar(icon)) return "不对：没有按钮 " + icon;
                        line = BattleView.DevHintLine;
                    }
                    int got = BattleView.DevApDeniedCount - was;
                    bool ok = got == want && line.Contains(head);
                    return (ok ? "对：" : "不对：") + "抖、闪 " + got + " 次（要 " + want + "）；提示行'" + line + "'";
                }
            };
        }

        private static void AddNoApSteps()
        {
            ExpEnter("range-half", "行动点不足的抖和闪");

            _steps.Add(NoApStep("noap-move", "行动点 0：点移动按钮", "提示行写'行动点已用完：……'",
                b => b.Player.AP = 0, "nr_icon_move", 1, "行动点已用完"));
            _steps.Add(NoApStep("noap-aim", "行动点 0、免费瞄准用完：点瞄准按钮", "提示行写行动点那一句",
                b => { Gun22(b, false); b.Player.AP = 0; b.Player.FreeAimsUsed = 99; }, "nr_icon_aim", 1, "行动点"));
            _steps.Add(NoApStep("noap-undo", "行动点 0、没走过：点撤销按钮（别的原因，不该抖）", "提示行写'无法撤销'",
                b => b.Player.AP = 0, "nr_icon_undo", 0, "无法撤销"));
            _steps.Add(NoApStep("noap-hover", "行动点 0：鼠标停在移动按钮上（只是看，不该抖）", "提示行写'行动点不足：移动……'",
                b => b.Player.AP = 0, "hover:nr_icon_move", 0, "行动点不足"));
            _steps.Add(NoApStep("noap-move-ok", "行动点够：点移动按钮（不该抖）", "进入选位置",
                b => { }, "nr_icon_move", 0, ""));

            _steps.Add(new Step
            {
                Slug = "noap-fire", Name = "行动点比这一枪少 1：点攻击按钮选中敌人、再点一次出手", Look = "两次都写行动点不够",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false) || GunHand(b) < 0) return false;
                    BattleView.DevSelectHand(GunHand(b));
                    b.Player.AP = b.ShotCost(b.Player.Hands[GunHand(b)].Weapon) - 1;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    int was = BattleView.DevApDeniedCount;
                    BattleView.DevPressBar("nr_icon_fire");
                    int first = BattleView.DevApDeniedCount - was;
                    string line1 = BattleView.DevHintLine;
                    if (BattleView.DevPendTargetId < 0) return "不对：视线里没选上敌人；提示行'" + line1 + "'";
                    _noApWas = BattleView.DevApDeniedCount;
                    BattleView.DevPressBar("nr_icon_fire");
                    string line2 = BattleView.DevHintLine;
                    bool ok = first == 1 && BattleView.DevApDeniedLive && line1.Contains("行动点") && line2.Contains("行动点");
                    return (ok ? "对：" : "不对：") + "选中时 " + first + " 次'" + line1 + "'；再点'" + line2 + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "noap-look", Name = "停在红着、偏着的那一帧",
                Look = "地图上的你向右偏出一点；顶栏右上'行动'两字是红的、行动条整条红带红框；头顶那根行动条红着",
                Stage = () => { BattleView.DevApDeniedHold = true; return true; },
                Check = () =>
                {
                    string look = BattleView.DevApDeniedLook;
                    bool ok = look.StartsWith("顶栏红 头顶红") && !look.EndsWith("偏0");
                    return (ok ? "对：" : "不对：") + look;
                }
            });
            _steps.Add(new Step
            {
                Slug = "noap-let-go", Name = "放开，等它做完（开发，不截图）", Shot = false, Pause = 1f,
                Stage = () => { BattleView.DevApDeniedHold = false; return true; }
            });
            _steps.Add(new Step
            {
                Slug = "noap-after", Name = "做完之后", Look = "和平时一样：不偏、不红",
                Stage = () => true,
                Check = () =>
                {
                    string look = BattleView.DevApDeniedLook;
                    bool ok = !BattleView.DevApDeniedLive && look == "顶栏平 头顶平 偏0";
                    return (ok ? "对：" : "不对：") + look;
                }
            });
        }
    }
}


namespace NightRun
{








    internal static partial class DevInspect
    {
        private static string _ntSeenBefore;
        private static int _ntBooksBefore;


        private static List<GameItem> NtBooks()
        {
            var list = new List<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return list;
            foreach (GameGridInventory counter in new[] { e.backInvinvElement, e.invElement, e.frontInvinvElement })
            {
                if (counter == null || counter.childItems == null) continue;
                foreach (GameItem it in counter.childItems) if (it != null && it.identifier == UpdateNotice.BookId) list.Add(it);
            }
            return list;
        }

        private static string NtWhere(GameItem b)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (b == null || e == null) return "？";
            if (b.parentInventory == e.backInvinvElement) return "后台柜台";
            if (b.parentInventory == e.invElement) return "店里的库存";
            if (b.parentInventory == e.frontInvinvElement) return "前台桌子";
            return "别处";
        }


        private static bool NtDrawn(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            RectTransform rt = null;
            try { rt = el != null ? el.rectTransform : null; } catch (System.Exception) { }
            return rt != null && rt.gameObject.activeInHierarchy && rt.rect.width > 0f;
        }

        private static void NtStep(string slug, string name, System.Func<string> check, float pause = 0f)
        {
            MCheck(slug, name, check, pause);
        }


        private static string NtPress(string id)
        {
            PaperUI p = UpdateNotice.DevPaper;
            if (p == null || !p.IsAlive) return "纸没开";
            CustomUIElement e = p.Get(id);
            if (e == null || e.button == null) return "纸上没有按钮 " + id;
            e.button.onClick.Invoke();
            return null;
        }

        private static string NtTitle()
        {
            PaperUI p = UpdateNotice.DevPaper;
            if (p == null || !p.IsAlive) return "";
            CustomUIElement e = p.Get("title_" + p.CurrentPage);
            return e != null && e.text != null ? e.text.text : "";
        }

        private static void AddNoticeSteps()
        {
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "notice-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (!RunSession.Active) return true;
                    RunSession.DevHomeDirect();
                    return true;
                }
            });
            _room = "shop";


            NtStep("notice-probe", "列出原版指南本（MultiPageUIManager）、纸张界面（PaperUIManager）里每个 Image 的图名和大小", () =>
            {
                int n = 0;
                System.Action<string, GameObject> dump = (what, root) =>
                {
                    if (root == null) { ProbeLog.Line("[公告探针] " + what + "：没有"); return; }
                    foreach (Image im in root.GetComponentsInChildren<Image>(true))
                    {
                        Sprite s = im.sprite;
                        RectTransform rt = im.rectTransform;
                        ProbeLog.Line("[公告探针] " + what + " " + im.gameObject.name + "（父 " + (im.transform.parent != null ? im.transform.parent.name : "-") + "）：图 " + (s != null ? s.name + " " + s.rect.width + "×" + s.rect.height + " 边 " + s.border : "（无）") + "，框 " + rt.rect.width + "×" + rt.rect.height + "，类型 " + im.type);
                        n++;
                    }
                };
                dump("指南本", MultiPageUIManager.Instance != null ? MultiPageUIManager.Instance.panel : null);
                if (MultiPageUIManager.Instance != null)
                    foreach (GameObject b in MultiPageUIManager.Instance.books) dump("指南本·书 " + (b != null ? b.name : "-"), b);
                dump("纸张", PaperUIManager.Instance != null ? PaperUIManager.Instance.panel : null);
                return "对：记了 " + n + " 个 Image（probe_log 的 [公告探针] 行）";
            });


            _steps.Add(new Step
            {

                Slug = "notice-auto", Name = "记下 notice.txt 原来的内容，改成没看过（写空），走读档后那条路（AutoPop），等 3 秒", Shot = false, Pause = 3f,
                Stage = () =>
                {
                    bool away = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                    if (away || RunSession.Active) return Fail("还没回到店里");
                    _ntSeenBefore = UpdateNotice.ReadSeen();
                    UpdateNotice.Close();
                    UpdateNotice.WriteSeen("");
                    UpdateNotice.ForgetBook();
                    _ntBooksBefore = NtBooks().Count;
                    UpdateNotice.AutoPop("无人测试");
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "notice-shown", Name = "自己弹出来的公告",
                Look = "屏幕中间一本原版线圈本（和'等离子燃料匣鉴定指南'一样的纸），右上角原版的放大、关闭两个键；顶上蓝字、标题'版本 …'，下面一排页签，最新那个是字加下划线，别的是按钮；下面几条改动，字不出纸",
                Stage = () => true,
                Check = () =>
                {
                    string seen = UpdateNotice.ReadSeen();
                    bool ok = UpdateNotice.IsOpen && UpdateNotice.Page == 0 && seen == UpdateNotice.ModVersion && UpdateNotice.ModVersion.Length > 0;
                    return (ok ? "对" : "不对") + "：开着 " + UpdateNotice.IsOpen + "，第 " + (UpdateNotice.Page + 1) + " 页，标题「" + NtTitle() + "」，记下的版本「" + seen + "」（mod 版本 " + UpdateNotice.ModVersion + "；原来记的「" + _ntSeenBefore + "」）";
                }
            });


            NtStep("notice-pages", "逐页翻一遍：标题、页签、条目都取到了，正文没出纸", () =>
            {
                PaperUI p = UpdateNotice.DevPaper;
                if (p == null || !p.IsAlive) return "不对：纸没开";
                var bad = new List<string>();
                int n = UpdateNotice.Versions.Length;
                if (p.PageCount != n) bad.Add("纸上 " + p.PageCount + " 页（预期 " + n + "）");
                for (int i = 0; i < n && i < p.PageCount; i++)
                {
                    string v = UpdateNotice.Versions[i];
                    p.FlipTo(i);
                    string title = NtTitle();
                    List<string> lines = UpdateNotice.Lines(v);
                    ProbeLog.Line("[公告] 第 " + (i + 1) + " 页 " + v + "：标题「" + title + "」，" + lines.Count + " 条");
                    foreach (string l in lines) ProbeLog.Line("[公告]   " + l);
                    if (string.IsNullOrEmpty(title) || title.Contains("nightrun.")) bad.Add(v + " 标题「" + title + "」");
                    if (lines.Count == 0) bad.Add(v + " 没有条目");
                    for (int j = 0; j < n; j++)
                    {
                        CustomUIElement t = p.Get("tab_" + i + "_" + j);
                        string label = t != null ? (t.text != null ? t.text.text : (t.button != null ? t.button.GetComponentInChildren<TMPro.TMP_Text>()?.text : null)) : null;
                        if (string.IsNullOrEmpty(label) || label.Contains("nightrun.")) bad.Add(v + " 第 " + (j + 1) + " 个页签「" + label + "」");
                        if (t != null && (j == i) != (t.button == null)) bad.Add(v + " 第 " + (j + 1) + " 个页签" + (j == i ? "是按钮（自己这页应是字）" : "不是按钮"));
                    }
                    CustomUIElement body = p.Get("body_" + i);
                    if (body == null || body.Rect == null) { bad.Add(v + " 没有正文那一栏"); continue; }
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(body.Rect);
                    float need = LayoutUtility.GetPreferredHeight(body.Rect), have = body.Rect.rect.height;
                    ProbeLog.Line("[公告]   正文要 " + need + "，有 " + have);
                    if (need > have + 0.5f) bad.Add(v + " 正文要 " + need + " 高、纸上只有 " + have);
                }
                p.FlipTo(0);
                return bad.Count == 0 ? "对：" + n + " 页标题、页签、条目都在，正文都放得下（全文在 probe_log 的 [公告] 行）" : "不对：" + string.Join("；", bad.ToArray());
            });


            _steps.Add(new Step
            {
                Slug = "notice-tab", Name = "按第 3 个页签（按钮自己的 onClick），翻到第 3 页",
                Look = "纸翻到第三个版本：标题换了，下划线挪到第三个页签下，第一个页签变成按钮",
                Pause = 0.6f,
                Stage = () =>
                {
                    string err = NtPress("tab_0_2");
                    return err == null || Fail(err);
                },
                Check = () =>
                {
                    string want = UpdateNotice.TitleOf(UpdateNotice.Versions[2]);
                    bool ok = UpdateNotice.Page == 2 && NtTitle() == want;
                    return (ok ? "对" : "不对") + "：第 " + (UpdateNotice.Page + 1) + " 页，标题「" + NtTitle() + "」（预期「" + want + "」）";
                }
            });
            NtStep("notice-tab-back", "在第 3 页按第 1 个页签，翻回最新", () =>
            {
                string err = NtPress("tab_2_0");
                if (err != null) return "不对：" + err;
                return (UpdateNotice.Page == 0 ? "对" : "不对") + "：第 " + (UpdateNotice.Page + 1) + " 页，标题「" + NtTitle() + "」";
            }, 0.6f);


            NtStep("notice-close", "按右上角原版的关闭键", () =>
            {
                string err = NtPress("close");
                if (err != null) return "不对：" + err;
                return (!UpdateNotice.IsOpen ? "对" : "不对") + "：关上以后开着 " + UpdateNotice.IsOpen;
            }, 1f);
            _steps.Add(new Step
            {
                Slug = "notice-seen", Name = "看过了再走一遍读档后那条路，等 3 秒：不该弹", Shot = false, Pause = 3f,
                Stage = () => { UpdateNotice.AutoPop("无人测试：看过了"); return true; },
                Check = () => (!UpdateNotice.IsOpen ? "对" : "不对") + "：开着 " + UpdateNotice.IsOpen + "，记下的版本「" + UpdateNotice.ReadSeen() + "」"
            });
            _steps.Add(new Step
            {
                Slug = "notice-counter", Name = "公告关着，看柜台（真鼠标三次没看到册子，这张对照用）",
                Look = "柜台上多一本原版指南本样子的册子（灰蓝色封面的小本子）",
                Stage = () => true
            });
            NtStep("notice-book", "柜台上多了一本册子（自己弹出时放的），名字、说明对；看过了那一趟没再放第二本", () =>
            {
                List<GameItem> books = NtBooks();
                GameItem b = books.Count > 0 ? books[0] : null;
                string name = b != null ? b.name : "", desc = b != null ? b.shortDescription : "";

                int uid = b != null ? b.uniqueId : 0;

                bool drawn = b != null && NtDrawn(b);
                bool ok = books.Count == _ntBooksBefore + 1 && uid != 0 && drawn && name == Loc.T("nightrun.notice.book_name") && desc == Loc.T("nightrun.notice.book_desc") && b.onActivateSlotItemFunc != null;
                return (ok ? "对" : "不对") + "：柜台上册子 " + books.Count + " 本（之前 " + _ntBooksBefore + "），编号 " + uid + "，在" + NtWhere(b) + "，画面上显示着 " + drawn + "，名字「" + name + "」，说明「" + desc + "」，有双击回调 " + (b != null && b.onActivateSlotItemFunc != null);
            });
            _steps.Add(new Step
            {
                Slug = "notice-book-open", Name = "对柜台上的册子调原版双击回调（和玩家双击走同一个函数），翻开公告",
                Look = "柜台上一本原版指南样子的册子；公告又开着、在最新一页",
                Pause = 0.6f,
                Stage = () =>
                {
                    List<GameItem> books = NtBooks();
                    if (books.Count == 0) return Fail("柜台上没有册子");
                    GameItem b = books[0];
                    if (b.canActivateSlotItemFunc != null && !b.canActivateSlotItemFunc(b, null, null)) return Fail("册子现在不让双击（HealthData.CanRead 为假）");
                    b.onActivateSlotItemFunc(b, null, null);
                    return true;
                },
                Check = () => (UpdateNotice.IsOpen && UpdateNotice.Page == 0 ? "对" : "不对") + "：开着 " + UpdateNotice.IsOpen + "，第 " + (UpdateNotice.Page + 1) + " 页，标题「" + NtTitle() + "」"
            });
            NtStep("notice-reopen", "关上，再用 UpdateNotice.Open(0) 打开：开着、在最新一页，然后关上", () =>
            {
                UpdateNotice.Close();
                bool opened = UpdateNotice.Open(0, "无人测试：再打开");
                int page = UpdateNotice.Page;
                string title = NtTitle();
                UpdateNotice.Close();
                return (opened && page == 0 ? "对" : "不对") + "：开成 " + opened + "，第 " + (page + 1) + " 页，标题「" + title + "」；关上后开着 " + UpdateNotice.IsOpen;
            }, 0.5f);



            NtStep("notice-newsave", "看过这一版、这个存档没给过册子（同一版本新开档、换档）：读档那条路不弹不放；走早上开卷帘门的补放，柜台上多一本", () =>
            {
                UpdateNotice.Close();
                UpdateNotice.ForgetBook();
                int n0 = NtBooks().Count;
                UpdateNotice.AutoPop("无人测试：新开的档");
                bool popped = UpdateNotice.IsOpen;
                int n1 = NtBooks().Count;
                UpdateNotice.MorningBook("无人测试：早上开卷帘门");
                List<GameItem> books = NtBooks();
                GameItem nb = books.FirstOrDefault(x => x.parentInventory == (EmporiumEntry.Instance != null ? EmporiumEntry.Instance.frontInvinvElement : null));
                int n2 = books.Count;
                UpdateNotice.MorningBook("无人测试：第二个早上");
                int n3 = NtBooks().Count;
                bool ok = !popped && n1 == n0 && n2 == n0 + 1 && nb != null && nb.uniqueId != 0 && n3 == n2;
                return (ok ? "对" : "不对") + "：看过这一版时读档那条路弹了 " + popped + "、册子 " + n0 + " → " + n1 + " 本；早上补放后 " + n2 + " 本（新的那本在" + NtWhere(nb) + "，编号 " + (nb != null ? nb.uniqueId : 0)
                    + "）；第二个早上 " + n3 + " 本（不该再放）";
            });

            NtStep("notice-off","测试机开关：notice_off.txt 有内容算测试机（读档后不自己弹），清空就不算；最后写回原来的内容", () =>
            {
                string before = ModHelper.ReadModDataFileText(NightRunMod.Id, UpdateNotice.OffFile) ?? "";
                ModHelper.WriteModDataFileText(NightRunMod.Id, UpdateNotice.OffFile, "测试");
                bool on = UpdateNotice.TestMachine();
                ModHelper.WriteModDataFileText(NightRunMod.Id, UpdateNotice.OffFile, "");
                bool off = UpdateNotice.TestMachine();
                ModHelper.WriteModDataFileText(NightRunMod.Id, UpdateNotice.OffFile, before);
                return (on && !off ? "对" : "不对") + "：写了内容算测试机 " + on + "，清空后算 " + off + "；原来的内容「" + before.Trim() + "」写回了";
            });
            NtStep("notice-restore", "notice.txt 写回原来的内容", () =>
            {
                UpdateNotice.WriteSeen(_ntSeenBefore ?? "");
                return "对：写回「" + _ntSeenBefore + "」，读回「" + UpdateNotice.ReadSeen() + "」";
            });
        }
    }
}
#endif
