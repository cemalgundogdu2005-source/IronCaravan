// ====================================================================================================
// NE YAPAR     : Oyunun bütün ayar sayıları: para, hedef, haydut, fırtına, süreler.
// ALGORİTMA    : Algoritma yok, veri (ScriptableObject).
// NASIL ÇALIŞIR: Unity'de Assets/_Project/Data/GameConfig seçilir, sayılar Inspector'dan değişir.
// NEREDE KULLANILIR: OyunYoneticisi ve ona bağlı bütün sistemler.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Data
{
    // Oyunun bütün ayar sayıları tek yerde. Hoca "şunu değiştir" derse çoğu zaman burası.
    [CreateAssetMenu(menuName = "Iron Caravan/Game Config")]
    public sealed class OyunAyarlari : ScriptableObject
    {
        [Header("İçerik")]
        public MalTanimi[] goods;
        public IstasyonTanimi[] stations;

        [Header("Ekonomi")]
        [Min(0)] public int startMoney = 1200;
        [Min(1)] public int goalMoney = 12000;
        [Min(0)] public int fareBase = 30;
        [Min(0f)] public float farePerMeter = 0.12f;
        [Min(1f)] public float vipFareMultiplier = 3f;
        [Min(0)] public int engineUpgradeBaseCost = 1500;
        [Min(1f)] public float engineUpgradeCostGrowth = 1.8f;
        [Min(0f)] public float engineAccelerationPerLevel = 0.2f;
        [Min(0f)] public float engineSpeedPerLevel = 0.12f;
        [Min(1)] public int maxEngineLevel = 4;
        [Min(0)] public int canyonReward = 2000;

        [Header("Peron")]
        [Min(4)] public int platformCapacity = 32;
        public Vector2 passengerPatience = new Vector2(60f, 140f);

        [Header("Haydutlar")]
        public float firstBanditWave = 75f;
        public Vector2 banditInterval = new Vector2(70f, 110f);
        public Vector2Int banditsPerWave = new Vector2Int(2, 4);
        [Min(1f)] public float banditSpeed = 19f;
        [Min(0.5f)] public float banditCutSeconds = 2.5f;
        [Min(0)] public int banditBounty = 60;
        [Min(1f)] public float armoredRange = 22f;
        [Min(0.1f)] public float armoredFireInterval = 1.2f;
        [Range(0f, 1f)] public float armoredHitChance = 0.6f;
        public ModelAyarlari banditModel = ModelAyarlari.Default(new Vector3(0.9f, 2.2f, 1.6f), new Color(0.35f, 0.18f, 0.12f));

        [Header("Hava ve Konsorsiyum")]
        public Vector2 stormInterval = new Vector2(60f, 100f);
        public Vector2 stormDuration = new Vector2(30f, 45f);
        [Min(1f)] public float stormFactor = 2f;   // rota maliyeti çarpanı; tren hızı 1/çarpan
        public Vector2 priceShiftInterval = new Vector2(80f, 120f);
        public Vector2 priceShiftFactor = new Vector2(0.6f, 1.7f);

        [Header("Kestirme raylar (From ve To istasyon numarası)")]
        public KestirmeYol[] shortcuts =
        {
            new KestirmeYol(0, 3, 40),   // Demirkapı -> Kervansaray
            new KestirmeYol(1, 3, 30),   // Tuzla Ovası -> Kervansaray
            new KestirmeYol(3, 0, 40),   // Kervansaray -> Demirkapı
            new KestirmeYol(4, 2, 70),   // Bakır Vadisi -> Kanyon Şantiyesi
        };

        [Header("Zaman Pusulası")]
        [Min(1f)] public float compassSeconds = 10f;
        [Min(1f)] public float compassRechargeSeconds = 30f;

        [Header("Kopan vagonlar")]
        [Min(1f)] public float detachedLostSeconds = 20f;
        // Kaybetme koşulu: tren bu kadar saniye vagonsuz kalırsa oyun biter
        [Min(5f)] public float noWagonLoseSeconds = 60f;

        [Header("Görsel")]
        public ModelAyarlari passengerModel = ModelAyarlari.Default(new Vector3(0.6f, 1.7f, 0.6f), new Color(0.3f, 0.35f, 0.55f));
        public ModelAyarlari[] decorModels;   // rastgele saçılan: kaya, çalı
        public ModelAyarlari waterTowerModel = ModelAyarlari.Default(new Vector3(4f, 6f, 4f), new Color(0.5f, 0.32f, 0.2f));
        [Min(5f)] public float telegraphSpacing = 30f;
        public float telegraphLateral = -8f;   // rayın solu (peron sağda)
        public Material wireMaterial;
        public Material platformMaterial;
        public Material poleMaterial;      // telgraf direğinin ahşabı
        public Material smokeMaterial;
        [Min(0)] public int decorCount = 140;
        [Min(1)] public int seed = 1887;
    }
}
