// ====================================================================================================
// NE YAPAR     : Nesne havuzu: kullanılan nesneler silinmez, saklanıp tekrar kullanılır.
// ALGORİTMA    : DiziYigin üstüne kurulu. Get ve Release O(1).
// NASIL ÇALIŞIR: Release nesneyi yığına koyar, Get yığından alır. Yığın boşsa yeni nesne yaratılır.
// NEREDE KULLANILIR: Haydutlar (HaydutSistemi) ve trene yürüyen yolcular (IstasyonGorunumu).
// ====================================================================================================
using System;

namespace IronCaravan.Collections
{
    // Yığın tabanlı nesne havuzu. Instantiate/Destroy döngüsü yerine: Get = Pop, Release = Push. İkisi de O(1).
    // Son bırakılan ilk alınır (LIFO): bellekte/önbellekte hâlâ "sıcak" olan nesne tekrar kullanılır.
    // Oyunda: haydut atlıları.
    public sealed class NesneHavuzu<T> where T : class
    {
        readonly DiziYigin<T> _free;
        readonly Func<T> _create;
        readonly Action<T> _onGet;
        readonly Action<T> _onRelease;

        public int CreatedCount { get; private set; }
        public int FreeCount => _free.Count;
        public int ActiveCount => CreatedCount - _free.Count;

        // create: yeni nesne yapma yolu. prewarm: oyun başında hazır bekleyecek nesne sayısı
        public NesneHavuzu(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null, int prewarm = 0)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _onGet = onGet;
            _onRelease = onRelease;
            _free = new DiziYigin<T>(prewarm > 0 ? prewarm : 8);
            for (int i = 0; i < prewarm; i++)
            {
                var item = _create();
                CreatedCount++;
                _onRelease?.Invoke(item);
                _free.Push(item);
            }
        }

        // Havuzdan bir nesne al, O(1)
        public T Get()
        {
            // Yığında boşta nesne varsa onu ver, yoksa yeni yarat
            if (!_free.TryPop(out var item))
            {
                item = _create();
                CreatedCount++;
            }
            _onGet?.Invoke(item);
            return item;
        }

        // İşi biten nesneyi havuza geri koy, O(1)
        public void Release(T item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _onRelease?.Invoke(item);
            _free.Push(item);
        }
    }
}
