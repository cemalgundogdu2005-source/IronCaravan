// ====================================================================================================
// NE YAPAR     : Oyunun merkezi: bütün sistemleri kurar, her karede ilerletir.
// ALGORİTMA    : Kendisi algoritma içermez, veri yapılarını kullanır.
// NASIL ÇALIŞIR: Awake'te sistemler kurulur, Update'te olaylar, pazar, peron ve yanaşma ilerler. Al, sat, bindir, vagon al gibi komutlar buradadır.
// NEREDE KULLANILIR: Bütün ekranlar ve Unity tarafındaki sistemler.
// ====================================================================================================
using System;
using IronCaravan.Data;
using IronCaravan.Simulation;
using IronCaravan.Track;
using IronCaravan.Train;
using UnityEngine;

namespace IronCaravan.Game
{
    // Oyunun merkezi: saf C# modellerini kurar, her kare ilerletir, arayüzün çağırdığı komutları sunar.
    // Kendisi hesap yapmaz; işi ilgili veri yapısına devreder.
    [DefaultExecutionOrder(-20)]
    public sealed class OyunYoneticisi : MonoBehaviour
    {
        [SerializeField] OyunAyarlari config;
        [SerializeField] TrenKontrol train;
        [SerializeField] TrenGorunumu trainView;
        [SerializeField] RayYolu track;
        [SerializeField] HaydutSistemi bandits;
        [SerializeField, Min(2f)] float platformHalfLength = 16f;
        [SerializeField] KeyCode shortcutKey = KeyCode.V; // önündeki ilk kestirmeye sap
        [SerializeField] string playerName = "Nevra'nın Kervanı";

        // ---------- modeller ----------
        public OyunAyarlari Config => config;
        public TrenKontrol Train => train;
        public TrenGorunumu TrenGorunumu => trainView;
        public RayYolu Track => track;
        public string PlayerName => playerName;
        public float PlatformHalfLength => platformHalfLength;

        public MalBilgisi[] Goods { get; private set; }
        public IstasyonPazari[] Markets { get; private set; }
        public PeronSirasi[] Platforms { get; private set; }
        public DonguHatti Line { get; private set; }
        public IstasyonAgi Graph { get; private set; }      // ray + kestirmeler
        public RayYolu[] ShortcutTracks { get; private set; } // kestirme raylar, ayardaki sırayla
        public IstasyonAgi RailGraph { get; private set; }  // sadece ray (karşılaştırma için)
        public RotaBulucu Planner { get; private set; }
        public HavaDurumu Weather { get; private set; }
        public OlayZamanlayici Events { get; private set; }
        public TelgrafAkisi Telegraph { get; private set; }
        public YukAmbari Cargo { get; private set; }
        public YolcuKabini Cabin { get; private set; }
        public SiralamaTablosu Ranking { get; private set; }
        public TicaretAnalizi Trade { get; private set; }
        public KanyonIzgarasi Canyon { get; private set; }
        public GeriAlGecmisi CanyonHistory { get; private set; }
        public System.Random Rng { get; private set; }
        public YenilgiKurali LoseRule { get; private set; }

        public int StationCount => config.stations.Length;
        // i numaralı istasyonun tanımı
        public IstasyonTanimi Station(int i) => config.stations[i];
        public OlayYoneticisi Director => _director;

        // ---------- durum ----------
        public int Money { get; private set; }
        public int TotalEarned { get; private set; }
        public int EngineLevel { get; private set; }
        public bool CanyonSolved { get; private set; }
        public bool Won { get; private set; }
        public int DockedStation { get; private set; } = -1;
        public int LastDisembarked { get; private set; }
        public int LastFare { get; private set; }

        public event Action<int> Docked;
        public event Action Undocked;
        public event Action Victory;
        public event Action Defeat;
        public event Action<int> MoneyEarned;
        public event Action<int, int> PassengersBoarded; // istasyon, kişi sayısı

        OlayYoneticisi _director;
        int _lastDocked = -1;
        float[] _spawnAccumulator;
        int _nextPassengerId;

        // Bütün veri yapılarını ve sistemleri kurar
        void Awake()
        {
            Rng = new System.Random(config.seed);
            track.Bake();

            int goodCount = config.goods.Length;
            Goods = new MalBilgisi[goodCount];
            for (int g = 0; g < goodCount; g++) Goods[g] = config.goods[g].ToInfo();

            int n = config.stations.Length;
            Markets = new IstasyonPazari[n];
            Platforms = new PeronSirasi[n];
            var distances = new float[n];
            for (int i = 0; i < n; i++)
            {
                var st = config.stations[i];
                Markets[i] = new IstasyonPazari(Goods, st.PriceMultipliers, st.BaseStock);
                Platforms[i] = new PeronSirasi(config.platformCapacity);
                distances[i] = st.TrackPosition * track.Length;
            }
            _spawnAccumulator = new float[n];

            Line = new DonguHatti(distances, track.Length);
            var spec = train.Locomotive.ToSpec();
            ShortcutTracks = KestirmeRaylari.Build(track, Line, config.shortcuts);
            train.SetRoute(new TrenRotasi(Line), ShortcutTracks);
            Graph = Line.BuildGraph(spec.MaxSpeed, spec.ReverseSpeedFactor, TimedShortcuts(spec.MaxSpeed));
            RailGraph = Line.BuildGraph(spec.MaxSpeed, spec.ReverseSpeedFactor);
            Planner = new RotaBulucu(n);
            Weather = new HavaDurumu(Graph.LineCount);
            Events = new OlayZamanlayici();
            Telegraph = new TelgrafAkisi();
            Cargo = new YukAmbari();
            Cabin = new YolcuKabini(256);
            Ranking = new SiralamaTablosu(10000, config.seed);
            Trade = new TicaretAnalizi(n);
            CanyonHistory = new GeriAlGecmisi(256);
            Canyon = KanyonBolumu.Create();

            LoseRule = new YenilgiKurali(config.noWagonLoseSeconds);
            Money = config.startMoney;
            train.DetachedLostSeconds = config.detachedLostSeconds;
            _director = new OlayYoneticisi(this, bandits);
        }

        // Nesne açılınca olaylara abone ol (haber almaya başla)
        void OnEnable()
        {
            train.ChainChanged += OnChainChanged;
            train.WagonsLost += OnWagonsLost;
        }

        // Nesne kapanınca abonelikten çık (haber almayı bırak)
        void OnDisable()
        {
            train.ChainChanged -= OnChainChanged;
            train.WagonsLost -= OnWagonsLost;
        }

        // Peronlara ilk yolcuları koyar, ilk olayları planlar
        void Start()
        {
            OnChainChanged();
            for (int i = 0; i < StationCount; i++) for (int k = 0; k < 4; k++) SpawnPassenger(i);
            _director.ScheduleOpening();
        }

        // Oyunun ana döngüsü: olaylar, pazarlar, peronlar, hava, yanaşma, kaybetme
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // menüde zaman durur

            if (Input.GetKeyDown(shortcutKey)) ToggleShortcut();

            Events.Advance(dt);
            _director.Pump();

            for (int i = 0; i < StationCount; i++)
            {
                Markets[i].Tick(dt);
                Platforms[i].Tick(dt);
                _spawnAccumulator[i] += dt * config.stations[i].PassengersPerMinute / 60f;
                while (_spawnAccumulator[i] >= 1f) { _spawnAccumulator[i] -= 1f; SpawnPassenger(i); }
            }

            Telegraph.Tick(dt);
            train.SpeedLimitFactor = InStorm ? 1f / Weather.Factor(Line.LineAt(train.RingDistance)) : 1f;
            UpdateDocking();
            UpdateLoseRule(dt);
        }

        // Tren fırtınalı hatta mı? Kestirmelerde fırtına olmaz
        public bool InStorm => !train.OnShortcut && Weather.IsStormy(Line.LineAt(train.RingDistance));

        // Kaybetme: bağlı ya da rayda bekleyen hiç vagon kalmadıysa geri sayım işler
        void UpdateLoseRule(float dt)
        {
            bool hasWagons = train.Chain.WagonCount > 0 || train.Detached != null;
            if (LoseRule.Tick(dt, hasWagons, DockedStation >= 0)) Defeat?.Invoke();
        }

        public void ForceDefeat() { if (LoseRule.ForceLoss()) Defeat?.Invoke(); }

        // ---------- istasyon ----------

        // Tren bir peronda durduysa yanaşmayı başlatır
        void UpdateDocking()
        {
            float d = train.RingDistance;
            if (_lastDocked >= 0)
            {
                float gapLast = Mathf.Abs(Line.Wrap(d - Line.StationDistance(_lastDocked)));
                gapLast = Mathf.Min(gapLast, Line.Length - gapLast);
                if (gapLast > platformHalfLength + 6f) _lastDocked = -1; // perondan çıktı, tekrar yanaşabilir
            }
            if (DockedStation >= 0 || !train.ControlsEnabled || train.OnShortcut) return;

            int s = Line.NearestStation(d, out float gap);
            if (gap <= platformHalfLength && Mathf.Abs(train.Sim.Speed) < 0.3f && s != _lastDocked) Dock(s);
        }

        // Yanaşma: yolcular iner, bilet parası alınır, menü açılır
        void Dock(int s)
        {
            DockedStation = s;
            _lastDocked = s;

            LastFare = Cabin.Disembark(s, out int count);
            LastDisembarked = count;
            if (LastFare > 0) Earn(LastFare);

            // Kaybedilen vagonların yükü ve yolcusu istasyonda düşülür
            float lostCargo = Cargo.TrimToCapacity();
            int lostPassengers = Cabin.TrimToCapacity();
            if (lostCargo > 0f) Telegraph.Push($"Ambar küçüldü: {lostCargo:0.#} ton yük bırakıldı.");
            if (lostPassengers > 0) Telegraph.Push($"{lostPassengers} yolcu yer olmadığı için indi.");

            Docked?.Invoke(s);
        }

        // Kalkış
        public void Undock()
        {
            if (DockedStation < 0) return;
            DockedStation = -1;
            Array.Clear(_soldHere, 0, _soldHere.Length);
            Undocked?.Invoke();
        }

        // ---------- kestirme ----------

        // Kestirmelerin tam hızla süresi: istasyondan makasa + kestirme ray + katılmadan istasyona
        KestirmeYol[] TimedShortcuts(float maxSpeed)
        {
            var timed = new KestirmeYol[config.shortcuts.Length];
            for (int k = 0; k < timed.Length; k++)
            {
                timed[k] = config.shortcuts[k];
                timed[k].Seconds = (ShortcutTracks[k].Length + 2f * KestirmeRaylari.SwitchOffset) / maxSpeed;
            }
            return timed;
        }

        // a istasyonundan b istasyonuna giden kestirmenin numarası, yoksa -1
        public int ShortcutBetween(int a, int b)
        {
            for (int k = 0; k < config.shortcuts.Length; k++)
                if (config.shortcuts[k].From == a && config.shortcuts[k].To == b) return k;
            return -1;
        }

        // Kestirmenin ana raydan ayrıldığı yer
        float SwitchAt(int k) => Line.StationDistance(config.shortcuts[k].From) + KestirmeRaylari.SwitchOffset;

        // Seçilmiş ama daha girilmemiş kestirme, yoksa -1
        public int ArmedShortcut => train.Route.ArmedShortcut(train.Sim.Distance);

        // İleride karşımıza çıkacak ilk kestirme, yoksa -1
        public int NextShortcut(out float meters)
        {
            int best = -1;
            meters = float.MaxValue;
            for (int k = 0; k < config.shortcuts.Length; k++)
            {
                float m = train.Route.MetersToSwitch(train.Sim.Distance, SwitchAt(k));
                if (m < meters) { meters = m; best = k; }
            }
            return best;
        }

        // V tuşu: makası ilk kestirmeye çevirir, tekrar basınca vazgeçer ve ücreti geri verir
        public bool ToggleShortcut()
        {
            int armed = ArmedShortcut;
            if (armed >= 0)
            {
                train.Route.Disarm(train.Sim.Distance);
                Money += config.shortcuts[armed].Fee;
                Telegraph.Push("Makas kapandı: ana raydan devam.");
                return true;
            }

            int k = NextShortcut(out _);
            if (k < 0) return false;
            var way = config.shortcuts[k];
            if (!TrySpend(way.Fee))
            {
                Telegraph.Push($"Kestirme için {way.Fee} akçe lazım.");
                return false;
            }
            float merge = Line.StationDistance(way.To) - KestirmeRaylari.SwitchOffset;
            train.Route.Arm(train.Sim.Distance, k, SwitchAt(k), ShortcutTracks[k].Length, merge);
            Telegraph.Push($"Makas açıldı: {Station(way.To).DisplayName} kestirmesi, {way.Fee} akçe.");
            return true;
        }

        // ---------- para ----------

        // Para ekler, hedefe ulaşıldıysa zafer ilan eder
        public void Earn(int amount)
        {
            if (amount <= 0) return;
            Money += amount;
            TotalEarned += amount;
            MoneyEarned?.Invoke(amount);
            if (!Won && Money >= config.goalMoney)
            {
                Won = true;
                Victory?.Invoke();
            }
        }

        // Para yetiyorsa harcar, yetmiyorsa false döner
        public bool TrySpend(int amount)
        {
            if (amount < 0 || Money < amount) return false;
            Money -= amount;
            return true;
        }

        // ---------- pazar ----------

        // Mal alır; stok, para ve yer neye yetiyorsa o kadar
        public bool Buy(int good, int quantity)
        {
            if (DockedStation < 0) return false;
            var m = Markets[DockedStation];
            int price = m.BuyPrice(good);
            quantity = Math.Min(quantity, Math.Min(m.Stock(good), Math.Min(Money / price, Cargo.MaxAddable(Goods[good].Weight))));
            if (quantity <= 0) return false;
            m.TryTake(good, quantity);
            TrySpend(price * quantity);
            Cargo.TryAdd(good, quantity, Goods[good].Weight, price * quantity);
            return true;
        }

        // Mal satar
        public bool Sell(int good, int quantity)
        {
            if (DockedStation < 0) return false;
            quantity = Math.Min(quantity, Cargo.QuantityOf(good));
            if (quantity <= 0) return false;
            var m = Markets[DockedStation];
            Cargo.TryRemove(good, quantity);
            m.Give(good, quantity);
            Earn(m.SellPrice(good) * quantity);
            return true;
        }

        readonly OtomatikYukleyici.Candidate[] _candidates = new OtomatikYukleyici.Candidate[32];
        readonly OtomatikYukleyici.Pick[] _picks = new OtomatikYukleyici.Pick[32];

        readonly OtomatikSatici.Satis[] _sales = new OtomatikSatici.Satis[32];
        readonly bool[] _soldHere = new bool[32]; // bu durakta otomatik satılanlar, hemen geri alınmaz

        // Kârlı malları satar. Kaç çeşit satıldığını ve toplam kârı döndürür.
        public int AutoSell(out int profit)
        {
            profit = 0;
            if (DockedStation < 0) return 0;
            int n = OtomatikSatici.Plan(Markets[DockedStation], Cargo, _sales);
            for (int i = 0; i < n; i++)
            {
                Sell(_sales[i].Good, _sales[i].Quantity);
                _soldHere[_sales[i].Good] = true;
                profit += _sales[i].Profit;
            }
            return n;
        }

        // Açgözlü otomatik yükleme. Kaç çeşit mal alındığını döndürür.
        public int AutoLoad()
        {
            if (DockedStation < 0) return 0;
            int n = OtomatikYukleyici.Plan(Markets, DockedStation, Money, Cargo.FreeWeight, _candidates, _picks, _soldHere);
            for (int i = 0; i < n; i++) Buy(_picks[i].Good, _picks[i].Quantity);
            return n;
        }

        // ---------- peron ----------

        // Boş koltuk kaldıkça peron sırasından yolcu alır
        public int BoardPassengers()
        {
            if (DockedStation < 0) return 0;
            int boarded = 0;
            var q = Platforms[DockedStation];
            while (Cabin.FreeSeats > 0 && q.TryBoard(out var p))
            {
                Cabin.TryAdd(p);
                boarded++;
            }
            if (boarded > 0) PassengersBoarded?.Invoke(DockedStation, boarded);
            return boarded;
        }

        // Perona rastgele hedefli yeni bir yolcu getirir
        void SpawnPassenger(int origin)
        {
            int dest = Rng.Next(StationCount - 1);
            if (dest >= origin) dest++;
            bool vip = Rng.NextDouble() < config.stations[origin].VipChance;
            int fare = config.fareBase + (int)(config.farePerMeter * Line.ForwardDistance(origin, dest));
            if (vip) fare = (int)(fare * config.vipFareMultiplier);
            float patience = Mathf.Lerp(config.passengerPatience.x, config.passengerPatience.y, (float)Rng.NextDouble());

            var p = new Yolcu { Id = _nextPassengerId++, Origin = origin, Destination = dest, Fare = fare, Patience = patience, Vip = vip };
            if (Platforms[origin].Arrive(p) && vip)
                Telegraph.Push($"Vali {config.stations[origin].DisplayName} peronunda bekliyor ({fare} akçe).");
        }

        // Perona bir vali getirir
        public void SpawnVip(int station)
        {
            int dest = (station + 1 + Rng.Next(StationCount - 1)) % StationCount;
            int fare = (int)((config.fareBase + config.farePerMeter * Line.ForwardDistance(station, dest)) * config.vipFareMultiplier);
            Platforms[station].Arrive(new Yolcu { Id = _nextPassengerId++, Origin = station, Destination = dest, Fare = fare, Patience = 999f, Vip = true });
            Telegraph.Push($"Telgraf: Vali {config.stations[station].DisplayName}'dan {config.stations[dest].DisplayName}'e gidecek!");
        }

        // ---------- atölye ----------

        // Atölyede vagon satın alır
        public bool BuyWagon(int type)
        {
            if (DockedStation < 0 || !config.stations[DockedStation].HasWorkshop) return false;
            if (!train.CanAddWagon || !TrySpend(train.WagonTypes[type].Price)) return false;
            train.AddWagon(type);
            return true;
        }

        public int EngineUpgradeCost => (int)(config.engineUpgradeBaseCost * Mathf.Pow(config.engineUpgradeCostGrowth, EngineLevel));
        public bool CanUpgradeEngine => EngineLevel < config.maxEngineLevel;

        // Atölyede motoru güçlendirir
        public bool UpgradeEngine()
        {
            if (!CanUpgradeEngine || DockedStation < 0 || !config.stations[DockedStation].HasWorkshop) return false;
            if (!TrySpend(EngineUpgradeCost)) return false;
            EngineLevel++;
            train.SetEngineLevel(EngineLevel, config.engineAccelerationPerLevel, config.engineSpeedPerLevel);
            return true;
        }

        // ---------- kanyon ----------

        // Kanyonda bir kareye karo koyar (geri alınabilir komut olarak)
        public bool PlaceCanyonTile(int x, int y)
        {
            if (CanyonSolved || Canyon.IsRock(x, y)) return false;
            CanyonHistory.Do(new KaroKoyKomutu(Canyon, x, y, KanyonIzgarasi.Next(Canyon[x, y])));
            CheckCanyon();
            return true;
        }

        public void UndoCanyon() { if (!CanyonSolved && CanyonHistory.Undo()) CheckCanyon(); }
        public void RedoCanyon() { if (!CanyonSolved && CanyonHistory.Redo()) CheckCanyon(); }

        // Bulmaca çözüldüyse ödülü verir
        void CheckCanyon()
        {
            if (!KanyonCozucu.IsSolved(Canyon, out _)) return;
            CanyonSolved = true;
            Earn(config.canyonReward);
            Telegraph.Push($"Kanyon hattı açıldı! Demiryolu şirketi {config.canyonReward} akçe ödedi.");
        }

        // Kanyon bulmacasını baştan başlatır (dev sürümü)
        public void ResetCanyon()
        {
            Canyon = KanyonBolumu.Create();
            CanyonHistory.Clear();
            CanyonSolved = false;
        }

        // ---------- yardımcılar ----------

        // Treni istasyona taşır ve hemen yanaştırır (dev sürümü)
        public void TeleportTo(int station)
        {
            Undock();
            bandits.ClearAll();
            train.Route.Clear();
            train.Sim.SetState(Line.StationDistance(station), 0f);
            train.Chain.SetLocomotiveDistance(train.Sim.Distance);
            Dock(station);
        }

        // Bulunduğumuz ya da en yakın istasyon
        public int CurrentOrNearestStation()
        {
            if (DockedStation >= 0) return DockedStation;
            return Line.NearestStation(train.RingDistance, out _);
        }

        // Vagonlar değişince ambar ve koltuk sayısını günceller
        void OnChainChanged()
        {
            Cargo.Capacity = train.CargoCapacity;
            Cabin.Capacity = train.PassengerSeats;
        }

        // Vagon kaybolunca telgrafla haber verir
        void OnWagonsLost(Collections.CiftBagliListe<VagonDurumu> part)
        {
            Telegraph.Push($"{part.Count} vagon haydutlara kaldı! Zaman Pusulası (T) ile geri alabilirsin.");
        }
    }
}
