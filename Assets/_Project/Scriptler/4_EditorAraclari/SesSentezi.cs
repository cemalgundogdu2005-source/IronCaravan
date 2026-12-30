// ====================================================================================================
// NE YAPAR     : Oyunun seslerini koddan üretir.
// ALGORİTMA    : Karplus-Strong (telli çalgı), gürültü süzme, sinüs dalgaları.
// NASIL ÇALIŞIR: Her ses dalga dalga hesaplanır, WAV olarak kaydedilir.
// NEREDE KULLANILIR: Unity menüsü: Iron Caravan.
// ====================================================================================================
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IronCaravan.EditorTools
{
    // Oyunun bütün sesleri koddan sentezlenir: dışarıdan dosya yok, telif yok.
    // Menü: Iron Caravan > Sesleri Üret. Çıktı: Assets/_Project/Audio/*.wav (44.1 kHz, mono, 16 bit)
    public static class SesSentezi
    {
        const int Rate = 44100;
        public const string Folder = "Assets/_Project/Audio";

        // Kurulumun bağladığı ses adları
        public static readonly string[] Names =
        {
            "chuff", "hiss_loop", "whistle", "brake", "clank", "gunshot", "coin", "bell",
            "wind_loop", "rewind_loop", "click", "lose", "music_loop",
        };

        // Bütün sesleri üretip kaydeder
        [MenuItem("Iron Caravan/Sesleri Üret")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            var rng = new System.Random(1887);

            Write("chuff", Chuff(rng));
            Write("hiss_loop", Loop(rng, 2f, (r, n) => Hiss(r, n)));
            Write("whistle", Whistle(rng));
            Write("brake", Brake(rng));
            Write("clank", Clank(rng));
            Write("gunshot", Gunshot(rng));
            Write("coin", Coin());
            Write("bell", Bell());
            Write("wind_loop", Loop(rng, 6f, (r, n) => Wind(r, n)));
            Write("rewind_loop", Loop(rng, 1f, (r, n) => Rewind(r, n)));
            Write("click", Click());
            Write("lose", Lose());
            Write("music_loop", Music(rng));

            AssetDatabase.Refresh();
            foreach (var name in Names)
            {
                var importer = AssetImporter.GetAtPath($"{Folder}/{name}.wav") as AudioImporter;
                if (importer == null) continue;
                var s = importer.defaultSampleSettings;
                // Kısa efektler bellekte açık, uzun döngüler sıkıştırılmış akış
                bool longClip = name == "music_loop" || name == "wind_loop";
                s.loadType = longClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                s.quality = 0.6f;
                importer.defaultSampleSettings = s;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
            Debug.Log("[IronCaravan] Sesler üretildi: " + Folder);
        }

        // ---------- sesler ----------

        // Buhar puf'u: süzülmüş gürültü ve kalın bir vuruş
        static float[] Chuff(System.Random r)
        {
            var b = new float[(int)(Rate * 0.28f)];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 16f) * Mathf.Min(1f, t * 300f);
                float n = Noise(r);
                lp += 0.18f * (n - lp);
                lp2 += 0.05f * (n - lp2);
                b[i] = (lp * 0.7f + lp2 * 1.6f + Mathf.Sin(2 * Mathf.PI * 70f * t) * 0.25f) * env;
            }
            return Normalize(b, 0.8f);
        }

        static float _hissLp;
        // Buhar tıslaması
        static float Hiss(System.Random r, int n)
        {
            float t = n / (float)Rate;
            float noise = Noise(r);
            _hissLp += 0.35f * (noise - _hissLp);
            return (noise - _hissLp) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 3f * t)); // yüksek geçiren: buhar tıslaması
        }

        // Düdük: üç notanın birleşimi
        static float[] Whistle(System.Random r)
        {
            float len = 1.6f;
            var b = new float[(int)(Rate * len)];
            float[] f = { 466f, 554f, 698f };
            float bp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((len - t) / 0.35f);
                float bend = 1f - 0.03f * Mathf.Exp(-t * 6f); // açılışta hafif aşağıdan gelir
                float s = 0f;
                for (int k = 0; k < f.Length; k++) s += Mathf.Sin(2 * Mathf.PI * f[k] * bend * t + 0.3f * Mathf.Sin(2 * Mathf.PI * 5f * t));
                bp += 0.3f * (Noise(r) - bp);
                b[i] = (s * 0.3f + bp * 0.25f) * env;
            }
            return Normalize(b, 0.7f);
        }

        // Fren gıcırtısı: ince, titrek ses
        static float[] Brake(System.Random r)
        {
            float len = 1.1f;
            var b = new float[(int)(Rate * len)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((len - t) / 0.4f);
                float f = 2650f + 120f * Mathf.Sin(2 * Mathf.PI * 7f * t);
                b[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * f * 1.5f * t) * 0.15f + Noise(r) * 0.2f) * env;
            }
            return Normalize(b, 0.45f);
        }

        // Vagon çarpması: metal tınısı
        static float[] Clank(System.Random r)
        {
            float[] partials = { 310f, 857f, 1460f, 2310f, 3120f };
            float[] decay = { 7f, 11f, 15f, 22f, 30f };
            var b = new float[(int)(Rate * 0.6f)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float s = 0f;
                for (int k = 0; k < partials.Length; k++) s += Mathf.Sin(2 * Mathf.PI * partials[k] * t) * Mathf.Exp(-t * decay[k]) / (k + 1);
                s += Noise(r) * Mathf.Exp(-t * 120f) * 0.8f; // vuruş anı
                b[i] = s;
            }
            return Normalize(b, 0.85f);
        }

        // Silah sesi ve yankısı
        static float[] Gunshot(System.Random r)
        {
            var b = new float[(int)(Rate * 0.9f)];
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                lp += 0.35f * (Noise(r) - lp);
                float crack = Noise(r) * Mathf.Exp(-t * 60f);
                float body = lp * Mathf.Exp(-t * 9f);
                float thump = Mathf.Sin(2 * Mathf.PI * (90f - 40f * t) * t) * Mathf.Exp(-t * 14f);
                b[i] = crack * 0.9f + body * 0.8f + thump * 0.9f;
            }
            Echo(b, 0.11f, 0.28f); // kanyon yankısı
            return Normalize(b, 0.9f);
        }

        // Para sesi: iki kısa nota
        static float[] Coin()
        {
            var b = new float[(int)(Rate * 0.45f)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float a = t < 0.07f ? Mathf.Sin(2 * Mathf.PI * 988f * t) * Mathf.Exp(-t * 20f) : 0f;
                float tb = t - 0.07f;
                float c = tb > 0f ? Mathf.Sin(2 * Mathf.PI * 1319f * tb) * Mathf.Exp(-tb * 9f) : 0f;
                b[i] = Square(a) * 0.35f + Square(c) * 0.35f;
            }
            return Normalize(b, 0.55f);
        }

        // İstasyon zili: iki vuruş
        static float[] Bell()
        {
            float[] ratio = { 1f, 2.4f, 2.95f, 4.1f, 5.4f };
            var b = new float[(int)(Rate * 2.2f)];
            for (int strike = 0; strike < 2; strike++)
            {
                float start = strike * 0.45f;
                for (int i = (int)(start * Rate); i < b.Length; i++)
                {
                    float t = i / (float)Rate - start;
                    float s = 0f;
                    for (int k = 0; k < ratio.Length; k++) s += Mathf.Sin(2 * Mathf.PI * 880f * ratio[k] * t) * Mathf.Exp(-t * (2.2f + k * 1.4f)) / (k + 1);
                    b[i] += s;
                }
            }
            return Normalize(b, 0.6f);
        }

        static float _windLp, _windLp2;
        // Rüzgâr: yavaş değişen süzülmüş gürültü
        static float Wind(System.Random r, int n)
        {
            float t = n / (float)Rate;
            float gust = 0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * t / 3f) * Mathf.Sin(2 * Mathf.PI * t / 6f + 1f);
            float a = 0.004f + 0.02f * gust;
            _windLp += a * (Noise(r) - _windLp);
            _windLp2 += 0.08f * (_windLp - _windLp2);
            return _windLp2 * (0.5f + gust);
        }

        // Geri sarma sesi: inen ıslık
        static float Rewind(System.Random r, int n)
        {
            float t = n / (float)Rate;
            float sweep = 900f - 500f * (t % 0.25f) / 0.25f; // her çeyrek saniye inen ıslık
            return Mathf.Sin(2 * Mathf.PI * sweep * t) * 0.35f + Mathf.Sin(2 * Mathf.PI * sweep * 0.5f * t) * 0.2f + Noise(r) * 0.08f;
        }

        // Düğme tıklaması
        static float[] Click()
        {
            var b = new float[(int)(Rate * 0.06f)];
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                b[i] = Mathf.Sin(2 * Mathf.PI * 1250f * t) * Mathf.Exp(-t * 90f);
            }
            return Normalize(b, 0.35f);
        }

        // Kaybetme sesi: alçalan nota
        static float[] Lose()
        {
            float len = 1.2f;
            var b = new float[(int)(Rate * len)];
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 330f * Mathf.Pow(0.5f, t / len);
                phase += 2 * Mathf.PI * f / Rate;
                b[i] = (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f)) * Mathf.Clamp01((len - t) / 0.3f) * Mathf.Clamp01(t / 0.02f);
            }
            return Normalize(b, 0.45f);
        }

        // Karplus-Strong telli çalgı: kısa western döngüsü, Am - G - F - E (100 vuruş/dk, 8 ölçü)
        static float[] Music(System.Random r)
        {
            const float bpm = 100f;
            float beat = 60f / bpm;
            int bars = 8;
            int length = (int)(Rate * beat * 4 * bars);
            var b = new float[length];

            int[][] chords = { new[] { 57, 60, 64 }, new[] { 55, 59, 62 }, new[] { 53, 57, 60 }, new[] { 52, 56, 59 } }; // MIDI
            int[] pattern = { 0, 1, 2, 1, 0, 2, 1, 2 };
            for (int bar = 0; bar < bars; bar++)
            {
                var chord = chords[(bar / 2) % chords.Length];
                float barStart = bar * beat * 4;
                Pluck(b, r, Midi(chord[0] - 12), barStart, 0.55f, 0.996f);
                Pluck(b, r, Midi(chord[0] - 5), barStart + beat * 2, 0.4f, 0.996f);
                for (int e = 0; e < 8; e++)
                {
                    int note = chord[pattern[e]] + (e == 3 || e == 7 ? 12 : 0);
                    float swing = e % 2 == 1 ? beat * 0.08f : 0f;
                    Pluck(b, r, Midi(note), barStart + e * beat * 0.5f + swing, 0.28f, 0.993f);
                }
                // fırça: ara vuruşlarda yumuşak gürültü
                for (int q = 0; q < 4; q++)
                {
                    int s0 = (int)((barStart + q * beat + beat * 0.5f) * Rate);
                    for (int i = 0; i < Rate * 0.06f; i++)
                        b[(s0 + i) % length] += Noise(r) * 0.05f * Mathf.Exp(-i / (Rate * 0.015f));
                }
            }
            return Normalize(b, 0.5f);
        }

        // Tel sesi; döngü sonunu taşan kuyruk başa eklenir -> kusursuz tekrar
        static void Pluck(float[] buffer, System.Random r, float freq, float start, float gain, float decay)
        {
            int period = Mathf.Max(2, (int)(Rate / freq));
            var line = new float[period];
            for (int i = 0; i < period; i++) line[i] = Noise(r);
            int s0 = (int)(start * Rate);
            int len = (int)(Rate * 2.5f);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                int idx = i % period;
                float v = line[idx];
                line[idx] = decay * 0.5f * (v + prev);
                prev = v;
                buffer[(s0 + i) % buffer.Length] += v * gain;
            }
        }

        // ---------- yardımcılar ----------

        // Nota numarasını frekansa çevirir
        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);
        // -1 ile 1 arası rastgele sayı
        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);
        // Sesi sertleştirir
        static float Square(float x) => Mathf.Clamp(x * 3f, -1f, 1f);

        // Yankı ekler
        static void Echo(float[] b, float delaySeconds, float feedback)
        {
            int d = (int)(delaySeconds * Rate);
            for (int i = d; i < b.Length; i++) b[i] += b[i - d] * feedback;
        }

        // Kesintisiz döngü: biraz fazla üret, fazlayı başa yumuşakça bindir
        static float[] Loop(System.Random r, float seconds, Func<System.Random, int, float> gen)
        {
            int n = (int)(Rate * seconds), fade = Rate / 5;
            var raw = new float[n + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = gen(r, i);
            var b = new float[n];
            Array.Copy(raw, b, n);
            for (int i = 0; i < fade; i++)
            {
                float w = i / (float)fade;
                b[i] = b[i] * w + raw[n + i] * (1f - w);
            }
            return Normalize(b, 0.6f);
        }

        // Sesin en yüksek noktasını istenen düzeye getirir
        static float[] Normalize(float[] b, float peak)
        {
            float max = 1e-6f;
            for (int i = 0; i < b.Length; i++) max = Mathf.Max(max, Mathf.Abs(b[i]));
            float k = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] *= k;
            return b;
        }

        // Sesi WAV dosyası olarak yazar
        static void Write(string name, float[] samples)
        {
            using var fs = new FileStream($"{Folder}/{name}.wav", FileMode.Create);
            using var w = new BinaryWriter(fs);
            int bytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);      // PCM
            w.Write((short)1);      // mono
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(bytes);
            foreach (var s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
        }
    }
}
