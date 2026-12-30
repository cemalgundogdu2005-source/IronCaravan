// ====================================================================================================
// NE YAPAR     : Oyun sırasındaki gösterge: hız, para, ambar, telgraf, pusula.
// ALGORİTMA    : Değişim denetimi.
// NASIL ÇALIŞIR: Metin sadece değer değişince yazılır, böylece her karede çöp (GC) oluşmaz.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using IronCaravan.Game;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI
{
    // Oyun içi gösterge. Kural: metin sadece değer DEĞİŞİNCE yazılır; hız gibi her kare değişen
    // sayılar SayiOnbellegi'ten gelir -> sürüş sırasında sıfır string üretimi.
    public sealed class Gosterge
    {
        readonly ArayuzYoneticisi _ui;
        readonly GameObject _root;
        readonly Text _speed, _money, _cargo, _telegraph, _next, _status;
        readonly RectTransform _compassFill;
        readonly Image _compassFillImage;
        readonly GameObject _telegraphBox;

        int _shownSpeed = int.MinValue, _shownMoney = -1, _shownCargo = -1, _shownSeats = -1, _shownSeatCap = -1, _shownCargoCap = -1;
        int _shownNext = -1, _shownNextMeters = -1, _shownStatus = -1, _shownDetachedSec = -1, _shownSwitch = -99, _shownSwitchMeters = -1;
        string _shownTelegraph;

        // Göstergenin kutularını ve yazılarını bir kez kurar
        public Gosterge(ArayuzYoneticisi ui, Transform canvas)
        {
            _ui = ui;
            var rt = ArayuzParcalari.Stretch(ArayuzParcalari.Rect(canvas, "HUD"));
            _root = rt.gameObject;

            // Sol üst: hız + para + ambar
            var stats = ArayuzParcalari.Image(rt, ArayuzParcalari.PanelColor, "Stats");
            ArayuzParcalari.Place(stats.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(420f, 200f));
            var col = ArayuzParcalari.Column(stats.transform, 2f, 16);
            ArayuzParcalari.Stretch((RectTransform)col.transform);
            var speedRow = ArayuzParcalari.Row(col.transform, 6f);
            ArayuzParcalari.Size(speedRow, -1, 64);
            _speed = ArayuzParcalari.Label(speedRow.transform, "0", 56, TextAnchor.LowerLeft, FontStyle.Bold);
            _speed.color = ArayuzParcalari.Accent;
            ArayuzParcalari.Size(_speed, 130, 64);
            var unit = ArayuzParcalari.Label(speedRow.transform, "km/sa", 24, TextAnchor.LowerLeft);
            unit.color = ArayuzParcalari.MutedText;
            ArayuzParcalari.Size(unit, 120, 56);
            _money = ArayuzParcalari.Label(col.transform, "", 26);
            ArayuzParcalari.Size(_money, -1, 36);
            _cargo = ArayuzParcalari.Label(col.transform, "", 22);
            ArayuzParcalari.Size(_cargo, -1, 60);
            _cargo.color = ArayuzParcalari.MutedText;

            // Üst orta: telgraf
            var tg = ArayuzParcalari.Image(rt, new Color(0.93f, 0.87f, 0.72f, 0.95f), "Telegraph");
            ArayuzParcalari.Place(tg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(820f, 70f));
            _telegraphBox = tg.gameObject;
            _telegraph = ArayuzParcalari.Label(tg.transform, "", 24, TextAnchor.MiddleCenter, FontStyle.Italic);
            _telegraph.color = new Color(0.2f, 0.14f, 0.08f);
            ArayuzParcalari.Stretch(_telegraph.rectTransform, 16, 4, 16, 4);

            // Sağ üst: Zaman Pusulası + durum
            var compass = ArayuzParcalari.Image(rt, ArayuzParcalari.PanelColor, "Compass");
            ArayuzParcalari.Place(compass.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(360f, 120f));
            var cl = ArayuzParcalari.Label(compass.transform, "ZAMAN PUSULASI  [T]", 20, TextAnchor.UpperLeft, FontStyle.Bold);
            cl.color = ArayuzParcalari.Accent;
            ArayuzParcalari.Stretch(cl.rectTransform, 16, 12, 16, 70);
            var bg = ArayuzParcalari.Image(compass.transform, new Color(0f, 0f, 0f, 0.5f), "Bar");
            ArayuzParcalari.Stretch(bg.rectTransform, 16, 46, 16, 54);
            _compassFillImage = ArayuzParcalari.Image(bg.transform, new Color(0.45f, 0.75f, 0.95f), "Fill");
            _compassFill = _compassFillImage.rectTransform;
            _compassFill.anchorMin = Vector2.zero;
            _compassFill.anchorMax = Vector2.one;
            _compassFill.offsetMin = _compassFill.offsetMax = Vector2.zero;
            _status = ArayuzParcalari.Label(compass.transform, "", 20, TextAnchor.UpperLeft);
            ArayuzParcalari.Stretch(_status.rectTransform, 16, 76, 16, 6);

            // Alt orta: sıradaki istasyon
            var next = ArayuzParcalari.Image(rt, ArayuzParcalari.PanelColor, "Next");
            ArayuzParcalari.Place(next.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(700f, 92f));
            _next = ArayuzParcalari.Label(next.transform, "", 24, TextAnchor.MiddleCenter);
            ArayuzParcalari.Stretch(_next.rectTransform, 12, 0, 12, 0);

            // Sol alt: tuşlar
            var keysBg = ArayuzParcalari.Image(rt, ArayuzParcalari.PanelColor, "Keys");
            ArayuzParcalari.Place(keysBg.rectTransform, new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(560f, 56f));
            var keys = ArayuzParcalari.Label(keysBg.transform, "W/S ileri-geri · Boşluk fren · Fare haydut vur\nV kestirme · T geri sar · Esc menü · F1-F6 sunum", 18, TextAnchor.MiddleLeft);
            keys.color = ArayuzParcalari.MutedText;
            ArayuzParcalari.Stretch(keys.rectTransform, 14, 4, 10, 4);
        }

        // Göstergeyi açar ya da gizler
        public void SetVisible(bool visible)
        {
            if (_root.activeSelf != visible) _root.SetActive(visible);
        }

        // Değişen değerleri günceller, değişmeyene dokunmaz
        public void Tick()
        {
            if (!_root.activeSelf) return;
            var game = _ui.Game;
            var train = game.Train;

            int speed = Mathf.RoundToInt(Mathf.Abs(train.Sim.Speed) * 3.6f);
            if (speed != _shownSpeed) { _shownSpeed = speed; _speed.text = SayiOnbellegi.Get(speed); }

            if (game.Money != _shownMoney)
            {
                _shownMoney = game.Money;
                _money.text = $"Akçe: {game.Money}  /  hedef {game.Config.goalMoney}";
            }

            int cargo = Mathf.RoundToInt(game.Cargo.Weight), cargoCap = Mathf.RoundToInt(game.Cargo.Capacity);
            if (cargo != _shownCargo || cargoCap != _shownCargoCap || game.Cabin.Count != _shownSeats || game.Cabin.Capacity != _shownSeatCap)
            {
                _shownCargo = cargo; _shownCargoCap = cargoCap; _shownSeats = game.Cabin.Count; _shownSeatCap = game.Cabin.Capacity;
                _cargo.text = $"Ambar: {cargo}/{cargoCap} ton\nYolcu: {game.Cabin.Count}/{game.Cabin.Capacity}   Vagon: {train.Chain.WagonCount}";
            }

            var tele = game.Telegraph.Current;
            if (!ReferenceEquals(tele, _shownTelegraph))
            {
                _shownTelegraph = tele;
                _telegraphBox.SetActive(tele != null);
                if (tele != null) _telegraph.text = tele;
            }

            var compass = _ui.Compass.Compass;
            _compassFill.anchorMax = new Vector2(compass.Charge, 1f);

            UpdateStatus(game);
            UpdateNextStation(game);
        }

        // Sağ üstteki durum yazısı: geri sarma, kopan vagon, fırtına, haydut
        void UpdateStatus(OyunYoneticisi game)
        {
            int status;
            bool losing = game.LoseRule.CountingDown;
            int detachedSec = Mathf.CeilToInt(losing ? game.LoseRule.TimeLeft : game.Train.DetachedTimeLeft);
            if (_ui.Compass.Rewinding) status = 1;
            else if (losing) status = 5;
            else if (game.Train.Detached != null) status = 2;
            else if (game.InStorm) status = 3;
            else if (_ui.Bandits.ActiveCount > 0) status = 4;
            else status = 0;
            if (status == 4) detachedSec = _ui.Bandits.ActiveCount; // sayı değişince yazı yenilensin

            if (status == _shownStatus && detachedSec == _shownDetachedSec) return;
            _shownStatus = status;
            _shownDetachedSec = detachedSec;
            switch (status)
            {
                case 1: _status.text = "Geri sarılıyor..."; _status.color = new Color(0.45f, 0.75f, 0.95f); break;
                case 2: _status.text = $"Kopan vagon! {detachedSec} sn içinde geri dön"; _status.color = ArayuzParcalari.Danger; break;
                case 3: _status.text = "Tuz fırtınası: hız sınırlı"; _status.color = ArayuzParcalari.Accent; break;
                case 4: _status.text = $"{_ui.Bandits.ActiveCount} haydut peşinde!"; _status.color = ArayuzParcalari.Danger; break;
                case 5: _status.text = $"Vagonun kalmadı! {detachedSec} sn: T ya da atölye"; _status.color = ArayuzParcalari.Danger; break;
                default: _status.text = "Yol açık"; _status.color = ArayuzParcalari.MutedText; break;
            }
        }

        // Alttaki "sıradaki istasyon" yazısı
        void UpdateNextStation(OyunYoneticisi game)
        {
            float d = game.Train.RingDistance;
            int near = game.Line.NearestStation(d, out float gap);
            int target;
            float meters;
            if (gap <= game.PlatformHalfLength) { target = near; meters = 0f; }
            else target = game.Line.NextStationAhead(d, out meters);
            if (meters > 0f) meters += game.Train.Route.MetersToMerge(game.Train.Sim.Distance); // kestirmenin kalanı

            // Makasın durumu: 1000+ = kestirme seçili, 0+ = önündeki ilk kestirme
            int armed = game.ArmedShortcut;
            int next = game.NextShortcut(out float toSwitch);
            int switchState = armed >= 0 ? 1000 + armed : next;
            int m = Mathf.RoundToInt(meters / 10f) * 10;
            int sm = Mathf.RoundToInt(toSwitch / 10f) * 10;
            if (target == _shownNext && m == _shownNextMeters && switchState == _shownSwitch && sm == _shownSwitchMeters) return;
            _shownSwitch = switchState;
            _shownSwitchMeters = sm;
            _shownNext = target;
            _shownNextMeters = m;
            string name = game.Station(target).DisplayName;
            string first = meters <= 0f ? $"{name} peronundasın: durmak için fren (Boşluk)" : $"Sıradaki istasyon: {name}  ·  {m} m";
            _next.text = first + "\n" + SwitchText(game, armed, next, sm);
        }

        // Makas satırı: V'ye basılırsa ne olacağını yazar
        static string SwitchText(OyunYoneticisi game, int armed, int next, int meters)
        {
            if (armed >= 0) return $"MAKAS AÇIK: {game.Station(game.Config.shortcuts[armed].To).DisplayName} kestirmesi  ·  vazgeç [V]";
            if (next < 0) return "";
            var way = game.Config.shortcuts[next];
            return $"[V] Kestirme: {game.Station(way.To).DisplayName}  ·  {way.Fee} akçe  ·  {meters} m sonra";
        }
    }
}
