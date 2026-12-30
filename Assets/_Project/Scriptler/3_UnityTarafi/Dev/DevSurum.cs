// ====================================================================================================
// NE YAPAR     : Dev sürümünü açar: dev menüsü ve savaş modunu sahneye ekler.
// ALGORİTMA    : Algoritma yok.
// NASIL ÇALIŞIR: Sadece IRON_DEV ile alınan exe'de çalışır. Normal oyunda hiçbir şey eklemez.
// NEREDE KULLANILIR: Sahne açılınca kendiliğinden çalışır.
// ====================================================================================================
using IronCaravan.Game;
using IronCaravan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IronCaravan.Dev
{
    public static class DevSurum
    {
        // Dev exe'sinde açık, normal oyunda kapalı. Testler elle açabilir.
        public static bool Active { get; set; } =
#if IRON_DEV
            true;
#else
            false;
#endif

        // Oyun başlarken bir kez: her sahne açılışını dinle
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Sahne açılınca (yeniden başlatınca da) dev parçalarını ekler
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Active) return;
            var ui = Object.FindObjectOfType<ArayuzYoneticisi>();
            if (ui == null) return;
            var go = new GameObject("Dev");
            go.AddComponent<SavasModu>().Init(ui);
            go.AddComponent<DevKontrol>().Init(ui);
        }
    }
}
