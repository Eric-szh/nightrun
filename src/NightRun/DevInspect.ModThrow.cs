#if !NR_RELEASE
using System.Collections.Generic;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private const string MtPrefix = "nightrun_testkit.";
        private static readonly string[] MtIds = { "frag", "flash", "smoke", "rattle", "nuke", "typo" };
        private static int _mtBefore, _mtHpA, _mtHpB;

        private static void AddModThrowSteps()
        {
            ExpEnter("range-half", "别的 mod 的投掷物：拿到手和提示框");
            MCheck("mt-got", "搜出六样：五样认成投掷物各记 1 个，写错效果名的不认；提示框的字", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：房间没了";
                var seen = new List<string>();
                bool ok = true;
                foreach (string s in MtIds)
                {
                    string why;
                    GameItem it = RunSession.DevFound(MtPrefix + s, out why);
                    if (it == null) { ok = false; seen.Add(s + "：" + why); continue; }
                    ThrowableDef d = Throwables.ByItemId(it.identifier);
                    string tip = FTip(it);
                    ProbeLog.Line("[巡检·投掷物] " + s + " 提示框：" + Flat(tip));
                    _index.AppendLine("    " + s + " 提示框：" + Flat(tip));
                    if (s == "typo") { if (d != null) ok = false; seen.Add("typo " + (d == null ? "不认" : "认了")); continue; }
                    if (d == null) { ok = false; seen.Add(s + " 没认出"); continue; }
                    int n = b.Player.Items[(int)d.Kind];
                    if (n < 1) ok = false;
                    seen.Add(s + " 记 " + n + " 个，扔 " + d.RangeOf(b.Cfg) + " 格，行动点 " + d.ApOf(b.Cfg) + "，半径 " + d.Radius + (d.Blasts ? "，伤害 " + d.Damage : ""));
                }
                return (ok ? "对" : "不对") + "：" + string.Join("；", seen.ToArray());
            });

            MtThrow("frag", 9, 5, (b, d) =>
            {
                bool hit = _itA != null && _itB != null && _itA.Hp < _mtHpA && _itB.Hp < _mtHpB;
                return (hit ? "对" : "不对") + "：两个木人生命 " + _mtHpA + "→" + (_itA != null ? _itA.Hp : -1) + "、" + _mtHpB + "→" + (_itB != null ? _itB.Hp : -1);
            });
            MtThrow("flash", 9, 5, (b, d) =>
            {
                bool a = _itA != null && _itA.StunTurns > 0, c = _itB != null && _itB.StunTurns > 0;
                return (a && c ? "对" : "不对") + "：" + (a ? "上面那个晕了" : "上面那个没晕") + "，" + (c ? "下面那个晕了" : "下面那个没晕");
            });
            MtThrow("smoke", 9, 5, (b, d) =>
            {
                SmokeCloud s = b.Smoke.Count > 0 ? b.Smoke[b.Smoke.Count - 1] : null;
                return (s != null && s.RoundsLeft == 2 ? "对" : "不对") + "：" + (s == null ? "没起烟" : "起烟，剩 " + s.RoundsLeft + " 回合，半径 " + s.Radius);
            });
            MtThrow("rattle", 9, 5, (b, d) => (d.RangeOf(b.Cfg) == 8 ? "对" : "不对") + "：扔得出 " + d.RangeOf(b.Cfg) + " 格");
            MtThrow("nuke", 9, 5, (b, d) =>
            {
                bool ok = d.Damage == RulesConfig.ModThrowDamageMax && d.Ap == RulesConfig.ModThrowApMax && b.Player.AP == b.Cfg.ActionPoints - d.Ap;
                return (ok ? "对" : "不对") + "：写 9999 伤害、50 行动点，按 " + d.Damage + "、" + d.Ap + " 算，扔完剩 " + b.Player.AP + " 行动点";
            });
        }


        private static void MtThrow(string s, int x, int y, System.Func<Battle, ThrowableDef, string> check)
        {
            ExpEnter("range-half", "扔 " + s);
            _steps.Add(new Step
            {
                Slug = "mt-pick-" + s, Name = "双击 " + s + "，鼠标指着 (" + x + "," + y + ")",
                Look = "落点范围涂色和原版闪光弹一样画法；底下提示写'投掷' + 物品名、这一种的距离和行动点",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    _itA = At(b, 9, 4); _itB = At(b, 9, 6);
                    _mtHpA = _itA != null ? _itA.Hp : 0; _mtHpB = _itB != null ? _itB.Hp : 0;
                    string why;
                    if (RunSession.DevFound(MtPrefix + s, out why) == null) return Fail(why);
                    ThrowableDef d = Throwables.ByItemId(MtPrefix + s);
                    if (d == null) return Fail(s + " 没认出");
                    _mtBefore = b.Player.Items[(int)d.Kind];
                    if (!UseVia(d.Kind)) return false;
                    BattleView.DevHover(x, y);
                    return true;
                },
                Check = () => BattleView.Throwing ? "对：在选落点" : "不对：没进入选落点"
            });
            _steps.Add(new Step
            {
                Slug = "mt-throw-" + s, Name = "扔出 " + s,
                Look = "落地画面、记录写'投掷' + 物品名，敌人身上的结果",
                Pause = 1.5f, LogTail = 8,
                Stage = () =>
                {
                    if (!BattleView.Throwing) return Fail("不在选落点");
                    BattleView.DevClick(x, y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    ThrowableDef d = Throwables.ByItemId(MtPrefix + s);
                    if (b == null || d == null) return "不对：房间没了";
                    int n = b.Player.Items[(int)d.Kind];
                    return check(b, d) + "；身上 " + _mtBefore + "→" + n + (n == _mtBefore - 1 ? "" : "（不对）");
                }
            });
        }

        private static List<GameItem> MtInShop()
        {
            var r = new List<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null) foreach (GameItem it in e.GetAllOwnedItems(false, false)) if (it != null && it.identifier != null && it.identifier.StartsWith(MtPrefix)) r.Add(it);
            return r;
        }

        private static void AddModThrowSaveSteps()
        {
            _room = "mtsave";
            MCheck("mt-save", "店里放三样测试投掷物，存档", () =>
            {
                var seen = new List<string>();
                bool ok = true;
                foreach (string s in new[] { "frag", "flash", "smoke" })
                {
                    GameItem it = GameBridge.SpawnById(MtPrefix + s);
                    if (it == null) { ok = false; seen.Add(s + " 生成不了"); continue; }
                    GeneralHelper.SetItemOwned(it, true);
                    GraphUtils.EmporiumTryAdd(it);
                    bool put = it.parentInventory != null;
                    if (!put) ok = false;
                    seen.Add(s + (put ? " 放进店里" : " 放不进店里"));
                }
                bool saved;
                string msg = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·投掷物] " + t), out saved);
                if (!saved) ok = false;
                return (ok ? "对" : "不对") + "：" + string.Join("；", seen.ToArray()) + "；存档：" + msg;
            });
        }

        private static void AddModThrowReloadSteps()
        {
            _room = "mtload";
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "mt-home", Name = "先回店（读档后脚本强行出了门）", Shot = false, Pause = 2f,
                Stage = () => { if (RunSession.Active) ModHelper.ReturnFromAfterhour(false); return true; }
            });
            MCheck("mt-loaded", "读档后：店里的测试投掷物还在、标签还在、还认得", () =>
            {
                bool kit = Throwables.ByItemId(MtPrefix + "frag") != null || GameBridge.SpawnById(MtPrefix + "frag") != null;
                List<GameItem> got = MtInShop();
                var seen = new List<string>();
                int good = 0;
                foreach (GameItem it in got)
                {
                    ItemKind kind;
                    bool known = GameBridge.ModThrow(it, out kind);
                    if (known) good++;
                    seen.Add(it.identifier.Substring(MtPrefix.Length) + "（" + it.name + "）" + (known ? " 认得：" + FTip(it).Replace("\n", " / ") : " 不认得"));
                }
                string list = string.Join("；", seen.ToArray());
                if (!kit) return "对：测试小 mod 没开，读档过了；店里这几个 id 的物品 " + got.Count + " 件 " + list;
                return (got.Count >= 3 && good == got.Count ? "对" : "不对") + "：店里 " + got.Count + " 件：" + list;
            });
        }
    }
}
#endif
