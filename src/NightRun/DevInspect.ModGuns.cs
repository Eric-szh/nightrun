#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string SampleGunPrefix = "nightrun_testkit.";
        private static readonly string[] SampleGunIds = { "launcher", "cell_pistol", "triple_rifle", "mg" };

        private static void AddModGunSteps()
        {
            _steps.Add(new Step
            {
                Slug = "mgun-load", Name = "清空，地面放测试小 mod 的五把枪和两块能量电池，一块插进能量手枪，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    foreach (string s in SampleGunIds) if (GnSpawn(SampleGunPrefix + s, s) == null) return Fail(s + " 没生成：测试小 mod 没启用，或装的是旧的（先跑 tools\\install_testkit.ps1）");
                    if (GnSpawn(SampleGunPrefix + "quad_shotgun", "quad_shotgun") == null) return Fail("四管霰弹枪没生成");
                    GameItem cell = GnSpawn("energy_credit", "in_gun");
                    GnSpawn("energy_credit", "spare");
                    if (cell == null) return Fail("能量电池没生成");
                    GraphUtils.TryAcceptAll(Gn("cell_pistol"), cell, -1);
                    GnReread("登记的枪", SampleGunIds.Concat(new[] { "quad_shotgun" }).ToArray());
                    return true;
                },
                Check = () => GameBridge.CellIn(Gn("cell_pistol")) != null ? "对：手枪的弹匣槽收下了原版电池" : "不对：电池没进手枪的弹匣槽",
            });
            MCheck("mgun-read", "四把枪：登记的数进了夜行，公开接口、提示框、属性面板写的一样", SampleGunRead);
            MCheck("mgun-refused", "坏的栏拒收、写了日志；测试枪敌人抽不抽得到照登记", () =>
            {
                var bad = new List<string>();
                foreach (string want in new[] { SampleGunPrefix + "launcher 的 gun_class", SampleGunPrefix + "launcher 的 shots_base", SampleGunPrefix + "mg 的 care_pct" })
                    if (!GunRegistry.Messages.Exists(m => m.Contains(want))) bad.Add("日志里没有“" + want + "”");
                GameBridge.EnsureForeignGuns(RunSession.Config, true);
                foreach (WeaponSpec w in GunPool.BareGuns) if (w.Id == SampleGunPrefix + "mg") bad.Add("机枪登了不给敌人，还是进了敌人的枪");
                if (!GunPool.BareGuns.Exists(w => w.Id == SampleGunPrefix + "triple_rifle")) bad.Add("三连发步枪没登底子，应该按裸枪认出来");
                string name = GameBridge.GunName(SampleGunPrefix + "triple_rifle", GunRegistry.For(RunSession.Config));
                if (name != Gn("triple_rifle").name) bad.Add("敌人拿着三连发步枪时叫“" + name + "”");
                return (bad.Count == 0 ? "对" : "不对") + "：" + (bad.Count == 0 ? "三条日志都在，机枪不给敌人，步枪按裸枪进池，名字“" + name + "”" : string.Join("；", bad.ToArray()));
            });
            MCheck("mgun-panel", "打开能量手枪、三连发步枪的属性面板：写来自哪个模组，长夜和原版的枪不写", () =>
            {
                RulesConfig cfg = RunSession.Config;
                var bad = new List<string>();
                foreach (string[] w in new[] { new[] { "cell_pistol", "测试小模组" }, new[] { "triple_rifle", "nightrun_testkit" } })
                {
                    GunPanel.Info i = GunPanel.Build(Gn(w[0]), null);
                    if (i == null || !i.Details.Contains(Loc.T("nightrun.tip.panel_source", w[1]))) bad.Add(w[0] + " 没写来自 " + w[1]);
                }
                if (GunRegistry.For(cfg).SourceOf("handmade_pistol") != null || GunRegistry.For(cfg).SourceOf(OwnGuns.Rifle) != null) bad.Add("原版或长夜的枪也写了来源");
                return bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray());
            });
            MCheck("mline-between", "房间之间往身上放测试小 mod 的状态：右栏有小块，重读带着的还在", SampleLineBetween);
            ExpEnter("range-half", "别的 mod 登记的枪");
            foreach (string s in SampleGunIds) SampleGunFire(s);
            SampleLineSteps();
            SampleModeSteps();
            SampleBarrelSteps();
        }

        private const string SampleMod = "nightrun_testkit";
        private static bool PutCharm(int left) { return ((Func<string, string, Dictionary<string, object>, bool>)GunApi.Lookup("put_state"))(SampleMod, "charm", new Dictionary<string, object> { { "left", left } }); }
        private static string Charm(int left) { return string.Format(GameText.OfMod(SampleMod, "nightrun_testkit.charm"), left); }


        private static string CharmTip(int left) { return string.Format(GameText.OfMod(SampleMod, "nightrun_testkit.charm_tip"), left); }

        private static string SampleLineBetween()
        {
            var bad = new List<string>();
            if (!PutCharm(2)) return "不对：put_state 没放上";
            if (!RunSession.DevRouteStates.Contains(CharmTip(2))) bad.Add("路线图右栏没有“" + CharmTip(2) + "”：" + RunSession.DevRouteStates);
            GnReread("重读看状态在不在");
            if (!RunSession.DevRouteStates.Contains(CharmTip(2))) bad.Add("重读带着的以后没了：" + RunSession.DevRouteStates);
            if (!((Func<string, string, bool>)GunApi.Lookup("drop_state"))(SampleMod, "charm")) bad.Add("摘不掉");
            if (RunSession.DevRouteStates.Contains(CharmTip(2))) bad.Add("摘了还在");
            return bad.Count == 0 ? "对：放上、重读、摘掉都照样" : "不对：" + string.Join("；", bad.ToArray());
        }


        private static void SampleLineSteps()
        {
            string res = "";
            int aimed = -1;
            _steps.Add(new Step
            {
                Slug = "mline-hit", Name = "放上测试护身符，右手步枪指着敌人",
                Look = "右栏多一块“测试护身符 1”；命中牌子的小字里有“测试护身符（NightRun TestKit）+3”，和别的几项一个样子，不出框",
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b) || GnHoldInBattle(b, "triple_rifle") == null) return false;
                    Unit t = GnAim(b, 1);
                    if (t == null) return false;
                    aimed = t.Id;
                    int before = StatLines.Add(Stat.Hit, new StatAsk(b, Ways.Gun, b.Player, t) { W = b.WeaponInHand(1), Stand = b.Player.Pos, At = t.Pos });
                    if (!PutCharm(1)) return Fail("put_state 没放上");
                    var rows = new List<StatRow>();
                    int now = StatLines.Add(Stat.Hit, new StatAsk(b, Ways.Gun, b.Player, t) { W = b.WeaponInHand(1), Stand = b.Player.Pos, At = t.Pos }, rows);
                    if (now - before != 3) return Fail("命中只差 " + (now - before));
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevSelectHand(1);
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit t = b == null ? null : b.Find(aimed);
                    if (t == null) return "不对：瞄的那个人不在了";
                    var rows = new List<StatRow>();
                    StatLines.Add(Stat.Hit, new StatAsk(b, Ways.Gun, b.Player, t) { W = b.WeaponInHand(1), Stand = b.Player.Pos, At = t.Pos }, rows);
                    string row = ModText.Row(rows.Find(x => x.Source == SampleMod).Row), chips = BattleView.DevChipNames, badge = Plain(BattleView.DevBadgeText ?? "");
                    var bad = new List<string>();
                    if (!chips.Contains(Charm(1))) bad.Add("右栏没有小块：" + chips);
                    if (!row.Contains(GameText.OfMod(SampleMod, "nightrun_testkit.charm_row"))) bad.Add("那一行叫“" + row + "”");
                    if (!badge.Contains(row + " +3")) bad.Add("命中牌子上没有“" + row + " +3”");
                    return (bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray())) + "：右栏 " + chips + "；牌子 " + badge;
                },
            });
            _steps.Add(new Step
            {
                Slug = "mline-save", Name = "剩 1 点生命、流着血过回合末：护身符生效，以 10 点站住",
                Look = "人还站着，生命 10；右栏小块变成“测试护身符 0”；战斗记录有“测试护身符生效”那一句，没有红字报错", LogTail = 6,
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Hp = 1;
                    BleedState.Start(b, b.Player);
                    foreach (Unit u in Others(b)) u.StunTurns = 2;
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    string log = GameText.OfMod(SampleMod, "nightrun_testkit.charm_save.log");
                    log = log.Substring(log.IndexOf("}", StringComparison.Ordinal) + 1).Split('{')[0];
                    var bad = new List<string>();
                    if (b.Player.Down || b.Player.Hp != 10) bad.Add("生命 " + b.Player.Hp + (b.Player.Down ? "，倒了" : ""));
                    if (!BattleView.DevChipNames.Contains(Charm(0))) bad.Add("右栏 " + BattleView.DevChipNames);
                    if (!BattleView.DevLogHas(log)) bad.Add("记录里没有“" + log + "”");
                    res = bad.Count == 0 ? "对：以 10 点站住，记录写了一句" : "不对：" + string.Join("；", bad.ToArray());
                    return true;
                },
                Check = () => res,
            });
        }

        private static string SampleGunRead()
        {
            RulesConfig cfg = RunSession.Config;
            var stats = ModHelper.Lookup<Func<GameItem, Dictionary<string, object>>>("nightrun", "gun_stats");
            var bad = new List<string>();
            foreach (string s in SampleGunIds)
            {
                GameItem it = Gn(s);
                WeaponSpec w = GameBridge.GunSpec(it, cfg);
                Dictionary<string, object> d = stats(it);
                if (w == null || d == null) { bad.Add(s + " 不认成枪"); continue; }
                string tip = Flat(GameBridge.DevTooltipText(it));
                _index.AppendLine("    " + s + "：" + tip);
                Action<string, object, object> same = (what, got, want) => { if (!Equals(got, want)) bad.Add(s + " " + what + " 是 " + got + "，要 " + want); };
                same("gun_stats 的弹匣", d["magazine"], w.Magazine);
                same("gun_stats 的连发行动点", d["shot_ap"], w.ShotApOf(cfg));
                if (s == "launcher")
                {
                    int mid = cfg.GrenadeDamageCenter * 3;
                    same("榴弹", w.Grenade, true);
                    same("伤害", d["damage"], mid);
                    same("弹匣", w.Magazine, 2);
                    same("换弹", w.ReloadCost, cfg.CostOther);
                    if (!tip.Contains(Loc.T("nightrun.tip.gun_grenade", mid, cfg.GrenadeDamageEdge * 3, 2 * cfg.GrenadeHeRadius + 1, cfg.GrenadeDamageOuter * 3))) bad.Add("发射器提示框没写乘过的伤害");
                }
                else if (s == "cell_pistol")
                {
                    HandOption o = SampleGunOption(s);
                    int energy = GameBridge.ChargeOf(GameBridge.CellIn(it), cfg).Energy;
                    same("吃电池", w.Cell, true);
                    same("两只手", w.TwoHanded, true);
                    same("保养", Weapons.CareLossPerShot(w, cfg), 0);
                    same("弹匣剩几发", o != null ? o.Held.Loaded : -1, energy / 5);
                    same("gun_stats 的每发耗电", d["cell_per_shot"], 5);
                    if (!tip.Contains(GameBridge.CellName(0))) bad.Add("能量手枪提示框没写吃能量电池");
                }
                else if (s == "triple_rifle")
                {
                    same("类别", d["kind"], "Rifle");
                    same("拉栓", w.BoltCost, 0);
                    same("单发", w.CanSingle, false);
                    same("模式", string.Join(",", (string[])d["modes"]), "Triple,nightrun_testkit.tap,nightrun_testkit.broken,Burst");
                    same("溢出", d["overflow_pct"], 3);
                }
                else
                {
                    same("类别", d["kind"], "Mg");
                    same("一次几发", d["shots"], 6);
                    same("连发行动点", d["shot_ap"], 3);
                    same("压制", d["suppresses"], false);
                    if (Weapons.CareLossPerShot(w, cfg) <= 0) bad.Add("机枪的保养栏拒收了，应该照常会脏");
                }
            }
            return (bad.Count == 0 ? "对" : "不对") + "：" + (bad.Count == 0 ? "四把都对得上" : string.Join("；", bad.ToArray()));
        }

        private static HandOption SampleGunOption(string key)
        {
            Carried c = RunSession.DevCarriedNow;
            GameItem g = Gn(key);
            int at = c != null && g != null ? c.OptionOf(g) : -1;
            return at < 0 ? null : c.Options[at];
        }


        private static void SampleGunFire(string key)
        {
            string res = "";
            _steps.Add(new Step
            {
                Slug = "mgun-fire-" + key, Name = "靶场：右手 " + key + " 开一次",
                Look = "右手块写着这把枪和剩几发，战斗记录有开枪那几行，没有红字报错", LogTail = 5,
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, key);
                    if (h == null) return false;
                    bool cell = key == "cell_pistol", shell = key == "launcher";
                    if (!cell) h.Loaded = h.Weapon.Magazine;
                    BattleView.DevReset();
                    for (int i = 0; i < 4 && key == "triple_rifle" && h.Weapon.ModeNow != FireMode.Triple; i++) BattleView.DevSwitchMode(1);
                    Unit t = GnAim(b, 1);
                    if (t == null) return false;
                    HandOption o = SampleGunOption(key);
                    int energy = cell ? GameBridge.ChargeOf(o.CellItem, b.Cfg).Energy : 0, ap = b.Player.AP, loaded = h.Loaded, quoted = b.ShotCost(h.Weapon), ev = b.Events.Count;
                    int shots = shell ? 1 : key == "triple_rifle" ? 3 : Math.Min(loaded, h.Weapon.ModeNow == FireMode.Single ? 1 : h.Weapon.ShotsPerAction);
                    if (shell) quoted = b.GrenadeShotAp;
                    var hp = new Dictionary<int, int>();
                    foreach (Unit u in Others(b)) { u.MaxHp = u.Hp = 9999; hp[u.Id] = u.Hp; }
                    int told = b.PreviewShotAt(1, t.Pos).Damage;
                    BattleView.DevDo(shell ? BattleAction.ShootAt(1, t.Pos) : BattleAction.Shoot(1, t.Id));
                    BattleView.DevSettle();
                    var bad = new List<string>();
                    if (ap - b.Player.AP != quoted) bad.Add("报 " + quoted + " 点，花了 " + (ap - b.Player.AP));
                    if (loaded - h.Loaded != shots) bad.Add("应少 " + shots + " 发，少了 " + (loaded - h.Loaded));
                    if (key == "mg" && quoted != 3) bad.Add("机枪应报 3 点，报 " + quoted);
                    if (shell)
                    {
                        if (told != b.Cfg.GrenadeDamageCenter * 3) bad.Add("预告正中 " + told + "，应是三倍");
                        int boom = b.Events.FindIndex(ev, e => e.Type == EventType.GrenadeBlast);
                        if (boom < 0) bad.Add("没炸");
                        else
                            foreach (Unit u in b.GrenadeHits(h.Rounds, b.Events[boom].To))
                            {
                                if (!hp.ContainsKey(u.Id) || b.Events.FindIndex(ev, e => e.Type == EventType.GrenadeDodged && e.UnitId == u.Id) >= 0) continue;
                                int want = b.GrenadeDamageTo(h.Weapon, h.Rounds, b.Events[boom].To, u, 300);
                                if (hp[u.Id] - u.Hp != want) bad.Add(Nm(u) + " 掉 " + (hp[u.Id] - u.Hp) + "，应 " + want);
                            }
                    }
                    if (cell)
                    {
                        GameBridge.SettleCell(o, b.Cfg);
                        int now = GameBridge.ChargeOf(o.CellItem, b.Cfg).Energy;
                        if (energy - now != shots * 5) bad.Add("电池应少 " + shots * 5 + " 格，少了 " + (energy - now));
                        if (h.Weapon.Care != 1000) bad.Add("登了不脏，保养掉到 " + h.Weapon.Care);
                    }
                    res = bad.Count == 0 ? "对：花 " + quoted + " 点，打 " + shots + " 发" : "不对：" + string.Join("；", bad.ToArray());
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => res,
            });
        }
    }
}
#endif
