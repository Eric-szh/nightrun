#if !NR_RELEASE
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddLag1027Steps()
        {
            ExpEnter(BigRoomSlug, "看板 1027 行动点和移动格数很多时卡不卡");
            _steps.Add(Lag1027Step("lag1027-base", 3, 0));
            _steps.Add(Lag1027Step("lag1027-ap", 40, 0));
            _steps.Add(Lag1027Step("lag1027-ap300", 300, 0));
            _steps.Add(Lag1027Step("lag1027-move4", 3, 4));
            _steps.Add(Lag1027Step("lag1027-move10", 40, 10));
            _steps.Add(Lag1027Step("lag1027-move30", 40, 30));
            for (int i = 0; i < 8; i++) _steps.Add(Lag1027Walk(i));
            AddLag1027Drink();
        }

        private static Step Lag1027Walk(int round)
        {
            return new Step
            {
                Slug = "lag1027-walk" + round, Name = "行动点 100：连着走第 " + (round * 10 + 1) + " 到 " + (round * 10 + 10) + " 次", Shot = false,
                Look = "只看自动核对：后面几步不该比第一步慢很多",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    b.Player.Intake.DreamLayers = 0;
                    b.Player.AP = 100;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：没有战斗";
                    Pos home = b.Player.Pos;
                    List<Pos> near = b.ReachableCells(1);
                    if (near.Count == 0) return "不对：旁边没有空格";
                    int moved = 0;
                    Hitch.DevClear();
                    var sw = Stopwatch.StartNew();
                    for (int i = 0; i < 10; i++)
                    {
                        Pos to = i % 2 == 0 ? near[0] : home;
                        BattleView.DevDo(BattleAction.Move(to));
                        BattleView.DevSettle();
                        Canvas.ForceUpdateCanvases();
                        if (b.Player.Pos == to) moved++;
                    }
                    double ms = sw.Elapsed.TotalMilliseconds / 10;
                    return (moved == 10 ? "对" : "不对") + "：走成 " + moved + " 次，剩行动点 " + b.Player.AP + "；平均每次 " + ms.ToString("0.0") + " 毫秒；" + Hitch.DevText();
                }
            };
        }

        private static Unit _drinkFoe;

        private static void AddLag1027Drink()
        {
            _steps.Add(new Step
            {
                Slug = "lag1027-drink", Name = "喝一大瓶混合液（咖啡因 100 层、梦尘 20 层），站到打得到敌人的格子", Shot = true,
                Look = "只看自动核对：行动点上百，头顶行动条还看得见颜色",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    return HoldGun(b, SmgId, "“和平使者”冲锋枪");
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：没有战斗";
                    Unit me = b.Player;
                    me.MaxHp = me.Hp = 100000;
                    me.Items[(int)ItemKind.Liquid] = 1;
                    double ms = Lag1027Time(() => BattleView.DevDo(BattleAction.Ingest(new Dose { Item = ItemKind.Liquid, Ml = 500, Emptied = true, Caffeine = 100, DreamDust = 20 })));
                    Pos s;
                    if (!LagStand(b, out _drinkFoe, out s)) return "不对：找不到打得到的空格";
                    Teleport(b, s);
                    return (me.AP > 90 ? "对" : "不对") + "：喝完行动点 " + me.AP + "，喝这一下 " + ms.ToString("0.0") + " 毫秒";
                }
            });
            for (int i = 0; i < 6; i++) _steps.Add(Lag1027Fire(i));
            _steps.Add(new Step
            {
                Slug = "lag1027-end", Name = "行动点还剩很多时结束回合", Shot = true,
                Look = "只看自动核对：回到你的回合",
                Stage = () => Cur() != null,
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：没有战斗";
                    int left = b.Player.AP, round = b.Round;
                    double ms = Lag1027Time(() => BattleView.DevDo(BattleAction.EndTurn()));
                    bool ok = b.IsOver || b.Round == round + 1;
                    return (ok ? "对" : "不对") + "：剩行动点 " + left + " 结束回合，回合 " + round + "→" + b.Round + "，" + ms.ToString("0.0") + " 毫秒";
                }
            });
        }

        private static double Lag1027Time(System.Action act)
        {
            var sw = Stopwatch.StartNew();
            act();
            BattleView.DevSettle();
            Canvas.ForceUpdateCanvases();
            return sw.Elapsed.TotalMilliseconds;
        }


        private static Step Lag1027Fire(int round)
        {
            return new Step
            {
                Slug = "lag1027-fire" + round, Name = "喝完之后第 " + (round + 1) + " 轮：指敌人、指空处、瞄准、开枪", Shot = false,
                Look = "只看自动核对",
                Stage = () => Cur() != null,
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver || _drinkFoe == null) return "不对：房间已结束";
                    Unit t = _drinkFoe, me = b.Player;
                    t.MaxHp = t.Hp = 100000;
                    HeldItem held = me.Hands[1];
                    held.Loaded = held.Weapon.Magazine; held.Jammed = false;
                    double hover = Lag1027Time(() => BattleView.DevHover(t.Pos.X, t.Pos.Y));
                    double off = Lag1027Time(() => BattleView.DevHover(-1, -1));
                    double aim = Lag1027Time(() => BattleView.DevDo(BattleAction.Aim(1)));
                    Hitch.DevClear();
                    double fire = Lag1027Time(() => ShootSure(t));
                    return "对：剩行动点 " + me.AP + "；指敌人 " + hover.ToString("0.0") + "；指空处 " + off.ToString("0.0") + "；瞄准 " + aim.ToString("0.0")
                         + "；开枪 " + fire.ToString("0.0") + "（毫秒）；开枪那一段：" + Hitch.DevText();
                }
            };
        }

        private static Step Lag1027Step(string slug, int ap, int bonus)
        {
            return new Step
            {
                Slug = slug, Name = "行动点 " + ap + "、多走 " + bonus + " 格：量耗时", Shot = true,
                Look = "只看自动核对：各段毫秒",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (b.Player.Intake == null) b.Player.Intake = new Intake();
                    b.Player.Intake.DreamLayers = bonus / System.Math.Max(1, b.Cfg.DreamDustMoveBonus);
                    b.Player.AP = ap;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => Lag1027Measure(ap)
            };
        }

        private static string Lag1027Measure(int ap)
        {
            Battle b = Cur();
            if (b == null) return "不对：没有战斗";
            const int Times = 5;
            List<Pos> one = null, two = null;
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < Times; i++) one = b.ReachableCells(b.MoveReachNow);
            double tOne = sw.Elapsed.TotalMilliseconds / Times;
            sw = Stopwatch.StartNew();
            for (int i = 0; i < Times; i++) two = b.ReachableTwoMoves();
            double tTwo = sw.Elapsed.TotalMilliseconds / Times;


            var spots = new List<Pos>();
            for (int i = 0; i < one.Count && spots.Count < 10; i += System.Math.Max(1, one.Count / 10)) spots.Add(one[i]);
            Hitch.DevClear();
            sw = Stopwatch.StartNew();
            foreach (Pos c in spots) { BattleView.DevHover(c.X, c.Y); Canvas.ForceUpdateCanvases(); }
            double tHover = sw.Elapsed.TotalMilliseconds / System.Math.Max(1, spots.Count);
            string hover = Hitch.DevText();
            sw = Stopwatch.StartNew();
            foreach (Pos c in spots) { int steps; b.PathTo(c, b.MoveCellsOf(b.Player), out steps); }
            double tPath = sw.Elapsed.TotalMilliseconds / System.Math.Max(1, spots.Count);
            BattleView.DevReset();
            Hitch.DevClear();
            sw = Stopwatch.StartNew();
            BattleView.DevRedraw();
            Canvas.ForceUpdateCanvases();
            double tScene = sw.Elapsed.TotalMilliseconds;

            var all = new StringBuilder();
            foreach (Pos c in one) all.Append(c.X).Append(',').Append(c.Y).Append(';');
            all.Append('|');
            foreach (Pos c in two) all.Append(c.X).Append(',').Append(c.Y).Append(';');
            uint sum = 2166136261u;
            foreach (char ch in all.ToString()) sum = unchecked((sum ^ ch) * 16777619u);

            b.Player.AP = ap;
            return "对：走一次 " + one.Count + " 格 " + tOne.ToString("0.00") + " 毫秒；走两次 " + two.Count + " 格 " + tTwo.ToString("0.00")
                 + " 毫秒（格子和次序的指纹 " + sum.ToString("x8") + "）；指一格整套重画 " + tHover.ToString("0.0") + " 毫秒；算路 " + tPath.ToString("0.00")
                 + " 毫秒；连人物重画 " + tScene.ToString("0.0") + " 毫秒；画面物件 " + BattleView.DevObjCount + " 个；指格子那一段：" + hover;
        }
    }
}
#endif
