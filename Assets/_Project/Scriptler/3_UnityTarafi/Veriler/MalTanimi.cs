// ====================================================================================================
// NE YAPAR     : Bir malın adı, fiyatı, ağırlığı ve nadirliği.
// ALGORİTMA    : Algoritma yok, veri (ScriptableObject).
// NASIL ÇALIŞIR: Her mal ayrı bir asset dosyasıdır (Data/Good_...).
// NEREDE KULLANILIR: OyunAyarlari, OyunYoneticisi.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Data
{
    [CreateAssetMenu(menuName = "Iron Caravan/Good")]
    public sealed class MalTanimi : ScriptableObject
    {
        [SerializeField] string displayName = "Mal";
        [SerializeField, Min(1)] int basePrice = 20;
        [SerializeField, Min(0.05f)] float weight = 1f;
        [SerializeField, Range(1, 4)] int rarity = 1;

        public MalBilgisi ToInfo() => new MalBilgisi { Name = displayName, BasePrice = basePrice, Weight = weight, Rarity = rarity };
    }
}
