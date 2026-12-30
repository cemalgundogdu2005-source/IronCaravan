using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests
{
    public sealed class LocomotiveSimTests
    {
        static LokomotifOzellikleri Spec() => new LokomotifOzellikleri
        {
            MaxSpeed = 20f, ReverseSpeedFactor = 0.5f, Acceleration = 2f,
            BrakeDeceleration = 8f, Drag = 0f, Mass = 40f,
        };

        [Test]
        public void Throttle_Accelerates_UpToMaxSpeed()
        {
            var sim = new LokomotifFizigi(Spec());
            for (int i = 0; i < 50 * 60; i++) sim.Step(0.02f, 1f, false, 40f);
            Assert.That(sim.Speed, Is.EqualTo(20f).Within(1e-4f));
            Assert.That(sim.Distance, Is.GreaterThan(0f));
        }

        [Test]
        public void HeavyTrain_AcceleratesSlower()
        {
            var light = new LokomotifFizigi(Spec());
            var heavy = new LokomotifFizigi(Spec());
            light.Step(1f, 1f, false, 40f);
            heavy.Step(1f, 1f, false, 80f);
            Assert.That(heavy.Speed, Is.EqualTo(light.Speed * 0.5f).Within(1e-4f));
        }

        [Test]
        public void Brake_StopsWithoutReversing()
        {
            var sim = new LokomotifFizigi(Spec());
            sim.Step(1f, 1f, false, 40f); // 2 m/s
            for (int i = 0; i < 100; i++) sim.Step(0.02f, 0f, true, 40f);
            Assert.That(sim.Speed, Is.EqualTo(0f));
        }

        [Test]
        public void Reverse_IsLimited()
        {
            var sim = new LokomotifFizigi(Spec());
            for (int i = 0; i < 1000; i++) sim.Step(0.1f, -1f, false, 40f);
            Assert.That(sim.Speed, Is.EqualTo(-10f).Within(1e-4f));
        }
    }

    public sealed class TrainChainTests
    {
        static VagonDurumu Car(int id, float length = 5f) => new VagonDurumu { Id = id, Length = length, Mass = 10f };

        static VagonZinciri Train(int wagons)
        {
            var c = new VagonZinciri(new VagonDurumu { Id = 0, Length = 6f, Mass = 40f, Distance = 100f });
            for (int i = 1; i <= wagons; i++) c.AddLast(Car(i));
            return c;
        }

        [Test]
        public void Follow_SpacesCarsBehindLocomotive()
        {
            var c = Train(2);
            c.CouplingGap = 0.5f;
            c.SetLocomotiveDistance(100f);
            var w1 = c.Locomotive.Next.Value;
            var w2 = c.Locomotive.Next.Next.Value;
            Assert.That(w1.Distance, Is.EqualTo(100f - 3f - 2.5f - 0.5f).Within(1e-4f));
            Assert.That(w2.Distance, Is.EqualTo(w1.Distance - 5f - 0.5f).Within(1e-4f));
        }

        [Test]
        public void TotalMass_SumsAllCars()
        {
            Assert.That(Train(3).TotalMass, Is.EqualTo(70f));
        }

        [Test]
        public void InsertAfterLocomotive_PutsWagonFirst()
        {
            var c = Train(2);
            c.InsertAfter(c.Locomotive, Car(99));
            Assert.That(c.Locomotive.Next.Value.Id, Is.EqualTo(99));
            Assert.That(c.WagonCount, Is.EqualTo(3));
        }

        [Test]
        public void DetachLast_Then_Recouple_WhenClose()
        {
            var c = Train(3);
            var detached = c.DetachLast();
            Assert.That(c.WagonCount, Is.EqualTo(2));
            Assert.That(detached.Count, Is.EqualTo(1));

            c.SetLocomotiveDistance(150f); // uzaklaştı
            Assert.That(c.TryRecouple(detached), Is.False);

            c.SetLocomotiveDistance(100f); // eski yerine geri geldi
            Assert.That(c.TryRecouple(detached), Is.True);
            Assert.That(c.WagonCount, Is.EqualTo(3));
            Assert.That(c.Cars.Tail.Value.Id, Is.EqualTo(3));
        }

        [Test]
        public void DetachLast_OnlyLocomotive_ReturnsNull()
        {
            Assert.That(Train(0).DetachLast(), Is.Null);
        }
    }

    public sealed class YenilgiKuraliTestleri
    {
        [Test]
        public void VagonsuzSureDolunca_BirKezKaybeder()
        {
            var k = new YenilgiKurali(10f);
            Assert.That(k.Tick(9f, false, false), Is.False);
            Assert.That(k.CountingDown, Is.True);
            Assert.That(k.Tick(1f, false, false), Is.True);
            Assert.That(k.Tick(1f, false, false), Is.False, "ikinci kez haber vermez");
            Assert.That(k.Lost, Is.True);
        }

        [Test]
        public void VagonBulununca_SureSifirlanir()
        {
            var k = new YenilgiKurali(10f);
            k.Tick(9f, false, false);
            k.Tick(1f, true, false);
            Assert.That(k.TimeLeft, Is.EqualTo(10f));
            Assert.That(k.Tick(9f, false, false), Is.False);
        }

        [Test]
        public void Istasyonda_SureIslemez()
        {
            var k = new YenilgiKurali(10f);
            Assert.That(k.Tick(100f, false, true), Is.False);
            Assert.That(k.TimeLeft, Is.EqualTo(10f));
        }
    }

    public sealed class TrackEditHistoryTests
    {
        sealed class PlaceRail : IKomut
        {
            readonly int[] _map; readonly int _cell;
            public PlaceRail(int[] map, int cell) { _map = map; _cell = cell; }
            public void Execute() => _map[_cell]++;
            public void Undo() => _map[_cell]--;
        }

        [Test]
        public void Undo_200Steps_RestoresInitialMap()
        {
            var map = new int[50];
            var h = new GeriAlGecmisi();
            var rng = new System.Random(3);
            for (int i = 0; i < 200; i++) h.Do(new PlaceRail(map, rng.Next(map.Length)));
            while (h.Undo()) { }
            foreach (var cell in map) Assert.That(cell, Is.Zero);
            Assert.That(h.RedoCount, Is.EqualTo(200));
        }

        [Test]
        public void Redo_ReappliesAndNewCommandClearsRedo()
        {
            var map = new int[3];
            var h = new GeriAlGecmisi();
            h.Do(new PlaceRail(map, 0));
            h.Do(new PlaceRail(map, 1));
            h.Undo();
            Assert.That(map[1], Is.Zero);
            h.Redo();
            Assert.That(map[1], Is.EqualTo(1));
            h.Undo();
            h.Do(new PlaceRail(map, 2)); // yeni dal
            Assert.That(h.RedoCount, Is.Zero);
            Assert.That(h.Redo(), Is.False);
        }
    }
}
