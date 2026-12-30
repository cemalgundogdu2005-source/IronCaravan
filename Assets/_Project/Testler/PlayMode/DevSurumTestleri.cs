using System.Collections;
using IronCaravan.Dev;
using IronCaravan.Game;
using IronCaravan.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IronCaravan.Tests
{
    // Dev sürümü: menüden her yere ulaşım, yolda baskın ve savaş modu.
    public sealed class DevSurumTestleri
    {
        OyunYoneticisi _game;
        ArayuzYoneticisi _ui;

        [UnityTearDown]
        public IEnumerator KapatDev()
        {
            DevSurum.Active = false;
            Cursor.lockState = CursorLockMode.None;
            Time.timeScale = 1f;
            yield return null;
        }

        IEnumerator Yukle(bool dev)
        {
            DevSurum.Active = dev;
            SceneManager.LoadScene("World");
            yield return null;
            yield return null;
            _game = Object.FindObjectOfType<OyunYoneticisi>();
            _ui = Object.FindObjectOfType<ArayuzYoneticisi>();
        }

        [UnityTest]
        public IEnumerator NormalOyunda_DevParcalariYok()
        {
            yield return Yukle(false);
            Assert.That(Object.FindObjectOfType<DevKontrol>(), Is.Null);
            Assert.That(Object.FindObjectOfType<SavasModu>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator DevMenusu_HerDugmeCalisir()
        {
            yield return Yukle(true);
            var dev = Object.FindObjectOfType<DevKontrol>();
            dev.ToggleMenu();
            yield return EkranGoruntusuTuru.Shot("d1_dev_menu");
            Assert.That(_ui.Stack.Top, Is.SameAs(dev.Menu));

            (string label, Ekran screen)[] acilanlar =
            {
                ("Pazar", _ui.Market), ("Peron", _ui.Platform), ("Atölye", _ui.Workshop), ("Kanyon bulmacası", _ui.Canyon),
                ("Harita ve rotalar", _ui.Map), ("Kervan sıralaması", _ui.SiralamaTablosu), ("Zafer ekranı", _ui.Victory),
            };
            foreach (var (label, screen) in acilanlar)
            {
                _ui.CloseAll();
                dev.ToggleMenu();
                Bas(dev, label);
                yield return null;
                Assert.That(_ui.Stack.Top, Is.SameAs(screen), label);
            }

            // Işınlanınca istasyona yanaşır ve o istasyonda alışveriş yapılabilir
            for (int i = 0; i < _game.StationCount; i++)
            {
                _ui.CloseAll();
                dev.ToggleMenu();
                Bas(dev, _game.Station(i).DisplayName);
                yield return null;
                Assert.That(_game.DockedStation, Is.EqualTo(i));
                Assert.That(_ui.Stack.Top, Is.SameAs(_ui.Station));
            }

            foreach (var label in new[] { "Burada fırtına", "Son vagonu kopar", "Vali getir", "Zırhlı vagon ekle", "Kanyonu sıfırla", "Soyguncu baskını" })
            {
                _ui.CloseAll();
                dev.ToggleMenu();
                Bas(dev, label);
                yield return null;
            }
            Assert.That(_ui.Bandits.RaidActive, Is.True, "baskın başladı");
        }

        [UnityTest]
        public IEnumerator YoldaBaskinGelir_SavasModundaVurulur()
        {
            yield return Yukle(true);
            var savas = Object.FindObjectOfType<SavasModu>();
            var follow = Object.FindObjectOfType<View.KameraTakip>();
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            _ui.Depart();
            _game.Train.Sim.SetState(_game.Train.Sim.Distance + 60f, 14f);

            for (float t = 0f; t < 12f && !_ui.Bandits.RaidActive; t += Time.deltaTime) yield return null;
            Assert.That(_ui.Bandits.RaidActive, Is.True, "yolda baskın kendiliğinden gelir");
            yield return new WaitForSeconds(3f);
            yield return EkranGoruntusuTuru.Shot("d2_baskin");

            savas.EnterBattle();
            Assert.That(follow.enabled, Is.False);
            yield return null;
            yield return EkranGoruntusuTuru.Shot("d3_savas");

            var hedef = CanliHaydut();
            Assert.That(hedef, Is.Not.Null);
            int mermi = savas.Ammo;
            var cam = Camera.main.transform;
            bool isabet = savas.Fire(new Ray(cam.position, hedef.transform.position + Vector3.up * 1.2f - cam.position));
            Assert.That(isabet, Is.True, "nişan alınan haydut vurulur");
            Assert.That(savas.Ammo, Is.EqualTo(mermi - 1));
            Assert.That(savas.Kills, Is.EqualTo(1));

            _ui.Bandits.ClearAll();
            int para = _game.Money;
            yield return null;
            yield return null;
            Assert.That(savas.InBattle, Is.False, "baskın bitince normal kameraya döner");
            Assert.That(follow.enabled, Is.True);
            Assert.That(_game.Money, Is.GreaterThan(para), "ödül verildi");
        }

        // Etiketi verilen dev menüsü düğmesine basar
        static void Bas(DevKontrol dev, string label)
        {
            foreach (var b in dev.Menu.Root.GetComponentsInChildren<UnityEngine.UI.Button>())
            {
                if (b.GetComponentInChildren<UnityEngine.UI.Text>().text != label) continue;
                b.onClick.Invoke();
                return;
            }
            Assert.Fail("düğme yok: " + label);
        }

        static Haydut CanliHaydut()
        {
            foreach (var h in Object.FindObjectsOfType<Haydut>()) if (h.Alive) return h;
            return null;
        }
    }
}
