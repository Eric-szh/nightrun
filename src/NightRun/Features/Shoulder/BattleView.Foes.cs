using System.Collections.Generic;
using System.Diagnostics;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{



    internal static partial class BattleView
    {



        private static bool Pickable(Unit p, Unit u) { return IsButtonFoe(u) && InSights(p, u); }

        private static bool AnyPickable(Unit p)
        {
            foreach (Unit u in _b.Units) if (Pickable(p, u)) return true;
            return false;
        }


        private static bool RanksByOdds { get { return ZapGunHand() >= 0 || GunHand() >= 0 && !ShotgunHandNow(); } }

        private struct Foe { internal Unit Unit; internal int Chance, Far; }


        private static List<Foe> Foes() { return Foes(RanksByOdds); }


        private static List<Foe> Foes(bool odds)
        {
            Unit p = _b.Player, pending = PendingTarget();
            var list = new List<Foe>();
            foreach (Unit u in _b.Units)
            {
                if (!(Pickable(p, u) || u == pending && InSights(p, u))) continue;
                list.Add(new Foe { Unit = u, Chance = odds ? OddsOn(u).Chance : 0, Far = System.Math.Abs(u.Pos.X - p.Pos.X) + System.Math.Abs(u.Pos.Y - p.Pos.Y) });
            }
            list.Sort((a, b) => a.Chance != b.Chance ? b.Chance.CompareTo(a.Chance) : a.Far != b.Far ? a.Far.CompareTo(b.Far) : a.Unit.Id.CompareTo(b.Unit.Id));
            return list;
        }


        private static Unit NearestPickable()
        {
            List<Foe> near = Foes(false);
            return near.Count > 0 ? near[0].Unit : null;
        }



        private struct AimNumber { internal ShotPreview Shot; internal ZapOdds Zap; internal int Chance; }


        private static AimNumber OddsOn(Unit t)
        {
            var o = new AimNumber();
            if (WayOf(t) == AttackWay.Zap)
            {
                int hand = ZapGunHand();
                o.Zap = _b.PreviewZap(hand, t);
                ActionQuote q = PlayScreen.Asked.Quote(Mine(BattleAction.Zap(hand, t.Id)));
                o.Chance = q.Allowed || q.ShortOfAp ? o.Zap.Chance : 0;
            }
            else
            {
                o.Shot = _b.PreviewShot(GunHand(), t);
                o.Chance = o.Shot.Visible ? o.Shot.Chance : 0;
            }
            return o;
        }




        private static void PickFoe(Unit u, string ready, [System.Runtime.CompilerServices.CallerMemberName] string by = "")
        {
            int fromMenu = u.Id == _pendMenuId ? u.Id : -1;
            ClearPending(by: by);
            _pendTargetId = u.Id;
            _pendMenuId = fromMenu;
            _hint = SelectHint(u, ready);
            Refresh(false);
        }



        private const float FoeW = 52f, FoeH = 78f, FoeGap = 4f, FoePad = 5f, FoeOverSay = 6f;

        private static HudBlock _hudFoes;
        private static RectTransform _foeRoot;
        private static string _foeSig;
        private static float _sayTop;


        private static bool FoeStripOn()
        {
            return _strike != null && _strike.Picking && !_playing && _actPick == null && _trapMode == 0 && PendingTarget() != null;
        }

        private static void ClearFoeStrip()
        {
            if (_foeRoot == null || _foeSig == null) return;
            _foeSig = null;
            Clear(_foeRoot);
            _hudFoes.Plates.Clear();
        }


        private static void DrawFoeStrip()
        {
            if (_foeRoot == null) return;
            if (!FoeStripOn()) { ClearFoeStrip(); return; }
            Stopwatch clock = Stopwatch.StartNew();
            List<Foe> foes = RanksByOdds ? Foes() : null;
            if (foes == null || foes.Count < 2) { ClearFoeStrip(); return; }
            float asked = (float)clock.Elapsed.TotalMilliseconds;

            float left, right;
            MidBounds(out left, out right);
            float w = foes.Count * (FoeW + FoeGap) - FoeGap;
            float x = Mathf.Round(Mathf.Clamp((left + right - w) / 2f, FoePad, CanvasW - w - FoePad));
            float y = Mathf.Round((_sayTop > 0f ? _sayTop : RowY(0) - PlatePad) - FoeOverSay - FoePad - FoeH);

            var sig = new System.Text.StringBuilder();
            sig.Append(x).Append(',').Append(y).Append('|').Append(_pendTargetId);
            foreach (Foe f in foes) sig.Append('|').Append(f.Unit.Id).Append(',').Append(f.Chance).Append(',').Append(ShownHp(f.Unit)).Append('/').Append(f.Unit.MaxHp);
            if (sig.ToString() == _foeSig) return;
            ClearFoeStrip();
            _foeSig = sig.ToString();

            Plate(_hudFoes, _foeRoot, new Rect(x - FoePad, y - FoePad, w + 2f * FoePad, FoeH + 2f * FoePad), Ui.PanelDark, null);
            var said = new System.Text.StringBuilder();
            foreach (Foe f in foes)
            {
                DrawFoe(f, x, y);
                x += FoeW + FoeGap;
                said.Append(' ').Append(Name(f.Unit.Id)).Append(' ').Append(f.Chance).Append('%');
            }
            ProbeLog.Line("[敌人图标]" + said + "（问 " + asked.ToString("0.0") + " ms，画完 " + clock.Elapsed.TotalMilliseconds.ToString("0.0") + " ms）");
        }

        private static void DrawFoe(Foe f, float x, float y)
        {
            Unit u = f.Unit;
            int id = u.Id;
            bool on = id == _pendTargetId;
            UiButton b = Ui.Button(_foeRoot, x, y, FoeW, FoeH, "", 13f, () => ClickFoe(id));
            b.DevName = "foe_" + id;
            b.PrimaryBg = Ui.Cyan;
            b.Set("", true, on);
            bool head;
            Sprite s = FaceOf(u, out head);
            if (s != null)
            {
                Image img = head ? PictureInBox(b.transform, s, 2f, 2f, 48f, 46f) : PictureInBox(b.transform, s, 3f, 3f, 46f, 44f);
                if (f.Chance == 0) img.color = new Color(1f, 1f, 1f, 0.45f);
            }
            Color ink = on ? Ui.PanelDark : f.Chance == 0 ? Ui.Dim : ChanceColor(f.Chance);
            Ui.Text(b.transform, 0f, 49f, FoeW, 19f, 16f, TextAlignmentOptions.Center, ink, "<b>" + f.Chance + "%</b>").enableWordWrapping = false;
            float bar = FoeW - 10f;
            Ui.Box(b.transform, 5f, 69f, bar, 5f, Ui.PanelDark);
            Ui.Box(b.transform, 5f, 69f, Mathf.Round(bar * Mathf.Clamp01(ShownHp(u) / (float)Mathf.Max(1, u.MaxHp))), 5f, Ui.Bad);
        }


        private static void ClickFoe(int id)
        {
            if (!KeysReady() || id == _pendTargetId) return;
            Unit u = _b.Find(id);
            CloseMenu();
            ProbeLog.Line("[战斗] 点敌人图标：" + Name(id));
            PickFoe(u, Loc.T("nightrun.battle.select_ready"));
        }



        private static readonly Dictionary<string, Sprite> _faces = new Dictionary<string, Sprite>();


        private static Sprite FaceOf(Unit u, out bool head)
        {
            head = false;
            string own = FoePicture(u);
            if (own != null) return Art.Get(own);
            FigureLook look = FigureOf(u);
            FigureMemo memo;
            BodyDef body = look != null && _figureMemo.TryGetValue(u.Id, out memo) && memo.Id != null ? Book.Body(memo.Id) : null;
            string sheet;
            if (body != null && body.Pictures.TryGetValue("front_back", out sheet)) { head = true; return Cut(sheet, true); }
            if (body != null && body.Pictures.TryGetValue("side", out sheet)) return Cut(sheet, false);
            return Art.Get(PictureOf(u, false).Key);
        }




        private static Sprite Cut(string sheet, bool head)
        {
            string key = sheet + (head ? "#head" : "#whole");
            Sprite s;
            if (_faces.TryGetValue(key, out s)) return s;
            Pix p = SheetOf(sheet);
            if (p == null) return null;
            Pix cell = p.Resample(0, 0, 64, 64, 64, 64), o;
            if (!head) o = HeldDownscale.CropAlpha(cell, 0);
            else
            {
                int x0, y0, x1, y1;
                HeldDownscale.Bounds(cell, 0, out x0, out y0, out x1, out y1);
                o = cell.Resample(19, y0, 24, 23, 24, 23);
            }
            return _faces[key] = o.ToSprite(false);
        }
    }
}
