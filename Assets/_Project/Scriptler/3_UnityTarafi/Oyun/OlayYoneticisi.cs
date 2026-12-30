// ====================================================================================================
// NE YAPAR     : Zamanı gelen olayı oyuna uygular: fırtına, haydut, fiyat, vali, hikâye.
// ALGORİTMA    : OlayZamanlayici'daki min-heap'i boşaltır.
// NASIL ÇALIŞIR: Olay işlenince bir sonrakini kendisi planlar, böylece dünya kendi kendine devam eder.
// NEREDE KULLANILIR: OyunYoneticisi, SunumKisayollari.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Game
{
    // Zamanlanmış olayları (OlayZamanlayici) oyun etkisine çevirir: fırtına, haydut, fiyat oyunu, hikâye.
    // Her olay işlenince bir sonrakini kendisi planlar.
    public sealed class OlayYoneticisi
    {
        static readonly string[] Story =
        {
            "Nevra: Dedemin lokomotifi hâlâ ayakta. Şehirleri yeniden bağlayacağız.",
            "Telgraf: Kardeşinin adı Kervansaray'daki yolcu kayıtlarında görüldü.",
            "Telgraf: Konsorsiyum fiyatlarla oynuyor. Ucuza al, pahalıya sat.",
            "Nevra: Haydutlar kuyruktaki vagonu hedefliyor. Zırhlı vagon işe yarar.",
            "Telgraf: Kardeşin Bakır Vadisi'ne doğru yola çıkmış. Az kaldı.",
        };
        static readonly int[] StoryAtEarned = { 0, 1500, 4000, 6500, 9000 };

        readonly OyunYoneticisi _game;
        readonly HaydutSistemi _bandits;
        int _nextStory;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public OlayYoneticisi(OyunYoneticisi game, HaydutSistemi bandits)
        {
            _game = game;
            _bandits = bandits;
        }

        // Oyun başındaki ilk olayları planlar
        public void ScheduleOpening()
        {
            var c = _game.Config;
            _game.Events.ScheduleAt(new OyunOlayi { Kind = OlayTuru.BanditWave, A = c.banditsPerWave.x }, c.firstBanditWave);
            _game.Events.ScheduleAt(new OyunOlayi { Kind = OlayTuru.StormStart, A = RandomLine() }, Range(c.stormInterval));
            ScheduleNextPriceShift();
            _game.Events.ScheduleAt(new OyunOlayi { Kind = OlayTuru.VipArrival, A = 2 % _game.StationCount }, 45f);
        }

        // Zamanı gelen her olayı işler (O(k log n), k = bu karedeki olay sayısı)
        public void Pump()
        {
            while (_game.Events.TryPopDue(out var e)) Handle(e);

            if (_nextStory < Story.Length && _game.TotalEarned >= StoryAtEarned[_nextStory])
                _game.Telegraph.Push(Story[_nextStory++]);
        }

        // Olayın türüne göre etkisini uygular ve bir sonrakini planlar
        void Handle(in OyunOlayi e)
        {
            var c = _game.Config;
            switch (e.Kind)
            {
                case OlayTuru.StormStart:
                {
                    _game.Weather.Set(e.A, c.stormFactor);
                    _game.Telegraph.Push($"Tuz fırtınası: {LineName(e.A)} hattında hız yarıya düştü!");
                    _game.Events.ScheduleIn(new OyunOlayi { Kind = OlayTuru.StormEnd, A = e.A, B = e.B }, Range(c.stormDuration));
                    break;
                }
                case OlayTuru.StormEnd:
                {
                    _game.Weather.Set(e.A, 1f);
                    _game.Telegraph.Push($"{LineName(e.A)} hattında fırtına dindi.");
                    if (e.B == 0) _game.Events.ScheduleIn(new OyunOlayi { Kind = OlayTuru.StormStart, A = RandomLine() }, Range(c.stormInterval));
                    break;
                }
                case OlayTuru.BanditWave:
                {
                    _bandits.QueueWave(e.A);
                    _game.Telegraph.Push($"Bozkır haydutları! {e.A} atlı kervana yaklaşıyor. Tıklayarak vur!");
                    if (e.B != 0) break; // elle tetiklendi: zinciri ikilemesin
                    int next = _game.Rng.Next(c.banditsPerWave.x, c.banditsPerWave.y + 1);
                    _game.Events.ScheduleIn(new OyunOlayi { Kind = OlayTuru.BanditWave, A = next }, Range(c.banditInterval));
                    break;
                }
                case OlayTuru.PriceShift:
                {
                    _game.Markets[e.A].SetShift(e.B, e.Value);
                    string dir = e.Value > 1f ? "yükseltti" : "düşürdü";
                    _game.Telegraph.Push($"Konsorsiyum {_game.Station(e.A).DisplayName}'da {_game.Goods[e.B].Name} fiyatını {dir} (x{e.Value:0.0}).");
                    _game.Events.ScheduleIn(new OyunOlayi { Kind = OlayTuru.PriceReset, A = e.A, B = e.B }, 90f);
                    ScheduleNextPriceShift();
                    break;
                }
                case OlayTuru.PriceReset:
                    _game.Markets[e.A].SetShift(e.B, 1f);
                    break;
                case OlayTuru.VipArrival:
                {
                    _game.SpawnVip(e.A);
                    _game.Events.ScheduleIn(new OyunOlayi { Kind = OlayTuru.VipArrival, A = _game.Rng.Next(_game.StationCount) }, 100f);
                    break;
                }
                case OlayTuru.Story:
                    if (e.A >= 0 && e.A < Story.Length) _game.Telegraph.Push(Story[e.A]);
                    break;
            }
        }

        // Rastgele bir istasyon ve mal için sonraki fiyat oyununu planlar
        void ScheduleNextPriceShift()
        {
            var c = _game.Config;
            var e = new OyunOlayi
            {
                Kind = OlayTuru.PriceShift,
                A = _game.Rng.Next(_game.StationCount),
                B = _game.Rng.Next(_game.Goods.Length),
                Value = Range(c.priceShiftFactor),
            };
            _game.Events.ScheduleIn(e, Range(c.priceShiftInterval));
        }

        // Elle tetiklenen olaylarda B = 1: normal olay zincirine yeni halka eklemez
        public void TriggerStormHere()
        {
            int line = _game.Line.LineAt(_game.Train.RingDistance);
            Handle(new OyunOlayi { Kind = OlayTuru.StormStart, A = line, B = 1 });
        }

        public void TriggerBandits(int count) => Handle(new OyunOlayi { Kind = OlayTuru.BanditWave, A = count, B = 1 });

        // Rastgele bir ray hattı seçer (kestirmelerde fırtına olmaz)
        int RandomLine() => _game.Rng.Next(_game.StationCount);
        // İki sayı arasında rastgele değer verir
        float Range(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)_game.Rng.NextDouble());

        // Hattın adı: iki ucundaki istasyonlar
        public string LineName(int line)
        {
            int next = (line + 1) % _game.StationCount;
            return _game.Station(line).DisplayName + " – " + _game.Station(next).DisplayName;
        }
    }
}
