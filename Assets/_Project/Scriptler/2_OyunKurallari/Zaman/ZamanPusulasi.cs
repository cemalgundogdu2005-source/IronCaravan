// ====================================================================================================
// NE YAPAR     : Son 10 saniyeyi geri saran kayıt sistemi.
// ALGORİTMA    : Halka tampon (deque). Kayıt ve geri sarma O(1).
// NASIL ÇALIŞIR: Saniyede 50 kez konum ve hız kaydedilir. Geri sararken en yeni kayıttan geriye gidilir, vagon kopması gibi olaylar da tersine çevrilir.
// NEREDE KULLANILIR: ZamanPusulasiKontrol, Gosterge.
// ====================================================================================================
using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public struct HareketKaydi
    {
        public float Time;
        public float Distance;
        public float Speed;
    }

    public enum ZincirOlayTuru { Detached, Recoupled, Lost }

    // Zincirde olan bir değişiklik. Geri sarınca tersine çevrilir (Command desenine benzer).
    public struct ZincirOlayi
    {
        public float Time;
        public ZincirOlayTuru Kind;
        public int CarCountBefore;                     // Recoupled: bağlanmadan önceki araç sayısı
        public CiftBagliListe<VagonDurumu> Part;      // Detached / Lost: o parça
    }

    // Zaman Pusulası: son N saniyeyi geri sarar.
    // Kayıt en eskinin üstüne yazar (kuyruk gibi), geri sarma en yeniyi alır (yığın gibi) -> deque = HalkaTampon.
    // 50 Hz x 10 sn = 500 kayıt, struct, hiç büyümez -> sıfır GC.
    public sealed class ZamanPusulasi
    {
        readonly HalkaTampon<HareketKaydi> _motion;
        readonly HalkaTampon<ZincirOlayi> _events;

        public float Charge { get; private set; } = 1f;    // 0..1
        public float RechargePerSecond = 1f / 30f;           // dolması 30 sn
        public float DrainPerSecond;                         // dolu şarj = tam geri sarma

        public int Recorded => _motion.Count;
        public int Capacity => _motion.Capacity;
        public bool CanRewind => _motion.Count > 1 && Charge > 0f;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public ZamanPusulasi(int hz = 50, float seconds = 10f, int eventCapacity = 32)
        {
            _motion = new HalkaTampon<HareketKaydi>(Math.Max(2, (int)(hz * seconds)));
            _events = new HalkaTampon<ZincirOlayi>(eventCapacity);
            DrainPerSecond = 1f / seconds;
        }

        // Trenin o anki yerini ve hızını kaydeder
        public void Record(in HareketKaydi s) => _motion.PushBack(s);          // O(1)
        // Vagon kopması, bağlanması ya da kaybolmasını kaydeder
        public void RecordEvent(in ZincirOlayi e) => _events.PushBack(e);         // O(1)

        // Bir adım geri: en yeni kaydı çıkarır. O(1)
        public bool TryRewindStep(float dt, out HareketKaydi s)
        {
            if (!CanRewind) { s = default; return false; }
            Charge = Math.Max(0f, Charge - DrainPerSecond * dt);
            // En yeni kaydı al: geriye doğru bir adım
            _motion.TryPopBack(out s);
            return true;
        }

        // Geri sarılan andan SONRA olmuş zincir olaylarını en yeniden başlayarak verir.
        public bool TryPopEventAfter(float time, out ZincirOlayi e)
        {
            if (_events.TryPeekBack(out e) && e.Time > time) { _events.TryPopBack(out e); return true; }
            e = default;
            return false;
        }

        // Kullanılmadığı sürece pusulanın şarjı dolar
        public void Recharge(float dt) => Charge = Math.Min(1f, Charge + RechargePerSecond * dt);

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            _motion.Clear();
            _events.Clear();
        }
    }
}
