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
                Log = () => Loc.TN("nightrun.log.thrown_smoke", _b.SmokeRoundsOf(ItemKind.Smoke), _b.SmokeRoundsOf(ItemKind.Smoke)) } },
            { ItemKind.Junk, new ThrowLook { Icon = "empty_beer_bottle", Land = at => PlayVanilla("小垃圾落地", "tiny_metal_drop") } },
            { ItemKind.Casing, new ThrowLook { Icon = Abilities.UsedCasing10,
                Land = at => PlayVanilla("弹壳落地", "tiny_metal_drop"),
                Pick = () => Loc.T("nightrun.battle.casing_pick", _b.CasingHandfuls, _b.ThrowRangeOf(ItemKind.Casing), _b.ThrowApOf(ItemKind.Casing)),
                Few = () => Loc.TN("nightrun.battle.casing_few", _b.CasingHandfuls, _b.CasingHandfuls) } },

            { ItemKind.EmptyGift, new ThrowLook { Icon = GiftFx.ItemId, Land = at => PlayVanilla("礼物盒落地", "tiny_metal_drop") } },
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
            _throwName = itemName;
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(kind))) return false;
            HeroFirst();
            ClearPending();
            ThrowableDef def = Throwables.Of(kind);
            if (def == null) return false;
            ThrowLook look = LookOf(kind);
            ActionQuote? no = _b.MyThrowStartBlock(kind);
            if (no.HasValue)
            {
                ActionQuote q = no.Value;
                _hint = WhyText.Say(WhySay.ThrowStart, q.Why, q.Need, ItemKinds.Name(kind), Math.Max(1, q.Need - q.Have), look != null ? look.Few : null)
                      ?? WhyText.Plain(q.Why, q.Need);
                Refresh(false);
                return false;
            }
            _throwKind = kind;
            _throwDone = done;
            _hint = look != null && look.Pick != null ? look.Pick()
                : Loc.T("nightrun.battle.throw_pick", ItemKinds.Name(kind), _b.ThrowRangeOf(kind), _b.ThrowApOf(kind));
            ProbeLog.Line("[投掷] 选落点：" + ItemKinds.Name(kind));
            Refresh(false);
            return true;
        }


        private static void ThrowAt(Pos p)
        {
            ItemKind kind = _throwKind.Value;
            BattleAction a = BattleAction.Throw(kind, p);
            ActionQuote q = PlayScreen.Asked.Quote(Mine(a));
            if (!q.Allowed)
            {

                ThrowLook look = LookOf(kind);
                _hint = WhyText.Say(WhySay.ThrowAt, q.Why, ItemKinds.ModThrowSlot(kind) >= 0, ItemKinds.Name(kind), look != null ? look.Few : null)
                      ?? WhyText.Of(q, a);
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
            if (def.Stuns) foreach (Unit u in _b.FlashStunnedBy(c, _b.Hero, def.Radius)) flashed.Add(u.Pos);
            if (def.Blasts) foreach (Pos s in cells) { Unit u = _b.UnitAt(s); if (u != null && !u.Down && u != _b.Hero) flashed.Add(s); }
            return cells;
        }





        private static Unit Target()
        {
            if (_b == null || _targetId < 0) return null;
            foreach (Unit u in _b.Units)
            {
                if (u.Id != _targetId || u.IsAlly) continue;
                bool ok = u.Body == BodyState.Bleeding || (!u.Down && u.Mood != Mood.Hostile && !u.Pest && u.Mood != Mood.Pacified);
                if (ok) return u;
                break;
            }
            if (_b == PlayScreen.Truth) _targetId = -1;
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
            ActionQuote q = PlayScreen.Asked.Quote(Mine(BattleAction.Shed()));
            if (!q.Allowed)
            {
                _hint = RefusedText(BattleAction.Shed(), false) ?? "";
                if (q.ShortOfOwnAp) NoAp();

                Refresh(false);
                return;
            }
            CloseMenu();
            ClearPending();
            Battle at = _b;
            RunSession.ConfirmLeave(Loc.T("nightrun.battle.shed_confirm") + RunSession.LeftWarning(), Loc.T("nightrun.run.leave_extract"), () =>
            {
                if (_b == at && !_b.IsOver && !_playing) Do(BattleAction.Shed(), RefusedText(BattleAction.Shed(), false) ?? "");
            });
        }




        internal static string DevFailWhy(BattleAction a)
        {
            if (_b == null || _b.IsOver) return "";
            ProbeLog.Try("槽里的电池变了就重读", () => RunSession.ResyncHandCells());
            string why;
            if (CanDo(a, out why)) return "";
            Unit t = _b.Units.Find(v => v.Id == a.TargetId);
            if (a.Type == ActionType.Zap || a.Type == ActionType.Melee) return RefusedText(a, false) ?? "";
            return why ?? "";
        }

        internal static bool DevDo(BattleAction a)
        {
            if (_playing) FinishPlayback();
            return Do(a, "");
        }
    }
}
