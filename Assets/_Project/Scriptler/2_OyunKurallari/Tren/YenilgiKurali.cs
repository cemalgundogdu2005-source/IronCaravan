// ====================================================================================================
// NE YAPAR     : Kaybetme koşulu: tren uzun süre vagonsuz kalırsa oyun biter.
// ALGORİTMA    : Geri sayım, O(1).
// NASIL ÇALIŞIR: Vagon varsa ya da kopan vagon hâlâ rayda bekliyorsa süre sıfırlanır. İstasyonda süre durur.
// NEREDE KULLANILIR: OyunYoneticisi, Gosterge.
// ====================================================================================================
using System;

namespace IronCaravan.Simulation
{
    // Kervan vagonsuz kervan değildir: süre dolmadan vagon bulunmazsa oyun kaybedilir.
    public sealed class YenilgiKurali
    {
        readonly float _graceSeconds;
        float _timer;

        public bool Lost { get; private set; }
        public bool CountingDown => _timer > 0f && !Lost;
        public float TimeLeft => Math.Max(0f, _graceSeconds - _timer);

        // graceSeconds: vagonsuz kalınabilecek süre
        public YenilgiKurali(float graceSeconds) { _graceSeconds = graceSeconds; }

        // hasWagons: trene bağlı ya da rayda bekleyen vagon var mı. docked: istasyonda mı.
        // Oyun TAM BU ADIMDA kaybedildiyse true döner (bir kez).
        public bool Tick(float dt, bool hasWagons, bool docked)
        {
            if (Lost) return false;
            if (hasWagons) { _timer = 0f; return false; }
            // Atölyede vagon seçerken süre işlemesin
            if (docked) return false;

            _timer += dt;
            if (_timer < _graceSeconds) return false;
            Lost = true;
            return true;
        }

        // Sunumda yenilgi ekranını beklemeden göstermek için
        public bool ForceLoss()
        {
            if (Lost) return false;
            Lost = true;
            return true;
        }
    }
}
