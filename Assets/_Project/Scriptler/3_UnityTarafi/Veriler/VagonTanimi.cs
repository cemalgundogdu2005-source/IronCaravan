// ====================================================================================================
// NE YAPAR     : Bir vagon türünün ağırlığı, kapasitesi, fiyatı ve modeli.
// ALGORİTMA    : Algoritma yok, veri (ScriptableObject).
// NASIL ÇALIŞIR: Aynı tanımı bütün aynı tür vagonlar paylaşır (Data/Wagon_...).
// NEREDE KULLANILIR: TrenKontrol, AtolyeEkrani.
// ====================================================================================================
using UnityEngine;

namespace IronCaravan.Data
{
    public enum VagonTuru { Cargo, Yolcu, Armored }

    // Bir vagon tanımı yüzlerce vagon örneğince paylaşılır; bellek bir kez harcanır.
    // Dikkat: Play Mode'da buraya yazılan değer kalıcı olur. Çalışma anı durumu VagonDurumu'te.
    [CreateAssetMenu(menuName = "Iron Caravan/Wagon")]
    public sealed class VagonTanimi : ScriptableObject
    {
        [SerializeField] string displayName = "Vagon";
        [SerializeField] VagonTuru kind;
        [SerializeField, Min(1f)] float mass = 12f;
        [SerializeField, Min(0.5f)] float length = 5f;
        // Türüne göre anlamı: Yük = ton, Yolcu = koltuk, Zırhlı = nişancı sayısı
        [SerializeField, Min(0)] int capacity = 20;
        [SerializeField, Min(0)] int price = 600;
        [SerializeField] ModelAyarlari model = ModelAyarlari.Default(new Vector3(2f, 2.2f, 5f), new Color(0.45f, 0.3f, 0.2f));

        public string DisplayName => displayName;
        public VagonTuru Kind => kind;
        public float Mass => mass;
        public float Length => length;
        public int Capacity => capacity;
        public int Price => price;
        public ModelAyarlari Model => model;
    }
}
