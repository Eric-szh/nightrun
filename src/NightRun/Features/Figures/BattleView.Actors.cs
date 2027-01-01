using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static partial class BattleView
    {

        private static FigureBook _figureBook;

        private static FigureBook Book { get { return _figureBook ?? (_figureBook = new FigureBook()); } }
        private static readonly Dictionary<string, FigureParts> _figureParts = new Dictionary<string, FigureParts>(StringComparer.Ordinal);
        private static readonly Dictionary<string, FigureItem> _figureItems = new Dictionary<string, FigureItem>(StringComparer.Ordinal);
        private static readonly Dictionary<string, FigureLook> _figureLooks = new Dictionary<string, FigureLook>(StringComparer.Ordinal);


        private struct FigureMemo { public string Sig, Id; public FigureLook Look; }
        private static readonly Dictionary<int, FigureMemo> _figureMemo = new Dictionary<int, FigureMemo>();

        private static void ForgetFigures()
        {
            foreach (FigureLook l in _figureLooks.Values) if (l != null) l.Drop();
            _figureBook = null;
            _figureParts.Clear(); _figureItems.Clear(); _figureLooks.Clear(); _figureMemo.Clear(); _fell.Clear();
        }




        private static FigureLook FigureOf(Unit u)
        {
            if (u.Id == Battle.HeroId) return HeroOf(u);
            AllyValue body = BodyFor(_b, u);
            if (body == null) return null;
            FigureMemo was;
            bool known = _figureMemo.TryGetValue(u.Id, out was);

            if (known && !u.Def.Carrier && (u.Down && !u.Captive || _toppling.Contains(u.Id))) return was.Look;
            FigureMemo now = Dress(_b, u, body, known ? was : default(FigureMemo));
            _figureMemo[u.Id] = now;
            return now.Look;
        }


        private static AllyValue BodyFor(Battle b, Unit u)
        {
            AllyValue body = FigureBook.BodyOf(b, u);
            bool lost = body == null && u.Def.Theirs != null && u.Def.Theirs.Picture != null && FoePicture(u) == null;
            return lost ? u.Def.Body : body;
        }


        private static FigureLook HeroOf(Unit u)
        {
            FigureMemo was;
            bool known = _figureMemo.TryGetValue(u.Id, out was);
            if (known && (u.Down || _toppling.Contains(u.Id))) return was.Look;
            var sig = new System.Text.StringBuilder(Looks.Current.ToJson());
            Func<HeldItem, string> lookOf = LookOf(_b, u);
            for (int i = 0; i < u.Hands.Length; i++)
            {
                HeldItem h = u.Hands[i];
                if (h == null) { sig.Append('|'); continue; }
                GameItem item = RunSession.HandItem(i);
                sig.Append('|').Append(h.Weapon?.Id).Append(h.IsLight ? "灯" : "").Append(lookOf(h));
                if (item != null) sig.Append(item.identifier).Append(HeldMods.Of(item).Key);
            }
            bool bloody = Bloody(u), cracked = Cracked(u);
            sig.Append('|').Append(bloody).Append(cracked);
            string now = sig.ToString();
            if (known && now == was.Sig) return was.Look;
            FigureLook l = null;
            ProbeLog.Try("拼主角", () => l = HeroFigure(u.Hands, RunSession.HandItem, lookOf, bloody, cracked));
            _figureMemo[u.Id] = new FigureMemo { Sig = now, Look = l };
            return l;
        }


        private static Func<HeldItem, string> LookOf(Battle b, Unit u)
        {
            return h => GunLooks.Ask(b.Guns, u.States, h, h.Weapon != null ? b.ModeOf(h.Weapon) : null);
        }


        private static FigureMemo Dress(Battle b, Unit u, AllyValue body, FigureMemo was)
        {
            string item, cls, item2, cls2;
            bool left;
            Holding(b, u, out item, out cls, out item2, out cls2, out left);
            bool plate = MercPlated(u), gun = Looks.GunClassName(cls), calm = Packs.Neutral(u);
            string sig = item + "|" + cls + "|" + item2 + "|" + left + "|" + calm + "|" + plate + "|" + (u.IsAlly ? FoePicture(u) : null);
            if (sig == was.Sig) return was;
            string id = u.Down && was.Id != null ? was.Id : FigureBook.Ask(b, u, body, gun, cls, plate);
            if (id != null && calm && Book.Body(id)?.Carry != null) item = CarryItem + id;
            return new FigureMemo { Sig = sig, Id = id, Look = id != null ? LookFor(id, item, cls, item2, cls2, left) : null };
        }

        private static FigureLook LookFor(string id, string item, string cls, string item2, string cls2, bool left)
        {
            string key = id + "|" + item + "|" + cls + "|" + item2 + "|" + left;
            FigureLook l;
            if (_figureLooks.TryGetValue(key, out l)) return l;
            FigureParts parts = PartsOf(id);
            if (parts != null)
                try { l = new FigureLook(Book, parts, ItemFor(item, cls), ItemFor(item2, cls2), left, cls == "smg"); }
                catch (FormatException e) { FigureBook.Told(id, e.Message + "，不画会动的"); }
            return _figureLooks[key] = l;
        }


        private static FigureParts PartsOf(string id)
        {
            FigureParts p;
            if (_figureParts.TryGetValue(id, out p)) return p;
            BodyDef body = Book.Body(id);
            if (body == null) return _figureParts[id] = null;
            try { p = new FigureParts(body, Book.Skeleton(body), SheetOf); }
            catch (FormatException e)
            {
                FigureBook.Told(id, e.Message + (body.Like == id ? "" : "，照 " + body.Like + " 画"));
                _figureParts[id] = null;
                if (body.Like != id) p = PartsOf(body.Like);
            }
            return _figureParts[id] = p;
        }


        private static Pix SheetOf(string name)
        {
            Sprite s = Art.Get(name);
            return s != null ? Framed(s) : null;
        }




        private static void Holding(Battle b, Unit u, out string item, out string cls, out string item2, out string cls2, out bool left)
        {
            item = cls = item2 = cls2 = null; left = false;
            if (!u.IsAlly)
            {
                InHand(u, out item, out cls);
                if (u.Gun2 != null && u.Gun2.Weapon != null && !u.ThrewDown) { item2 = u.Gun2.Weapon.Id; cls2 = GunClass(u.Gun2); }
                return;
            }
            int main, two;
            PickHands(h =>
            {
                WeaponSpec w = b.WeaponInHand(u, h);
                return w == null || w.Class == WeaponClass.Unarmed ? -1 : w.IsGun ? 2 : 1;
            }, out main, out two);
            if (main >= 0) { WeaponSpec w = b.WeaponInHand(u, main); item = w.Id; cls = w.IsGun ? GunClass(u.Hands[main]) : Looks.MeleeClassName(w.Class); left = main == 0; }
            if (two >= 0) { WeaponSpec w = b.WeaponInHand(u, two); item2 = w.Id; cls2 = w.IsGun ? GunClass(u.Hands[two]) : Looks.MeleeClassName(w.Class); }
        }


        private static FigureItem ItemFor(string item, string cls)
        {
            if (item == null || item == BareItem) return null;
            string key = item + "|" + cls;
            FigureItem f;
            if (_figureItems.TryGetValue(key, out f)) return f;
            if (item.StartsWith(CarryItem, StringComparison.Ordinal)) return _figureItems[key] = Carried(Book.Body(item.Substring(CarryItem.Length)), key);
            if (item == CrateItem) return _figureItems[key] = HeldPicture.ForBox(SheetOf(CratePicture), key);
            Pix p = ItemPix(item);
            if (p != null) f = HeldPicture.ForFigure(p, cls, _b != null ? _b.Guns.Table.HoldOf(item) : null, null);
            else if ((p = ItemPix(StandInItem(cls))) != null) f = HeldPicture.ForFigure(p, cls, null, null);
            if (f != null) f.Key = key;
            return _figureItems[key] = f;
        }


        private static FigureItem ThrownItem(ItemKind kind)
        {
            string key = "扔|" + kind;
            FigureItem f;
            if (_figureItems.TryGetValue(key, out f)) return f;
            Sprite s = ThrowIcon(kind);
            int gx, gy;
            Pix p = s != null ? HeldDownscale.Make(HeldDownscale.SpritePixels(s), HeldDownscale.Style.Gun, ThrownSize, out gx, out gy) : null;
            return _figureItems[key] = p != null ? new FigureItem(p, key) : null;
        }
        private const int ThrownSize = 11;




        private static bool FigureDraw(RectTransform obj, Unit u, float px, float py)
        {
            FigureLook look = FigureOf(u);
            FigureActor a = obj.GetComponent<FigureActor>();
            if (look == null) { if (a != null) UnityEngine.Object.Destroy(a); return false; }
            bool captain = _b.IsCaptain(u) && !u.Down, faction = !u.IsAlly && u.Identity == Identity.Faction;
#if !NR_RELEASE
            if (captain) DevCaptainOutlined++;
            else if (faction) DevOutlined = _figureMemo[u.Id].Id;
#endif
            Image rim = captain || faction ? Ui.Box(obj, 0f, 0f, 1f, 1f, captain ? ColCaptain : ColFaction) : null, body = Ui.Box(obj, 0f, 0f, 1f, 1f, BodyTint(true, Ambient));
            ShadeUnder(body, ShadeKind.Body);
            if (a == null) a = FigureActor.On(obj, u.Id);
            Vector2 foot; float unit;
            Stance(look, u, px, py, _cell, out foot, out unit);
            a.Show(look, ShownFacing(u), body, rim, foot, unit, PostureOf(u));
            if (u.Id == Battle.HeroId) { a.Point(Angle(AimedAt(u))); DevPlayerLook = "会动的 " + look.Held; }
            else a.Point(Angle(StrikeFaces(u.Id)));
            return true;
        }


        private static void Stance(FigureLook look, Unit u, float px, float py, float cell, out Vector2 foot, out float unit)
        {
            Stance(look, px, py, cell, out foot, out unit);
            unit *= GrowScale(u);
        }


        private static void Stance(FigureLook look, float px, float py, float cell, out Vector2 foot, out float unit)
        {
            float one = cell / FigureLook.CellPixels;
            unit = one * look.Scale;
            foot = new Vector2(px + cell / 2f, py + cell - FigureLook.Sole * one);
        }


        private static bool FigureLying(RectTransform layer, Unit u, float px, float py)
        {
            FigureLook look = FigureOf(u);
            KeyValuePair<string, bool> how;
            if (!_fell.TryGetValue(u.Id, out how)) how = new KeyValuePair<string, bool>(MotionSlots.Fall, u.Facing == Dir.Left);
            MotionDef fall = look != null ? look.Motion(how.Key) : null;
            if (fall == null) return false;
            Image lies = FigureStatic(layer, look, u, fall, fall.Frames - 1, px, py, _cell, how.Value, BodyTint(true, Ambient));
            Vector2 foot; float unit;
            Stance(look, u, px, py, _cell, out foot, out unit);
            lies.gameObject.AddComponent<FigureLies>().Set(look, fall, how.Value, foot, unit);
            if (u.Id == Battle.HeroId) DevPlayerLook = "会动的（倒地）" + how.Key;
            return true;
        }

        private static Image FigureStatic(RectTransform layer, FigureLook look, Unit u, MotionDef m, int frame, float px, float py, float cell, bool left, Color col)
        {
            Vector2 foot; float unit;
            Stance(look, u, px, py, cell, out foot, out unit);
            var view = new FigureView(left ? 180 : 0);
            Image img = Ui.Box(layer, 0f, 0f, 1f, 1f, col);
            FigureActor.Place(look.Cel(m, frame, view, -1, null), view.Flip, foot, unit, img, null);
            return img;
        }


        private static void WithHeldItems(HeldItem[] hands, Action<Func<int, GameItem>> use)
        {
            GameItem[] held = Array.ConvertAll(hands, h => h != null && h.Weapon != null ? DirectoryMaster.Item(h.Weapon.Id, false) : null);
            use(h => held[h]);
            foreach (GameItem g in held) if (g != null) g.Destroy();
        }


        internal static FigureLook PonderLook(Battle b, Unit u)
        {
            using var shown = PlayScreen.Show(b);
            if (u.Id == Battle.HeroId)
            {
                FigureLook hero = null;
                WithHeldItems(u.Hands, item => hero = HeroFigure(u.Hands, item, LookOf(b, u), Bloody(u), Cracked(u)));
                return hero;
            }
            AllyValue body = BodyFor(b, u);
            FigureMemo real;
            _figureMemo.TryGetValue(u.Id, out real);
            return body != null ? Dress(b, u, body, real).Look : null;
        }


        internal static void PonderCel(RectTransform layer, FigureLook look, Unit u, PonderPose pose, FigurePosture posture, float px, float py, float cell)
        {
            Vector2 foot; float unit;
            Stance(look, u, px, py, cell, out foot, out unit);
            var view = new FigureView(pose.Angle);
            FigureItem held = pose.Thrown != null ? ThrownItem(pose.Thrown.Value) : null;
            if (pose.Motion != look.Walk) foot = FigureActor.Tucked(foot, unit, view, posture);
            FigureActor.Place(look.Cel(pose.Motion, pose.Frame, view, pose.Hand, held, posture), view.Flip, foot, unit, Ui.Box(layer, 0f, 0f, 1f, 1f, BodyTint(true, Color.white)), null);
        }


        internal static Vector2? PonderMuzzle(FigureLook look, Unit u, FigurePosture posture, double angle, int hand, float cell)
        {
            MotionDef fire = look.Fire;
            if (fire == null) return null;
            Vector2 foot; float unit;
            Stance(look, u, 0f, 0f, cell, out foot, out unit);
            var view = new FigureView(angle);
            return FigureActor.MuzzleOf(look, fire, view, hand, posture, FigureActor.Tucked(foot, unit, view, posture), unit);
        }


        internal static float PonderWalk(Battle b, Unit u, int cells)
        {
            FigureLook look = PonderLook(b, u);
            return Pace.Steps(look != null ? (float)look.Parts.Bones.Cell : 0f, cells);
        }




        private static FigureActor ActorOf(int id)
        {
            RectTransform r;
            return _uObj.TryGetValue(id, out r) && r != null && r.gameObject.activeSelf ? r.GetComponent<FigureActor>() : null;
        }


        internal static float FigureCell(Unit u)
        {
            FigureLook look = u != null ? FigureOf(u) : null;
            return look != null ? (float)look.Parts.Bones.Cell : 0f;
        }


        private static float FigureStep(Unit u)
        {
            FigureLook look = u != null ? FigureOf(u) : null;
            return look != null && look.Walk != null ? look.Walk.Seconds / 2f : 0f;
        }

        private static double AngleTo(int id, Vector2 to) { return FigureView.Of(to - Chest(PosOf(id))); }

        private static bool Slamming(int id) { FigureActor a = ActorOf(id); return a != null && a.Look.Slams(a.Look.Striker(-1)); }





        private static bool FigureStrikes(int id, Pos at, bool miss, int hand, bool light, out bool slams, out bool quick)
        {
            slams = quick = false;
            FigureActor a = ActorOf(id);
            if (a == null) return false;
            hand = a.Look.Striker(hand);
            bool shock = Shocking(id);
            a.Play(a.Look.Strike(miss, hand, light, shock, out quick), AngleTo(id, Chest(at)), hand);
            slams = !quick && !shock && a.Look.Slams(hand);
            return true;
        }




        private static FxPoint MuzzleAt(int id, Pos from, Vector2 to, int hand)
        {
            FigureActor a = ActorOf(id);
            MotionDef fire = a != null ? a.Look.Fire : null;
            Vector2? at = fire != null ? a.Muzzle(fire, AngleTo(id, to), hand) : null;
            Pos stand = PosOf(id);
            Vector2? tip = at != null ? new Vector2((at.Value.x - _ox) / _cell - stand.X, (at.Value.y - _oy) / _cell - stand.Y) : (Vector2?)null;
            return FxAt(ShotPath.Muzzle(stand, from, tip, hand));
        }


        private static void MuzzleFire(int id, WeaponSpec gun, FxPoint a, FxPoint to, int hand, float big = 1f)
        {
            FigureActor actor = ActorOf(id);
            MotionDef fire = actor != null ? actor.Look.Fire : null;
            Action flash = () => ShotArt.Discharge(gun, () => MarkCasing(PosOf(id)), () =>
            {
                FxFlash(id, a, to, big, fire != null);
                ShotLight(id);
            });
            if (fire != null) actor.Play(fire, AngleTo(id, to), hand, null, flash); else { flash(); if (id == Battle.HeroId) GunKick.On(to.Board - Chest(PosOf(id))); }
        }


        private static float FigureThrows(int id, Pos to, ItemKind kind)
        {
            FigureActor a = ActorOf(id);
            MotionDef m = a != null ? a.Look.Motion(MotionSlots.Throw) : null;
            if (m == null) return 0f;
            a.Play(m, AngleTo(id, Chest(to)), -1, ThrownItem(kind));
            return m.Empties * MotionDef.FrameTime;
        }


        private static float FigureBeat(BattleEvent e, int index = -1)
        {
            FigureAct act = FigureActs.Of(e);
            if (act == FigureAct.Reload) FigureReloads(e.UnitId);
            else if (act == FigureAct.Hit && ShockLeft(e.UnitId) <= 0f) FigureHit(e.UnitId, _quickHit && MeleeLanded(index, e.UnitId));
            else if (act == FigureAct.Named) return FigurePlays(e.UnitId, e.Note.Motion);
            return 0f;
        }

        private static void FigureReloads(int id) { FigureActor a = ActorOf(id); if (a != null) a.Play(a.Look.Reload); }

        private static void FigureHit(int id, bool quick = false) { FigureActor a = ActorOf(id); if (a != null && !_toppling.Contains(id)) a.Play(a.Look.Hit(quick)); }


        internal static bool PonderQuick(Battle b, Unit u, int hand, bool light)
        {
            FigureLook look = light ? PonderLook(b, u) : null;
            return look != null && look.Quick(look.Striker(hand), light);
        }


        private static float FigurePlays(int id, string motion)
        {
            FigureActor a = ActorOf(id);
            MotionDef m = a != null ? a.Look.Named(motion) : null;
            if (m == null) return 0f;
            a.Play(m);
            return m.Seconds;
        }


        private static float FigureFalls(int id, int index, float slow)
        {
            FigureActor a = ActorOf(id);
            if (a == null) return 0f;
            bool left;
            string slot = DeathOf(id, index, out left);
            MotionDef m = a.Look.Motion(slot);
            if (m == null) return 0f;
            _fell[id] = new KeyValuePair<string, bool>(slot, left);
            a.Play(m, left ? 180 : 0, stay: true, slow: slow);
            return m.Seconds * slow;
        }
    }
}
