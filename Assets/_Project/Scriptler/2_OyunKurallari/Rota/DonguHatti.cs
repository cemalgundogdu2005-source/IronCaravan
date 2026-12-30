// ====================================================================================================
// NE YAPAR     : Kapalı demiryolu hattı: hangi istasyon nerede, tren hangi hatta.
// ALGORİTMA    : İkili arama ile hat bulma, O(log n).
// NASIL ÇALIŞIR: İstasyonların raydaki mesafeleri sıralı dizide durur. Mesafe hattın uzunluğunu aşınca başa sarar.
// NEREDE KULLANILIR: OyunYoneticisi (yanaşma, hava), Gosterge, HaritaEkrani, DunyaKurucu.
// ====================================================================================================
using System;

namespace IronCaravan.Simulation
{
    // Kapalı demiryolu hattı: istasyonlar ray boyunca sıralı. Hat i = istasyon i ile i+1 arası.
    // Grafa her hat için iki kenar girer: ileri (tam hız) ve geri vites (yavaş).
    public sealed class DonguHatti
    {
        readonly float[] _stations; // ray üzerindeki mesafeler, artan sırada
        public float Length { get; }
        public int StationCount => _stations.Length;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public DonguHatti(float[] stationDistances, float trackLength)
        {
            for (int i = 1; i < stationDistances.Length; i++)
                if (stationDistances[i] <= stationDistances[i - 1]) throw new ArgumentException("Stations must be in increasing order.");
            _stations = stationDistances;
            Length = trackLength;
        }

        // İstasyonun ray üzerindeki yeri (metre)
        public float StationDistance(int i) => _stations[i];

        // Kapalı hatta d'yi [0, Length) aralığına indirir
        public float Wrap(float d)
        {
            d %= Length;
            return d < 0f ? d + Length : d;
        }

        // İleri yönde a'dan b'ye mesafe
        public float ForwardDistance(int a, int b) => Wrap(_stations[b] - _stations[a]);

        // Bu mesafe hangi hatta? İkili arama O(log n)
        public int LineAt(float distance)
        {
            float d = Wrap(distance);
            if (d < _stations[0] || d >= _stations[_stations.Length - 1]) return _stations.Length - 1; // son istasyondan başa dönen hat
            // İKİLİ ARAMA: mesafe hangi iki istasyonun arasında?
            int lo = 0, hi = _stations.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (_stations[mid] <= d) lo = mid; else hi = mid;
            }
            return lo;
        }

        // En yakın istasyon ve ona olan (işaretsiz) mesafe
        public int NearestStation(float distance, out float gap)
        {
            float d = Wrap(distance);
            int best = 0;
            gap = float.MaxValue;
            for (int i = 0; i < _stations.Length; i++)
            {
                float diff = Math.Abs(_stations[i] - d);
                diff = Math.Min(diff, Length - diff);
                if (diff < gap) { gap = diff; best = i; }
            }
            return best;
        }

        // İleri yönde sıradaki istasyon ve kalan mesafe
        public int NextStationAhead(float distance, out float ahead)
        {
            int line = LineAt(distance);
            int next = (line + 1) % _stations.Length;
            ahead = Wrap(_stations[next] - Wrap(distance));
            return next;
        }

        // Her hat için iki kenar ekler: ileri (hızlı) ve geri vites (yavaş). Kestirmeler tek yönlü birer kenar olur.
        public IstasyonAgi BuildGraph(float maxSpeed, float reverseFactor, KestirmeYol[] shortcuts = null)
        {
            int n = _stations.Length;
            int shortcutCount = shortcuts == null ? 0 : shortcuts.Length;
            var edges = new AgKenari[n * 2 + shortcutCount];
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float len = ForwardDistance(i, j);
                edges[2 * i] = new AgKenari { From = i, To = j, Cost = len / maxSpeed, Line = i };
                edges[2 * i + 1] = new AgKenari { From = j, To = i, Cost = len / (maxSpeed * reverseFactor), Line = i };
            }
            // KESTİRMELER: hat numaraları raydan sonra gelir (n, n+1, ...)
            for (int k = 0; k < shortcutCount; k++)
            {
                var s = shortcuts[k];
                int gap = Math.Abs(s.From - s.To);
                if (gap < 2 || gap == n - 1) throw new ArgumentException("A shortcut must join two stations that are not neighbours.");
                edges[2 * n + k] = new AgKenari { From = s.From, To = s.To, Cost = s.Seconds, Line = n + k };
            }
            return new IstasyonAgi(n, edges, edges.Length);
        }
    }
}
