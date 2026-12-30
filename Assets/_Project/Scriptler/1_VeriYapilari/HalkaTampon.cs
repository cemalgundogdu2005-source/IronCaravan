// ====================================================================================================
// NE YAPAR     : Sabit boyutlu halka tampon (deque): iki ucundan da eleman alınabilir.
// ALGORİTMA    : PushBack, TryPopBack ve TryPopFront O(1). Hiç büyümez.
// NASIL ÇALIŞIR: Dolunca en eski kaydın üstüne yazar. Geri sararken en yeni kaydı alır.
// NEREDE KULLANILIR: Zaman Pusulası (ZamanPusulasi): 50 kayıt/sn x 10 sn = 500 kayıt.
// ====================================================================================================
using System;

namespace IronCaravan.Collections
{
    // Sabit kapasiteli halka tampon (deque). Hiç büyümez -> kurulumdan sonra sıfır GC.
    // Kayıt: doluysa en eskinin üstüne yazar (kuyruk gibi). Geri sarma: en yeniyi alır (yığın gibi).
    // Oyunda: Zaman Pusulası (50 Hz x 10 sn = 500 kayıt).
    public sealed class HalkaTampon<T>
    {
        readonly T[] _items;
        int _start; // en eski
        int _end;   // bir sonraki yazılacak yer
        int _count;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public HalkaTampon(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            _items = new T[capacity];
        }

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsFull => _count == _items.Length;

        // 0 = en eski. O(1)
        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= _count) throw new ArgumentOutOfRangeException(nameof(index));
                return _items[(_start + index) % _items.Length];
            }
        }

        // O(1). Doluysa en eskiyi düşürür.
        public void PushBack(in T item)
        {
            // Yeni kaydı yaz; tampon doluysa bu, en eski kaydın üstüne yazmak demektir
            _items[_end] = item;
            _end = (_end + 1) % _items.Length;
            if (_count == _items.Length) _start = (_start + 1) % _items.Length; // en eskiyi düşür
            else _count++;
        }

        // O(1): en yeniyi al
        public bool TryPopBack(out T item)
        {
            if (_count == 0) { item = default; return false; }
            // Geri sarma: son yazılan yere bir adım geri dön
            _end = (_end - 1 + _items.Length) % _items.Length;
            item = _items[_end];
            _items[_end] = default;
            _count--;
            return true;
        }

        // O(1): en eskiyi al
        public bool TryPopFront(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _items[_start];
            _items[_start] = default;
            _start = (_start + 1) % _items.Length;
            _count--;
            return true;
        }

        // En yeni kayda çıkarmadan bakar
        public bool TryPeekBack(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _items[(_end - 1 + _items.Length) % _items.Length];
            return true;
        }

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            Array.Clear(_items, 0, _items.Length);
            _start = _end = _count = 0;
        }
    }
}
