// ====================================================================================================
// NE YAPAR     : Al-sat tablosu.
// ALGORİTMA    : PazarTablosu (kararlı Merge Sort), OtomatikYukleyici (açgözlü), OtomatikSatici (tarama).
// NASIL ÇALIŞIR: Sütun başlığına tıklayınca sıralar, satırdaki düğmelerle alıp satar.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI.Screens
{
    // Pazar tablosu. Sütun başlığına tıkla = PazarTablosu.SortBy (kararlı Merge Sort).
    // Satır arayüzleri sabit; sıralama sadece hangi satırda hangi malın yazdığını değiştirir.
    public sealed class PazarEkrani : Ekran
    {
        public override bool HidesHud => true;
        static readonly string[] RarityNames = { "", "Sıradan", "Değerli", "Nadir", "Efsane" };
        static readonly (PazarSutunu column, string title, float width)[] Columns =
        {
            (PazarSutunu.Name, "Mal", 190), (PazarSutunu.Price, "Alış", 110), (PazarSutunu.Weight, "Ağırlık", 120),
            (PazarSutunu.Rarity, "Nadirlik", 130), (PazarSutunu.Stock, "Stok", 100), (PazarSutunu.Held, "Ambarda", 120),
        };

        PazarTablosu _board;
        Text[][] _cells;
        Text[] _sellCells;
        GameObject[] _rows;
        Text[] _headers;
        Text _footer, _sortInfo, _result;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Pazar", new Vector2(1500f, 900f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            _board = new PazarTablosu(16);

            // Başlık satırı: tıklanabilir sütunlar
            var header = ArayuzParcalari.Row(body.transform, 6f);
            ArayuzParcalari.Size(header, -1, 46);
            _headers = new Text[Columns.Length];
            for (int c = 0; c < Columns.Length; c++)
            {
                var col = Columns[c].column;
                var b = ArayuzParcalari.Button(header.transform, Columns[c].title, () => SortBy(col), 22, 46);
                ArayuzParcalari.Size(b, Columns[c].width, 46);
                _headers[c] = b.GetComponentInChildren<Text>();
            }
            var sellHead = ArayuzParcalari.Label(header.transform, "Satış", 22, TextAnchor.MiddleCenter, FontStyle.Bold);
            ArayuzParcalari.Size(sellHead, 110, 46);

            int rowCount = Game.Goods.Length;
            _cells = new Text[rowCount][];
            _sellCells = new Text[rowCount];
            _rows = new GameObject[rowCount];
            for (int r = 0; r < rowCount; r++)
            {
                int row = r;
                var line = ArayuzParcalari.Row(body.transform, 6f);
                ArayuzParcalari.Size(line, -1, 52);
                _rows[r] = line.gameObject;
                _cells[r] = new Text[Columns.Length];
                for (int c = 0; c < Columns.Length; c++)
                {
                    var t = ArayuzParcalari.Label(line.transform, "", 22, c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
                    ArayuzParcalari.Size(t, Columns[c].width, 52);
                    _cells[r][c] = t;
                }
                _sellCells[r] = ArayuzParcalari.Label(line.transform, "", 22, TextAnchor.MiddleCenter);
                ArayuzParcalari.Size(_sellCells[r], 110, 52);
                Btn(line.transform, "Al 1", () => Trade(row, 1, true));
                Btn(line.transform, "Al 10", () => Trade(row, 10, true));
                Btn(line.transform, "Sat 1", () => Trade(row, 1, false));
                Btn(line.transform, "Hepsini sat", () => Trade(row, int.MaxValue, false), 150);
            }

            _sortInfo = ArayuzParcalari.Paragraph(body.transform, "", 20, 30);
            _sortInfo.color = ArayuzParcalari.MutedText;
            _footer = ArayuzParcalari.Paragraph(body.transform, "", 24, 36);
            _result = ArayuzParcalari.Paragraph(body.transform, "", 22, 32);
            _result.color = ArayuzParcalari.Good;

            var actions = ArayuzParcalari.Row(body.transform, 10f);
            ArayuzParcalari.Size(actions, -1, 56);
            Action(actions.transform, "Otomatik Al-Sat", AutoTrade);
            Action(actions.transform, "Otomatik Sat (kârlıysa)", AutoSell);
            Action(actions.transform, "Otomatik Yükle (açgözlü)", AutoLoad);
            var back = ArayuzParcalari.Button(actions.transform, "Geri", () => Ui.Back(), 22);
            ArayuzParcalari.Size(back, 200, 56);
        }

        // Alttaki geniş düğme
        static void Action(Transform parent, string label, UnityEngine.Events.UnityAction a)
        {
            var b = ArayuzParcalari.Button(parent, label, a, 22);
            ArayuzParcalari.Size(b, 330, 56);
        }

        // Satırdaki küçük al/sat düğmesi
        static void Btn(Transform parent, string label, UnityEngine.Events.UnityAction a, float width = 100f)
        {
            var b = ArayuzParcalari.Button(parent, label, a, 20, 46);
            ArayuzParcalari.Size(b, width, 46);
        }

        // Ekran her açıldığında çalışır
        public override void OnShow()
        {
            _result.text = "";
            Refresh();
        }

        // Sütun başlığına tıklanınca tabloyu sıralar
        void SortBy(PazarSutunu c)
        {
            _board.SortBy(c);
            Refresh();
        }

        // Satırdaki malı alır ya da satar
        void Trade(int row, int quantity, bool buy)
        {
            int good = _board[row].Good;
            bool ok = buy ? Game.Buy(good, quantity) : Game.Sell(good, quantity);
            if (!ok) _result.text = buy ? "Alınamadı: para, ambar yeri ya da stok yetmiyor." : "Ambarda bu mal yok.";
            else _result.text = "";
            Refresh();
        }

        // Açgözlü algoritmayla ambarı doldurur
        void AutoLoad()
        {
            _result.text = LoadText(Game.AutoLoad());
            Refresh();
        }

        // Burada kâr bırakan malları satar
        void AutoSell()
        {
            int kinds = Game.AutoSell(out int profit);
            _result.text = SellText(kinds, profit);
            Refresh();
        }

        // Önce satar, sonra boşalan yeri kârlı mallarla doldurur
        void AutoTrade()
        {
            int sold = Game.AutoSell(out int profit);
            _result.text = SellText(sold, profit) + "  " + LoadText(Game.AutoLoad());
            Refresh();
        }

        // Satış sonucunun yazısı
        static string SellText(int kinds, int profit) =>
            kinds > 0 ? $"{kinds} çeşit mal satıldı, kâr: {profit} akçe." : "Burada kârla satılacak mal yok.";

        // Yükleme sonucunun yazısı
        static string LoadText(int kinds) =>
            kinds > 0 ? $"Ton başı kâra göre {kinds} çeşit mal yüklendi." : "Alınacak kârlı mal yok ya da yer/para kalmadı.";

        // Ekrandaki bilgileri güncel değerlerle yeniden yazar
        void Refresh()
        {
            int s = Game.DockedStation;
            if (s < 0) return;
            _board.Refresh(Game.Markets[s], Game.Cargo);

            for (int r = 0; r < _rows.Length; r++)
            {
                var row = _board[r];
                var c = _cells[r];
                c[0].text = row.Name;
                c[1].text = row.BuyPrice.ToString();
                c[2].text = row.Weight.ToString("0.0#") + " t";
                c[3].text = RarityNames[Mathf.Clamp(row.Rarity, 1, 4)];
                c[4].text = row.Stock.ToString();
                c[5].text = row.Held.ToString();
                c[5].color = row.Held > 0 ? ArayuzParcalari.Accent : ArayuzParcalari.TextColor;
                _sellCells[r].text = row.SellPrice.ToString();
                float shift = Game.Markets[s].Shift(row.Good);
                c[1].color = shift > 1.01f ? ArayuzParcalari.Danger : shift < 0.99f ? ArayuzParcalari.Good : ArayuzParcalari.TextColor;
            }

            for (int i = 0; i < Columns.Length; i++)
                _headers[i].text = Columns[i].title + (Columns[i].column == _board.SortColumn ? (_board.Descending ? " ▼" : " ▲") : "");

            _sortInfo.text = "Sıralama: kararlı Merge Sort. Önce bir sütuna, sonra diğerine tıkla: eşit olanlar önceki sırayı korur. Kırmızı/yeşil fiyat = Konsorsiyum oyunu.";
            _footer.text = $"Akçe: {Game.Money}     Ambar: {Game.Cargo.Weight:0.#} / {Game.Cargo.Capacity:0} ton";
        }
    }
}
