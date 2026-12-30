// ====================================================================================================
// NE YAPAR     : Kervan sıralaması ekranı.
// ALGORİTMA    : Hibrit Quick Sort (SiralamaTablosu).
// NASIL ÇALIŞIR: Her açılışta 10.001 kervanı sıralar ve kaç milisaniye sürdüğünü yazar.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI.Screens
{
    // 10.001 kervanlık sıralama: her açılışta hibrit Quick Sort ile yeniden sıralanır, süresi gösterilir.
    public sealed class SiralamaEkrani : Ekran
    {
        public override bool HidesHud => true;
        public override bool PausesGame => true;
        Text _list, _info;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Kervan Sıralaması", new Vector2(760f, 860f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            _info = ArayuzParcalari.Paragraph(body.transform, "", 20, 60);
            _info.color = ArayuzParcalari.MutedText;
            _list = ArayuzParcalari.Paragraph(body.transform, "", 26, 560);
            ArayuzParcalari.Button(body.transform, "Geri", () => Ui.Back());
        }

        // Ekran her açıldığında çalışır
        public override void OnShow()
        {
            var lb = Game.Ranking;
            lb.SetPlayerScore(Game.TotalEarned);
            lb.SortByScore();

            var sb = new System.Text.StringBuilder(512);
            for (int i = 0; i < 10 && i < lb.Count; i++)
            {
                var e = lb[i];
                sb.Append(i + 1).Append(".  ").Append(SiralamaTablosu.NameOf(e, Game.PlayerName)).Append("   ").Append(e.Score).Append('\n');
            }
            sb.Append("\n...\n\n").Append(lb.PlayerRank).Append(".  ").Append(Game.PlayerName).Append("   ").Append(Game.TotalEarned).Append("  ← sen");
            _list.text = sb.ToString();
            _info.text = $"{lb.Count} kervan, hibrit Quick Sort (yerinde, ortalama O(n log n)) ile {lb.LastSortMs:0.00} ms'de sıralandı.";
        }
    }
}
