#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private const string FxFoe = SxMod + ".zombie", FxCard = SxMod + ".acid";

        private static string FxLine(bool ok, string s) { s = (ok ? "对" : "不对") + "：" + s; ProbeLog.Line("[" + _room + "] " + s); return s; }
        private static string FxText(string key) { return GameText.OfMod(SxMod, key); }
        private static CardKind FxKind { get { ModCard c = ModCards.ById(FxCard); return c != null ? c.Kind : CardKind.None; } }


        private static bool FxRegister(int mode, List<string> said = null)
        {
            var show = ModHelper.Lookup<Action<int>>(SxMod, "sample_foes");
            if (show == null) return Fail("测试小 mod 没启用，或装的是旧的（先跑 tools\\install_testkit.ps1）");
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (ConfirmOpen()) GenericConfirmationUIManager.Instance.panel.SetActive(false);
            TargetBoard.Close();
            Action<string> was = SiteApi.Log;
            if (said != null) SiteApi.Log = s => { said.Add(s); if (was != null) was(s); };
            try
            {
                SiteApi.Enter();
                SiteApi.Enter();
                show(mode);
                return RunSession.DevStage("board", 0) || Fail("摆不出目标板");
            }
            finally { SiteApi.Log = was; }
        }

        private static bool FxEnter()
        {
            RunSession.DevAbandonRoom();
            if (!SxBoard(SxSite)) return false;
            if (!RunSession.DevGo(SxSite)) return Fail("出发不了");
            _roomOk = RunSession.DevEnterAny(1);
            return _roomOk || Fail("进不了清场那间");
        }

        private static Unit FxZombie(Battle b) { return b == null ? null : b.Units.FirstOrDefault(u => u.Kind.StartsWith(FxFoe)); }

        private static bool FxReady(out Battle b, out Unit z)
        {
            b = Cur();
            z = FxZombie(b);
            if (b == null || !Ready(b)) return Fail("不在房间里");
            return z != null || Fail("房里没有僵尸");
        }


        private static bool FxForce(Battle b, Unit z, CardKind k)
        {
            b.Player.Hp = b.Player.MaxHp;
            b.Player.States.Drop<BleedState>();
            b.Player.Pain = 0;
            ForceCard(b, z, k);
            BattleView.DevDropCards();
            BattleView.DevRedraw();
            return z.Intent.Card == k || Fail("没定成，亮的是 " + z.Intent.Card + " " + z.Intent.Kind);
        }

        private static bool FxBeside(Battle b, Unit z) { return Math.Max(Math.Abs(z.Pos.X - b.Player.Pos.X), Math.Abs(z.Pos.Y - b.Player.Pos.Y)) <= 1; }

        private static void FxEnd() { BattleView.DevDo(BattleAction.EndTurn()); BattleView.DevSettle(); }

        private static void AddFoeExtSteps()
        {
            _room = "foe-ext";
            List<Pos> red = null;
            string card = "";
            _steps.Add(new Step
            {
                Slug = "fx-look", Name = "进样板地点的清场房，指着僵尸", Pause = 1.5f,
                Look = "屋里一只绿皮僵尸（不是小偷的样子），手里没画铅管；说明框写“僵尸”和下面一行自己的话；和别的人一样大，脚站在格子里",
                Stage = () =>
                {
                    if (!FxRegister(1) || !FxEnter()) return false;
                    Battle b; Unit z;
                    if (!FxReady(out b, out z)) return false;
                    FxForce(b, z, CardKind.Pursue);
                    BattleView.DevReset();
                    BattleView.DevHover(z.Pos.X, z.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b; Unit z;
                    if (!FxReady(out b, out z)) return "不对：" + _why;
                    string info = BattleView.DevHoverInfo;
                    bool ok = info.Contains(FxText("zombie")) && info.Contains(FxText("zombie_desc")) && !info.Contains(Loc.T("nightrun.battle.weapon_pipe")) && z.MaxHp == 90 && Art.Get(SxMod + ":zombie") != null && !z.FeelsPain;
                    return FxLine(ok, "生命 " + z.MaxHp + "，图 " + (Art.Get(SxMod + ":zombie") != null) + "，说明框：" + info.Replace("\n", " / "));
                },
            });
            _steps.Add(new Step
            {
                Slug = "fx-windup", Name = "亮“吐酸”，蓄力：指着僵尸", Pause = 1.5f,
                Look = "你站的那格为中心八格涂了蓄力的颜色（左上那格是掩体，不算）；小卡写“吐酸”、那句说明、留下酸液持续 3 回合；字没叠、没出框",
                Stage = () =>
                {
                    Battle b; Unit z;
                    if (!FxReady(out b, out z)) return false;
                    b.Player.Pos = new Pos(2, 2);
                    if (!FxForce(b, z, FxKind)) return false;
                    red = b.WindUpCells(z).ToList();
                    BattleView.DevReset();
                    if (!BattleView.DevIconEnter(z)) return Fail("头顶没有图标");
                    card = BattleView.DevStatusTip ?? "";
                    BattleView.DevReset();
                    BattleView.DevHover(z.Pos.X, z.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string tip = card;
                    bool ok = FxZombie(b).Intent.Kind == IntentKind.WindUp && red.Count == 8 && BattleView.DevTintWindUp == 8 && red.Contains(b.Player.Pos) && tip.Contains(FxText("acid")) && tip.Contains(FxText("acid_desc")) && tip.Contains(FxText("acid_pool"));
                    return FxLine(ok, red.Count + " 格，涂了 " + BattleView.DevTintWindUp + " 格，小卡：" + tip.Replace("\n", " / "));
                },
            });
            _steps.Add(new Step
            {
                Slug = "fx-unleash", Name = "过一回合：吐酸要放了，格子没变", Pause = 1.5f,
                Look = "同一片涂成危险的红色",
                Stage = () =>
                {
                    FxEnd();
                    Unit z = FxZombie(Cur());
                    BattleView.DevReset();
                    BattleView.DevHover(z.Pos.X, z.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit z = FxZombie(b);
                    return FxLine(z.Intent.Kind == IntentKind.Unleash && BattleView.DevTintWindUp == 8 && b.IntentCells(z).SequenceEqual(red) && PoolsState.All(b).Count == 0, "意图 " + z.Intent.Kind + "，格子一样 " + b.IntentCells(z).SequenceEqual(red));
                },
            });
            int hp = 0;
            _steps.Add(new Step
            {
                Slug = "fx-pool", Name = "放出来：地上留了一片酸，指着你旁边那格", Pause = 1.5f,
                Look = "八格地面是绿的，人和格子线照样看得清；说明写“酸液”、踏入和停留各掉 4、剩余 2 回合",
                Stage = () =>
                {
                    Battle b = Cur();
                    hp = b.Player.Hp;
                    FxEnd();
                    Pos p = red.First(c => c != b.Player.Pos && !b.Units.Any(u => u.Pos == c));
                    BattleView.DevReset();
                    BattleView.DevHover(p.X, p.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string info = BattleView.DevHoverInfo;
                    bool ok = PoolsState.All(b).Count == 8 && PoolsState.On(b, b.Player.Pos).Value.Left == 2 && b.Player.Hp <= hp - 4 && info.Contains(FxText("acid_pool"));
                    return FxLine(ok, PoolsState.All(b).Count + " 格，生命 " + hp + " → " + b.Player.Hp + "，说明：" + info.Replace("\n", " / "));
                },
            });
            MCheck("fx-fade", "再过两回合：酸没了，僵尸走过来打你", () =>
            {
                Battle b; Unit z;
                if (!FxReady(out b, out z)) return "不对：" + _why;
                bool hit = false, near = false;
                for (int i = 0; i < 6 && !(hit && near); i++)
                {
                    if (!FxForce(b, z, CardKind.Pursue)) return "不对：" + _why;
                    FxEnd();
                    near |= FxBeside(b, z);
                    hit |= b.Player.Hp < b.Player.MaxHp;
                    if (i == 1 && PoolsState.All(b).Count > 0) return "不对：过了三个回合末，地上还有 " + PoolsState.All(b).Count + " 格";
                }
                return FxLine(near && hit, "走到你身边 " + near + "，打中过你 " + hit + "，站在 " + z.Pos);
            });
            _steps.Add(new Step
            {
                Slug = "fx-near", Name = "僵尸贴在你身边", Pause = 1.5f, Look = "僵尸和你挨着，朝着你，个头和你差不多",
                Stage = () => { BattleView.DevReset(); return true; },
                Check = () => { Battle b = Cur(); return FxLine(FxBeside(b, FxZombie(b)), "挨着"); },
            });
            _steps.Add(new Step
            {
                Slug = "fx-down", Name = "打倒僵尸", Pause = 1.5f, Look = "僵尸躺在地上，是它自己倒地的图，不是小偷的；头没压住别的东西",
                Stage = () =>
                {
                    Battle b; Unit z;
                    if (!FxReady(out b, out z)) return false;
                    b.DevLoseHp(z, 9999);
                    BattleView.DevRedraw();
                    BattleView.DevReset();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit z = b.Units.First(u => u.Kind == FxFoe);
                    int meat = b.ItemDrops().Count(d => d.UnitId == z.Id && d.ItemId == "raw_meat");
                    return FxLine(z.Down && meat == 1 && Art.Get(SxMod + ":zombie_body") != null, "倒了 " + z.Down + "，身上的生肉 " + meat + "，倒地图 " + (Art.Get(SxMod + ":zombie_body") != null));
                },
            });
            MCheck("fx-again", "回店再读一次档，作者没机会再登：敌人、卡、地点都还在，再出发房里还有它", () =>
            {
                RunSession.DevAbandonRoom();
                TargetBoard.Close();
                if (!FxRegister(1)) return "不对：" + _why;
                TargetBoard.Close();
                SiteApi.Enter();
                ModApi.CloseSites();
                bool kept = ModFoes.Of(FxFoe) != null && FxKind != CardKind.None && Sites.ById(SxSite) != null;
                if (!FxEnter()) return "不对：" + _why;
                Unit z = FxZombie(Cur());
                return FxLine(kept && z != null && !z.Down, "名单里都在 " + kept + "，房里 " + (z != null ? z.Kind + " 生命 " + z.Hp : "没有"));
            });
            MCheck("fx-gone", "测试小 mod 这次没登：地点跟着没了，长夜自己的五个照旧", () =>
                !FxRegister(0) ? "不对：" + _why : FxLine(ModFoes.Of(FxFoe) == null && Sites.ById(SxSite) == null && Sites.All.SequenceEqual(Sites.Own), "名单里 " + Sites.All.Length + " 个地点"));
        }

        private static void AddFoeBadSteps()
        {
            _room = "foe-bad";
            var said = new List<string>();
            MCheck("fb-log", "好的坏的一起登：坏的三样不收、各写各的原因，好的照收", () =>
            {
                if (!FxRegister(2, said)) return "不对：" + _why;
                bool good = ModFoes.Of(FxFoe) != null && FxKind != CardKind.None && Sites.ById(SxSite) != null;
                bool bad = ModFoes.Of(SxMod + ".broken") == null && ModCards.ById(SxMod + ".broken_card") == null && Sites.ById(SxSite + "_bad") == null;
                Func<string, string, bool> wrote = (id, why) => said.Any(s => s.Contains(id) && s.Contains(why));
                bool why3 = wrote(".broken_card", "aim") && wrote(".broken", "like") && wrote("_bad", "没有收下");
                bool two = ModFoes.Of(FxFoe + "_2") != null && said.Any(s => s.Contains("hp")) && said.Any(s => s.Contains("deck"));
                return FxLine(good && bad && why3 && two, "好的收了 " + good + "，坏的没收 " + bad + "，原因都写了 " + why3 + "，填错两栏的只丢那两栏 " + two + "\n" + string.Join("\n", said.ToArray()));
            });
            _steps.Add(new Step
            {
                Slug = "fb-room", Name = "进样板地点：房里是填错了几栏的那只，图名也写错了", Pause = 1.5f,
                Look = "那个人画成小偷的样子（没有空白、没有紫块），名字还是“僵尸”",
                Stage = () =>
                {
                    if (!FxEnter()) return false;
                    Battle b; Unit z;
                    if (!FxReady(out b, out z)) return false;
                    BattleView.DevReset();
                    BattleView.DevHover(z.Pos.X, z.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b; Unit z;
                    if (!FxReady(out b, out z)) return "不对：" + _why;
                    bool ok = z.Kind == FxFoe + "_2" && z.MaxHp > 0 && BattleView.DevHoverInfo.Contains(FxText("zombie"));
                    for (int i = 0; i < 3 && !b.IsOver; i++) { b.Player.Hp = b.Player.MaxHp; FxEnd(); }
                    return FxLine(ok, z.Kind + "，生命 " + z.MaxHp + "，打了三回合没出错");
                },
            });
            MCheck("fb-clean", "收尾：都拿掉，不留给同一局后面的组", () => FxRegister(0) && Sites.All.SequenceEqual(Sites.Own) ? "对：只剩长夜自己的" : "不对：没拿干净");
        }
    }
}
#endif
