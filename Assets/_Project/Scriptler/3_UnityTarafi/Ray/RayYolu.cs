// ====================================================================================================
// NE YAPAR     : Rayın şekli ve ray üzerindeki bir mesafenin dünyadaki yeri.
// ALGORİTMA    : Catmull-Rom eğrisi + ikili arama O(log n).
// NASIL ÇALIŞIR: Eğri baştan örneklenip uzunluk tablosu çıkarılır. Verilen mesafe tabloda ikili arama ile bulunur.
// NEREDE KULLANILIR: TrenGorunumu, Haydut, DunyaKurucu, HaritaEkrani.
// ====================================================================================================
using UnityEngine;

namespace IronCaravan.Track
{
    // Kontrol noktalarından Catmull-Rom eğrisi. Awake'te bir kez örneklenir (yay uzunluğu tablosu),
    // sonra Evaluate ikili arama ile O(log n) ve sıfır GC.
    public sealed class RayYolu : MonoBehaviour
    {
        [SerializeField] Vector3[] controlPoints =
        {
            new Vector3(0, 0, 0), new Vector3(30, 0, 0), new Vector3(45, 0, 20),
            new Vector3(30, 0, 40), new Vector3(0, 0, 40), new Vector3(-15, 0, 20),
        };
        [SerializeField] bool closed = true;
        [SerializeField, Min(0.1f)] float sampleSpacing = 0.5f;

        Vector3[] _points;   // örneklenmiş noktalar (yerel uzay)
        float[] _cumulative; // her noktaya kadar yay uzunluğu
        int _sampleCount;
        bool _baked;

        public float Length { get; private set; }
        public bool Closed => closed;
        public Vector3[] ControlPoints => controlPoints;

        // Oyun başında eğriyi örnekle
        void Awake() => Bake();

        // Editörde nokta değişirse tabloyu yeniden hesaplat
        void OnValidate() => _baked = false;

        // Rayın kontrol noktalarını değiştirir
        public void SetControlPoints(Vector3[] points, bool isClosed)
        {
            controlPoints = points;
            closed = isClosed;
            _baked = false;
        }

        // Eğriyi noktalara böler ve her noktaya kadarki uzunluğu tabloya yazar
        public void Bake()
        {
            int n = controlPoints.Length;
            if (n < 2) { Length = 0f; _sampleCount = 0; _baked = true; return; }

            int segments = closed ? n : n - 1;
            // Kaba uzunluk tahmini -> segment başı örnek sayısı
            float rough = 0f;
            for (int i = 0; i < segments; i++) rough += Vector3.Distance(controlPoints[i], controlPoints[(i + 1) % n]);
            int perSegment = Mathf.Max(4, Mathf.CeilToInt(rough / segments / sampleSpacing));

            _sampleCount = segments * perSegment + 1;
            if (_points == null || _points.Length != _sampleCount)
            {
                _points = new Vector3[_sampleCount];
                _cumulative = new float[_sampleCount];
            }

            int k = 0;
            for (int s = 0; s < segments; s++)
            for (int j = 0; j < perSegment; j++)
                _points[k++] = CatmullRom(s, j / (float)perSegment);
            _points[k] = closed ? _points[0] : controlPoints[n - 1];

            _cumulative[0] = 0f;
            for (int i = 1; i < _sampleCount; i++)
                _cumulative[i] = _cumulative[i - 1] + Vector3.Distance(_points[i - 1], _points[i]);
            Length = _cumulative[_sampleCount - 1];
            _baked = true;
        }

        // distance: ray boyunca metre. Kapalı rayda sarar, açıkta uçlara sıkışır.
        public void Evaluate(float distance, out Vector3 position, out Vector3 forward)
        {
            if (!_baked) Bake();
            if (_sampleCount < 2) { position = transform.position; forward = transform.forward; return; }

            distance = closed ? Mathf.Repeat(distance, Length) : Mathf.Clamp(distance, 0f, Length);

            // İkili arama: cumulative[i] <= distance < cumulative[i+1]
            // İstenen mesafe hangi iki örnek noktanın arasında?
            int lo = 0, hi = _sampleCount - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (_cumulative[mid] <= distance) lo = mid; else hi = mid;
            }

            float span = _cumulative[hi] - _cumulative[lo];
            float t = span > 1e-5f ? (distance - _cumulative[lo]) / span : 0f;
            Vector3 a = _points[lo], b = _points[hi];
            position = transform.TransformPoint(Vector3.LerpUnclamped(a, b, t));
            Vector3 dir = b - a;
            forward = dir.sqrMagnitude > 1e-8f ? transform.TransformDirection(dir.normalized) : transform.forward;
        }

        Vector3 CatmullRom(int segment, float t)
        {
            int n = controlPoints.Length;
            Vector3 p0 = Point(segment - 1, n), p1 = Point(segment, n), p2 = Point(segment + 1, n), p3 = Point(segment + 2, n);
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        Vector3 Point(int i, int n)
        {
            if (closed) return controlPoints[((i % n) + n) % n];
            return controlPoints[Mathf.Clamp(i, 0, n - 1)];
        }

        // Unity editöründe rayın yolunu çizer
        void OnDrawGizmos()
        {
            if (controlPoints == null || controlPoints.Length < 2) return;
            if (!_baked) Bake();
            Gizmos.color = new Color(1f, 0.7f, 0.1f);
            for (int i = 1; i < _sampleCount; i++)
                Gizmos.DrawLine(transform.TransformPoint(_points[i - 1]), transform.TransformPoint(_points[i]));
            Gizmos.color = Color.red;
            foreach (var p in controlPoints) Gizmos.DrawSphere(transform.TransformPoint(p), 0.6f);
        }
    }
}
