// ====================================================================================================
// NE YAPAR     : Savaş modu: soyguncular gelince E ile son vagonun çatısına geçip nişan alarak savaşırsın.
// ALGORİTMA    : Durum makinesi (kapalı / savaşta) ve ışın atma (raycast).
// NASIL ÇALIŞIR: Normal kamera durur, bu dosya kamerayı çatıya koyar. Fare bakışı, sol tık atışı, R şarjörü yönetir.
// NEREDE KULLANILIR: DevSurum ekler (sadece dev sürümünde).
// ====================================================================================================
using IronCaravan.Game;
using IronCaravan.UI;
using IronCaravan.View;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.Dev
{
    [DefaultExecutionOrder(110)] // tren ve normal kamera yerleştikten sonra
    public sealed class SavasModu : MonoBehaviour
    {
        // Ayarlar
        const KeyCode BattleKey = KeyCode.E;
        const KeyCode ReloadKey = KeyCode.R;
        const int MagazineSize = 6;
        const float ReloadSeconds = 1.2f;
        const float FireInterval = 0.25f;
        const float MouseSpeed = 2.2f;
        const float RoofHeight = 5.2f;
        const float BattleFov = 60f;
        const int WinBonus = 200;

        ArayuzYoneticisi _ui;
        HaydutSistemi _bandits;
        Camera _cam;
        KameraTakip _follow;
        float _normalFov;

        float _yaw, _pitch;
        int _ammo = MagazineSize;
        float _reloadTimer, _fireTimer;
        int _kills;
        bool _raidSeen;

        GameObject _promptBox, _battleBox, _crosshair;
        Text _battleText;
        int _shownAmmo = -1, _shownAlive = -1, _shownKills = -1;
        bool _shownReload;

        public bool InBattle { get; private set; }
        public int Ammo => _ammo;
        public int Kills => _kills;

        // Kamerayı bulur, nişangâhı ve yazıları kurar
        public void Init(ArayuzYoneticisi ui)
        {
            _ui = ui;
            _bandits = ui.Bandits;
            _cam = Camera.main;
            _follow = _cam.GetComponent<KameraTakip>();
            _normalFov = _cam.fieldOfView;
            _bandits.Fired += OnFired;

            var canvas = ui.GetComponentInChildren<Canvas>().transform;
            _promptBox = Box(canvas, "BattlePrompt", new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(760f, 64f), out var prompt);
            prompt.text = "SOYGUNCULAR GELDİ!   E: Savaş modu";
            prompt.color = ArayuzParcalari.Danger;
            _battleBox = Box(canvas, "BattleInfo", new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(980f, 84f), out _battleText);

            var cross = ArayuzParcalari.Rect(canvas, "Crosshair");
            ArayuzParcalari.Place(cross, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
            Line(cross, new Vector2(34f, 3f));
            Line(cross, new Vector2(3f, 34f));
            _crosshair = cross.gameObject;
            RefreshBoxes();
        }

        // Nesne silinince aboneliği bırakır, fareyi serbest bırakır
        void OnDestroy()
        {
            if (_bandits != null) _bandits.Fired -= OnFired;
            if (InBattle) Cursor.lockState = CursorLockMode.None;
        }

        // Tuşları dinler: E ile gir/çık, sol tık ateş, R doldur
        void Update()
        {
            bool menuOpen = _ui.Stack.Top != null;
            if (InBattle && menuOpen) ExitBattle(); // menü açılınca fare lazım
            if (!menuOpen && Time.deltaTime > 0f)
            {
                if (Input.GetKeyDown(BattleKey))
                {
                    if (InBattle) ExitBattle();
                    else if (_bandits.RaidActive) EnterBattle();
                }
                CheckRaidEnd();
                if (InBattle) TickBattle(Time.deltaTime);
            }
            RefreshBoxes();
        }

        // Baskın bitti mi? Savaşta bitirdiyse ödül verir
        void CheckRaidEnd()
        {
            if (_bandits.RaidActive) { _raidSeen = true; return; }
            if (!_raidSeen) return;
            _raidSeen = false;
            if (InBattle)
            {
                ExitBattle();
                if (_kills > 0)
                {
                    _ui.Game.Earn(WinBonus);
                    _ui.Game.Telegraph.Push($"Baskın püskürtüldü! {_kills} soyguncu vuruldu, +{WinBonus} akçe.");
                }
            }
            _kills = 0;
        }

        // Bakışı, şarjörü ve atışı işler
        void TickBattle(float dt)
        {
            _yaw += Input.GetAxis("Mouse X") * MouseSpeed;
            _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * MouseSpeed, -30f, 70f);

            _fireTimer -= dt;
            if (_reloadTimer > 0f)
            {
                _reloadTimer -= dt;
                if (_reloadTimer <= 0f) _ammo = MagazineSize;
                return; // doldururken ateş yok
            }
            if (_ammo == 0 || (Input.GetKeyDown(ReloadKey) && _ammo < MagazineSize)) { _reloadTimer = ReloadSeconds; return; }
            if (Input.GetMouseButtonDown(0) && _fireTimer <= 0f) Fire(new Ray(_cam.transform.position, _cam.transform.forward));
        }

        // Bir mermi harcar ve ışının yönüne ateş eder. true = isabet
        public bool Fire(Ray ray)
        {
            if (_ammo <= 0 || _bandits.Frozen) return false;
            _ammo--;
            _fireTimer = FireInterval;
            // Mermi izi gözün tam içinden değil, sağ alttan (silahtan) çıksın
            Vector3 gun = ray.origin + _cam.transform.right * 0.4f - _cam.transform.up * 0.35f + _cam.transform.forward * 0.6f;
            if (_bandits.TryShoot(ray, gun)) return true;
            _bandits.ShowMiss(gun, ray.origin + ray.direction * 80f);
            return false;
        }

        // Savaş moduna geçer: kamera çatıya, fare kilitli
        public void EnterBattle()
        {
            if (InBattle) return;
            InBattle = true;
            _yaw = 0f;
            _pitch = 12f;
            _ammo = MagazineSize;
            _reloadTimer = 0f;
            _bandits.ManualAim = true;
            _follow.enabled = false;
            _cam.fieldOfView = BattleFov;
            Cursor.lockState = CursorLockMode.Locked;
            PlaceCamera();
        }

        // Normal kameraya döner
        public void ExitBattle()
        {
            if (!InBattle) return;
            InBattle = false;
            _bandits.ManualAim = false;
            _cam.fieldOfView = _normalFov;
            _follow.enabled = true;
            _follow.SnapToTarget();
            Cursor.lockState = CursorLockMode.None;
        }

        // Tren yerine konduktan sonra kamerayı çatıya taşır
        void LateUpdate()
        {
            if (InBattle) PlaceCamera();
        }

        // Kamera son aracın çatısında durur ve arkaya bakar. Vagon koparsa yeni son araca geçer.
        void PlaceCamera()
        {
            var tail = _ui.Game.Train.Chain.Cars.Tail.Value;
            _ui.Game.Train.Evaluate(tail.Distance - tail.Length * 0.35f, out var pos, out var forward);
            var rot = Quaternion.LookRotation(-forward) * Quaternion.Euler(_pitch, _yaw, 0f);
            _cam.transform.SetPositionAndRotation(pos + Vector3.up * RoofHeight, rot);
        }

        // Savaş sırasında vurulanları sayar (zırhlı vagonun vurdukları da sayılır)
        void OnFired(bool hit)
        {
            if (hit && InBattle) _kills++;
        }

        // Hangi kutunun görüneceğini seçer; yazıyı sadece değer değişince yazar
        void RefreshBoxes()
        {
            bool road = _ui.Stack.Top == null;
            SetActive(_promptBox, road && !InBattle && _bandits.RaidActive && _ui.Game.DockedStation < 0);
            SetActive(_battleBox, road && InBattle);
            SetActive(_crosshair, road && InBattle);
            if (!InBattle) return;

            int alive = _bandits.CountAlive();
            bool reload = _reloadTimer > 0f;
            if (_ammo == _shownAmmo && alive == _shownAlive && _kills == _shownKills && reload == _shownReload) return;
            _shownAmmo = _ammo; _shownAlive = alive; _shownKills = _kills; _shownReload = reload;
            string ammo = reload ? "dolduruluyor..." : $"{_ammo}/{MagazineSize}";
            _battleText.text = $"Mermi: {ammo}     Yakındaki soyguncu: {alive}     Vurulan: {_kills}\nSol tık: ateş  ·  R: doldur  ·  E: savaştan çık";
        }

        // Görünürlüğü sadece değişince ayarlar
        static void SetActive(GameObject go, bool on)
        {
            if (go.activeSelf != on) go.SetActive(on);
        }

        // Ortalanmış yazılı kutu
        static GameObject Box(Transform canvas, string name, Vector2 anchor, Vector2 pos, Vector2 size, out Text text)
        {
            var box = ArayuzParcalari.Image(canvas, ArayuzParcalari.PanelColor, name);
            ArayuzParcalari.Place(box.rectTransform, anchor, pos, size);
            text = ArayuzParcalari.Label(box.transform, "", 26, TextAnchor.MiddleCenter, FontStyle.Bold);
            ArayuzParcalari.Stretch(text.rectTransform, 12, 4, 12, 4);
            return box.gameObject;
        }

        // Nişangâhın bir çizgisi
        static void Line(RectTransform parent, Vector2 size)
        {
            var img = ArayuzParcalari.Image(parent, new Color(1f, 0.92f, 0.7f, 0.95f), "Line");
            ArayuzParcalari.Place(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        }
    }
}
