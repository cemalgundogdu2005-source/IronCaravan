// ====================================================================================================
// NE YAPAR     : Pazardaki sıralanabilir tablo.
// ALGORİTMA    : Kararlı Merge Sort, O(n log n).
// NASIL ÇALIŞIR: Sütuna tıklanınca satırlar o sütuna göre sıralanır. Sıralama kararlı olduğu için eşit satırlar önceki sırasını korur.
// NEREDE KULLANILIR: PazarEkrani.
// ====================================================================================================
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum PazarSutunu { Name, Price, Weight, Rarity, Stock, Held }

    public struct PazarSatiri
    {
        public int Good;
        public string Name;
        public int BuyPrice;
        public int SellPrice;
        public float Weight;
        public int Rarity;
        public int Stock;
        public int Held;
    }

    // Pazar tablosu. Sütuna tıklayınca Merge Sort ile sıralar: KARARLI olduğu için
    // önce "nadirlik", sonra "fiyat"a tıklarsan aynı fiyattakiler nadirlik sırasını korur (çok sütunlu sıralama).
    public sealed class PazarTablosu
    {
        readonly PazarSatiri[] _rows;
        readonly PazarSatiri[] _buffer; // merge sort için önceden ayrılmış -> sıfır GC
        public int Count { get; private set; }
        public PazarSutunu SortColumn { get; private set; } = PazarSutunu.Name;
        public bool Descending { get; private set; }

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public PazarTablosu(int capacity)
        {
            _rows = new PazarSatiri[capacity];
            _buffer = new PazarSatiri[capacity];
        }

        public PazarSatiri this[int i] => _rows[i];

        // Satırları güncel fiyatlarla doldurur. Mevcut sıra korunur (sıralama geçmişi kaybolmasın).
        public void Refresh(IstasyonPazari market, YukAmbari hold)
        {
            if (Count != market.GoodCount)
            {
                Count = market.GoodCount;
                for (int g = 0; g < Count; g++) _rows[g].Good = g;
            }
            for (int i = 0; i < Count; i++)
            {
                int g = _rows[i].Good;
                var info = market.Good(g);
                _rows[i] = new PazarSatiri
                {
                    Good = g,
                    Name = info.Name,
                    BuyPrice = market.BuyPrice(g),
                    SellPrice = market.SellPrice(g),
                    Weight = info.Weight,
                    Rarity = info.Rarity,
                    Stock = market.Stock(g),
                    Held = hold.QuantityOf(g),
                };
            }
        }

        // Aynı sütuna tekrar tıklamak yönü çevirir. O(n log n), kararlı.
        public void SortBy(PazarSutunu column)
        {
            if (column == SortColumn) Descending = !Descending;
            else
            {
                SortColumn = column;
                Descending = column != PazarSutunu.Name; // sayılar büyükten küçüğe başlasın
            }
            // KARARLI sıralama: eşit satırlar bir önceki sıralamadaki yerini korur
            Siralama.MergeSort(_rows, Count, _buffer, new RowComparer(column, Descending));
        }

        readonly struct RowComparer : IComparer<PazarSatiri>
        {
            readonly PazarSutunu _column;
            readonly int _sign;

            // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
            public RowComparer(PazarSutunu column, bool descending)
            {
                _column = column;
                _sign = descending ? -1 : 1;
            }

            // Seçili sütuna göre iki satırı karşılaştırır, azalan sırada işareti çevirir
            public int Compare(PazarSatiri a, PazarSatiri b)
            {
                int c;
                switch (_column)
                {
                    case PazarSutunu.Price: c = a.BuyPrice.CompareTo(b.BuyPrice); break;
                    case PazarSutunu.Weight: c = a.Weight.CompareTo(b.Weight); break;
                    case PazarSutunu.Rarity: c = a.Rarity.CompareTo(b.Rarity); break;
                    case PazarSutunu.Stock: c = a.Stock.CompareTo(b.Stock); break;
                    case PazarSutunu.Held: c = a.Held.CompareTo(b.Held); break;
                    default: c = string.CompareOrdinal(a.Name, b.Name); break;
                }
                return c * _sign;
            }
        }
    }
}
