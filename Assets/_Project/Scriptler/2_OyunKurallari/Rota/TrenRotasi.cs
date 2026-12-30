// ====================================================================================================
// NE YAPAR     : Trenin gittiği yol: hangi mesafede ana rayda, hangi mesafede kestirmede.
// ALGORİTMA    : Halka tampon (son 8 sapma), sondan başa arama O(8).
// NASIL ÇALIŞIR: Trenin aldığı yol hep tek bir sayıdır. Her sapma "şu metrede kestirmeye gir, şu metrede ana raya dön" der.
//                Vagonlar aynı sayının gerisinde olduğu için lokomotifin geçtiği raydan sırayla geçer.
// NEREDE KULLANILIR: TrenKontrol.Evaluate (trenin yeri), OyunYoneticisi (makas), Gosterge.
// ====================================================================================================
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public sealed class TrenRotasi
    {
        // Bir sapma: trenin yolunun Start-End arası kestirmede geçer
        struct Sapma
        {
            public int Shortcut;     // kaçıncı kestirme
            public float Start;      // trenin yolunda kestirmeye giriş (m)
            public float End;        // trenin yolunda ana raya dönüş (m)
            public float MergeRing;  // ana rayda katıldığı yer (m)
        }

        readonly DonguHatti _line;
        readonly HalkaTampon<Sapma> _turns = new HalkaTampon<Sapma>(8);
        float _firstShift; // en eski sapmadan önceki yol ile ana ray arasındaki fark

        // Kurucu: ana hattı alır
        public TrenRotasi(DonguHatti line) { _line = line; }

        // Trenin yolundaki mesafe nereye düşüyor? shortcut = -1 ise ana ray. onTrack: o rayın başından metre.
        public void Locate(float distance, out int shortcut, out float onTrack)
        {
            shortcut = -1;
            // En yeni sapmadan geriye doğru bak
            for (int i = _turns.Count - 1; i >= 0; i--)
            {
                Sapma turn = _turns[i];
                if (distance >= turn.End)
                {
                    onTrack = turn.MergeRing + (distance - turn.End); // kestirme bitti, ana rayda
                    return;
                }
                if (distance >= turn.Start)
                {
                    shortcut = turn.Shortcut; // kestirmenin üstünde
                    onTrack = distance - turn.Start;
                    return;
                }
            }
            onTrack = distance + _firstShift;
        }

        // Bu mesafe bir kestirmenin üstünde mi?
        public bool OnShortcut(float distance)
        {
            Locate(distance, out int shortcut, out _);
            return shortcut >= 0;
        }

        // Ana raydaki yer. Kestirmedeyken katılacağı yeri verir.
        public float RingDistance(float distance)
        {
            Locate(distance, out int shortcut, out float onTrack);
            if (shortcut < 0) return onTrack;
            return _turns[LastTurnBefore(distance)].MergeRing;
        }

        // Kestirmedeyken ana raya kaç metre kaldı? Ana rayda 0.
        public float MetersToMerge(float distance)
        {
            if (!OnShortcut(distance)) return 0f;
            return _turns[LastTurnBefore(distance)].End - distance;
        }

        // Makas açık mı: seçilen kestirmeye daha girilmedi. Değilse -1.
        public int ArmedShortcut(float distance)
        {
            if (_turns.Count == 0) return -1;
            Sapma last = _turns[_turns.Count - 1];
            return distance < last.Start ? last.Shortcut : -1;
        }

        // Ana rayın switchRing noktasına kaç metre var? Kestirmedeyken önce onun sonuna kadar gidilir.
        public float MetersToSwitch(float distance, float switchRing) =>
            MetersToMerge(distance) + _line.Wrap(switchRing - RingDistance(distance));

        // Makası açar: tren switchRing noktasına gelince kestirmeye girer
        public void Arm(float distance, int shortcut, float switchRing, float length, float mergeRing)
        {
            if (_turns.IsFull) _firstShift = _turns[0].MergeRing - _turns[0].End; // en eskisi silinecek
            float start = distance + MetersToSwitch(distance, switchRing);
            _turns.PushBack(new Sapma { Shortcut = shortcut, Start = start, End = start + length, MergeRing = mergeRing });
        }

        // Makası kapatır: girilmemiş sapmayı siler
        public void Disarm(float distance)
        {
            if (ArmedShortcut(distance) >= 0) _turns.TryPopBack(out _);
        }

        // Bütün sapmaları siler (tren başka yere taşınınca)
        public void Clear()
        {
            _turns.Clear();
            _firstShift = 0f;
        }

        // Bu mesafeden önce başlayan son sapmanın sırası
        int LastTurnBefore(float distance)
        {
            int i = _turns.Count - 1;
            while (i > 0 && _turns[i].Start > distance) i--;
            return i;
        }
    }
}
