// ====================================================================================================
// NE YAPAR     : Vagon alma, motor yükseltme, vagonları dizme ve ters çevirme.
// ALGORİTMA    : Liste Merge Sort ve Reverse (VagonZinciri).
// NASIL ÇALIŞIR: Trenin sırasını bağlı listeyi baştan sona gezerek yazar.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using IronCaravan.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI.Screens
{
    // Atölye: vagon al (bağlı listeye AddLast), motor, manevra sahası (liste Merge Sort), döner platform (Reverse).
    public sealed class AtolyeEkrani : Ekran
    {
        public override bool HidesHud => true;
        Text _chain, _stats, _result;
        Button _engine;
        Button[] _buy;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Atölye", new Vector2(1100f, 900f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);

            _stats = ArayuzParcalari.Paragraph(body.transform, "", 24, 70);
            _engine = ArayuzParcalari.Button(body.transform, "Motor", Upgrade, 24, 56);

            var types = Game.Train.WagonTypes;
            _buy = new Button[types.Length];
            var buyRow = ArayuzParcalari.Row(body.transform, 10f);
            ArayuzParcalari.Size(buyRow, -1, 80);
            for (int i = 0; i < types.Length; i++)
            {
                int type = i;
                _buy[i] = ArayuzParcalari.Button(buyRow.transform, "", () => Buy(type), 20, 80);
                ArayuzParcalari.Size(_buy[i], 330, 80);
            }

            var label = ArayuzParcalari.Paragraph(body.transform, "Tren (bağlı liste, baştan sona):", 22, 30);
            label.color = ArayuzParcalari.Accent;
            _chain = ArayuzParcalari.Paragraph(body.transform, "", 22, 260);

            var ops = ArayuzParcalari.Row(body.transform, 10f);
            ArayuzParcalari.Size(ops, -1, 56);
            var arrange = ArayuzParcalari.Button(ops.transform, "Manevra: Otomatik Diz", Arrange, 22);
            ArayuzParcalari.Size(arrange, 400, 56);
            var reverse = ArayuzParcalari.Button(ops.transform, "Döner Platform: Ters Çevir", Reverse, 22);
            ArayuzParcalari.Size(reverse, 400, 56);

            _result = ArayuzParcalari.Paragraph(body.transform, "", 22, 60);
            _result.color = ArayuzParcalari.Good;
            ArayuzParcalari.Button(body.transform, "Geri", () => Ui.Back());
        }

        // Ekran her açıldığında çalışır
        public override void OnShow() { _result.text = ""; Refresh(); }

        // Vagon satın alır, sonucu yazar
        void Buy(int type)
        {
            var def = Game.Train.WagonTypes[type];
            _result.text = Game.BuyWagon(type)
                ? $"{def.DisplayName} trenin sonuna eklendi (AddLast, O(1))."
                : !Game.Train.CanAddWagon ? "Lokomotif daha fazla vagon çekemez." : "Akçe yetmiyor.";
            Refresh();
        }

        // Motoru bir seviye güçlendirir
        void Upgrade()
        {
            _result.text = Game.UpgradeEngine() ? $"Motor seviye {Game.EngineLevel}: daha hızlı ve güçlü." : Game.CanUpgradeEngine ? "Akçe yetmiyor." : "Motor en üst seviyede.";
            Refresh();
        }

        // Vagonları bağlı listede Merge Sort ile dizer
        void Arrange()
        {
            Game.Train.ArrangeWagons();
            _result.text = "Zırhlılar öne, sonra yolcu, sonra yük. Düğümler kopyalanmadan yeniden bağlandı (liste Merge Sort, O(n log n)).";
            Refresh();
        }

        // Vagon sırasını ters çevirir
        void Reverse()
        {
            Game.Train.ReverseWagons();
            _result.text = "Vagon sırası ters çevrildi; lokomotif önde kaldı (Reverse, O(n)).";
            Refresh();
        }

        // Ekrandaki bilgileri güncel değerlerle yeniden yazar
        void Refresh()
        {
            var train = Game.Train;
            _stats.text = $"Akçe: {Game.Money}     Vagon: {train.Chain.WagonCount}/{train.MaxWagons}\n" +
                          $"Ambar {train.CargoCapacity:0} t  ·  Koltuk {train.PassengerSeats}  ·  Zırhlı {train.ArmoredCount}";

            ArayuzParcalari.SetLabel(_engine, Game.CanUpgradeEngine
                ? $"Motoru güçlendir  (seviye {Game.EngineLevel} → {Game.EngineLevel + 1})  ·  {Game.EngineUpgradeCost} akçe"
                : $"Motor en üst seviyede ({Game.EngineLevel})");

            var types = train.WagonTypes;
            for (int i = 0; i < types.Length; i++)
            {
                string cap = types[i].Kind == VagonTuru.Cargo ? types[i].Capacity + " ton"
                           : types[i].Kind == VagonTuru.Yolcu ? types[i].Capacity + " koltuk" : "nişancı";
                ArayuzParcalari.SetLabel(_buy[i], $"{types[i].DisplayName}\n{types[i].Price} akçe · {cap}");
            }

            var sb = new System.Text.StringBuilder(256);
            sb.Append("[").Append(train.Locomotive.DisplayName).Append("]");
            for (var n = train.Chain.Locomotive.Next; n != null; n = n.Next)
                sb.Append("  —  ").Append(types[n.Value.Definition].DisplayName);
            if (train.Detached != null) sb.Append("\n\nKopuk parça: ").Append(train.Detached.Count).Append(" vagon (rayda bekliyor)");
            _chain.text = sb.ToString();
        }
    }
}
