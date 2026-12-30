// ====================================================================================================
// NE YAPAR     : 10.001 kervanlık sıralama tablosu.
// ALGORİTMA    : Hibrit Quick Sort, ortalama O(n log n).
// NASIL ÇALIŞIR: 10.000 rakip rastgele üretilir, oyuncunun kazancı eklenir, büyükten küçüğe sıralanır ve oyuncunun yeri bulunur.
// NEREDE KULLANILIR: SiralamaEkrani.
// ====================================================================================================
using System.Collections.Generic;
using System.Diagnostics;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public struct SiralamaKaydi
    {
        public int Seed;      // isim bu sayıdan üretilir (10.000 string tutmamak için)
        public int Score;
        public bool IsPlayer;
    }

    // Kervan sıralaması: 10.000+ satır -> hibrit Quick Sort (yerinde, ortalama O(n log n)).
    public sealed class SiralamaTablosu
    {
        static readonly string[] First = { "Demir", "Bakır", "Tuz", "Kara", "Gök", "Bozkır", "Yıldız", "Rüzgar", "Kızıl", "Ak" };
        static readonly string[] Second = { "kanat", "tekerlek", "yol", "kervan", "duman", "ray", "atlı", "buhar", "pusula", "kartal" };

        readonly SiralamaKaydi[] _entries;

        public int Count => _entries.Length;
        public int PlayerRank { get; private set; }   // 1'den başlar
        public double LastSortMs { get; private set; }

        // Rakip kervanları tohumlu rastgele üretir; aynı tohum hep aynı rakipleri verir
        public SiralamaTablosu(int rivals, int seed)
        {
            _entries = new SiralamaKaydi[rivals + 1];
            var rng = new System.Random(seed);
            for (int i = 0; i < rivals; i++)
            {
                // Çoğu kervan az kazanır, azı çok: kare dağılım
                double r = rng.NextDouble();
                _entries[i] = new SiralamaKaydi { Seed = rng.Next(), Score = (int)(r * r * 20000) };
            }
            _entries[rivals] = new SiralamaKaydi { IsPlayer = true };
        }

        public SiralamaKaydi this[int i] => _entries[i];

        // Oyuncunun satırını bulup kazancını yazar, O(n)
        public void SetPlayerScore(int score)
        {
            for (int i = 0; i < _entries.Length; i++)
                if (_entries[i].IsPlayer) { _entries[i].Score = score; return; }
        }

        // Büyükten küçüğe sıralar ve oyuncunun yerini bulur. Süreyi ölçer (sunumda göstermek için).
        public void SortByScore()
        {
            var sw = Stopwatch.StartNew();
            // 10.001 satırı yerinde sırala (ek bellek kullanmaz)
            Siralama.QuickSort(_entries, _entries.Length, new ByScoreDescending());
            sw.Stop();
            LastSortMs = sw.Elapsed.TotalMilliseconds;

            for (int i = 0; i < _entries.Length; i++)
                if (_entries[i].IsPlayer) { PlayerRank = i + 1; break; }
        }

        // Kervan adını sayıdan üretir, böylece 10.000 ad bellekte tutulmaz
        public static string NameOf(in SiralamaKaydi e, string playerName)
        {
            if (e.IsPlayer) return playerName;
            return First[(e.Seed & 0x7fffffff) % First.Length] + Second[((e.Seed >> 8) & 0x7fffffff) % Second.Length];
        }

        readonly struct ByScoreDescending : IComparer<SiralamaKaydi>
        {
            // Karşılaştırma kuralı: eksi sonuç a önce, artı sonuç b önce demek
            public int Compare(SiralamaKaydi a, SiralamaKaydi b) => b.Score.CompareTo(a.Score);
        }
    }
}
