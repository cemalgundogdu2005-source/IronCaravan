// ====================================================================================================
// NE YAPAR     : Perondaki yolcu sırası ve trendeki koltuklar.
// ALGORİTMA    : Dairesel kuyruk + min-heap + boş yerler için yığın.
// NASIL ÇALIŞIR: Normal yolcu kuyrukta, vali heap'te bekler. Sabrı biten yolcu silinmez, iptal işareti alır ve sırası gelince atlanır.
// NEREDE KULLANILIR: OyunYoneticisi.BoardPassengers, PeronEkrani, IstasyonGorunumu.
// ====================================================================================================
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public struct Yolcu
    {
        public int Id;
        public int Origin;
        public int Destination;
        public int Fare;
        public float Patience; // saniye; bitince sıradan ayrılır
        public bool Vip;
    }

    // Peron sırası. Normal yolcular HalkaKuyruk'da (ilk gelen ilk biner), VIP'ler OncelikKuyrugu'te (vali sırayı atlar).
    // Sabrı biten yolcu sıradan silinmez (ortadan silmek O(n) olurdu): iptal bayrağı alır, Dequeue onu atlar.
    // Yolcular sabit bir slot dizisinde durur; boş slotlar yığında -> kurulumdan sonra sıfır GC.
    public sealed class PeronSirasi
    {
        readonly Yolcu[] _slots;
        readonly bool[] _cancelled;
        readonly DiziYigin<int> _free;
        readonly HalkaKuyruk<int> _line;
        readonly OncelikKuyrugu<int, int> _vip;

        public int Waiting { get; private set; }     // iptal edilmemiş normal yolcu
        public int VipWaiting => _vip.Count;
        public int Capacity => _slots.Length;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public PeronSirasi(int capacity)
        {
            _slots = new Yolcu[capacity];
            _cancelled = new bool[capacity];
            _free = new DiziYigin<int>(capacity);
            for (int i = capacity - 1; i >= 0; i--) _free.Push(i);
            _line = new HalkaKuyruk<int>(capacity);
            _vip = new OncelikKuyrugu<int, int>(capacity);
        }

        // O(1) amortize (VIP için O(log n)). Peron doluysa false.
        public bool Arrive(in Yolcu p)
        {
            if (!_free.TryPop(out int slot)) return false;
            _slots[slot] = p;
            _cancelled[slot] = false;
            // Vali öncelik kuyruğuna, normal yolcu sıranın sonuna girer
            if (p.Vip) _vip.Push(slot, 0); // hepsi aynı öncelik: aralarında geliş sırası
            else { _line.Enqueue(slot); Waiting++; }
            return true;
        }

        // Sabır azalır. O(n). Sırayı terk eden yolcu sayısını döndürür.
        public int Tick(float dt)
        {
            int left = 0;
            for (int i = 0; i < _line.Count; i++)
            {
                int slot = _line[i];
                if (_cancelled[slot]) continue;
                _slots[slot].Patience -= dt;
                if (_slots[slot].Patience <= 0f)
                {
                    // TEMBEL SİLME: ortadan silmek O(n) olurdu, o yüzden sadece işaretle
                    _cancelled[slot] = true; // sil değil: işaretle
                    Waiting--;
                    left++;
                }
            }
            // Baştaki iptalleri hemen temizle ki slotlar geri dönsün
            while (_line.TryPeek(out int head) && _cancelled[head]) _free.Push(_line.Dequeue());
            return left;
        }

        // Önce VIP'ler, sonra sıra. İptal edilenler atlanır.
        public bool TryBoard(out Yolcu p)
        {
            // 1. adım: bekleyen vali varsa önce o biner
            if (_vip.TryPop(out int vipSlot, out _))
            {
                p = _slots[vipSlot];
                _free.Push(vipSlot);
                return true;
            }
            // 2. adım: sıradaki ilk geçerli yolcu biner, iptal olanlar atlanır
            while (_line.TryDequeue(out int slot))
            {
                _free.Push(slot);
                if (_cancelled[slot]) continue; // atla
                Waiting--;
                p = _slots[slot];
                return true;
            }
            p = default;
            return false;
        }

        // Görsel/arayüz için sıradaki yolcuları sırayla kopyalar (iptaller hariç). O(n)
        public int CopyWaiting(Yolcu[] buffer)
        {
            int n = 0;
            for (int i = 0; i < _line.Count && n < buffer.Length; i++)
            {
                int slot = _line[i];
                if (!_cancelled[slot]) buffer[n++] = _slots[slot];
            }
            return n;
        }
    }

    // Trendeki yolcular. Sıra önemli değil: inen yolcu son elemanla yer değiştirip silinir (O(1)).
    public sealed class YolcuKabini
    {
        readonly Yolcu[] _seats;
        public int Count { get; private set; }
        public int Capacity { get; set; }
        public int FreeSeats => System.Math.Max(0, Capacity - Count);

        public YolcuKabini(int maxSeats) { _seats = new Yolcu[maxSeats]; }

        public Yolcu this[int i] => _seats[i];

        // Boş koltuk varsa yolcuyu oturtur
        public bool TryAdd(in Yolcu p)
        {
            if (Count >= Capacity || Count >= _seats.Length) return false;
            _seats[Count] = p;
            Count++;
            return true;
        }

        // station'da inenlerin ücret toplamını döndürür. O(n)
        public int Disembark(int station, out int count)
        {
            int fare = 0;
            count = 0;
            for (int i = Count - 1; i >= 0; i--)
            {
                if (_seats[i].Destination != station) continue;
                fare += _seats[i].Fare;
                count++;
                // İnen yolcunun yerine son yolcu oturur: kaydırma yok, O(1)
                Count--;
                _seats[i] = _seats[Count];
                _seats[Count] = default;
            }
            return fare;
        }

        // Yolcu vagonu kaybolunca fazlalar iner. İnen sayısı.
        public int TrimToCapacity()
        {
            int removed = 0;
            while (Count > Capacity) { _seats[--Count] = default; removed++; }
            return removed;
        }

        // Bu istasyonda inecek kaç yolcu var
        public int CountFor(int station)
        {
            int c = 0;
            for (int i = 0; i < Count; i++) if (_seats[i].Destination == station) c++;
            return c;
        }
    }
}
