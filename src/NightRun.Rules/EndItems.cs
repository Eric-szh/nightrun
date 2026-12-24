using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public enum EndSay
    {
        PassesTaken, AbandonGoods, RescueOnGround, RescueStripped, RescueStuck, Rescued, LooseLost,
        KeepsakeStuck, KeepsakeSent, TakenHome, TakenGone,
        NoBag, ShedLeft, ShedFailed, ShedSum, NoCut, Cut, GearLost, GearFailed, DropFailed, DropStuck,
    }


    public interface IEndHost<T> where T : class
    {

        PlaceQuery<T> Ask(PlaceRule rule);

        T Parent(T item);

        T Top(T item);

        List<T> Kids(T item, string why);

        T Bag();

        T ChosenBag();

        bool Pass(T item);

        bool Keepsake(T item);

        bool Box(T item);

        bool LeftInBox(T item);

        List<T> BoxLeft();

        bool CutOn { get; }

        long Worth(T item);

        bool Kit(T item);

        List<T> Guns();
        string Id(T item);

        string Name(T item);


        void Try(string name, Action act);

        void Remember(IReadOnlyList<T> items);

        void Destroy(T item);

        bool Dead(T item);

        bool Eject(T item);

        HomeKind Send(HomeRoute route, T item, T bag, out string where);

        void Spill(T item);

        void ForgetStashed(T item);

        int DropStashed(string why);

        void WriteCare(IReadOnlyList<int> which);

        void TakenCleared();
        void Say(EndSay what, T item, T other, long n, string id, string word);
    }






    public sealed class EndItems<T> where T : class
    {
        private readonly LootBook<T> _loot;
        private readonly TakenBook<T> _taken;
        private readonly IEndHost<T> _host;
        private readonly string _why;
        private HashSet<object> _before = new HashSet<object>(), _dropped = new HashSet<object>();
        private int _captureDropped, _captureFound, _found, _out, _abandonFound;

        public EndItems(string why, LootBook<T> loot, TakenBook<T> taken, IEndHost<T> host)
        {
            _why = why; _loot = loot; _taken = taken; _host = host;
            AbandonLost = -1;
        }


        public int AbandonLost { get; private set; }

        public int LostGear { get; private set; }

        public string CutName { get; private set; }

        public bool BagLeft { get; private set; }

        public bool OwnKit { get; private set; }
        public bool FoundKit { get; private set; }


        public int Found(LossCount loss) { return loss == LossCount.Abandoned ? _abandonFound : _found; }


        public int Lost(LossCount loss)
        {
            switch (loss)
            {
                case LossCount.Nothing: return 0;
                case LossCount.Abandoned: return AbandonLost;
                case LossCount.OutOnly: return _out;
                case LossCount.Everything: return _found;
                default: throw new ArgumentOutOfRangeException("loss");
            }
        }


        public void CaptureDropped(int lost, int found) { _captureDropped = lost; _captureFound = found; }


        public bool Do(EndStep s)
        {
            switch (s)
            {
                case EndStep.GatePasses: TakePasses(); return true;
                case EndStep.AbandonCount: CountAbandoned(); return true;
                case EndStep.AbandonRescue: case EndStep.DownRescue: RescueOwn(); return true;
                case EndStep.AbandonLoot: LoseLoot(LootClear.Abandon); return true;
                case EndStep.DownLoot: LoseLoot(LootClear.GoodsOnly); return true;
                case EndStep.SettleTaken: SettleTaken(); return true;

                case EndStep.CountBefore: _before = _loot.LiveGroups(false, _host.Pass); return true;
                case EndStep.CountDropped: _dropped = _loot.LiveGroups(false, _host.Pass); return true;
                case EndStep.CountFound:

                    _found = LootBook<T>.SettleCount(_before, _dropped, _loot.LiveGroups(false, _host.Pass));

                    _out = LootBook<T>.SettleCount(_before, _dropped, _loot.LiveGroups(true, _host.Pass));
                    return true;
                case EndStep.Shed: LeaveBag(); return true;
                case EndStep.CareAll: _host.WriteCare(CareOf(x => true)); return true;
                case EndStep.CareOwn: _host.WriteCare(CareOf(x => !_loot.NotMine(x))); return true;
                case EndStep.CareNone: _host.WriteCare(new List<int>()); return true;
                case EndStep.Cut: TakeCut(); return true;
                case EndStep.Kit: _host.Try("看手术工具", LookKit); return true;
                case EndStep.BoxKeepsakes: SendKeepsakes(_host.BoxLeft(), _why, true); return true;
                case EndStep.GroundKeepsakes: SendKeepsakes(_host.Ask(PlaceRules.KeepsakeOnGround).List(), "倒下投保", true); return true;
                case EndStep.Keepsakes: SendKeepsakes(KeepsakeRoots(), "倒下没投保", true); return true;
                case EndStep.LoseGear:
                    _host.Try("丢掉自己的装备：带着的", () => LostGear = LoseCarried());
                    _host.Try("丢掉自己的装备：别的房间地上的", () => LostGear += _host.DropStashed("倒下没投保"));
                    return true;
                default: return false;
            }
        }




        private void TakePasses()
        {
            var found = new HashSet<T>();
            foreach (T it in _loot.All) if (it != null && _host.Pass(it)) found.Add(it);
            found.UnionWith(_host.Ask(PlaceRules.GatePass).List(_host.Pass));
            Drop(found, it => { _loot.Forget(it); _host.ForgetStashed(it); }, null, null);
            if (found.Count > 0) _host.Say(EndSay.PassesTaken, null, null, found.Count, null, null);
        }

        private void CountAbandoned()
        {


            HashSet<object> all = _loot.LiveGroups(false, _host.Pass);
            AbandonLost = LootBook<T>.SettleCount(all, _loot.LiveGroups(false, _host.LeftInBox), _loot.LiveGroups(true, _host.Pass)) + _captureDropped;
            _abandonFound = all.Count + _captureFound;
            _host.Say(EndSay.AbandonGoods, null, null, all.Count, null, null);
        }


        private void LookKit()
        {
            bool own = false, found = false;
            foreach (T it in _host.Ask(PlaceRules.KitHeld).List(_host.Kit))
                if (_loot.NotMine(it)) found = true; else own = true;
            OwnKit = own; FoundKit = found;
        }

        private List<int> CareOf(Func<T, bool> want)
        {
            List<T> guns = _host.Guns();
            var l = new List<int>();
            for (int i = 0; i < guns.Count; i++) if (want(guns[i])) l.Add(i);
            return l;
        }








        private void RescueOwn()
        {
            var goods = new HashSet<T>();
            foreach (T l in _loot.All) if (l != null) goods.Add(l);
            foreach (T l in _loot.With) if (_host.Ask(PlaceRules.GoodsInside).Is(_host.Top(l))) goods.Add(l);
            var own = new List<T>();
            var holder = new Dictionary<T, T>();
            foreach (T l in goods)
                foreach (T c in _host.Kids(l, "倒下：战利品里自己的东西"))
                {
                    if (c == null || c == l || goods.Contains(c) || holder.ContainsKey(c) || _host.Pass(c)) continue;
                    T up = _host.Parent(c);
                    if (up == null || !goods.Contains(up)) continue;
                    own.Add(c);
                    holder[c] = up;
                }
            if (own.Count == 0) return;

            T bag = _host.Bag();
            if (bag != null && goods.Contains(bag)) bag = null;
            foreach (T x in own)
            {
                T c = x;
                _host.Try("战利品里自己的东西挪一件", () => RescueOne(c, holder[c], bag));
            }
        }

        private void RescueOne(T c, T up, T bag)
        {
            string id = _host.Id(c), inId = _host.Id(up);
            if (!_host.Ask(PlaceRules.RescueHolder).Is(up)) { _host.Say(EndSay.RescueOnGround, c, up, 0, id, inId); return; }


            int stripped = 0;
            Drop(_loot.With.Where(x => !_loot.Has(x) && MineTop(x) == c), null, x => { _loot.Forget(x); stripped++; }, null);
            if (stripped > 0) _host.Say(EndSay.RescueStripped, c, up, stripped, id, inId);
            string where;
            if (_host.Send(HomeRoutes.OwnInLoot, c, bag, out where) == HomeKind.Lost) { _host.Say(EndSay.RescueStuck, c, up, 0, id, inId); return; }
            _host.Say(EndSay.Rescued, c, up, 0, id, inId + "|" + where);
        }


        private IEnumerable<T> KeepsakeRoots() { return _host.Ask(PlaceRules.KeepsakeRoots).List().Concat(_loot.All).ToList(); }


        private int SendKeepsakes(IEnumerable<T> roots, string why, bool forgetStashed)
        {
            var found = new List<T>();
            foreach (T root in roots.ToList())
            {
                if (root == null) continue;
                foreach (T g in new[] { root }.Concat(_host.Kids(root, "倒下不丢的东西")))
                    if (g != null && _host.Keepsake(g) && !found.Contains(g)) found.Add(g);
            }
            int n = 0;
            foreach (T x in found)
            {
                T item = x;
                _host.Try("倒下不丢的送一件", () =>
                {
                    string id = _host.Id(item), where;
                    if (_host.Send(HomeRoutes.Keepsake, item, null, out where) == HomeKind.Lost) { _host.Say(EndSay.KeepsakeStuck, item, null, 0, id, why); return; }
                    n++;
                    if (forgetStashed) _host.ForgetStashed(item);
                    _host.Say(EndSay.KeepsakeSent, item, null, 0, id, why + "|" + where);
                });
            }
            return n;
        }





        private void SettleTaken()
        {
            foreach (T x in _taken.All().Select(e => e.Item).Concat(_taken.Waiting).ToList())
            {
                T it = x;
                if (it == null) continue;
                bool home = false;
                if (_host.Keepsake(it)) _host.Try("夺械：倒下不丢的送回店", () => home = SendKeepsakes(new[] { it }, _why, false) > 0);
                if (home) { _host.Say(EndSay.TakenHome, it, null, 0, null, null); continue; }
                _host.Try("夺械：销毁没夺回来的", () => _host.Say(EndSay.TakenGone, it, null, 0, _host.Id(it), _why));
                Drop(new[] { it }, null, null, null);
            }
            _taken.Clear();
            _host.TakenCleared();
        }








        private List<T> Drop(IEnumerable<T> items, Action<T> before, Action<T> done, Action<T, Exception> failed)
        {
            if (failed == null) failed = (x, e) => _host.Say(EndSay.DropFailed, x, null, 0, IdOf(x), e.GetType().Name);
            List<T> left = DropLoop.All(items.ToList(), before, _host.Destroy, done, failed).Where(x => !_host.Dead(x)).ToList();
            if (left.Count > 0) left = DropLoop.All(left, before, _host.Destroy, done, failed).Where(x => !_host.Dead(x)).ToList();
            var stuck = new List<T>();
            foreach (T x in left)
            {
                T it = x;
                bool off = false;
                _host.Try("丢不掉的从格子里拿出来", () => off = _host.Eject(it));
                _host.Say(EndSay.DropStuck, it, null, off ? 1 : 0, IdOf(it), null);
                if (!off) stuck.Add(it);
            }
            return stuck;
        }

        private string IdOf(T item)
        {
            string id = null;
            _host.Try("读物品编号", () => id = _host.Id(item));
            return id ?? "?";
        }


        private void LoseLoot(LootClear clear)
        {
            List<T> stuck = null;
            _host.Try("丢掉战利品", () => stuck = DestroyLoot());
            if (stuck == null) return;
            _loot.Clear(clear);
            _loot.Take(stuck);
        }





        private List<T> DestroyLoot()
        {
            var loose = new List<T>();
            foreach (T w in _loot.With)
            {
                T x = w;
                _host.Try("看跟着货来的在哪", () =>
                {
                    T top = MineTop(x);

                    if (top != null && _host.Parent(top) == null && !_loot.Has(x) && _host.Ask(PlaceRules.GoodsInside).Is(top)) loose.Add(x);
                });
            }
            List<T> stuck = Drop(_loot.All, _host.ForgetStashed, null, null);
            stuck.AddRange(Drop(loose, null, null, null));
            if (loose.Count > 0) _host.Say(EndSay.LooseLost, null, null, loose.Count, null, null);
            return stuck;
        }


        private T MineTop(T x)
        {
            T top = x, up = _host.Parent(x);
            while (up != null && !_loot.NotMine(up)) { top = up; up = _host.Parent(up); }
            return top;
        }





        public int LoseCarried()
        {
            List<T> all = _host.Ask(PlaceRules.LoseAll).List();
            if (all == null) return 0;
            T bag = _host.Bag() ?? _host.ChosenBag();
            all.Remove(bag);
            if (bag != null) all.Add(bag);
            _host.Remember(all);
            int lost = 0;
            string id = "?";
            Drop(all, x => { id = "?"; id = _host.Id(x); },
                x => { lost++; _host.Say(EndSay.GearLost, x, null, 0, id, null); },
                (x, e) => _host.Say(EndSay.GearFailed, x, null, 0, id, e.GetType().Name));
            return lost;
        }





        private void LeaveBag()
        {
            BagLeft = true;
            T bag = _host.Bag();
            if (bag == null && _host.Ask(PlaceRules.PackGone).Is(_host.ChosenBag())) bag = _host.ChosenBag();
            if (bag == null) { _host.Say(EndSay.NoBag, null, null, 0, null, null); return; }
            SendKeepsakes(new[] { bag }, "金蝉脱壳", true);
            var all = new List<T>();
            foreach (T g in _host.Kids(bag, "金蝉脱壳：背包里的")) if (g != null && g != bag && !all.Contains(g)) all.Add(g);
            all.Reverse();
            var goods = new HashSet<T>(all.Where(_loot.Has));
            foreach (T item in all)
            {
                _loot.Forget(item, TheftUndo.Hot | TheftUndo.Worth);
                _host.ForgetStashed(item);
            }
            int lost = 0;
            string id = "?";
            List<T> stuck = Drop(all, x => { id = "?"; id = _host.Id(x); },
                x => { lost++; _host.Say(EndSay.ShedLeft, x, null, 0, id, null); },
                (x, e) => _host.Say(EndSay.ShedFailed, x, null, 0, id, e.GetType().Name));
            _loot.Take(stuck.Where(goods.Contains));
            _host.Say(EndSay.ShedSum, null, null, lost, null, null);
        }





        private void TakeCut()
        {
            if (!_host.CutOn) return;
            T best = null;
            long worth = -1;
            foreach (T item in _loot.All)
            {
                if (!_host.Ask(PlaceRules.CutPick).Is(item)) continue;
                long v = _host.Worth(item);
                if (v > worth) { best = item; worth = v; }
            }
            if (best == null) { _host.Say(EndSay.NoCut, null, null, 0, null, null); return; }
            string id = _host.Id(best), name = _host.Name(best);
            if (_host.Box(best))
                foreach (T k in _host.Kids(best, "有人抽成：箱包里的"))
                {
                    T c = k;
                    if (c != null && _host.Parent(c) == best) _host.Try("有人抽成：箱包里的倒出来", () => _host.Spill(c));
                }
            _loot.Forget(best, TheftUndo.Hot);
            List<T> stuck = Drop(new[] { best }, null, null, null);
            if (stuck.Count > 0) { _loot.Take(stuck); return; }
            CutName = name;
            _host.Say(EndSay.Cut, best, null, worth, id, name);
        }
    }
}
