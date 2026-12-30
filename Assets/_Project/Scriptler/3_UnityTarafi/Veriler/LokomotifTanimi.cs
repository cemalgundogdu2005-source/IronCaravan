// ====================================================================================================
// NE YAPAR     : Lokomotifin hız, ivme, fren ve ağırlık değerleri.
// ALGORİTMA    : Algoritma yok, veri (ScriptableObject).
// NASIL ÇALIŞIR: Data/Locomotive asset'inden okunur, LokomotifFizigi'ne verilir.
// NEREDE KULLANILIR: TrenKontrol, OyunYoneticisi.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Data
{
    // Lokomotifin tüm sayıları burada: kodu açmadan Inspector'dan değişir.
    [CreateAssetMenu(menuName = "Iron Caravan/Locomotive")]
    public sealed class LokomotifTanimi : ScriptableObject
    {
        [SerializeField] string displayName = "Lokomotif";

        [Header("Hareket")]
        [SerializeField, Min(0.1f)] float maxSpeedKmh = 60f;
        [SerializeField, Range(0f, 1f)] float reverseSpeedFactor = 0.35f;
        [SerializeField, Min(0.01f)] float acceleration = 3f;
        [SerializeField, Min(0.01f)] float brakeDeceleration = 8f;
        [SerializeField, Min(0f)] float drag = 0.05f;

        [Header("Gövde")]
        [SerializeField, Min(1f)] float mass = 40f;
        [SerializeField, Min(0.5f)] float length = 6f;

        [Header("Görsel")]
        [SerializeField] ModelAyarlari model = ModelAyarlari.Default(new Vector3(2.2f, 2.6f, 6f), new Color(0.15f, 0.15f, 0.17f));

        public string DisplayName => displayName;
        public float Length => length;
        public float Mass => mass;
        public ModelAyarlari Model => model;

        public LokomotifOzellikleri ToSpec() => new LokomotifOzellikleri
        {
            MaxSpeed = maxSpeedKmh / 3.6f,
            ReverseSpeedFactor = reverseSpeedFactor,
            Acceleration = acceleration,
            BrakeDeceleration = brakeDeceleration,
            Drag = drag,
            Mass = mass,
        };
    }
}
