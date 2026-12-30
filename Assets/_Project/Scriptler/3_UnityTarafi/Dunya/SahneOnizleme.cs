// ====================================================================================================
// NE YAPAR     : Play'e basmadan sahnede tren, istasyon ve direkleri gösteren önizlemeyi Play'de kaldırır.
// ALGORİTMA    : Algoritma yok.
// NASIL ÇALIŞIR: Play başlayınca kendini siler, gerçek dünyayı DunyaKurucu kurar. EditorOnly etiketi exe'ye girmesini önler.
// NEREDE KULLANILIR: World sahnesindeki "Onizleme" nesnesi (SahneHazirlayici ekler).
// ====================================================================================================
using UnityEngine;

namespace IronCaravan.World
{
    [DefaultExecutionOrder(-1000)]
    public sealed class SahneOnizleme : MonoBehaviour
    {
        // Gerçek dünya kurulmadan önce önizlemeyi kaldırır
        void Awake()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
