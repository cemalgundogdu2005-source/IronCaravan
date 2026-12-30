// ====================================================================================================
// NE YAPAR     : Haydut dalgaları, vurma ve zırhlı vagonların ateşi.
// ALGORİTMA    : Kuyruk (dalgalar) + nesne havuzu (haydutlar) + en yakını bulma O(n).
// NASIL ÇALIŞIR: Dalga sırası gelince haydutlar tek tek havuzdan çıkar. Tıklama ışını (raycast) haydutu vurur.
// NEREDE KULLANILIR: OlayYoneticisi, ZamanPusulasiKontrol, Gosterge.
// ====================================================================================================
using IronCaravan.Collections;
using IronCaravan.Data;
using IronCaravan.Train;
using IronCaravan.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IronCaravan.Game
{
    // Haydut dalgaları. Dalgalar HalkaKuyruk'da sıra bekler, atlılar NesneHavuzu'dan (yığın) gelir.
    // Atlı trenin kuyruğuna yetişip bir süre kalırsa bağı keser (TrenKontrol.DetachLast).
    // Oyuncu tıklayarak vurur (RaycastNonAlloc + hazır dizi), zırhlı vagonlar otomatik ateş eder.
    public sealed class HaydutSistemi : MonoBehaviour
    {
        [SerializeField] OyunYoneticisi game;
        [SerializeField] Camera shootCamera;
        [SerializeField, Min(1)] int maxActive = 12;

        readonly HalkaKuyruk<int> _waves = new HalkaKuyruk<int>(8);
        readonly RaycastHit[] _hits = new RaycastHit[8];
        NesneHavuzu<Haydut> _pool;
        Haydut[] _active;
        int _activeCount;
        int _toSpawn;
        float _spawnTimer;
        float _fireTimer;
        LineRenderer _tracer;
        float _tracerTimer;

        public event System.Action<bool> Fired; // true = isabet

        public int ActiveCount => _activeCount;
        public int PendingWaves => _waves.Count;
        // Baskın sürüyor mu: sahnede ya da sırada haydut var
        public bool RaidActive => _activeCount > 0 || _toSpawn > 0 || _waves.Count > 0;
        // Savaş modunda nişanı SavasModu yönetir, buradaki tıklama kapanır
        public bool ManualAim { get; set; }
        public bool Frozen { get; set; } // Zaman Pusulası geri sararken

        // Haydut havuzunu 4 hazır haydutla kurar
        void Awake()
        {
            _active = new Haydut[maxActive];
            _pool = new NesneHavuzu<Haydut>(CreateRider, r => r.gameObject.SetActive(true), r => r.gameObject.SetActive(false), prewarm: 4);
            _tracer = CreateTracer();
        }

        // Nesne açılınca olaylara abone ol (haber almaya başla)
        void OnEnable() => game.Docked += OnDocked;
        // Nesne kapanınca abonelikten çık (haber almayı bırak)
        void OnDisable() => game.Docked -= OnDocked;

        // Yeni dalgayı sıraya ekler
        public void QueueWave(int count) => _waves.Enqueue(count);

        // Sıradaki haydutu çıkarır, hepsini ilerletir, atışları işler
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            UpdateTracer(dt);
            if (Frozen || game.DockedStation >= 0) return;

            // Kuyruktaki sıradaki dalgayı başlat
            if (_toSpawn == 0 && _waves.TryDequeue(out int next)) _toSpawn = next;
            if (_toSpawn > 0) _spawnTimer -= dt;
            if (_toSpawn > 0 && _spawnTimer <= 0f && _activeCount < _active.Length)
            {
                Spawn();
                _toSpawn--;
                _spawnTimer = 1.5f;
            }

            var train = game.Train;
            var tail = train.Chain.Cars.Tail.Value;
            float targetDistance = tail.Distance - tail.Length * 0.5f - 1.2f;
            var cfg = game.Config;

            for (int i = _activeCount - 1; i >= 0; i--)
            {
                var r = _active[i];
                if (r.Tick(dt, targetDistance, train.Sim.Speed, train.Chain.WagonCount > 0 && train.Detached == null, cfg))
                {
                    // Bağı kesti
                    if (train.DetachLast()) game.Telegraph.Push("Haydut bağı kesti! Geri dön ya da Zaman Pusulası'nı kullan (T).");
                    r.Flee();
                }
                r.Place(train);
                if (r.Done) Despawn(i);
            }

            HandlePlayerShot();
            HandleArmoredFire(dt);
        }

        // Fareyle tıklanan yöne ışın atar, haydut varsa vurur
        void HandlePlayerShot()
        {
            if (ManualAim || !Input.GetMouseButtonDown(0) || shootCamera == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            TryShoot(shootCamera.ScreenPointToRay(Input.mousePosition), game.TrenGorunumu.Locomotive.position + Vector3.up * 2.5f);
        }

        // Işının değdiği ilk canlı haydutu vurur. true = isabet
        public bool TryShoot(Ray ray, Vector3 shotFrom)
        {
            int n = Physics.RaycastNonAlloc(ray, _hits, 400f);
            for (int i = 0; i < n; i++)
            {
                if (!_hits[i].collider.TryGetComponent(out Haydut rider) || !rider.Alive) continue;
                Kill(rider, shotFrom);
                return true;
            }
            return false;
        }

        // Zırhlı vagonlar menzildeki en yakın hayduta ateş eder
        void HandleArmoredFire(float dt)
        {
            int guns = game.Train.ArmoredCount;
            if (guns == 0 || _activeCount == 0) return;
            if ((_fireTimer -= dt) > 0f) return;
            _fireTimer = game.Config.armoredFireInterval / guns;

            Vector3 from = game.TrenGorunumu.Locomotive.position;
            Haydut best = null;
            float bestSq = game.Config.armoredRange * game.Config.armoredRange * 4f; // tren boyunca menzil
            for (int i = 0; i < _activeCount; i++)
            {
                if (!_active[i].Alive) continue;
                float sq = (_active[i].transform.position - from).sqrMagnitude;
                // En yakın haydutu bul (karekök almadan, uzaklığın karesiyle)
                if (sq < bestSq) { bestSq = sq; best = _active[i]; }
            }
            if (best == null) return;
            if (game.Rng.NextDouble() < game.Config.armoredHitChance) Kill(best, from + Vector3.up * 3f);
            else
            {
                ShowTracer(from + Vector3.up * 3f, best.transform.position + Vector3.up * 1.2f + Random.insideUnitSphere * 2f);
                Fired?.Invoke(false);
            }
        }

        // Haydutu öldürür, ödülü verir
        void Kill(Haydut rider, Vector3 shotFrom)
        {
            ShowTracer(shotFrom, rider.transform.position + Vector3.up * 1.2f);
            Fired?.Invoke(true);
            rider.Kill();
            game.Earn(game.Config.banditBounty);
        }

        // Havuzdan bir haydut alıp trenin arkasına koyar
        void Spawn()
        {
            var r = _pool.Get();
            var tail = game.Train.Chain.Cars.Tail.Value;
            float side = game.Rng.Next(2) == 0 ? -1f : 1f;
            r.Begin(tail.Distance - 30f - (float)game.Rng.NextDouble() * 15f, side * (4f + (float)game.Rng.NextDouble() * 2f));
            _active[_activeCount] = r;
            _activeCount++;
        }

        // Haydutu listeden çıkarıp havuza geri koyar, O(1)
        void Despawn(int index)
        {
            _pool.Release(_active[index]);
            // Silinenin yerine sondaki geçer: kaydırma yok, O(1)
            _activeCount--;
            _active[index] = _active[_activeCount];
            _active[_activeCount] = null;
        }

        // İstasyon muhafızları haydutları kaçırır
        void OnDocked(int station)
        {
            for (int i = 0; i < _activeCount; i++) _active[i].Flee();
        }

        Haydut CreateRider()
        {
            var go = new GameObject("Bandit");
            go.transform.SetParent(transform, false);
            var model = ModelFabrikasi.Build(game.Config.banditModel, go.transform);
            var col = go.AddComponent<CapsuleCollider>(); // tıklama için kalın tutuldu
            col.center = new Vector3(0f, 1.2f, 0f);
            col.radius = 1.2f;
            col.height = 3f;
            var rider = go.AddComponent<Haydut>();
            rider.Init(model);
            return rider;
        }

        LineRenderer CreateTracer()
        {
            var lr = new GameObject("Tracer").AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false);
            lr.positionCount = 2;
            lr.startWidth = lr.endWidth = 0.08f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = lr.endColor = new Color(1f, 0.85f, 0.4f);
            lr.enabled = false;
            return lr;
        }

        // Merminin izini kısa süre gösterir
        void ShowTracer(Vector3 a, Vector3 b)
        {
            _tracer.SetPosition(0, a);
            _tracer.SetPosition(1, b);
            _tracer.enabled = true;
            _tracerTimer = 0.08f;
        }

        // Süresi dolan mermi izini gizler
        void UpdateTracer(float dt)
        {
            if (!_tracer.enabled) return;
            _tracerTimer -= dt;
            if (_tracerTimer <= 0f) _tracer.enabled = false;
        }

        // Iskalanan atış: iz ve ses
        public void ShowMiss(Vector3 from, Vector3 to)
        {
            ShowTracer(from, to);
            Fired?.Invoke(false);
        }

        // Sahnedeki canlı haydut sayısı, O(n)
        public int CountAlive()
        {
            int n = 0;
            for (int i = 0; i < _activeCount; i++) if (_active[i].Alive) n++;
            return n;
        }

        // Hata ayıklama / sunum
        public void ClearAll()
        {
            for (int i = _activeCount - 1; i >= 0; i--) Despawn(i);
            _waves.Clear();
            _toSpawn = 0;
        }
    }
}
