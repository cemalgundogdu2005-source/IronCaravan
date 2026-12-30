// ====================================================================================================
// NE YAPAR     : Kuyruk (queue): ilk giren ilk çıkar (FIFO).
// ALGORİTMA    : Dairesel tampon. Enqueue ve Dequeue O(1); dolunca 2 katına çıkar.
// NASIL ÇALIŞIR: _head sıranın başını, _tail yazılacak yeri gösterir. İndeks dizinin sonuna gelince % işlemi ile başa döner, hiçbir eleman kaydırılmaz.
// NEREDE KULLANILIR: Peron sırası (PeronSirasi), telgraf mesajları (TelgrafAkisi), haydut dalgaları (HaydutSistemi), BFS (RotaBulucu.Hops).
// ====================================================================================================
using System;

namespace IronCaravan.Collections
{
    // Dairesel tampon kuyruk (FIFO). Dizi + head/tail indeksi; indeksler % ile başa sarar.
    // Enqueue amortize O(1) (dolunca 2x büyür), Dequeue O(1), kaydırma yok.
    // Kullanıldığı yerler: peron sırası, telgraf, haydut dalgaları, BFS.
    public sealed class HalkaKuyruk<T>
    {
        T[] _buffer;
        int _head;  // ilk elemanın indeksi
        int _tail;  // bir sonraki yazılacak yer
        int _count;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public HalkaKuyruk(int capacity = 8)
        {
            _buffer = new T[capacity < 1 ? 1 : capacity];
        }

        public int Count => _count;
        public int Capacity => _buffer.Length;
        public bool IsEmpty => _count == 0;

        // 0 = sıranın başı. O(1)
        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= _count) throw new ArgumentOutOfRangeException(nameof(index));
                return _buffer[(_head + index) % _buffer.Length];
            }
        }

        // Sıranın sonuna ekler, O(1)
        public void Enqueue(T item)
        {
            // Dolduysa büyüt, sonra kuyruğun sonuna yaz
            if (_count == _buffer.Length) Grow(); // 2x
            _buffer[_tail] = item;
            _tail = (_tail + 1) % _buffer.Length; // sar
            _count++;
        }

        // Sıranın başındakini çıkarıp verir, O(1)
        public T Dequeue()
        {
            if (_count == 0) throw new InvalidOperationException("Queue is empty.");
            // İlk giren ilk çıkar: baştakini ver, baş indeksini bir ilerlet
            T item = _buffer[_head];
            _buffer[_head] = default; // referansı bırak
            _head = (_head + 1) % _buffer.Length;
            _count--;
            return item;
        }

        // Dequeue'nun güvenli hâli: kuyruk boşsa hata yerine false döner
        public bool TryDequeue(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = Dequeue();
            return true;
        }

        // Sıradaki elemana çıkarmadan bakar; boşsa hata verir
        public T Peek()
        {
            if (_count == 0) throw new InvalidOperationException("Queue is empty.");
            return _buffer[_head];
        }

        // Sıradaki elemana çıkarmadan bakar; boşsa false döner
        public bool TryPeek(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _buffer[_head];
            return true;
        }

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            // Sarmış olabilir: iki parça halinde temizle
            if (_count > 0)
            {
                if (_head < _tail) Array.Clear(_buffer, _head, _count);
                else
                {
                    Array.Clear(_buffer, _head, _buffer.Length - _head);
                    Array.Clear(_buffer, 0, _tail);
                }
            }
            _head = _tail = _count = 0;
        }

        // O(n): sırayı bozmadan yeni diziye baştan diz
        void Grow()
        {
            var bigger = new T[_buffer.Length * 2];
            if (_head < _tail) Array.Copy(_buffer, _head, bigger, 0, _count);
            else
            {
                // Kuyruk dizinin sonundan başına sarmış: önce sondaki parçayı, sonra baştaki parçayı kopyala
                int firstPart = _buffer.Length - _head;
                Array.Copy(_buffer, _head, bigger, 0, firstPart);
                Array.Copy(_buffer, 0, bigger, firstPart, _tail);
            }
            _buffer = bigger;
            _head = 0;
            _tail = _count;
        }
    }
}
