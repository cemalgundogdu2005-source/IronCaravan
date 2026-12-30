// ====================================================================================================
// NE YAPAR     : Bir nesnenin 3D modeli, yönü ve ölçeği.
// ALGORİTMA    : Algoritma yok, veri.
// NASIL ÇALIŞIR: Prefab doluysa model, boşsa renkli kutu gösterilir.
// NEREDE KULLANILIR: ModelFabrikasi ve bütün tanım dosyaları.
// ====================================================================================================
using System;
using UnityEngine;

namespace IronCaravan.Data
{
    // Meshy modeli gelince sadece prefab atanır; yön/ölçek farkı buradan düzeltilir.
    // Prefab boşsa yer tutucu kutu çizilir (placeholderSize, placeholderColor).
    [Serializable]
    public struct ModelAyarlari
    {
        public GameObject prefab;
        public Vector3 rotationOffset;   // model yanlış yöne bakıyorsa (ör. 0, 90, 0)
        public float scale;
        public Vector3 positionOffset;   // tekerlekler raya otursun diye
        public Vector3 placeholderSize;
        public Color placeholderColor;

        public static ModelAyarlari Default(Vector3 size, Color color) => new ModelAyarlari
        {
            scale = 1f,
            placeholderSize = size,
            placeholderColor = color,
        };
    }
}
