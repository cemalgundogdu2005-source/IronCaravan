// ====================================================================================================
// NE YAPAR     : Zamanı gelen dünya olaylarını sırayla verir. Telgraf mesaj sırası da bu dosyada.
// ALGORİTMA    : Min-heap (olaylar) + kuyruk (mesajlar). Ekleme ve çıkarma O(log n).
// NASIL ÇALIŞIR: Olaylar çalışacağı zamana göre heap'te bekler. Her karede sadece en üstteki olaya bakılır.
// NEREDE KULLANILIR: OlayYoneticisi (fırtına, haydut, fiyat, vali), Gosterge (telgraf).
// ====================================================================================================
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum OlayTuru
    {
        StormStart,   // A = hat
        StormEnd,     // A = hat
        BanditWave,   // A = atlı sayısı
        PriceShift,   // A = istasyon, B = mal, Value = çarpan
        PriceReset,   // A = istasyon, B = mal
        VipArrival,   // A = istasyon
        Story,        // A = hikâye satırı
    }

    public struct OyunOlayi
    {
        public OlayTuru Kind;
        public int A;
        public int B;
        public float Value;
    }

    // Zamanlanmış dünya olayları: zamana göre min-heap. En yakın olay her zaman kökte -> Peek O(1).
    // Eşit zamanda önce planlanan önce çalışır (heap'in ikinci anahtarı).
    public sealed class OlayZamanlayici
    {
        readonly OncelikKuyrugu<OyunOlayi, float> _heap = new OncelikKuyrugu<OyunOlayi, float>(32);

        public float Now { get; private set; }
        public int Count => _heap.Count;

        // Olayı belirli bir saniyeye planlar
        public void ScheduleAt(in OyunOlayi e, float time) => _heap.Push(e, time);   // O(log n)
        // Olayı şu andan delay saniye sonraya planlar
        public void ScheduleIn(in OyunOlayi e, float delay) => _heap.Push(e, Now + delay);

        // Oyun saatini ilerletir
        public void Advance(float dt) => Now += dt;

        // Zamanı gelmiş bir olay varsa çıkarır. Bir karede birden çok olay olabilir: while ile çağır.
        public bool TryPopDue(out OyunOlayi e)
        {
            // En yakın olayın zamanı geldi mi? Gelmediyse diğerlerine bakmaya gerek yok
            if (_heap.TryPeek(out e, out float time) && time <= Now)
            {
                _heap.Pop();
                return true;
            }
            e = default;
            return false;
        }

        // En yakın olaya çıkarmadan bakar
        public bool TryPeekNext(out OyunOlayi e, out float time) => _heap.TryPeek(out e, out time);
    }

    // Telgraf: mesajlar sırayla, tek tek gösterilir (FIFO).
    public sealed class TelgrafAkisi
    {
        readonly HalkaKuyruk<string> _pending = new HalkaKuyruk<string>(16);
        float _timer;

        public float DisplaySeconds = 5f;
        public string Current { get; private set; }
        public int Pending => _pending.Count;

        // Yeni mesajı telgraf sırasına ekler
        public void Push(string message)
        {
            if (!string.IsNullOrEmpty(message)) _pending.Enqueue(message);
        }

        // Ekrandaki mesaj değiştiyse true (arayüz sadece o zaman yeniden yazar)
        public bool Tick(float dt)
        {
            bool changed = false;
            if (Current != null)
            {
                _timer -= dt;
                // Sırada bekleyen varsa biraz daha hızlı geç
                if (_timer <= 0f || (_pending.Count > 2 && _timer < DisplaySeconds * 0.5f))
                {
                    Current = null;
                    changed = true;
                }
            }
            if (Current == null && _pending.TryDequeue(out var next))
            {
                Current = next;
                _timer = DisplaySeconds;
                changed = true;
            }
            return changed;
        }
    }
}
