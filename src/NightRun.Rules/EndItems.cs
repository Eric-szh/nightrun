using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{

    public enum EndSay
    {
        PassesTaken, AbandonGoods, RescueOnGround, RescueStripped, RescueStuck, Rescued, LooseLost,
        KeepsakeStuck, KeepsakeSent, TakenHome, TakenGone,
        NoBag, ShedLeft, ShedFailed, ShedSum, NoCut, Cut, AddedLeft, AddedStuck, GearLost, GearFailed, DropFailed, DropStuck, LeftLost,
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

        bool AuthorKeeps(T item);

        bool Box(T item);

        bool LeftInBox(T item);

        List<T> BoxLeft();

        List<T> LeftBehind();

        List<T> Fixed();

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

        bool Spill(T item);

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

        private readonly bool _ask;

        private readonly Dictionary<T, bool> _asked = new Dictionary<T, bool>();

        private readonly HashSet<T> _home = new HashSet<T>();
        private int _homeAll, _homeOut;

        private readonly Dictionary<T, long> _takenWorth = new Dictionary<T, long>();
        private HashSet<object> _before = new HashSet<object>(), _dropped = new HashSet<object>();
        private int _captureDropped, _captureFound, _found, _out, _abandonFound;

        public EndItems(string why, bool ask, LootBook<T> loot, TakenBook<T> taken, IEndHost<T> host)
        {
            _why = why; _ask = ask; _loot = loot; _taken = taken; _host = host;
            AbandonLost = -1;
        }


        public int AbandonLost { get; private set; }

        public int LostGear { get; private set; }

        public string CutName { get; private set; }

        public bool BagLeft { get; private set; }

        public IReadOnlyList<string> LeftNames { get { return _leftNames; } }
        private readonly List<string> _leftNames = new List<string>();

        public bool OwnKit { get; private set; }
        public bool FoundKit { get; private set; }


        public long HomeStolen { get; private set; }

        public bool SentHome(Func<T, bool> want) { return _home.Any(want); }


        public int Found(LossCount loss) { return loss == LossCount.Abandoned ? _abandonFound : _found; }


        public int Lost(LossCount loss)
        {
            switch (loss)
            {
                case LossCount.Nothing: return 0;
                case LossCount.Abandoned: return AbandonLost;
                case LossCount.OutOnly: return _out - _homeOut;
                case LossCount.Everything: return _found - _homeAll;
                default: throw new ArgumentOutOfRangeException("loss");
            }
        }


        public void CaptureDropped(int lost, int found) { _captureDropped = lost; _captureFound = found; }


        public bool Do(EndStep s)
        {
            switch (s)
            {
                case EndStep.GatePasses: TakePasses(); return true;
                case EndStep.DropFixed: Drop(_host.Fixed(), _host.ForgetStashed, null, null); return true;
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

                    _homeAll = _loot.LiveGroups(false, _host.Pass).Except(_loot.LiveGroups(false, NotLost)).Count();
                    _homeOut = _loot.LiveGroups(true, _host.Pass).Except(_loot.LiveGroups(true, NotLost)).Count();
                    return true;
                case EndStep.LeftBehind: LoseLeft(); return true;
                case EndStep.Shed: LeaveBag(); return true;
                case EndStep.CareAll: _host.WriteCare(CareOf(x => true)); return true;
                case EndStep.CareOwn: _host.WriteCare(CareOf(x => !_loot.NotMine(x))); return true;
                case EndStep.CareNone: _host.WriteCare(new List<int>()); return true;
                case EndStep.Cut: TakeCut(); return true;
                case EndStep.Kit: _host.Try("看手术工具", LookKit); return true;
                case EndStep.BoxKeepsakes: SendKeepsakes(KeptOf(_host.BoxLeft(), _host.Keepsake), _why, true); return true;
                case EndStep.GroundKeepsakes:
                {

                    List<T> found = KeptOf(_host.Ask(PlaceRules.KeepsakeOnGround).List(), Keeps);
                    found.AddRange(KeptOf(KeepsakeRoots(), x => Keeps(x) && WouldLose(x)).Where(x => !found.Contains(x)));
                    SendKeepsakes(found, "倒下投保", true);
                    return true;
                }
                case EndStep.Keepsakes: SendKeepsakes(KeptOf(KeepsakeRoots(), Keeps), "倒下没投保", true); return true;
                case EndStep.LoseGear:
                    _host.Try("丢掉自己的装备：带着的", () => LostGear = LoseCarried());
                    _host.Try("丢掉自己的装备：别的房间地上的", () => LostGear += _host.DropStashed("倒下没投保"));
                    return true;
                default: return false;
            }
        }




        private void TakePasses()
        {
            HashSet<T> found = Passes();
            Drop(found, it => { _loot.Forget(it); _host.ForgetStashed(it); }, null, null);
            if (found.Count > 0) _host.Say(EndSay.PassesTaken, null, null, found.Count, null, null);
        }


        private HashSet<T> Passes()
        {
            var found = new HashSet<T>(_loot.All.Where(x => x != null && _host.Pass(x)));
            found.UnionWith(_host.Ask(PlaceRules.GatePass).List(_host.Pass));
            return found;
        }

        private void CountAbandoned()
        {


            HashSet<object> all = _loot.LiveGroups(false, _host.Pass);
            AbandonLost = LootBook<T>.SettleCount(all, _loot.LiveGroups(false, _host.LeftInBox), _loot.LiveGroups(true, _host.Pass)) + _captureDropped;
            foreach (T x in _taken.All().Select(e => e.Item).Concat(_taken.Waiting))
                if (x != null && !_host.Keepsake(x))
                    foreach (T k in new[] { x }.Concat(_host.Kids(x, "倒下不丢的东西"))) if (k != null) _takenWorth[k] = _loot.WorthIn(k);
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


        private bool AuthorSays(T item)
        {
            bool yes;
            return _asked.TryGetValue(item, out yes) ? yes : _ask && AskAuthor(item);
        }

        private bool AskAuthor(T item)
        {
            bool yes;
            if (!_asked.TryGetValue(item, out yes)) _asked[item] = yes = _host.AuthorKeeps(item);
            return yes;
        }


        private bool Keeps(T item) { return _host.Keepsake(item) || AuthorSays(item); }


        private bool NotLost(T item) { return _host.Pass(item) || _home.Contains(item); }


        private bool WouldLose(T item) { return _loot.NotMine(item) || (AuthorSays(item) && _host.Kids(item, "倒下不丢的东西").Any(_loot.NotMine)); }


        private List<T> KeptOf(IEnumerable<T> roots, Func<T, bool> keeps)
        {
            var found = new List<T>();
            var seen = new HashSet<T>();
            foreach (T root in roots.ToList())
            {
                if (root == null || _host.Dead(root)) continue;
                foreach (T g in new[] { root }.Concat(_host.Kids(root, "倒下不丢的东西")))
                    if (g != null && seen.Add(g) && !_host.Dead(g) && keeps(g)) found.Add(g);
            }
            return found;
        }




        private List<T> KeptWith(T item)
        {
            var l = new List<T> { item };
            foreach (T k in _host.Kids(item, "倒下不丢的东西")) if (k != null && k != item && Rides(k, item)) l.Add(k);
            return l;
        }


        private bool Rides(T item, T top)
        {
            T x = item;
            while (x != null && x != top)
            {
                if (Keeps(x)) { x = _host.Parent(x); continue; }
                T up = _host.Parent(x);
                while (up != null && up != top && !AuthorSays(up)) up = _host.Parent(up);
                if (up == null || !AuthorSays(up)) return false;
                x = up;
            }
            return x != null;
        }





        private int SendKeepsakes(List<T> found, string why, bool forgetStashed)
        {
            int n = 0;
            if (found.Count == 0) return n;
            var picked = new HashSet<T>(found);
            found = found.Where(x => !InsideOf(x, picked)).ToList();
            HashSet<object> all = _loot.LiveGroups(false, NotLost), outs = _loot.LiveGroups(true, NotLost);
            var home = new List<T>();
            foreach (T x in found)
            {
                T item = x;
                _host.Try("倒下不丢的送一件", () =>
                {
                    string id = _host.Id(item), where;

                    List<T> with = _ask ? KeptWith(item) : new List<T>();
                    long stolen = with.Sum(k => _loot.WorthIn(k));
                    if (_host.Send(HomeRoutes.Keepsake, item, null, out where) == HomeKind.Lost) { _host.Say(EndSay.KeepsakeStuck, item, null, 0, id, why); return; }
                    n++;
                    home.AddRange(with);
                    HomeStolen += stolen;
                    if (forgetStashed) _host.ForgetStashed(item);
                    _host.Say(EndSay.KeepsakeSent, item, null, 0, id, why + "|" + where);
                });
            }
            if (home.Count == 0) return n;
            _home.UnionWith(home);
            all.ExceptWith(_loot.LiveGroups(false, NotLost));
            outs.ExceptWith(_loot.LiveGroups(true, NotLost));
            _homeAll += all.Count;
            _homeOut += outs.Count;
            foreach (T x in home) _loot.Forget(x);
            return n;
        }


        private bool InsideOf(T item, HashSet<T> these)
        {
            for (T up = _host.Parent(item); up != null; up = _host.Parent(up)) if (these.Contains(up) && Rides(item, up)) return true;
            return false;
        }






        private void SettleTaken()
        {
            foreach (T x in _taken.Waiting) if (x != null && !_host.Keepsake(x)) _asked[x] = true;
            foreach (T x in _taken.All().Select(e => e.Item).Concat(_taken.Waiting).ToList())
            {
                T it = x;
                if (it == null) continue;
                bool home = false;

                long worth = _takenWorth.Count == 0 ? 0 : new[] { it }.Concat(_host.Kids(it, "倒下不丢的东西")).Where(k => k != null && !_host.Dead(k)).Distinct().Sum(k => _takenWorth.TryGetValue(k, out long w) ? w : 0);
                if (!_host.Dead(it) && (_host.Keepsake(it) || AskAuthor(it))) _host.Try("夺械：倒下不丢的送回店", () => home = SendKeepsakes(new List<T> { it }, _why, false) > 0);
                if (home) HomeStolen += worth;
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
            if (bag != null && _home.Contains(bag)) bag = null;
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





        private void LoseLeft()
        {
            List<T> left = _host.LeftBehind();
            if (left.Count == 0) return;
            SendKeepsakes(KeptOf(left, Keeps), "留在别的房间", true);
            left.RemoveAll(x => Keeps(x));
            foreach (T x in left) { T it = x; string name = null; _host.Try("取名字", () => name = _host.Name(it)); _leftNames.Add(name ?? IdOf(it)); }
            var goods = new HashSet<T>();
            foreach (T x in left)
                foreach (T g in new[] { x }.Concat(_host.Kids(x, "留在别的房间的：里面的")).ToList())
                {
                    if (g == null) continue;
                    if (_loot.Has(g)) goods.Add(g);
                    _loot.Forget(g, TheftUndo.Hot | TheftUndo.Worth);
                    _host.ForgetStashed(g);
                }
            string id = "?";
            List<T> stuck = Drop(left, x => id = IdOf(x), x => _host.Say(EndSay.LeftLost, x, null, 0, id, null), null);
            _loot.Take(stuck.Where(goods.Contains));
        }





        private void LeaveBag()
        {
            BagLeft = true;
            T bag = _host.Bag();
            if (bag == null && _host.Ask(PlaceRules.PackGone).Is(_host.ChosenBag())) bag = _host.ChosenBag();
            if (bag == null) { _host.Say(EndSay.NoBag, null, null, 0, null, null); return; }
            SendKeepsakes(KeptOf(new[] { bag }, Keeps), "金蝉脱壳", true);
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
            T best = CutPick(null);
            if (best == null) { _host.Say(EndSay.NoCut, null, null, 0, null, null); return; }
            long worth = _host.Worth(best);
            string id = _host.Id(best), name = _host.Name(best);
            foreach (T k in CutLeaves(best))
            {
                LeaveFirst(k, best);
            }
            _loot.Forget(best, TheftUndo.Hot);
            List<T> stuck = Drop(new[] { best }, null, null, null);
            if (stuck.Count > 0) { _loot.Take(stuck); return; }
            CutName = name;
            _host.Say(EndSay.Cut, best, null, worth, id, name);
        }

        private T CutPick(ICollection<T> gone)
        {
            T best = null;
            long worth = -1;
            PlaceQuery<T> pick = _host.Ask(PlaceRules.CutPick);
            foreach (T item in _loot.All)
            {
                if (gone != null && gone.Contains(item) || !pick.Is(item)) continue;
                long v = _host.Worth(item);
                if (v > worth) { best = item; worth = v; }
            }
            return best;
        }





        public HashSet<T> WouldLose()
        {
            var lose = new HashSet<T>();
            foreach (T x in _host.LeftBehind())
                if (!Keeps(x)) { lose.Add(x); lose.UnionWith(_host.Kids(x, "留在别的房间的：里面的")); }
            lose.UnionWith(Passes());
            T best = _host.CutOn ? CutPick(lose) : null;
            if (best != null) { lose.Add(best); lose.UnionWith(_host.Kids(best, "有人抽成：里面的")); }
            return lose;
        }


        private List<T> CutLeaves(T best)
        {
            if (!_host.Box(best)) return Added(best);
            return _host.Kids(best, "有人抽成：里面的").Where(x => x != null && x != best && _host.Parent(x) == best).ToList();
        }


        private List<T> Added(T item)
        {
            List<T> kids = _host.Kids(item, "整件里面的").Where(x => x != null && x != item).ToList();
            var off = new HashSet<T>(_loot.NotPart(item, kids, x => _host.Kids(x, "整件里装上去的")));
            return kids.Where(x => off.Contains(x) && !off.Contains(_host.Parent(x))).ToList();
        }




        public void LeaveAdded(T gone) { foreach (T k in Added(gone)) LeaveFirst(k, gone); }


        private void LeaveFirst(T c, T gone)
        {
            string id = _host.Id(c), where = null;
            T bag = _host.Bag();
            bool down = false;
            _host.Try("整件没了之前：里面的取出来", () => down = _host.Spill(c));
            if (!down && _host.Send(HomeRoutes.OwnInLoot, c, bag == gone ? null : bag, out where) == HomeKind.Lost) { _host.Say(EndSay.AddedStuck, c, gone, 0, id, null); return; }
            _host.Say(EndSay.AddedLeft, c, gone, 0, id, where);
        }
    }
}
