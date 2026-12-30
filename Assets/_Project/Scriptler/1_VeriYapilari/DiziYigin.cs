// ====================================================================================================
// NE YAPAR     : Yığın (stack): son giren ilk çıkar (LIFO).
// ALGORİTMA    : Dizi tabanlı yığın. Push, Pop ve Peek O(1); dolunca dizi 2 katına çıkar.
// NASIL ÇALIŞIR: Eleman dizinin sonuna yazılır, yine sondan alınır. _count hem eleman sayısı hem de bir sonraki boş yerdir.
// NEREDE KULLANILIR: Kanyonda Ctrl+Z / Ctrl+Y (GeriAlGecmisi), menüde Geri (EkranYigini), haydut havuzu (NesneHavuzu), perondaki boş yer listesi (PeronSirasi).
// ====================================================================================================
using System;

namespace IronCaravan.Collections
{
    // Dizi tabanlı yığın (LIFO). Push / Pop amortize O(1), dolunca kapasite 2 katına çıkar.
    // Kullanıldığı yerler: GeriAlGecmisi (undo/redo), EkranYigini, NesneHavuzu.
    public sealed class DiziYigin<T>
    {
        T[] _items;
        int _count;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public DiziYigin(int capacity = 8)
        {
            _items = new T[capacity < 1 ? 1 : capacity];
        }

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsEmpty => _count == 0;

        // O(1) amortize
        public void Push(T item)
        {
            // Yer kalmadıysa önce diziyi 2 katına çıkar
            if (_count == _items.Length) Grow();
            _items[_count] = item;
            _count++;
        }

        // O(1)
        public T Pop()
        {
            if (_count == 0) throw new InvalidOperationException("Stack is empty.");
            // Son giren ilk çıkar: sayacı bir azalt ve o elemanı ver
            _count--;
            T item = _items[_count];
            _items[_count] = default; // referansı bırak, GC tutmasın
            return item;
        }

        // Boşsa hata vermez, false döner; doluysa elemanı çıkarıp verir
        public bool TryPop(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = Pop();
            return true;
        }

        // Sıradaki elemana çıkarmadan bakar; boşsa hata verir
        public T Peek()
        {
            if (_count == 0) throw new InvalidOperationException("Stack is empty.");
            return _items[_count - 1];
        }

        // Sıradaki elemana çıkarmadan bakar; boşsa false döner
        public bool TryPeek(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _items[_count - 1];
            return true;
        }

        // 0 = en üstteki eleman. O(1)
        public T PeekAt(int depthFromTop)
        {
            if (depthFromTop < 0 || depthFromTop >= _count) throw new ArgumentOutOfRangeException(nameof(depthFromTop));
            return _items[_count - 1 - depthFromTop];
        }

        // O(n): referansları temizler
        public void Clear()
        {
            Array.Clear(_items, 0, _count);
            _count = 0;
        }

        // İki kat büyük dizi açıp elemanları taşır, O(n). Seyrek olduğu için ortalama maliyet O(1) kalır
        void Grow()
        {
            var bigger = new T[_items.Length * 2];
            Array.Copy(_items, bigger, _count);
            _items = bigger;
        }
    }
}
