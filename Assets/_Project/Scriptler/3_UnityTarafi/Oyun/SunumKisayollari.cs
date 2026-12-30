// ====================================================================================================
// NE YAPAR     : Sunumda beklemeden göstermek için F1-F6 tuşları.
// ALGORİTMA    : Algoritma yok.
// NASIL ÇALIŞIR: Tuşa basılınca ilgili olayı hemen başlatır.
// NEREDE KULLANILIR: Sahnedeki Game nesnesi.
// ====================================================================================================
using UnityEngine;

namespace IronCaravan.Game
{
    // Sunum/test kısayolları. Hoca "haydut gelince ne oluyor göster" derse beklemeye gerek yok.
    public sealed class SunumKisayollari : MonoBehaviour
    {
        [SerializeField] OyunYoneticisi game;
        [SerializeField] bool enableCheats = true;

        // F tuşlarını dinler
        void Update()
        {
            if (!enableCheats || Time.timeScale <= 0f) return;
            if (Input.GetKeyDown(KeyCode.F1)) { game.Earn(1000); game.Telegraph.Push("[Hile] +1000 akçe"); }
            if (Input.GetKeyDown(KeyCode.F2)) game.Director.TriggerBandits(3);
            if (Input.GetKeyDown(KeyCode.F3)) game.Director.TriggerStormHere();
            if (Input.GetKeyDown(KeyCode.F4) && game.Train.DetachLast()) game.Telegraph.Push("[Hile] Son vagon koptu");
            if (Input.GetKeyDown(KeyCode.F5)) game.SpawnVip(game.CurrentOrNearestStation());
            if (Input.GetKeyDown(KeyCode.F6)) game.ForceDefeat();
        }
    }
}
