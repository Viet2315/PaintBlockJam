using System;
using System.Collections.Generic;
using PaintBlockJam.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PaintBlockJam.Core
{
    /// <summary>
    /// Bảng chơi Color Block Jam + Ô Nhuộm Màu (Cách 2):
    /// - Kéo thả mượt theo lưới, không bao giờ xuyên tường hay khối khác.
    /// - Luật Ô Sơn Cách 2: Vô hạn (-1) hoặc Có Lượt (1/2) — CHỈ trừ lượt khi nhuộm khối KHÁC MÀU!
    /// - Hỗ trợ Khối 1 chiều (↔/↕), Khối Băng (❄N tan dần khi thoát khối), Cổng Hẹp (khớp chiều rộng mặt tiếp xúc),
    ///   Undo khôi phục toàn trạng thái (cả màu khối & lượt sơn), và Booster Búa đập khối!
    /// </summary>
    public class PaintBlockBoard : MonoBehaviour
    {
        public event Action<int> OnMovesChanged;
        public event Action<string> OnFeedbackToast;
        public event Action OnLevelCleared;
        public event Action<float> OnScreenShake;
        public event Action OnHammerConsumed;

        public bool InputLocked { get; set; }
        public bool HammerModeActive { get; set; }
        public int MovesUsed { get; private set; }
        public int ExitCombo { get; private set; }
        public int UndoStackCount => _undoStack.Count;

        private class RuntimeBlock
        {
            public int id;
            public BlockShapeType shape;
            public Vector2Int[] offsets;
            public int x;
            public int y;
            public BlockColor color;
            public MoveConstraint constraint;
            public int iceCount;
            public bool alive;
            public GameObject root;
            public readonly List<SpriteRenderer> cellRenderers = new List<SpriteRenderer>();
            public readonly List<SpriteRenderer> rimRenderers = new List<SpriteRenderer>();
            public readonly List<SpriteRenderer> iceRenderers = new List<SpriteRenderer>();
            public TextMesh badgeText;
            public float popTimer;
            public float shakeTimer;
        }

        private class RuntimePaintTile
        {
            public int x;
            public int y;
            public BlockColor color;
            public int charges; // -1 = vô hạn, >0 = còn lượt, 0 = đã cạn
            public SpriteRenderer splashRenderer;
            public TextMesh labelText;
            public GameObject root;
        }

        private struct BoardSnapshot
        {
            public int movesUsed;
            public bool[] alive;
            public int[] xs;
            public int[] ys;
            public BlockColor[] colors;
            public int[] ices;
            public int[] paintCharges;
        }

        private LevelDefinition _level;
        private Camera _cam;
        private Transform _boardRoot;
        private ParticleSystem _burstPs;

        private float _cellSize = 1f;
        private Vector2 _boardOrigin; // tọa độ tâm ô (0,0)
        private readonly HashSet<Vector2Int> _walls = new HashSet<Vector2Int>();
        private readonly List<RuntimeBlock> _blocks = new List<RuntimeBlock>();
        private readonly List<RuntimePaintTile> _paints = new List<RuntimePaintTile>();
        private readonly Stack<BoardSnapshot> _undoStack = new Stack<BoardSnapshot>();

        // Trạng thái kéo thả
        private RuntimeBlock _draggingBlock;
        private Vector2 _dragAnchorWorld;
        private bool _movedDuringDrag;
        private BoardSnapshot _pendingDragSnapshot;
        private float _lastExitTime = -5f;

        public void Initialize(Camera mainCam)
        {
            _cam = mainCam != null ? mainCam : Camera.main;
            EnsureBurstParticles();
        }

        public void LoadLevel(LevelDefinition def)
        {
            _level = def;
            if (_cam == null) _cam = Camera.main;
            EnsureBurstParticles();
            ClearVisuals();

            MovesUsed = 0;
            ExitCombo = 0;
            HammerModeActive = false;
            _draggingBlock = null;
            _undoStack.Clear();
            _walls.Clear();

            // Tự co giãn cellSize sao cho lưới 4x4, 5x5 hay 6x6 đều nằm gọn đẹp trong khung dọc 9:16!
            int maxDim = Mathf.Max(def.width, def.height);
            _cellSize = Mathf.Min(1.06f, 5.7f / maxDim);
            float totalW = def.width * _cellSize;
            float totalH = def.height * _cellSize;
            _boardOrigin = new Vector2(-totalW * 0.5f + _cellSize * 0.5f, -totalH * 0.5f + _cellSize * 0.5f - 0.15f);

            var rootGo = new GameObject("_BoardVisuals");
            rootGo.transform.SetParent(transform, false);
            _boardRoot = rootGo.transform;

            if (def.walls != null)
            {
                for (int i = 0; i < def.walls.Length; i++) _walls.Add(def.walls[i]);
            }

            BuildFrameAndGrid();
            BuildGates();
            BuildPaintTiles();
            BuildBlocks();

            OnMovesChanged?.Invoke(MovesUsed);
        }

        public bool UndoLastMove()
        {
            if (_undoStack.Count == 0 || _level == null) return false;
            var snap = _undoStack.Pop();
            MovesUsed = snap.movesUsed;

            for (int i = 0; i < _blocks.Count; i++)
            {
                var b = _blocks[i];
                b.alive = snap.alive[i];
                b.x = snap.xs[i];
                b.y = snap.ys[i];
                b.color = snap.colors[i];
                b.iceCount = snap.ices[i];
                b.root.SetActive(b.alive);
                b.root.transform.position = CellToWorld(b.x, b.y);
                RefreshBlockVisual(b);
            }

            for (int i = 0; i < _paints.Count; i++)
            {
                _paints[i].charges = snap.paintCharges[i];
                RefreshPaintTileVisual(_paints[i]);
            }

            PaintBlockAudio.Instance?.PlayUndo();
            OnMovesChanged?.Invoke(MovesUsed);
            return true;
        }

        private void ClearVisuals()
        {
            if (_boardRoot != null) Destroy(_boardRoot.gameObject);
            _blocks.Clear();
            _paints.Clear();
        }

        private Vector3 CellToWorld(int gx, int gy)
        {
            return new Vector3(_boardOrigin.x + gx * _cellSize, _boardOrigin.y + gy * _cellSize, 0f);
        }

        private Vector2Int WorldToCell(Vector3 worldPos)
        {
            int gx = Mathf.RoundToInt((worldPos.x - _boardOrigin.x) / _cellSize);
            int gy = Mathf.RoundToInt((worldPos.y - _boardOrigin.y) / _cellSize);
            return new Vector2Int(gx, gy);
        }

        // ==================== BUILD VISUALS ====================

        private void BuildFrameAndGrid()
        {
            float w = _level.width * _cellSize;
            float h = _level.height * _cellSize;
            Vector3 center = new Vector3(_boardOrigin.x + (_level.width - 1) * _cellSize * 0.5f,
                                         _boardOrigin.y + (_level.height - 1) * _cellSize * 0.5f, 0f);

            // Khung viền ngoài màu gỗ đậm / xanh navy
            CreateSprite("BoardOuterFrame", _boardRoot, PaintBlockArtFactory.RoundedTileSprite,
                center, new Vector3(w + 0.56f, h + 0.56f, 1f), new Color(0.11f, 0.16f, 0.28f, 1f), -10);

            CreateSprite("BoardInnerTray", _boardRoot, PaintBlockArtFactory.RoundedTileSprite,
                center, new Vector3(w + 0.16f, h + 0.16f, 1f), new Color(0.16f, 0.23f, 0.36f, 1f), -8);

            // Các ô lưới & tường đá cố định
            for (int y = 0; y < _level.height; y++)
            {
                for (int x = 0; x < _level.width; x++)
                {
                    bool isWall = _walls.Contains(new Vector2Int(x, y));
                    Color col = isWall
                        ? new Color(0.08f, 0.11f, 0.19f, 1f)
                        : ((x + y) % 2 == 0 ? new Color(0.21f, 0.29f, 0.44f, 1f) : new Color(0.19f, 0.26f, 0.40f, 1f));

                    CreateSprite($"Cell_{x}_{y}", _boardRoot, PaintBlockArtFactory.RoundedTileSprite,
                        CellToWorld(x, y), Vector3.one * (_cellSize * 0.93f), col, isWall ? -4 : -6);

                    if (isWall)
                    {
                        CreateWorldText("WallX", _boardRoot, CellToWorld(x, y), "■", 28, new Color(0.32f, 0.40f, 0.55f), -3);
                    }
                }
            }
        }

        private void BuildGates()
        {
            if (_level.gates == null) return;
            float wallOffset = _cellSize * 0.5f + 0.18f;

            for (int i = 0; i < _level.gates.Length; i++)
            {
                var g = _level.gates[i];
                Color fill = PaintBlockPalette.GetFillColor(g.color);
                Color rim = PaintBlockPalette.GetDarkRimColor(g.color);
                Vector3 pos;
                Vector3 scale;
                string arrow;

                float span = g.length * _cellSize * 0.94f;
                float thick = 0.28f;

                switch (g.side)
                {
                    case WallSide.Top:
                        pos = new Vector3(_boardOrigin.x + (g.start + (g.length - 1) * 0.5f) * _cellSize,
                                          _boardOrigin.y + (_level.height - 1) * _cellSize + wallOffset, 0f);
                        scale = new Vector3(span, thick, 1f);
                        arrow = "▲";
                        break;
                    case WallSide.Bottom:
                        pos = new Vector3(_boardOrigin.x + (g.start + (g.length - 1) * 0.5f) * _cellSize,
                                          _boardOrigin.y - wallOffset, 0f);
                        scale = new Vector3(span, thick, 1f);
                        arrow = "▼";
                        break;
                    case WallSide.Left:
                        pos = new Vector3(_boardOrigin.x - wallOffset,
                                          _boardOrigin.y + (g.start + (g.length - 1) * 0.5f) * _cellSize, 0f);
                        scale = new Vector3(thick, span, 1f);
                        arrow = "◄";
                        break;
                    default:
                        pos = new Vector3(_boardOrigin.x + (_level.width - 1) * _cellSize + wallOffset,
                                          _boardOrigin.y + (g.start + (g.length - 1) * 0.5f) * _cellSize, 0f);
                        scale = new Vector3(thick, span, 1f);
                        arrow = "►";
                        break;
                }

                CreateSprite($"GateRim_{i}", _boardRoot, PaintBlockArtFactory.RoundedTileSprite, pos, scale + new Vector3(0.08f, 0.08f, 0f), rim, -2);
                CreateSprite($"Gate_{i}", _boardRoot, PaintBlockArtFactory.RoundedTileSprite, pos, scale, fill, -1);
                CreateWorldText($"GateArrow_{i}", _boardRoot, pos, arrow, 22, Color.white, 0);
            }
        }

        private void BuildPaintTiles()
        {
            if (_level.paintTiles == null) return;
            for (int i = 0; i < _level.paintTiles.Length; i++)
            {
                var pd = _level.paintTiles[i];
                var go = new GameObject($"PaintTile_{i}");
                go.transform.SetParent(_boardRoot, false);
                go.transform.position = CellToWorld(pd.x, pd.y);

                // Vòng sáng nền ô sơn + vệt sơn loang ở giữa
                CreateSprite("Glow", go.transform, PaintBlockArtFactory.RoundedTileSprite,
                    Vector3.zero, Vector3.one * (_cellSize * 0.88f), new Color(1f, 1f, 1f, 0.14f), -5, local: true);

                var splash = CreateSprite("Splash", go.transform, PaintBlockArtFactory.PaintSplashSprite,
                    Vector3.zero, Vector3.one * (_cellSize * 0.96f), PaintBlockPalette.GetFillColor(pd.color), -4, local: true);

                var lbl = CreateWorldText("PaintLbl", go.transform, Vector3.zero, "", 28, Color.white, -3, local: true);

                var rt = new RuntimePaintTile
                {
                    x = pd.x,
                    y = pd.y,
                    color = pd.color,
                    charges = pd.charges,
                    splashRenderer = splash,
                    labelText = lbl,
                    root = go
                };
                RefreshPaintTileVisual(rt);
                _paints.Add(rt);
            }
        }

        private void RefreshPaintTileVisual(RuntimePaintTile pt)
        {
            bool active = pt.charges != 0;
            pt.root.SetActive(active);
            if (!active) return;

            pt.splashRenderer.color = PaintBlockPalette.GetFillColor(pt.color);
            pt.labelText.text = pt.charges < 0 ? "∞" : pt.charges.ToString();
        }

        private void BuildBlocks()
        {
            if (_level.blocks == null) return;
            for (int i = 0; i < _level.blocks.Length; i++)
            {
                var bd = _level.blocks[i];
                var offsets = PaintBlockPalette.GetShapeCells(bd.shape);
                var go = new GameObject($"Block_{i}");
                go.transform.SetParent(_boardRoot, false);
                go.transform.position = CellToWorld(bd.x, bd.y);

                var rb = new RuntimeBlock
                {
                    id = i,
                    shape = bd.shape,
                    offsets = offsets,
                    x = bd.x,
                    y = bd.y,
                    color = bd.color,
                    constraint = bd.constraint,
                    iceCount = bd.iceCount,
                    alive = true,
                    root = go
                };

                Vector3 avgLocal = Vector3.zero;
                for (int c = 0; c < offsets.Length; c++)
                {
                    Vector3 lp = new Vector3(offsets[c].x * _cellSize, offsets[c].y * _cellSize, 0f);
                    avgLocal += lp;

                    // Viền tối tạo khối nổi 2.5D
                    var rimSr = CreateSprite($"Rim_{c}", go.transform, PaintBlockArtFactory.BlockCellSprite,
                        lp + new Vector3(0f, -0.05f, 0f), Vector3.one * (_cellSize * 0.94f), Color.black, 2, local: true);
                    var cellSr = CreateSprite($"Cell_{c}", go.transform, PaintBlockArtFactory.BlockCellSprite,
                        lp + new Vector3(0f, 0.02f, 0f), Vector3.one * (_cellSize * 0.88f), Color.white, 3, local: true);
                    var iceSr = CreateSprite($"Ice_{c}", go.transform, PaintBlockArtFactory.IceOverlaySprite,
                        lp + new Vector3(0f, 0.02f, 0f), Vector3.one * (_cellSize * 0.90f), Color.white, 4, local: true);

                    rb.rimRenderers.Add(rimSr);
                    rb.cellRenderers.Add(cellSr);
                    rb.iceRenderers.Add(iceSr);
                }

                avgLocal /= offsets.Length;
                rb.badgeText = CreateWorldText("Badge", go.transform, avgLocal + new Vector3(0f, 0.03f, 0f), "", 30, Color.white, 6, local: true);

                RefreshBlockVisual(rb);
                _blocks.Add(rb);
            }
        }

        private void RefreshBlockVisual(RuntimeBlock b)
        {
            Color fill = PaintBlockPalette.GetFillColor(b.color);
            Color rim = PaintBlockPalette.GetDarkRimColor(b.color);
            bool frozen = b.iceCount > 0;

            for (int i = 0; i < b.cellRenderers.Count; i++)
            {
                b.cellRenderers[i].color = frozen ? Color.Lerp(fill, new Color(0.75f, 0.93f, 1f), 0.35f) : fill;
                b.rimRenderers[i].color = rim;
                b.iceRenderers[i].enabled = frozen;
            }

            if (frozen)
            {
                b.badgeText.text = $"❄{b.iceCount}";
                b.badgeText.color = Color.white;
            }
            else if (b.constraint == MoveConstraint.HorizontalOnly)
            {
                b.badgeText.text = "↔";
                b.badgeText.color = new Color(1f, 1f, 1f, 0.92f);
            }
            else if (b.constraint == MoveConstraint.VerticalOnly)
            {
                b.badgeText.text = "↕";
                b.badgeText.color = new Color(1f, 1f, 1f, 0.92f);
            }
            else
            {
                b.badgeText.text = "";
            }
        }

        // ==================== INPUT & GAMEPLAY UPDATE ====================

        private void Update()
        {
            if (_level == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // Làm mượt vị trí + hiệu ứng pop/shake từng khối
            for (int i = 0; i < _blocks.Count; i++)
            {
                var b = _blocks[i];
                if (!b.alive) continue;

                Vector3 target = CellToWorld(b.x, b.y);
                if (b.shakeTimer > 0f)
                {
                    b.shakeTimer = Mathf.Max(0f, b.shakeTimer - dt);
                    target.x += Mathf.Sin(b.shakeTimer * 55f) * 0.09f;
                }
                b.root.transform.position = Vector3.Lerp(b.root.transform.position, target, 1f - Mathf.Exp(-26f * dt));

                float sc = (_draggingBlock == b) ? 1.045f : 1f;
                if (b.popTimer > 0f)
                {
                    b.popTimer = Mathf.Max(0f, b.popTimer - dt * 5f);
                    sc += Mathf.Sin(b.popTimer * Mathf.PI) * 0.14f;
                }
                b.root.transform.localScale = new Vector3(sc, sc, 1f);
            }

            if (InputLocked) return;
            HandlePointerInput();
        }

        private void HandlePointerInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                Vector3 wp = _cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2Int cell = WorldToCell(wp);
                RuntimeBlock hit = FindBlockAtCell(cell);
                if (hit == null) return;

                if (HammerModeActive)
                {
                    SmashBlockWithHammer(hit);
                    return;
                }

                if (hit.iceCount > 0)
                {
                    hit.shakeTimer = 0.24f;
                    PaintBlockAudio.Instance?.PlayIceCrack();
                    OnFeedbackToast?.Invoke($"Khối đang đóng băng! Cần thoát thêm {hit.iceCount} khối khác.");
                    return;
                }

                _draggingBlock = hit;
                _dragAnchorWorld = new Vector2(wp.x, wp.y);
                _movedDuringDrag = false;
                _pendingDragSnapshot = CaptureSnapshot();
                SetBlockSortingOffset(hit, 10);
            }

            if (_draggingBlock != null && Input.GetMouseButton(0))
            {
                Vector3 wp = _cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 delta = new Vector2(wp.x, wp.y) - _dragAnchorWorld;
                float stepThresh = _cellSize * 0.56f;

                int safety = 0;
                while (safety++ < 4 && _draggingBlock != null && (Mathf.Abs(delta.x) >= stepThresh || Mathf.Abs(delta.y) >= stepThresh))
                {
                    int dx = 0, dy = 0;
                    if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                        dx = delta.x > 0f ? 1 : -1;
                    else
                        dy = delta.y > 0f ? 1 : -1;

                    // Tôn trọng khóa 1 chiều (Arrow)
                    if (_draggingBlock.constraint == MoveConstraint.HorizontalOnly) dy = 0;
                    if (_draggingBlock.constraint == MoveConstraint.VerticalOnly) dx = 0;
                    if (dx == 0 && dy == 0) break;

                    if (TryStepBlock(_draggingBlock, dx, dy, out bool exited))
                    {
                        _dragAnchorWorld += new Vector2(dx * _cellSize, dy * _cellSize);
                        delta = new Vector2(wp.x, wp.y) - _dragAnchorWorld;
                        if (exited)
                        {
                            _draggingBlock = null;
                            break;
                        }
                    }
                    else
                    {
                        // Thử trục phụ nếu trục chính bị kẹt và khối di chuyển tự do
                        if (_draggingBlock.constraint == MoveConstraint.Free)
                        {
                            int sdx = dx == 0 && Mathf.Abs(delta.x) >= stepThresh ? (delta.x > 0f ? 1 : -1) : 0;
                            int sdy = dy == 0 && Mathf.Abs(delta.y) >= stepThresh ? (delta.y > 0f ? 1 : -1) : 0;
                            if ((sdx != 0 || sdy != 0) && TryStepBlock(_draggingBlock, sdx, sdy, out bool exited2))
                            {
                                _dragAnchorWorld += new Vector2(sdx * _cellSize, sdy * _cellSize);
                                delta = new Vector2(wp.x, wp.y) - _dragAnchorWorld;
                                if (exited2) { _draggingBlock = null; break; }
                                continue;
                            }
                        }
                        break;
                    }
                }
            }

            if (_draggingBlock != null && Input.GetMouseButtonUp(0))
            {
                SetBlockSortingOffset(_draggingBlock, 0);
                if (_movedDuringDrag)
                {
                    _undoStack.Push(_pendingDragSnapshot);
                    MovesUsed++;
                    OnMovesChanged?.Invoke(MovesUsed);
                }
                _draggingBlock = null;
            }
        }

        private bool TryStepBlock(RuntimeBlock b, int dx, int dy, out bool exited)
        {
            exited = false;

            // 1. Kiểm tra thoát Cổng Cùng Màu (phải khớp chiều rộng Cổng!)
            if (CanExitThroughGate(b, dx, dy))
            {
                _undoStack.Push(_pendingDragSnapshot);
                MovesUsed++;
                ExitBlock(b);
                exited = true;
                OnMovesChanged?.Invoke(MovesUsed);
                return true;
            }

            // 2. Kiểm tra ô đích hợp lệ trên lưới
            int nx = b.x + dx;
            int ny = b.y + dy;
            for (int i = 0; i < b.offsets.Length; i++)
            {
                int cx = nx + b.offsets[i].x;
                int cy = ny + b.offsets[i].y;
                if (cx < 0 || cx >= _level.width || cy < 0 || cy >= _level.height) return false;
                if (_walls.Contains(new Vector2Int(cx, cy))) return false;
                var other = FindBlockAtCell(new Vector2Int(cx, cy));
                if (other != null && other != b) return false;
            }

            b.x = nx;
            b.y = ny;
            _movedDuringDrag = true;
            PaintBlockAudio.Instance?.PlaySlide();

            // 3. Áp dụng LUẬT Ô SƠN CÁCH 2 (chỉ nhuộm & trừ lượt nếu KHÁC MÀU!)
            CheckPaintTilesForBlock(b);
            return true;
        }

        private void CheckPaintTilesForBlock(RuntimeBlock b)
        {
            for (int c = 0; c < b.offsets.Length; c++)
            {
                int cx = b.x + b.offsets[c].x;
                int cy = b.y + b.offsets[c].y;
                for (int p = 0; p < _paints.Count; p++)
                {
                    var pt = _paints[p];
                    if (pt.charges == 0) continue;
                    if (pt.x != cx || pt.y != cy) continue;

                    // QUY TẮC CHỐNG EXPLOIT: Cùng màu đi qua KHÔNG nhuộm lại và KHÔNG trừ lượt sơn!
                    if (b.color == pt.color) continue;

                    b.color = pt.color;
                    b.popTimer = 1f;
                    if (pt.charges > 0) pt.charges--;

                    RefreshBlockVisual(b);
                    RefreshPaintTileVisual(pt);

                    PaintBlockAudio.Instance?.PlayPaintSplash();
                    EmitBurst(CellToWorld(cx, cy), PaintBlockPalette.GetFillColor(pt.color), 16);
                    OnScreenShake?.Invoke(0.08f);

                    string remain = pt.charges < 0 ? "(∞)" : (pt.charges == 0 ? "(Hết sơn!)" : $"(Còn {pt.charges})");
                    OnFeedbackToast?.Invoke($"Nhuộm {PaintBlockPalette.GetVietnameseName(pt.color)}! {remain}");
                }
            }
        }

        private bool CanExitThroughGate(RuntimeBlock b, int dx, int dy)
        {
            if (_level.gates == null) return false;

            var allX = new HashSet<int>();
            var allY = new HashSet<int>();
            var edgeCells = new HashSet<int>();

            for (int i = 0; i < b.offsets.Length; i++)
            {
                int cx = b.x + b.offsets[i].x;
                int cy = b.y + b.offsets[i].y;
                allX.Add(cx);
                allY.Add(cy);
                if (dy == 1 && cy == _level.height - 1) edgeCells.Add(cx);
                else if (dy == -1 && cy == 0) edgeCells.Add(cx);
                else if (dx == -1 && cx == 0) edgeCells.Add(cy);
                else if (dx == 1 && cx == _level.width - 1) edgeCells.Add(cy);
            }

            if (edgeCells.Count == 0) return false;

            WallSide neededSide = dy == 1 ? WallSide.Top : (dy == -1 ? WallSide.Bottom : (dx == -1 ? WallSide.Left : WallSide.Right));
            var fullSpan = (dy != 0) ? allX : allY;

            for (int i = 0; i < _level.gates.Length; i++)
            {
                var g = _level.gates[i];
                if (g.side != neededSide || g.color != b.color) continue;

                bool allInsideGate = true;
                foreach (int v in fullSpan)
                {
                    if (v < g.start || v >= g.start + g.length || !edgeCells.Contains(v))
                    {
                        allInsideGate = false;
                        break;
                    }
                }
                if (allInsideGate) return true;
            }

            return false;
        }

        private void ExitBlock(RuntimeBlock b)
        {
            b.alive = false;
            b.root.SetActive(false);

            ExitCombo = (Time.time - _lastExitTime < 2.4f) ? ExitCombo + 1 : 1;
            _lastExitTime = Time.time;

            PaintBlockAudio.Instance?.PlayBlockExit(ExitCombo);
            EmitBurst(CellToWorld(b.x, b.y), PaintBlockPalette.GetFillColor(b.color), 24);
            OnScreenShake?.Invoke(0.14f);

            MeltIceOnRemainingBlocks();
            CheckWinCondition();
        }

        private void SmashBlockWithHammer(RuntimeBlock b)
        {
            _undoStack.Push(CaptureSnapshot());
            HammerModeActive = false;
            b.alive = false;
            b.root.SetActive(false);
            MovesUsed++;

            PaintBlockAudio.Instance?.PlayHammer();
            EmitBurst(CellToWorld(b.x, b.y), PaintBlockPalette.GetFillColor(b.color), 32);
            OnScreenShake?.Invoke(0.24f);
            OnFeedbackToast?.Invoke("BÚA ĐẬP KHỐI THÀNH CÔNG!");

            MeltIceOnRemainingBlocks();
            OnHammerConsumed?.Invoke();
            OnMovesChanged?.Invoke(MovesUsed);
            CheckWinCondition();
        }

        private void MeltIceOnRemainingBlocks()
        {
            bool anyMelted = false;
            for (int i = 0; i < _blocks.Count; i++)
            {
                var o = _blocks[i];
                if (!o.alive || o.iceCount <= 0) continue;
                o.iceCount--;
                o.popTimer = 0.8f;
                RefreshBlockVisual(o);
                if (o.iceCount == 0)
                {
                    anyMelted = true;
                    EmitBurst(CellToWorld(o.x, o.y), new Color(0.65f, 0.95f, 1f), 18);
                }
            }
            if (anyMelted)
            {
                PaintBlockAudio.Instance?.PlayIceCrack();
                OnFeedbackToast?.Invoke("❄ KHỐI BĂNG ĐÃ TAN!");
            }
        }

        private void CheckWinCondition()
        {
            for (int i = 0; i < _blocks.Count; i++)
            {
                if (_blocks[i].alive) return;
            }
            OnLevelCleared?.Invoke();
        }

        private RuntimeBlock FindBlockAtCell(Vector2Int cell)
        {
            for (int i = 0; i < _blocks.Count; i++)
            {
                var b = _blocks[i];
                if (!b.alive) continue;
                for (int c = 0; c < b.offsets.Length; c++)
                {
                    if (b.x + b.offsets[c].x == cell.x && b.y + b.offsets[c].y == cell.y)
                        return b;
                }
            }
            return null;
        }

        private BoardSnapshot CaptureSnapshot()
        {
            int n = _blocks.Count;
            int pn = _paints.Count;
            var snap = new BoardSnapshot
            {
                movesUsed = MovesUsed,
                alive = new bool[n],
                xs = new int[n],
                ys = new int[n],
                colors = new BlockColor[n],
                ices = new int[n],
                paintCharges = new int[pn]
            };
            for (int i = 0; i < n; i++)
            {
                snap.alive[i] = _blocks[i].alive;
                snap.xs[i] = _blocks[i].x;
                snap.ys[i] = _blocks[i].y;
                snap.colors[i] = _blocks[i].color;
                snap.ices[i] = _blocks[i].iceCount;
            }
            for (int i = 0; i < pn; i++) snap.paintCharges[i] = _paints[i].charges;
            return snap;
        }

        private static void SetBlockSortingOffset(RuntimeBlock b, int offset)
        {
            for (int i = 0; i < b.rimRenderers.Count; i++) b.rimRenderers[i].sortingOrder = 2 + offset;
            for (int i = 0; i < b.cellRenderers.Count; i++) b.cellRenderers[i].sortingOrder = 3 + offset;
            for (int i = 0; i < b.iceRenderers.Count; i++) b.iceRenderers[i].sortingOrder = 4 + offset;
            if (b.badgeText != null) b.badgeText.GetComponent<MeshRenderer>().sortingOrder = 6 + offset;
        }

        // ==================== POOLED VFX & HELPERS ====================

        private void EnsureBurstParticles()
        {
            if (_burstPs != null) return;
            var go = new GameObject("PooledColorBurst");
            go.transform.SetParent(transform, false);
            _burstPs = go.AddComponent<ParticleSystem>();
            var main = _burstPs.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;
            main.gravityModifier = 0.6f;

            var em = _burstPs.emission;
            em.enabled = false;

            var sol = _burstPs.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = Color.white;
            rend.sharedMaterial = mat;
            rend.sortingOrder = 20;
        }

        private void EmitBurst(Vector3 pos, Color col, int count)
        {
            if (_burstPs == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(2.2f, 5.6f);
                ep.position = pos;
                ep.velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f);
                ep.startColor = Color.Lerp(col, Color.white, UnityEngine.Random.Range(0f, 0.35f));
                ep.startSize = UnityEngine.Random.Range(0.14f, 0.28f);
                ep.startLifetime = UnityEngine.Random.Range(0.32f, 0.58f);
                _burstPs.Emit(ep, 1);
            }
        }

        private static SpriteRenderer CreateSprite(string n, Transform parent, Sprite sp, Vector3 pos, Vector3 scale, Color col, int order, bool local = false)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = pos;
            else go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = col;
            sr.sortingOrder = order;
            return sr;
        }

        private static TextMesh CreateWorldText(string n, Transform parent, Vector3 pos, string txt, int size, Color col, int order, bool local = false)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = pos;
            else go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.1f;
            var tm = go.AddComponent<TextMesh>();
            tm.text = txt;
            tm.fontSize = size * 2;
            tm.characterSize = 0.65f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = col;
            tm.GetComponent<MeshRenderer>().sortingOrder = order;
            return tm;
        }
    }
}
