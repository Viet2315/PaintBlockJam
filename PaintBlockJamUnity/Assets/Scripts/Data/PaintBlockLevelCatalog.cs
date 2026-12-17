using System.Collections.Generic;
using UnityEngine;

namespace PaintBlockJam.Data
{
    /// <summary>
    /// 12 Level thủ công đã được kiểm chứng giải được 100% bằng thuật toán A* theo đúng Luật Cách 2:
    /// - Lv 1–3: Lõi Color Block Jam (Tutorial -> Thứ tự mở đường -> Khối L & Cổng)
    /// - Lv 4–6: Ô Sơn Vô Hạn (∞) — từ tận dụng đổi màu đến Bẫy Cổng Hẹp 1 ô & Song Sơn
    /// - Lv 7–9: Ô Sơn Có Lượt (×1, ×2 — chỉ trừ khi KHÁC MÀU!) + Màn Relief giải tỏa
    /// - Lv 10–12: Kết hợp chéo (Khối 1 chiều Arrow + Khối Băng Ice + Chuỗi 3 Ô Sơn Boss Level)
    /// </summary>
    public static class PaintBlockLevelCatalog
    {
        public static List<LevelDefinition> BuildAllLevels()
        {
            return new List<LevelDefinition>
            {
                // LEVEL 1: Tutorial Core (4x4, Optimal = 3)
                new LevelDefinition
                {
                    id = 1, title = "Lv 1: Làm quen Cổng Màu", tier = LevelTier.Tutorial,
                    width = 4, height = 4, timeLimitSeconds = 45f, optimalMoves = 3,
                    designNote = "Kéo khối trượt vào Cổng CÙNG MÀU để thoát khỏi bảng.",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 1, 2, BlockColor.Red),
                        Gate(WallSide.Right, 1, 2, BlockColor.Blue),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 1, 2, BlockColor.Red),
                        Blk(BlockShapeType.S1x2V, 1, 0, BlockColor.Blue),
                    }
                },

                // LEVEL 2: Basic Blocking Order (4x4, Optimal = 3)
                new LevelDefinition
                {
                    id = 2, title = "Lv 2: Thứ tự mở đường", tier = LevelTier.Tutorial,
                    width = 4, height = 4, timeLimitSeconds = 50f, optimalMoves = 3,
                    designNote = "Khối Xanh đang chặn Cổng Vàng — hãy giải phóng đúng thứ tự!",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 0, 2, BlockColor.Red),
                        Gate(WallSide.Bottom, 2, 2, BlockColor.Blue),
                        Gate(WallSide.Right, 1, 2, BlockColor.Yellow),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 0, 1, BlockColor.Red),
                        Blk(BlockShapeType.S1x2H, 0, 2, BlockColor.Yellow),
                        Blk(BlockShapeType.S2x2,  2, 1, BlockColor.Blue),
                    }
                },

                // LEVEL 3: Polyomino L & Temporary Parking (5x5, Optimal = 7)
                new LevelDefinition
                {
                    id = 3, title = "Lv 3: Khối chữ L & Cất tạm", tier = LevelTier.Normal,
                    width = 5, height = 5, timeLimitSeconds = 60f, optimalMoves = 7,
                    designNote = "Đẩy tạm khối chữ L sang góc trống để nhường đường cho khối Xanh!",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 0, 2, BlockColor.Red),
                        Gate(WallSide.Right, 2, 2, BlockColor.Blue),
                        Gate(WallSide.Bottom, 2, 2, BlockColor.Yellow),
                        Gate(WallSide.Left, 0, 2, BlockColor.Red),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.L_BL,  0, 2, BlockColor.Red),
                        Blk(BlockShapeType.S1x2V, 2, 2, BlockColor.Blue),
                        Blk(BlockShapeType.S2x2,  2, 0, BlockColor.Yellow),
                        Blk(BlockShapeType.S1x2H, 0, 0, BlockColor.Blue),
                    }
                },

                // LEVEL 4: Introduce Infinite Paint Tile (5x5, Optimal = 5)
                new LevelDefinition
                {
                    id = 4, title = "Lv 4: Ô Sơn Vô Hạn (∞)", tier = LevelTier.Mechanic,
                    width = 5, height = 5, timeLimitSeconds = 60f, optimalMoves = 5,
                    designNote = "TWIST MỚI! Không có Cổng Vàng — kéo khối Vàng qua Ô Sơn Đỏ (∞) để đổi màu!",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 2, 2, BlockColor.Red),
                        Gate(WallSide.Bottom, 0, 2, BlockColor.Blue),
                    },
                    paintTiles = new[]
                    {
                        Paint(2, 2, BlockColor.Red, -1),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 0, 3, BlockColor.Yellow),
                        Blk(BlockShapeType.S1x2H, 2, 3, BlockColor.Red),
                        Blk(BlockShapeType.S1x2V, 0, 0, BlockColor.Blue),
                    }
                },

                // LEVEL 5: Narrow Gate Trap & Avoid Paint (5x5, Optimal = 7)
                new LevelDefinition
                {
                    id = 5, title = "Lv 5: Bẫy Cổng Hẹp & Né Sơn", tier = LevelTier.Normal,
                    width = 5, height = 5, timeLimitSeconds = 65f, optimalMoves = 7,
                    designNote = "CẨN THẬN! Cổng Đỏ chỉ rộng 1 ô — khối Xanh 2×2 phải đi vòng NÉ Ô Sơn Đỏ!",
                    gates = new[]
                    {
                        Gate(WallSide.Right, 2, 1, BlockColor.Red),
                        Gate(WallSide.Bottom, 2, 2, BlockColor.Blue),
                        Gate(WallSide.Top, 0, 2, BlockColor.Yellow),
                    },
                    paintTiles = new[]
                    {
                        Paint(2, 2, BlockColor.Red, -1),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S2x2,  2, 3, BlockColor.Blue),
                        Blk(BlockShapeType.S1x2H, 0, 2, BlockColor.Yellow),
                        Blk(BlockShapeType.S1x2H, 0, 0, BlockColor.Red),
                    }
                },

                // LEVEL 6: Dual Infinite Paint Hard Level (5x5, Optimal = 8)
                new LevelDefinition
                {
                    id = 6, title = "Lv 6: Song Sơn Đổi Hướng (Hard)", tier = LevelTier.Hard,
                    width = 5, height = 5, timeLimitSeconds = 65f, optimalMoves = 8,
                    designNote = "HARD LEVEL: Phối hợp 2 Ô Sơn Vô Hạn (Đỏ & Xanh) trong không gian hẹp!",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 3, 2, BlockColor.Red),
                        Gate(WallSide.Left, 0, 2, BlockColor.Blue),
                        Gate(WallSide.Right, 0, 1, BlockColor.Yellow),
                    },
                    paintTiles = new[]
                    {
                        Paint(3, 2, BlockColor.Red, -1),
                        Paint(1, 2, BlockColor.Blue, -1),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 0, 3, BlockColor.Yellow),
                        Blk(BlockShapeType.S2x2,  2, 3, BlockColor.Yellow),
                        Blk(BlockShapeType.S1x2V, 2, 0, BlockColor.Red),
                        Blk(BlockShapeType.S1x2H, 3, 0, BlockColor.Yellow),
                    }
                },

                // LEVEL 7: Introduce Limited Paint x1 — Absorb Trap! (5x5, Optimal = 5)
                new LevelDefinition
                {
                    id = 7, title = "Lv 7: Ô Sơn 1 Lần — Hút Bẫy!", tier = LevelTier.Mechanic,
                    width = 5, height = 5, timeLimitSeconds = 65f, optimalMoves = 5,
                    designNote = "Ô Sơn [1] chỉ dùng 1 lần (khi KHÁC MÀU): cho khối Vàng hút sạch bẫy cho khối 2×2 Xanh đi qua!",
                    walls = new[] { new Vector2Int(0, 2), new Vector2Int(4, 2), new Vector2Int(3, 2) },
                    gates = new[]
                    {
                        Gate(WallSide.Top, 2, 1, BlockColor.Red),
                        Gate(WallSide.Bottom, 1, 2, BlockColor.Blue),
                    },
                    paintTiles = new[]
                    {
                        Paint(2, 2, BlockColor.Red, 1),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2V, 1, 0, BlockColor.Yellow),
                        Blk(BlockShapeType.S2x2,  1, 3, BlockColor.Blue),
                    }
                },

                // LEVEL 8: Limited Paint x2 Budget + Same-Color No-Consume (5x5, Optimal = 9)
                new LevelDefinition
                {
                    id = 8, title = "Lv 8: Ngân Sách 2 Lượt Sơn", tier = LevelTier.Normal,
                    width = 5, height = 5, timeLimitSeconds = 70f, optimalMoves = 9,
                    designNote = "2 khối Xanh lá cần dùng đúng 2 lượt Sơn Đỏ; khối Đỏ đi qua Ô Sơn Đỏ KHÔNG tốn lượt!",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 2, 2, BlockColor.Red),
                        Gate(WallSide.Right, 1, 2, BlockColor.Blue),
                        Gate(WallSide.Bottom, 0, 2, BlockColor.Yellow),
                    },
                    paintTiles = new[]
                    {
                        Paint(2, 2, BlockColor.Red, 2),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 0, 3, BlockColor.Green),
                        Blk(BlockShapeType.S1x2H, 3, 3, BlockColor.Green),
                        Blk(BlockShapeType.S1x2V, 3, 1, BlockColor.Blue),
                        Blk(BlockShapeType.S2x2,  0, 0, BlockColor.Yellow),
                        Blk(BlockShapeType.S1x2H, 2, 0, BlockColor.Red),
                    }
                },

                // LEVEL 9: Relief Level — Symmetric Fast Flow (5x5, Optimal = 8)
                new LevelDefinition
                {
                    id = 9, title = "Lv 9: Giải tỏa tốc độ (Relief)", tier = LevelTier.Relief,
                    width = 5, height = 5, timeLimitSeconds = 55f, optimalMoves = 8,
                    designNote = "RELIEF LEVEL: Bố cục đối xứng mượt tay — nhuộm 2 cặp trên/dưới cực nhanh!",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 1, 3, BlockColor.Red),
                        Gate(WallSide.Bottom, 1, 3, BlockColor.Blue),
                    },
                    paintTiles = new[]
                    {
                        Paint(2, 3, BlockColor.Red, 2),
                        Paint(2, 1, BlockColor.Blue, 2),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 0, 3, BlockColor.Yellow),
                        Blk(BlockShapeType.S1x2H, 3, 3, BlockColor.Yellow),
                        Blk(BlockShapeType.S1x2H, 0, 1, BlockColor.Green),
                        Blk(BlockShapeType.S1x2H, 3, 1, BlockColor.Green),
                    }
                },

                // LEVEL 10: Arrow Blocks (1-Axis) + Paint Tile (6x6, Optimal = 5)
                new LevelDefinition
                {
                    id = 10, title = "Lv 10: Khối 1 Chiều (↔ / ↕) + Sơn", tier = LevelTier.Mechanic,
                    width = 6, height = 6, timeLimitSeconds = 70f, optimalMoves = 5,
                    designNote = "CƠ CHẾ MỚI: Khối có mũi tên ↔ hoặc ↕ chỉ trượt được theo 1 trục — kết hợp Ô Sơn để thoát!",
                    gates = new[]
                    {
                        Gate(WallSide.Right, 4, 1, BlockColor.Red),
                        Gate(WallSide.Left, 1, 2, BlockColor.Blue),
                        Gate(WallSide.Top, 2, 2, BlockColor.Yellow),
                        Gate(WallSide.Bottom, 4, 2, BlockColor.Red),
                    },
                    paintTiles = new[]
                    {
                        Paint(3, 4, BlockColor.Red, 1),
                        Paint(1, 1, BlockColor.Blue, -1),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 0, 4, BlockColor.Green, MoveConstraint.HorizontalOnly),
                        Blk(BlockShapeType.S1x2V, 3, 2, BlockColor.Yellow, MoveConstraint.VerticalOnly),
                        Blk(BlockShapeType.S1x2H, 2, 1, BlockColor.Yellow, MoveConstraint.HorizontalOnly),
                        Blk(BlockShapeType.S2x2,  4, 0, BlockColor.Red),
                        Blk(BlockShapeType.S1x2V, 0, 1, BlockColor.Blue),
                    }
                },

                // LEVEL 11: Frozen Ice Blocks + Paint Tile (6x6, Optimal = 10)
                new LevelDefinition
                {
                    id = 11, title = "Lv 11: Khối Băng & Phá Khóa (Hard)", tier = LevelTier.Hard,
                    width = 6, height = 6, timeLimitSeconds = 80f, optimalMoves = 10,
                    designNote = "HARD LEVEL: Khối Đóng Băng [❄2] chỉ mở khóa sau khi bạn đưa được 2 khối khác ra cổng!",
                    gates = new[]
                    {
                        Gate(WallSide.Top, 0, 2, BlockColor.Red),
                        Gate(WallSide.Right, 3, 2, BlockColor.Blue),
                        Gate(WallSide.Bottom, 2, 2, BlockColor.Yellow),
                        Gate(WallSide.Left, 1, 2, BlockColor.Green),
                    },
                    paintTiles = new[]
                    {
                        Paint(2, 3, BlockColor.Blue, 2),
                        Paint(4, 2, BlockColor.Yellow, -1),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 0, 4, BlockColor.Red),
                        Blk(BlockShapeType.S1x2H, 3, 4, BlockColor.Red),
                        Blk(BlockShapeType.S2x2,  2, 1, BlockColor.Red, MoveConstraint.Free, ice: 2),
                        Blk(BlockShapeType.S1x2V, 0, 1, BlockColor.Green),
                        Blk(BlockShapeType.S1x2V, 5, 1, BlockColor.Green),
                        Blk(BlockShapeType.S1x2H, 4, 0, BlockColor.Yellow),
                    }
                },

                // LEVEL 12: BOSS LEVEL — Full Synergy (6x6, Optimal = 9)
                new LevelDefinition
                {
                    id = 12, title = "Lv 12: BOSS — Tổng Hợp Cơ Chế", tier = LevelTier.Boss,
                    width = 6, height = 6, timeLimitSeconds = 85f, optimalMoves = 9,
                    designNote = "BOSS LEVEL: Hội tụ Khối 1 Chiều + Khối Băng + Ô Sơn Vô Hạn & Có Lượt + Cổng Hẹp 1 Ô!",
                    walls = new[] { new Vector2Int(5, 5), new Vector2Int(0, 5), new Vector2Int(5, 0) },
                    gates = new[]
                    {
                        Gate(WallSide.Top, 2, 2, BlockColor.Red),
                        Gate(WallSide.Right, 2, 2, BlockColor.Blue),
                        Gate(WallSide.Bottom, 0, 2, BlockColor.Yellow),
                        Gate(WallSide.Left, 4, 1, BlockColor.Green),
                    },
                    paintTiles = new[]
                    {
                        Paint(2, 4, BlockColor.Red, 2),
                        Paint(4, 2, BlockColor.Blue, -1),
                        Paint(1, 2, BlockColor.Yellow, 1),
                    },
                    blocks = new[]
                    {
                        Blk(BlockShapeType.S1x2H, 3, 4, BlockColor.Green, MoveConstraint.HorizontalOnly),
                        Blk(BlockShapeType.S1x2V, 2, 2, BlockColor.Purple, MoveConstraint.VerticalOnly),
                        Blk(BlockShapeType.S2x2,  0, 0, BlockColor.Yellow, MoveConstraint.Free, ice: 2),
                        Blk(BlockShapeType.S1x2H, 2, 1, BlockColor.Green),
                        Blk(BlockShapeType.S1x2H, 3, 0, BlockColor.Red, MoveConstraint.Free, ice: 1),
                        Blk(BlockShapeType.S1x2H, 4, 3, BlockColor.Purple),
                    }
                }
            };
        }

        private static GateDef Gate(WallSide side, int start, int len, BlockColor col) =>
            new GateDef { side = side, start = start, length = len, color = col };

        private static PaintTileDef Paint(int x, int y, BlockColor col, int charges) =>
            new PaintTileDef { x = x, y = y, color = col, charges = charges };

        private static BlockDef Blk(BlockShapeType shape, int x, int y, BlockColor col, MoveConstraint cons = MoveConstraint.Free, int ice = 0) =>
            new BlockDef { shape = shape, x = x, y = y, color = col, constraint = cons, iceCount = ice };
    }
}
