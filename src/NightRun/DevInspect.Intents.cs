
using NightRun.Rules;

#if !NR_RELEASE

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static string _ikFile;

        private static string IkRead()
        {
            return ModHelper.ModDataFileExists(NightRunMod.Id, BattleView.IntentsFile)
                ? ModHelper.ReadModDataFileText(NightRunMod.Id, BattleView.IntentsFile) : null;
        }


        private static bool IkReload()
        {
            BattleView.DevShowAllIntents(!BattleView.DevAllIntents);
            BattleView.LoadIntents();
            BattleView.DevRedraw();
            return BattleView.DevAllIntents;
        }

        private static void AddIntentKeepSteps()
        {
            PeekEnter(EngageMeleeRoom, "开关记住上次的选择");
            _steps.Add(new Step
            {
                Slug = "intentkeep-on", Name = "没有记过（删掉 intents.txt），点底栏眼睛按钮打开",
                Look = "眼睛按钮亮着；小偷的红格画出来了",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _ikFile = IkRead();
                    ModHelper.DeleteModDataFile(NightRunMod.Id, BattleView.IntentsFile);
                    BattleView.LoadIntents();
                    if (BattleView.DevAllIntents) return Fail("没有 intents.txt 时不是关");
                    ForceCard(b, At(b, 3, 2), CardKind.Sweep);
                    BattleView.DevRedraw();
                    return BattleView.DevPressBar("nr_icon_intent") || Fail("没有眼睛按钮");
                },
                Check = () =>
                {
                    string file = IkRead();
                    bool back = IkReload();
                    return (file == "1" && back ? "对：" : "不对：") + "打开后文件 '" + file + "'，重读后 " + (back ? "开" : "关");
                }
            });

            _steps.Add(new Step
            {
                Slug = EngagePursueRoom.Slug, Name = "换一间房：" + EngagePursueRoom.Name, Shot = false,
                Stage = () =>
                {
                    _roomOk = false;
                    if (!RunSession.DevJump(EngagePursueRoom, true) || RunSession.Current == null) return Fail("进不去 " + EngagePursueRoom.Slug);
                    _room = EngagePursueRoom.Slug;
                    _entryOf = RunSession.Current;
                    _entry = _entryOf.Player.Pos;
                    _roomOk = true;
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "intentkeep-off", Name = "新房间里开关还开着；再点一次关掉",
                Look = "眼睛按钮不亮",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!BattleView.DevAllIntents) return Fail("换房间后开关没开着");
                    return BattleView.DevPressBar("nr_icon_intent") || Fail("没有眼睛按钮");
                },
                Check = () =>
                {
                    string file = IkRead();
                    bool back = IkReload();
                    if (_ikFile == null) ModHelper.DeleteModDataFile(NightRunMod.Id, BattleView.IntentsFile);
                    else ModHelper.WriteModDataFileText(NightRunMod.Id, BattleView.IntentsFile, _ikFile);
                    BattleView.LoadIntents();
                    return (file == "0" && !back ? "对：" : "不对：") + "关掉后文件 '" + file + "'，重读后 " + (back ? "开" : "关");
                }
            });
        }
    }
}

#endif
