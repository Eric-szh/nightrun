using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed class TurretBoardPage
    {
        private const float Cell = 28f, Small = 15f, CardW = 180f, CardH = 98f, Gap = 20f, CardGap = 10f, HeadH = 22f;
        private const int PerColumn = 3, Out = BoardKind.MostPiece;
        private static readonly Color Well = new Color32(51, 51, 51, 255);
        private static BoardKind Kind { get { return BoardKind.Turret; } }

        private readonly GameItem _turret;
        private readonly int _most;
        private readonly Action _changed, _back;
        private string _held;
        private Pos[] _shape;
        private int _from = -1;

        internal TurretBoardPage(GameItem turret, int most, Action changed, Action back) { _turret = turret; _most = most; _changed = changed; _back = back; }

        private static float AreaW { get { return (Kind.W + Out * 2) * Cell; } }
        private static float AreaH { get { return (Kind.H + Out * 2) * Cell; } }


        internal Vector2 Size
        {
            get
            {
                int cols = (Kind.Pieces().Length + PerColumn - 1) / PerColumn;
                return new Vector2(AreaW + Gap + cols * CardW + (cols - 1) * CardGap, AreaH);
            }
        }


        private List<BoardPlaced> Rest()
        {
            List<BoardPlaced> on = TurretItem.Placed(_turret);
            if (_from >= 0) on.RemoveAt(_from);
            return on;
        }




        private void Take(BoardPiece p)
        {
            if (_held == p.Id) { Let(); return; }
            _held = p.Id;
            _shape = p.Cells;
        }

        private void Let() { _held = null; _from = -1; }

        internal void Turn(bool back) { for (int i = 0; i < (back ? 3 : 1); i++) _shape = BoardPiece.Turned(_shape); }
        internal void Flip() { _shape = BoardPiece.Flipped(_shape); }


        internal Pos[] Under(Vector2 at)
        {
            Pos size = BoardPiece.Span(_shape);
            int x = Mathf.RoundToInt(at.x - size.X * 0.5f), y = Mathf.RoundToInt(at.y - size.Y * 0.5f);
            return Array.ConvertAll(_shape, c => new Pos(c.X + x, c.Y + y));
        }

        private bool Fits(Pos[] cells) { return Kind.Fits(Rest(), cells); }


        private bool Loaded() { return _from >= 0 && Has(TurretItem.Placed(_turret)[_from]); }
        private bool Has(BoardPlaced p) { return TurretItem.PartsOn(_turret, p).Count > 0; }


        internal bool MayDrop(Pos[] cells) { return Fits(cells) && !Loaded(); }


        internal int At(Vector2 at)
        {
            var c = new Pos(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y));
            return Holding ? -1 : TurretItem.Placed(_turret).FindIndex(p => Array.IndexOf(p.Cells, c) >= 0);
        }

        internal bool Holding { get { return _held != null; } }

        private static void SayBusy() { Toast.Bad(Loc.T("nightrun.turret.board_busy")); }


        internal void Click(Vector2 at)
        {
            if (Holding)
            {
                Pos[] cells = Under(at);
                if (!MayDrop(cells))
                {
                    if (Fits(cells)) SayBusy();
                    return;
                }
                List<BoardPlaced> on = Rest();
                on.Add(new BoardPlaced(_held, cells));
                Let();
                TurretItem.Attach(_turret, on);
                MachineSound.Play("close_machine");
            }
            else
            {
                int i = At(at);
                if (i < 0) return;
                BoardPlaced p = TurretItem.Placed(_turret)[i];
                if (Has(p)) { SayBusy(); return; }
                _held = p.Id;
                _shape = BoardPiece.Corner(p.Cells);
                _from = i;
            }
            _changed();
        }



        internal void Build(CustomUIBuilder b)
        {
            b.BeginRow(Gap, TextAnchor.UpperLeft);
            RectTransform area = UpgradeGraph.GraphArea(b.CurrentContainer, new Vector2(AreaW, AreaH));
            UpgradeGraph.Box(area, "well", Vector2.zero, new Vector2(AreaW, AreaH), Well).raycastTarget = true;
            DrawBoard(area);
            BoardHand hand = area.gameObject.AddComponent<BoardHand>();
            hand.Page = this;
            BoardPiece[] all = Kind.Pieces();
            for (int i = 0; i < all.Length; i += PerColumn)
            {
                b.BeginColumn(CardGap, TextAnchor.UpperLeft);
                RectTransform head = UpgradeGraph.GraphArea(b.CurrentContainer, new Vector2(CardW, HeadH));
                if (i == 0) UpgradeGraph.Write(b, UpgradeGraph.Box(head, "plate", Vector2.zero, new Vector2(CardW, HeadH), MachineryStyle.LABEL_PLATE).rectTransform, Loc.T("nightrun.turret.board_count", Rest().Count, _most), MachineryStyle.LABEL_TEXT);
                for (int j = i; j < all.Length && j < i + PerColumn; j++) Card(b, all[j]);
                b.End();
            }
            b.End();
            b.BeginRow(0f, TextAnchor.MiddleCenter);
            b.AddFlexibleSpace();
            b.AddButton(Loc.T("nightrun.arm.swap_back"), () => ProbeLog.Try("零件盘：返回", _back), "nru_back");
            b.AddFlexibleSpace();
            b.End();
        }

        private void Card(CustomUIBuilder b, BoardPiece p)
        {
            b.BeginPanel(CardW, CardH, TextAnchor.MiddleCenter, 8f, 4f);
            RectTransform panel = b.CurrentContainer;
            bool on = _held == p.Id;
            if (on) UpgradeGraph.Frame(panel, "on", Vector2.zero, new Vector2(CardW, CardH), 3f, MachineryStyle.PROGRESS_FILL);
            Pos size = BoardPiece.Span(p.Cells);
            RectTransform draw = UpgradeGraph.GraphArea(panel, new Vector2(CardW - 16f, CardH - 52f));
            foreach (Pos c in p.Cells)
                Square(draw, (CardW - 16f - size.X * Small) * 0.5f + c.X * Small, (CardH - 52f - size.Y * Small) * 0.5f + c.Y * Small, Small, on ? MachineryStyle.PROGRESS_FILL : MachineryStyle.LABEL_PLATE, 1f);
            b.AddButton(Loc.T("nightrun.turret.board_cells", ModText.Of(p.Source, p.Text), p.Cells.Length), () => ProbeLog.Try("零件盘：拿一块扩展", () => { Take(p); _changed(); }), "nru_piece_" + p.Id);
            if (b.Last != null) { b.Last.SetFlexible(1f, -1f); b.Last.SetInteractable(Rest().Count < _most); }
            b.End();
        }

        private static void Square(RectTransform at, float x, float y, float size, Color line, float width)
        {
            UpgradeGraph.Box(at, "cell", new Vector2(x, y), new Vector2(size, size), MachineryStyle.CELL_COLOR);
            UpgradeGraph.Frame(at, "edge", new Vector2(x, y), new Vector2(size, size), width, line);
        }


        private static void Square(RectTransform at, Pos c, Color line, float width) { Square(at, (c.X + Out) * Cell, (c.Y + Out) * Cell, Cell, line, width); }

        private void DrawBoard(RectTransform at)
        {
            for (int y = 0; y < Kind.H + Out * 2; y++)
                for (int x = 0; x < Kind.W + Out * 2; x++)
                    UpgradeGraph.Box(at, "dot", new Vector2((x + 0.5f) * Cell - 1f, (y + 0.5f) * Cell - 1f), new Vector2(2f, 2f), MachineryStyle.BUTTON_TEXT_DISABLED);
            for (int y = 0; y < Kind.H; y++) for (int x = 0; x < Kind.W; x++) Square(at, new Pos(x, y), MachineryStyle.BUTTON_TEXT_DISABLED, 1f);
            foreach (BoardPlaced p in Rest()) foreach (Pos c in p.Cells) Square(at, c, MachineryStyle.LABEL_PLATE, 1f);
            Pos from = Kind.Origin(TurretItem.Placed(_turret));
            foreach (KeyValuePair<TurretPart, GameItem> kv in TurretItem.Parts(_turret))
            {
                Sprite icon = Looks.ItemIcon(kv.Value);
                if (icon == null) continue;
                Pos min = kv.Key.Cells[0], max = min;
                foreach (Pos c in kv.Key.Cells) { min = new Pos(Math.Min(min.X, c.X), Math.Min(min.Y, c.Y)); max = new Pos(Math.Max(max.X, c.X), Math.Max(max.Y, c.Y)); }
                var room = new Vector2((max.X - min.X + 1) * Cell - 2f, (max.Y - min.Y + 1) * Cell - 2f);
                Vector2 size = icon.rect.size, middle = new Vector2((min.X - from.X + Out) * Cell + 1f, (min.Y - from.Y + Out) * Cell + 1f) + room * 0.5f;
                int turned = (kv.Value.modifiedShape ?? kv.Value.shape).orientation;
                size *= turned % 2 == 0 ? Mathf.Min(room.x / size.x, room.y / size.y) : Mathf.Min(room.x / size.y, room.y / size.x);
                Image img = UpgradeGraph.Box(at, "part", middle, size, Color.white);
                img.sprite = icon;
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f * turned);
            }
        }


        internal void DrawHand(RectTransform at, Vector2 mouse)
        {
            if (Holding)
            {
                Pos[] cells = Under(mouse);
                Color line = MayDrop(cells) ? MachineryStyle.PROGRESS_FILL : MachineryStyle.PROGRESS_FILL_DANGER;
                foreach (Pos c in cells) Square(at, c, line, 2f);
                return;
            }
            int i = At(mouse);
            if (i >= 0) foreach (Pos c in TurretItem.Placed(_turret)[i].Cells) UpgradeGraph.Frame(at, "edge", new Vector2((c.X + Out) * Cell, (c.Y + Out) * Cell), new Vector2(Cell, Cell), 2f, MachineryStyle.PROGRESS_FILL);
        }


        internal sealed class BoardHand : MonoBehaviour, IPointerClickHandler
        {
            internal TurretBoardPage Page;
            private RectTransform _layer;
            private string _drawn;

            private bool Mouse(Vector2 screen, out Vector2 at)
            {
                var area = (RectTransform)transform;
                Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out local);
                at = new Vector2((local.x - area.rect.xMin) / Cell - Out, (area.rect.yMax - local.y) / Cell - Out);
                return area.rect.Contains(local);
            }

            public void OnPointerClick(PointerEventData e)
            {
                if (BattleView.BlockClick("零件盘扩展")) return;
                Vector2 at;
                Mouse(e.position, out at);
                if (e.button == PointerEventData.InputButton.Left) ProbeLog.Try("零件盘扩展：点一下", () => Page.Click(at));
                else if (e.button == PointerEventData.InputButton.Right && MayTurn) Page.Turn(false);
            }


            private bool MayTurn { get { return Page.Holding && !DragWatch.Dragging(); } }

#if !NR_RELEASE
            internal void DevClick(Vector2 at) { Page.Click(at); }
#endif

            private void Update()
            {
                if (MayTurn && !BattleView.RealInputBlocked && !KeyBindHelper.SuppressHotkeys)
                {
                    float wheel = Input.mouseScrollDelta.y;
                    if (KeyBindHelper.GetKeyDown(KeyBindHelper.ROTATE_CW) || wheel < 0f) Page.Turn(false);
                    if (KeyBindHelper.GetKeyDown(KeyBindHelper.ROTATE_CCW) || wheel > 0f) Page.Turn(true);
                    if (KeyBindHelper.GetKeyDown(KeyBindHelper.FLIP_ITEM)) Page.Flip();
                }
                Vector2 at;
                bool inside = Mouse(Input.mousePosition, out at);
                string now = !inside ? "" : Page.Holding ? string.Join(" ", Array.ConvertAll(Page.Under(at), c => c.X + "," + c.Y)) : "#" + Page.At(at);
                if (now == _drawn) return;
                _drawn = now;
                if (_layer != null) Destroy(_layer.gameObject);
                _layer = UpgradeGraph.Area((RectTransform)transform, "hand", Vector2.zero, new Vector2(AreaW, AreaH));
                if (inside) Page.DrawHand(_layer, at);
            }
        }
    }
}
