using System;
using System.Collections.Generic;
using UnityEngine;

namespace PaintBlockJam.Data
{
    public enum BlockColor
    {
        Red = 0,
        Blue = 1,
        Yellow = 2,
        Green = 3,
        Purple = 4
    }

    public enum MoveConstraint
    {
        Free = 0,
        HorizontalOnly = 1,
        VerticalOnly = 2
    }

    public enum WallSide
    {
        Top = 0,
        Bottom = 1,
        Left = 2,
        Right = 3
    }

    public enum BlockShapeType
    {
        S1x1,
        S1x2H,
        S1x2V,
        S1x3H,
        S1x3V,
        S2x2,
        L_BL,
        L_BR,
        L_TL,
        L_TR
    }

    public enum LevelTier
    {
        Tutorial,
        Normal,
        Mechanic,
        Relief,
        Hard,
        Boss
    }

    [Serializable]
    public struct GateDef
    {
        public WallSide side;
        public int start;
        public int length;
        public BlockColor color;
    }

    [Serializable]
    public struct PaintTileDef
    {
        public int x;
        public int y;
        public BlockColor color;
        /// <summary>-1 = Ô Sơn Vô Hạn (∞); >0 = Ô Sơn Có Lượt (chỉ trừ khi nhuộm khối KHÁC MÀU!)</summary>
        public int charges;
    }

    [Serializable]
    public struct BlockDef
    {
        public BlockShapeType shape;
        public int x;
        public int y;
        public BlockColor color;
        public MoveConstraint constraint;
        public int iceCount;
    }

    [Serializable]
    public class LevelDefinition
    {
        public int id;
        public string title;
        public LevelTier tier;
        public int width;
        public int height;
        public float timeLimitSeconds;
        public int optimalMoves;
        public string designNote;
        public Vector2Int[] walls = Array.Empty<Vector2Int>();
        public GateDef[] gates = Array.Empty<GateDef>();
        public PaintTileDef[] paintTiles = Array.Empty<PaintTileDef>();
        public BlockDef[] blocks = Array.Empty<BlockDef>();
    }

    public static class PaintBlockPalette
    {
        public static Color GetFillColor(BlockColor c) => c switch
        {
            BlockColor.Red => new Color(0.95f, 0.28f, 0.34f, 1f),
            BlockColor.Blue => new Color(0.20f, 0.60f, 0.98f, 1f),
            BlockColor.Yellow => new Color(0.98f, 0.78f, 0.14f, 1f),
            BlockColor.Green => new Color(0.20f, 0.80f, 0.46f, 1f),
            BlockColor.Purple => new Color(0.68f, 0.34f, 0.96f, 1f),
            _ => Color.white
        };

        public static Color GetDarkRimColor(BlockColor c) => c switch
        {
            BlockColor.Red => new Color(0.66f, 0.13f, 0.19f, 1f),
            BlockColor.Blue => new Color(0.09f, 0.36f, 0.72f, 1f),
            BlockColor.Yellow => new Color(0.72f, 0.50f, 0.04f, 1f),
            BlockColor.Green => new Color(0.09f, 0.52f, 0.27f, 1f),
            BlockColor.Purple => new Color(0.42f, 0.16f, 0.68f, 1f),
            _ => Color.gray
        };

        public static string GetVietnameseName(BlockColor c) => c switch
        {
            BlockColor.Red => "Đỏ",
            BlockColor.Blue => "Xanh dương",
            BlockColor.Yellow => "Vàng",
            BlockColor.Green => "Xanh lá",
            BlockColor.Purple => "Tím",
            _ => ""
        };

        public static Vector2Int[] GetShapeCells(BlockShapeType shape) => shape switch
        {
            BlockShapeType.S1x1 => new[] { new Vector2Int(0, 0) },
            BlockShapeType.S1x2H => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) },
            BlockShapeType.S1x2V => new[] { new Vector2Int(0, 0), new Vector2Int(0, 1) },
            BlockShapeType.S1x3H => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },
            BlockShapeType.S1x3V => new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) },
            BlockShapeType.S2x2 => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
            BlockShapeType.L_BL => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) },
            BlockShapeType.L_BR => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) },
            BlockShapeType.L_TL => new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
            BlockShapeType.L_TR => new[] { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
            _ => new[] { Vector2Int.zero }
        };
    }

    [Serializable]
    public class PuzzleSaveModel
    {
        public int coins = 150;
        public int highestUnlockedLevel = 12; // Mở sẵn toàn bộ 12 level demo để HR / Lead GD test tự do mọi màn!
        public int undoBoosters = 3;
        public int freezeBoosters = 2;
        public int hammerBoosters = 1;
        public bool isMuted = false;
        public int[] levelStars = new int[12];
    }

    public static class PuzzleProgressStore
    {
        private const string Key = "PAINT_BLOCK_JAM_SAVE_V1";
        private static PuzzleSaveModel _data;

        public static PuzzleSaveModel Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            if (PlayerPrefs.HasKey(Key))
            {
                string json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    _data = JsonUtility.FromJson<PuzzleSaveModel>(json);
                }
            }
            if (_data == null) _data = new PuzzleSaveModel();
            if (_data.levelStars == null || _data.levelStars.Length < 12)
            {
                var arr = new int[12];
                if (_data.levelStars != null)
                    Array.Copy(_data.levelStars, arr, Mathf.Min(12, _data.levelStars.Length));
                _data.levelStars = arr;
            }
        }

        public static void Save()
        {
            if (_data == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            _data = new PuzzleSaveModel();
        }

        public static int GetTotalStars()
        {
            int s = 0;
            var arr = Data.levelStars;
            for (int i = 0; i < arr.Length; i++) s += arr[i];
            return s;
        }
    }
}
