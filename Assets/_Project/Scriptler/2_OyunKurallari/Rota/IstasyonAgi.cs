// ====================================================================================================
// NE YAPAR     : İstasyonların graf olarak hali ve hava durumu çarpanları.
// ALGORİTMA    : CSR graf + Counting Sort. Kurulum O(V+E).
// NASIL ÇALIŞIR: Bir istasyonun bütün kenarları dizide yan yana durur. _start dizisi nereden başladığını söyler.
// NEREDE KULLANILIR: RotaBulucu, HaritaEkrani.
// ====================================================================================================
using System;

namespace IronCaravan.Simulation
{
    public struct AgKenari
    {
        public int From;
        public int To;
        public float Cost;  // fırtınasız geçiş süresi (sn)
        public int Line;    // hangi hat (fırtına hatta bağlı)
    }

    // İstasyon ağı, sıkıştırılmış komşuluk listesi (CSR): bir düğümün kenarları dizide yan yana.
    // Kenarlar kurulumda Counting Sort ile kaynağa göre dizilir: O(V + E). Sonra Edges(u) = dizi aralığı, sıfır GC.
    public sealed class IstasyonAgi
    {
        readonly AgKenari[] _edges;
        readonly int[] _start; // u'nun kenarları: _edges[_start[u] .. _start[u+1])

        public int NodeCount { get; }
        public int EdgeCount => _edges.Length;
        public int LineCount { get; }

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public IstasyonAgi(int nodeCount, AgKenari[] edges, int edgeCount)
        {
            NodeCount = nodeCount;
            _start = new int[nodeCount + 1];
            _edges = new AgKenari[edgeCount];

            int lines = 0;
            for (int i = 0; i < edgeCount; i++)
            {
                if (edges[i].From < 0 || edges[i].From >= nodeCount || edges[i].To < 0 || edges[i].To >= nodeCount)
                    throw new ArgumentOutOfRangeException(nameof(edges), "Edge points outside the graph.");
                // COUNTING SORT 1: her istasyondan kaç kenar çıktığını say
                _start[edges[i].From + 1]++;
                lines = Math.Max(lines, edges[i].Line + 1);
            }
            // COUNTING SORT 2: sayıları toplayarak her istasyonun dizideki başlangıç yerini bul
            for (int u = 0; u < nodeCount; u++) _start[u + 1] += _start[u];

            var cursor = new int[nodeCount];
            for (int i = 0; i < edgeCount; i++)
            {
                int u = edges[i].From;
                // COUNTING SORT 3: kenarı kendi istasyonunun bölümüne yerleştir
                _edges[_start[u] + cursor[u]++] = edges[i];
            }
            LineCount = lines;
        }

        // u istasyonunun ilk kenarının dizideki yeri
        public int EdgeStart(int u) => _start[u];
        // u istasyonunun son kenarından bir sonraki yer
        public int EdgeEnd(int u) => _start[u + 1];
        // Dizideki kenar
        public AgKenari Edge(int index) => _edges[index];
    }

    // Hat başına hava durumu çarpanı. 1 = açık, 2 = tuz fırtınası (yol iki kat uzun sürer).
    public sealed class HavaDurumu
    {
        readonly float[] _factor;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public HavaDurumu(int lineCount)
        {
            _factor = new float[lineCount];
            for (int i = 0; i < lineCount; i++) _factor[i] = 1f;
        }

        public int LineCount => _factor.Length;
        // Hattın süre çarpanı: 1 açık hava, 2 fırtına
        public float Factor(int line) => line >= 0 && line < _factor.Length ? _factor[line] : 1f;
        // Bu hatta fırtına var mı?
        public bool IsStormy(int line) => Factor(line) > 1.001f;
        public void Set(int line, float factor) { if (line >= 0 && line < _factor.Length) _factor[line] = factor; }
    }
}
