// ====================================================================================================
// NE YAPAR     : Bir istasyonun çıkışından başka bir istasyonun girişine giden ücretli kestirme ray.
// ALGORİTMA    : Algoritma yok, veri. Grafa fazladan bir kenar olarak girer, seçimi Dijkstra yapar.
// NASIL ÇALIŞIR: Tek yönlüdür: From istasyonundan sonra ana raydan ayrılır, To istasyonundan önce geri katılır.
// NEREDE KULLANILIR: OyunAyarlari (liste), DonguHatti.BuildGraph, KestirmeRaylari, OyunYoneticisi, HaritaEkrani.
// ====================================================================================================
using System;

namespace IronCaravan.Simulation
{
    [Serializable]
    public struct KestirmeYol
    {
        public int From;       // çıkılan istasyonun numarası
        public int To;         // varılan istasyonun numarası
        public int Fee;        // geçiş ücreti (akçe)

        [NonSerialized] public float Seconds; // tam hızla süre: oyun başında rayın gerçek uzunluğundan hesaplanır

        // Kurucu: iki uç, ücret ve süre
        public KestirmeYol(int from, int to, int fee, float seconds = 0f)
        {
            From = from;
            To = to;
            Fee = fee;
            Seconds = seconds;
        }
    }
}
