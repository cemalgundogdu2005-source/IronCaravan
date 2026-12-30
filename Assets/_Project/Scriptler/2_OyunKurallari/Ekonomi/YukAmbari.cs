// ====================================================================================================
// NE YAPAR     : Trenin ambarı: hangi maldan kaç tane var.
// ALGORİTMA    : Insertion Sort (ekleme) + ikili arama (bulma, O(log n)).
// NASIL ÇALIŞIR: Liste her zaman mal numarasına göre sıralıdır. Yeni mal sona eklenir, Insertion Sort onu yerine kaydırır.
// NEREDE KULLANILIR: OyunYoneticisi (al/sat), Pazar ekranı, göstergedeki ambar bilgisi.
// ====================================================================================================
using System;
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public struct YukKalemi
    {
        public int Good;
        public int Quantity;
        public float UnitWeight;
        public int TotalPaid; // ortalama maliyet = TotalPaid / Quantity
    }

    // Trenin ambarı. Mal kimliğine göre sıralı tutulur: yeni mal sona eklenip Insertion Sort ile yerine kayar.
    // Liste zaten sıralı olduğu için bu O(n) (neredeyse sıralı veride insertion sort'un en iyi durumu).
    public sealed class YukAmbari
    {
        YukKalemi[] _items;
        public int Count { get; private set; }
        public float Capacity { get; set; }   // ton, yük vagonlarından gelir
        public float Weight { get; private set; }
        public float FreeWeight => Math.Max(0f, Capacity - Weight);

        public YukAmbari(int capacity = 16) { _items = new YukKalemi[capacity]; }

        public YukKalemi this[int i]
        {
            get
            {
                if (i < 0 || i >= Count) throw new ArgumentOutOfRangeException(nameof(i));
                return _items[i];
            }
        }

        // Ambarda bu maldan kaç tane var
        public int QuantityOf(int good)
        {
            int i = IndexOf(good);
            return i < 0 ? 0 : _items[i].Quantity;
        }

        // Kalan yere bu maldan en fazla kaç tane sığar
        public int MaxAddable(float unitWeight) => unitWeight <= 0f ? int.MaxValue : (int)Math.Floor(FreeWeight / unitWeight + 1e-4f);

        // Mal ekler. Aynı mal varsa miktarını artırır, yoksa yeni satır açar
        public bool TryAdd(int good, int quantity, float unitWeight, int paid)
        {
            if (quantity <= 0 || quantity > MaxAddable(unitWeight)) return false;
            int i = IndexOf(good);
            if (i >= 0)
            {
                _items[i].Quantity += quantity;
                _items[i].TotalPaid += paid;
            }
            else
            {
                if (Count == _items.Length) Array.Resize(ref _items, _items.Length * 2);
                // Yeni malı sona ekle, Insertion Sort onu doğru yere kaydırsın
                _items[Count] = new YukKalemi { Good = good, Quantity = quantity, UnitWeight = unitWeight, TotalPaid = paid };
                Count++;
                Siralama.InsertionSort(_items, Count, new ByGood()); // O(n): sadece son eleman kayar
            }
            Weight += quantity * unitWeight;
            return true;
        }

        // Ortalama maliyetle düşer. Kalmazsa satırı silip sırayı korur (kaydırma O(n)).
        public bool TryRemove(int good, int quantity)
        {
            int i = IndexOf(good);
            if (i < 0 || quantity <= 0 || _items[i].Quantity < quantity) return false;
            int paidShare = (int)((long)_items[i].TotalPaid * quantity / _items[i].Quantity);
            _items[i].Quantity -= quantity;
            _items[i].TotalPaid -= paidShare;
            Weight = Math.Max(0f, Weight - quantity * _items[i].UnitWeight);
            if (_items[i].Quantity == 0) RemoveAt(i);
            return true;
        }

        // Vagon kaybedilince kapasite düşer: fazla yük sondan atılır. Atılan ağırlığı döndürür.
        public float TrimToCapacity()
        {
            float lost = 0f;
            while (Weight > Capacity + 1e-3f && Count > 0)
            {
                int last = Count - 1;
                float excess = Weight - Capacity;
                int drop = Math.Min(_items[last].Quantity, (int)Math.Ceiling(excess / _items[last].UnitWeight - 1e-4f));
                lost += drop * _items[last].UnitWeight;
                TryRemove(_items[last].Good, Math.Max(1, drop));
            }
            return lost;
        }

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            Array.Clear(_items, 0, Count);
            Count = 0;
            Weight = 0f;
        }

        // Kimliğe göre sıralı: ikili arama O(log n)
        int IndexOf(int good)
        {
            int lo = 0, hi = Count - 1;
            while (lo <= hi)
            {
                // İKİLİ ARAMA: ortaya bak, her adımda aralığı yarıya indir
                int mid = (lo + hi) / 2;
                int g = _items[mid].Good;
                if (g == good) return mid;
                if (g < good) lo = mid + 1; else hi = mid - 1;
            }
            return -1;
        }

        // Satırı siler, arkadakileri bir sola kaydırır, O(n)
        void RemoveAt(int i)
        {
            Count--;
            if (i < Count) Array.Copy(_items, i + 1, _items, i, Count - i);
            _items[Count] = default;
        }

        readonly struct ByGood : IComparer<YukKalemi>
        {
            // Karşılaştırma kuralı: eksi sonuç a önce, artı sonuç b önce demek
            public int Compare(YukKalemi a, YukKalemi b) => a.Good.CompareTo(b.Good);
        }
    }
}
