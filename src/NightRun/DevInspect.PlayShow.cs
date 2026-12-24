#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private const string PsLog = "[画面对相] ", PsQueue = "[演的次序] ";

        private sealed class PsScene
        {
            public string Key, Name;
            public string[] Map;
            public ulong Seed = 1081UL;
            public RoomKind Kind = RoomKind.Clear;
            public string Site;

            public string Room;

            public Pos? Alarm;

            public bool Refused;

            public int MidAt = -1;
            public Action Mid;

            public bool Closes;

            public Func<int, string> After;

            public Func<bool> Enter;

            public Func<Battle, bool> Set;

            public readonly List<Func<Battle, BattleAction>> Acts = new List<Func<Battle, BattleAction>>();

            public EventType[] Must = new EventType[0];
        }

        private static int _psLines;

        private static void PsSay(string mark, string s) { ProbeLog.Line(mark + s); if (mark == PsQueue) _psLines++; }

        private static void AddPlayShowSteps()
        {
            _steps.Add(new Step { Slug = "ps-start", Name = "开始录演的次序", Shot = false, Stage = () => { _psLines = 1; ProbeLog.Line(PsQueue + "组|playorder"); return true; } });
            foreach (PsScene s in PlayShowScenes.All())
                foreach (bool redraw in new[] { false, true })
                    PsStep(s, redraw);
            _steps.Add(new Step { Slug = "ps-end", Name = "录完演的次序", Shot = false, Stage = () => { ProbeLog.Line(PsQueue + "完|" + _psLines); return true; } });
        }

        private static void PsStep(PsScene s, bool redraw)
        {
            string key = s.Key + (redraw ? "-重画" : "");
            LayoutEntry entry = s.Room == DevourRoom.Slug ? DevourRoom : s.Room != null ? FindLayout(s.Room) : new LayoutEntry { Site = s.Site ?? LayoutCatalog.DenSite, Name = "播放对相 · " + s.Name, Slug = "ps-" + s.Key, Kind = s.Kind, Danger = 1, Layout = new RoomLayout(0, s.Map) };
            string said = null;
            _steps.Add(new Step
            {
                Slug = "ps-" + s.Key + (redraw ? "-redraw" : ""), Name = "局 " + s.Key + "：" + s.Name + (redraw ? "（每件事强制重画）" : ""), NoPic = true, Look = "只看自动核对",
                Stage = () =>
                {
                    said = null;
                    BattleView.DevReset();
                    if (s.Enter != null) { if (!s.Enter()) return false; }
                    else if (entry == null) return Fail("找不到布局 " + s.Room);
                    else if (!RunSession.DevJump(entry, true, s.Seed, s.Alarm, null)) return Fail("进不去 " + entry.Slug);
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("进了 " + entry.Slug + " 却没有战斗");
                    _room = entry.Slug; _roomOk = true; _entryOf = b; _entry = b.Player.Pos;
                    BattleView.DevIntro(true);
                    RulesConfig c = b.Cfg;
                    int lo = c.HitMin, hi = c.HitMax, yours = c.YourHitMax, jam = c.GunJamReliabilityZero;
                    try
                    {
                        c.HitMin = c.HitMax = c.YourHitMax = 100;
                        c.GunJamReliabilityZero = 0;
                        if (!Ready(b) || !s.Set(b)) return Fail("局 " + s.Key + " 没摆成");
                        BattleView.DevReset();
                        said = PsPlay(b, s, key, redraw);
                    }
                    finally { c.HitMin = lo; c.HitMax = hi; c.YourHitMax = yours; c.GunJamReliabilityZero = jam; }
                    return true;
                },
                Check = () => said ?? "不对：没跑"
            });
        }


        private static bool PsUpperMed()
        {
            AmResetSwitches();
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            RunSession.DevDenSeen = true;
            RunSession.DevSetChallenge(TargetBoard.ById(UpperRules.Site), new string[0]);
            if (!RunSession.DevGo(UpperRules.Site)) return Fail("去不了上层区");
            RouteNode med = RunSession.DevRoute.Nodes.FirstOrDefault(n => n.Theme == UpperStorage.ThemeMed);
            return med != null ? RunSession.DevEnterAny(med.Id) : Fail("这张图没有医疗主题房");
        }


        private static string PsPlay(Battle b, PsScene s, string key, bool redraw)
        {
            int first = b.Events.Count, beats = 0, off = 0, n = 0;
            var bad = new List<string>();
            foreach (Func<Battle, BattleAction> act in s.Acts)
            {
                n++;
                string part = key + "." + n;
                _psMid = s.Mid != null ? PsNoTurn : null;
                BattleAction doing = act(b);
                string no;
                b.CanApply(doing, out no);
                BattleView.PlayShow r = BattleView.DevPlayShow(doing, redraw, s.MidAt, s.Mid == null ? null : (Action)(() => { if (_psMid == PsNoTurn) _psMid = null; s.Mid(); }));
                if (s.Closes)
                {
                    if (!BattleView.DevClosed(b)) bad.Add(part + " 播到一半关窗，没收干净：" + (r.Trouble ?? "还开着"));
                    break;
                }
                if (r.Trouble != null) { bad.Add(part + " " + r.Trouble); break; }
                if (r.Ok == s.Refused) { bad.Add(part + (r.Ok ? " 该被拒的动作做成了" : " 动作被拒了：" + no)); break; }
                if (!redraw && r.Animated)
                {
                    PsSay(PsQueue, "串|" + part);
                    foreach (string q in r.Queue) PsSay(PsQueue, q);
                }
                string after = s.After != null ? s.After(n) : null;
                if (after != null) bad.Add(part + " " + after);
                if (r.Wrong != null) bad.Add(part + " " + r.Wrong);
                if (r.Lost != "") bad.Add(part + " 有事没演也没写进记录：第 " + r.Lost + " 件");
                if (_psMid != null) bad.Add(part + " " + _psMid);

                if (s.Mid == null && (r.Outside & ~(s.Enter != null ? OutsidePart.Chase : OutsidePart.None)) != 0) bad.Add(part + " 没人插手，却说从外面改了 " + r.Outside);
                if (!r.SameQueue) bad.Add(part + " 界面排的次序和规则层那份不一样");
                if (r.EndDiff.Count > 0) bad.Add(part + " 播完那一眼和重画的不一样：" + r.EndDiff[0]);
                var now = new Dictionary<string, List<string>>();

                if (!redraw && r.Beats.Count > 0) foreach (string x in r.Beats[0].Shown["右栏底栏"]) PsSay(PsLog, "文|" + part + "|" + x.Replace('\n', ' '));
                foreach (BattleView.Beat t in r.Beats)
                {
                    foreach (string block in t.Diff.Select(d => d.Substring(0, d.IndexOf('|'))).Distinct())
                    {
                        List<string> at;
                        if (!now.TryGetValue(block, out at)) now[block] = at = new List<string>();
                        at.Add(t.At + (t.Late ? "完" : "刚"));
                    }
                    beats++;
                    string head = part + "|" + t.At + (t.Late ? "完" : "刚") + "|" + t.What;
                    PsSay(PsLog, "拍|" + head + "|" + t.Sum);
                    if (t.Diff.Count > 0) off++;
                    foreach (string d in t.Diff) PsSay(PsLog, "差|" + head + "|" + d);
                }
                foreach (string miss in PsKnown(part, now)) bad.Add(part + " " + miss);
                ProbeLog.Line("[照相] " + part + " 平均 " + r.Shot[0].ToString("0.000") + " 中位 " + r.Shot[1].ToString("0.000") + " 最慢 " + r.Shot[2].ToString("0.000") + "；挑一张最慢 " + r.PickMs.ToString("0.000") + " 毫秒");
                if (r.EndDiff.Count > 0) foreach (string d in r.EndDiff) PsSay(PsLog, "尾|" + part + "|" + d);
            }
            var seen = new HashSet<EventType>(b.Events.Skip(first).Select(e => e.Type));
            foreach (EventType m in s.Must) if (!seen.Contains(m)) bad.Add("没摆到 " + m + "，有的是 " + string.Join(" ", seen.Select(x => x.ToString())));
            string tail = beats + " 拍，画得和相不一样的 " + off + " 拍";
            return bad.Count == 0 ? "对：" + tail : "不对：" + string.Join("；", bad) + "；" + tail;
        }


        private static IEnumerable<string> PsKnown(string part, Dictionary<string, List<string>> now)
        {
            string head = part + "|";
            foreach (KeyValuePair<string, List<string>> k in now)
            {
                string want;
                PlayShowKnown.Rows.TryGetValue(head + k.Key, out want);
                string[] was = want == null ? new string[0] : want.Split(' ');
                string more = string.Join(" ", k.Value.Except(was)), less = string.Join(" ", was.Except(k.Value));
                if (more != "") yield return k.Key + " 名单外画错了：" + more;
                if (less != "") yield return k.Key + " 名单上的画对了：" + less;
            }
            foreach (KeyValuePair<string, string> k in PlayShowKnown.Rows)
                if (k.Key.StartsWith(head, StringComparison.Ordinal) && !now.ContainsKey(k.Key.Substring(head.Length))) yield return k.Key.Substring(head.Length) + " 名单上的画对了：" + k.Value;
        }


        private static partial class PlayShowScenes
        {
            private static readonly string[] Hall =
            {
                "###########",
                "#.........#",
                "#.........#",
                "#P...t..t.#",
                "#.........#",
                "#.........#",
                "###########"
            };


            private static readonly string[] Apart =
            {
                "###########",
                "#....t....#",
                "#.........#",
                "#.P.......#",
                "#.........#",
                "#....t....#",
                "###########"
            };

            private static readonly string[] Close =
            {
                "###########",
                "#.........#",
                "#.........#",
                "#P...tt...#",
                "#.........#",
                "#.........#",
                "###########"
            };

            private static PsScene Add(List<PsScene> all, string key, string name, string[] map, params EventType[] must)
            {
                var s = new PsScene { Key = key, Name = name, Map = map, Must = must };
                all.Add(s);
                return s;
            }


            private static Unit PsPut(Battle b, int i, Pos at, Func<int, Pos, Unit> make)
            {
                Unit old = Foe(b, i), nu = make(old.Id, at);
                nu.Mood = Mood.Hostile;
                b.Units[b.Units.IndexOf(old)] = nu;
                return nu;
            }


            private static HeldItem PsGun(Battle b, string mark, int cal, FireMode mode)
            {
                WeaponSpec w = Weapons.Gun("test_" + mark + cal, cal, 60, 60, 50, 60, 50, b.Cfg, 6, 0, 0, new GunTraits { ClassMark = mark, Mag = new MagInfo { Id = "test_mag", Tag = 30 }, Style = 40 });
                w.Mode = mode;
                w.TwoHanded = false;
                w.JamPermille = 0;
                return HeldItem.Of(w);
            }

            private static BattleAction End(Battle b) { return BattleAction.EndTurn(); }

            private static Unit Foe(Battle b, int i) { return b.Units.Where(u => !u.IsAlly).OrderBy(u => u.Id).ElementAt(i); }

            private static void Angry(Battle b)
            {
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Hostile;
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) PlanSure(b, u);
            }

            internal static List<PsScene> All()
            {
                var all = new List<PsScene>();

                var one = new PsScene { Key = "1", Name = "三连发打一个穿甲的", Map = Hall, Must = new[] { EventType.ShotHit, EventType.Damaged, EventType.ArmorHit } };
                one.Set = b =>
                {
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    Angry(b);
                    Unit t = Foe(b, 0);
                    t.Hp = t.MaxHp = 60;
                    t.Kit = ArmorKit.Of(new[] { ArmorDefs.New(ArmorDefs.Vest, b.Cfg) });
                    t.Kit.Pieces[0].Dur = 8;
                    return true;
                };
                one.Acts.Add(b => BattleAction.Shoot(GunHand(b), Foe(b, 0).Id));
                all.Add(one);

                var two = new PsScene { Key = "2", Name = "一枪打倒一个，旁边的没发现你", Map = Hall, Must = new[] { EventType.UnitDown } };
                two.Set = b =>
                {
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    foreach (Unit u in b.Units) if (!u.IsAlly) u.Mood = Mood.Unaware;
                    Foe(b, 0).Hp = 1;
                    return true;
                };
                two.Acts.Add(b => BattleAction.Shoot(GunHand(b), Foe(b, 0).Id));
                all.Add(two);

                var four = new PsScene { Key = "4", Name = "结束回合，两个人依次过来打", Map = Hall, Must = new[] { EventType.Moved, EventType.RoundStart } };
                four.Set = b => { Angry(b); b.Player.MaxHp = b.Player.Hp = 200; b.Player.AP = 1; b.Player.Stamina = 1; return true; };
                four.Acts.Add(End);
                four.Acts.Add(End);
                all.Add(four);

                PsScene walk = Add(all, "4b", "两个没发现你的人先后巡逻", Hall, EventType.Moved);
                walk.Set = b =>
                {
                    foreach (Unit u in b.Units) if (!u.IsAlly) { u.Mood = Mood.Unaware; u.Facing = Dir.Right; }
                    for (int i = 0; i < 2; i++)
                    {
                        Unit p = Foe(b, i);
                        int x = i == 0 ? 7 : 9;
                        p.Pos = new Pos(x, 1); p.Facing = Dir.Down;
                        p.Trait = Trait.Patrol; p.Patrol = new[] { new Pos(x, 1), new Pos(x, 5) }; p.PatrolIndex = 1;
                    }
                    b.Player.AP = 0;
                    return true;
                };
                walk.Acts.Add(End);
                walk.Acts.Add(End);

                PsScene lob = Add(all, "4c", "拿榴弹枪的人下回合要打榴弹，前面有人先动", Hall, EventType.Moved);
                lob.Set = b =>
                {
                    Angry(b);
                    b.Player.MaxHp = b.Player.Hp = 500;
                    Unit u = PsPut(b, 1, new Pos(9, 5), (id, p) => Enemies.CartelGunman(id, p, b.Cfg, new Rng(1)));
                    WeaponSpec w = Weapons.Gun("test_grenade_launcher", 40, 150, 50, 50, 100, 50, b.Cfg, 12);
                    w.HitPct = 25;
                    u.Gun = new HeldItem { Weapon = w, Loaded = w.Magazine };
                    ForceCard(b, u, CardKind.SteadyFire);
                    for (int i = 0; i < 4; i++) u.Cards.Pile.Add((int)CardKind.SteadyFire);
                    return true;
                };
                lob.After = i =>
                {
                    Battle b = Cur();
                    Unit u = b == null ? null : b.Units.FirstOrDefault(x => !x.IsAlly && !x.Down && x.Gun != null && x.Gun.Weapon.Caliber == 40);
                    if (u == null) return "没摆出来：拿榴弹枪的人不在了";
                    ShotPreview v = b.PreviewEnemyShot(u);
                    int cells = v.LandCells == null ? 0 : v.LandCells.Count, shown = BattleView.DevLandShown;

                    bool ok = i == 1 ? cells > 1 && shown == cells : cells == 1 && shown == 0;
                    if (ok) { if (i == 1) u.Gun.Weapon.HitPct = 75; return null; }
                    return "落点圈不对（画了 " + shown + " 格）：卡 " + u.Intent.Card + "，膛里 " + u.Gun.Loaded + " 发，命中 " + u.Gun.Weapon.HitPct
                         + "，人 " + u.Pos + " 瞄 " + v.Aim + "，预告榴弹 " + v.Grenade + " 打得到 " + v.Chance + "，落点 " + cells + " 格";
                };
                lob.Acts.Add(End);
                lob.Acts.Add(End);

                foreach (bool flash in new[] { false, true })
                {
                    ItemKind kind = flash ? ItemKind.Flashbang : ItemKind.Smoke;
                    var t = Add(all, flash ? "3b" : "3", flash ? "扔闪光弹，落点两个人，一个没发现你" : "扔烟雾弹，落点两个人，一个没发现你，烟散", Close, EventType.Thrown);
                    t.Set = b =>
                    {
                        b.Player.Items[(int)kind] = 1;
                        b.Player.MaxHp = b.Player.Hp = 200;
                        Foe(b, 0).Mood = Mood.Hostile;
                        PlanSure(b, Foe(b, 0));
                        return true;
                    };
                    t.Acts.Add(b => BattleAction.Throw(kind, new Pos(6, 3)));
                    for (int i = 0; i < (flash ? 1 : 3); i++) t.Acts.Add(End);
                }

                PsScene five = Add(all, "5", "敌人的霰弹枪轰你和你前面的掩体", new[]
                {
                    "###########",
                    "#........t#",
                    "#.........#",
                    "#.Ph..t...#",
                    "#.........#",
                    "#.........#",
                    "###########"
                }, EventType.ShotgunBlast);
                five.Set = b =>
                {
                    b.Player.MaxHp = b.Player.Hp = 5000;
                    b.Difficulty = RunDifficulty.Master;
                    Angry(b);
                    Unit u = PsPut(b, 1, new Pos(6, 3), (id, p) => Enemies.CartelGunman(id, p, b.Cfg, new Rng(1)));
                    EtGun(b, u, Db);
                    ForceCard(b, u, CardKind.ShotgunBreach);
                    return true;
                };
                five.Acts.Add(End);
                five.Acts.Add(End);

                PsScene own = Add(all, "5c", "你的霰弹枪一枪打到两个人", new[]
                {
                    "###########",
                    "#.........#",
                    "#....t....#",
                    "#..P......#",
                    "#....t....#",
                    "#.........#",
                    "###########"
                }, EventType.ShotgunBlast);
                own.Set = b =>
                {
                    if (!HoldGun(b, ShotgunId, "“壁垒”霰弹枪")) return false;
                    Angry(b);
                    Foe(b, 0).Pos = new Pos(5, 3);
                    Foe(b, 1).Pos = new Pos(6, 3);
                    foreach (Unit u in b.Units) if (!u.IsAlly) u.Hp = u.MaxHp = 80;
                    b.Player.AP = 9;
                    return true;
                };
                own.Acts.Add(b => BattleAction.Shoot(GunHand(b), Foe(b, 0).Id));

                PsScene shelf = Add(all, "5b", "推货架砸晕你", new[]
                {
                    "###########",
                    "#.......t.#",
                    "#.PFt.....#",
                    "#.........#",
                    "#.........#",
                    "###########"
                }, EventType.ShelfTipped);
                shelf.Set = b =>
                {
                    b.RoomRules = new[] { RoomRuleIds.ShelfTip };
                    if (b.Shelves.Count == 0) return Fail("没有货架");
                    b.Player.MaxHp = b.Player.Hp = 200;
                    Angry(b);
                    Unit u = Foe(b, 1);
                    ForceCard(b, u, CardKind.Pursue);
                    u.Intent = new Intent { Kind = IntentKind.TipShelf, Card = CardKind.ShelfTip, From = u.Pos, PlanAt = new Pos(3, 2), HasPlanAt = true, TargetId = b.Player.Id, Dest = u.Pos };
                    return true;
                };
                shelf.Acts.Add(End);

                PsScene six = Add(all, "6", "小偷走来夺你的枪", Hall, EventType.HardCard);
                six.Set = b =>
                {
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    b.Player.MaxHp = b.Player.Hp = 200;
                    b.Player.Pos = new Pos(3, 3);
                    b.Difficulty = RunDifficulty.Master;
                    ForceCard(b, Foe(b, 0), CardKind.ThiefDisarm);
                    ForceCard(b, Foe(b, 1), CardKind.Pursue);
                    return true;
                };
                six.Acts.Add(End);

                PsScene hurt = Add(all, "6b", "搬运工疼得扔下箱子跑", new[]
                {
                    "###########",
                    "#.....t...#",
                    "#.........#",
                    "#P...c....X",
                    "#.........#",
                    "#.........#",
                    "###########"
                });
                hurt.Set = b =>
                {
                    Angry(b);
                    Unit u = b.Units.First(x => Enemies.IsCarrier(x.Kind));
                    u.HurtByPlayer = true;
                    u.Pain = 95;
                    b.Player.MaxHp = b.Player.Hp = 200;
                    return true;
                };
                hurt.Acts.Add(End);
                hurt.Acts.Add(End);

                PsScene seven = Add(all, "7", "肉鼠吃同类，鼠洞出老鼠", null);
                seven.Room = "rat-boss-1";
                seven.Set = b =>
                {
                    if (b.Holes.Count == 0) return Fail("没有鼠洞");
                    b.Player.MaxHp = b.Player.Hp = 500;
                    Angry(b);
                    b.Holes[0].Pending = true;
                    return true;
                };
                for (int i = 0; i < 4; i++) seven.Acts.Add(End);

                PsScene eat = Add(all, "7b", "肉鼠咬你一口，下一回合吞食旁边的老鼠", null, EventType.EnemyHit);
                eat.Room = DevourRoom.Slug;
                eat.Set = b =>
                {
                    if (!DfExpertBattle(b)) return false;
                    Unit meat = At(b, 6, 2), rat = At(b, 2, 2);
                    if (meat == null || rat == null) return Fail("吞食房的布局变了");
                    b.Player.MaxHp = b.Player.Hp = 500;
                    rat.MoveCells = -10; rat.AttackHit = 0; rat.ChargeCells = 0;
                    meat.Mood = Mood.Hostile; rat.Mood = Mood.Hostile;
                    ForceCard(b, meat, CardKind.MeatRam);
                    return true;
                };
                eat.Acts.Add(End);
                eat.Acts.Add(End);

                PsScene eight = Add(all, "8", "账房：门的节奏、侧门进人、机器响", null);
                eight.Room = "cartel-boss-1";
                eight.Set = b => { b.Player.MaxHp = b.Player.Hp = 500; Angry(b); return true; };
                for (int i = 0; i < 4; i++) eight.Acts.Add(End);

                PsScene nine = Add(all, "9", "你流着血结束回合，晕着的敌人这回合醒", Hall, EventType.BleedTick);
                nine.Set = b =>
                {
                    Angry(b);
                    b.Player.MaxHp = b.Player.Hp = 200;
                    b.Player.States.Put(new BleedState(true, 2));
                    Foe(b, 0).StunTurns = 1;
                    return true;
                };
                nine.Acts.Add(End);
                nine.Acts.Add(End);

                PsScene ten = Add(all, "10", "六个莽夫一批冲过来", null, EventType.Moved, EventType.EnemyHit);
                ten.Room = "dev-gp-knife6";
                ten.Set = b =>
                {
                    b.Player.MaxHp = b.Player.Hp = 100000;
                    foreach (Unit u in b.Units) if (!u.IsAlly) { u.Mood = Mood.Hostile; u.Tier = -1; }
                    foreach (Unit u in b.Units) if (!u.IsAlly) PlanSure(b, u);
                    return true;
                };
                ten.Acts.Add(End);
                ten.Acts.Add(End);

                foreach (bool single in new[] { false, true })
                {
                    bool one1 = single;
                    PsScene two2 = Add(all, one1 ? "11b" : "11", one1 ? "左手冲锋枪、右手单发手枪，齐射两个人" : "两把冲锋枪齐射两个人", Apart, EventType.DualShot);
                    two2.Set = b =>
                    {
                        Angry(b);
                        b.Player.Hands[0] = PsGun(b, "smg", 10, FireMode.Burst);
                        b.Player.Hands[1] = one1 ? PsGun(b, "pistol", 10, FireMode.Single) : PsGun(b, "smg", 10, FireMode.Burst);
                        Foe(b, 0).Hp = Foe(b, 0).MaxHp = 80;
                        Foe(b, 1).Hp = Foe(b, 1).MaxHp = 80;
                        b.Player.AP = 9;
                        return true;
                    };
                    two2.Acts.Add(b => BattleAction.Volley(0, Foe(b, 0).Id, Foe(b, 1).Id));
                }

                PsScene twelve = Add(all, "12", "监视和还击摆着结束回合，有人撞上", Hall, EventType.Reacted);
                twelve.Set = b =>
                {
                    Angry(b);
                    b.Player.MaxHp = b.Player.Hp = 200;
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    b.Player.Watching = true; b.Player.WatchHand = GunHand(b);
                    b.Player.AP = 0;
                    Foe(b, 0).Hp = Foe(b, 0).MaxHp = 10;
                    Foe(b, 1).Hp = Foe(b, 1).MaxHp = 200;
                    return true;
                };
                twelve.Acts.Add(End);

                PsScene wire = Add(all, "13", "剪报警器的线，开门", new[]
                {
                    "###########",
                    "#....#....#",
                    "#....#....#",
                    "#.P..D..t.#",
                    "#....#....#",
                    "#....#....#",
                    "###########"
                }, EventType.AlarmCut);
                wire.Alarm = new Pos(2, 2);
                wire.Set = b =>
                {
                    b.HasWireCutter = true;
                    b.Player.AP = 9;
                    return b.Alarm != null && GtPutNear(b, b.Alarm.Cell) || Fail("没装上报警器");
                };
                wire.Acts.Add(b => BattleAction.CutAlarm());
                wire.Acts.Add(b => BattleAction.Move(new Pos(4, 3)));
                wire.Acts.Add(b => BattleAction.OpenDoor(b.Doors[0].Id));

                PsScene swipe = Add(all, "14", "上层区刷开隔间：落闸、来追兵，记录在播放中写", null, EventType.CardSwiped);
                swipe.Enter = PsUpperMed;
                swipe.Set = b =>
                {
                    Door door = b.Doors.FirstOrDefault(d => d.CardDept == 2);
                    if (door == null) return Fail("房里没有医疗部门的卡门");
                    string why;
                    if (RunSession.DevSpawnInPocket(KeyCards.Ids[2], out why) == null) return Fail("医疗卡生成不了：" + why);
                    if (b.Player.Keys[2] < 1) b.Player.Keys[2] = 1;
                    b.Player.AP = 9;
                    return GtPutNear(b, door.Pos) || Fail("门旁边没有空格");
                };
                swipe.Acts.Add(b => BattleAction.Swipe(b.Doors.First(d => d.CardDept == 2).Id, 2));

                foreach (bool kill in new[] { true, false })
                {
                    bool k = kill;
                    PsScene sit = Add(all, k ? "15" : "15b", "枪打投降坐着的人" + (k ? "，打死" : "，没打死"), Hall, k ? EventType.UnitDown : EventType.Damaged);
                    sit.Set = b =>
                    {
                        if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                        Unit t = Foe(b, 0);
                        t.Surrendered = true; t.Down = true; t.Body = BodyState.Fled; t.Mood = Mood.Pacified; t.Intent = new Intent();
                        t.MaxHp = 999; t.Hp = k ? 1 : 999;
                        return true;
                    };
                    sit.Acts.Add(b => BattleAction.Shoot(GunHand(b), Foe(b, 0).Id));
                }

                PsScene hush = Add(all, "15e", "消音连发打倒投降坐着的人，后面还有一发落空", Hall, EventType.UnitDown);
                hush.Set = b =>
                {
                    b.Player.Hands[0] = PsGun(b, "smg", 10, FireMode.Burst);
                    b.Player.Hands[0].Weapon.Suppressed = 2;
                    b.Player.Hands[1] = null;
                    b.Player.AP = 9;
                    Unit t = Foe(b, 0);
                    t.Surrendered = true; t.Down = true; t.Body = BodyState.Fled; t.Mood = Mood.Pacified; t.Intent = new Intent();
                    t.MaxHp = 999; t.Hp = 170;
                    return true;
                };
                hush.Acts.Add(b => BattleAction.Shoot(0, Foe(b, 0).Id));

                int knife = 0;
                PsScene stab = Add(all, "15d", "刀打死投降坐着的人，后面没有别的事", Hall, EventType.UnitDown);
                stab.Set = b =>
                {
                    string left, right;
                    knife = 0;
                    if (!RunSession.DevHoldMelee("combat_knife", 0, out left))
                    {
                        knife = 1;
                        bool ok = RunSession.DevHoldMelee("combat_knife", 1, out right);
                        ProbeLog.Line("[播放对相] 匕首放不进左手：" + left + (ok ? "；放进右手了" : "；右手也不行：" + right));
                        if (!ok) return false;
                    }
                    Unit t = Foe(b, 0);
                    t.Pos = new Pos(b.Player.Pos.X + 1, b.Player.Pos.Y);
                    t.Surrendered = true; t.Down = true; t.Body = BodyState.Fled; t.Mood = Mood.Pacified; t.Intent = new Intent();
                    t.Hp = 1;
                    return true;
                };
                stab.Acts.Add(b => BattleAction.Melee(knife, Foe(b, 0).Id));


                var filler = new List<GameItem>();
                bool fell = false;
                Func<Battle, bool> stuff = b =>
                {
                    GameBridge.ConsumeCasings(GameBridge.CountCasings());
                    RunSession.SyncCasings();
                    filler.Clear();
                    fell = false;
                    b.Player.AP = 9;
                    for (int i = 0; i < 200; i++)
                    {
                        GameItem it = ModHelper.SpawnItem("energy_credit");
                        if (it == null) return false;
                        if (!GameBridge.DevIntoPack(it) && !GameBridge.DevIntoPocket(it)) { it.Destroy(); break; }
                        filler.Add(it);
                    }
                    Foe(b, 0).MaxHp = Foe(b, 0).Hp = 999;
                    return true;
                };
                int left = 0;
                Func<int, string> landed = i =>
                {
                    if (i == left) { foreach (GameItem it in filler) it.Destroy(); filler.Clear(); }
                    if (fell) return null;
                    Predicate<string> said = l => Enumerable.Range(1, 60).Any(n => l == Loc.T("nightrun.log.casing_ground", n));
                    if (BattleView.DevLogEarly.Exists(said)) return "还没演，记录里已经写了弹壳落在地面";
                    int at = BattleView.DevLogEnd.FindIndex(said);
                    if (at < 0) return i < left ? null : "没摆出来：枪都打完了，记录里没有弹壳落在地面";
                    fell = true;
                    return at == BattleView.DevLogEnd.Count - 1 ? null : "弹壳落在地面后面还有这一枪的记录：" + BattleView.DevLogEnd[at + 1];
                };
                PsScene brass = Add(all, "18", "背包口袋塞满了开三枪连发，弹壳落在地面", Hall, EventType.ShotHit);
                brass.Set = b => { left = 3; return HoldGun(b, SmgId, "“和平使者”冲锋枪") && stuff(b); };
                brass.After = landed;
                for (int i = 0; i < 3; i++) brass.Acts.Add(b => BattleAction.Shoot(GunHand(b), Foe(b, 0).Id));


                PsScene later = Add(all, "18b", "连发把人打得萌生退意再打死，弹壳落在地面", Hall, EventType.UnitDown, EventType.FleeShuffled);
                later.Set = b =>
                {
                    left = 2;
                    if (!stuff(b)) return false;
                    b.Player.Hands[0] = PsGun(b, "smg", 10, FireMode.Burst);
                    b.Player.Hands[1] = null;
                    Foe(b, 1).Pos = new Pos(8, 1);
                    return true;
                };
                later.After = landed;
                later.Acts.Add(b => BattleAction.Shoot(0, Foe(b, 0).Id));
                later.Acts.Add(b =>
                {
                    b.Player.AP = 9;
                    Foe(b, 0).MaxHp = Foe(b, 0).Hp = 170;
                    return BattleAction.Shoot(0, Foe(b, 0).Id);
                });

                PsScene onto = Add(all, "15c", "有人走来站到投降坐着的人那格", Hall, EventType.Moved);
                onto.Set = b =>
                {
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    Unit t = Foe(b, 1);
                    t.Pos = new Pos(2, 3);
                    t.Surrendered = true; t.Down = true; t.Body = BodyState.Fled; t.Mood = Mood.Pacified; t.Intent = new Intent();
                    b.Player.MaxHp = b.Player.Hp = 200;
                    Foe(b, 0).Mood = Mood.Hostile;
                    PlanSure(b, Foe(b, 0));
                    return true;
                };
                onto.Acts.Add(End);

                PsScene turn = Add(all, "16", "敌人回合最后一件是有人翻脸，紧跟新回合", Hall, EventType.TurnedHostile, EventType.RoundStart);
                turn.Set = b =>
                {
                    foreach (Unit u in b.Units) if (!u.IsAlly) { u.Mood = Mood.Unaware; u.Facing = Dir.Right; u.HasNextFacing = true; u.NextFacing = Dir.Left; }
                    b.Player.AP = 0;
                    return true;
                };
                turn.Acts.Add(End);

                PsScene still = Add(all, "17", "不播动画的：瞄准、换档、换弹", Hall);
                still.Set = b =>
                {
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    Angry(b);
                    b.Player.AP = 9;
                    HeldItem gun = b.Player.Hands[GunHand(b)];
                    gun.Loaded = 3;
                    b.Player.Ammo[AmmoKeys.Key(gun.Weapon.Caliber, gun.Rounds)] = 60;
                    return true;
                };
                still.Acts.Add(b => BattleAction.Aim(GunHand(b)));
                still.Acts.Add(b => BattleAction.SwitchMode(GunHand(b)));
                still.Acts.Add(b => BattleAction.Reload(GunHand(b)));

                PsScene no = Add(all, "17b", "被拒的射击", Hall);
                no.Refused = true;
                no.Set = b =>
                {
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                    b.Player.AP = 0;
                    return true;
                };
                no.Acts.Add(b => BattleAction.Shoot(GunHand(b), Foe(b, 0).Id));


                PsScene drag = Add(all, "17c", "两个人依次过来打，播到一半手上的枪没了", Hall, EventType.Moved);
                drag.MidAt = 2;
                drag.Mid = () => { Battle b = Cur(); b.Player.Hands[GunHand(b)] = null; BattleView.DevRedraw(); };
                PsScene shut = Add(all, "17d", "两个人依次过来打，播到一半关窗再开", Hall, EventType.Moved);
                shut.MidAt = 2;
                shut.Mid = () => { RunSession.ReopenWindow(); };
                PsScene gone = Add(all, "17e", "两个人依次过来打，播到一半真关窗", Hall, EventType.Moved);
                gone.MidAt = 2;
                gone.Closes = true;
                gone.Mid = BattleView.Close;
                foreach (PsScene m in new[] { drag, shut, gone })
                {
                    m.Set = b =>
                    {
                        if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                        Angry(b);
                        b.Player.MaxHp = b.Player.Hp = 200;
                        return true;
                    };
                    m.Acts.Add(End);
                }
                AddOutside(all);
                all.Remove(swipe); all.Add(swipe); all.Remove(gone); all.Add(gone);
                return all;
            }
        }
    }
}
#endif
