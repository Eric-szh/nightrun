#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NightRun.Rules;
using TMPro;

namespace NightRun
{











    internal static partial class DevInspect
    {
        private const int QuoteRoomsPerGroup = 10;
        private const int QuoteCells = 20;
        private const int QuoteFoes = 6;
        private const int QuoteWalks = 5;
        private const int QuoteTries = 6;
        private const ulong QuoteSeed0 = 1080000UL;

        private static readonly Regex QNum = new Regex(@"\d+(?:[.,]\d+)?");
        private static readonly Regex QTag = new Regex("<[^>]*>");


        private static readonly HashSet<string> _qCovered = new HashSet<string>();
        private static readonly List<string> _qErr = new List<string>();
        private static int _qBoxes, _qNums, _qStray, _qHurtRuns, _qNoTruth, _qGroup;
        private static string _qRoom = "";
        private static ulong _qSeed;
        private static string _qWhere = "";
        private static string _qGun = SmgId;

        private static readonly string[] QKind = { "", "字和登记不一样", "登记和真做不一样", "画了数字没登记", "表外登记", "该有没对过" };



        private static void AddQuotesSteps(int group)
        {
            _steps.Add(new Step
            {
                Slug = "quotes" + group + "-start", Name = "界面对拍第 " + group + " 组：清空这一组的计数", Shot = false,
                Stage = () => { _qGroup = group; _qCovered.Clear(); Shown._on = false; return true; }
            });
            List<KeyValuePair<LayoutEntry, ulong>> rooms = QuoteRooms();
            int from = (group - 1) * QuoteRoomsPerGroup, to = group * QuoteRoomsPerGroup - (group == 4 ? 1 : 0);
            for (int i = from; i < to && i < rooms.Count; i++) AddQuoteRoom(rooms[i].Key, rooms[i].Value, i);
            if (group == 4) AddQuoteRealSteps();
            _steps.Add(new Step
            {
                Slug = "quotes" + group + "-cover", Name = "界面对拍第 " + group + " 组：该出现的项对到了没有", Shot = false, Look = "只看自动核对",
                Stage = () => true,
                Check = () => QuoteCover(group)
            });
        }


        private static List<KeyValuePair<LayoutEntry, ulong>> QuoteRooms()
        {
            List<LayoutEntry> all = LayoutCatalog.All();
            List<string> sites = all.Select(e => e.Site).Distinct().OrderBy(s => s, StringComparer.Ordinal).ToList();
            var list = new List<KeyValuePair<LayoutEntry, ulong>>();
            for (int i = 0; i < 4 * QuoteRoomsPerGroup && sites.Count > 0; i++)
            {
                string site = sites[i % sites.Count];
                List<LayoutEntry> here = all.Where(e => e.Site == site).ToList();
                LayoutEntry e0 = here[(i / sites.Count * 7 + i) % here.Count];
                list.Add(new KeyValuePair<LayoutEntry, ulong>(e0, QuoteSeed0 + (ulong)i));
            }
            return list;
        }

        private static void AddQuoteRoom(LayoutEntry e, ulong seed, int i)
        {
            string gun = i % 2 == 0 ? SmgId : RevolverId;
            ExpEnter(e.Slug, "看板 1080 界面对拍", seed);
            string tag = "quotes-" + i + "-";
            _steps.Add(QStep(tag + "drop", e, seed, "人都转为敌对、定好意图，拿" + (gun == SmgId ? "冲锋枪" : "左轮") + "，指 " + QuoteCells + " 个落点", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return false;
                _qGun = gun;
                if (!HoldGun(b, gun, gun == SmgId ? "“和平使者”冲锋枪" : "左轮")) return false;
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Hostile;
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) PlanSure(b, u);
                BattleView.DevReset();
                BattleView.DevSelectHand(1);
                return true;
            }, () => QuoteDrops(Cur(), QuoteCells)));
            _steps.Add(QStep(tag + "gun", e, seed, "用枪点每个敌人，看命中牌子（收起的样子）", () => Cur() != null && Ready(Cur()), () => QuoteFoesOnce(Cur(), 1, "枪")));
            _steps.Add(QStep(tag + "lowap", e, seed, "行动点只够走一步：落点框写'到这里不够打'、牌子写'需要 N'", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return false;
                b.Player.AP = Math.Max(1, b.MoveCost());
                BattleView.DevReset();
                return true;
            }, () =>
            {
                string a = QuoteDrops(Cur(), QuoteCells / 2), c = QuoteFoesOnce(Cur(), 1, "枪（点数不够）");
                if (Cur() != null) Cur().Player.AP = Cur().Cfg.ActionPoints;
                return Join2(a, c);
            }));
            _steps.Add(QStep(tag + "blade", e, seed, "左手拿战斗刀：先点离得远的人（冲锋牌子），再贴到一个人旁边点他（近战牌子）", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return false;


                if (TwoHands.Of(b.Player.Hands[1]) && !HoldGun(b, RevolverId, "左轮")) return false;
                string why;
                if (!RunSession.DevHoldMelee("combat_knife", 0, out why)) return Fail("刀拿不到左手：" + why);
                BattleView.DevReset();
                BattleView.DevSelectHand(0);
                return true;
            }, () => QuoteBlade(Cur())));
            _steps.Add(QStep(tag + "skills", e, seed, "技能菜单每一行、换弹按钮的讲解", () => Cur() != null && Ready(Cur()), () => QuoteButtons(Cur())));
        }

        private static Step QStep(string slug, LayoutEntry e, ulong seed, string name, Func<bool> stage, Func<string> check)
        {
            return new Step
            {
                Slug = slug, Name = e.Name + "：" + name, Shot = false, Look = "只看自动核对",
                Stage = () => { _qRoom = e.Name + "（" + e.Slug + "）"; _qSeed = seed; Shown._on = false; return stage(); },
                Check = () =>
                {
                    _qErr.Clear(); _qBoxes = _qNums = _qStray = _qHurtRuns = _qNoTruth = 0;
                    BattleView.DevFold = true;
                    Shown._on = true;
                    string note;
                    try { note = check(); }
                    finally { Shown._on = false; Shown.Reset(); BattleView.DevFold = false; BattleView.DevReset(); }
                    return QVerdict(note);
                }
            };
        }

        private static string Join2(string a, string b) { return a + "；" + b; }



        private static readonly List<Shown.Box> _qSaved = new List<Shown.Box>();
        private static int _qAp0;
        private static string _qDid = "";
        private static GameItem _qGear, _qCell;

        private static Func<string> _qAfter;






        private static void AddQuoteRealSteps()
        {
            var e = new LayoutEntry { Name = "测试大房间", Slug = BigRoomSlug };
            ExpEnter(BigRoomSlug, "看板 1080 界面对拍：真做", FeelSeed);
            _steps.Add(QReal("quotes4-cell", "左手拿电击枪、拔掉电池，看换弹讲解；再把一块能量电池拖进电池槽", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return Fail("房间没进来");
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) u.Mood = Mood.Hostile;
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) PlanSure(b, u);
                string why;
                if (!RunSession.DevHoldMelee("stun_gun", 0, out why)) return Fail("电击枪拿不到左手：" + why);
                _qGear = GearWindow.ItemIn(0);
                if (_qGear == null || _qGear.identifier != "stun_gun") return Fail("装备窗口左手格里不是电击枪");
                GameItem had = GameBridge.CellIn(_qGear);
                if (had != null) GameBridge.DevToGround(had);
                BattleView.DevRedraw();
                _qCell = WSpawn("energy_credit");
                if (_qCell == null) return Fail("电池放不到地面上");
                BattleView.DevSelectHand(0);
                b.Player.AP = b.Cfg.ActionPoints;
                QSave(() => BattleView.DevQuoteReload(0));
                _qAp0 = b.Player.AP;
                GraphUtils.TryAcceptAll(_qGear, _qCell, -1);
                BattleView.DevRedraw();
                _qDid = "电池插进去了 " + (GameBridge.CellIn(_qGear) == _qCell);
                return true;
            }, "cellin"));
            _steps.Add(QStep("quotes4-zap", e, FeelSeed, "电击枪：挪到离一个人两格，点每个人（电击牌子）", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return false;
                Unit u = QFoes(b).FirstOrDefault();
                if (u == null) return Fail("房里没有敌人");
                Pos at;
                if (!QNear(b, u, 2, out at)) return Fail("找不到离他两格的空格");
                b.Player.Pos = at;
                BattleView.DevReset();
                return true;
            }, () => QuoteFoesOnce(Cur(), 0, "电击枪")));
            _steps.Add(QReal("quotes4-equip", "装备窗口把战斗刀放进左手（真换装备，提示行写几点）", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return Fail("房间没了");
                Shown.Kept.Clear();
                _qAp0 = b.Player.AP;
                Shown._on = true;
                string why;
                bool ok = RunSession.DevHoldMelee("combat_knife", 0, out why, false);
                Shown._on = false;
                _qSaved.Clear();
                _qSaved.AddRange(Shown.Kept);
                Shown.Kept.Clear();
                _qDid = ok ? "换上了战斗刀" : "没换上：" + why;
                return ok || Fail("刀拿不到左手：" + why);
            }, "equip"));
            _steps.Add(QStep("quotes4-blade", e, FeelSeed, "左手战斗刀：冲锋牌子、近战牌子", () => { BattleView.DevSelectHand(0); BattleView.DevReset(); return Cur() != null && Ready(Cur()); }, () => QuoteBlade(Cur())));
            _steps.Add(QStep("quotes4-gun", e, FeelSeed, "右手冲锋枪：落点、点人", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return false;
                if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;
                BattleView.DevReset();
                BattleView.DevSelectHand(1);
                return true;
            }, () => Join2(QuoteDrops(Cur(), QuoteCells), QuoteFoesOnce(Cur(), 1, "枪"))));
            _steps.Add(QStep("quotes4-skills", e, FeelSeed, "体力掉到一半：调息讲解写几点；每个技能行、换弹按钮", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return false;
                b.Player.Stamina = Math.Max(0, b.Player.Stamina / 2);
                BattleView.DevReset();
                return true;
            }, () => QuoteButtons(Cur())));
            QItem("quotes4-eat", "li_eat_snackbar", ActionType.Eat, "零食");
            QItem("quotes4-drink", "bottled_water", ActionType.Drink, "灌满优质水的瓶装水");
            QItem("quotes4-ingest", "nudka", ActionType.Ingest, "伏特加");

            QItem("quotes4-vest-bandage", "bandage_item", ActionType.UseItem, "基础绷带（穿着急救背心）", QWearAidVest);
        }


        private static string QWearAidVest(Battle b)
        {
            var ps = new List<ArmorPiece>(b.Player.Kit != null ? b.Player.Kit.CopyPieces() : new ArmorPiece[0]);
            ps.Add(new ArmorPiece { Id = Abilities.FirstAidVestId, Dur = 5, Max = 5 });
            b.Player.Kit = ArmorKit.Of(ps.ToArray());
            b.Player.Hp = Math.Max(1, b.Player.Hp - 10);
            if (!b.FirstAidFree(b.Player)) return "穿上背心了，这一下却不免费";
            int ap0 = b.Player.AP;
            _qAfter = () => { Battle k = Cur(); return k != null && k.Player.AP != ap0 ? "穿着急救背心包扎却花了 " + (ap0 - k.Player.AP) + " 点" : null; };
            return null;
        }


        private static void QItem(string slug, string id, ActionType type, string what, Func<Battle, string> prep = null)
        {
            _steps.Add(QReal(slug, "地上放一件" + what + "，看提示，再双击用掉", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return Fail("房间没了");
                GameItem it = WSpawn(id);
                if (it == null) return Fail(what + "放不到地面上");
                if (id == "bottled_water") WaterHelper.FillWithHighQualityWater(it);
                RunSession.DevRegister(it);
                if (prep != null) { string bad = prep(b); if (bad != null) return Fail(bad); }


                bool food = type == ActionType.Eat, water = type == ActionType.Drink;
                if ((food || water) && b.Player.Needs == null) b.Player.Needs = NightRun.Rules.Needs.Start(b.Cfg);
                int fed0 = b.Player.Needs != null ? b.Player.Needs.Fed : 0, water0 = b.Player.Needs != null ? b.Player.Needs.Water : 0;
                if (food || water)
                    _qAfter = () =>
                    {
                        Battle k = Cur();
                        NightRun.Rules.Needs n = k != null ? k.Player.Needs : null;
                        if (n == null) return "饱食水分没开着";
                        if (food && n.Fed <= fed0) return "双击了却没吃上（饱食 " + fed0 + " → " + n.Fed + "）";
                        if (water && n.Water <= water0) return "双击了却没喝上（水分 " + water0 + " → " + n.Water + "）";
                        return null;
                    };
                int me = b.Player.Id;
                QSave(() =>
                {
                    Shown.Open("item " + id, new BattleAction { Type = type, ActorId = me });
                    GameBridge.DevTooltipText(it);
                    return true;
                });
                _qAp0 = b.Player.AP;
                string why;
                bool ok = RunSession.DevUseThis(it, out why);
                _qDid = ok ? "双击用了" + what : "没用成：" + why;
                return ok || Fail(_qDid);
            }, "item " + id));
        }


        private static void QSave(Func<bool> f)
        {
            Shown.Reset();
            Shown._on = true;
            try { f(); }
            finally { Shown._on = false; }
            _qSaved.Clear();
            _qSaved.AddRange(Shown.Boxes);
            Shown.Reset();
        }


        private static Step QReal(string slug, string name, Func<bool> stage, string box)
        {
            return new Step
            {
                Slug = slug, Name = "测试大房间：" + name, Shot = false, Look = "只看自动核对",
                Stage = () => { _qRoom = "测试大房间（" + BigRoomSlug + "）"; _qSeed = FeelSeed; _qWhere = name; _qSaved.Clear(); _qDid = ""; _qAfter = null; return stage(); },
                Check = () =>
                {
                    _qErr.Clear(); _qBoxes = _qNums = _qStray = _qHurtRuns = _qNoTruth = 0;
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int spent = _qAp0 - b.Player.AP;
                    bool any = _qSaved.Any(x => x.Name == box && x.Puts.Any(g => g.Item == ShownItem.Ap));
                    QJudge(b, x => x.Name == box ? (int?)spent : null, _qSaved);
                    string v = QVerdict(_qDid + "，真局里少了 " + spent + " 点");
                    if (!any) return "不对：" + box + " 框里没登记点数（提示没走 Shown）；" + v;
                    string miss = _qAfter != null ? _qAfter() : null;
                    if (miss != null) return "不对：" + miss + "；" + v;
                    return v;
                }
            };
        }


        private static bool QNear(Battle b, Unit u, int d, out Pos at)
        {
            int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
            foreach (int[] v in dirs)
            {
                at = new Pos(u.Pos.X + v[0] * d, u.Pos.Y + v[1] * d);
                if (b.Grid.InBounds(at) && b.Grid.Walkable(at) && b.UnitAt(at) == null) return true;
            }
            at = default(Pos);
            return false;
        }




        private static string QuoteDrops(Battle b, int n)
        {
            if (b == null) return "没有战斗";
            List<Pos> cells = b.ReachableCells(b.MoveReachNow).Where(c => b.UnitAt(c) == null).ToList();
            int step = Math.Max(1, cells.Count / Math.Max(1, n)), done = 0;
            for (int i = 0; i < cells.Count && done < n; i += step, done++)
            {
                BattleView.DevReset();
                Shown.Reset();
                _qWhere = "指着落点 " + cells[i];
                BattleView.DevHover(cells[i].X, cells[i].Y);
                QJudge(b, null);
            }
            return "落点 " + done + " 个（走得到 " + cells.Count + " 格）";
        }


        private static string QuoteFoesOnce(Battle b, int hand, string what)
        {
            if (b == null) return "没有战斗";
            BattleView.DevSelectHand(hand);
            int n = 0;
            foreach (Unit u in QFoes(b).Take(QuoteFoes))
            {
                BattleView.DevReset();
                Shown.Reset();
                _qWhere = what + "点了 " + QName(b, u) + " " + u.Pos;
                BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                QJudge(b, null);
                n++;
            }
            BattleView.DevReset();
            return what + "点了 " + n + " 人";
        }

        private static List<Unit> QFoes(Battle b)
        {
            return b.Units.Where(u => !u.IsAlly && !u.Down && u != b.Player && (u.Mood == Mood.Hostile || u.Pest)).OrderBy(u => u.Id).ToList();
        }

        private static string QName(Battle b, Unit u) { return u.Id + " 号"; }


        private static string QuoteBlade(Battle b)
        {
            if (b == null) return "没有战斗";
            BattleView.DevSelectHand(0);
            int charge = 0, melee = 0;
            foreach (Unit u in QFoes(b).Where(u => !b.Grid.Adjacent(b.Player.Pos, u.Pos)).Take(3))
            {
                BattleView.DevReset();
                Shown.Reset();
                _qWhere = "刀点了 " + QName(b, u) + " " + u.Pos + "（冲锋）";
                BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                QJudge(b, null);
                charge++;
            }
            foreach (Unit u in QFoes(b))
            {
                Pos at = default(Pos);
                bool found = false;
                for (int dx = -1; dx <= 1 && !found; dx++)
                    for (int dy = -1; dy <= 1 && !found; dy++)
                    {
                        var c = new Pos(u.Pos.X + dx, u.Pos.Y + dy);
                        if ((dx != 0 || dy != 0) && b.Grid.Walkable(c) && b.UnitAt(c) == null && b.Grid.Adjacent(c, u.Pos)) { at = c; found = true; }
                    }
                if (!found) continue;
                b.Player.Pos = at;
                b.Player.AP = b.Cfg.ActionPoints;
                BattleView.DevReset();
                Shown.Reset();
                _qWhere = "你挪到 " + at + "，刀点了 " + QName(b, u) + " " + u.Pos + "（近战）";
                BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                QJudge(b, null);
                melee++;
                break;
            }
            BattleView.DevReset();
            return "冲锋牌子 " + charge + " 个，近战牌子 " + melee + " 个";
        }


        private static string QuoteButtons(Battle b)
        {
            if (b == null) return "没有战斗";
            int rows = 0, tips = 0;
            for (int h = 0; h < 2; h++)
            {
                BattleView.DevSelectHand(h);
                BattleView.DevReset();
                Shown.Reset();
                _qWhere = "技能菜单（用" + (h == 0 ? "左" : "右") + "手）";
                rows += BattleView.DevQuoteSkills();
                QJudge(b, null);
                HeldItem held = b.Player.Hands[h];
                if (held != null && held.Weapon != null && held.Weapon.IsGun && held.Loaded >= held.Cap && held.Loaded > 0) held.Loaded--;


                if (held != null && held.Weapon != null && held.Weapon.IsGun && !held.Weapon.EatsCells && !held.Jammed)
                {
                    int key = AmmoKeys.Key(held.Weapon.Caliber, held.Rounds), have;
                    b.Player.Ammo.TryGetValue(key, out have);
                    if (have <= 0) b.Player.Ammo[key] = Math.Max(1, held.Weapon.Magazine);
                }
                Shown.Reset();
                _qWhere = (h == 0 ? "左" : "右") + "手换弹按钮的讲解";
                if (BattleView.DevQuoteReload(h)) { tips++; QJudge(b, null); }
            }
            return "技能讲解 " + rows + " 行，换弹讲解 " + tips + " 个";
        }




        private static void QJudge(Battle b, Func<Shown.Box, int?> liveAp, List<Shown.Box> boxes = null)
        {
            foreach (Shown.Box x in (boxes ?? Shown.Boxes).ToList()) QBox(b, x, liveAp);
        }

        private static void QBox(Battle b, Shown.Box x, Func<Shown.Box, int?> liveAp)
        {
            string raw = QText(x);

            if (!x.HasAct && raw.Trim() == "") { _qStray += x.Puts.Count; return; }
            _qBoxes++;
            string ctx = _qRoom + "，种子 " + _qSeed + "，" + _qWhere + "，" + x.Name + (x.HasAct ? "（" + QAct(b, x.Act) + "）" : "");
            string text = raw;

            foreach (string n in Shown.Names.OrderByDescending(n => n.Length)) if (n.Any(char.IsLetter)) text = text.Replace(n, " ");
            List<string> nums = QNum.Matches(text).Cast<Match>().Select(m => m.Value.Replace(',', '.')).ToList();
            _qNums += nums.Count;


            var seen = new List<Shown.Arg>();
            foreach (Shown.Arg g in x.Puts)
            {
                if (g.Text == "") { seen.Add(g); continue; }
                string want = g.ToString().TrimStart('-', '+', '−');
                int at = nums.IndexOf(want);
                if (at < 0) { QErr(1, ctx, QArg(g) + " 在字里找不到", raw); continue; }
                nums.RemoveAt(at);
                seen.Add(g);
            }
            foreach (Shown.Slot s in x.Slots)
            {
                int reg = s.Items.Count(v => v.HasValue);
                if (reg < 2) continue;
                ShownItem?[] want;
                if (!Shown.Slots.TryGetValue(s.Key, out want)) { QErr(1, ctx, s.Key + " 一句里有 " + reg + " 个登记的数，对位表 Shown.Slots 没写这一句每个空该放什么", raw); continue; }
                bool same = want.Length == s.Items.Length;
                for (int i = 0; same && i < want.Length; i++) same = want[i] == s.Items[i];
                if (!same) QErr(1, ctx, s.Key + " 的空填的是 [" + QSlots(s.Items) + "]，该是 [" + QSlots(want) + "]", raw);
            }

            foreach (string n in nums) QErr(3, ctx, "画了 " + n + " 没登记", raw);
            if (!x.HasAct) return;


            ActionType type = x.Act.Type;
            ShownItem[] shows, also;
            QuoteRows.Shows.TryGetValue(type, out shows);
            QuoteRows.Also.TryGetValue(type, out also);
            foreach (Shown.Arg g in x.Puts)
                if (g.Item != ShownItem.Rule && g.Item != ShownItem.Why && (shows == null || !shows.Contains(g.Item)) && (also == null || !also.Contains(g.Item)))
                    QErr(4, ctx, QArg(g) + "：QuoteRows 里 " + type + " 这一行没有这一项", raw);


            var t = new QTruth(b, x, raw, liveAp);
            foreach (Shown.Arg g in seen)
            {
                string real;
                bool? ok = t.Check(g, out real);
                if (ok == false) QErr(2, ctx, QArg(g) + "，真做：" + real, raw);
                else if (ok == true || QTextOnly(g)) _qCovered.Add(type + " " + g.Item);
                else _qNoTruth++;
            }
            if (type == ActionType.Move) t.MoveExtra(ctx);
        }


        private static bool QTextOnly(Shown.Arg g)
        {
            return g.Item == ShownItem.Shots || g.Item == ShownItem.Durability || g.Item == ShownItem.Rule || g.Item == ShownItem.Count || g.Item == ShownItem.HitRow || g.Item == ShownItem.Why;
        }

        private static string QText(Shown.Box x)
        {
            var sb = new StringBuilder();
            foreach (TMP_Text t in x.Texts) if (t != null && t.gameObject.activeInHierarchy) sb.Append(t.text).Append(" / ");
            foreach (string s in x.Plain) sb.Append(s).Append(" / ");
            return Regex.Replace(QTag.Replace(sb.ToString(), ""), "[\u0001-\u0003\t\r\n]", " ");
        }

        private static string QArg(Shown.Arg g)
        {
            return g.Item + " " + g.ToString() + (string.IsNullOrEmpty(g.Tag) ? "" : "（" + g.Tag + "）") + (g.On >= 0 ? " 对 " + g.On + " 号" : "");
        }

        private static string QSlots(ShownItem?[] s) { return string.Join("、", s.Select(v => v.HasValue ? v.Value.ToString() : "空").ToArray()); }

        private static string QAct(Battle b, BattleAction a)
        {
            string s = a.Type.ToString();
            if (a.TargetId > 0 || a.Type == ActionType.Shoot || a.Type == ActionType.Melee || a.Type == ActionType.Zap || a.Type == ActionType.Charge) s += " 打 " + a.TargetId + " 号";
            if (a.Type == ActionType.Move || a.Type == ActionType.Charge) s += " 到 " + a.Cell;
            if (a.Hand >= 0) s += " 用" + (a.Hand == 0 ? "左" : "右") + "手";
            return s;
        }

        private static void QErr(int kind, string ctx, string what, string raw)
        {
            string line = QKind[kind] + "｜" + ctx + "｜" + what + "｜屏幕上：" + QFlat(raw, 220);
            _qErr.Add(line);
            ProbeLog.Line("[quotes] " + line);
        }

        private static string QFlat(string s, int max)
        {
            s = Regex.Replace(s ?? "", @"\s+", " ").Trim();
            return s.Length > max ? s.Substring(0, max) + "…" : s;
        }

        private static string QVerdict(string note)
        {
            int[] by = new int[QKind.Length];
            foreach (string l in _qErr) for (int k = 1; k < QKind.Length; k++) if (l.StartsWith(QKind[k] + "｜")) by[k]++;
            string head = "框 " + _qBoxes + " 个、字里的数 " + _qNums + " 个；" + note + "；没真做可比的 " + _qNoTruth + " 笔，落点框真走挨了打的 " + _qHurtRuns + " 次（另比），没开框的零散登记 " + _qStray + " 笔";
            ProbeLog.Line("[quotes] " + _qRoom + " " + _qWhere + "：" + head);
            if (_qErr.Count == 0) return "对：" + head;
            return "不对：" + QKind[1] + " " + by[1] + "、" + QKind[2] + " " + by[2] + "、" + QKind[3] + " " + by[3] + "、" + QKind[4] + " " + by[4] + "（每条在 probe 日志 [quotes] 行）；" + head + "；第一条：" + _qErr[0];
        }


        private static string QuoteCover(int group)
        {
            var need = new List<string>();
            foreach (KeyValuePair<ActionType, ShownItem[]> kv in QuoteRows.Shows)
            {
                if (group < 4 && kv.Key != ActionType.Move && kv.Key != ActionType.Shoot) continue;
                foreach (ShownItem i in kv.Value) if (!_qCovered.Contains(kv.Key + " " + i)) need.Add(kv.Key + " " + i);
            }
            string got = string.Join("、", _qCovered.OrderBy(s => s, StringComparer.Ordinal).ToArray());
            ProbeLog.Line("[quotes] 第 " + group + " 组对到的：" + got);
            foreach (string n in need) ProbeLog.Line("[quotes] " + QKind[5] + "｜第 " + group + " 组｜" + n);
            return (need.Count == 0 ? "对" : "不对") + "：第 " + group + " 组对到 " + _qCovered.Count + " 项" + (need.Count == 0 ? "" : "；" + QKind[5] + "：" + string.Join("、", need.ToArray())) + "；对到的：" + got;
        }




        private sealed class QDid
        {
            public bool Ok;
            public string Why;
            public int Ap, Stamina;
            public Battle K;
            public List<TapeNote> Tape = new List<TapeNote>();
        }

        private static ulong _qClone;

        private static QDid QDo(Battle b, BattleAction a, bool calmBar)
        {
            Battle k = b.Clone(unchecked(++_qClone * 0x9E3779B97F4A7C15UL + 1080UL));
            if (calmBar) k.AlertSolid = -100000;
            Unit p = k.Player;
            int ap = p.AP, st = p.Stamina;
            var d = new QDid { K = k };
            DevTape.Begin();
            try { d.Ok = k.Apply(QOwn(b, k, a)); d.Why = DevTape.Refused; d.Tape = DevTape.Of(k) ?? new List<TapeNote>(); }
            catch (Exception e) { d.Ok = false; d.Why = "出错 " + e.GetType().Name; }
            finally { DevTape.End(); }
            foreach (TapeNote n in d.Tape) if (n.Kind == TapeKind.Ap && n.OnId == p.Id) { ap += n.Ap; st += n.Stamina; }
            d.Ap = ap - p.AP;
            d.Stamina = st - p.Stamina;
            return d;
        }


        private static BattleAction QOwn(Battle b, Battle k, BattleAction a)
        {
            if (a.Held == null) return a;
            HeldItem[] mine = b.Player.Hands;
            for (int h = 0; h < mine.Length; h++) if (ReferenceEquals(mine[h], a.Held)) { a.Held = k.Player.Hands[h]; return a; }
            a.Held = a.Held.Clone();
            return a;
        }


        private sealed class QTruth
        {
            private readonly Battle _b;
            private readonly Shown.Box _x;
            private readonly string _raw;
            private readonly Func<Shown.Box, int?> _live;
            private ActionQuote? _q;
            private ActionForecast _f;
            private bool _fDone;
            private List<QDid> _tries;
            private QDid _doable;
            private bool _doableDone;
            private WalkPreview _v;
            private List<QDid> _walks;

            public QTruth(Battle b, Shown.Box x, string raw, Func<Shown.Box, int?> live) { _b = b; _x = x; _raw = raw; _live = live; }

            private bool Skill { get { return _x.Name.StartsWith("skill"); } }
            private BattleAction A { get { return _x.Act; } }
            private ActionQuote Q { get { if (!_q.HasValue) _q = _b.Quote(A); return _q.Value; } }
            private bool Attack { get { return A.Type == ActionType.Shoot || A.Type == ActionType.Melee || A.Type == ActionType.Zap || A.Type == ActionType.Charge; } }

            private ActionForecast F
            {
                get
                {
                    if (!_fDone) { _fDone = true; try { _f = _b.Forecast(A); } catch (Exception) { _f = null; } }
                    return _f;
                }
            }


            private List<QDid> Tries
            {
                get
                {
                    if (_tries == null) { _tries = new List<QDid>(); if (Q.Allowed) for (int i = 0; i < QuoteTries; i++) _tries.Add(QDo(_b, A, false)); }
                    return _tries;
                }
            }


            private QDid Doable
            {
                get
                {
                    if (_doableDone) return _doable;
                    _doableDone = true;
                    foreach (BattleAction a in Variants())
                    {
                        if (!_b.Quote(a).Allowed) continue;
                        QDid d = QDo(_b, a, false);
                        if (d.Ok) { _doable = d; break; }
                    }
                    return _doable;
                }
            }

            private IEnumerable<BattleAction> Variants()
            {
                yield return A;
                if (!Skill) yield break;
                List<Unit> others = _b.Units.Where(u => u != _b.Player && !u.Down).ToList();
                foreach (Unit u in others) { BattleAction c = A; c.TargetId = u.Id; c.TargetId2 = u.Id; yield return c; }
                foreach (Unit u in others) foreach (Unit w in others) if (u != w) { BattleAction c = A; c.TargetId = u.Id; c.TargetId2 = w.Id; yield return c; }
                Pos me = _b.Player.Pos;
                for (int dx = -3; dx <= 3; dx++)
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        var c0 = new Pos(me.X + dx, me.Y + dy);
                        if (!_b.Grid.InBounds(c0)) continue;
                        BattleAction c = A; c.Cell = c0; yield return c;
                    }
            }

            private int GunHand { get { WeaponSpec w = _x.Hand >= 0 ? _b.WeaponInHand(_x.Hand) : null; return w != null && w.IsGun ? _x.Hand : -1; } }
            private WalkPreview V { get { if (_v == null) _v = _b.PreviewWalk(A, GunHand); return _v; } }
            private bool Early { get { return V.Foes.Any(f => f.GoesFirst); } }


            private List<QDid> Walks
            {
                get
                {
                    if (_walks == null) { _walks = new List<QDid>(); for (int i = 0; i < QuoteWalks; i++) _walks.Add(QDo(_b, A, true)); }
                    return _walks;
                }
            }

            private static bool Hurt(QDid d)
            {
                int me = d.K.Player.Id;
                return d.K.Player.Down || d.K.IsOver || d.Tape.Any(n => n.OnId == me && n.ById != me && (n.Kind == TapeKind.Damage || n.Kind == TapeKind.Extra));
            }

            private List<QDid> Calm { get { return Early ? new List<QDid>() : Walks.Where(d => d.Ok && !Hurt(d)).ToList(); } }


            public bool? Check(Shown.Arg g, out string real)
            {
                real = "";
                string tag = g.Tag ?? "";
                switch (g.Item)
                {
                    case ShownItem.Ap:
                        if (tag == "disengage") { real = "报价离开贴身单列 " + Q.DisengageAp; return Q.DisengageAp == g.Value; }
                        if (tag == "after" || tag == "afterzap") return After(g, tag == "afterzap", out real);
                        if (tag == "need") return Need(g, out real);
                        if (_live != null) { int? l = _live(_x); if (!l.HasValue) return null; real = "真局里少了 " + l.Value + " 点"; return l.Value == g.Value; }
                        if (!Q.Allowed && !Skill) { if (Q.Why != "ap") return null; real = "报价说差点数，要 " + Q.Need; return Q.Need == g.Value; }
                        { QDid d = Attack ? Tries.FirstOrDefault(y => y.Ok) : Doable; if (d == null) return null; real = "真花 " + d.Ap + " 点行动点"; return d.Ap == g.Value; }
                    case ShownItem.Stamina:
                        if (tag == "need") return Need(g, out real);
                        if (!Q.Allowed && !Skill) return null;
                        { QDid d = Attack ? Tries.FirstOrDefault(y => y.Ok) : Doable; if (d == null) return null; real = "真花 " + d.Stamina + " 点体力"; return d.Stamina == g.Value; }
                    case ShownItem.Hit:
                        if (tag == "his" || tag == "taken") return null;
                        if (tag == "yours" || tag == "zap") return WalkedHit(g, tag == "zap", out real);
                        if (!Attack) return null;
                        return AttackHit(g, out real);
                    case ShownItem.Damage:
                        if (!Attack || tag == "taken") return null;
                        return AttackDamage(g, out real);
                    case ShownItem.Crit:
                        if (!Attack) return null;
                        {
                            TapeNote c = Mine(TapeKind.Crit, g.On >= 0 ? g.On : A.TargetId);
                            if (c == null) return null;
                            real = "真掷暴击 " + c.Chance + "‰";
                            return c.Chance == g.Value;
                        }
                    case ShownItem.Jam:
                        if (!Attack) return null;
                        {
                            TapeNote j = Mine(TapeKind.Jam, -1);
                            if (j == null) return null;
                            real = "真掷卡壳 " + j.Chance + "‰";
                            return j.Chance == g.Value;
                        }
                    case ShownItem.ApLeft:
                        {
                            List<QDid> calm = Calm;
                            if (calm.Count == 0) return null;
                            QDid bad = calm.FirstOrDefault(d => d.K.Player.AP != g.Value);
                            if (bad == null) return true;
                            real = "没挨打真走 " + calm.Count + " 次，有一次剩 " + bad.K.Player.AP + " 点";
                            return false;
                        }
                    case ShownItem.Cells:
                        if (tag == "arrive")
                        {
                            List<QDid> calm = Calm;
                            if (calm.Count == 0) return null;
                            QDid bad = calm.FirstOrDefault(d => (d.K.Player.Pos == A.Cell) != (g.Value == 1));
                            if (bad == null) return true;
                            real = "框里" + (g.Value == 1 ? "当走得到" : "写到不了") + "，没挨打真走停在 " + bad.K.Player.Pos;
                            return false;
                        }
                        if (tag == "need") return Need(g, out real);
                        return null;
                    case ShownItem.Alert:
                        real = "现在警觉 " + _b.AlertLevel;
                        return _b.AlertLevel == g.Value;
                    case ShownItem.AlertLo:
                    case ShownItem.AlertHi:
                        return null;
                    case ShownItem.Distance:
                        if (Q.Why != "range") return null;
                        real = "报价说最远 " + Q.Need;
                        return Q.Need == g.Value;
                    case ShownItem.Why:
                        if (Skill || Attack && A.TargetId <= 0) return null;
                        real = Q.Allowed ? "报价说做得了" : "报价的原因是 " + Q.Why;
                        return !Q.Allowed && Q.Why == tag;
                }
                return null;
            }


            private bool? Need(Shown.Arg g, out string real)
            {
                real = "";
                if (Skill || Q.Allowed) return null;
                real = "报价 " + Q.Why + " 要 " + Q.Need;
                return Q.Need == g.Value;
            }


            private bool? AttackHit(Shown.Arg g, out string real)
            {
                real = "";
                int on = g.On >= 0 ? g.On : A.TargetId;
                HitForecast h = F != null ? F.Hits.FirstOrDefault(y => (y.ForId == on || y.OnId == on) && y.Attack == 1 && y.Pull <= 1 && !y.After && y.First >= 0) : null;
                if (h == null) return null;
                int both = QLands(h);
                TapeNote hit = Mine(TapeKind.Hit, on);
                if (hit != null && hit.Chance != h.First && _b.Player.CaffeinePoints <= 0) { real = "预告第一次掷 " + h.First + "，复制品真掷 " + hit.Chance; return false; }
                real = QLandsSay(h, both);
                return both == g.Value;
            }






            private static int QLands(HitForecast h) { return (int)Math.Round(h.Odds * 100.0 + 1e-7, MidpointRounding.AwayFromZero); }

            private static string QLandsSay(HitForecast h, int lands)
            {
                int both = HitOdds.Both(h.First, h.Dodge);
                return "预告 " + h.First + " 再闪 " + h.Dodge + "，合起来 " + both + (both != lands ? "，线上有人挡，真落在他身上 " + lands : "");
            }


            private bool? AttackDamage(Shown.Arg g, out string real)
            {
                real = "";
                int on = g.On >= 0 ? g.On : A.TargetId;
                var got = new HashSet<int>();
                foreach (QDid d in Tries.Where(y => y.Ok))
                {
                    int me = d.K.Player.Id;
                    List<TapeNote> mine = d.Tape.Where(n => n.ById == me && n.Depth == 1).ToList();
                    if (d.Tape.Any(n => n.Kind == TapeKind.Luck && n.Won) || mine.Any(n => n.Kind == TapeKind.Jam && n.Won)) continue;
                    if (d.Tape.TakeWhile(n => !(n.ById == me && n.Attack > 0)).Any(n => n.OnId == me && n.Kind == TapeKind.Damage)) continue;
                    TapeNote hurt = mine.FirstOrDefault(n => n.Kind == TapeKind.Damage && n.OnId == on);
                    if (hurt == null || hurt.Crit || hurt.On != (g.Tag == "part" ? _b.MyAimPart : BodyPart.None)) continue;
                    got.Add(hurt.ToHp + hurt.Cut);
                }
                if (got.Count == 0) return null;
                real = "真打中不暴击落到身上 " + string.Join("/", got.Select(v => v.ToString()).ToArray());
                return got.Contains(g.Value);
            }

            private TapeNote Mine(TapeKind kind, int on)
            {
                foreach (QDid d in Tries.Where(y => y.Ok))
                {
                    int me = d.K.Player.Id;
                    TapeNote n = d.Tape.FirstOrDefault(y => y.Kind == kind && y.ById == me && y.Depth == 1 && y.Attack == 1 && (on < 0 || y.OnId == on));
                    if (n != null) return n;
                }
                return null;
            }


            private bool? WalkedHit(Shown.Arg g, bool zap, out string real)
            {
                real = "";
                QDid d = Calm.FirstOrDefault();
                if (d == null || g.On < 0) return null;
                Unit me = d.K.Player;
                foreach (BattleAction x in WalkPreview.AttacksOn(me, GunHand, g.On))
                {
                    if (zap != (x.Type == ActionType.Zap)) continue;
                    ActionForecast f;
                    try { f = d.K.Forecast(x); } catch (Exception) { continue; }
                    HitForecast h = f != null ? f.Hits.FirstOrDefault(y => (y.ForId == g.On || y.OnId == g.On) && y.Attack == 1 && y.Pull <= 1 && !y.After && y.First >= 0) : null;
                    if (h == null) continue;
                    int both = QLands(h);
                    real = "真走到以后预告 " + x.Type + " " + QLandsSay(h, both);
                    return both == g.Value;
                }
                return null;
            }


            private bool? After(Shown.Arg g, bool zap, out string real)
            {
                real = "";
                QDid d = Calm.FirstOrDefault();
                if (d == null) return null;
                int best = 0;
                foreach (FoeAfterWalk f in V.Foes.Where(f => f.Hostile && !f.GoesFirst))
                {
                    Unit u = d.K.Find(f.UnitId);
                    if (u == null || u.Down) continue;
                    foreach (BattleAction x in WalkPreview.AttacksOn(d.K.Player, GunHand, u.Id))
                    {
                        if (zap != (x.Type == ActionType.Zap)) continue;
                        ActionQuote q = d.K.Quote(x);
                        if (!q.Allowed && q.Why == "ap") best = best == 0 ? q.Need : Math.Min(best, q.Need);
                    }
                }
                if (best == 0) return null;
                real = "真走完报价差点数，最少要 " + best;
                return best == g.Value;
            }


            public void MoveExtra(string ctx)
            {
                if (!Q.Allowed || Early) return;
                foreach (QDid d in Calm)
                {
                    int spent = _b.Player.AP - d.K.Player.AP;
                    if (spent != Q.Ap) { QErr(2, ctx, "走过去真花 " + spent + " 点，报价 " + Q.Ap + "（离开贴身单列 " + Q.DisengageAp + "）", _raw); break; }
                }

                Shown.Arg? lo = null, hi = null;
                foreach (Shown.Arg g in _x.Puts) { if (g.Item == ShownItem.AlertLo) lo = g; if (g.Item == ShownItem.AlertHi) hi = g; }
                if (lo.HasValue && V.Taken.Count == 0)
                {
                    int l = lo.Value.Value, h = hi.HasValue ? hi.Value.Value : l;
                    bool rise = lo.Value.Tag == "rise";
                    foreach (QDid d in Calm)
                    {
                        int rose = d.K.AlertLevel - (_b.AlertLevel - _b.AlertSolid - 100000);
                        int v = rise ? rose : _b.AlertLevel + rose;
                        if (v < l || v > h) { QErr(2, ctx, "警觉写 " + l + "~" + h + (rise ? "（涨）" : "（到）") + "，真走" + (rise ? "涨了 " : "到了 ") + v, _raw); break; }
                        _qCovered.Add(ActionType.Move + " " + ShownItem.AlertLo);
                    }
                }

                string fall = Loc.T("nightrun.battle.mp_may_fall"), stop = Loc.T("nightrun.battle.mp_stop_short");
                foreach (QDid d in Walks.Where(y => y.Ok && Hurt(y)))
                {
                    _qHurtRuns++;
                    bool short_ = d.K.Player.Down || d.K.Player.Pos != A.Cell;
                    if (short_ && !_raw.Contains(fall) && !_raw.Contains(stop))
                    {
                        QErr(2, ctx, "路上挨了打，真走" + (d.K.Player.Down ? "倒在 " : "停在 ") + d.K.Player.Pos + "，框里没写可能被击倒、会被拦停", _raw);
                        break;
                    }
                }
            }
        }
    }
}
#endif
