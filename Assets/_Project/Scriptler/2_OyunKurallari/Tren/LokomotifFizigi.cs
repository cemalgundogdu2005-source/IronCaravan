// ====================================================================================================
// NE YAPAR     : Trenin hızı ve ray üzerindeki yeri.
// ALGORİTMA    : Adım adım fizik (Euler). Her adım O(1).
// NASIL ÇALIŞIR: Hız = hız + ivme x süre, konum = konum + hız x süre. Tren ağırlaştıkça ivme düşer.
// NEREDE KULLANILIR: TrenKontrol.
// ====================================================================================================
using System;

namespace IronCaravan.Simulation
{
    // Lokomotifin ayarları. Değerler ScriptableObject'ten (LokomotifTanimi) gelir.
    public struct LokomotifOzellikleri
    {
        public float MaxSpeed;           // m/s
        public float ReverseSpeedFactor; // geri vitesin MaxSpeed'e oranı (0..1)
        public float Acceleration;       // m/s^2, sadece lokomotif çekerken
        public float BrakeDeceleration;  // m/s^2
        public float Drag;               // sürtünme, 1/s (hızla orantılı yavaşlama)
        public float Mass;               // ton
    }

    // Raydaki hareketi tek boyutta (ray boyunca mesafe) hesaplar. Unity'den bağımsız -> test edilebilir.
    public sealed class LokomotifFizigi
    {
        public LokomotifOzellikleri Spec;
        public float Speed { get; private set; }
        public float Distance { get; private set; }

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public LokomotifFizigi(LokomotifOzellikleri spec, float startDistance = 0f)
        {
            Spec = spec;
            Distance = startDistance;
        }

        // throttle: -1 (geri) .. 1 (ileri). totalMass: lokomotif + bağlı vagonlar.
        // Ağır tren daha yavaş hızlanır: ivme = Acceleration * (lokomotif kütlesi / toplam kütle)
        // speedLimit: 0..1, MaxSpeed çarpanı (tuz fırtınasında düşer). Sınırın üstündeysek yumuşakça yavaşlar.
        public void Step(float dt, float throttle, bool brake, float totalMass, float speedLimit = 1f)
        {
            if (dt <= 0f) return;
            throttle = Math.Clamp(throttle, -1f, 1f);
            float massFactor = totalMass > Spec.Mass ? Spec.Mass / totalMass : 1f;

            // Hız = eski hız + gaz x ivme x ağırlık etkisi x süre
            float speed = Speed + throttle * Spec.Acceleration * massFactor * dt;
            speed -= speed * Spec.Drag * dt;

            if (brake)
            {
                float dv = Spec.BrakeDeceleration * dt;
                speed = Math.Abs(speed) <= dv ? 0f : speed - Math.Sign(speed) * dv;
            }

            float limit = Spec.MaxSpeed * Math.Clamp(speedLimit, 0.05f, 1f);
            float maxReverse = limit * Spec.ReverseSpeedFactor;
            float slowDown = Spec.BrakeDeceleration * 0.5f * dt;
            if (speed > limit) speed = Math.Max(limit, speed - slowDown);
            else if (speed < -maxReverse) speed = Math.Min(-maxReverse, speed + slowDown);

            Speed = speed;
            // Konum = eski konum + hız x süre
            Distance += Speed * dt;
        }

        // Çarpışma/kenetlenme sonrası hızı sıfırlamak ve konumu düzeltmek için
        public void Stop() => Speed = 0f;
        // Treni raydaki bir yere taşır
        public void SetDistance(float distance) => Distance = distance;

        // Zaman Pusulası geri sararken
        public void SetState(float distance, float speed)
        {
            Distance = distance;
            Speed = speed;
        }
    }
}
