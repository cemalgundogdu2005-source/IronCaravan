// ====================================================================================================
// NE YAPAR     : Bir istasyonun adı, raydaki yeri, fiyat çarpanları ve yolcu sıklığı.
// ALGORİTMA    : Algoritma yok, veri (ScriptableObject).
// NASIL ÇALIŞIR: Her istasyon ayrı bir asset dosyasıdır (Data/Station_...).
// NEREDE KULLANILIR: OyunAyarlari, OyunYoneticisi, DunyaKurucu.
// ====================================================================================================
using UnityEngine;

namespace IronCaravan.Data
{
    [CreateAssetMenu(menuName = "Iron Caravan/Station")]
    public sealed class IstasyonTanimi : ScriptableObject
    {
        [SerializeField] string displayName = "İstasyon";
        [SerializeField, TextArea] string description;

        [Header("Ray üzerindeki yeri (0..1, istasyonlar artan sırada)")]
        [SerializeField, Range(0f, 1f)] float trackPosition;

        [Header("Pazar: OyunAyarlari.goods sırasıyla fiyat çarpanları (1 = normal)")]
        [SerializeField] float[] priceMultipliers = { 1, 1, 1, 1, 1, 1, 1, 1 };
        [SerializeField, Min(1)] int baseStock = 40;

        [Header("Peron")]
        [SerializeField, Min(0f)] float passengersPerMinute = 6f;
        [SerializeField, Range(0f, 1f)] float vipChance = 0.08f;

        [Header("Özellikler")]
        [SerializeField] bool hasWorkshop;
        [SerializeField] bool hasCanyonWorks;

        [Header("Görsel")]
        [SerializeField] ModelAyarlari building = ModelAyarlari.Default(new Vector3(8f, 4f, 5f), new Color(0.62f, 0.45f, 0.3f));

        public string DisplayName => displayName;
        public string Description => description;
        public float TrackPosition => trackPosition;
        public float[] PriceMultipliers => priceMultipliers;
        public int BaseStock => baseStock;
        public float PassengersPerMinute => passengersPerMinute;
        public float VipChance => vipChance;
        public bool HasWorkshop => hasWorkshop;
        public bool HasCanyonWorks => hasCanyonWorks;
        public ModelAyarlari Building => building;
    }
}
