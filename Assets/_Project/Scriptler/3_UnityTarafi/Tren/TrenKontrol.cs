// ====================================================================================================
// NE YAPAR     : Oyuncunun treni sürmesi, vagon alma, kopma ve bağlanma.
// ALGORİTMA    : VagonZinciri (bağlı liste) ve LokomotifFizigi'ni kullanır.
// NASIL ÇALIŞIR: Tuşlar Update'te okunur, hareket FixedUpdate'te hesaplanır. Kopma, bağlanma ve kaybolma olay olarak yayınlanır.
// NEREDE KULLANILIR: OyunYoneticisi, HaydutSistemi, ZamanPusulasiKontrol.
// ====================================================================================================
using System;
using System.Collections.Generic;
using IronCaravan.Collections;
using IronCaravan.Data;
using IronCaravan.Simulation;
using IronCaravan.Track;
using UnityEngine;

namespace IronCaravan.Train
{
    // İnce MonoBehaviour: girdi okur, simülasyonu (LokomotifFizigi + VagonZinciri) ilerletir, olay yayınlar.
    // Asıl mantık saf C# katmanında; burası Unity ile köprü.
    [DefaultExecutionOrder(-10)]
    public sealed class TrenKontrol : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] RayYolu track;
        [SerializeField] LokomotifTanimi locomotive;
        [SerializeField] VagonTanimi[] wagonTypes;
        [SerializeField] int[] startingWagons = { 0, 1, 0 }; // wagonTypes indeksleri

        [Header("Başlangıç")]
        [SerializeField, Min(0f)] float startDistance = 30f;
        [SerializeField, Min(1)] int maxWagons = 12;

        [Header("Tuşlar")]
        [SerializeField] KeyCode brakeKey = KeyCode.Space;

        LokomotifFizigi _sim;
        VagonZinciri _chain;
        CiftBagliListe<VagonDurumu> _detached;
        float _detachedTimer;
        // Kopan parçadan gerçekten uzaklaşıldı mı? Yoksa dururken kopan vagon aynı anda geri bağlanırdı
        bool _separated;
        int _nextId;
        float _throttle;
        bool _brake;
        LokomotifOzellikleri _baseSpec;
        RayYolu[] _shortcutTracks;

        // Dışarıdan ayarlanır
        public bool ControlsEnabled { get; set; } = true;
        public float SpeedLimitFactor { get; set; } = 1f;     // fırtına
        public float DetachedLostSeconds { get; set; } = 20f;
        public bool SimulationPaused { get; set; }           // geri sararken Zaman Pusulası sürer
        public bool IsBraking => _brake && ControlsEnabled;   // ses için: oyuncu frene basıyor

        public VagonZinciri Chain => _chain;
        public CiftBagliListe<VagonDurumu> Detached => _detached;
        public float DetachedTimeLeft => _detached == null ? 0f : Mathf.Max(0f, DetachedLostSeconds - _detachedTimer);
        public LokomotifFizigi Sim => _sim;
        public RayYolu Track => track;
        public LokomotifTanimi Locomotive => locomotive;
        public TrenRotasi Route { get; private set; }                    // ana ray ve kestirmeler
        public float RingDistance => Route.RingDistance(_sim.Distance);   // lokomotifin ana raydaki yeri
        public bool OnShortcut => Route.OnShortcut(_sim.Distance);
        public VagonTanimi[] WagonTypes => wagonTypes;
        public int MaxWagons => maxWagons;

        // Kapasite: zincir değişince yeniden hesaplanır (O(n), nadiren)
        public float CargoCapacity { get; private set; }
        public int PassengerSeats { get; private set; }
        public int ArmoredCount { get; private set; }

        public event Action<VagonDurumu> WagonSpawned;
        public event Action ChainChanged;
        public event Action<CiftBagliListe<VagonDurumu>> WagonsDetached; // kopma
        public event Action<int> WagonsRecoupled;                       // bağlanmadan önceki araç sayısı
        public event Action<CiftBagliListe<VagonDurumu>> WagonsLost;   // vagonlar kaybedildi

        // Trenin rotasını ve kestirme raylarını verir (OyunYoneticisi oyun başında çağırır)
        public void SetRoute(TrenRotasi route, RayYolu[] shortcutTracks)
        {
            Route = route;
            _shortcutTracks = shortcutTracks;
        }

        // Trenin yolundaki bir mesafenin dünyadaki yeri: ana ray ya da kestirme
        public void Evaluate(float distance, out Vector3 position, out Vector3 forward)
        {
            Route.Locate(distance, out int shortcut, out float onTrack);
            RayYolu path = shortcut < 0 ? track : _shortcutTracks[shortcut];
            path.Evaluate(onTrack, out position, out forward);
        }

        // Fizik ve vagon zincirini kurar, lokomotif listenin başıdır
        void Awake()
        {
            _baseSpec = locomotive.ToSpec();
            _sim = new LokomotifFizigi(_baseSpec, startDistance);
            _chain = new VagonZinciri(new VagonDurumu
            {
                Id = _nextId++,
                Definition = -1, // -1 = lokomotif
                Distance = startDistance,
                Length = locomotive.Length,
                Mass = locomotive.Mass,
            });
        }

        // Başlangıç vagonlarını ekler
        void Start()
        {
            for (int i = 0; i < startingWagons.Length; i++) AddWagon(startingWagons[i]);
        }

        // Gaz ve fren tuşlarını okur
        void Update()
        {
            // Girdi Update'te okunur (tek karelik tuş basışları kaçmasın), fizik FixedUpdate'te
            if (ControlsEnabled)
            {
                _throttle = Input.GetAxisRaw("Vertical");
                _brake = Input.GetKey(brakeKey);
            }
            else
            {
                _throttle = 0f;
                _brake = true; // menü/istasyondayken tren durur
            }
        }

        // Treni bir adım ilerletir, kopan vagonu denetler
        void FixedUpdate()
        {
            if (SimulationPaused) return;
            float dt = Time.fixedDeltaTime;
            _sim.Step(dt, _throttle, _brake, _chain.TotalMass, SpeedLimitFactor);
            _chain.SetLocomotiveDistance(_sim.Distance);
            if (_detached != null) HandleDetached(dt);
        }

        // Kopan vagonlar yerinde durur. Tren geri gelip değerse yeniden bağlanır; süre dolarsa kaybolur.
        void HandleDetached(float dt)
        {
            int countBefore = _chain.Cars.Count;
            if (!_separated && _chain.GapTo(_detached) > 1.5f) _separated = true;
            if (_separated && _chain.TryRecouple(_detached))
            {
                _detached = null;
                _sim.Stop();
                WagonsRecoupled?.Invoke(countBefore);
                OnChainChanged();
                return;
            }

            float gap = _chain.GapTo(_detached);
            if (gap < _chain.CouplingGap)
            {
                // İçinden geçemez: treni geri it
                _sim.SetDistance(_sim.Distance + (_chain.CouplingGap - gap));
                _sim.Stop();
                _chain.SetLocomotiveDistance(_sim.Distance);
            }

            _detachedTimer += dt;
            if (_detachedTimer >= DetachedLostSeconds || HitsFromFront()) LoseDetached();
        }

        // Kapalı hatta tam tur atıp kopan parçaya önden çarparsa
        bool HitsFromFront()
        {
            if (!track.Closed) return false;
            var loco = _chain.Locomotive.Value;
            var rear = _detached.Tail.Value;
            float front = loco.Distance + loco.Length * 0.5f;
            float back = rear.Distance - rear.Length * 0.5f;
            if (Route.OnShortcut(front) || Route.OnShortcut(back)) return false;
            return Mathf.Repeat(Route.RingDistance(back) - Route.RingDistance(front), track.Length) < _chain.CouplingGap && _sim.Speed > 0f;
        }

        // Süresi dolan kopuk vagonlar kaybedilir
        void LoseDetached()
        {
            var lost = _detached;
            _detached = null;
            WagonsLost?.Invoke(lost);
            OnChainChanged();
        }

        // ---------- Atölye ve oyun komutları ----------

        public bool CanAddWagon => _chain.WagonCount < maxWagons;

        // Trenin sonuna vagon ekler
        public bool AddWagon(int typeIndex)
        {
            if (wagonTypes == null || typeIndex < 0 || typeIndex >= wagonTypes.Length || !CanAddWagon) return false;
            var def = wagonTypes[typeIndex];
            var node = _chain.AddLast(new VagonDurumu { Id = _nextId++, Definition = typeIndex, Length = def.Length, Mass = def.Mass });
            WagonSpawned?.Invoke(node.Value);
            OnChainChanged();
            return true;
        }

        // Haydut bağı kesti. Aynı anda tek kopuk parça olabilir.
        public bool DetachLast()
        {
            if (_detached != null) return false;
            _detached = _chain.DetachLast();
            if (_detached == null) return false;
            _detachedTimer = 0f;
            _separated = false;
            WagonsDetached?.Invoke(_detached);
            OnChainChanged();
            return true;
        }

        // Vagonları türüne göre dizer
        public void ArrangeWagons()
        {
            _chain.SortWagons(new ByKindThenMass(wagonTypes));
            OnChainChanged();
        }

        // Vagon sırasını ters çevirir
        public void ReverseWagons()
        {
            _chain.ReverseWagons();
            OnChainChanged();
        }

        // Motor seviyesine göre ivmeyi ve hızı artırır
        public void SetEngineLevel(int level, float accelerationPerLevel, float speedPerLevel)
        {
            var spec = _baseSpec;
            spec.Acceleration *= 1f + accelerationPerLevel * level;
            spec.MaxSpeed *= 1f + speedPerLevel * level;
            _sim.Spec = spec;
        }

        // ---------- Zaman Pusulası ----------

        // Geri sararken treni kayıttaki yere ve hıza getirir
        public void ApplySnapshot(in HareketKaydi s)
        {
            _sim.SetState(s.Distance, s.Speed);
            _chain.SetLocomotiveDistance(s.Distance);
        }

        // Kopmayı geri al: vagonları yeniden bağla
        public void UndoDetach()
        {
            if (_detached == null) return;
            _chain.Cars.Concat(_detached);
            _chain.Follow();
            _detached = null;
            OnChainChanged();
        }

        // Bağlanmayı geri al: vagonları yeniden ayır
        public void UndoRecouple(int carCountBefore)
        {
            if (_detached != null) return;
            _detached = _chain.SplitAtCount(carCountBefore);
            _separated = true;
            _detachedTimer = 0f;
            OnChainChanged();
        }

        // Kaybolan vagonları raya geri getir
        public void RestoreLost(CiftBagliListe<VagonDurumu> part)
        {
            if (_detached != null || part == null || part.Count == 0) return;
            _detached = part;
            _separated = true;
            _detachedTimer = 0f;
            OnChainChanged();
        }

        // ---------- yardımcılar ----------

        // Yük, koltuk ve zırhlı sayısını yeniden hesaplar
        void OnChainChanged()
        {
            float cargo = 0f;
            int seats = 0, armored = 0;
            for (var n = _chain.Locomotive.Next; n != null; n = n.Next)
            {
                var def = wagonTypes[n.Value.Definition];
                switch (def.Kind)
                {
                    case VagonTuru.Cargo: cargo += def.Capacity; break;
                    case VagonTuru.Yolcu: seats += def.Capacity; break;
                    case VagonTuru.Armored: armored++; break;
                }
            }
            CargoCapacity = cargo;
            PassengerSeats = seats;
            ArmoredCount = armored;
            ChainChanged?.Invoke();
        }

        // Manevra sahası kuralı: zırhlılar öne (koruma), sonra yolcu, sonra yük; aynı türde ağır olan önde
        readonly struct ByKindThenMass : IComparer<VagonDurumu>
        {
            readonly VagonTanimi[] _types;
            // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
            public ByKindThenMass(VagonTanimi[] types) { _types = types; }

            // Önce türe, tür aynıysa ağırlığa bakar
            public int Compare(VagonDurumu a, VagonDurumu b)
            {
                int ka = Rank(_types[a.Definition].Kind), kb = Rank(_types[b.Definition].Kind);
                if (ka != kb) return ka.CompareTo(kb);
                return b.Mass.CompareTo(a.Mass);
            }

            // Diziliş sırası: zırhlı, yolcu, yük
            static int Rank(VagonTuru k)
            {
                if (k == VagonTuru.Armored) return 0;
                if (k == VagonTuru.Yolcu) return 1;
                return 2;
            }
        }
    }
}
