using System;
using System.Collections.Generic;

namespace NightRun.Rules
{












    public sealed partial class Battle
    {

        private HashSet<int> _missingFound = new HashSet<int>();


        public bool MissingKnown(int id) { return _missingFound.Contains(id); }




        private void SetupChains(RoomPlacement pl, Unit[] who)
        {
            if (pl == null || pl.People == null) return;
            for (int i = 0; i < who.Length; i++)
            {
                Unit u = who[i];
                PlacedPerson pp = pl.People[i];
                if (u == null) continue;
                if (u.Trait == Trait.Watch)
                {
                    Unit partner = ByOrigin(pl, who, pp.Watch);
                    if (partner == null || partner == u) { u.Trait = Trait.Look; continue; }
                    u.WatchId = partner.Id;
                    u.WatchPost = partner.Pos;
                    u.WatchAway = pp.Away;
                    int cycle = RoomPlacement.WatchCycle(Cfg);
                    u.WatchPhase = ((pp.Phase % cycle) + cycle) % cycle;
                    u.Facing = WatchFacing(u, (u.WatchPhase + cycle - 1) % cycle);
                    u.Patrol = null;
                }
                else if (u.Trait == Trait.Check)
                {
                    Pos[] loop = ChainBatch.LoopCells(pp.Loop);
                    int idx = loop == null ? -1 : Array.IndexOf(loop, u.Pos);
                    if (idx < 0) { u.Trait = Trait.Look; continue; }
                    u.CheckLoop = loop;
                    u.CheckIdx = idx;
                    var ids = new List<int>();
                    var posts = new List<Pos>();
                    if (pp.Checks != null)
                        foreach (Pos o in pp.Checks)
                        {
                            Unit t = ByOrigin(pl, who, o);
                            if (t == null || t == u) continue;
                            ids.Add(t.Id); posts.Add(t.Pos);
                        }
                    u.CheckIds = ids.ToArray();
                    u.CheckPosts = posts.ToArray();
                    u.Patrol = null;

                    u.Facing = DirUtil.Toward(u.Pos, loop[(idx + 1) % loop.Length], u.Facing);
                }
            }
        }

        private static Unit ByOrigin(RoomPlacement pl, Unit[] who, Pos origin)
        {
            for (int j = 0; j < pl.People.Length && j < who.Length; j++) if (pl.People[j].Origin == origin) return who[j];
            return null;
        }


        private void ChainsStart(RoomMemory mem)
        {
            foreach (Unit u in Units) if (!u.IsAlly) u.Post = u.Pos;
            _missingFound = new HashSet<int>();
            if (mem != null && mem.MissingFound != null) _missingFound.UnionWith(mem.MissingFound);
        }

        private void ChainsCopy(Battle o) { _missingFound = new HashSet<int>(o._missingFound); _goneUnits = o._goneUnits; }

        private void ChainsRemember(RoomMemory m) { m.MissingFound = new HashSet<int>(_missingFound); }




        public Dir WatchFacing(Unit u, int phase)
        {
            return phase < Cfg.WatchLookRounds ? DirUtil.Toward(u.Pos, u.WatchPost, u.Facing) : u.WatchAway;
        }

        private bool Watcher(Unit u) { return u.Trait == Trait.Watch && u.WatchId > 0; }
        private bool Checker(Unit u) { return u.Trait == Trait.Check && u.CheckLoop != null; }


        internal bool PlanChain(Unit u)
        {
            if (u.Mood != Mood.Unaware) return false;
            if (Watcher(u))
            {
                u.Intent = new Intent { Kind = IntentKind.None, Dest = u.Pos };
                u.HasNextFacing = true;
                u.NextFacing = WatchFacing(u, u.WatchPhase);
                return true;
            }
            if (Checker(u))
            {
                u.HasNextFacing = false;
                List<Pos> s = CheckSteps(u);
                u.Intent = new Intent { Kind = IntentKind.None, Dest = s.Count > 0 ? s[s.Count - 1] : u.Pos };
                return true;
            }
            return false;
        }


        private bool ActChain(Unit u)
        {
            if (u.Mood != Mood.Unaware) return false;

            if (Watcher(u) && FacingPartner(u)) WatchCheck(u);
            if (u.LureRound == Round && u.LureRound > 0)
            {
                u.Facing = DirUtil.Toward(u.Pos, u.LureAt, u.Facing);
                u.HasNextFacing = false;
                u.LureRound = 0;
                if (Watcher(u)) AdvanceWatch(u);
                return true;
            }
            if (Watcher(u))
            {
                u.Facing = WatchFacing(u, u.WatchPhase);
                u.HasNextFacing = false;
                AdvanceWatch(u);
                return true;
            }
            if (Checker(u)) { CheckWalk(u); return true; }
            return false;
        }


        private bool FacingPartner(Unit u) { return u.Facing == DirUtil.Toward(u.Pos, u.WatchPost, u.Facing); }


        private void PruneChains(HashSet<int> removed)
        {
            if (removed == null || removed.Count == 0) return;
            foreach (Unit u in Units)
            {
                if (u.IsAlly) continue;
                if (u.Trait == Trait.Watch && removed.Contains(u.WatchId)) { u.Trait = Trait.Look; u.WatchId = 0; u.HasNextFacing = false; }
                if (u.Trait == Trait.Check && u.CheckIds != null)
                {
                    var ids = new List<int>();
                    var posts = new List<Pos>();
                    for (int k = 0; k < u.CheckIds.Length; k++)
                        if (!removed.Contains(u.CheckIds[k])) { ids.Add(u.CheckIds[k]); posts.Add(u.CheckPosts[k]); }
                    u.CheckIds = ids.ToArray();
                    u.CheckPosts = posts.ToArray();
                }
            }
        }

        private void AdvanceWatch(Unit u) { u.WatchPhase = (u.WatchPhase + 1) % RoomPlacement.WatchCycle(Cfg); }


        private bool Missing(int id)
        {
            Unit p = Find(id);
            return p == null || p.Down;
        }


        private void WatchCheck(Unit u)
        {
            if (!Missing(u.WatchId) || _missingFound.Contains(u.WatchId)) return;
            if (!CanSee(u.Pos, u.WatchPost)) return;
            FoundMissing(u, u.WatchId, u.WatchPost);
        }


        private bool CheckPostsNow(Unit u)
        {
            if (u.CheckIds == null) return false;
            for (int k = 0; k < u.CheckIds.Length; k++)
            {
                int id = u.CheckIds[k];
                Pos post = u.CheckPosts[k];
                if (!Grid.Adjacent(u.Pos, post) && u.Pos != post) continue;
                if (!Missing(id) || _missingFound.Contains(id) || SmokeAt(post)) continue;
                FoundMissing(u, id, post);
                return true;
            }
            return false;
        }





        private void CheckWalk(Unit u)
        {
            if (CheckPostsNow(u)) return;
            Pos start = u.Pos;
            int steps = 0, seg = 0, n = u.CheckLoop.Length;
            var walk = new BattleCtx(this, u) { Walk = Walks.Check };
            Unit spotted = null;
            while (steps < Math.Max(0, Cfg.CheckCells))
            {
                Tape?.Hold(this, u, HeldPart.Place);
                Pos next = u.CheckLoop[(u.CheckIdx + 1) % n];
                if (!Grid.Walkable(next) || IsOccupied(next))
                {
                    if (steps == 0) u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                    break;
                }
                u.Facing = DirUtil.Toward(u.Pos, next, u.Facing);
                Pos prev = u.Pos;
                u.Pos = next;
                u.CheckIdx = (u.CheckIdx + 1) % n;
                steps++; seg++;
                if (StepOn(walk, prev, next, ref start, ref seg) || CasingWalkOf(u.Id) != null) return;
                if ((spotted = SeenAlly(u, false)) != null) break;
                if (CheckPostsNow(u) || AllySight.Draws(this, u)) break;
            }
            Tape?.Release(u, HeldPart.Place);
            if (steps > 0)
            {
                if (seg > 0) Emit(EventType.Moved, u.Id, 0, seg, start, u.Pos);
                AfterEnemyMove(u);
            }
            if (spotted != null && !IsOver && !u.Down && u.Mood == Mood.Unaware) { Alert(u, spotted); Warn(u); }
        }


        private void FoundMissing(Unit finder, int id, Pos post)
        {
            _missingFound.Add(id);
            bool inGrace = AlertGraceLeft > 0;
            EndAlertGrace();
            int rolled = RollAlertOf(AlertSource.Missing);
            if (AlertShown)
            {
                int amount = AlertWhole(AlertUnits(AlertSource.Missing, rolled, Hero));
                int after = AlertLevel + amount;
                Emit(EventType.MissingFound, finder.Id, id, amount, new Pos(Math.Min(after, Cfg.AlertBarMax), AlertSoft), post);
            }
            RaiseAlert(rolled, false, AlertSource.Missing, finder.Id);
            if (inGrace) EmitGraceOver();
            if (IsOver || finder.Down || finder.Mood != Mood.Unaware) return;
            if (InvestigatorId >= 0 && InvestigatorBusy()) return;
            if (InvestigatorId >= 0) EndInvestigation(0);
            StartInvestigation(finder, post);
        }





        private void StartInvestigation(Unit u, Pos target)
        {
            InvestigatorId = u.Id;
            _investigateFacing = u.Facing;
            _investigateBlocked = 0;
            InvestigateFixed = true;
            InvestigateIdx = 0;
            u.HasNextFacing = false;
            if (Grid.Adjacent(u.Pos, target) || u.Pos == target)
            {
                InvestigateTarget = u.Pos;
                InvestigatePath = new List<Pos> { u.Pos };
                InvestigateStage = 1;
                u.Facing = DirUtil.Toward(u.Pos, target, u.Facing);
            }
            else
            {
                InvestigateTarget = target;
                InvestigatePath = WallPath(u, target);
                InvestigateStage = 0;
            }
            u.Intent = new Intent { Kind = IntentKind.Investigate, Dest = u.Pos, TargetId = AllyNear(u.Pos).Id };
            Emit(EventType.InvestigateStart, u.Id, 1, 0, u.Pos, InvestigateTarget);
        }







        public struct WatchLine
        {
            public bool Shown, Looking, Lured, PartnerGone;
            public int PartnerId, Rounds;
            public Pos Post;
        }

        public WatchLine WatchOf(Unit u)
        {
            var w = new WatchLine();
            if (u == null || u.Down || u.Mood != Mood.Unaware || !Watcher(u) || Examining(u.Id)) return w;
            int look = Cfg.WatchLookRounds, cycle = RoomPlacement.WatchCycle(Cfg);
            w.Shown = true;
            w.PartnerId = u.WatchId;
            w.Post = u.WatchPost;
            w.PartnerGone = Missing(u.WatchId);
            w.Lured = u.LureRound == Round && u.LureRound > 0;


            w.Looking = FacingPartner(u);
            int n = w.Looking ? 1 : 0;
            for (int k = 1; k <= cycle + 1; k++)
            {
                int p = (u.WatchPhase + k - 1) % cycle;
                bool looks = p < look && !(k == 1 && w.Lured);
                if (w.Looking) { if (!looks) break; n++; }
                else if (looks) { n = k; break; }
            }
            w.Rounds = n;
            return w;
        }


        public List<Pos> CheckSteps(Unit u)
        {
            var list = new List<Pos>();
            if (u == null || !Checker(u) || u.Down || u.Mood != Mood.Unaware || Examining(u.Id) || (u.LureRound == Round && u.LureRound > 0)) return list;
            for (int s = 1; s <= Math.Max(0, Cfg.CheckCells); s++) list.Add(u.CheckLoop[(u.CheckIdx + s) % u.CheckLoop.Length]);
            return list;
        }


        public Pos[] CheckLoopOf(Unit u) { return u != null && Checker(u) && !u.Down && u.Mood == Mood.Unaware ? u.CheckLoop : null; }





        public List<KeyValuePair<int, Pos>> CheckPostsOf(Unit u, out List<int> rounds)
        {
            var list = new List<KeyValuePair<int, Pos>>();
            rounds = new List<int>();
            if (u == null || !Checker(u) || u.Down || u.Mood != Mood.Unaware || u.CheckIds == null) return list;
            for (int k = 0; k < u.CheckIds.Length; k++)
            {
                if (_missingFound.Contains(u.CheckIds[k])) continue;
                list.Add(new KeyValuePair<int, Pos>(u.CheckIds[k], u.CheckPosts[k]));
                rounds.Add(RoundsToPost(u, u.CheckPosts[k]));
            }
            return list;
        }


        public int RoundsToPost(Unit u, Pos post)
        {
            if (u == null || u.CheckLoop == null) return -1;
            if (Grid.Adjacent(u.Pos, post)) return 1;
            int n = u.CheckLoop.Length, per = Math.Max(1, Cfg.CheckCells);
            int extra = u.LureRound == Round && u.LureRound > 0 ? 1 : 0;
            for (int s = 1; s <= n; s++)
                if (Grid.Adjacent(u.CheckLoop[(u.CheckIdx + s) % n], post)) return (s + per - 1) / per + extra;
            return -1;
        }
    }
}
