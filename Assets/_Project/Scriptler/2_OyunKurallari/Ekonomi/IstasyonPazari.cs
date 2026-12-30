// ====================================================================================================
// NE YAPAR     : Bir istasyonun pazarı: fiyatlar ve stok.
// ALGORİTMA    : Dizi erişimi O(1), zamanla stok yenileme O(n).
// NASIL ÇALIŞIR: Alış fiyatı = temel fiyat x istasyon çarpanı x Konsorsiyum çarpanı. Satış fiyatı alışın %85'i.
// NEREDE KULLANILIR: OyunYoneticisi (al/sat), PazarTablosu, OtomatikYukleyici, TicaretAnalizi.
// ====================================================================================================
using System;

namespace IronCaravan.Simulation
{
    // Bir malın değişmeyen bilgisi. Runtime katmanı MalTanimi asset'lerinden doldurur.
    public struct MalBilgisi
    {
        public string Name;
        public int BasePrice;
        public float Weight;  // birim başına ton
        public int Rarity;    // 1 (sıradan) .. 4 (efsane)
    }

    // Bir istasyonun pazarı: fiyat çarpanları, stok ve Konsorsiyum'un fiyat oyunları.
    public sealed class IstasyonPazari
    {
        public const float SellRatio = 0.85f; // satarken alış fiyatının bu kadarını alırsın

        readonly MalBilgisi[] _goods;
        readonly float[] _multiplier;
        readonly float[] _shift;     // Konsorsiyum çarpanı (normalde 1)
        readonly float[] _stock;     // float: zamanla kesirli dolar
        readonly int _baseStock;
        readonly float _restockPerSecond;

        public int GoodCount => _goods.Length;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public IstasyonPazari(MalBilgisi[] goods, float[] multipliers, int baseStock, float restockPerSecond = 0.2f)
        {
            _goods = goods;
            _multiplier = new float[goods.Length];
            _shift = new float[goods.Length];
            _stock = new float[goods.Length];
            _baseStock = baseStock;
            _restockPerSecond = restockPerSecond;
            for (int i = 0; i < goods.Length; i++)
            {
                _multiplier[i] = multipliers != null && i < multipliers.Length ? multipliers[i] : 1f;
                _shift[i] = 1f;
                _stock[i] = baseStock;
            }
        }

        // Malın bilgisi: ad, temel fiyat, ağırlık
        public MalBilgisi Good(int g) => _goods[g];
        // Bu maldan satılık kaç tane var
        public int Stock(int g) => (int)_stock[g];
        // Konsorsiyum'un şu anki fiyat çarpanı (1 = normal)
        public float Shift(int g) => _shift[g];

        // Alış fiyatı = temel fiyat x istasyon çarpanı x Konsorsiyum çarpanı
        public int BuyPrice(int g) => Math.Max(1, (int)Math.Round(_goods[g].BasePrice * _multiplier[g] * _shift[g]));
        // Satış fiyatı = alış fiyatının %85'i
        public int SellPrice(int g) => Math.Max(1, (int)Math.Round(BuyPrice(g) * SellRatio));

        // Oyuncu alınca stoktan düşer; stok yetmezse false
        public bool TryTake(int g, int quantity)
        {
            if (quantity <= 0 || Stock(g) < quantity) return false;
            _stock[g] -= quantity;
            return true;
        }

        // Oyuncu satınca stoğa ekler
        public void Give(int g, int quantity) => _stock[g] += quantity;

        // Konsorsiyum fiyatla oynayınca çağrılır
        public void SetShift(int g, float factor) => _shift[g] = factor;

        // Stok yavaşça temel seviyesine döner (iki yönden de)
        public void Tick(float dt)
        {
            float step = _restockPerSecond * dt;
            for (int i = 0; i < _stock.Length; i++)
            {
                if (_stock[i] < _baseStock) _stock[i] = Math.Min(_baseStock, _stock[i] + step);
                else if (_stock[i] > _baseStock) _stock[i] = Math.Max(_baseStock, _stock[i] - step);
            }
        }
    }
}
