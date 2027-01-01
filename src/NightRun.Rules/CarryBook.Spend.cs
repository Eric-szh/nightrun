using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class SpendRule
    {
        public readonly string Name;
        public readonly PlaceRule Place;
        public readonly bool Pull;
        public readonly BookSay Done;
        public readonly BookSay Elsewhere;
        public SpendRule(string name, PlaceRule place, bool pull, BookSay done, BookSay elsewhere) { Name = name; Place = place; Pull = pull; Done = done; Elsewhere = elsewhere; }
    }

    public static class SpendRules
    {
        private const bool Pull = true, Destroy = false;

        public static readonly SpendRule Used = new SpendRule("Used", null, Destroy, BookSay.Used, BookSay.Used);

        public static readonly SpendRule Given = new SpendRule("Given", PlaceRules.GiveOne, Destroy, BookSay.Given, BookSay.GivenElsewhere);

        public static readonly SpendRule Stolen = new SpendRule("Stolen", PlaceRules.Stealable, Pull, BookSay.Stolen, BookSay.StolenElsewhere);
    }

    public sealed partial class CarryBook<T>
    {



        public bool StartWith(T item)
        {
            ItemKind kind;
            int key, units;
            if (!_host.Count(item, out kind, out key, out units)) return false;
            if (key >= 0)
            {
                AddRounds(key, units, false);
                Stack(_ammoStacks, key).Add(item);
            }
            else
            {
                AddItems(kind, units, false);
                Stack(_itemStacks, kind).Add(item);
            }
            return true;
        }


        public void StartSet()
        {
            Loadout lo = _trip();
            Array.Copy(lo.Items, _itemsAtStart, ItemKinds.Count);
            foreach (KeyValuePair<int, int> kv in lo.Ammo) _ammoAtStart[kv.Key] = kv.Value;
        }


        public void FilledAtDoor(int key, int rounds)
        {
            AddRounds(key, -rounds, false);
            SpendRounds(key, rounds);
        }




        public bool Split(T from, T piece, out ItemKind kind, out int key)
        {
            kind = default(ItemKind); key = -1;
            foreach (KeyValuePair<ItemKind, List<T>> kv in _itemStacks)
            {
                if (!kv.Value.Contains(from)) continue;
                if (!kv.Value.Contains(piece)) kv.Value.Add(piece);
                if (kv.Key != ItemKind.SmellingSalts) _host.Hook(piece, kv.Key);
                kind = kv.Key;
                return true;
            }
            foreach (KeyValuePair<int, List<T>> kv in _ammoStacks)
            {
                if (!kv.Value.Contains(from)) continue;
                if (!kv.Value.Contains(piece)) kv.Value.Add(piece);
                key = kv.Key;
                return true;
            }
            return false;
        }


        public void Poured(T empty)
        {
            if (empty == null) return;
            foreach (KeyValuePair<int, List<T>> kv in _ammoStacks)
                if (kv.Value.Remove(empty)) return;
        }


        public void Drained(T bottle, ItemKind kind)
        {
            List<T> stacks;
            if (bottle == null || !_itemStacks.TryGetValue(kind, out stacks) || !stacks.Remove(bottle)) return;
            _itemsAtStart[(int)kind]--;
            _host.Say(BookSay.BottleOut, bottle, 0, (int)kind, null);
        }


        public void Recount(T stack, ItemKind kind)
        {
            Loadout lo = _trip();
            if (stack == null || lo == null || kind == ItemKind.Food || kind == ItemKind.Water || Substances.Is(kind) || !Has(stack)) return;
            Battle b = _room();
            int have = b != null && !b.IsOver ? b.Hero.Items[(int)kind] : lo.Items[(int)kind];
            int more = _host.Units(stack) - have;
            if (more <= 0) return;
            AddItems(kind, more, true);
            _itemsAtStart[(int)kind] += more;
            _host.Say(BookSay.Recounted, stack, more, have, null);
        }




        public bool Has(T item, ItemKind kind)
        {
            List<T> stacks;
            return item != null && _itemStacks.TryGetValue(kind, out stacks) && stacks.Contains(item);
        }


        public ItemKind? KindOf(T item)
        {
            foreach (KeyValuePair<ItemKind, List<T>> kv in _itemStacks) if (kv.Value.Contains(item)) return kv.Key;
            return null;
        }


        public bool Knows(ItemKind kind) { return _itemStacks.ContainsKey(kind); }


        public bool Any(ItemKind kind, PlaceRule place)
        {
            List<T> stacks;
            return _itemStacks.TryGetValue(kind, out stacks) && stacks.Exists(_host.Ask(place).Is);
        }





        public T SpendOne(ItemKind kind, T picked, SpendRule how, out T from)
        {
            from = null;
            List<T> stacks;
            _itemStacks.TryGetValue(kind, out stacks);
            if (how.Place == null)
            {
                _itemsAtStart[(int)kind]--;
                _host.Say(how.Done, picked, 0, (int)kind, null);
                if (_host.Units(picked) <= 1 && stacks != null) stacks.Remove(picked);
                _host.TakeUnits(picked, 1);
                return from = picked;
            }
            if (stacks == null) return null;
            PlaceQuery<T> here = _host.Ask(how.Place);
            int pick = picked != null ? stacks.IndexOf(picked) : -1;
            for (int j = -1; j < stacks.Count; j++)
            {
                int i = j < 0 ? pick : j;
                if (i < 0 || (j >= 0 && j == pick)) continue;
                T item = stacks[i], taken = item;
                if (!here.Is(item)) continue;
                int have = _host.Units(item);
                if (how.Pull)
                {
                    taken = have > 1 ? PullPart(stacks, item) : PullWhole(stacks, i);
                    if (taken == null) return null;
                }
                else
                {
                    if (have <= 1) stacks.RemoveAt(i);
                    _host.TakeUnits(item, 1);
                }
                _itemsAtStart[(int)kind]--;
                _host.Say(how.Done, item, have, (int)kind, null);
                from = item;
                return taken;
            }
            _host.Say(how.Elsewhere, null, 0, (int)kind, null);
            return null;
        }

        private T PullPart(List<T> stacks, T item)
        {
            T part = _host.PullOne(item);
            if (part != null) stacks.Remove(part);
            return part;
        }


        private T PullWhole(List<T> stacks, int at)
        {
            T item = stacks[at];
            _host.BeforePull(item);
            stacks.RemoveAt(at);
            T got = _host.PullOne(item);
            if (got == null) stacks.Insert(at, item);
            return got;
        }




        public void SpendRounds(int key, int rounds)
        {
            int start;
            if (rounds <= 0 || !_ammoAtStart.TryGetValue(key, out start) || start <= 0) return;
            int took = TakeRounds(key, Math.Min(rounds, start), true, "换弹用掉");
            _ammoAtStart[key] = Math.Max(0, start - took);
            if (took < rounds) _host.Say(BookSay.RoundsShort, null, rounds, key, took.ToString());
        }


        public void GiveBackRounds(int key, int rounds, T item)
        {
            StartRounds(key, rounds);
            if (item != null) Stack(_ammoStacks, key).Add(item);
        }


        public void LoseRounds(int key, int rounds)
        {
            Battle b = _room();
            Loadout lo = _trip();
            AddRounds(b != null && !b.IsOver ? b.Hero.Ammo : lo != null ? lo.Ammo : null, key, -rounds);
            if (b != null && !b.IsOver) Told();
        }


        public int TopUp(int key, int rounds, Func<T, int, int> fill)
        {
            List<T> stacks;
            if (!_ammoStacks.TryGetValue(key, out stacks)) return rounds;
            PlaceQuery<T> here = _host.Ask(PlaceRules.RoundsTopUp);
            foreach (T item in stacks)
            {
                if (rounds <= 0) break;
                if (item == null || _host.Units(item) > 1 || !here.Is(item)) continue;
                rounds -= fill(item, rounds);
            }
            return rounds;
        }


        public T NextRounds(int key)
        {
            int at = NextRounds(key, false);
            return at < 0 ? null : _ammoStacks[key][at];
        }

        private int NextRounds(int key, bool say)
        {
            List<T> stacks = _ammoStacks[key];
            PlaceQuery<T> here = _host.Ask(PlaceRules.AmmoNext);
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i] == null) continue;
                if (here.Is(stacks[i])) return i;
                if (say) _host.Say(BookSay.RoundsElsewhere, stacks[i], 0, key, null);
            }
            return -1;
        }





        private int TakeRounds(int key, int rounds, bool here, string word)
        {
            List<T> stacks;
            if (rounds <= 0 || !_ammoStacks.TryGetValue(key, out stacks)) return 0;
            int asked = rounds;
            while (rounds > 0)
            {
                int i = here ? NextRounds(key, true) : stacks.FindIndex(x => x != null);
                if (i < 0) break;
                T item = stacks[i];
                string id = _host.Id(item);
                if (!string.IsNullOrEmpty(id)) _ammoIds[key] = id;
                int have = _host.Rounds(item);
                if (have <= 0)
                {
                    stacks.RemoveAt(i);
                    _host.Say(BookSay.RoundsEmpty, item, 0, key, null);
                    continue;
                }
                if (have <= rounds)
                {
                    stacks.RemoveAt(i);
                    _host.TakeUnits(item, _host.Units(item));
                    rounds -= have;
                    _host.Say(BookSay.RoundsGone, item, have, key, word);
                    continue;
                }
                if (_host.TakeRounds(item, rounds, key))
                {
                    stacks.RemoveAt(i);
                    _host.TakeUnits(item, _host.Units(item));
                }
                _host.Say(BookSay.RoundsTaken, item, rounds, key, word);
                rounds = 0;
            }
            if (rounds > 0 && here) _host.Say(BookSay.RoundsMissing, null, rounds, key, null);
            return asked - rounds;
        }




        public List<KeyValuePair<T, int>> Owed()
        {
            Loadout lo = _trip();
            var all = new List<KeyValuePair<T, int>>();
            for (int k = 0; k < ItemKinds.Count; k++) all.AddRange(Owed((ItemKind)k, _itemsAtStart[k] - lo.Items[k]));
            return all;
        }

        private List<KeyValuePair<T, int>> Owed(ItemKind kind, int left)
        {
            var list = new List<KeyValuePair<T, int>>();
            List<T> stacks;
            if (left <= 0 || !_itemStacks.TryGetValue(kind, out stacks)) return list;
            foreach (T item in stacks)
            {
                if (left <= 0) break;
                if (item == null) continue;
                int take = Math.Min(_host.Units(item), left);
                left -= take;
                list.Add(new KeyValuePair<T, int>(item, take));
            }
            return list;
        }





        public void Settle()
        {
            Loadout lo = _trip();
            for (int k = 0; k < ItemKinds.Count; k++)
            {
                int used = _itemsAtStart[k] - lo.Items[k], took = 0;
                if (used <= 0 || !_itemStacks.ContainsKey((ItemKind)k)) continue;
                foreach (KeyValuePair<T, int> o in Owed((ItemKind)k, used))
                {
                    _host.TakeUnits(o.Key, o.Value);
                    took += o.Value;
                }
                _host.Say(BookSay.ItemsSettled, null, used, k, took.ToString());
            }
            foreach (KeyValuePair<int, int> kv in _ammoAtStart)
            {
                int left;
                lo.Ammo.TryGetValue(kv.Key, out left);
                int used = kv.Value - left;
                if (used <= 0) continue;
                int took = TakeRounds(kv.Key, used, false, "一趟结束扣掉");
                _host.Say(BookSay.RoundsSettled, null, used, kv.Key, took.ToString());
            }
        }




        public void SetCasings(int have, Battle room)
        {
            Loadout lo = _trip();
            if (lo != null) lo.Items[(int)ItemKind.Casing] = have;
            if (room != null) { room.Hero.Items[(int)ItemKind.Casing] = have; Told(); }
        }




        public T CellAt(int pick) { return pick < 0 || pick >= _cellPool.Count ? null : _cellPool[pick]; }


        public T TakeCell(int pick)
        {
            T cell = CellAt(pick);
            if (cell != null) _cellPool.RemoveAt(pick);
            return cell;
        }


        public void AddCell(T cell) { _cellPool.Add(cell); }

#if !NR_RELEASE



        public void DevPut(T item, ItemKind kind, int key) { if (key >= 0) Stack(_ammoStacks, key).Add(item); else Stack(_itemStacks, kind).Add(item); }


        public void DevLoad(int[] itemsAtStart, Dictionary<int, int> ammoAtStart, Dictionary<int, string> ammoIds, List<T> cells, IEnumerable<T> away)
        {
            Array.Copy(itemsAtStart, _itemsAtStart, ItemKinds.Count);
            foreach (KeyValuePair<int, int> kv in ammoAtStart) _ammoAtStart[kv.Key] = kv.Value;
            foreach (KeyValuePair<int, string> kv in ammoIds) _ammoIds[kv.Key] = kv.Value;
            _cellPool.AddRange(cells);
            _cellsAway.UnionWith(away);
        }


        public IEnumerable<T> DevAway { get { return _cellsAway; } }
#endif
    }
}
