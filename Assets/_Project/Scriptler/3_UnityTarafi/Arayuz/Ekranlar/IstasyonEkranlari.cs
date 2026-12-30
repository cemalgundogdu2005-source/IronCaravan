// ====================================================================================================
// NE YAPAR     : İstasyon menüsü ve peron ekranı.
// ALGORİTMA    : PeronSirasi'ndaki kuyruk ve heap'i gösterir.
// NASIL ÇALIŞIR: Peron ekranı bekleyenleri sırayla listeler, "Yolcuları Bindir" boş koltuk kadar yolcu alır.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI.Screens
{
    // İstasyon merkezi: peron, pazar, atölye, kanyon, harita. Esc/Geri = kalkış.
    public sealed class IstasyonEkrani : Ekran
    {
        Text _title, _info;
        Button _platform, _workshop, _canyon;
        float _refresh;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            // Sol üstteki göstergenin altında başlar, dünya sağda görünür kalır
            var body = ArayuzParcalari.Window(root, "İstasyon", new Vector2(560f, 740f), new Vector2(0f, 0.5f), new Vector2(24f, -70f), out _title);
            _info = ArayuzParcalari.Paragraph(body.transform, "", 22, 210);
            _platform = ArayuzParcalari.Button(body.transform, "Peron", () => Ui.Show(Ui.Platform));
            ArayuzParcalari.Button(body.transform, "Pazar", () => Ui.Show(Ui.Market));
            _workshop = ArayuzParcalari.Button(body.transform, "Atölye", () => Ui.Show(Ui.Workshop));
            _canyon = ArayuzParcalari.Button(body.transform, "Kanyon Şantiyesi", () => Ui.Show(Ui.Canyon));
            ArayuzParcalari.Button(body.transform, "Harita ve Rotalar", () => Ui.Show(Ui.Map));
            var depart = ArayuzParcalari.Button(body.transform, "Kalkış  (Esc)", Ui.Depart, 28, 64);
            depart.GetComponent<Image>().color = new Color(0.25f, 0.4f, 0.22f);
        }

        // Ekran her açıldığında çalışır
        public override void OnShow()
        {
            int s = Game.DockedStation;
            if (s < 0) return;
            var def = Game.Station(s);
            _title.text = def.DisplayName;
            _workshop.gameObject.SetActive(def.HasWorkshop);
            _canyon.gameObject.SetActive(def.HasCanyonWorks);
            if (def.HasCanyonWorks) ArayuzParcalari.SetLabel(_canyon, Game.CanyonSolved ? "Kanyon Şantiyesi (tamamlandı)" : "Kanyon Şantiyesi  · ödül " + Game.Config.canyonReward);
            Refresh();
        }

        // Ekran açıkken her karede çalışır
        public override void Tick()
        {
            if ((_refresh -= Time.unscaledDeltaTime) > 0f) return;
            _refresh = 0.5f;
            Refresh();
        }

        // Ekrandaki bilgileri güncel değerlerle yeniden yazar
        void Refresh()
        {
            int s = Game.DockedStation;
            if (s < 0) return;
            var q = Game.Platforms[s];
            string arrival = Game.LastDisembarked > 0 ? $"{Game.LastDisembarked} yolcu indi: +{Game.LastFare} akçe\n" : "";
            _info.text = arrival + Game.Station(s).Description +
                         $"\n\nPeronda bekleyen: {q.Waiting + q.VipWaiting}" + (q.VipWaiting > 0 ? $" ({q.VipWaiting} vali)" : "");
            ArayuzParcalari.SetLabel(_platform, $"Peron  · {q.Waiting + q.VipWaiting} bekliyor");
        }

        // İstasyondan geri çıkmak, kalkış demektir
        public override void OnBack() => Ui.Depart();
    }

    // Peron: kuyruk görünümü. Normal sıra HalkaKuyruk, valiler OncelikKuyrugu.
    public sealed class PeronEkrani : Ekran
    {
        const int Rows = 12;
        readonly Yolcu[] _buffer = new Yolcu[Rows];
        Text _list, _cabin, _result;
        float _refresh;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Peron", new Vector2(760f, 740f), new Vector2(0f, 0.5f), new Vector2(24f, -70f), out _);
            var note = ArayuzParcalari.Paragraph(body.transform, "İlk gelen ilk biner (HalkaKuyruk). Vali sırayı atlar (OncelikKuyrugu). Sabrı biten yolcu iptal işareti alır ve atlanır.", 20, 56);
            note.color = ArayuzParcalari.MutedText;
            _list = ArayuzParcalari.Paragraph(body.transform, "", 22, 330);
            _cabin = ArayuzParcalari.Paragraph(body.transform, "", 24, 40);
            _result = ArayuzParcalari.Paragraph(body.transform, "", 22, 36);
            _result.color = ArayuzParcalari.Good;
            ArayuzParcalari.Button(body.transform, "Yolcuları Bindir", Board, 26, 60);
            ArayuzParcalari.Button(body.transform, "Geri", () => Ui.Back());
        }

        // Boş koltuk kadar yolcu bindirir
        void Board()
        {
            int n = Game.BoardPassengers();
            _result.text = n > 0 ? $"{n} yolcu bindi." : Game.Cabin.FreeSeats == 0 ? "Boş koltuk yok: atölyeden yolcu vagonu al." : "Peronda bekleyen yok.";
            Refresh();
        }

        // Ekran her açıldığında çalışır
        public override void OnShow() { _result.text = ""; Refresh(); }

        // Ekran açıkken her karede çalışır
        public override void Tick()
        {
            if ((_refresh -= Time.unscaledDeltaTime) > 0f) return;
            _refresh = 0.5f;
            Refresh();
        }

        // Ekrandaki bilgileri güncel değerlerle yeniden yazar
        void Refresh()
        {
            int s = Game.DockedStation;
            if (s < 0) return;
            var q = Game.Platforms[s];
            var sb = new System.Text.StringBuilder(512);
            if (q.VipWaiting > 0) sb.Append("VALİ x").Append(q.VipWaiting).Append("  (önce biner)\n");
            int n = q.CopyWaiting(_buffer);
            for (int i = 0; i < n; i++)
            {
                var p = _buffer[i];
                sb.Append(i + 1).Append(". → ").Append(Game.Station(p.Destination).DisplayName)
                  .Append("   ").Append(p.Fare).Append(" akçe   sabır ").Append(Mathf.CeilToInt(p.Patience)).Append(" sn\n");
            }
            if (q.Waiting > n) sb.Append("... ve ").Append(q.Waiting - n).Append(" kişi daha");
            if (n == 0 && q.VipWaiting == 0) sb.Append("Peron boş.");
            _list.text = sb.ToString();
            _cabin.text = $"Koltuk: {Game.Cabin.Count} / {Game.Cabin.Capacity}";
        }
    }
}
