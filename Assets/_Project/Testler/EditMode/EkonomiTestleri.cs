using IronCaravan.Collections;
using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests
{
    public sealed class EkonomiTestleri
    {
        static MalBilgisi[] Goods() => new[]
        {
            new MalBilgisi { Name = "Tuz", BasePrice = 20, Weight = 1f, Rarity = 1 },
            new MalBilgisi { Name = "Baharat", BasePrice = 100, Weight = 0.5f, Rarity = 3 },
            new MalBilgisi { Name = "Bakır", BasePrice = 80, Weight = 2f, Rarity = 2 },
        };

        [Test]
        public void Market_Prices_FollowMultiplierAndShift()
        {
            var m = new IstasyonPazari(Goods(), new[] { 0.5f, 1f, 1.5f }, 10);
            Assert.That(m.BuyPrice(0), Is.EqualTo(10));
            Assert.That(m.SellPrice(1), Is.EqualTo(85));
            m.SetShift(2, 2f);
            Assert.That(m.BuyPrice(2), Is.EqualTo(240));
        }

        [Test]
        public void Market_Stock_TakeAndRestock()
        {
            var m = new IstasyonPazari(Goods(), null, 10, restockPerSecond: 1f);
            Assert.That(m.TryTake(0, 4), Is.True);
            Assert.That(m.TryTake(0, 7), Is.False);
            m.Tick(2f);
            Assert.That(m.Stock(0), Is.EqualTo(8));
            m.Tick(100f);
            Assert.That(m.Stock(0), Is.EqualTo(10));
        }

        [Test]
        public void CargoHold_KeepsSortedByGood_AndRespectsCapacity()
        {
            var h = new YukAmbari { Capacity = 10f };
            Assert.That(h.TryAdd(2, 2, 2f, 100), Is.True); // 4 t
            Assert.That(h.TryAdd(0, 3, 1f, 30), Is.True);  // 7 t
            Assert.That(h.TryAdd(1, 7, 0.5f, 10), Is.False); // 3.5 t sığmaz
            Assert.That(h.TryAdd(1, 6, 0.5f, 60), Is.True);  // 10 t
            Assert.That(h[0].Good, Is.EqualTo(0));
            Assert.That(h[1].Good, Is.EqualTo(1));
            Assert.That(h[2].Good, Is.EqualTo(2));
            Assert.That(h.Weight, Is.EqualTo(10f).Within(1e-4f));
        }

        [Test]
        public void CargoHold_Remove_UsesAverageCost_AndDeletesEmptyRow()
        {
            var h = new YukAmbari { Capacity = 100f };
            h.TryAdd(5, 4, 1f, 400);
            h.TryRemove(5, 1);
            Assert.That(h[0].TotalPaid, Is.EqualTo(300));
            h.TryRemove(5, 3);
            Assert.That(h.Count, Is.Zero);
            Assert.That(h.Weight, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void CargoHold_TrimToCapacity_DropsFromEnd()
        {
            var h = new YukAmbari { Capacity = 20f };
            h.TryAdd(0, 10, 1f, 0);
            h.TryAdd(1, 5, 2f, 0);
            h.Capacity = 12f; // yük vagonu kayboldu
            float lost = h.TrimToCapacity();
            Assert.That(h.Weight, Is.LessThanOrEqualTo(12f));
            Assert.That(lost, Is.EqualTo(8f).Within(1e-4f));
            Assert.That(h.QuantityOf(0), Is.EqualTo(10));
        }

        [Test]
        public void MarketBoard_SortIsStable_AcrossColumns()
        {
            var goods = new[]
            {
                new MalBilgisi { Name = "A", BasePrice = 50, Weight = 1, Rarity = 2 },
                new MalBilgisi { Name = "B", BasePrice = 50, Weight = 1, Rarity = 1 },
                new MalBilgisi { Name = "C", BasePrice = 10, Weight = 1, Rarity = 3 },
                new MalBilgisi { Name = "D", BasePrice = 50, Weight = 1, Rarity = 3 },
            };
            var m = new IstasyonPazari(goods, null, 5);
            var board = new PazarTablosu(8);
            board.Refresh(m, new YukAmbari());

            board.SortBy(PazarSutunu.Rarity); // azalan, kararlı: C(3) D(3) A(2) B(1)
            board.SortBy(PazarSutunu.Price);  // azalan fiyat, eşitlerde nadirlik sırası korunur
            Assert.That(board[0].Name, Is.EqualTo("D"));
            Assert.That(board[1].Name, Is.EqualTo("A"));
            Assert.That(board[2].Name, Is.EqualTo("B"));
            Assert.That(board[3].Name, Is.EqualTo("C"));

            board.Refresh(m, new YukAmbari()); // yenileme sırayı bozmaz
            Assert.That(board[0].Name, Is.EqualTo("D"));
        }

        [Test]
        public void AutoLoader_PicksBestRatioFirst_WithinLimits()
        {
            var goods = Goods();
            var here = new IstasyonPazari(goods, new[] { 1f, 1f, 1f }, 100);
            var there = new IstasyonPazari(goods, new[] { 2f, 3f, 1f }, 100);
            var markets = new[] { here, there };
            var picks = new OtomatikYukleyici.Pick[3];
            int n = OtomatikYukleyici.Plan(markets, 0, 1000, 5f, new OtomatikYukleyici.Candidate[3], picks);

            // Baharat: (255-100)/0.5 = 310 kâr/ton > Tuz: (34-20)/1 = 14. Bakır kârsız.
            Assert.That(n, Is.GreaterThanOrEqualTo(1));
            Assert.That(picks[0].Good, Is.EqualTo(1));
            Assert.That(picks[0].Quantity, Is.EqualTo(10)); // para 1000/100 = 10, yer 5/0.5 = 10
            for (int i = 0; i < n; i++) Assert.That(picks[i].Good, Is.Not.EqualTo(2));
        }

        [Test]
        public void AutoSeller_SellsOnlyWithProfit()
        {
            var goods = Goods();
            var market = new IstasyonPazari(goods, new[] { 3f, 1f, 1f }, 100);
            var cargo = new YukAmbari { Capacity = 50f };
            cargo.TryAdd(0, 10, goods[0].Weight, 200);              // tanesi 20'ye alındı, burada 3 kat pahalı
            cargo.TryAdd(1, 2, goods[1].Weight, market.BuyPrice(1) * 2); // buradan alınmış gibi: satılırsa %15 zarar
            var sales = new OtomatikSatici.Satis[4];

            int n = OtomatikSatici.Plan(market, cargo, sales);

            Assert.That(n, Is.EqualTo(1), "zararına satış yok");
            Assert.That(sales[0].Good, Is.EqualTo(0));
            Assert.That(sales[0].Quantity, Is.EqualTo(10));
            Assert.That(sales[0].Profit, Is.EqualTo(market.SellPrice(0) * 10 - 200));
        }

        [Test]
        public void AutoLoader_SkipsGoodsJustSold()
        {
            var goods = Goods();
            var markets = new[] { new IstasyonPazari(goods, new[] { 1f, 1f, 1f }, 100), new IstasyonPazari(goods, new[] { 2f, 3f, 1f }, 100) };
            var picks = new OtomatikYukleyici.Pick[3];
            int n = OtomatikYukleyici.Plan(markets, 0, 1000, 5f, new OtomatikYukleyici.Candidate[3], picks, new[] { false, true, false });
            for (int i = 0; i < n; i++) Assert.That(picks[i].Good, Is.Not.EqualTo(1));
        }

        [Test]
        public void TradeAnalyzer_FindsMostProfitableRoutes()
        {
            var goods = Goods();
            var markets = new[]
            {
                new IstasyonPazari(goods, new[] { 0.5f, 1f, 1f }, 10),
                new IstasyonPazari(goods, new[] { 1f, 2f, 1f }, 10),
                new IstasyonPazari(goods, new[] { 2f, 1f, 1f }, 10),
            };
            var t = new TicaretAnalizi(3, 2);
            int n = t.FindTop(markets);
            Assert.That(n, Is.EqualTo(2));
            Assert.That(t.Top(0).ProfitPerTon, Is.GreaterThanOrEqualTo(t.Top(1).ProfitPerTon));
            Assert.That(t.Top(0).Good, Is.EqualTo(1)); // baharat 0'dan 1'e
        }

        [Test]
        public void ObjectPool_ReusesReleasedItems()
        {
            int created = 0;
            var pool = new NesneHavuzu<object>(() => { created++; return new object(); }, prewarm: 2);
            var a = pool.Get();
            var b = pool.Get();
            var c = pool.Get(); // havuz boş, yeni yaratılır
            Assert.That(created, Is.EqualTo(3));
            pool.Release(c);
            Assert.That(pool.Get(), Is.SameAs(c)); // LIFO
            Assert.That(pool.ActiveCount, Is.EqualTo(3));
            pool.Release(a); pool.Release(b);
            Assert.That(pool.FreeCount, Is.EqualTo(2));
        }
    }
}
