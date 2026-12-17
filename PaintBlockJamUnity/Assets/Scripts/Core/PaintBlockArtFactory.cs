using UnityEngine;

namespace PaintBlockJam.Core
{
    /// <summary>
    /// Tạo bộ đồ họa 2.5D tươi sáng phong cách Color Block Jam bằng code (không cần asset ngoài):
    /// ô lưới bo tròn mềm, khối gỗ/nhựa bóng nổi 3D, ô sơn phát sáng có vệt cọ, tường đá & hạt nổ màu.
    /// </summary>
    public static class PaintBlockArtFactory
    {
        private static Sprite _whiteSprite;
        private static Sprite _roundedTileSprite;
        private static Sprite _blockCellSprite;
        private static Sprite _paintSplashSprite;
        private static Sprite _circleSprite;
        private static Sprite _iceOverlaySprite;

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    var wt = Texture2D.whiteTexture;
                    _whiteSprite = Sprite.Create(wt, new Rect(0, 0, wt.width, wt.height), new Vector2(0.5f, 0.5f), 16f);
                }
                return _whiteSprite;
            }
        }

        public static Sprite RoundedTileSprite => _roundedTileSprite ?? (_roundedTileSprite = BuildRoundedRectSprite(96, 16, true, false));
        public static Sprite BlockCellSprite => _blockCellSprite ?? (_blockCellSprite = BuildRoundedRectSprite(96, 18, true, true));
        public static Sprite PaintSplashSprite => _paintSplashSprite ?? (_paintSplashSprite = BuildPaintSplashSprite(96));
        public static Sprite CircleSprite => _circleSprite ?? (_circleSprite = BuildCircleSprite(64));
        public static Sprite IceOverlaySprite => _iceOverlaySprite ?? (_iceOverlaySprite = BuildIceOverlaySprite(96));

        private static Sprite BuildRoundedRectSprite(int s, int radius, bool bevel, bool glossy)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (s - 1 - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (s - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float alpha = Mathf.Clamp01((radius - dist) * 1.4f);
                    float shade = 1f;
                    if (bevel)
                    {
                        float yn = y / (float)s;
                        shade = Mathf.Lerp(0.80f, 1.08f, yn);
                        if (x < 5 || x > s - 6 || y < 6) shade *= 0.84f;
                        if (glossy && y > s - 16 && y < s - 5 && x > 10 && x < s - 10)
                        {
                            shade = Mathf.Min(1.25f, shade + 0.16f);
                        }
                    }

                    float c = Mathf.Clamp01(shade);
                    tex.SetPixel(x, y, new Color(c, c, c, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite BuildPaintSplashSprite(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float cx = (s - 1) * 0.5f;
            float cy = (s - 1) * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float ang = Mathf.Atan2(dy, dx);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    // Vệt sơn loang hữu cơ 7 thùy rất bắt mắt
                    float r = s * 0.34f + Mathf.Sin(ang * 7f) * (s * 0.055f) + Mathf.Cos(ang * 3f + 0.8f) * (s * 0.035f);
                    if (dist > r)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float rim = Mathf.Clamp01((r - dist) * 0.35f);
                    float sheen = (dy > 4f && dx < 8f && dist < r * 0.65f) ? 1.15f : 0.96f;
                    float v = Mathf.Clamp01(sheen);
                    tex.SetPixel(x, y, new Color(v, v, v, rim));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite BuildIceOverlaySprite(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool border = x < 6 || x >= s - 6 || y < 6 || y >= s - 6;
                    bool diag = Mathf.Abs((x - y)) < 4 || Mathf.Abs((x + y) - s) < 4;
                    float a = border ? 0.78f : (diag ? 0.55f : 0.36f);
                    Color col = border ? new Color(0.88f, 0.98f, 1f, a) : new Color(0.62f, 0.92f, 1f, a);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite BuildCircleSprite(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float c = (s - 1) * 0.5f;
            float r = s * 0.46f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01((r - d) * 0.7f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }
    }
}
