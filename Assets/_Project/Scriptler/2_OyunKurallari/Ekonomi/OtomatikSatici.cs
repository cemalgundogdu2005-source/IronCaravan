// ====================================================================================================
// NE YAPAR     : "Otomatik Sat" düğmesinin beyni: ambardaki mallardan hangisi burada kârla satılır?
// ALGORİTMA    : Doğrusal tarama, O(n). n = ambardaki mal çeşidi.
// NASIL ÇALIŞIR: Her mal için buradaki satış parası, ödenen paradan fazlaysa satılır. Zararına satış yapılmaz.
// NEREDE KULLANILIR: OyunYoneticisi.AutoSell, Pazar ekranı.
// ====================================================================================================
namespace IronCaravan.Simulation
{
    public static class OtomatikSatici
    {
        public struct Satis
        {
            public int Good;
            public int Quantity;
            public int Profit; // satış parası - alırken ödenen para
        }

        // result en az ambardaki mal çeşidi kadar olmalı. Döndürdüğü: result'a yazılan satış sayısı.
        public static int Plan(IstasyonPazari market, YukAmbari cargo, Satis[] result)
        {
            int n = 0;
            for (int i = 0; i < cargo.Count; i++)
            {
                var item = cargo[i];
                // Kâr = buradaki satış parası - alırken ödenen toplam para
                int profit = market.SellPrice(item.Good) * item.Quantity - item.TotalPaid;
                if (profit <= 0) continue; // zararına satma, başka şehri bekle
                result[n++] = new Satis { Good = item.Good, Quantity = item.Quantity, Profit = profit };
            }
            return n;
        }
    }
}
