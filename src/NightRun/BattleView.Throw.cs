using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {


        private static ItemKind? _throwKind;
        private static Action _throwDone;


        private sealed class ThrowLook
        {

            public string Icon;

            public bool Pin;

            public Action<Pos> Land;

            public Func<string> Log;

            public Func<string> Pick;

            public Func<string> Few;
        }

        private static readonly Dictionary<ItemKind, ThrowLook> ThrowLooks = new Dictionary<ItemKind, ThrowLook>
        {
            { ItemKind.Flashbang, new ThrowLook { Icon = Throwables.Of(ItemKind.Flashbang).ItemId, Pin = true, Land = at => FlashLanded(at, 1), Log = () => Loc.T("nightrun.log.thrown_flash") } },
            { ItemKind.Smoke, new ThrowLook { Icon = Throwables.Of(ItemKind.Smoke).ItemId, Pin = true,
                Land = at => { PlayMine("烟雾", "fx_smoke_hiss"); SmokeGrow(at, 1); },
                Log = () => Loc.TN("nightrun.log.thrown_smoke", _b.Cfg.SmokeRounds, _b.Cfg.SmokeRounds) } },
            { ItemKind.Junk, new ThrowLook { Icon = "empty_beer_bottle", Land = at => PlayVanilla("小垃圾落地", "tiny_metal_drop") } },
            { ItemKind.Casing, new ThrowLook { Icon = Abilities.UsedCasing10,
                Land = at => PlayVanilla("弹壳落地", "tiny_metal_drop"),
                Pick = () => Loc.T("nightrun.battle.casing_pick", Abilities.HandfulsPerThrow(_b.Cfg), _b.Cfg.ThrowRange, _b.ThrowApCost),
                Few = () => Loc.TN("nightrun.battle.casing_few", Abilities.HandfulsPerThrow(_b.Cfg), Abilities.HandfulsPerThrow(_b.Cfg)) } },
        };


        private static ThrowLook LookOf(ItemKind kind)
        {
            ThrowLook l;
            if (ThrowLooks.TryGetValue(kind, out l)) return l;
            ThrowableDef d = ItemKinds.ModThrowSlot(kind) >= 0 ? Throwables.Of(kind) : null;
            if (d == null) return null;
            l = new ThrowLook { Icon = d.ItemId, Pin = !d.Lures };
            if (d.Stuns) l.Land = at => FlashLanded(at, d.Radius);
            else if (d.Smokes) l.Land = at => { PlayMine("烟雾", "fx_smoke_hiss"); SmokeGrow(at, d.Radius); };
            else if (d.Blasts) l.Land = at => BlastLanded(at, d.Radius);
            else l.Land = at => PlayVanilla("小垃圾落地", "tiny_metal_drop");
            if (!d.Lures) l.Log = () => Loc.T("nightrun.log.thrown_item", ItemKinds.Name(kind));
            ThrowLooks[kind] = l;
            return l;
        }


        internal static bool Throwing { get { return _throwKind != null; } }





        internal static bool BeginThrow(ItemKind kind, Action done, string itemName = null)
        {
            if (!NRD.DirectorHost.Native) return BeginThrowBase(kind, done, itemName);
            bool outcome = BeginThrowBase(kind, done, itemName);
            NRD.HiveFlash.After(_b, kind, done, outcome);
            return outcome;
        }

        private static bool BeginThrowBase(ItemKind kind, Action done, string itemName)
        {
            _throwName = itemName;
            if (_b == null || _b.IsOver) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(kind))) return false;
            ClearPending();
            ThrowableDef def = Throwables.Of(kind);
            if (def == null) return false;
            if (_b.MyApShort(def.ApOf(_b.Cfg)))
            {
                _hint = Loc.T("nightrun.battle.throw_ap", def.ApOf(_b.Cfg));
                Refresh(false);
                return false;
            }
            if (def.Stamina > _b.MyStamina)
            {
                _hint = Loc.T("nightrun.skill.why_stamina", ItemKinds.Name(kind), def.Stamina, _b.MyStaminaLack(def.Stamina));
                Refresh(false);
                return false;
            }
            ThrowLook look = LookOf(kind);
            if (look != null && look.Few != null && _b.MyItemCount(kind) < def.Count(_b.Cfg))
            {
                _hint = look.Few();
                Refresh(false);
                return false;
            }
            _throwKind = kind;
            _throwDone = done;
            _hint = look != null && look.Pick != null ? look.Pick()
                : Loc.T("nightrun.battle.throw_pick", ItemKinds.Name(kind), def.RangeOf(_b.Cfg), def.ApOf(_b.Cfg));
            ProbeLog.Line("[投掷] 选落点：" + ItemKinds.Name(kind));
            Refresh(false);
            return true;
        }


        private static void ThrowAt(Pos p)
        {
            ItemKind kind = _throwKind.Value;
            BattleAction a = BattleAction.Throw(kind, p);
            string why;
            if (!CanDo(a, out why))
            {
                ThrowableDef def = Throwables.Of(kind);

                _hint = why == "far" ? Loc.T("nightrun.battle.throw_far", def.RangeOf(_b.Cfg))
                      : why == "sight" ? Loc.T("nightrun.battle.throw_sight")
                      : why == "close" ? (ItemKinds.ModThrowSlot(kind) >= 0 ? Loc.T("nightrun.battle.throw_close_item", ItemKinds.Name(kind)) : Loc.T("nightrun.battle.throw_close"))
                      : why == "ap" ? Loc.T("nightrun.battle.throw_ap_cancel", def.ApOf(_b.Cfg))
                      : why == "few" && LookOf(kind) != null && LookOf(kind).Few != null ? LookOf(kind).Few()
                      : Loc.T("nightrun.battle.throw_bad");
                Refresh(false);
                return;
            }
            Action done = _throwDone;
            _throwKind = null;
            _throwDone = null;
            _hint = "";
            if (Throwables.Of(kind).Lures) _thrownJunkName = _throwName ?? ItemKinds.Name(kind);
            if (Do(a, Loc.T("nightrun.battle.throw_fail")) && done != null) ProbeLog.Try("投掷后扣物品", done);
        }


        private static HashSet<Pos> ThrowPreview(out HashSet<Pos> flashed)
        {
            flashed = new HashSet<Pos>();
            var cells = new HashSet<Pos>();
            if (_laserPick && _hoverX >= 0 && _b != null)
            {

                string lw;
                Pos lc = new Pos(_hoverX, _hoverY);
                if (CanDo(BattleAction.Laser(lc, _b.LaserHandFor(_hand)), out lw)) cells.Add(lc);
                return cells;
            }
            if (_throwKind == null || _hoverX < 0 || _b == null) return cells;
            Pos c = new Pos(_hoverX, _hoverY);
            string why;
            if (!CanDo(BattleAction.Throw(_throwKind.Value, c), out why)) return cells;
            ThrowableDef def = Throwables.Of(_throwKind.Value);
            if (!def.Area) { cells.Add(c); return cells; }
            foreach (Pos s in def.Blasts ? _b.ThrownBlastCells(c, def.Radius) : _b.SmokeCells(c, def.Radius)) cells.Add(s);
            if (def.Stuns) foreach (Unit u in _b.FlashedBy(c, _b.Player, def.Radius)) flashed.Add(u.Pos);
            if (def.Blasts) foreach (Pos s in cells) { Unit u = _b.UnitAt(s); if (u != null && !u.Down && u != _b.Player) flashed.Add(s); }
            return cells;
        }





        private static Unit Target()
        {
            if (NRD.DirectorHost.Native)
            {
                Unit outcome = default;
                if (!NRD.PatientTarget.Allow(_b, _targetId, ref outcome)) return outcome;
            }
            if (_b == null || _targetId < 0) return null;
            foreach (Unit u in _b.Units)
            {
                if (u.Id != _targetId || u.IsAlly) continue;
                bool ok = u.Body == BodyState.Bleeding || (!u.Down && u.Mood != Mood.Hostile && !u.Pest && u.Mood != Mood.Pacified);
                if (ok) return u;
                break;
            }
            _targetId = -1;
            return null;
        }

        private static void Leave()
        {
            if (_b == null) return;


            string leaveWhy;
            if (!_b.IsOver && !_playing && CanDo(BattleAction.Leave(), out leaveWhy))
            {
                List<Unit> rep = _b.Reporters();
                string sig = LeaveSig(rep);
                if (rep.Count > 0 && (!_leaveArmed || _leaveArmedSig != sig))
                {
                    CloseMenu();
                    ClearPending();
                    _leaveArmed = true;
                    _leaveArmedSig = sig;
                    var names = new List<string>();
                    foreach (Unit u in rep) names.Add(Name(u.Id));
                    _hint = Loc.T("nightrun.cartel.leave_armed_hint", string.Join(Loc.T("nightrun.battle.list_sep"), names.ToArray()));
                    ProbeLog.Line("[战斗] 离开：" + rep.Count + " 人察觉着你（卡特尔报信），先提醒");
                    Refresh(false);
                    return;
                }
            }
            Do(BattleAction.Leave(), Loc.T(_b.Corridor ? "nightrun.battle.leave_fail_corridor" : "nightrun.battle.leave_fail"));
        }


        private static void Shed()
        {
            if (_b == null || _b.IsOver || _playing) return;
            string why;
            if (!CanDo(BattleAction.Shed(), out why))
            {
                _hint = Loc.T("nightrun.battle.shed_why_ap");
                NoAp();
                Refresh(false);
                return;
            }
            CloseMenu();
            ClearPending();
            Battle at = _b;
            RunSession.ConfirmLeave(Loc.T("nightrun.battle.shed_confirm"), Loc.T("nightrun.run.leave_extract"), () =>
            {
                if (_b == at && !_b.IsOver && !_playing) Do(BattleAction.Shed(), Loc.T("nightrun.battle.shed_why_ap"));
            });
        }




        internal static string DevFailWhy(BattleAction a)
        {
            if (_b == null || _b.IsOver) return "";
            ProbeLog.Try("槽里的电池变了就重读", () => RunSession.ResyncHandCells());
            string why;
            if (CanDo(a, out why)) return "";
            Unit t = _b.Units.Find(v => v.Id == a.TargetId);
            if (a.Type == ActionType.Zap && t != null) { string z = ZapBlockedWhy(t, a.Hand); if (z != null) return z; }
            if (a.Type == ActionType.Melee) return MeleeFailText(a.Hand, why);
            return why ?? "";
        }

        internal static bool DevDo(BattleAction a)
        {
            if (_playing) FinishPlayback();
            return Do(a, "");
        }
    }
}
