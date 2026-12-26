#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static readonly List<KeyValuePair<string, Dictionary<string, object>>> _msgs = new List<KeyValuePair<string, Dictionary<string, object>>>();
        private static bool _msgHooked, _msgThrow;
        private static int _msgThrown;

        private static void MsgListen()
        {
            _msgs.Clear();
            _msgThrow = false;
            if (_msgHooked) return;
            _msgHooked = true;
            foreach (string name in new[] { "item_destroyed", "boss_prize" })
            {
                string channel = "nightrun:" + name;
                ModHelper.OnMessage(NightRunMod.Id, channel, (sender, payload) =>
                {
                    var p = new Dictionary<string, object>((Dictionary<string, object>)payload);
                    _msgs.Add(new KeyValuePair<string, Dictionary<string, object>>(channel, p));
                    ProbeLog.Line("[消息测试] 收到 " + channel + " " + MsgText(p));
                    if (_msgThrow) { _msgThrown++; throw new InvalidOperationException("开发：订阅的函数故意抛错"); }
                });
            }
        }

        private static string MsgText(Dictionary<string, object> p) { return "{" + string.Join("，", p.Select(kv => kv.Key + "=" + kv.Value).ToArray()) + "}"; }

        private static List<Dictionary<string, object>> MsgOf(string name) { return _msgs.Where(m => m.Key == "nightrun:" + name).Select(m => m.Value).ToList(); }


        private static void MsgBossCheck(string slug, int want, string location, int gate, Func<string> item)
        {
            MCheck("msg-" + slug, want == 0 ? "没开出头奖：不发 boss_prize" : "开出头奖：boss_prize 发了 " + want + " 条，地点、闸门、物品对", () =>
            {
                List<Dictionary<string, object>> got = MsgOf("boss_prize");
                string id = want == 0 ? null : item();
                bool ok = got.Count == want && got.All(p => p.Count == 3 && (p["location"] as string) == location && p["gate"] is int && (int)p["gate"] == gate && (p["item"] as string) == id);
                string res = (ok ? "对" : "不对") + "：收到 " + got.Count + " 条 " + string.Join("；", got.Select(MsgText).ToArray()) + (want == 0 ? "" : "（要 " + location + "、" + gate + "、" + id + "）");
                _msgs.Clear();
                return res;
            });
        }

        private static int _msgPrizeBox;


        private static string MsgUpper(int want)
        {
            List<Dictionary<string, object>> got = MsgOf("boss_prize");
            string id = Abilities.GatePrizeFor(_scGate);
            string site = _scRoute.SiteId;
            bool ok = got.Count == want && got.All(p => p.Count == 3 && (p["location"] as string) == site && p["gate"] is int && (int)p["gate"] == _scGate && (p["item"] as string) == id);
            string res = (ok ? "对" : "不对") + "：收到 " + got.Count + " 条 " + string.Join("；", got.Select(MsgText).ToArray()) + "（要 " + want + " 条，" + site + "、" + _scGate + "、" + id + "）";
            _msgs.Clear();
            return res;
        }


        private static long MsgTooltipValue(GameItem it)
        {
            var el = it as GameItemElement;
            RichText rt = el != null ? el.GetTooltip() : null;
            var m = System.Text.RegularExpressions.Regex.Match(rt != null ? rt.nakedText : "", "预估价值[:：]\\s*(\\d+)");
            return m.Success ? long.Parse(m.Groups[1].Value) : -1L;
        }



        private static long _msgTip;
        private static List<string> _msgWant;
        private static GameItem _msgRoot;


        private static bool MsgPut(GameItem root)
        {
            _msgRoot = root;
            _msgs.Clear();
            var all = new List<GameItem> { root };
            all.AddRange(root.FindAllChildItems().Where(c => c != null && c != root));
            _msgWant = all.Select(x => x.identifier + "×" + Math.Max(1, x.unitCount)).OrderBy(s => s, StringComparer.Ordinal).ToList();
            _msgTip = MsgTooltipValue(root);
            string why;
            return TrashWindow.DevPut(root, out why) || Fail(why);
        }

        private static void MsgDestroy(string slug, string name, int things, Func<bool> put, Action<BdJudge, List<Dictionary<string, object>>> more = null)
        {
            TrAct("msg-" + slug + "-put", name + "：放进销毁格子", put);
            TrAct("msg-" + slug + "-press", name + "：点'销毁'", () => { string what; return TrashWindow.DevPress(out what) || Fail(what); }, 1.2f);
            TrAct("msg-" + slug + "-ok", name + "：有确认框就确认", () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 1.2f);
            TrCheck("msg-" + slug, name + "：一件一条，value 加起来等于提示框的预估价值", (j, s) =>
            {
                List<Dictionary<string, object>> got = MsgOf("item_destroyed");
                List<string> ids = got.Select(p => p["id"] + "×" + p["count"]).OrderBy(x => x, StringComparer.Ordinal).ToList();
                long sum = got.Sum(p => p["value"] is long ? (long)p["value"] : -1000000L);
                s.Add("提示框 " + _msgTip + "，收到 " + got.Count + " 条 " + string.Join("；", got.Select(MsgText).ToArray()) + "，合计 " + sum);
                j.Want(TrashWindow.Item == null, "东西销毁了", TrashWindow.DevState());
                j.Want(got.Count == things && _msgWant != null && ids.SequenceEqual(_msgWant), "每件一条、id 和个数对", "要 " + (_msgWant != null ? string.Join("、", _msgWant.ToArray()) : "?"));
                j.Want(_msgTip >= 0 && sum == _msgTip && got.All(p => p.Count == 3 && p["value"] is long && (long)p["value"] >= 0), "合计等于提示框", sum + " 对 " + _msgTip);
                if (more != null) more(j, got);
                _msgs.Clear();
                _msgThrow = false;
            });
        }

        private static string _msgBoxId = "";
        private static long _msgStackUnit;
        private static GameItem _msgStack;


        private static GameItem MsgFilledBox()
        {
            foreach (string[] c in new[] { new[] { "toolbox", "screwdriver", "wire_cutter" }, new[] { "toolbox", "screwdriver", "screwdriver" },
                new[] { "beerCase", "red_beer", "red_beer" }, new[] { "nutrifruit_seed_packet", "nutrifruit_seed", "nutrifruit_seed" } })
            {
                GameItem box = TrSpawn(c[0]);
                if (box == null) continue;
                string why = "";
                if (GameBridge.DevGiveInto(box, c[1], out why) != null && GameBridge.DevGiveInto(box, c[2], out why) != null && box.FindAllChildItems().Count == 2)
                {
                    _msgBoxId = box.identifier;
                    ProbeLog.Line("[消息测试] 用 " + c[0] + " 装 " + c[1] + "、" + c[2]);
                    return box;
                }
                ProbeLog.Line("[消息测试] " + c[0] + " 装不成：" + why + "，里面 " + box.FindAllChildItems().Count + " 件");
                box.Destroy();
            }
            return null;
        }

        private static void AddTrashMsgSteps()
        {
            MsgDestroy("box", "装着两样东西的箱子（订阅的函数抛错）", 3, () =>
            {
                GameItem box = MsgFilledBox();
                if (box == null) return Fail("没备好装两样东西的箱子，看 probe_log 里 [消息测试]");
                _msgThrown = 0;
                if (!MsgPut(box)) return false;
                _msgThrow = true;
                return true;
            }, (j, got) =>
            {
                j.Want(_msgThrown == 3, "订阅的函数每次都抛了错、三条照发", _msgThrown.ToString());
                j.Want(got.Any(p => (p["id"] as string) != _msgBoxId && (long)p["value"] > 0), "里面的东西有价（真减过）", "");
            });
            MsgDestroy("lock", "锁着的物资箱（里面一卷绷带，提示框不算它）", 2, () =>
            {
                GameItem box = TrSpawn("sec_box");
                string why = "";
                if (box == null || GameBridge.DevGiveInto(box, "bandage_item", out why) == null) return Fail("没备好箱子：" + why);
                LockHelper.LockUpContainer(box);
                return DevSpots.LockedShut(box) ? MsgPut(box) : Fail("没锁上");
            }, (j, got) => j.Want(got.Any(p => (p["id"] as string) == "bandage_item" && (long)p["value"] == 0), "锁在里面的 value 是 0", ""));

            MsgDestroy("stack", "三发叠着的子弹", 1, () =>
            {
                GameItem stack = TrSpawn("nightrun.ammo_45");
                if (stack == null) return Fail("没有子弹");
                _msgStack = stack;
                _msgStackUnit = stack.GetCurrentValue(false, true, true, false, 0L);
                stack.SetUnitCount(3);
                _msgRoot = stack;
                _msgs.Clear();
                string why;
                TrashWindow.DevPut(stack, out why);
                GameItem one = TrashWindow.Item;
                if (one == null || one.identifier != stack.identifier) return Fail(why);
                _msgWant = new List<string> { one.identifier + "×1" };
                _msgTip = MsgTooltipValue(one);
                return true;
            }, (j, got) =>
            {
                j.Want(got.Count == 1 && (long)got[0]["value"] == _msgStackUnit && _msgStackUnit > 0, "value 是一个的价", got.Count == 1 ? got[0]["value"] + " 对 " + _msgStackUnit : "");
                j.Want(_msgStack != null && _msgStack.unitCount == 2, "剩下两个还在", _msgStack != null ? _msgStack.unitCount.ToString() : "没有");
            });
            MsgDestroy("gun", "装着消音器和激光的冲锋枪", 3, () =>
            {
                GameItem gun = GameBridge.SpawnById("smg");
                if (gun == null) return Fail("没有冲锋枪");
                foreach (string m in new[] { "silencer", "laser" })
                {
                    string w;
                    if (!GameBridge.DevFitMod(gun, m, out w)) return Fail("装不上 " + m + "：" + w);
                }
                string gone;
                for (int k = 0; k < 6 && !GameBridge.DevToGround(gun); k++)
                    if (!GameBridge.DevMakeRoom(out gone, true)) return Fail("地面放不下装好的冲锋枪");
                return MsgPut(gun);
            });
            TrAct("msg-clear", "清掉收到的消息（后面撤离、回店、倒下不该发）", () => { _msgs.Clear(); return true; });
        }

        private static void AddTrashMsgNoneStep(string slug)
        {
            TrCheck("msg-none-" + slug, "没点'销毁'离开、回店：不发 item_destroyed", (j, s) =>
            {
                s.Add("收到 " + MsgOf("item_destroyed").Count + " 条");
                j.Want(MsgOf("item_destroyed").Count == 0, "一条都没发", string.Join("；", MsgOf("item_destroyed").Select(MsgText).ToArray()));
            });
        }
    }
}
#endif
