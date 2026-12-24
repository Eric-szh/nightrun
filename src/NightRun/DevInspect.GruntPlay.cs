#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const float GruntPlaySlowMax = 1.2f;
        private const ulong GruntPlaySeed = 8960001UL;
        private static readonly Dictionary<string, float> _gpSec = new Dictionary<string, float>();
        private static readonly Dictionary<string, int> _gpEvents = new Dictionary<string, int>();

        private static LayoutEntry GruntPlayLayout(string slug)
        {
            char c = slug.Contains("gun") ? 'g' : 'k';
            bool six = slug.Contains("6");
            string near = "......" + c + "......", none = ".............";
            string[] map = six
                ? new[] { none, "......." + c + ".....", near, none, "P......" + c + ".....", none, near, "......." + c + ".....", "........" + c + "...." }
                : new[] { none, none, near, none, "P......" + c + ".....", none, near, none, none };

            if (c == 'k') { int row = 4; map[row] = "...P..." + c + "....."; }
            return new LayoutEntry { Site = LayoutCatalog.DenSite, Name = "测试：敌人回合 " + slug, Slug = slug, Kind = RoomKind.Clear, Danger = 1, Layout = new RoomLayout(0, map) };
        }


        private static void GruntPlayStep(string weapon, string who, bool fast)
        {
            bool six = who != "plain3", serial = who == "serial6";
            string slug = "dev-gp-" + weapon + (six ? "6" : "3");
            string key = weapon + "-" + who + (fast ? "-fast" : "");
            string said = (weapon == "gun" ? "拿枪" : "拿刀") + (who == "plain3" ? "、3 个普通人" : serial ? "、6 个莽夫一个个播" : "、6 个莽夫一起播") + (fast ? "、快进" : "");
            ExpEnter(slug, "看板 896 " + said, GruntPlaySeed);
            _steps.Add(new Step
            {
                Slug = "gp-" + key, Name = "结束回合，量敌人回合播多久（" + said + "）",
                Frames = serial ? 260 : 120, IntervalMs = 50,
                Look = who == "batch6" ? "几个莽夫几乎同时走过来，走到了再一个接一个很快地出手；扣血的字看得清" : "只看自动核对",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.MaxHp = b.Player.Hp = 100000;
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly) continue;
                        u.Mood = Mood.Hostile;
                        u.Tier = six ? -1 : 0;
                    }
                    foreach (Unit u in b.Units) if (!u.IsAlly) PlanSure(b, u);
                    BattleView.DevReset();
                    return true;
                },
                Act = () =>
                {
                    BattleView.DevGruntSerial = serial;
                    BattleView.DevSetFast(fast);
                    BattleView.DevDo(BattleAction.EndTurn());
                    return true;
                },
                Check = () =>
                {
                    BattleView.DevGruntSerial = false;
                    float sec = BattleView.DevLastPlaySec;
                    int n = BattleView.DevLastPlayEvents, batches = BattleView.DevGruntBatches;
                    _gpSec[key] = sec;
                    _gpEvents[key] = n;
                    string head = said + "：播了 " + sec.ToString("0.00") + " 秒、" + n + " 件事、" + batches + " 批 " + BattleView.DevGruntBatched + " 人";
                    ProbeLog.Line("[耗时] 敌人回合 " + head);
                    if (sec < 0f) return "不对：" + head + "（没自己播完，被跳到了结果）";
                    if (who == "plain3" || serial) return (batches == 0 ? "对" : "不对") + "：" + head + "（对照，不该有批）";
                    string tail = fast ? "-fast" : "";
                    float plain, one;
                    int oneN;
                    if (!_gpSec.TryGetValue(weapon + "-plain3" + tail, out plain) || plain <= 0f) return "不对：" + head + "；没量到 3 个普通人的数";
                    float k = sec / plain;
                    bool ok = batches > 0 && k <= GruntPlaySlowMax;
                    string more = "；3 个普通人 " + plain.ToString("0.00") + " 秒，是它的 " + k.ToString("0.00") + " 倍（上限 " + GruntPlaySlowMax + "）";
                    if (_gpSec.TryGetValue(weapon + "-serial6" + tail, out one) && _gpEvents.TryGetValue(weapon + "-serial6" + tail, out oneN))
                    {
                        more += "；不一起播 " + one.ToString("0.00") + " 秒、" + oneN + " 件事";
                        ok = ok && oneN == n;
                    }
                    return (ok ? "对" : "不对") + "：" + head + more;
                }
            });
        }

        private static void AddGruntPlaySteps()
        {
            foreach (string weapon in new[] { "knife", "gun" })
                foreach (string who in new[] { "plain3", "serial6", "batch6" })
                    GruntPlayStep(weapon, who, false);
            GruntPlayStep("knife", "plain3", true);
            GruntPlayStep("knife", "batch6", true);
        }
    }
}
#endif
