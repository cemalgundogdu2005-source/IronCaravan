// ====================================================================================================
// NE YAPAR     : "Otomatik Yükle" düğmesinin beyni: parayla ve boş yerle ne alınacağını seçer.
// ALGORİTMA    : Açgözlü (greedy) algoritma + Quick Sort. O(G·S + G log G).
// NASIL ÇALIŞIR: Her mal için ton başına kârı hesaplar, büyükten küçüğe sıralar, para ve yer yettikçe sırayla alır.
// NEREDE KULLANILIR: OyunYoneticisi.AutoLoad, Pazar ekranı.
// ====================================================================================================
using System;
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // Otomatik yükleme: açgözlü (greedy) kesirli sırt çantası yaklaşımı.
    // 1) Her mal için ton başına kâr = (başka istasyondaki en iyi satış - buradaki alış) / ağırlık
    // 2) Bu orana göre BÜYÜKTEN KÜÇÜĞE sırala
    // 3) Sırayla paranın, yerin ve stoğun yettiği kadar al
    // Optimal değil ama "yeterince iyi" ve O(G·S + G log G).
    public static class OtomatikYukleyici
    {
        public struct Candidate
        {
            public int Good;
            public int Price;
            public int ProfitPerUnit;
            public float ProfitPerTon;
        }

        public struct Pick
        {
            public int Good;
            public int Quantity;
            public int Price;
        }

        // scratch ve result en az mal sayısı kadar olmalı. Döndürdüğü: result'a yazılan seçim sayısı.
        // skip: alınmayacak mallar (az önce burada satılan mal geri alınmasın).
        public static int Plan(IstasyonPazari[] markets, int here, int money, float freeWeight, Candidate[] scratch, Pick[] result, bool[] skip = null)
        {
            var market = markets[here];
            int n = 0;
            for (int g = 0; g < market.GoodCount; g++)
            {
                if (skip != null && skip[g]) continue;
                int bestSell = 0;
                for (int s = 0; s < markets.Length; s++)
                    if (s != here) bestSell = Math.Max(bestSell, markets[s].SellPrice(g));

                int buy = market.BuyPrice(g);
                // Birim kâr = başka istasyondaki en iyi satış fiyatı - buradaki alış fiyatı
                int profit = bestSell - buy;
                if (profit <= 0 || market.Stock(g) == 0) continue;
                scratch[n++] = new Candidate { Good = g, Price = buy, ProfitPerUnit = profit, ProfitPerTon = profit / market.Good(g).Weight };
            }

            // Ton başı kârı en yüksek olan mal en öne gelsin
            Siralama.QuickSort(scratch, n, new ByRatioDescending());

            int picks = 0;
            for (int i = 0; i < n && money > 0 && freeWeight > 0f; i++)
            {
                var c = scratch[i];
                float w = market.Good(c.Good).Weight;
                // AÇGÖZLÜ SEÇİM: stok, para ve yer neye yetiyorsa en kârlısından o kadar al
                int qty = Math.Min(market.Stock(c.Good), Math.Min(money / c.Price, (int)Math.Floor(freeWeight / w + 1e-4f)));
                if (qty <= 0) continue;
                result[picks++] = new Pick { Good = c.Good, Quantity = qty, Price = c.Price };
                money -= qty * c.Price;
                freeWeight -= qty * w;
            }
            return picks;
        }

        readonly struct ByRatioDescending : IComparer<Candidate>
        {
            // Karşılaştırma kuralı: eksi sonuç a önce, artı sonuç b önce demek
            public int Compare(Candidate a, Candidate b) => b.ProfitPerTon.CompareTo(a.ProfitPerTon);
        }
    }
}
