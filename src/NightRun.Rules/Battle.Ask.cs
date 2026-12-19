using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public sealed partial class Battle
    {



        public bool TakesYourThings(Unit u)
        {
            CardDef c = CurrentCard(u);
            if (c == null) return false;
            if (u.Intent.Kind == IntentKind.Flee) return u.Stolen >= 0 || u.Grabbed != null;
            return (c.Fx & (CardFx.Steal | CardFx.Disarm | CardFx.Pilfer)) != 0;
        }




        public int MyAp { get { return Player.AP; } }

        public int MyKeys(int card) { return Player.Keys != null && card >= 0 && card < Player.Keys.Length ? Player.Keys[card] : 0; }


        public int MyApLack(int cost) { return Math.Max(1, cost - Player.AP); }


        public bool MyApShort(int cost) { return Player.AP < cost; }


        public int MyStamina { get { return Player.Stamina; } }


        public int MyStaminaLack(int need) { return Math.Max(1, need - Player.Stamina); }


        public int MyStaminaRoom { get { return StaminaCap - Player.Stamina; } }


        public int MySprintMoves { get { return Player.SprintMoves; } }


        public int ApAfterMoves(Unit u, int moves)
        {
            int ap = u.AP - MoveCost();
            return moves >= 2 ? ap - Cfg.CostOther : ap;
        }


        public bool ApCoversAttack(int ap)
        {
            int cheapest = HandAp(0);
            for (int h = 1; h < ActingAlly.Hands.Length; h++) cheapest = Math.Min(cheapest, HandAp(h));
            return ap >= cheapest;
        }


        public int MoveCostExtra { get { return MoveCost() - Cfg.CostOther; } }




        public int MyHandCount { get { return Player.Hands.Length; } }


        public HeldItem MyHand(int hand) { return hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null; }


        public int MyGrenades25Of(AmmoKind k) { return UnderRounds.Of(Player.Grenades25By, k); }


        public AmmoKind MyUnderKind(int hand)
        {
            HeldItem h = hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null;
            return h != null && h.Weapon != null ? h.Weapon.UnderKind : AmmoKind.Standard;
        }


        public bool MyHandBlocked(int hand) { return TwoHands.Blocked(Player.Hands, hand); }


        public int MyTwoHandHolder { get { return TwoHands.Holder(Player.Hands); } }


        public bool MyAnyJammed
        {
            get { foreach (HeldItem h in Player.Hands) if (h != null && h.Jammed) return true; return false; }
        }


        public int MyAimedHand { get { return Player.AimedHand; } }


        public List<CellCharge> MyCells { get { return Player.Cells; } }


        public int MySpareRounds(int caliber, AmmoKind kind)
        {
            int have;
            return Player.Ammo.TryGetValue(AmmoKeys.Key(caliber, kind), out have) ? Math.Max(0, have) : 0;
        }


        public bool MyCarriesRounds(int caliber, AmmoKind kind) { return Player.Ammo.ContainsKey(AmmoKeys.Key(caliber, kind)); }


        public int MySpareTotal(int caliber) { return AmmoKeys.Total(Player.Ammo, caliber); }


        public Dictionary<int, int> MyAmmoCopy() { return new Dictionary<int, int>(Player.Ammo); }


        public int MyAmmoAt(int key) { int n; Player.Ammo.TryGetValue(key, out n); return n; }


        public int MyGrenades25 { get { return Player.Grenades25; } }


        public int MyItemCount(ItemKind kind) { return Player.Items[(int)kind]; }


        public int MyTraps { get { return Player.Traps; } }


        public bool MyLight { get { return Player.UtilityLight; } }


        public WeaponSpec MyUtilityBlade { get { return Player.UtilityBlade; } }



        public int MyMaxHp { get { return Player.MaxHp; } }


        public int MyArmorDur { get { return ArmorDurOf(Player); } }
        public int MyArmorMax { get { return ArmorMaxOf(Player); } }


        public int MyArmor { get { return Player.Armor; } }


        public bool MyArmorFixable
        {
            get { if (Player.Kit == null) return false; foreach (var p in Player.Kit.Pieces) if (p.Fixable) return true; return false; }
        }


        public bool SprintBlockedByReinforced { get { return ActingAlly.ArmorWeight == ArmorWeight.Medium; } }


        public ArmorPiece[] ArmorPiecesOf(Unit u) { return u != null && u.Kit != null ? u.Kit.CopyPieces() : new ArmorPiece[0]; }


        public ArmorWeight WeightNow(Unit u) { return u != null ? u.ArmorWeight : ArmorWeight.None; }


        public int ArmorCapNow(Unit u, int baseCap) { int cut = ArmorCapCut(u); return cut < 0 ? baseCap + cut : 0; }


        public int ArmorFloorNow(Unit u) { int f = ArmorFloor(u); return f > Cfg.HitMin ? f : 0; }


        public int MyArmorCap() { return ArmorCapNow(Player, Cfg.YourHitMax); }


        public int EnemyArmorCap(Unit u) { return ArmorCapNow(u, Cfg.HitMax); }





        public void EnemyShotArmor(Unit u, ShotPreview v, out int blocked, out int tear)
        {
            blocked = 0; tear = 0;
            Unit t = Player;
            WeaponSpec w = u != null && u.Gun != null ? u.Gun.Weapon : null;
            if (t == null || (t.Kit == null && !HoldsShield(t)) || w == null || !v.Visible) return;
            if (v.Grenade)
            {
                DamageCalc g = u.Intent.Card == CardKind.GrenadeShot ? GrenadeRawOf(v.GrenadeKind, v.Aim, t.Pos).Pct(EnemyDamagePct) : GrenadeBlastRaw(true);
                blocked = Math.Max(0, g.Ceil() - v.Damage);
                tear = ArmorDefs.GrenadeStrike(false, Cfg).Tear;
                return;
            }
            ArmorStrike es = EnemyStrike(u, w);
            if (v.Fan != null)
            {
                int n = PelletCount(u, w);
                DamageCalc all = EnemyPelletRaw(w, n);
                blocked = Math.Max(0, all.Ceil() - PelletArmorCut(all, n, t, es, v.From));
                tear = es.Tear * n;
                return;
            }
            DamageCalc raw = EnemyGunRaw(u, w, w.Shotgun ? ShotgunBand(u, v.From, t.Pos) : v.Distance).Pct(HardShotPct(u));
            blocked = Math.Max(0, raw.Ceil() - ArmorCut(raw, t, es, v.From));
            tear = es.Tear;
        }


        public void EnemyMeleeArmor(Unit u, int dmgBonus, out int blocked, out int tear)
        {
            blocked = 0; tear = 0;
            Unit t = Player;
            if (t == null || (t.Kit == null && !HoldsShield(t)) || u == null) return;
            DamageCalc raw = EnemyMeleeRaw(u, dmgBonus);
            blocked = Math.Max(0, raw.Ceil() - EnemyMeleeDamage(u, t, dmgBonus));
            tear = MeleeStrikeOf(u).Tear;
        }



        public bool MyWatching { get { return Player.Watching; } }

        public bool MySkillUsedUp(ActionType t)
        {
            if (t == ActionType.HandShot) return Player.HandUse != null && Player.HandUse.Shot;
            if (t == ActionType.Charge) return Player.ChargeUsed;
            return t == ActionType.Volley ? Player.VolleyUsed : t == ActionType.Cqb && Player.CqbUsed;
        }

        public bool MyHandBlade { get { return MyHandShotDamage > 0; } }
        public int MyHandShotDamage { get { return Player.UtilityHand != null ? Player.UtilityHand.ShotDmg : 0; } }
        public bool MyRetaliating { get { return Player.Retaliating; } }
        public bool MyGuarding { get { return Player.Guarding; } }




        public bool MyHasNeeds { get { return Player.Needs != null; } }


        public List<KeyValuePair<string, int>> MyNeedStates()
        {
            return Player.Needs != null ? Player.Needs.States(Cfg) : new List<KeyValuePair<string, int>>();
        }


        public Needs MyNeeds { get { return Player.Needs; } }


        public bool MyDrankThisRoom { get { return Player.Intake != null && Player.Intake.RoomBooze > 0; } }


        public int MyBoozeHit { get { return Player.Intake != null ? Player.Intake.BoozeHit(Cfg) : 0; } }




        public int ClearJamCost(WeaponSpec w) { return w.FreeReload ? 0 : Cfg.CostOther; }


        public int UnderReloadCost { get { return Math.Max(0, Cfg.UnderGrenadeReloadCost); } }


        public int ThrowApCost { get { return Cfg.ThrowCost; } }


        public int TrapSetCost { get { return Cfg.TrapCost; } }
        public int TrapTakeCost { get { return Cfg.TrapTakeCost; } }


        public int FixArmorCost { get { return Cfg.ArmorFixCost; } }


        public int LockOpenCost(bool crowbar) { return (crowbar ? Cfg.LockCrowbarCost : Cfg.LockWireCost) * Cfg.CostOther; }




        public DamageCalc GrenadeBlastRaw(bool center)
        {
            return DamageCalc.Of(center ? Cfg.GrenadeDamageCenter : Cfg.GrenadeDamageEdge).Pct(EnemyDamagePct);
        }





        public int CardShownDamage(Unit u)
        {
            return CardDamage(u) <= 0 ? 0 : EnemyMeleeRaw(u, u.Intent.Kind == IntentKind.Charge ? Cfg.ChargeDamageBonus : 0).Ceil();
        }


        public FoeMeleeParts FoeMelee(Unit u, bool charge)
        {
            int hit = charge ? Cfg.ChargeHitBonus : 0, dmg = charge ? Cfg.ChargeDamageBonus : 0, blocked, tear;
            var m = new FoeMeleeParts
            {
                Base = u.AttackHit, Charge = hit, Pain = PainHitPenalty(u), Dazzle = DazzlePenalty(u), Wound = BodyParts.HitLoss(Cfg, u),
                Dodge = (int)Math.Round(DodgeTotal(Player, 0)), Luck = -LuckHit, Fierce = EnemyHitBonus,
                Damage = EnemyMeleeDamage(u, Player, dmg), DamageBase = MeleeBase(u) + dmg
            };
            HitOdds odds = EnemyMeleeOdds(u, hit, null);
            m.Chance = odds.P; m.FirstPct = odds.A; m.DodgePct = odds.G;
            m.Limit = m.FirstPct - (m.Base + m.Charge - m.Pain - m.Dazzle - m.Wound - Math.Min(0, m.Dodge) + m.Luck + m.Fierce);
            EnemyMeleeArmor(u, dmg, out blocked, out tear);
            m.Blocked = blocked;
            m.Tear = tear;
            m.DamagePct = DamageCalc.Of(m.DamageBase).Pct(EnemyDamagePct).Ceil() - m.DamageBase;
            m.DamageWound = m.DamageBase + m.DamagePct - m.Damage - blocked;
            return m;
        }


        public bool StrongGun(WeaponSpec w) { return w != null && w.IsGun && (w.Grenade || GunPool.For(Cfg).TierOf(GunPool.Score(w, Cfg)) >= 2); }


        public int EnemyBandShotsAt(Unit u, Pos at) { return EnemyBand.Showing(u) ? EnemyBand.ShotsAt(this, u, at) : -1; }


        public int PinnedState { get { int r = Player.PinnedApRound; return r == 0 ? 0 : r == Round ? 1 : r == Round + 1 ? 2 : 0; } }





        public int EnemyShotShown(Unit u, CardDef c, out int shots)
        {
            shots = 1;
            if (u == null || u.Gun == null || u.Gun.Weapon == null) return 0;
            WeaponSpec w = u.Gun.Weapon;
            ShotPreview v = PreviewEnemyShot(u);
            if (v.Grenade) return v.Chance > 0 ? GrenadeRawOf(v.GrenadeKind, u.Pos, u.Pos).Pct(EnemyDamagePct).Ceil() : 0;
            shots = c != null && c.Shots > 0 ? c.Shots * c.OpenCount : Math.Max(1, v.Shots);
            if (u.Intent.Card == CardKind.GunBand) shots = Math.Max(1, Math.Min(EnemyBand.FullShots(Cfg, w), u.Gun.Loaded));
            if (w.Barrels > 0) shots = u.Intent.Card == CardKind.ShotgunSlug ? 1 : EnemyBlasts(u.Gun, c != null ? c.Shots : 0);
            if (w.Shotgun && u.Intent.Card != CardKind.ShotgunSlug) return EnemyPelletRaw(w, PelletCount(u, w)).Ceil();
            return EnemyGunRaw(u, w, w.Shotgun ? ShotgunBand(u, v.Stand, TargetFor(u).Pos) : v.Distance).Pct(HardShotPct(u)).Ceil();
        }





        public void ArmorShown(Unit u, int dur, out int fix, out int pct)
        {
            fix = 0; pct = 0;
            if (u == null || u.Kit == null) return;
            bool now = dur == u.Kit.Dur;
            int max = Math.Max(1, u.Kit.Max);
            double f = 0, e = 0;
            foreach (ArmorPiece p in u.Kit.Pieces)
            {
                if (p.Max <= 0) continue;
                double part = now ? (double)Math.Max(0, Math.Min(p.Dur, p.Max)) / p.Max : Math.Min(1.0, (double)dur / max);
                f += p.Prot * part;
                e += p.Eff * part;
            }
            fix = (int)Math.Floor(f + 1e-6);
            pct = (int)Math.Floor(Math.Min(Cfg.ArmorEffCapPermille, e) / 10.0 + 1e-6);
        }


        public bool AlertFullAt(int level) { return level >= Cfg.AlertBarMax; }


        public bool AlertSuspectAtLevel(int level) { return level >= Cfg.AlertSuspectAt; }


        public bool AlertEnteredSuspect(int from, int to) { return !AlertSuspectAtLevel(from) && AlertSuspectAtLevel(to) && !AlertFullAt(to); }


        public bool AlertLeftSuspect(int from, int to) { return AlertSuspectAtLevel(from) && !AlertSuspectAtLevel(to); }




        public BandPlan PreviewBand(int hand, Pos a, Pos b) { return MgBand.Plan(this, ActingAlly, hand, a, b); }


        public bool BandWalked { get { return ActingAlly.WalkedRound == Round; } }


        internal HitOdds HitAtCell(WeaponSpec w, Unit u) { return ShotOddsAt(ActingAlly, ActingAlly.Pos, w, u.Pos, 0, YourM(w, u, 0, 0)); }





        public string EnemyLogLine(Unit u)
        {
            if (u == null) return "";
            string head = u.Kind + "#" + u.Id + " (" + u.Pos.X + "," + u.Pos.Y + ")";
            if (u.Down) return head + " 倒下";
            string face;
            switch (u.Facing) { case Dir.Right: face = "朝右"; break; case Dir.Down: face = "朝下"; break; case Dir.Left: face = "朝左"; break; default: face = "朝上"; break; }
            string mood;
            switch (u.Mood) { case Mood.Hostile: mood = "敌意"; break; case Mood.Unaware: mood = "未发现"; break; case Mood.Challenging: mood = "喝问"; break; case Mood.Waiting: mood = "等着谈"; break; default: mood = "放行"; break; }
            string sees = "?";
            if (Player != null) { try { sees = Sees(u, Player.Pos, u.Mood == Mood.Hostile) ? "看见你" : "没看见你"; } catch (Exception) { sees = "?"; } }
            Intent it = u.Intent;
            string intent = it.Kind.ToString();
            if (it.Card != CardKind.None) intent += "/" + it.Card;
            if (it.Kind != IntentKind.None && it.Kind != IntentKind.Wait && it.Kind != IntentKind.Stunned)
                intent += " 落脚 (" + it.Dest.X + "," + it.Dest.Y + ")" + (it.TargetId > 0 ? " 目标#" + it.TargetId : "");
            return head + " " + face + " " + mood + " " + sees + " 血 " + u.Hp + "/" + u.MaxHp + (u.StunTurns > 0 ? " 晕" + u.StunTurns : "") + " 意图=" + intent;
        }
    }





    public struct FoeMeleeParts
    {
        public int Chance, FirstPct, DodgePct, Base, Charge, Pain, Dazzle, Wound, Dodge, Luck, Fierce, Limit;
        public int Damage, DamageBase, DamagePct, DamageWound, Blocked, Tear;
    }
}
