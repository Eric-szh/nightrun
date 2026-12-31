using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        private static string MoveMoney(int n)
        {
            int before = PlayerStore.Instance.GetCash();
            if (n < 0) PlayerStore.Instance.PayMoney(-n, true); else PlayerStore.Instance.ModCash(n, true);
            _trip.Score.Cash += n;
            ProbeLog.Line("[作者收付钱] " + n + "，现金 " + before + " → " + PlayerStore.Instance.GetCash());
            return Loc.T(n < 0 ? "nightrun.log.paid" : "nightrun.log.earned", System.Math.Abs(n));
        }


        private static void StoleCash(int n)
        {
            _loot.StoleLoose(n, 0);
            _trip.StolenCash += n;
            ProbeLog.Line("[盗窃] 拿了 " + n + " 信用点，这一趟拿走的货累计价值 " + _loot.Stolen);
        }


        private static void LoseStolenCash()
        {
            int n = System.Math.Min(_trip.StolenCash, PlayerStore.Instance.GetCash());
            _trip.StolenCash = 0;
            if (n > 0) MoveMoney(-n);
        }


        private sealed class MapDeals : ITripHost
        {
            private readonly RouteNode _node;
            private string _said = "";

            internal string Take() { string s = _said; _said = ""; return s; }
            internal MapDeals(RouteNode node) { _node = node; }

            public void Money(int n, bool stolen) { if (stolen) StoleCash(n); _said = Cat(_said, MoveMoney(n)); }
            public void Use(PocketCut cut) { PayPocket(cut); }
            public string Give(GiveAsk g)
            {
                string why;
                _said = Cat(_said, GiveNow(g, _node, out why));
                return why;
            }
        }


        private static BoxItem DrawFor(LootDraw d, RouteNode node, string key)
        {
            List<BoxItem> got = Loots.Loose(LootSource.Author, new LooseAsk { Node = node, Draw = d }, TripMoments.RngFor(_route, key, node));
            return got.Count > 0 ? got[0] : null;
        }




        internal static bool StolenHere(GameItem it) { return _loot.IsStolen(it); }


        internal static List<GameItem> CounterGoods(GiveAsk g, string key)
        {
            var made = new List<GameItem>();
            string id = g.Item;
            int cond = 0, pure = 0;
            if (g.Draw != null)
            {
                BoxItem x = DrawFor(g.Draw, _route.Nodes[_route.Current], "counter#" + key);
                if (x == null) { ProbeLog.Line("[柜台] " + g.Source + "：这个地点没有货表，抽不出来"); return made; }
                id = x.Id; cond = x.Condition; pure = x.Purity;
            }
            for (int i = 0; i < g.Count; i++)
            {
                GameItem it = GameBridge.SpawnById(id, cond, pure, -(5000 + 100 * _route.Current + _counterMade++));
                if (it == null) { ProbeLog.Line("[柜台] " + g.Source + "：" + id + " 生成不了（物品目录里没有？），不摆"); break; }
                GeneralHelper.SetItemOwned(it, false);
                ModItems.PreloadBelt(it);
                made.Add(it);
            }
            return made;
        }


        internal static void CounterGot(GameItem it)
        {
            if (!_aside.Remove(it)) return;
            if (!Spent(it)) Gained(new List<GameItem> { it }, BookRules.Bartered, it.identifier, "柜台");
            ProbeLog.Try("柜台：战斗画面跟上", BattleView.RefreshAfterMenuClose);
        }




        internal static void AsideBack(string why)
        {
            TrashWindow.PutBack(why);
            ProbeLog.Try("柜台收摊", () => Counter.EndTrip(why));
        }





        private static void AfterMoment(TripCtx c, RoomVisit from)
        {
            EventVisit v = c.Event;
            c.Event = null;
            if (v != null)
            {
                ProbeLog.Line("[路上的事] " + v.Id);
                AskQueue.Show(v.Talk, i => { if (v.Pick(i)) Chosen(c, from); });
            }
            List<TripTalk> talks = new List<TripTalk>(c.Talks);
            c.Talks.Clear();
            foreach (TripTalk t in talks)
                AskQueue.Show(t.Def, i =>
                {
                    TripCtx a = MomentCtx(c.Node, null, "对话框");
                    t.Answer(i, a);
                    Chosen(a, from);
                });
            RoomCapture.Held(from);
        }


        private static void Chosen(TripCtx c, RoomVisit from)
        {
            string said = ((MapDeals)c.Host).Take();
            if (said != "") _note = said;
            if (c.Redraw) ShowRoute();
            AfterMoment(c, from);
        }
    }
}
