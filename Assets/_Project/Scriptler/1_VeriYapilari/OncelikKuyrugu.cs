// ====================================================================================================
// NE YAPAR     : Öncelik kuyruğu (min-heap): en küçük öncelik her zaman en üsttedir.
// ALGORİTMA    : İkili heap. Push ve Pop O(log n), Peek O(1). İkinci sınıf decrease-key destekler.
// NASIL ÇALIŞIR: Ağaç bir dizide durur: i'nin çocukları 2i+1 ve 2i+2, ebeveyni (i-1)/2. Ekleneni yukarı (SiftUp), çıkarılanın yerine geleni aşağı (SiftDown) kaydırır.
// NEREDE KULLANILIR: Vali yolcular (PeronSirasi), zamanlı olaylar (OlayZamanlayici), Dijkstra (RotaBulucu).
// ====================================================================================================
using System;
using System.Collections.Generic;

namespace IronCaravan.Collections
{
    // İkili min-heap (öncelik kuyruğu). Push / Pop O(log n), Peek O(1).
    // Eşit öncelikte geliş sırası ikinci anahtardır (kararlı): önce gelen önce çıkar.
    // Oyunda: VIP yolcular, zamanlanmış dünya olayları (OlayZamanlayici).
    public sealed class OncelikKuyrugu<TItem, TPriority>
    {
        struct Entry
        {
            public TItem Item;
            public TPriority Priority;
            public long Order;
        }

        Entry[] _heap;
        int _count;
        long _nextOrder;
        readonly IComparer<TPriority> _comparer;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public OncelikKuyrugu(int capacity = 16, IComparer<TPriority> comparer = null)
        {
            _heap = new Entry[capacity < 1 ? 1 : capacity];
            _comparer = comparer ?? Comparer<TPriority>.Default;
        }

        public int Count => _count;

        // Eleman ekler, O(log n)
        public void Push(TItem item, TPriority priority)
        {
            if (_count == _heap.Length) Array.Resize(ref _heap, _heap.Length * 2);
            // Yeni elemanı en sona koy, sonra ebeveyninden küçük oldukça yukarı çıkar
            _heap[_count] = new Entry { Item = item, Priority = priority, Order = _nextOrder++ };
            _count++;
            SiftUp(_count - 1);
        }

        // En öncelikli (en küçük) elemanı çıkarır, O(log n)
        public TItem Pop()
        {
            if (_count == 0) throw new InvalidOperationException("Heap is empty.");
            TItem top = _heap[0].Item;
            // Kökü al, en sondaki elemanı köke taşı, sonra aşağı doğru yerine indir
            _count--;
            _heap[0] = _heap[_count];
            _heap[_count] = default;
            if (_count > 0) SiftDown(0);
            return top;
        }

        // Boşsa hata vermez, false döner; doluysa elemanı çıkarıp verir
        public bool TryPop(out TItem item, out TPriority priority)
        {
            if (_count == 0) { item = default; priority = default; return false; }
            priority = _heap[0].Priority;
            item = Pop();
            return true;
        }

        // Sıradaki elemana çıkarmadan bakar; boşsa false döner
        public bool TryPeek(out TItem item, out TPriority priority)
        {
            if (_count == 0) { item = default; priority = default; return false; }
            item = _heap[0].Item;
            priority = _heap[0].Priority;
            return true;
        }

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            Array.Clear(_heap, 0, _count);
            _count = 0;
        }

        // Dizideki iki elemanın yerini değiştirir
        void Swap(int a, int b)
        {
            Entry temp = _heap[a];
            _heap[a] = _heap[b];
            _heap[b] = temp;
        }

        // a, b'den önce mi çıkmalı?
        bool Less(int a, int b)
        {
            int c = _comparer.Compare(_heap[a].Priority, _heap[b].Priority);
            // Öncelik küçükse önce o; eşitse önce gelen önce (Order geliş sırasıdır)
            return c < 0 || (c == 0 && _heap[a].Order < _heap[b].Order);
        }

        // Yukarı taşı: ebeveyninden öncelikli oldukça onunla yer değiştir
        void SiftUp(int i)
        {
            while (i > 0)
            {
                // Ebeveynin dizideki yeri: (i - 1) / 2
                int parent = (i - 1) / 2;
                if (!Less(i, parent)) break;
                Swap(i, parent);
                i = parent;
            }
        }

        // Aşağı indir: çocuklarından biri daha öncelikliyse onunla yer değiştir
        void SiftDown(int i)
        {
            while (true)
            {
                // Çocukların yeri: 2i+1 ve 2i+2. En küçük olanla yer değiştir
                int left = 2 * i + 1;
                int right = 2 * i + 2;
                int min = i;
                if (left < _count && Less(left, min)) min = left;
                if (right < _count && Less(right, min)) min = right;
                if (min == i) return;
                Swap(i, min);
                i = min;
            }
        }
    }

    // Tamsayı kimlikli (0..capacity-1) min-heap, decrease-key destekli. Dijkstra için.
    // Konum dizisi sayesinde TryUpdatePriority O(log n), Contains O(1). Sıfır GC.
    public sealed class IndeksliOncelikKuyrugu
    {
        readonly int[] _heap;      // heap konumu -> id
        readonly int[] _position;  // id -> heap konumu (-1 = yok)
        readonly float[] _priority;
        int _count;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public IndeksliOncelikKuyrugu(int capacity)
        {
            _heap = new int[capacity];
            _position = new int[capacity];
            _priority = new float[capacity];
            for (int i = 0; i < capacity; i++) _position[i] = -1;
        }

        public int Count => _count;
        // Bu numara şu an heap'te mi? O(1)
        public bool Contains(int id) => _position[id] >= 0;

        // Eleman ekler, O(log n)
        public void Push(int id, float priority)
        {
            if (_position[id] >= 0) throw new InvalidOperationException("Id already in heap.");
            _heap[_count] = id;
            _position[id] = _count;
            _priority[id] = priority;
            _count++;
            SiftUp(_count - 1);
        }

        // En öncelikli (en küçük) elemanı çıkarır, O(log n)
        public int Pop()
        {
            if (_count == 0) throw new InvalidOperationException("Heap is empty.");
            int top = _heap[0];
            _position[top] = -1;
            _count--;
            if (_count > 0)
            {
                _heap[0] = _heap[_count];
                _position[_heap[0]] = 0;
                SiftDown(0);
            }
            return top;
        }

        // Sadece düşürür (decrease-key). Id heap'te yoksa false.
        public bool TryUpdatePriority(int id, float priority)
        {
            int pos = _position[id];
            if (pos < 0) return false;
            // DECREASE-KEY: daha kısa yol bulundu, önceliği düşür ve yukarı taşı
            if (priority < _priority[id])
            {
                _priority[id] = priority;
                SiftUp(pos);
            }
            return true;
        }

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            for (int i = 0; i < _count; i++) _position[_heap[i]] = -1;
            _count = 0;
        }

        // İki elemanın yerini değiştirir ve konum dizisini günceller
        void Swap(int a, int b)
        {
            int temp = _heap[a];
            _heap[a] = _heap[b];
            _heap[b] = temp;
            _position[_heap[a]] = a;
            _position[_heap[b]] = b;
        }

        // Yukarı taşı: ebeveyninden öncelikli oldukça onunla yer değiştir
        void SiftUp(int i)
        {
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (_priority[_heap[i]] >= _priority[_heap[parent]]) break;
                Swap(i, parent);
                i = parent;
            }
        }

        // Aşağı indir: çocuklarından biri daha öncelikliyse onunla yer değiştir
        void SiftDown(int i)
        {
            while (true)
            {
                int left = 2 * i + 1;
                int right = 2 * i + 2;
                int min = i;
                if (left < _count && _priority[_heap[left]] < _priority[_heap[min]]) min = left;
                if (right < _count && _priority[_heap[right]] < _priority[_heap[min]]) min = right;
                if (min == i) return;
                Swap(i, min);
                i = min;
            }
        }
    }
}
