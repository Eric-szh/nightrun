using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{




    internal struct StatusEntry
    {

        public string Key;
        public string Name;
        public int Tone;
        public string Tip;
        public string Icon;
        public int Num;
    }

    internal static class StatusList
    {

        public static readonly Color Bad = new Color(0.820f, 0.278f, 0.259f);
        public static readonly Color Warn = new Color(0.859f, 0.522f, 0.302f);
        public static Color ToneColor(int tone) { return tone == 2 ? Bad : tone == 1 ? Warn : Ui.Cyan; }

        private static StatusEntry E(string key, string name, int tone, string tip, string icon = null)
        {
            return new StatusEntry { Key = key, Name = name, Tone = tone, Tip = tip, Icon = icon };
        }




        private const int Lethal = 0, Penalty = 1, OtherBad = 2, Good = 3;

        private struct Ranked { public int Group, Order; public StatusEntry E; }

        private sealed class Builder
        {
            private readonly List<Ranked> _l = new List<Ranked>();
            public void Add(int group, string key, string name, int tone, string effect, string fix, string icon = null, int num = 0)
            {
                _l.Add(new Ranked { Group = group, Order = _l.Count, E = new StatusEntry { Key = key, Name = name, Tone = tone, Tip = effect + (string.IsNullOrEmpty(fix) ? "" : "\n" + fix), Icon = icon, Num = num } });
            }
            public List<StatusEntry> Done()
            {
                _l.Sort((a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group) : a.Order.CompareTo(b.Order));
                var r = new List<StatusEntry>();
                foreach (Ranked x in _l) r.Add(x.E);
                return r;
            }
        }




        public static List<StatusEntry> Player(Battle b) { return Ours(b, b != null ? b.Player : null); }


        public static List<StatusEntry> Ours(Battle b, Unit p)
        {
            var o = new Builder();
            if (b == null || p == null) return o.Done();
            RulesConfig c = b.Cfg;
            if (BleedState.Now(p.States)) o.Add(Lethal, "bleed", Loc.T("nightrun.status.bleed"), 2, Loc.T("nightrun.status.bleed_tip", c.BleedPerTurn), BleedLeftLine(BleedState.LeftOf(p.States), c, "nightrun.status.turns_left"), "nr_icon_bleed");
            DressingChips(o, p.Dressing, b.HealPct, c, false);
            CutChip(o, p.Incision);
            PainTiers(o, p.Pain, c, true);

            if (b.IsStunned(p))
                o.Add(Penalty, "stun", Loc.T("nightrun.status.stun"), 2, Loc.T("nightrun.status.stun_tip"), Battle.StunTurnsLeft(p) > 0 ? Loc.TN("nightrun.status.turns_left", Battle.StunTurnsLeft(p), Battle.StunTurnsLeft(p)) : null, "nr_icon_stun");

            if (b.HobbledOf(p)) o.Add(Penalty, "hobbled", Loc.T("nightrun.card.status_hobbled"), 1, Loc.T("nightrun.card.status_hobbled_tip", c.CardHobbleCells), Loc.TN("nightrun.status.turns_left", 1, 1), "nr_icon_hobble");

            if (b.TrippedOf(p)) o.Add(Penalty, "tripped", Loc.T("nightrun.card.status_tripped"), 1, Loc.T("nightrun.card.status_tripped_tip"), Loc.TN("nightrun.status.turns_left", 1, 1), "nr_icon_hobble");
            if (b.AshedOf(p)) o.Add(Penalty, "ashed", Loc.T("nightrun.card.status_ashed"), 1, Loc.T("nightrun.card.status_ashed_tip", Battle.AshHitPenalty), Loc.TN("nightrun.status.turns_left", 1, 1), "nr_icon_stun");

            int powderLeft = b.PowderRoundsLeft(p);
            if (powderLeft > 0) o.Add(Penalty, "powder", Loc.T("nightrun.card.status_powder"), 1, Loc.T("nightrun.card.status_powder_tip", b.PowderDazeHit(p)), Loc.TN("nightrun.status.turns_left", powderLeft, powderLeft), "nr_icon_stun");


            int away = b.MoveCostExtraOf(p);
            if (away > 0 && p.FreeSteps < b.MoveCellsOf(p))
                o.Add(Penalty, "engaged", Loc.T("nightrun.status.engaged"), 1, Loc.T("nightrun.status.engaged_tip", away),
                    Loc.T("nightrun.status.engaged_by", BattleView.UnitLabels(b.EngagedFoesAt(p.Pos)))
                    + (p.FreeSteps > 0 ? "\n" + Loc.TN("nightrun.status.engaged_free", p.FreeSteps, p.FreeSteps) : ""), "nr_icon_engaged");

            if (b.IsHeld(p))
                o.Add(Penalty, "held", Loc.T("nightrun.status.held"), 2, Loc.T("nightrun.status.held_tip", b.HeldBreakCost(p)), Loc.T("nightrun.status.held_cost", b.HeldBreakCost(p)), "nr_icon_hobble");

            if (b.HasRule(RoomRuleIds.Cold) && b.HasHostile())
                o.Add(Penalty, "cold", Loc.T("nightrun.status.cold"), 1, Loc.T("nightrun.status.cold_tip", c.ColdSteps, c.ColdPain),
                    Loc.T("nightrun.status.cold_steps", Math.Min(b.StepsThisRound(p), c.ColdSteps), c.ColdSteps), "nr_icon_stun");

            int chaseLeft;
            if (b.ChaseCounting(out chaseLeft))
                o.Add(Penalty, "chase", Loc.T("nightrun.chase.status_left", chaseLeft), 1, Loc.T("nightrun.chase.status_tip", c.ChaserRoomRounds),
                    "", Art.Get("nr_icon_chase") != null ? "nr_icon_chase" : "nr_icon_alarm");

            int supAp, flashAp;
            b.PendingApLoss(p, out supAp, out flashAp);

            int pinned = b.PinnedStateOf(p);
            if (pinned > 0) o.Add(Penalty, "card_suppress", Loc.T("nightrun.card.status_pinned"), 1, pinned == 1 ? Loc.T("nightrun.card.status_pinned_now_tip", Battle.SuppressApLoss) : Loc.T("nightrun.card.status_pinned_tip", Battle.SuppressApLoss), null, "nr_icon_suppress");
            else if (supAp > 0) o.Add(Penalty, "card_suppress", Loc.T("nightrun.card.status_suppress"), 1, Loc.T("nightrun.card.status_suppress_tip", supAp), null, "nr_icon_suppress");
            if (flashAp > 0) o.Add(Penalty, "card_flash", Loc.T("nightrun.card.status_flash"), 1, Loc.T("nightrun.card.status_flash_tip", flashAp), null, "nr_icon_stun");
            NeedsTiers(o, p.Needs, c, true);
            Serums(o, p.Intake, c, true);
            Intake ik = p.Intake;
            if (ik != null)
            {
                if (ik.RoomBooze > 0) o.Add(Penalty, "alcohol", Loc.T("nightrun.status.alcohol"), 1, Loc.T("nightrun.status.alcohol_tip", ik.RoomBooze * c.AlcoholMeleePerLayer, ik.BoozeHit(c)), Loc.T("nightrun.status.fix_leave_room"));
                if (ik.RoomSmoke > 0) o.Add(Good, "steady", Loc.T("nightrun.status.steady"), 0, Loc.T("nightrun.status.steady_tip", ik.RoomSmoke * c.CigaretteShotHit), Loc.T("nightrun.status.fix_leave_room"));

                if (ik.Daze > 0) o.Add(Penalty, "daze", Loc.T("nightrun.status.daze_plain"), 1, Loc.T("nightrun.status.daze_tip", ik.Daze), Loc.T("nightrun.status.fix_leave_room"));
                if (ik.LockRoom) o.Add(Good, "numb", Loc.T("nightrun.status.numb"), 0, Loc.T("nightrun.status.numb_tip"), Loc.T("nightrun.status.fix_leave_room"));
                else if (ik.LockRounds > 0) o.Add(Good, "numb", Loc.TN("nightrun.status.numb_rounds", ik.LockRounds, ik.LockRounds), 0, Loc.T("nightrun.status.numb_tip"), Loc.TN("nightrun.status.turns_left", ik.LockRounds, ik.LockRounds));

                if (ik.DreamLayers > 0)
                {
                    int left = Math.Max(1, ik.DreamUntil - b.Round + 1);
                    o.Add(Good, "haste", Loc.T("nightrun.status.haste"), 0, Loc.T("nightrun.status.haste_tip", ik.MoveBonus(c), ik.DreamLayers), Loc.TN("nightrun.status.turns_left", left, left));
                }
                if (ik.Numb) o.Add(Good, "numb_cut", Loc.T("nightrun.status.numb_cut"), 0, Loc.T("nightrun.status.numb_cut_tip", ik.NumbCut(c)), Loc.TN("nightrun.status.turns_left", ik.LockRounds, ik.LockRounds));
                if (ik.Holding(b.Round))
                {
                    int left = ik.FantaHoldUntil - b.Round + 1;
                    o.Add(Good, "hold", Loc.T("nightrun.status.hold"), 0, Loc.T("nightrun.status.hold_tip", ik.FantaHoldUntil), Loc.TN("nightrun.status.turns_left", left, left));
                }
                if (ik.Poisoned && p.Needs == null) Poison(o, c);
                if (ik.MildPoison > 0) o.Add(OtherBad, "mild_poison", MildName(ik), 1, Loc.T("nightrun.status.mild_poison_tip", Substances.MildPoisonHp(ik, c)), Loc.T("nightrun.status.mild_poison_fix"));
                Meds(o, ik, c);
            }

            if (p.CaffeineRound == b.Round && p.CaffeineGiven > 0)
            {
                int jit = b.CaffeineJitter(p);
                if (jit > 0) o.Add(Penalty, "caffeine", Loc.T("nightrun.status.caffeine"), 1, Loc.T("nightrun.status.caffeine_tip_both", p.CaffeineGiven, jit), Loc.T("nightrun.status.caffeine_fix_end"));
                else o.Add(Good, "caffeine", Loc.T("nightrun.status.caffeine"), 0, Loc.T("nightrun.status.caffeine_tip_now", p.CaffeineGiven),
                    p.CaffeinePoints > 0 ? Loc.T("nightrun.status.caffeine_fix_rise", c.CaffeineHitPenalty) : Loc.T("nightrun.status.caffeine_fix_once"));
            }
            Injuries(o, p.LightInjury, p.HeavyInjury, c);

            if (b.LightOnOf(p)) o.Add(OtherBad, "light", Loc.T("nightrun.status.light"), 1, Loc.TN("nightrun.status.light_tip", c.LightVisionBonus, c.LightVisionBonus), LightSource(b, p));
            ArmorTier(o, b.ArmorPiecesOf(p));
            if (p.Aimed) { StatusEntry a = Aimed(b, p); o.Add(Good, a.Key, a.Name, a.Tone, AimedEffect(b, p), AimedFix, a.Icon); }

            if (WatchStance.On(p, b.Round)) o.Add(Good, "watch", Loc.T("nightrun.skill.status_watch"), 0, p.WatchTarget > 0 ? Loc.T("nightrun.skill.status_watch_8x_tip", WatchStance.Penalty(p, c)) : Loc.T("nightrun.skill.status_watch_tip", WatchStance.Penalty(p, c)), Loc.T("nightrun.skill.status_watch_fix"), "nr_icon_watch");
            int focus = p == b.Player ? b.MyFocusLayers : 0;
            if (focus > 0) o.Add(Good, "focus", Loc.T("nightrun.skill.status_focus", focus), 0, Loc.T("nightrun.skill.status_focus_tip", focus, b.MyFocusHit, b.MyFocusCrit), "");
            if (p.Retaliating) o.Add(Good, "retaliate", Loc.T("nightrun.skill.status_retaliate"), 0, Loc.T("nightrun.skill.status_retaliate_tip"), Loc.T("nightrun.skill.status_retaliate_fix"), "nr_icon_retaliate");

            if (p.SprintMoves > 0) o.Add(Good, "sprint", Loc.T("nightrun.skill.status_sprint", p.SprintMoves), 0, Loc.TN("nightrun.skill.status_sprint_tip", p.SprintMoves, p.SprintMoves), Loc.T("nightrun.skill.status_sprint_fix"));
            if (p.Guarding) o.Add(Good, "guard", Loc.T("nightrun.skill.status_guard"), 0, Loc.T("nightrun.skill.status_guard_tip", c.GuardStaminaPerHit, c.GuardBlockPct), Loc.T("nightrun.skill.status_guard_fix"), "nr_icon_guard");
            Mods(o, b.Guns.Mods, p.States, null);
            Mods(o, b.Guns.Mods, b.States, null);
            return o.Done();
        }





        private static void ArmorTier(Builder o, ArmorPiece[] pieces)
        {
            if (pieces == null || pieces.Length == 0) return;
            int dur = 0, max = 0;
            bool guards = false, reinforced = false;
            foreach (ArmorPiece p in pieces)
            {
                dur += Math.Max(0, p.Dur);
                max += Math.Max(0, p.Max);
                if (p.Guards) guards = true;
                if (p.Reinforced) reinforced = true;
            }
            if (!guards) o.Add(OtherBad, "armor", Loc.T("nightrun.status.armor_broken"), 1, Loc.T("nightrun.status.armor_broken_tip"), Loc.T("nightrun.status.armor_dur_only", dur, max));
            else o.Add(Good, "armor", Loc.T("nightrun.status.armor", dur, max), 0, Loc.T("nightrun.status.armor_tip") + (reinforced ? Loc.T("nightrun.status.armor_reinforced") : ""), Loc.T("nightrun.status.armor_dur_only", dur, max));
        }


        private static string LightSource(Battle b, Unit p)
        {
            for (int i = 0; i < p.Hands.Length; i++)
            {
                HeldItem h = p.Hands[i];
                if (h == null || !h.Lights) continue;
                return h.Weapon != null && h.Weapon.IsGun ? Loc.T("nightrun.status.light_src_gun") : Loc.T("nightrun.status.light_src_hand");
            }
            UtilityDef theirs = Array.Find(UtilityDefs.All, d => d.Fx.Dazzle && p.Passives.Holds(d));
            return theirs == null ? Loc.T("nightrun.status.light_src_slot") : Loc.T("nightrun.status.light_src_item", RunSession.ItemNameById(theirs.ItemId));
        }

        private static string AimedFix { get { return Loc.T("nightrun.status.aimed_fix"); } }

        private static string AimedEffect(Battle b, Unit p)
        {
            WeaponSpec g = b.WeaponInHand(p, p.AimedHand);

            string hit = b.AimHitTextOf(g, Battle.AimLayersOf(p)), dmg = b.AimDamageTextOf(g, Battle.AimLayersOf(p));
            if (g != null && !g.IsGun)
                return p.AimedHand == 0 ? Loc.T("nightrun.status.aimed_melee_left_tip", hit, dmg)
                    : p.AimedHand == 1 ? Loc.T("nightrun.status.aimed_melee_right_tip", hit, dmg)
                    : Loc.T("nightrun.status.aimed_melee_tip", hit, dmg);
            return p.AimedHand == 0 ? Loc.T("nightrun.status.aimed_left_tip", hit, dmg)
                : p.AimedHand == 1 ? Loc.T("nightrun.status.aimed_right_tip", hit, dmg)
                : Loc.T("nightrun.status.aimed_tip", hit, dmg);
        }


        public static StatusEntry Aimed(Battle b, Unit p)
        {
            string name = p.AimedHand == 0 ? Loc.T("nightrun.status.aimed_left") : p.AimedHand == 1 ? Loc.T("nightrun.status.aimed_right") : Loc.T("nightrun.status.aimed");

            if (Battle.AimLayersOf(p) > 1) name = Loc.T("nightrun.skill.aimed_layers", name, Battle.AimLayersOf(p));
            return E("aimed", name, 0, AimedEffect(b, p) + "\n" + AimedFix, "nr_icon_aim");
        }


        private static void DressingChips(Builder o, Dressing d, int healPct, RulesConfig c, bool between)
        {
            if (d == null) return;
            if (d.Wrapped)
                o.Add(Good, "dressing", Loc.T("nightrun.status.dressing", d.Temp), 0,
                    Loc.T(between ? "nightrun.status.dressing_tip_between" : "nightrun.status.dressing_tip"), Loc.T("nightrun.status.dressing_tip_bleed"));
            if (d.RegenLeft > 0)
                o.Add(Good, "regen", Loc.T("nightrun.status.regen", d.RegenLeft), 0,
                    Loc.T("nightrun.status.regen_tip", Rules.Loadout.RegenOf(ItemKind.OintmentBandage, c, healPct)),
                    Loc.TN(between ? "nightrun.status.turns_left_in_room" : "nightrun.status.turns_left", d.RegenLeft, d.RegenLeft));
        }


        private static void CutChip(Builder o, Incision cut)
        {
            if (cut == null) return;
            o.Add(Penalty, "cut", Loc.T("nightrun.status.cut", cut.Pain), 1, Loc.T("nightrun.status.cut_tip", cut.Pain), Loc.T("nightrun.status.cut_fix"), "nr_icon_bleed");
        }


        private static string BleedLeftLine(int left, RulesConfig c, string key)
        {
            if (c.BleedTurns <= 0) return Loc.T("nightrun.status.bleed_fix");
            int n = left > 0 ? left : c.BleedTurns;
            return Loc.TN(key, n, n);
        }



        private static void Meds(Builder o, Intake ik, RulesConfig c)
        {
            int blood = Rules.Loadout.BlueBloodOf(c, RunSession.HealPctNow);
            if (ik.BlueBlood) o.Add(Good, "blue_blood", Loc.T("nightrun.status.blue_blood", blood), 0, Loc.T("nightrun.status.blue_blood_tip", blood), Loc.T("nightrun.status.mild_poison_fix"));
            if (ik.ImmuneRooms < 0) o.Add(Good, "immune", Loc.T("nightrun.status.immune"), 0, Loc.T("nightrun.status.immune_tip"), Loc.T("nightrun.status.mild_poison_fix"));
            else if (ik.ImmuneRooms > 0) o.Add(Good, "immune", Loc.TN("nightrun.status.immune_rooms", ik.ImmuneRooms, ik.ImmuneRooms), 0, Loc.T("nightrun.status.immune_tip"), null);
        }

        internal static string MildName(Intake ik) { return ik.MildPoison > 1 ? Loc.T("nightrun.status.mild_poison_n", ik.MildPoison) : Loc.T("nightrun.status.mild_poison"); }




        public static List<StatusEntry> Between(Rules.Loadout st, RulesConfig c)
        {
            var o = new Builder();
            if (st == null) return o.Done();
            if (BleedState.Now(st.States)) o.Add(Lethal, "bleed", Loc.T("nightrun.status.bleed"), 2, Loc.T("nightrun.status.bleed_tip_between", c.BleedPerTurn), BleedLeftLine(BleedState.LeftOf(st.States), c, "nightrun.status.turns_left_in_room"), "nr_icon_bleed");
            DressingChips(o, st.Dressing, st.HealPct, c, true);
            CutChip(o, st.Incision);
            PainTiers(o, st.Pain, c, false);
            NeedsTiers(o, st.Needs, c, false);
            Serums(o, st.Intake, c, false);
            Intake ik = st.Intake;
            if (ik != null)
            {
                if (ik.NextBooze > 0) o.Add(Penalty, "alcohol", Loc.T("nightrun.status.alcohol"), 1, Loc.T("nightrun.status.alcohol_tip_next", ik.NextBooze * c.AlcoholMeleePerLayer, ik.NextBooze * c.AlcoholHitPerLayer), Loc.T("nightrun.status.fix_leave_next_room"));
                if (ik.NextSmoke > 0) o.Add(Good, "steady", Loc.T("nightrun.status.steady"), 0, Loc.T("nightrun.status.steady_tip_next", ik.NextSmoke * c.CigaretteShotHit), Loc.T("nightrun.status.fix_leave_next_room"));
                if (ik.NextDaze > 0) o.Add(Penalty, "daze", Loc.T("nightrun.status.daze_plain"), 1, Loc.T("nightrun.status.daze_tip_next", ik.NextDaze), Loc.T("nightrun.status.fix_leave_next_room"));
                if (ik.NextLockRoom) o.Add(Good, "numb", Loc.T("nightrun.status.numb"), 0, Loc.T("nightrun.status.numb_tip_next"), Loc.T("nightrun.status.fix_leave_next_room"));
                else if (ik.LockRounds > 0) o.Add(Good, "numb", Loc.TN("nightrun.status.numb_rounds", ik.LockRounds, ik.LockRounds), 0, Loc.T("nightrun.status.numb_tip_between"), Loc.TN("nightrun.status.turns_left_in_room", ik.LockRounds, ik.LockRounds));
                if (ik.NextDreamLayers > 0) o.Add(Good, "haste", Loc.T("nightrun.status.haste"), 0, Loc.T("nightrun.status.haste_tip_next", ik.NextDreamLayers * c.DreamDustMoveBonus, ik.NextDreamLayers), Loc.TN("nightrun.status.turns_left_in_room", c.LayerRounds, c.LayerRounds));
                if (ik.NextFantaHold > 0) o.Add(Good, "hold", Loc.T("nightrun.status.hold"), 0, Loc.T("nightrun.status.hold_tip_next", ik.NextFantaHold), null);
                if (ik.Poisoned && st.Needs == null) Poison(o, c);
                if (ik.MildPoison > 0) o.Add(OtherBad, "mild_poison", MildName(ik), 1, Loc.T("nightrun.status.mild_poison_tip", Substances.MildPoisonHp(ik, c)), Loc.T("nightrun.status.mild_poison_fix"));
                Meds(o, ik, c);
            }
            Injuries(o, st.LightInjury, st.HeavyInjury, c);
            ArmorTier(o, st.Worn);
            Mods(o, ModRegistry.Now, st.States, null);
            return o.Done();
        }






        public static List<StatusEntry> Other(Battle b, Unit u)
        {
            var o = new Builder();
            if (b == null || u == null || u.IsAlly) return o.Done();
            RulesConfig c = b.Cfg;

            if (u.Body == BodyState.Bleeding) o.Add(Lethal, "downed", Loc.T("nightrun.status.downed"), 2, Loc.TN("nightrun.status.downed_tip", u.BleedOutLeft, u.BleedOutLeft), null, "nr_icon_bleed");

            if (b.IsWitness(u)) o.Add(b.FaceHidden ? OtherBad : Lethal, "witness", Loc.T("nightrun.rep.status_witness"), 2,
                BattleView.WitnessText(b), null, "nr_icon_witness");

            if (b.IsGateCardCarrier(u)) o.Add(Good, "gate_card", Loc.T(b.CaptainCardRoom ? "nightrun.security.status_card" : "nightrun.gate.status_card"), 2, Loc.T(b.CaptainCardRoom ? "nightrun.security.status_card_tip" : "nightrun.gate.status_card_tip"), null, "nr_icon_gatecard");

            if (b.IsRadio(u) && u.Body == BodyState.Up && !u.Down)
            {
                int rl = b.RadioLeft();
                o.Add(Lethal, "radio", Loc.T("nightrun.chase.status_radio"), 2, Loc.T("nightrun.chase.status_radio_tip", c.RadioCallRounds),
                    rl > 0 ? Loc.TN("nightrun.status.turns_left", rl, rl) : null, Art.Get("nr_icon_radio") != null ? "nr_icon_radio" : "nr_icon_alarm");
            }
            if (u.Body != BodyState.Up) return o.Done();

            if (b.IsCaptain(u)) o.Add(Lethal, "captain", Loc.T("nightrun.captain.name"), 2, b.CaptainMask != 0 ? Loc.T("nightrun.captain.status_tip", BattleView.CaptainCardNames(b.CaptainMask)) : Loc.T("nightrun.captain.status_idle"), null, "nr_icon_captain");

            if (b.IsReporter(u)) o.Add(Lethal, "reporter", Loc.T("nightrun.cartel.status_reporter"), 2, Loc.T("nightrun.cartel.tip_reporter"), null, "nr_icon_alarm");
            if (BleedState.Now(u.States)) o.Add(Lethal, "bleed", Loc.T("nightrun.status.bleed"), 2, Loc.T("nightrun.status.bleed_tip", c.BleedPerTurn), Loc.T("nightrun.status.bleed_fix"), "nr_icon_bleed");
            if (u.FeelsPain)
            {

                int decay = c.EnemyPainDecay < 0 ? c.PainDecay : c.EnemyPainDecay;
                string fix = decay > 0 ? Loc.T("nightrun.status.pain_fix", decay) : Loc.T("nightrun.status.pain_fix_none");
                PainTier tier = PainLevels.Of(u, c);
                if (b.PainStuck(u)) o.Add(Penalty, "pain_over", Loc.T("nightrun.status.pain_over"), 2, Loc.T("nightrun.status.pain_over_tip_other", u.Pain, c.PainMax, c.PainOverflowRelief), fix, "nr_icon_pain");
                else if (tier >= PainTier.Severe) o.Add(Penalty, "pain_severe", Loc.T("nightrun.status.pain_severe"), 2, Loc.T("nightrun.status.pain_severe_tip_other", u.Pain, c.PainMax, c.PainSevereHitPenalty), fix, "nr_icon_pain");
                else if (tier == PainTier.Hurt) o.Add(Penalty, "pain", Loc.T("nightrun.status.pain"), 1, Loc.T("nightrun.status.pain_tip", u.Pain, c.PainMax, c.PainHurtHitPenalty), fix, "nr_icon_pain");
            }
            if (b.IsCalibrated(u))
                o.Add(Penalty, "calibrated", Loc.T("nightrun.battle.calibrated"), 1, Loc.T("nightrun.fx.calibrate"), null, "nr_icon_aim");
            if (b.StunOutlastsIntent(u))
                o.Add(Penalty, "stun", Loc.T("nightrun.status.stun"), 2, Loc.T("nightrun.status.stun_tip_other"), Loc.TN("nightrun.status.turns_left", Battle.StunTurnsLeft(u), Battle.StunTurnsLeft(u)), "nr_icon_stun");

            if (DazzledState.Now(u)) o.Add(Penalty, "dazzled", Loc.T("nightrun.skill.status_dazzled"), 1, Loc.T("nightrun.skill.status_dazzled_tip", -StatLines.One("dazzle.off", Stat.Hit, new StatAsk(b, Ways.Gun, u, null))), Loc.T("nightrun.skill.status_dazzled_fix"), "nr_icon_dazzle");

            foreach (KeyValuePair<Unit, Unit> pair in LinkedState.Pairs(b))
                if (pair.Key == u || pair.Value == u)
                    o.Add(Penalty, "linked", Loc.T("nightrun.status.linked"), 1, Loc.T("nightrun.status.linked_tip", BattleView.Name((pair.Key == u ? pair.Value : pair.Key).Id), c.LinkPct), null, "nr_icon_linked");

            int afraid = FearState.LeftOn(u);
            if (afraid > 0) o.Add(Penalty, "fear", Loc.T("nightrun.status.fear"), 2, Loc.T("nightrun.status.fear_tip", b.FearPenalty(u)), Loc.TN("nightrun.status.turns_left", afraid, afraid), "nr_icon_fear");


            if (SuppressedState.LayersOn(u) > 0)
            {
                int layers = SuppressedState.LayersOn(u), less = b.SuppressLess(u);
                o.Add(Penalty, "suppressed", Loc.T("nightrun.skill.status_suppressed"), 1, Loc.TN("nightrun.skill.status_suppressed_tip", layers, layers, less, c.SuppressMinCells),
                    Loc.T("nightrun.skill.status_suppressed_fix"), layers >= 3 ? "nr_icon_suppress3" : layers == 2 ? "nr_icon_suppress2" : "nr_icon_suppress", layers > 3 ? layers : 0);
            }

            PinnedState pin = u.State<PinnedState>();
            if (pin != null && pin.Left > 0)
            {
                AllyDef by = pin.By.Count > 0 ? AllyRules.Of(b, b.Find(pin.By[0])) : null;
                int left = pin.Left;
                o.Add(Penalty, "pinned", Loc.T(by != null && by.PinNameKey != null ? by.PinNameKey : "nightrun.status.held", left), 1,
                    by != null && by.PinDescKey != null ? Loc.T(by.PinDescKey, left) : Loc.TN("nightrun.status.pinned_tip", left, left), null,
                    by != null && by.PinIcon != null && Art.Get(by.PinIcon) != null ? by.PinIcon : "nr_icon_pinned", left);
            }


            EliteAffixDef affix = Battle.AffixOf(u);
            if (affix != null)
                o.Add(Good, "elite", Loc.T("nightrun.elite.status", ModText.Of(affix.Source, affix.NameKey)), 0,
                    ModText.Of(affix.Source, new AllyText(affix.DescKey, affix.NumsNow(c))) + (affix.Source == ModApi.Id ? "" : "\n" + ModText.FromLine(affix.Source)), Loc.T("nightrun.elite.resist", c.ElitePainPct), "nr_icon_guard");
            if (b.IsShielded(u)) o.Add(Good, "card_guard", Loc.T("nightrun.card.status_guard"), 0, Loc.T("nightrun.card.status_guard_tip", c.CardGuardCut), Loc.T("nightrun.card.status_guard_fix"), "nr_icon_guard");
            if (b.IsNumb(u))
            {
                int left = u.Cards.NumbUntil - b.Round + 1;
                o.Add(Good, "card_numb", Loc.T("nightrun.card.status_numb"), 0, Loc.T("nightrun.card.status_numb_tip", c.CardNumbCut), Loc.TN("nightrun.status.turns_left", left, left), "nr_icon_pill");
            }
            if (Battle.JamStatus(u))
                o.Add(Penalty, "jammed", Loc.T("nightrun.status.jammed"), 0, Loc.T("nightrun.status.jammed_tip"), Loc.T("nightrun.status.jammed_fix"), "nr_icon_reload");
            Mods(o, b.Guns.Mods, u.States, "nr_icon_pill");
            return o.Done();
        }




        private static void Mods(Builder o, ModBook book, StateBag bag, string icon)
        {
            string name, tip, from;
            for (int i = 0; i < bag.Count; i++) if (ModText.Badge(book, bag, i, out name, out tip, out from)) o.Add(Good, bag[i].Id, name, 0, tip, from, icon);
        }

        private static void PainTiers(Builder o, int pain, RulesConfig c, bool inRoom)
        {
            string fix = inRoom ? Loc.T("nightrun.status.pain_fix", c.PainDecay) : Loc.T("nightrun.status.pain_fix_between", c.PainDecay);
            PainTier tier = PainLevels.Of(pain, c);
            if (tier == PainTier.Over)
                o.Add(Penalty, "pain_over", Loc.T("nightrun.status.pain_over"), 2, Loc.T("nightrun.status.pain_over_tip", pain, c.PainMax, c.PainOverflowRelief), fix, "nr_icon_pain");
            else if (tier == PainTier.Severe)
                o.Add(Penalty, "pain_severe", Loc.T("nightrun.status.pain_severe"), 2, Loc.T("nightrun.status.pain_severe_tip", pain, c.PainMax, c.PainSevereHitPenalty, c.PainSevereApLoss), fix, "nr_icon_pain");
            else if (tier == PainTier.Hurt)
                o.Add(Penalty, "pain", Loc.T("nightrun.status.pain"), 1, Loc.T("nightrun.status.pain_tip", pain, c.PainMax, c.PainHurtHitPenalty), fix, "nr_icon_pain");
        }

        private static void NeedsTiers(Builder o, Needs n, RulesConfig c, bool inRoom)
        {
            if (n == null) return;

            string fedFix = null, waterFix = null;

            if (n.Dehydrated) o.Add(Lethal, "dehydrated", Loc.T("nightrun.term.state_dehydrated"), 2, Loc.T("nightrun.status.dehydrated_tip", c.DehydratedHitPenalty, c.DehydratedHpPerRoom), waterFix);
            if (n.AppetiteSuppressed)
            {


                string eff = n.Starving ? Loc.T("nightrun.status.appetite_tip_starving")
                           : n.Hungry(c) ? Loc.T("nightrun.status.appetite_tip_hungry", n.Fed)
                           : Loc.T("nightrun.status.appetite_tip");
                string left = inRoom ? Loc.TN("nightrun.status.appetite_fix", n.AppetiteRooms, n.AppetiteRooms) : Loc.TN("nightrun.status.appetite_fix_between", n.AppetiteRooms, n.AppetiteRooms);
                o.Add(Good, "appetite", Loc.T("nightrun.term.state_appetite"), 0, eff, left);
            }

            if (n.Chewing) o.Add(Good, "chew_slot", Loc.T("nightrun.term.item_zerochew"), 0, Loc.T("nightrun.skill.chew_slot_tip", c.ZeroChewSlotFedPct, c.ZeroChewSlotStaminaLoss), Loc.T("nightrun.skill.appetite_fix_slot"));

            else if (n.AppetiteSuppressed) { }
            else if (n.Starving) o.Add(Penalty, "starving", Loc.T("nightrun.term.state_starving"), 2, Loc.T("nightrun.status.starving_tip", c.StarvingHitPenalty, c.StarvingApLoss), fedFix);
            else if (n.Hungry(c)) o.Add(Penalty, "hungry", Loc.T("nightrun.term.state_hungry"), 1, Loc.T("nightrun.status.hungry_tip", n.Fed, c.HungryBelow, c.HungryHitPenalty), fedFix);
            if (!n.Dehydrated && n.Thirsty(c)) o.Add(Penalty, "thirsty", Loc.T("nightrun.term.state_thirsty"), 1, Loc.T("nightrun.status.thirsty_tip", n.Water, c.ThirstyBelow, c.ThirstyHitPenalty), waterFix);
            if (n.Sick) o.Add(Penalty, "sick", Loc.T("nightrun.term.state_sick"), n.SickPenalty(c) >= 20 ? 2 : 1, Loc.T("nightrun.status.sick_tip", c.SickHitPenalty), Loc.T("nightrun.status.fix_until_exit"));
            if (n.Poisoned) Poison(o, c);

            if (n.SparingRooms > 0) o.Add(Good, "sparing", Loc.T("nightrun.food.chip_sparing", n.SparingRooms), 0, Loc.T("nightrun.food.chip_sparing_tip", c.SparingPct), RoomsLeft(n.SparingRooms, inRoom));
            if (n.LuckRooms > 0) o.Add(Good, "food_luck", Loc.T("nightrun.food.chip_luck", n.LuckRooms), 0, Loc.T("nightrun.food.chip_luck_tip", c.LuxuryLuck), RoomsLeft(n.LuckRooms, inRoom));
            if (n.NextHeal > 0) o.Add(Good, "next_heal", Loc.T("nightrun.food.chip_heal", n.NextHeal), 0, Loc.T("nightrun.food.chip_heal_tip", n.NextHeal), null);
        }


        private static void Serums(Builder o, Intake ik, RulesConfig c, bool inRoom)
        {
            if (ik == null) return;
            if (ik.SerumRooms > 0) o.Add(Good, "immune_serum", Loc.T("nightrun.food.chip_serum", ik.SerumRooms), 0, Loc.T("nightrun.food.chip_serum_tip"), RoomsLeft(ik.SerumRooms, inRoom));
            if (ik.SteroidRooms > 0) o.Add(Good, "steroid_serum", Loc.T("nightrun.food.chip_steroid", ik.SteroidRooms), 0, Loc.T("nightrun.food.chip_steroid_tip", c.SteroidMaxHp, c.SteroidHeal), RoomsLeft(ik.SteroidRooms, inRoom));
        }


        private static string RoomsLeft(int rooms, bool inRoom)
        {
            return inRoom ? Loc.TN("nightrun.food.rooms_left", rooms, rooms) : Loc.TN("nightrun.food.rooms_left_between", rooms, rooms);
        }

        private static void Poison(Builder o, RulesConfig c)
        {
            o.Add(Lethal, "poisoned", Loc.T("nightrun.term.state_poisoned"), 2, Loc.T("nightrun.status.poisoned_tip", c.PoisonHpPerRoom), Loc.T("nightrun.status.poisoned_fix"));
        }

        private static void Injuries(Builder o, bool light, bool heavy, RulesConfig c)
        {
            if (light) o.Add(OtherBad, "light_injury", Loc.T("nightrun.status.light_injury"), 1, Loc.T("nightrun.status.light_injury_tip", c.LightInjuryBelow), null);
            if (heavy) o.Add(OtherBad, "heavy_injury", Loc.T("nightrun.status.heavy_injury"), 2, Loc.T("nightrun.status.heavy_injury_tip", c.HeavyInjuryBelow), null);
        }


        public static string Flat(List<StatusEntry> list)
        {
            var parts = new List<string>();
            foreach (StatusEntry e in list) parts.Add(e.Tip);
            return string.Join("　", parts.ToArray());
        }


        public static string Sig(List<StatusEntry> list)
        {
            var sb = new System.Text.StringBuilder();
            foreach (StatusEntry e in list) sb.Append(e.Name).Append('|').Append(e.Tone).Append('|').Append(e.Tip).Append('\n');
            return sb.ToString();
        }
    }










    internal static class SideCol
    {

        public const float SlabTop = 12f, SlabBottom = 1068f;

        public const float W = 320f, H = SlabBottom - SlabTop - 16f;

        public static readonly Vector2 Center = new Vector2(780f, 540f - (SlabTop + SlabBottom) / 2f);

        public const float SlabLeft = 1572f;




        public const float Gap = 12f;

        public const float HeadH = 40f, RowsTop = 52f, RowH = 34f, Pad = 10f;

        public const int RowCount = 4;

        public static int RowsShown(bool needs) { return needs ? RowCount : RowCount - 2; }

        public static float RowsBottomOf(bool needs) { return RowsTop + RowsShown(needs) * RowH + 2f; }


        public static float RowY(int r, bool needs) { return RowsTop + (needs ? r : r - 2) * RowH; }





        public static void Rows(RectTransform side, float w, bool needs, RulesConfig cfg, out BattleView.Bar[] bars, out TextMeshProUGUI[] nums)
        {
            const float num = 56f;
            bars = new BattleView.Bar[RowCount];
            nums = new TextMeshProUGUI[RowCount];
            Ui.Box(side, 0f, RowsTop - 6f, w, RowsBottomOf(needs) - RowsTop + 8f, Ui.Panel);


            TextMeshProUGUI[] labs = new TextMeshProUGUI[RowCount];
            float label = 46f;
            for (int r = 0; r < RowCount; r++)
            {
                if (r < 2 && !needs) continue;
                float ry = RowY(r, needs);
                string name = r == 0 ? Loc.T("nightrun.status.bar_fed") : r == 1 ? Loc.T("nightrun.status.bar_water") : r == 2 ? Loc.T("nightrun.status.bar_pain") : Loc.T("nightrun.status.bar_stamina");
                TextMeshProUGUI lt = Ui.Text(side, Pad, ry, 100f, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, name);
                lt.enableWordWrapping = false;
                label = Mathf.Max(label, Mathf.Min(84f, Mathf.Ceil(lt.GetPreferredValues(name, 4000f, 0f).x) + 6f));
                labs[r] = lt;
            }
            float barW = w - 2f * Pad - label - num;
            for (int r = 0; r < RowCount; r++)
            {
                if (r < 2 && !needs) continue;
                float ry = RowY(r, needs);
                int max = r == 0 ? cfg.FedMax : r == 1 ? cfg.WaterMax : r == 2 ? cfg.PainMax : cfg.StaminaMax;
                labs[r].rectTransform.sizeDelta = new Vector2(label, 28f);
                if (r == 2) Ui.PonderArea(side, Pad, ry, w - 2f * Pad, RowH, "bar:pain");
                bars[r] = BattleView.StatBar(side, Pad + label, barW - 6f, max, false, ry + 2f);
                nums[r] = Ui.Text(side, Pad + label + barW, ry, num, 28f, 15f, TextAlignmentOptions.Left, Ui.Dim);
            }
        }


        public static void SetRows(BattleView.Bar[] bars, TextMeshProUGUI[] nums, Needs n, int pain, int stamina, RulesConfig cf, int staminaCap = 0)
        {
            int cap = staminaCap > 0 ? staminaCap : cf.StaminaMax;
            if (bars.Length > 3 && bars[3] != null) bars[3].Max = cap;
            BattleView.SetBar(bars[2], pain, PainLevels.Of(pain, cf) >= PainTier.Severe ? MachineryStyle.PROGRESS_FILL_DANGER : MachineryStyle.PROGRESS_FILL_WARNING);
            if (nums[2] != null) nums[2].text = pain + "/" + cf.PainMax;

            if (bars.Length > 3 && bars[3] != null)
            {
                BattleView.SetBar(bars[3], stamina, stamina < cf.VolleyStamina ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL);
                if (nums[3] != null) nums[3].text = stamina + "/" + cap;
            }
            if (n == null || bars[0] == null) return;
            BattleView.SetBar(bars[0], n.Fed, n.Starving ? MachineryStyle.PROGRESS_FILL_DANGER : n.Hungry(cf) ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL);
            BattleView.SetBar(bars[1], n.Water, n.Dehydrated ? MachineryStyle.PROGRESS_FILL_DANGER : n.Thirsty(cf) ? MachineryStyle.PROGRESS_FILL_WARNING : MachineryStyle.PROGRESS_FILL);
            nums[0].text = n.Fed.ToString();
            nums[1].text = n.Water.ToString();
        }





        public static void MoveLog(Image box, TextMeshProUGUI head, TextMeshProUGUI text, float top, float w, float h)
        {
            bool room = h - top >= LogMinH;
            if (box != null) box.gameObject.SetActive(room);
            if (head != null) head.gameObject.SetActive(room);
            if (text != null) text.gameObject.SetActive(room);
            if (box != null)
            {
                RectTransform rt = box.rectTransform;
                rt.anchoredPosition = new Vector2(0f, -top);
                rt.sizeDelta = new Vector2(w, h - top);
            }
            if (head != null) head.rectTransform.anchoredPosition = new Vector2(10f, -(top + 4f));
            if (text != null)
            {
                RectTransform rt = text.rectTransform;
                rt.anchoredPosition = new Vector2(10f, -(top + 30f));
                rt.sizeDelta = new Vector2(w - 20f, Mathf.Max(20f, h - top - 36f));
            }
        }


        private const float LogMinH = 56f;


        private static readonly Dictionary<string, float> _lineH = new Dictionary<string, float>();






        public static string FitLog(TextMeshProUGUI text, List<string> lines, bool lastBright)
        {
            if (text == null || lines == null || lines.Count == 0) return "";
            Vector2 size = text.rectTransform.sizeDelta;
            float w = size.x, h = size.y;
            if (_lineH.Count > 4000) _lineH.Clear();
            int from = lines.Count;
            float used = 0f;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                string s = TipBox.NoBreak(lines[i] ?? "");
                string key = w + "\u0001" + text.fontSize + "\u0001" + s;
                float lh;
                if (!_lineH.TryGetValue(key, out lh)) { lh = text.GetPreferredValues(s, w, 0f).y; _lineH[key] = lh; }
                if (from < lines.Count && used + lh > h) break;
                used += lh;
                from = i;
            }
            string all = JoinLog(lines, from, lastBright);

            while (from < lines.Count - 1 && text.GetPreferredValues(all, w, 0f).y > h + 0.5f)
            {
                from++;
                all = JoinLog(lines, from, lastBright);
            }
            return all;
        }

        private static string JoinLog(List<string> lines, int from, bool lastBright)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = from; i < lines.Count; i++)
            {
                bool bright = lastBright && i == lines.Count - 1;
                sb.Append(bright ? "" : "<color=#9A938C>").Append(TipBox.NoBreak(lines[i] ?? "")).Append(bright ? "" : "</color>");
                if (i < lines.Count - 1) sb.Append('\n');
            }
            return sb.ToString();
        }
    }




    internal static class StatusChips
    {
        public const float H = 24f, Gap = 4f, PadX = 7f, Size = 14f;






        public static float Draw(RectTransform parent, float w, List<StatusEntry> list, RectTransform tipLayer, float ox, float oy, float tipBoundsW, float tipBoundsH, List<ChipHover> chips)
        {
            if (chips != null) chips.Clear();
            float x = 0f, y = 0f;
            bool any = false;
            foreach (StatusEntry e in list)
            {
                Color bg = StatusList.ToneColor(e.Tone);
                TextMeshProUGUI probe = Ui.Text(parent, 0f, 0f, 400f, H, Size, TextAlignmentOptions.Center, Ui.PanelDark, e.Name);
                probe.enableWordWrapping = false;
                float tw = Mathf.Ceil(probe.GetPreferredValues(e.Name, 1000f, H).x);
                float cw = Mathf.Min(w, tw + 2f * PadX);
                if (x > 0f && x + cw > w) { x = 0f; y += H + Gap; }
                Image box = Ui.Box(parent, x, y, cw, H, bg, true);
                RectTransform trt = probe.rectTransform;
                trt.SetParent(box.transform, false);
                trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0f, 1f);
                trt.anchoredPosition = Vector2.zero;
                trt.sizeDelta = new Vector2(cw, H);
                probe.fontStyle = FontStyles.Bold;
                ChipHover hv = box.gameObject.AddComponent<ChipHover>();
                hv.Tip = e.Tip;
                hv.Layer = tipLayer;
                hv.X = ox + x; hv.Y = oy + y; hv.W = cw; hv.Hh = H;
                hv.BoundsW = tipBoundsW; hv.BoundsH = tipBoundsH;
                hv.Name = e.Name;
                if (chips != null) chips.Add(hv);
                x += cw + Gap;
                any = true;
            }
            return any ? y + H : 0f;
        }
    }


    internal class ChipHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string Tip, Name;
        public RectTransform Layer;
        public float X, Y, W, Hh, BoundsW, BoundsH;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (BattleView.RealInputBlocked) return;
            ProbeLog.Try("状态小块悬停", () => Show());
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (BattleView.RealInputBlocked) return;
            ProbeLog.Try("状态小块离开", () => TipBox.Clear(Layer));
        }



        public Func<float> BesideX;

        public Action Shown;

        public void Show()
        {
            if (Shown != null) Shown();
            float bx;
            if (BesideX != null) { bx = BesideX(); TipBox.Show(Layer, Tip, X, Y, W, Hh, BoundsW, BoundsH, float.IsNaN(bx) ? (float?)null : bx, float.IsNaN(bx)); }
            else TipBox.Show(Layer, Tip, X, Y, W, Hh, BoundsW, BoundsH);
        }
    }





    internal static class TipBox
    {
        public const float W = 300f, Pad = 8f, Size = 14f;

        public static string DevLast { get; private set; }
        public static Vector2 DevLastAt { get; private set; }
        public static Vector2 DevLastSize { get; private set; }


        public static string NoBreak(string s)
        {
            return string.IsNullOrEmpty(s) ? s : System.Text.RegularExpressions.Regex.Replace(s, "([-+])([0-9]+)", "<nobr>$1$2</nobr>");
        }

        public static void Clear(RectTransform layer)
        {
            if (layer == null) return;
            for (int i = layer.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(layer.GetChild(i).gameObject);
        }

        public static Rect Show(RectTransform layer, string tip, float ax, float ay, float aw, float ah, float boundsW, float boundsH, float? fixedX = null, bool above = false, float width = W, float size = Size)
        {
            if (layer == null) return default(Rect);
            DevLayoutExport.NoteTipLayer(layer);
            Clear(layer);
            if (string.IsNullOrEmpty(tip)) return default(Rect);
            float w = Mathf.Min(width, boundsW);
            string shown = NoBreak(tip);
            TextMeshProUGUI text = Ui.Text(layer, 0f, 0f, w - 2f * Pad, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, shown);

            text.ForceMeshUpdate();
            float h = Mathf.Ceil(Mathf.Max(text.GetPreferredValues(shown, w - 2f * Pad, 0f).y, text.GetRenderedValues(false).y)) + 2f * Pad;
            float x = Mathf.Clamp(ax + aw / 2f - w / 2f, 0f, Mathf.Max(0f, boundsW - w));
            float y = ay + ah + 4f;
            if (fixedX.HasValue) { x = fixedX.Value; y = Mathf.Max(0f, Mathf.Min(ay, boundsH - h)); }
            else if (above) y = Mathf.Max(0f, ay - h - 4f);
            else if (y + h > boundsH) y = Mathf.Max(0f, ay - h - 4f);
            Ui.Box(layer, x, y, w, h, Ui.Panel);
            Ui.Frame(layer, x, y, w, h, 2f, Ui.Cyan);
            RectTransform trt = text.rectTransform;
            trt.SetAsLastSibling();
            trt.anchoredPosition = new Vector2(x + Pad, -(y + Pad - 2f));
            trt.sizeDelta = new Vector2(w - 2f * Pad, h - 2f * Pad + 4f);
            DevLast = tip;
            DevLastAt = new Vector2(x, y);
            DevLastSize = new Vector2(w, h);
            return new Rect(x, y, w, h);
        }
    }
}
