// ====================================================================================================
// NE YAPAR     : Kum, tahta, direk ve duman dokularını koddan üretir.
// ALGORİTMA    : Perlin gürültüsü.
// NASIL ÇALIŞIR: Her pikselin rengi hesaplanır, PNG olarak kaydedilir.
// NEREDE KULLANILIR: Unity menüsü: Iron Caravan.
// ====================================================================================================
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IronCaravan.EditorTools
{
    // Zemin, peron tahtası ve duman dokuları koddan üretilir (Assets/_Project/Art/Textures).
    public static class DokuSentezi
    {
        public const string Folder = "Assets/_Project/Art/Textures";

        // Bütün dokuları üretip kaydeder
        [MenuItem("Iron Caravan/Dokuları Üret")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            Save("sand", Sand(512));
            Save("planks", Planks(512));
            Save("pole", Pole(256, 1024));
            Save("smoke", Smoke(128));
            AssetDatabase.Refresh();
            foreach (var name in new[] { "sand", "planks", "pole", "smoke" })
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath($"{Folder}/{name}.png");
                ti.wrapMode = name == "smoke" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.alphaIsTransparency = name == "smoke";
                ti.anisoLevel = name == "smoke" ? 0 : 4;
                ti.SaveAndReimport();
            }
        }

        // Üretilmiş dokuyu yükler
        public static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");

        // Kum: iki ölçekte tekrarlanabilir gürültü + seyrek koyu taneler
        static Texture2D Sand(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGB24, false);
            var rng = new System.Random(3);
            var baseC = new Color(0.80f, 0.67f, 0.48f);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float large = Tile(u, v, 4f, 11f) * 0.08f;
                float small = Tile(u, v, 32f, 3f) * 0.05f;
                float grain = (float)rng.NextDouble() < 0.015 ? -0.12f : (float)(rng.NextDouble() - 0.5) * 0.04f;
                float k = 1f + large + small + grain;
                t.SetPixel(x, y, new Color(baseC.r * k, baseC.g * k, baseC.b * k * 0.98f));
            }
            t.Apply();
            return t;
        }

        // Peron: enine tahtalar, aralarında koyu derz, tahta başına ton farkı ve damar
        static Texture2D Planks(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGB24, false);
            const int boards = 8;
            var rng = new System.Random(5);
            var tone = new float[boards];
            for (int i = 0; i < boards; i++) tone[i] = 0.85f + (float)rng.NextDouble() * 0.3f;
            var wood = new Color(0.52f, 0.36f, 0.22f);
            for (int y = 0; y < n; y++)
            {
                int board = y * boards / n;
                float inBoard = (y * boards % n) / (float)n;
                bool gap = inBoard < 0.04f;
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n;
                    float grain = Mathf.Sin(u * 90f + Mathf.Sin(u * 7f + board) * 3f + board * 5f) * 0.05f + Tile(u, inBoard, 16f, board) * 0.05f;
                    float k = gap ? 0.45f : tone[board] * (1f + grain);
                    t.SetPixel(x, y, wood * k);
                }
            }
            t.Apply();
            return t;
        }

        // Direk: dikey damarlı eski ahşap, koyu çatlaklar, budaklar, dipte katran
        static Texture2D Pole(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            var light = new Color(0.60f, 0.45f, 0.30f);
            var dark = new Color(0.24f, 0.16f, 0.10f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                float bend = Tile(u, v, 3f, 21f) * 0.02f;
                float grain = Tile(Mathf.Repeat(u + bend, 1f), v * 0.12f, 28f, 5f) * 0.5f + 0.5f;  // uzun dikey damar
                float crack = Mathf.Abs(Tile(Mathf.Repeat(u + bend, 1f), v * 0.2f, 12f, 40f));      // sıfıra yakın yer çatlak olur
                float k = Mathf.Lerp(0.15f, 1f, grain) * (crack < 0.035f ? 0.35f : 1f);
                float du = (u - 0.35f) * 6f, dv = Mathf.Repeat(v * 3f + 0.2f, 1f) - 0.5f;
                k *= Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(Mathf.Sqrt(du * du + dv * dv * 9f) * 2f)); // budak
                if (v < 0.12f) k *= Mathf.Lerp(0.3f, 1f, v / 0.12f);                                 // dipteki katran
                t.SetPixel(x, y, Color.Lerp(dark, light, k));
            }
            t.Apply();
            return t;
        }

        // Duman: yumuşak kenarlı, hafif bulutsu daire (alfa kanalında)
        static Texture2D Smoke(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float cloud = 0.75f + 0.25f * Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                float a = Mathf.Clamp01(1f - r) * cloud;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            t.Apply();
            return t;
        }

        // Kenarları eşleşen Perlin: dokunun tekrarı dikiş göstermesin
        static float Tile(float u, float v, float freq, float seed)
        {
            float a = Mathf.PerlinNoise(u * freq + seed, v * freq + seed);
            float b = Mathf.PerlinNoise((u - 1f) * freq + seed, v * freq + seed);
            float c = Mathf.PerlinNoise(u * freq + seed, (v - 1f) * freq + seed);
            float d = Mathf.PerlinNoise((u - 1f) * freq + seed, (v - 1f) * freq + seed);
            float top = Mathf.Lerp(a, b, u), bottom = Mathf.Lerp(c, d, u);
            return Mathf.Lerp(top, bottom, v) * 2f - 1f;
        }

        // Dokuyu PNG dosyası olarak yazar
        static void Save(string name, Texture2D t)
        {
            File.WriteAllBytes($"{Folder}/{name}.png", t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
    }
}
