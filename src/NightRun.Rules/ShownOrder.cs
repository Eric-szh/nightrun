using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class ShownOrder
    {

        public struct Batch { public int From, Moves, Rest, To, Who; }

        private readonly Battle _truth;
        private readonly int _first;
        private readonly List<int> _queue = new List<int>();
        private readonly HashSet<int> _back = new HashSet<int>(), _front = new HashSet<int>();


        public IList<int> Queue { get { return _queue; } }
        public readonly List<Batch> Batches = new List<Batch>();


        public bool Back(int ev) { return _back.Contains(ev); }
        public bool Front(int ev) { return _front.Contains(ev); }


        public ShownOrder(Battle truth, int first, bool serial = false)
        {
            _truth = truth;
            _first = first;
            for (int ev = first; ev < truth.Events.Count; ev++) _queue.Add(ev);
            Bursts();
            if (!serial) Grunts();
        }


        public string Broken()
        {
            int last = -1;
            foreach (int ev in _queue)
            {
                if (_back.Contains(ev) || _front.Contains(ev)) continue;
                if (ev < last) return "第 " + ev + " 件没登记挪过，却排到了第 " + last + " 件后面";
                last = ev;
            }
            return null;
        }

        private BattleEvent At(int at) { return _truth.Events[_queue[at]]; }




        public Battle Frame(ShownTape tape, int n)
        {
            var played = new HashSet<int>();
            int top = -1;
            for (int i = 0; i < n && i < _queue.Count; i++)
            {
                played.Add(_queue[i]);
                top = Math.Max(top, _queue[i]);
            }

            int floor = _first - 1;
            var skipped = new List<int>();
            for (int ev = _first; ev <= top; ev++)
            {
                if (!played.Contains(ev))
                {
                    if (!_back.Contains(ev)) break;
                    skipped.Add(ev);
                }
                floor = ev;
            }
            Battle floorFrame = tape.At(floor);
            var ahead = new List<int>();
            for (int ev = floor + 1; ev <= top; ev++) if (played.Contains(ev)) ahead.Add(ev);
            if (skipped.Count == 0 && ahead.Count == 0) return floorFrame;

            Battle f = ShownTape.Own(floorFrame);
            for (int i = skipped.Count - 1; i >= 0; i--) tape.Changed(skipped[i]).Put(f, false);
            foreach (int ev in ahead) tape.Changed(ev).Put(f, true);
            return f;
        }




        public static bool Animated(EventType t)
        {
            switch (t)
            {
                case EventType.Moved: case EventType.MeleeHit: case EventType.MeleeMiss: case EventType.ShotHit: case EventType.ShotMiss:
                case EventType.ZapHit: case EventType.ZapMiss:
                case EventType.EnemyHit: case EventType.EnemyMiss: case EventType.Damaged: case EventType.ArmorHit: case EventType.TempSoak: case EventType.LinerSoak: case EventType.BleedTick:
                case EventType.UnitDown: case EventType.PlayerDown: case EventType.Emerged:
                case EventType.Surrendered: case EventType.Fled:

                case EventType.EnemyShotHit: case EventType.EnemyShotMiss: case EventType.EnemyShotVoid:
                case EventType.EnemyJammed: case EventType.EnemyJamCleared: case EventType.EnemyReloaded: case EventType.EnemyMisfire: case EventType.Misfire:
                case EventType.Shouted: case EventType.Warned: case EventType.Noise: case EventType.HeardNoise:

                case EventType.Jammed: case EventType.TurnedHostile: case EventType.Challenged:

                case EventType.AlarmRun: case EventType.AlarmRung: case EventType.Reinforced: case EventType.AlarmCut:
                case EventType.Returned:
                case EventType.LedgerSpawned:

                case EventType.Reacted: case EventType.Countered: case EventType.TrapSprung: case EventType.EnemyThrown:

                case EventType.DualShot: case EventType.FiredAgain: case EventType.DualStrike: case EventType.CqbStep: case EventType.Pried: case EventType.Crashed:
                case EventType.Ached:
                case EventType.ShelfTipped:
                case EventType.Knocked:
                case EventType.KickedBack:
                case EventType.HandShot: case EventType.HandThorn:
                case EventType.ShotgunBlast:
                case EventType.GrenadeBlast:
                case EventType.BandShot:

                case EventType.Stole: case EventType.Escaped: case EventType.Pushed: case EventType.Hobbled: case EventType.WindUpBroken:
                case EventType.Junk: case EventType.Rallied:
                case EventType.CarrierLeft:
                case EventType.ShutterRaised: case EventType.ShutterLowered:
                case EventType.LockPartOff: case EventType.LockLayerOpen: case EventType.LockPryFailed:
                case EventType.ShutterHit:
                case EventType.ShuttersFlipped:
                case EventType.DoorOrdered:
                case EventType.Thrown: case EventType.Lured:
                case EventType.HardCardFx:
                case EventType.AllyBeam: case EventType.Shifted:
                case EventType.AllyBlast: case EventType.AllyDrop:
                case EventType.GroundLaid: case EventType.GroundLifted: case EventType.GroundHit: case EventType.GroundGone:
                case EventType.GroundWorn:
                case EventType.PopperFired:
                case EventType.CaneHooked:
                case EventType.Linked:
                case EventType.Shattered:
                case EventType.Pinned: case EventType.Unpinned: case EventType.Struggled:
                case EventType.AttackBroken:
                case EventType.AllySaid:
                case EventType.FeatureFx:
                    return true;
                default: return false;
            }
        }

        public static bool IsBullet(BattleEvent e) { return e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss || EnemyBullet(e); }

        public static bool EnemyBullet(BattleEvent e) { return e.Type == EventType.EnemyShotHit || e.Type == EventType.EnemyShotMiss; }


        public static bool BurstResult(EventType t)
        {
            switch (t)
            {
                case EventType.Damaged: case EventType.StrayHit: case EventType.Pierced: case EventType.ArmorWorn: case EventType.ArmorHit: case EventType.TempSoak: case EventType.LinerSoak: case EventType.BleedStart:
                case EventType.UnitDown: case EventType.DownBleeding: case EventType.KnockedOut: case EventType.AimLost: case EventType.LightInjury:
                case EventType.HeavyInjury: case EventType.Revived: case EventType.PlayerDown: case EventType.Suppressed: case EventType.Feared: case EventType.Guarded: case EventType.LuckSaved:
                case EventType.StanceLost: case EventType.Cleared: case EventType.BossCleared: case EventType.ObjectiveDone: case EventType.Critical:
                case EventType.AllySaid: case EventType.AllyTaken:
                case EventType.Shielded:
                    return true;
            }
            return false;
        }


        public static bool BurstAlert(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.Shouted: case EventType.Warned: case EventType.TurnedHostile: case EventType.Witnessed: case EventType.HeardNoise:
                case EventType.Challenged: case EventType.Fled: case EventType.Surrendered:

                case EventType.FleeShuffled:

                case EventType.AlertRose: case EventType.AlertFell: case EventType.AlertSpotted: case EventType.InvestigateStart: case EventType.InvestigateEnd: case EventType.Lured:
                    return true;
                case EventType.Noise: return e.TargetId != NoiseKind.Gunshot;
            }
            return false;
        }




        private static bool NextStrike(EventType t) { return t == EventType.DualShot || t == EventType.FiredAgain || t == EventType.DualStrike || t == EventType.CqbStep; }


        private static bool Strikes(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.ShotHit: case EventType.ShotMiss: case EventType.ShotgunBlast: case EventType.Misfire: case EventType.ZapHit: case EventType.ZapMiss: case EventType.MeleeHit: case EventType.MeleeMiss: return true;
                default: return NextStrike(e.Type);
            }
        }


        private static bool StrikeResult(EventType t)
        {
            switch (t)
            {
                case EventType.Cleared: case EventType.BossCleared: case EventType.ObjectiveDone: return false;
                case EventType.Jammed: case EventType.Knocked: case EventType.Crashed: case EventType.KickedBack: case EventType.Ached: case EventType.Shattered: case EventType.WindUpBroken: case EventType.AttackBroken:
                case EventType.GroundWorn: case EventType.GroundGone: case EventType.ShutterHit:
                    return true;
                default: return BurstResult(t);
            }
        }





        public int StrikeEnd(int i)
        {
            if (!Strikes(At(i))) return -1;
            int last = i;

            bool his = true, reacted = false;
            for (int j = i + 1; j < _queue.Count && At(j).Type != EventType.RoundStart; j++)
            {
                BattleEvent n = At(j);
                bool strikes = Strikes(n) && n.UnitId == At(i).UnitId;
                if (n.Type == EventType.Reacted || n.Type == EventType.Countered) reacted = true;
                if (strikes && NextStrike(n.Type)) { his = true; reacted = false; }
                else if (strikes && IsBullet(n) && n.Amount > 0 && !reacted) his = true;
                if (his && (strikes || StrikeResult(n.Type))) last = j;
                else if (Acts(n) && !BurstAlert(n)) his = false;
            }
            return last;
        }


        private static bool Acts(BattleEvent n) { return Animated(n.Type) && n.Type != EventType.Noise && n.Type != EventType.FeatureFx; }





        public int ChargeAt(out int hit)
        {
            int run = -1;
            bool rang = false;
            for (int i = 0; i < _queue.Count; i++)
            {
                BattleEvent n = At(i);
                bool his = run < 0 || n.UnitId == At(run).UnitId;
                if (n.Type == EventType.Moved && run < 0) run = i;
                else if (his && (n.Type == EventType.MeleeHit || n.Type == EventType.MeleeMiss)) { hit = i; return run; }
                else if (n.Type == EventType.Noise && n.TargetId == NoiseKind.Thud) rang = true;
                else if (Breaks(n) && !(rang && n.Type != EventType.GuardShot) && !(his && NextStrike(n.Type))) break;
            }
            hit = -1;
            return -1;
        }

        private static bool Breaks(BattleEvent n) { return Acts(n) || BurstAlert(n) || n.Type == EventType.GuardShot || n.Type == EventType.RoundStart; }


        public int ActEnd()
        {
            int last = -1;
            for (int i = 0; i < _queue.Count && At(i).Type != EventType.RoundStart && At(i).Type != EventType.Reacted && At(i).Type != EventType.Countered && !BurstAlert(At(i)); i++)
                if (Animated(At(i).Type) || StrikeResult(At(i).Type)) last = i;
            return last;
        }




        private int Meant(int at)
        {
            return At(at).Type == EventType.EnemyShotHit && at + 1 < _queue.Count && At(at + 1).Type == EventType.Shielded ? At(at + 1).UnitId : At(at).TargetId;
        }






        public int BurstGroup(int i, bool skipAlerts, List<int> bullets, List<int> hands)
        {
            bullets.Clear(); hands.Clear();
            BattleEvent s = At(i);
            if (!IsBullet(s) || s.Amount != 0) return -1;
            bool enemy = EnemyBullet(s);
            int shooter = enemy ? s.UnitId : 0, target = enemy ? Meant(i) : s.TargetId, hand = -1, last = i;
            bool justDual = false, crossedDual = false;
            for (int j = i + 1; j < _queue.Count; j++)
            {
                BattleEvent n = At(j);
                if (IsBullet(n))
                {
                    if (EnemyBullet(n) != enemy || (enemy && n.UnitId != shooter)) break;
                    if (n.Amount == 0 && !justDual) break;

                    if (enemy && n.Amount > 0 && Meant(j) != target) break;
                    bullets.Add(j); hands.Add(hand);
                    last = j; justDual = false;
                    continue;
                }
                if (!enemy && n.Type == EventType.DualShot && !crossedDual)
                {

                    if (n.TargetId != target) break;
                    crossedDual = true; justDual = true; hand = n.Amount; target = n.TargetId; continue;
                }
                if (BurstResult(n.Type) || (n.Type == EventType.Noise && n.TargetId == NoiseKind.Gunshot)) continue;
                if (skipAlerts && BurstAlert(n)) continue;
                break;
            }
            if (bullets.Count == 0) return -1;
            return Tail(last);
        }

        private int Tail(int end)
        {
            while (end + 1 < _queue.Count && BurstResult(At(end + 1).Type)) end++;
            return end;
        }





        public int BlastFan(int i, List<int> fan)
        {
            fan.Clear();
            int need = At(i).Amount, shooter = At(i).UnitId;
            Unit by = _truth.Find(shooter);
            bool ours = by != null && by.IsAlly;
            for (int j = i + 1; j < _queue.Count && fan.Count < need; j++)
            {
                BattleEvent n = At(j);
                if (n.Type == EventType.Moved || n.Type == EventType.RoundStart || n.Type == EventType.ShotgunBlast) break;
                if (IsBullet(n) && EnemyBullet(n) != ours && n.UnitId == shooter) fan.Add(j);
            }
            return fan.Count == 0 ? -1 : Tail(fan[fan.Count - 1]);
        }


        private void Bursts()
        {
            var bullets = new List<int>();
            var hands = new List<int>();
            var carry = new List<int>();
            var fan = new List<int>();
            for (int i = 0; i < _queue.Count; i++)
            {
                bool blast = At(i).Type == EventType.ShotgunBlast;
                if (!blast && (!IsBullet(At(i)) || At(i).Amount != 0)) continue;
                int end = blast ? BlastFan(i, fan) : BurstGroup(i, true, bullets, hands), nx = NextHand(i, end < 0 ? Tail(i) : end);

                if (end < 0 && (nx >= 0 || carry.Count > 0 && !EnemyBullet(At(i)))) end = Tail(i);
                if (end < 0) continue;
                if (nx < 0 && carry.Count > 0) end = HandEnd(end);
                var keep = new List<int>();
                var later = new List<int>();
                for (int j = i; j <= end; j++) (BurstAlert(At(j)) ? later : keep).Add(_queue[j]);

                bool splitDual = nx >= 0;
                int removeTo = splitDual ? nx - 1 : end;
                for (int j = end + 1; j <= removeTo; j++) (BurstAlert(At(j)) ? later : keep).Add(_queue[j]);
                if (later.Count == 0 && carry.Count == 0) { i = end; continue; }
                foreach (int ev in later) _back.Add(ev);
                _queue.RemoveRange(i, removeTo - i + 1);
                _queue.InsertRange(i, keep);
                int at = i + keep.Count;
                if (splitDual) carry.AddRange(later);
                else
                {
                    _queue.InsertRange(at, carry);
                    at += carry.Count;
                    carry.Clear();
                    _queue.InsertRange(at, later);
                }
                i += keep.Count - 1;
            }
            _queue.AddRange(carry);
        }






        private int NextHand(int i, int end)
        {
            if (EnemyBullet(At(i))) return -1;
            int j = end + 1;
            while (j < _queue.Count && StillHand(At(j))) j++;
            if (j >= _queue.Count) return -1;
            BattleEvent next = At(j);
            bool barrel = next.Type == EventType.ShotgunBlast && At(i).Type == EventType.ShotgunBlast && next.UnitId == At(i).UnitId;
            return next.Type == EventType.DualShot || barrel ? j : -1;
        }


        private static bool StillHand(BattleEvent e)
        {
            return e.Type == EventType.Noise || e.Type == EventType.Jammed || e.Type == EventType.Misfire || BurstResult(e.Type) || BurstAlert(e)
                || !Animated(e.Type) && e.Type != EventType.RoundStart
                || IsBullet(e) && !EnemyBullet(e) && e.Amount > 0;
        }


        private int HandEnd(int end)
        {
            int last = end;
            for (int j = end + 1; j < _queue.Count && StillHand(At(j)); j++) if (IsBullet(At(j))) last = j;
            return last == end ? end : Tail(last);
        }



        private bool Grunt(int id) { return FoeTiers.Of(_truth.Find(id)).Mob; }


        private bool Ours(int id) { Unit u = _truth.Find(id); return u != null && u.IsAlly; }


        public bool GruntAct(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.EnemyHit: case EventType.EnemyMiss: case EventType.EnemyShotHit: case EventType.EnemyShotMiss:
                    return Ours(e.TargetId) && Grunt(e.UnitId);
                case EventType.EnemyShotVoid: case EventType.EnemyJammed: case EventType.EnemyJamCleared: case EventType.EnemyReloaded: case EventType.EnemyMisfire:
                    return Grunt(e.UnitId);
                default: return false;
            }
        }


        public bool GruntResult(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.Damaged: case EventType.ArmorHit: case EventType.TempSoak: case EventType.LinerSoak: case EventType.BleedStart:
                    return Ours(e.UnitId);
                default: return false;
            }
        }





        private void Grunts()
        {
            if (!_queue.Exists(ev => _truth.Events[ev].Type == EventType.RoundStart)) return;
            var who = new HashSet<int>();
            var moved = new HashSet<int>();
            var acted = new HashSet<int>();
            int i = 0;
            while (i < _queue.Count)
            {
                who.Clear(); moved.Clear(); acted.Clear();
                int j = i;
                for (; j < _queue.Count; j++)
                {
                    BattleEvent e = At(j);
                    if (e.Type == EventType.RoundStart) break;
                    if (!Animated(e.Type)) continue;
                    if (e.Type == EventType.Moved)
                    {

                        if (!Grunt(e.UnitId) || acted.Contains(e.UnitId) || !moved.Add(e.UnitId)) break;
                        who.Add(e.UnitId);
                    }
                    else if (GruntAct(e)) { acted.Add(e.UnitId); who.Add(e.UnitId); }
                    else if (acted.Count > 0 && (GruntResult(e) || e.Type == EventType.Noise)) { }
                    else break;
                }
                if (who.Count >= 2) Arrange(i, j, who.Count);
                i = Math.Max(j, i + 1);
            }
        }


        private void Arrange(int from, int to, int who)
        {
            var lead = new List<int>();
            var moves = new List<int>();
            var rest = new List<int>();
            List<int> into = lead;
            for (int k = from; k < to; k++)
            {
                BattleEvent e = At(k);
                if (Animated(e.Type)) into = e.Type == EventType.Moved ? moves : rest;
                if (into == moves && rest.Count > 0) _front.Add(_queue[k]);
                into.Add(_queue[k]);
            }
            var b = new Batch { From = from, Moves = from + lead.Count, Rest = from + lead.Count + moves.Count, To = to, Who = who };
            lead.AddRange(moves);
            lead.AddRange(rest);
            for (int k = 0; k < lead.Count; k++) _queue[from + k] = lead[k];
            Batches.Add(b);
        }
    }
}
