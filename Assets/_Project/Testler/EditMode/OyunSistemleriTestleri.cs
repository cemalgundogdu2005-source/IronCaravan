using System.Diagnostics;
using IronCaravan.Collections;
using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests
{
    public sealed class PlatformTests
    {
        static Yolcu P(int id, bool vip = false, float patience = 100f) =>
            new Yolcu { Id = id, Destination = 1, Fare = 10, Patience = patience, Vip = vip };

        [Test]
        public void Boarding_IsFifo_VipJumpsTheLine()
        {
            var q = new PeronSirasi(8);
            q.Arrive(P(1)); q.Arrive(P(2)); q.Arrive(P(99, vip: true)); q.Arrive(P(3));
            Assert.That(q.TryBoard(out var p) && p.Id == 99, "vali önce biner");
            Assert.That(q.TryBoard(out p) && p.Id == 1);
            Assert.That(q.TryBoard(out p) && p.Id == 2);
            Assert.That(q.TryBoard(out p) && p.Id == 3);
            Assert.That(q.TryBoard(out _), Is.False);
        }

        [Test]
        public void ImpatientPassenger_IsSkipped_NotRemovedFromMiddle()
        {
            var q = new PeronSirasi(8);
            q.Arrive(P(1, patience: 100f));
            q.Arrive(P(2, patience: 1f)); // sabırsız
            q.Arrive(P(3, patience: 100f));
            Assert.That(q.Tick(2f), Is.EqualTo(1));
            Assert.That(q.Waiting, Is.EqualTo(2));
            Assert.That(q.TryBoard(out var p) && p.Id == 1);
            Assert.That(q.TryBoard(out p) && p.Id == 3, "iptal edilen atlandı");
        }

        [Test]
        public void Slots_AreRecycled_NoGrowth()
        {
            var q = new PeronSirasi(3);
            for (int round = 0; round < 50; round++)
            {
                Assert.That(q.Arrive(P(round)));
                Assert.That(q.TryBoard(out var p) && p.Id == round);
            }
            q.Arrive(P(1)); q.Arrive(P(2)); q.Arrive(P(3));
            Assert.That(q.Arrive(P(4)), Is.False, "peron dolu");
        }

        [Test]
        public void Cabin_DisembarksAtDestination()
        {
            var c = new YolcuKabini(16) { Capacity = 4 };
            c.TryAdd(new Yolcu { Destination = 2, Fare = 10 });
            c.TryAdd(new Yolcu { Destination = 3, Fare = 20 });
            c.TryAdd(new Yolcu { Destination = 2, Fare = 30 });
            Assert.That(c.Disembark(2, out int n), Is.EqualTo(40));
            Assert.That(n, Is.EqualTo(2));
            Assert.That(c.Count, Is.EqualTo(1));
            Assert.That(c[0].Destination, Is.EqualTo(3));
        }
    }

    public sealed class EventTests
    {
        [Test]
        public void Scheduler_PopsInTimeOrder_OnlyWhenDue()
        {
            var s = new OlayZamanlayici();
            s.ScheduleAt(new OyunOlayi { Kind = OlayTuru.BanditWave }, 10f);
            s.ScheduleAt(new OyunOlayi { Kind = OlayTuru.StormStart }, 5f);
            s.Advance(4f);
            Assert.That(s.TryPopDue(out _), Is.False);
            s.Advance(2f);
            Assert.That(s.TryPopDue(out var e) && e.Kind == OlayTuru.StormStart);
            Assert.That(s.TryPopDue(out _), Is.False);
            s.Advance(10f);
            Assert.That(s.TryPopDue(out e) && e.Kind == OlayTuru.BanditWave);
        }

        [Test]
        public void Scheduler_SameTime_KeepsScheduleOrder()
        {
            var s = new OlayZamanlayici();
            for (int i = 0; i < 5; i++) s.ScheduleAt(new OyunOlayi { A = i }, 1f);
            s.Advance(1f);
            for (int i = 0; i < 5; i++) Assert.That(s.TryPopDue(out var e) && e.A == i);
        }

        [Test]
        public void Telegraph_ShowsMessagesOneByOne()
        {
            var t = new TelgrafAkisi { DisplaySeconds = 2f };
            t.Push("bir"); t.Push("iki");
            Assert.That(t.Tick(0.1f), Is.True);
            Assert.That(t.Current, Is.EqualTo("bir"));
            Assert.That(t.Tick(1f), Is.False);
            t.Tick(1.5f);
            Assert.That(t.Current, Is.EqualTo("iki"));
        }
    }

    public sealed class RoutingTests
    {
        static IstasyonAgi RandomGraph(int nodes, int edges, int seed)
        {
            var rng = new System.Random(seed);
            var list = new AgKenari[edges];
            for (int i = 0; i < edges; i++)
            {
                int a = i < nodes ? i : rng.Next(nodes);
                int b = i < nodes ? (i + 1) % nodes : rng.Next(nodes);
                list[i] = new AgKenari { From = a, To = b, Cost = 1f + (float)rng.NextDouble() * 9f, Line = i };
            }
            return new IstasyonAgi(nodes, list, edges);
        }

        [Test]
        public void Dijkstra_AvoidsStorm_BfsCountsStops()
        {
            // 0 -> 1 -> 3 (kısa)   0 -> 2 -> 3 (uzun)
            var edges = new[]
            {
                new AgKenari { From = 0, To = 1, Cost = 1, Line = 0 },
                new AgKenari { From = 1, To = 3, Cost = 1, Line = 1 },
                new AgKenari { From = 0, To = 2, Cost = 2, Line = 2 },
                new AgKenari { From = 2, To = 3, Cost = 2, Line = 3 },
            };
            var g = new IstasyonAgi(4, edges, edges.Length);
            var w = new HavaDurumu(g.LineCount);
            var planner = new RotaBulucu(4);
            var path = new int[4];

            Assert.That(planner.FindFastest(g, w, 0, 3, path, out int len, out float cost));
            Assert.That(cost, Is.EqualTo(2f));
            Assert.That(path[1], Is.EqualTo(1));
            Assert.That(len, Is.EqualTo(3));

            w.Set(1, 5f); // 1-3 hattında fırtına
            Assert.That(planner.FindFastest(g, w, 0, 3, path, out len, out cost));
            Assert.That(path[1], Is.EqualTo(2), "fırtınanın etrafından dolaşır");
            Assert.That(cost, Is.EqualTo(4f));
            Assert.That(planner.Hops(g, 0, 3), Is.EqualTo(2));
        }

        [Test]
        public void Dijkstra_Unreachable_ReturnsFalse()
        {
            var edges = new[] { new AgKenari { From = 0, To = 1, Cost = 1 } };
            var g = new IstasyonAgi(3, edges, 1);
            var planner = new RotaBulucu(3);
            Assert.That(planner.FindFastest(g, new HavaDurumu(1), 0, 2, new int[3], out _, out _), Is.False);
            Assert.That(planner.Hops(g, 0, 2), Is.EqualTo(-1));
        }

        [Test]
        public void Dijkstra_200Stations600Lines_UnderOneMs()
        {
            var g = RandomGraph(200, 600, 11);
            var w = new HavaDurumu(g.LineCount);
            var planner = new RotaBulucu(200);
            var path = new int[200];
            planner.FindFastest(g, w, 0, 199, path, out _, out _); // ısınma (JIT)

            var sw = Stopwatch.StartNew();
            const int runs = 100;
            for (int i = 0; i < runs; i++) planner.FindFastest(g, w, i % 200, (i * 7 + 13) % 200, path, out _, out _);
            sw.Stop();
            Assert.That(sw.Elapsed.TotalMilliseconds / runs, Is.LessThan(1.0));
        }

        [Test]
        public void LoopLine_LinesAndNextStation()
        {
            var line = new DonguHatti(new[] { 10f, 40f, 70f }, 100f);
            Assert.That(line.LineAt(20f), Is.EqualTo(0));
            Assert.That(line.LineAt(55f), Is.EqualTo(1));
            Assert.That(line.LineAt(90f), Is.EqualTo(2));
            Assert.That(line.LineAt(5f), Is.EqualTo(2));
            Assert.That(line.LineAt(-15f), Is.EqualTo(2));   // 85
            Assert.That(line.ForwardDistance(2, 0), Is.EqualTo(40f));
            Assert.That(line.NextStationAhead(95f, out float ahead), Is.EqualTo(0));
            Assert.That(ahead, Is.EqualTo(15f).Within(1e-4f));
            Assert.That(line.NearestStation(98f, out float gap), Is.EqualTo(0));
            Assert.That(gap, Is.EqualTo(12f).Within(1e-4f));

            var g = line.BuildGraph(10f, 0.5f);
            Assert.That(g.EdgeCount, Is.EqualTo(6));
        }

        // Tren kestirmeye girer, vagon arkasından aynı raydan geçer, sonra ana raya katılır
        [Test]
        public void TrenRotasi_KestirmeyeGirerVeAnaRayaDoner()
        {
            var line = new DonguHatti(new[] { 0f, 100f, 200f, 300f, 400f, 500f }, 600f);
            var route = new TrenRotasi(line);
            Assert.That(route.RingDistance(610f), Is.EqualTo(610f));

            route.Arm(610f, 0, 20f, 50f, 280f); // makas 620. metrede, 50 m kestirme, ana rayda 280'e katılır
            Assert.That(route.ArmedShortcut(610f), Is.EqualTo(0));
            route.Locate(619f, out int k, out _);
            Assert.That(k, Is.EqualTo(-1), "makastan önce ana ray");
            route.Locate(630f, out k, out float on);
            Assert.That(k, Is.EqualTo(0));
            Assert.That(on, Is.EqualTo(10f).Within(1e-3f));
            Assert.That(route.ArmedShortcut(630f), Is.EqualTo(-1), "girdikten sonra iptal edilemez");
            Assert.That(route.MetersToMerge(630f), Is.EqualTo(40f).Within(1e-3f));
            route.Locate(680f, out k, out on);
            Assert.That(k, Is.EqualTo(-1));
            Assert.That(on, Is.EqualTo(290f).Within(1e-3f));
        }

        [Test]
        public void TrenRotasi_VazgecinceVeCokSapmadaYolBozulmaz()
        {
            var line = new DonguHatti(new[] { 0f, 100f, 200f, 300f, 400f, 500f }, 600f);
            var route = new TrenRotasi(line);
            route.Arm(10f, 0, 20f, 50f, 280f);
            route.Disarm(10f);
            Assert.That(route.RingDistance(100f), Is.EqualTo(100f));

            // 20 kez 0 -> 280 kestirmesi: tampon 8 sapma tutar, trenin yeri yine doğru kalır
            float d = 10f;
            for (int i = 0; i < 20; i++)
            {
                route.Arm(d, 0, 20f, 50f, 280f);
                d += route.MetersToSwitch(d, 20f) + 50f + 5f;
                Assert.That(line.Wrap(route.RingDistance(d)), Is.EqualTo(285f).Within(0.05f));
            }
        }

        // 6 istasyonlu halka, her hat 10 sn; 0-3 arası 12 sn'lik kestirme
        static IstasyonAgi KestirmeliAg(DonguHatti line) =>
            line.BuildGraph(10f, 0.25f, new[] { new KestirmeYol(0, 3, 40, 12f) });

        [Test]
        public void Kestirme_KisaysaDijkstraOnuSecer()
        {
            var line = new DonguHatti(new[] { 0f, 100f, 200f, 300f, 400f, 500f }, 600f);
            var g = KestirmeliAg(line);
            var w = new HavaDurumu(g.LineCount);
            var planner = new RotaBulucu(6);
            var path = new int[7];

            Assert.That(planner.FindFastest(g, w, 0, 3, path, out int len, out float cost), Is.True);
            Assert.That(len, Is.EqualTo(2));
            Assert.That(cost, Is.EqualTo(12f).Within(1e-3f));

            // Kestirmeden sonra raydan devam: 0 -> 3 -> 4
            planner.FindFastest(g, w, 0, 4, path, out len, out cost);
            Assert.That(path[1], Is.EqualTo(3));
            Assert.That(cost, Is.EqualTo(22f).Within(1e-3f));

            // Yakın istasyona kestirme işe yaramaz, raydan gider
            planner.FindFastest(g, w, 0, 1, path, out len, out cost);
            Assert.That(cost, Is.EqualTo(10f).Within(1e-3f));
        }

        [Test]
        public void Kestirme_FirtinadaRotaDegisir()
        {
            var line = new DonguHatti(new[] { 0f, 100f, 200f, 300f, 400f, 500f }, 600f);
            var g = line.BuildGraph(10f, 0.25f, new[] { new KestirmeYol(0, 2, 40, 25f) });
            var w = new HavaDurumu(g.LineCount);
            var planner = new RotaBulucu(6);
            var path = new int[7];

            planner.FindFastest(g, w, 0, 2, path, out int len, out _);
            Assert.That(len, Is.EqualTo(3), "hava açıkken ray daha hızlı");
            w.Set(0, 2f);
            planner.FindFastest(g, w, 0, 2, path, out len, out _);
            Assert.That(len, Is.EqualTo(2), "fırtınada kestirme daha hızlı");
        }

        [Test]
        public void Kestirme_KomsuIstasyonlaraKurulamaz()
        {
            var line = new DonguHatti(new[] { 0f, 100f, 200f, 300f }, 400f);
            Assert.Throws<System.ArgumentException>(() => line.BuildGraph(10f, 0.5f, new[] { new KestirmeYol(0, 3, 1, 5f) }));
        }
    }

    public sealed class TimeCompassTests
    {
        [Test]
        public void Records_KeepsOnlyLastSeconds()
        {
            var c = new ZamanPusulasi(hz: 50, seconds: 10f);
            for (int i = 0; i < 2000; i++) c.Record(new HareketKaydi { Time = i * 0.02f, Distance = i });
            Assert.That(c.Recorded, Is.EqualTo(500));
        }

        [Test]
        public void Rewind_ReturnsNewestFirst()
        {
            var c = new ZamanPusulasi(hz: 10, seconds: 1f);
            for (int i = 0; i < 10; i++) c.Record(new HareketKaydi { Time = i, Distance = i * 2f });
            Assert.That(c.TryRewindStep(0.1f, out var s) && s.Distance == 18f);
            Assert.That(c.TryRewindStep(0.1f, out s) && s.Distance == 16f);
        }

        [Test]
        public void Rewind_EventsAfterSnapshotTime_ArePopped()
        {
            var c = new ZamanPusulasi(hz: 10, seconds: 1f);
            for (int i = 0; i < 10; i++) c.Record(new HareketKaydi { Time = i });
            c.RecordEvent(new ZincirOlayi { Time = 7.5f, Kind = ZincirOlayTuru.Detached });

            c.TryRewindStep(0.1f, out var s); // t = 9
            Assert.That(c.TryPopEventAfter(s.Time, out _), Is.False);
            c.TryRewindStep(0.1f, out s);     // 8
            c.TryRewindStep(0.1f, out s);     // 7
            Assert.That(c.TryPopEventAfter(s.Time, out var e) && e.Kind == ZincirOlayTuru.Detached);
        }

        [Test]
        public void Charge_Drains_AndRecharges()
        {
            var c = new ZamanPusulasi(hz: 10, seconds: 2f);
            for (int i = 0; i < 20; i++) c.Record(new HareketKaydi { Time = i });
            for (int i = 0; i < 10; i++) c.TryRewindStep(0.1f, out _);
            Assert.That(c.Charge, Is.EqualTo(0.5f).Within(1e-4f));
            c.Recharge(100f);
            Assert.That(c.Charge, Is.EqualTo(1f));
        }
    }

    public sealed class CanyonTests
    {
        static void Place(KanyonIzgarasi g, GeriAlGecmisi h, int x, int y, KaroYonleri t) => h.Do(new KaroKoyKomutu(g, x, y, t));

        [Test]
        public void StraightLine_SolvesPuzzle()
        {
            var g = new KanyonIzgarasi(3, 3, 1, 1);
            var h = new GeriAlGecmisi();
            for (int x = 0; x < 3; x++) Place(g, h, x, 1, KaroYonleri.E | KaroYonleri.W);
            Assert.That(KanyonCozucu.IsSolved(g, out int len), Is.True);
            Assert.That(len, Is.EqualTo(3));
        }

        [Test]
        public void Turns_AroundRock()
        {
            // giriş satır 0, çıkış satır 1, (1,0) kaya
            var g = new KanyonIzgarasi(3, 2, 0, 1);
            g.SetRock(1, 0, true);
            var h = new GeriAlGecmisi();
            Place(g, h, 0, 0, KaroYonleri.W | KaroYonleri.S);
            Place(g, h, 0, 1, KaroYonleri.N | KaroYonleri.E);
            Place(g, h, 1, 1, KaroYonleri.E | KaroYonleri.W);
            Place(g, h, 2, 1, KaroYonleri.E | KaroYonleri.W);
            Assert.That(KanyonCozucu.IsSolved(g, out _), Is.True);

            h.Undo();
            Assert.That(KanyonCozucu.IsSolved(g, out _), Is.False);
            h.Redo();
            Assert.That(KanyonCozucu.IsSolved(g, out _), Is.True);
        }

        [Test]
        public void Undo_AllSteps_RestoresEmptyGrid()
        {
            var g = new KanyonIzgarasi(6, 4, 0, 3);
            var h = new GeriAlGecmisi();
            var rng = new System.Random(9);
            for (int i = 0; i < 200; i++)
            {
                int x = rng.Next(6), y = rng.Next(4);
                Place(g, h, x, y, KanyonIzgarasi.Next(g[x, y]));
            }
            while (h.Undo()) { }
            Assert.That(g.PlacedCount, Is.Zero);
        }

        [Test]
        public void Next_CyclesThroughAllTiles()
        {
            var t = KaroYonleri.None;
            for (int i = 0; i < KanyonIzgarasi.Cycle.Length; i++) t = KanyonIzgarasi.Next(t);
            Assert.That(t, Is.EqualTo(KaroYonleri.None));
        }
    }

    public sealed class LeaderboardTests
    {
        [Test]
        public void TenThousandRows_SortedDescending_PlayerRankFound()
        {
            var lb = new SiralamaTablosu(10000, 1);
            lb.SetPlayerScore(25000); // herkesten yüksek
            lb.SortByScore();
            Assert.That(lb.PlayerRank, Is.EqualTo(1));
            for (int i = 1; i < lb.Count; i++) Assert.That(lb[i - 1].Score >= lb[i].Score);

            lb.SetPlayerScore(0);
            lb.SortByScore();
            Assert.That(lb.PlayerRank, Is.GreaterThan(9000));
        }
    }

    public sealed class TrainArrangeTests
    {
        readonly struct ByMass : System.Collections.Generic.IComparer<VagonDurumu>
        {
            public int Compare(VagonDurumu a, VagonDurumu b) => b.Mass.CompareTo(a.Mass);
        }

        static VagonZinciri Train(params float[] masses)
        {
            var c = new VagonZinciri(new VagonDurumu { Id = 0, Length = 6, Mass = 40, Distance = 100 });
            for (int i = 0; i < masses.Length; i++) c.AddLast(new VagonDurumu { Id = i + 1, Length = 5, Mass = masses[i] });
            return c;
        }

        [Test]
        public void SortWagons_KeepsLocomotiveFirst_HeavyBehindIt()
        {
            var c = Train(10, 30, 20);
            c.SortWagons(new ByMass());
            Assert.That(c.Locomotive.Value.Id, Is.EqualTo(0));
            Assert.That(c.Locomotive.Next.Value.Mass, Is.EqualTo(30));
            Assert.That(c.Cars.Tail.Value.Mass, Is.EqualTo(10));
            Assert.That(c.Locomotive.Next.Value.Distance, Is.LessThan(c.Locomotive.Value.Distance), "takip yeniden hesaplandı");
        }

        [Test]
        public void ReverseWagons_Turntable()
        {
            var c = Train(1, 2, 3);
            c.ReverseWagons();
            Assert.That(c.Locomotive.Value.Id, Is.EqualTo(0));
            Assert.That(c.Locomotive.Next.Value.Id, Is.EqualTo(3));
            Assert.That(c.Cars.Tail.Value.Id, Is.EqualTo(1));
        }

        [Test]
        public void SplitAtCount_UndoesRecouple()
        {
            var c = Train(1, 2, 3);
            var tail = c.SplitAtCount(2);
            Assert.That(c.Cars.Count, Is.EqualTo(2));
            Assert.That(tail.Count, Is.EqualTo(2));
            Assert.That(c.SplitAtCount(5), Is.Null);
        }
    }
}
