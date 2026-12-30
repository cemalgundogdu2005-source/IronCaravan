// ====================================================================================================
// NE YAPAR     : Kestirme rayları oyun başında döşer.
// ALGORİTMA    : Bezier eğrisi.
// NASIL ÇALIŞIR: Eğri, istasyonun çıkışında ana rayın yönünde başlar, öbür istasyonun girişinde yine rayın yönünde biter.
//                Böylece tren makasta savrulmadan kestirmeye girer ve çıkar.
// NEREDE KULLANILIR: OyunYoneticisi.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Track
{
    public static class KestirmeRaylari
    {
        public const float SwitchOffset = 26f; // makas istasyondan kaç metre sonra (ve önce)
        const int CurvePoints = 96; // sık nokta: makasta kırıklık olmaz

        // Her kestirme için ana rayın bir kopyasını alıp şeklini değiştirir
        public static RayYolu[] Build(RayYolu main, DonguHatti line, KestirmeYol[] ways)
        {
            var tracks = new RayYolu[ways.Length];
            for (int k = 0; k < ways.Length; k++)
            {
                main.Evaluate(line.StationDistance(ways[k].From) + SwitchOffset, out var start, out var startDir);
                main.Evaluate(line.StationDistance(ways[k].To) - SwitchOffset, out var end, out var endDir);
                RayYolu track = Object.Instantiate(main, main.transform.parent);
                track.name = $"Kestirme {ways[k].From}-{ways[k].To}";
                track.SetControlPoints(Curve(main.transform, start, startDir, end, endDir), false);
                track.Bake();
                tracks[k] = track;
            }
            return tracks;
        }

        // Bezier eğrisi: iki uç ve iki yön noktası
        static Vector3[] Curve(Transform space, Vector3 start, Vector3 startDir, Vector3 end, Vector3 endDir)
        {
            float pull = Vector3.Distance(start, end) * 0.3f; // yön noktaları ne kadar uzakta
            Vector3 a = start + startDir * pull;
            Vector3 b = end - endDir * pull;
            var points = new Vector3[CurvePoints];
            for (int i = 0; i < CurvePoints; i++)
            {
                float t = i / (CurvePoints - 1f);
                float u = 1f - t;
                Vector3 p = u * u * u * start + 3f * u * u * t * a + 3f * u * t * t * b + t * t * t * end + Vector3.down * 0.015f; // ana rayla titreşmesin diye 1,5 cm alçak
                points[i] = space.InverseTransformPoint(p);
            }
            return points;
        }
    }
}
