using System.Collections;
using IronCaravan.Game;
using IronCaravan.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IronCaravan.Tests
{
    // Gerçek sahneyi açar ve oyunun ana akışını dolaşır. Herhangi bir hata logu testi düşürür.
    public sealed class OyunAkisiTestleri
    {
        OyunYoneticisi _game;
        ArayuzYoneticisi _ui;

        [UnitySetUp]
        public IEnumerator LoadWorld()
        {
            SceneManager.LoadScene("World");
            yield return null;
            yield return null;
            _game = Object.FindObjectOfType<OyunYoneticisi>();
            _ui = Object.FindObjectOfType<ArayuzYoneticisi>();
            Assert.That(_game, Is.Not.Null);
            Assert.That(_ui, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator StartsInMenu_ThenDocksAtHomeStation()
        {
            Assert.That(_ui.Stack.Top, Is.SameAs(_ui.MainMenu));
            Assert.That(Time.timeScale, Is.EqualTo(0f));

            _ui.Back(); // Yolculuğa Başla
            yield return new WaitForSeconds(0.5f);
            Assert.That(_game.DockedStation, Is.EqualTo(0), "tren Demirkapı peronunda başlar");
            Assert.That(_ui.Stack.Top, Is.SameAs(_ui.Station));
        }

        [UnityTest]
        public IEnumerator EveryScreen_OpensAndCloses()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);

            Ekran[] screens = { _ui.Platform, _ui.Market, _ui.Workshop, _ui.Map, _ui.SiralamaTablosu, _ui.Canyon, _ui.Help, _ui.Pause, _ui.Victory };
            foreach (var s in screens)
            {
                _ui.Show(s);
                yield return null;
                Assert.That(_ui.Stack.Top, Is.SameAs(s));
                _ui.Back();
                yield return null;
            }
            Assert.That(_ui.Stack.Top, Is.SameAs(_ui.Station));
        }

        [UnityTest]
        public IEnumerator Trading_And_Workshop_Work()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);

            int money = _game.Money;
            Assert.That(_game.Buy(1, 5), Is.True, "kömür al");
            Assert.That(_game.Money, Is.LessThan(money));
            Assert.That(_game.Cargo.QuantityOf(1), Is.EqualTo(5));
            Assert.That(_game.Sell(1, 5), Is.True);

            _game.Earn(5000);
            int wagons = _game.Train.Chain.WagonCount;
            Assert.That(_game.BuyWagon(2), Is.True, "zırhlı vagon");
            Assert.That(_game.Train.Chain.WagonCount, Is.EqualTo(wagons + 1));
            _game.Train.ArrangeWagons();
            Assert.That(_game.Train.Chain.Locomotive.Next.Value.Definition, Is.EqualTo(2), "zırhlı öne dizildi");
            Assert.That(_game.BoardPassengers(), Is.GreaterThanOrEqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Journey_Bandits_Detach_And_Rewind()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            _ui.Depart();
            yield return null;

            _game.Director.TriggerBandits(2);
            _game.Director.TriggerStormHere();
            yield return new WaitForSeconds(3f);

            Assert.That(_game.Train.DetachLast() || _game.Train.Detached != null, Is.True);
            int carsWhileDetached = _game.Train.Chain.Cars.Count;
            yield return new WaitForSeconds(1f);
            _game.Train.UndoDetach(); // Zaman Pusulası'nın yaptığı geri alma
            Assert.That(_game.Train.Chain.Cars.Count, Is.GreaterThan(carsWhileDetached));
            Assert.That(_game.Train.Detached, Is.Null);
        }

        [UnityTest]
        public IEnumerator VagonlarKaybolunca_YenilgiEkraniAcilir()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            _ui.Depart();
            _game.Train.DetachedLostSeconds = 0.2f;
            for (int i = 0; i < 5 && _game.Train.Chain.WagonCount > 0; i++)
            {
                _game.Train.DetachLast();
                yield return new WaitForSeconds(0.5f);
            }
            Assert.That(_game.Train.Chain.WagonCount, Is.Zero);
            Assert.That(_game.LoseRule.CountingDown, Is.True, "geri sayım başladı");
            Time.timeScale = 1f;
            _game.ForceDefeat();
            yield return null;
            Assert.That(_ui.Stack.Top, Is.SameAs(_ui.Defeat));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
        }

        // Tekerlek kaymadan yuvarlanmalı: açı = yol / yarıçap. Geri gidince ters döner
        [UnityTest]
        public IEnumerator Wheels_RollWithTheTrain()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            _ui.Depart();
            yield return null;
            var all = Object.FindObjectsOfType<Train.TekerlekDonusu>();
            Assert.That(all.Length, Is.EqualTo(3), "lokomotif ve iki vagon");
            foreach (var w in all) Assert.That(w.DingilSayisi, Is.GreaterThanOrEqualTo(2), w.name);

            var before = new float[all.Length];
            for (int i = 0; i < all.Length; i++) before[i] = all[i].Aci(0);
            _game.Train.Sim.SetState(_game.Train.Sim.Distance + 0.5f, 0f);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
            for (int i = 0; i < all.Length; i++)
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(before[i], all[i].Aci(0))), Is.GreaterThan(20f), all[i].name + " tekerleği dönmüyor");
        }

        // Alınan mal pahalı şehirde otomatik satılır, hemen geri alınmaz
        [UnityTest]
        public IEnumerator AutoTrade_SellsWithProfitInAnotherCity()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            Assert.That(_game.AutoLoad(), Is.GreaterThan(0));
            Assert.That(_game.AutoSell(out _), Is.Zero, "aynı şehirde kâr yok");
            int kinds = _game.Cargo.Count;

            _game.TeleportTo(5); // Bozkır Hanı: lüks mallar pahalı
            yield return new WaitForSeconds(0.6f);
            Assert.That(_game.DockedStation, Is.EqualTo(5));
            int money = _game.Money;
            int sold = _game.AutoSell(out int profit);
            Assert.That(sold, Is.InRange(1, kinds));
            Assert.That(profit, Is.GreaterThan(0));
            Assert.That(_game.Money, Is.GreaterThan(money));
        }

        // Editör önizlemesi oyuna karışmamalı
        [UnityTest]
        public IEnumerator Kestirme_TrenRaydanGiderVeObirIstasyonaYanasir()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            _ui.Depart();
            var train = _game.Train;
            var loco = _game.TrenGorunumu.Locomotive;
            var way = _game.Config.shortcuts[0];
            int money = _game.Money;

            // V, V: aç ve vazgeç, para geri gelir
            Assert.That(_game.ToggleShortcut(), Is.True);
            Assert.That(_game.Money, Is.EqualTo(money - way.Fee));
            Assert.That(_game.ToggleShortcut(), Is.True);
            Assert.That(_game.Money, Is.EqualTo(money));
            Assert.That(_game.ArmedShortcut, Is.EqualTo(-1));

            Assert.That(_game.ToggleShortcut(), Is.True);
            Assert.That(_game.ArmedShortcut, Is.EqualTo(0), "ilk kestirme Demirkapı -> Kervansaray");

            // Yolun tamamını 25 cm adımlarla tara: makasta ve katılmada kopukluk ya da savrulma olmamalı
            float start = train.Sim.Distance;
            train.Evaluate(start, out var lastPos, out var lastDir);
            for (float d = start + 0.25f; d < start + _game.ShortcutTracks[0].Length + 100f; d += 0.25f)
            {
                train.Evaluate(d, out var pos, out var dir);
                Assert.That(Vector3.Distance(pos, lastPos), Is.LessThan(0.3f), $"yol {d - start:0.0}. metrede kopuk");
                Assert.That(Vector3.Angle(dir, lastDir), Is.LessThan(6f), $"yol {d - start:0.0}. metrede kırık");
                lastPos = pos;
                lastDir = dir;
            }

            // Tam hızla sür: tren her karede rayın üstünde olmalı
            Time.timeScale = 3f;
            float timeout = Time.time + 60f;
            float seen = train.Sim.Distance;
            float farthest = 0f;
            bool wasOnShortcut = false, shot = false;
            yield return null;
            seen = train.Sim.Distance;
            while (Time.time < timeout && !(wasOnShortcut && !train.OnShortcut))
            {
                train.Sim.SetState(train.Sim.Distance, 12f);
                yield return null;
                // Görsel LateUpdate'te yerleşir, yani bir önceki karenin mesafesini gösterir
                train.Evaluate(seen, out var expected, out _);
                farthest = Mathf.Max(farthest, Vector3.Distance(loco.position, expected));
                seen = train.Sim.Distance;
                wasOnShortcut |= train.OnShortcut;
                if (!shot && train.OnShortcut && train.Route.MetersToMerge(train.Sim.Distance) < _game.ShortcutTracks[0].Length * 0.75f)
                {
                    shot = true;
                    yield return EkranGoruntusuTuru.Shot("10_kestirme");
                    yield return null;
                    seen = train.Sim.Distance;
                }
            }
            Time.timeScale = 1f;
            Debug.Log($"[KESTIRME] raydan en fazla sapma {farthest:0.000} m");
            Assert.That(wasOnShortcut, Is.True, "kestirmeye girdi");
            Assert.That(train.OnShortcut, Is.False, "ana raya katıldı");
            Assert.That(farthest, Is.LessThan(0.1f), "tren ışınlanmamalı");

            // Kervansaray peronunda durunca yanaşır
            train.Sim.SetState(train.Sim.Distance + 20f, 0f);
            yield return new WaitForSeconds(0.3f);
            Assert.That(_game.DockedStation, Is.EqualTo(way.To));
        }

        [UnityTest]
        public IEnumerator Kestirme_VyeBasilmazsaAnaRaydanDevamEder()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            _ui.Depart();
            var train = _game.Train;
            train.Sim.SetState(train.Sim.Distance + 80f, 10f);
            yield return new WaitForSeconds(0.2f);
            Assert.That(train.OnShortcut, Is.False);
            Assert.That(_game.Line.LineAt(train.RingDistance), Is.EqualTo(0));
        }

        // Kestirmeler ana raya sadece iki ucunda değer, istasyonların içinden geçmez
        [UnityTest]
        public IEnumerator Kestirme_RaylariTemizGecer()
        {
            yield return null;
            string report = "";
            for (int k = 0; k < _game.ShortcutTracks.Length; k++)
            {
                var t = _game.ShortcutTracks[k];
                float nearest = float.MaxValue, turn = 0f;
                Vector3 before = Vector3.zero;
                for (float d = 0f; d < t.Length; d += 2f)
                {
                    t.Evaluate(d, out var p, out var f);
                    if (d > 0f) turn = Mathf.Max(turn, Vector3.Angle(before, f));
                    before = f;
                    if (d < 45f || d > t.Length - 45f) continue;
                    for (float r = 0f; r < _game.Track.Length; r += 2f)
                    {
                        _game.Track.Evaluate(r, out var q, out _);
                        nearest = Mathf.Min(nearest, Vector3.Distance(p, q));
                    }
                }
                Assert.That(nearest, Is.GreaterThan(8f), t.name + " ana raya fazla yakın");
                Assert.That(turn, Is.LessThan(10f), t.name + " fazla keskin");
                report += $"[KESTIRME] {t.name} uzunluk {t.Length:0} en yakin {nearest:0.0} donus {turn:0.0}\n";
            }
            Debug.Log(report);

            // Kuşbakışı fotoğraf
            _ui.Back();
            Object.FindObjectOfType<View.KameraTakip>().enabled = false;
            _ui.GetComponentInChildren<Canvas>().enabled = false;
            Camera.main.farClipPlane = 1000f;
            Camera.main.transform.SetPositionAndRotation(new Vector3(45f, 250f, 65f), Quaternion.Euler(90f, 0f, 0f));
            yield return EkranGoruntusuTuru.Shot("11_kusbakisi");

            _ui.GetComponentInChildren<Canvas>().enabled = true;
            _ui.Show(_ui.Map);
            yield return null;
            foreach (var b in Object.FindObjectsOfType<UnityEngine.UI.Button>())
                if (b.GetComponentInChildren<UnityEngine.UI.Text>().text == _game.Station(3).DisplayName) b.onClick.Invoke();
            yield return EkranGoruntusuTuru.Shot("06b_kestirme");
        }

        [UnityTest]
        public IEnumerator Preview_IsRemovedInPlay()
        {
            yield return null;
            Assert.That(GameObject.Find("Onizleme"), Is.Null);
            Assert.That(Object.FindObjectsOfType<World.IstasyonGorunumu>().Length, Is.EqualTo(_game.StationCount));
        }

        [UnityTest]
        public IEnumerator Canyon_SolutionPaysReward()
        {
            _ui.Back();
            yield return new WaitForSeconds(0.5f);
            int before = _game.Money;

            // KanyonBolumu haritasının çözümü (her karo için kaç kez tıklanacağı Cycle sırasına göre)
            (int x, int y, int clicks)[] solution =
            {
                (0, 1, 1), (1, 1, 1), (2, 1, 5), (2, 2, 3), (3, 2, 1), (4, 2, 1),
                (5, 2, 5), (5, 3, 3), (6, 3, 1), (7, 3, 1), (8, 3, 5), (8, 4, 3),
            };
            foreach (var (x, y, clicks) in solution)
                for (int i = 0; i < clicks; i++) _game.PlaceCanyonTile(x, y);

            Assert.That(_game.CanyonSolved, Is.True);
            Assert.That(_game.Money, Is.EqualTo(before + _game.Config.canyonReward));
            yield return null;
        }
    }
}
