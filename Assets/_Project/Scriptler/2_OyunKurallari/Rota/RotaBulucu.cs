// ====================================================================================================
// NE YAPAR     : Haritadaki en hızlı rota ve durak sayısı.
// ALGORİTMA    : Dijkstra O((V+E) log V) ve BFS O(V+E).
// NASIL ÇALIŞIR: Dijkstra her adımda başlangıca en yakın istasyonu heap'ten alır, komşularının süresini iyileştirir. BFS kuyrukla dalga dalga yayılıp durak sayar.
// NEREDE KULLANILIR: HaritaEkrani.
// ====================================================================================================
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // Rota bulucu. Tüm diziler kurulumda ayrılır -> arama sırasında sıfır GC.
    //  - Dijkstra (IndeksliOncelikKuyrugu + decrease-key): fırtına çarpanlı en HIZLI rota. O((V + E) log V)
    //  - BFS (HalkaKuyruk): en AZ DURAKLI rota. O(V + E)
    public sealed class RotaBulucu
    {
        readonly float[] _dist;
        readonly int[] _prev;
        readonly IndeksliOncelikKuyrugu _open;
        readonly HalkaKuyruk<int> _frontier;
        readonly int[] _hops;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public RotaBulucu(int nodeCount)
        {
            _dist = new float[nodeCount];
            _prev = new int[nodeCount];
            _open = new IndeksliOncelikKuyrugu(nodeCount);
            _frontier = new HalkaKuyruk<int>(nodeCount);
            _hops = new int[nodeCount];
        }

        // path: başlangıçtan hedefe düğümler. Ulaşılamıyorsa false.
        public bool FindFastest(IstasyonAgi graph, HavaDurumu weather, int start, int goal, int[] path, out int pathLength, out float cost)
        {
            // Başta bütün istasyonlar sonsuz uzakta; sadece başlangıç 0
            for (int i = 0; i < graph.NodeCount; i++) { _dist[i] = float.PositiveInfinity; _prev[i] = -1; }
            _open.Clear();
            _dist[start] = 0f;
            _open.Push(start, 0f);

            while (_open.Count > 0)
            {
                // 1. adım: henüz işlenmemişler içinde başlangıca en yakın istasyonu al
                int u = _open.Pop();
                if (u == goal) break; // hedef kesinleşti, gerisine gerek yok
                for (int i = graph.EdgeStart(u); i < graph.EdgeEnd(u); i++)
                {
                    var e = graph.Edge(i);
                    // 2. adım: u üzerinden komşuya gitmenin süresi (fırtına varsa hat 2 kat pahalı)
                    float alt = _dist[u] + e.Cost * weather.Factor(e.Line);
                    // Daha önce bulunan yol daha iyiyse geç
                    if (alt >= _dist[e.To]) continue;
                    _dist[e.To] = alt;
                    // 3. adım: yolu geri çizebilmek için nereden geldiğimizi not et
                    _prev[e.To] = u;
                    if (!_open.TryUpdatePriority(e.To, alt)) _open.Push(e.To, alt);
                }
            }

            cost = _dist[goal];
            if (float.IsPositiveInfinity(cost)) { pathLength = 0; return false; }

            // Sondan başa yürü, sonra ters çevir
            pathLength = 0;
            for (int v = goal; v != -1 && pathLength < path.Length; v = _prev[v])
            {
                path[pathLength] = v;
                pathLength++;
            }
            for (int i = 0, j = pathLength - 1; i < j; i++, j--)
            {
                int temp = path[i];
                path[i] = path[j];
                path[j] = temp;
            }
            return true;
        }

        // Kaç durak? -1 = ulaşılamaz.
        public int Hops(IstasyonAgi graph, int start, int goal)
        {
            for (int i = 0; i < graph.NodeCount; i++) _hops[i] = -1;
            _frontier.Clear();
            _hops[start] = 0;
            // BFS: başlangıcı kuyruğa koy, sonra 1 durak uzaktakiler, 2 durak uzaktakiler...
            _frontier.Enqueue(start);
            while (_frontier.TryDequeue(out int u))
            {
                if (u == goal) return _hops[u];
                for (int i = graph.EdgeStart(u); i < graph.EdgeEnd(u); i++)
                {
                    int v = graph.Edge(i).To;
                    // Bu istasyona zaten daha az durakla ulaşılmış
                    if (_hops[v] >= 0) continue;
                    _hops[v] = _hops[u] + 1;
                    _frontier.Enqueue(v);
                }
            }
            return -1;
        }
    }
}
