// ====================================================================================================
// NE YAPAR     : Dev sürümünün kontrolü: Tab ile dev menüsü ve yolda kendiliğinden gelen baskınlar.
// ALGORİTMA    : Geri sayım, O(1).
// NASIL ÇALIŞIR: Tren yoldayken sayaç işler, süre dolunca haydut dalgası çağırır.
// NEREDE KULLANILIR: DevSurum ekler (sadece dev sürümünde).
// ====================================================================================================
using IronCaravan.UI;
using IronCaravan.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.Dev
{
    public sealed class DevKontrol : MonoBehaviour
    {
        // Ayarlar: baskın ne zaman gelsin, kaç kişi olsun
        const KeyCode MenuKey = KeyCode.Tab;
        const float FirstRaid = 8f;
        const float RaidInterval = 35f;
        const int RaidMin = 4, RaidMax = 7;

        ArayuzYoneticisi _ui;
        DevMenuEkrani _menu;
        GameObject _hint;
        float _raidTimer = FirstRaid;

        public DevMenuEkrani Menu => _menu;
        public bool AutoRaids { get; set; } = true;

        // Dev menüsünü ve sağ alttaki ipucunu kurar
        public void Init(ArayuzYoneticisi ui)
        {
            _ui = ui;
            var canvas = ui.GetComponentInChildren<Canvas>().transform;
            _menu = new DevMenuEkrani(this);
            _menu.Create(ui, canvas);

            var box = ArayuzParcalari.Image(canvas, ArayuzParcalari.PanelColor, "DevHint");
            ArayuzParcalari.Place(box.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(430f, 44f));
            var text = ArayuzParcalari.Label(box.transform, "DEV SÜRÜM  ·  Tab: dev menüsü", 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.color = ArayuzParcalari.Accent;
            ArayuzParcalari.Stretch(text.rectTransform);
            _hint = box.gameObject;
        }

        // Tab tuşunu dinler, baskın sayacını işletir
        void Update()
        {
            if (Input.GetKeyDown(MenuKey)) ToggleMenu();
            bool open = _ui.Stack.Top == _menu;
            if (_hint.activeSelf == open) _hint.SetActive(!open);

            float dt = Time.deltaTime;
            if (dt > 0f) TickRaid(dt);
        }

        // Menü açıksa kapatır, kapalıysa açar
        public void ToggleMenu()
        {
            if (_ui.Stack.Top == _menu) _ui.Back();
            else if (!_ui.Stack.Contains(_menu)) _ui.Show(_menu);
        }

        // Yolda ve baskın yokken geri sayar; istasyonda sayaç başa döner
        void TickRaid(float dt)
        {
            var game = _ui.Game;
            if (game.DockedStation >= 0) { _raidTimer = FirstRaid; return; }
            if (!AutoRaids || _ui.Bandits.RaidActive) return;
            if ((_raidTimer -= dt) > 0f) return;
            StartRaid();
        }

        // Baskını hemen başlatır
        public void StartRaid()
        {
            _raidTimer = RaidInterval;
            _ui.Game.Director.TriggerBandits(Random.Range(RaidMin, RaidMax + 1));
        }
    }
}
