#if !NR_RELEASE
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const double WalkCostMax = 4;

        private static void AddWalkCostSteps()
        {
            foreach (string room in new[] { BigRoomSlug, FeelTurnRoom })
            {
                ExpEnter(room, "看板 1080 落点预览排练一次多久", FeelSeed);
                _steps.Add(WalkCostStep(room, false));
                _steps.Add(WalkCostStep(room, true));
            }
        }

        private static Step WalkCostStep(string room, bool hostile)
        {
            return new Step
            {
                Slug = "walkcost-" + room + (hostile ? "-hostile" : "-calm"),
                Name = room + (hostile ? "：人都转为敌对、定好意图" : "：照进房时的样子") + "，走得到的每一格排练一次", Shot = false,
                Look = "只看自动核对",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    if (hostile)
                    {
                        foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Hostile;
                        foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) PlanSure(b, u);
                    }
                    BattleView.DevReset();
                    return true;
                },
                Check = WalkCostMeasure
            };
        }

        private static string WalkCostMeasure()
        {
            Battle b = Cur();
            if (b == null) return "不对：没有战斗";
            int gun = GunHand(b);
            List<Pos> cells = b.ReachableCells(b.MoveReachNow);
            if (gun < 0 || cells.Count == 0) return "不对：手上没枪或没有走得到的格子";
            foreach (Pos c in cells) b.PreviewWalk(c, gun);
            var ms = new List<double>();
            int gc = System.GC.CollectionCount(0);
            foreach (Pos c in cells)
            {
                var sw = Stopwatch.StartNew();
                b.PreviewWalk(c, gun);
                ms.Add(sw.Elapsed.TotalMilliseconds);
            }
            gc = System.GC.CollectionCount(0) - gc;
            ms.Sort();
            double worst = ms[(ms.Count - 1) * 99 / 100];
            double shots;
            string parts = WalkCostParts(b, gun, cells, out shots);
            double extra = ms.Average() - shots;
            var old = new List<double>();
            for (int i = 0; i < cells.Count && old.Count < 20; i += System.Math.Max(1, cells.Count / 20))
            {
                var sw = Stopwatch.StartNew();
                BattleView.DevHover(cells[i].X, cells[i].Y);
                Canvas.ForceUpdateCanvases();
                old.Add(sw.Elapsed.TotalMilliseconds);
            }
            old.Sort();
            BattleView.DevReset();
            return (extra <= WalkCostMax ? "对" : "不对") + "：场上 " + b.Units.Count(u => !u.Down) + " 人，" + cells.Count + " 格；排练一次一半在 " + ms[ms.Count / 2].ToString("0.00")
                + " 毫秒以内，一百格里最慢 " + worst.ToString("0.00") + "，最慢 " + ms[ms.Count - 1].ToString("0.00") + "；减掉枪的预告平均 " + extra.ToString("0.00") + "（上限 " + WalkCostMax + "），内存清理 " + gc
                + " 次；现在的落点框指一格连重画一半在 " + old[old.Count / 2].ToString("0.0") + "，最慢 " + old[old.Count - 1].ToString("0.0") + "；" + parts;
        }


        private static string WalkCostParts(Battle b, int gun, List<Pos> cells, out double shots)
        {
            var foes = b.Units.Where(u => !u.IsAlly && !u.Down && (u.Mood == Mood.Hostile || u.Pest)).ToList();
            var sw = Stopwatch.StartNew();
            foreach (Pos c in cells) b.Clone(1UL);
            double clone = sw.Elapsed.TotalMilliseconds / cells.Count;
            Battle sim = b.Clone(1UL);
            double mine = 0, his = 0;
            var each = new Dictionary<int, double>();
            foreach (Pos c in cells)
            {
                sim.Player.Pos = c;
                foreach (Unit u in foes)
                {
                    Unit su = sim.Find(u.Id);
                    sw = Stopwatch.StartNew();
                    if (sim.CanShoot(sim.Player, c, su.Pos)) sim.PreviewShot(gun, su);
                    mine += sw.Elapsed.TotalMilliseconds;
                    if (su.Gun == null || su.Gun.Weapon == null || !su.Gun.Weapon.IsGun) continue;
                    sw = Stopwatch.StartNew();
                    sim.PreviewEnemyShot(su, c);
                    double t = sw.Elapsed.TotalMilliseconds;
                    his += t;
                    double was;
                    each.TryGetValue(u.Id, out was);
                    each[u.Id] = was + t;
                }
            }
            shots = (mine + his) / cells.Count;
            string list = string.Join("、", each.Select(kv => b.Find(kv.Key).Gun.Weapon.Id + " " + (kv.Value / cells.Count).ToString("0.00")).ToArray());
            return "拆开每格平均：复制 " + clone.ToString("0.00") + "，你的枪 " + (mine / cells.Count).ToString("0.00") + "，敌人的枪 " + (his / cells.Count).ToString("0.00") + "（" + list + "）";
        }
    }
}
#endif
