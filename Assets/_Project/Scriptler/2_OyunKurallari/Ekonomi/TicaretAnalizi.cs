// ====================================================================================================
// NE YAPAR     : En kârlı 5 ticaret rotasını bulur.
// ALGORİTMA    : Top-K (heap), O(n log k).
// NASIL ÇALIŞIR: Her istasyon çifti için en iyi malı bulur, sonra hepsini sıralamadan sadece en iyi 5'i heap ile seçer.
// NEREDE KULLANILIR: HaritaEkrani.
// ====================================================================================================
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public struct TicaretRotasi
    {
        public int From;
        public int To;
        public int Good;
        public int ProfitPerUnit;
        public float ProfitPerTon;
    }

    // "En kârlı 5 rota": her (nereden, nereye) çifti için en iyi mal, sonra Top-K.
    // Hepsini sıralamak O(n log n) olurdu; heap ile ilk k tanesi O(n log k).
    public sealed class TicaretAnalizi
    {
        readonly TicaretRotasi[] _all;
        readonly TicaretRotasi[] _top;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public TicaretAnalizi(int stationCount, int k = 5)
        {
            _all = new TicaretRotasi[stationCount * stationCount];
            _top = new TicaretRotasi[k];
        }

        // Bulunan rotalardan i'inci en kârlı olan
        public TicaretRotasi Top(int i) => _top[i];

        // Döndürdüğü: bulunan rota sayısı (<= k)
        public int FindTop(IstasyonPazari[] markets)
        {
            int n = 0;
            for (int a = 0; a < markets.Length; a++)
            for (int b = 0; b < markets.Length; b++)
            {
                if (a == b) continue;
                var best = new TicaretRotasi { From = a, To = b, Good = -1, ProfitPerTon = float.MinValue };
                for (int g = 0; g < markets[a].GoodCount; g++)
                {
                    int profit = markets[b].SellPrice(g) - markets[a].BuyPrice(g);
                    float perTon = profit / markets[a].Good(g).Weight;
                    if (perTon > best.ProfitPerTon) { best.Good = g; best.ProfitPerUnit = profit; best.ProfitPerTon = perTon; }
                }
                if (best.Good >= 0 && best.ProfitPerUnit > 0) _all[n++] = best;
            }
            // Bütün rotaları sıralamadan sadece en kârlı k tanesini seç
            return Siralama.TopK(_all, n, _top.Length, _top, new ByProfit());
        }

        readonly struct ByProfit : IComparer<TicaretRotasi>
        {
            // Karşılaştırma kuralı: eksi sonuç a önce, artı sonuç b önce demek
            public int Compare(TicaretRotasi a, TicaretRotasi b) => a.ProfitPerTon.CompareTo(b.ProfitPerTon);
        }
    }
}
