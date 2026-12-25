#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static Unit _gbU;

        private static readonly LayoutEntry GunBandRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "意图卡 · 拿机枪的人", Slug = "gunband-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#............#",
                "#............#",
                "#.g......P.#.#",
                "#............#",
                "#............#",
                "##############")
        };


        private static bool GbSetup(Battle b, Pos foe, Pos you)
        {
            if (_gbU == null || !b.Units.Contains(_gbU))
            {
                Unit g = At(b, 2, 4);
                if (g == null) return false;
                int i = b.Units.IndexOf(g);
                WeaponSpec w = null;
                var t = new GunTraits { ClassMark = "mg", Mag = new MagInfo { Id = "test_mag", Tag = 60 } };
                for (int fp = 0; fp <= 400; fp++)
                {
                    w = Weapons.Gun(OwnGuns.Mg, 762, fp, 50, 50, 50, 50, b.Cfg, 20, 0, 0, t);
                    if (w.ShotsPerAction == 4) break;
                }
                _gbU = Enemies.GunThief(g.Id, g.Pos, b.Cfg, w, new Rng(1));
                _gbU.Tier = 1;
                b.Units[i] = _gbU;
            }
            _gbU.Gun.Loaded = 30; _gbU.Gun.Jammed = false; _gbU.Gun.Weapon.JamPermille = 0;
            _gbU.Pos = foe;
            b.Player.Pos = you;
            b.Player.Hp = b.Player.MaxHp;
            int lowHit = b.Cfg.EnemyLowHitPct;
            b.Cfg.EnemyLowHitPct = 0;
            ForceCard(b, _gbU, CardKind.GunBand);
            b.Cfg.EnemyLowHitPct = lowHit;
            return true;
        }

        private static Step GbLine(string slug, string name, string look, Pos foe, Pos you, int yours, params Pos[] cells)
        {
            return new Step
            {
                Slug = slug, Name = name, Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!GbSetup(b, foe, you)) return Fail("(2,4) 上没有人，布局变了");
                    BattleView.DevReset();
                    BattleView.DevHover(_gbU.Pos.X, _gbU.Pos.Y);
                    _note = CdLine(b, _gbU, slug);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _gbU == null) return "不对：房间没了";
                    List<Pos> zone = b.ZoneCells(_gbU);
                    bool same = zone.Count == cells.Length;
                    foreach (Pos c in cells) same &= zone.Contains(c);
                    string head = BattleView.DevHeadIcon(_gbU);
                    int at = b.EnemyBandShotsAt(_gbU, b.Player.Pos);
                    bool ok = same && _gbU.Intent.Card == CardKind.GunBand && head.StartsWith("nr_icon_fire+nr_icon_band") && at == yours && BattleView.DevTintThreat == cells.Length;
                    var got = new List<string>();
                    foreach (Pos c in zone) got.Add(c.X + "," + c.Y);
                    return (ok ? "对：" : "不对：") + "线 " + string.Join(" ", got.ToArray()) + "（要 " + cells.Length + " 格）、画的红格 " + BattleView.DevTintThreat
                        + "、你那格 " + at + " 发（要 " + yours + "）、头顶 '" + head + "'、说明框 '" + (BattleView.DevHoverInfo ?? "").Replace("\n", " / ") + "'";
                }
            };
        }

        private static void AddGunBandSteps()
        {
            _gbU = null;
            PeekEnter(GunBandRoom, "机枪手的封锁射击");
            _steps.Add(GbLine("gunband-straight", "机枪手 (2,4)，你在 (9,4)：线竖着拦在你那一格，3 格；指着他",
                "地上三格红格竖着一列、你在正中；他头顶准心加一道横线；说明框'向你射击'打你 3 发", new Pos(2, 4), new Pos(9, 4), 3,
                new Pos(9, 3), new Pos(9, 4), new Pos(9, 5)));
            _steps.Add(CdTipStep("gunband-tip", "同一个人，鼠标指着他头顶的图标",
                "横的小卡：放大的准心加横线；'封锁射击'、'[射击] [锁定范围]'、'8 发'；'攻击这条线上的所有人'；底下红字'将攻击你'", () => _gbU,
                BattleView.CardName(CardKind.GunBand), Loc.T("nightrun.card.tag_gun"), Loc.T("nightrun.card.tag_zone"), Loc.TN("nightrun.card.shots", 8, 8), Loc.T("nightrun.card.fx_gun_band", Battle.SuppressApLoss)));
            _steps.Add(GbLine("gunband-diagonal", "机枪手 (3,1)，你在 (7,5)：他在你左上斜角，线是右上到左下斜着的三格",
                "三格红格斜着挨、你在正中", new Pos(3, 1), new Pos(7, 5), 3,
                new Pos(8, 4), new Pos(7, 5), new Pos(6, 6)));
            _steps.Add(GbLine("gunband-shift", "机枪手 (2,1)，你在 (9,1) 贴着上墙：整条往下挪一格，你在线的一端",
                "三格红格竖着、你在最上面那一格", new Pos(2, 1), new Pos(9, 1), 3,
                new Pos(9, 1), new Pos(9, 2), new Pos(9, 3)));
            _steps.Add(GbLine("gunband-two", "机枪手 (2,6)，你在 (11,6)：下面是墙、上面第二格是墙，线短到 2 格",
                "两格红格竖着、你在下面那一格", new Pos(2, 6), new Pos(11, 6), 4,
                new Pos(11, 6), new Pos(11, 5)));
            int events = 0;
            _steps.Add(new Step
            {
                Slug = "gunband-fire", Name = "回到竖线，结束回合（命中定成 0，全空）：他不动、子弹扫三格，你照样被压制；连拍",
                Look = "他那儿枪口火光，子弹分别飞向三格；你那格飘'未命中'、'压制'", Frames = 14, IntervalMs = 90, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _gbU == null || !Ready(b)) return false;
                    if (!GbSetup(b, new Pos(2, 4), new Pos(9, 4))) return false;
                    BattleView.DevReset();
                    events = b.Events.Count;
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    int lo = b.Cfg.HitMin, hi = b.Cfg.HitMax;
                    b.Cfg.HitMin = 0; b.Cfg.HitMax = 0;
                    BattleView.DevDo(BattleAction.EndTurn());
                    b.Cfg.HitMin = lo; b.Cfg.HitMax = hi;
                    return b.Events.Count > events;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _gbU == null) return "不对：房间没了";
                    int empty = 0, you = 0;
                    for (int i = events; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.UnitId != _gbU.Id) continue;
                        if (e.Type == EventType.BandShot) empty++;
                        if (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) you++;
                    }
                    bool ok = empty == 5 && you == 3 && b.PinnedState == 1 && b.Player.AP == b.Cfg.ActionPoints - 1;
                    return (ok ? "对：" : "不对：") + "空格 " + empty + " 发、打你 " + you + " 发、被压制 " + b.PinnedState + "、剩 " + b.Player.AP + " 行动点；记录末尾 '" + string.Join(" / ", BattleView.DevLogTail(6).ToArray()) + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "gunband-pinned", Name = "你的下一回合，鼠标指着你头顶的黄色折线",
                Look = "你头上一道黄色折线、不写层数；说明框'被压制：本回合行动点 -1。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevIconEnterText(b.Player, Loc.T("nightrun.card.status_pinned"))) return Fail("你头顶没有写着被压制的图标");
                    return true;
                },
                Check = () =>
                {
                    string tip = BattleView.DevStatusTip ?? "";
                    bool ok = tip.Contains(Loc.T("nightrun.card.status_pinned_now_tip", Battle.SuppressApLoss));
                    return (ok ? "对：" : "不对：") + "说明框 '" + tip.Replace("\n", " / ") + "'";
                }
            });

            _steps.Add(GbSwept("gunband-empty", "你离开那条线再结束回合：机枪扫空，记录里只多一行射击未击中", new Pos(4, 1), true));

            _steps.Add(new Step
            {
                Slug = "gunclear-windup", Name = "给他塞清道，结束回合：他蓄力（截图里记录有上一步那一行）", Frames = 10, IntervalMs = 300,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _gbU == null || !Ready(b)) return false;
                    _gbU.Pos = new Pos(2, 4); _gbU.Gun.Loaded = 30; b.Player.Pos = new Pos(9, 4);
                    bool ok;
                    string said = DevCmds.Card(b, _gbU, "MercClear", out ok);
                    if (!ok) return Fail(said);
                    BattleView.DevReset();
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevDo(BattleAction.EndTurn());
                    return true;
                }
            });
            _steps.Add(GbSwept("gunclear-empty", "你离开那条带子再结束回合：清道打空，记录里只多一行射击未击中", new Pos(4, 1), false));
        }

        private static int _gbLines;


        private static Step GbSwept(string slug, string name, Pos you, bool band)
        {
            int events = 0;
            return new Step
            {
                Slug = slug, Name = name, Look = "右栏记录新的一行：某某射击未击中。", LogTail = 6, Frames = 14, IntervalMs = 300,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _gbU == null || !Ready(b)) return false;
                    if (band && !GbSetup(b, new Pos(2, 4), new Pos(9, 4))) return false;
                    b.Player.Pos = you;
                    b.Player.Hp = b.Player.MaxHp;
                    BattleView.DevReset();
                    events = b.Events.Count;
                    _gbLines = BattleView.DevLogCount;
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevDo(BattleAction.EndTurn());
                    return b.Events.Count > events;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _gbU == null) return "不对：房间没了";
                    int empty = 0, at = 0, lines = 0;
                    for (int i = events; i < b.Events.Count; i++)
                    {
                        BattleEvent e = b.Events[i];
                        if (e.UnitId != _gbU.Id) continue;
                        if (e.Type == EventType.BandShot) empty++;
                        if (e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss) at++;
                    }
                    string tail = Loc.T("nightrun.log.enemy_shot_miss", "|").Split('|')[1];
                    for (int i = _gbLines; i < BattleView.DevLogCount; i++) if (BattleView.DevLogAt(i).Contains(tail)) lines++;
                    bool ok = empty > 0 && at == 0 && lines == 1;
                    return (ok ? "对：" : "不对：") + "打向空处 " + empty + " 发、朝人 " + at + " 发、记录里未击中 " + lines + " 行；末尾 '" + string.Join(" / ", BattleView.DevLogTail(6).ToArray()) + "'";
                }
            };
        }
    }
}
#endif
