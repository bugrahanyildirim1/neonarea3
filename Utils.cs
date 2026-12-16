using UnityEngine;

namespace NeonArena
{
    public static class Arena
    {
        public static readonly Vector2 Half = new Vector2(8.5f, 4.5f);
        public static float Diagonal { get { return new Vector2(Half.x * 2f, Half.y * 2f).magnitude; } }

        public static Vector2 Clamp(Vector2 p, float margin = 0.5f)
        {
            return new Vector2(Mathf.Clamp(p.x, -Half.x + margin, Half.x - margin),
                               Mathf.Clamp(p.y, -Half.y + margin, Half.y - margin));
        }

        public static bool Outside(Vector2 p, float margin)
        {
            return Mathf.Abs(p.x) > Half.x + margin || Mathf.Abs(p.y) > Half.y + margin;
        }

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len = ab.sqrMagnitude;
            if (len < 1e-6f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len);
            return Vector2.Distance(p, a + ab * t);
        }
    }

    /// <summary>Çalışma anında beyaz kare/daire sprite üretir (renk SpriteRenderer.color ile verilir).</summary>
    public static class SpriteFactory
    {
        static Sprite square, circle;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    var px = new Color[16];
                    for (int i = 0; i < 16; i++) px[i] = Color.white;
                    tex.SetPixels(px); tex.Apply();
                    square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                }
                return square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    int n = 64; float r = n / 2f;
                    var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                    var px = new Color[n * n];
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float dx = x + 0.5f - r, dy = y + 0.5f - r;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - d));
                        }
                    tex.SetPixels(px); tex.Apply();
                    circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                }
                return circle;
            }
        }
    }
}
