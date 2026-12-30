// ====================================================================================================
// NE YAPAR     : Arayüzü kurar, ekranları açıp kapatır.
// ALGORİTMA    : EkranYigini'ni kullanır.
// NASIL ÇALIŞIR: En üstteki ekran oyunun durup durmayacağını ve trenin kilitlenip kilitlenmeyeceğini belirler.
// NEREDE KULLANILIR: Sahnedeki UI nesnesi.
// ====================================================================================================
using IronCaravan.Game;
using IronCaravan.UI.Screens;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IronCaravan.UI
{
    // Arayüzün kökü: tuvali kurar, ekranları bir kez yaratır, ekran yığınını yönetir.
    // Esc her zaman Back'tir. Yığının tepesindeki ekran zamanı ve tren kontrolünü belirler.
    public sealed class ArayuzYoneticisi : MonoBehaviour
    {
        [SerializeField] OyunYoneticisi game;
        [SerializeField] ZamanPusulasiKontrol compass;
        [SerializeField] HaydutSistemi bandits;

        readonly EkranYigini _stack = new EkranYigini();
        Gosterge _hud;
        Transform _canvas;

        public OyunYoneticisi Game => game;
        public ZamanPusulasiKontrol Compass => compass;
        public HaydutSistemi Bandits => bandits;
        public EkranYigini Stack => _stack;

        public AnaMenuEkrani MainMenu { get; private set; }
        public YardimEkrani Help { get; private set; }
        public MolaEkrani Pause { get; private set; }
        public IstasyonEkrani Station { get; private set; }
        public PeronEkrani Platform { get; private set; }
        public PazarEkrani Market { get; private set; }
        public AtolyeEkrani Workshop { get; private set; }
        public HaritaEkrani Map { get; private set; }
        public SiralamaEkrani SiralamaTablosu { get; private set; }
        public KanyonEkrani Canyon { get; private set; }
        public ZaferEkrani Victory { get; private set; }
        public YenilgiEkrani Defeat { get; private set; }

        // Tuvali, göstergeyi ve bütün ekranları bir kez kurar
        void Awake()
        {
            _canvas = CreateCanvas();
            EnsureEventSystem();

            _hud = new Gosterge(this, _canvas); // önce HUD: ekranlar üstünde çizilsin
            MainMenu = Create(new AnaMenuEkrani());
            Help = Create(new YardimEkrani());
            Pause = Create(new MolaEkrani());
            Station = Create(new IstasyonEkrani());
            Platform = Create(new PeronEkrani());
            Market = Create(new PazarEkrani());
            Workshop = Create(new AtolyeEkrani());
            Map = Create(new HaritaEkrani());
            SiralamaTablosu = Create(new SiralamaEkrani());
            Canyon = Create(new KanyonEkrani());
            Victory = Create(new ZaferEkrani());
            Defeat = Create(new YenilgiEkrani());
        }

        // Nesne açılınca olaylara abone ol (haber almaya başla)
        void OnEnable()
        {
            game.Docked += OnDocked;
            game.Victory += OnVictory;
            game.Defeat += OnDefeat;
        }

        // Nesne kapanınca abonelikten çık (haber almayı bırak)
        void OnDisable()
        {
            game.Docked -= OnDocked;
            game.Victory -= OnVictory;
            game.Defeat -= OnDefeat;
        }

        // Oyun ana menüyle açılır
        void Start()
        {
            Show(MainMenu);
            ApplyTopScreen(); // ilk karede tren menü açıkken yanaşmasın
        }

        // Esc'yi dinler, açık ekranı ve göstergeyi günceller
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_stack.Top != null) _stack.Top.OnBack();
                else Show(Pause);
            }

            _stack.Top?.Tick();
            ApplyTopScreen();
            _hud.Tick();
        }

        // Yığının tepesindeki ekran zamanı, tren kontrolünü ve HUD'u belirler
        void ApplyTopScreen()
        {
            var top = _stack.Top;
            Time.timeScale = top != null && top.PausesGame ? 0f : 1f;
            game.Train.ControlsEnabled = top == null || !top.LocksTrain;
            _hud.SetVisible(top == null || !top.HidesHud);
        }

        // Ekranı aç: yığına ekle
        public void Show(Ekran screen) => _stack.Push(screen);
        // Geri dön: yığının üstündeki ekranı çıkar
        public void Back() => _stack.Pop();

        // İstasyondan kalkış: bütün menüleri kapat, treni serbest bırak
        public void Depart()
        {
            _stack.Clear();
            game.Undock();
        }

        // Bütün ekranları kapat
        public void CloseAll() => _stack.Clear();

        // Sahneyi baştan yükler
        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // Tren perona yanaşınca istasyon menüsünü açar
        void OnDocked(int station)
        {
            _stack.Clear();
            Show(Station);
        }

        // Hedef paraya ulaşılınca zafer ekranı
        void OnVictory() => Show(Victory);

        // Kaybedince açık ekranları kapatıp yenilgi ekranını açar
        void OnDefeat()
        {
            _stack.Clear();
            Show(Defeat);
        }

        T Create<T>(T screen) where T : Ekran
        {
            screen.Create(this, _canvas);
            return screen;
        }

        // Arayüzün çizildiği tuvali kurar, 1920x1080'e göre ölçekler
        Transform CreateCanvas()
        {
            var go = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        // Tıklamaların çalışması için gereken sistemi, yoksa ekler
        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindObjectOfType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }
}
