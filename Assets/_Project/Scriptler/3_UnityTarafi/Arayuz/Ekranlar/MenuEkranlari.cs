// ====================================================================================================
// NE YAPAR     : Ana menü, mola, yardım, zafer ve yenilgi ekranları.
// ALGORİTMA    : Algoritma yok.
// NASIL ÇALIŞIR: Düğmeler ArayuzYoneticisi'ne aç, geri ya da yeniden başla der.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI.Screens
{
    public sealed class AnaMenuEkrani : Ekran
    {
        public override bool PausesGame => true;
        public override bool HidesHud => true;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var bg = ArayuzParcalari.Image(root, new Color(0.08f, 0.06f, 0.04f, 0.82f), "Backdrop");
            bg.raycastTarget = true;
            ArayuzParcalari.Stretch(bg.rectTransform);

            var col = ArayuzParcalari.Column(root, 14f);
            ArayuzParcalari.Place((RectTransform)col.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 760f));
            col.childAlignment = TextAnchor.MiddleCenter;

            var title = ArayuzParcalari.Label(col.transform, "IRON CARAVAN", 96, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.color = ArayuzParcalari.Accent;
            ArayuzParcalari.Size(title, -1, 120);
            var sub = ArayuzParcalari.Label(col.transform, "Demir Kervan  ·  1887", 30, TextAnchor.MiddleCenter, FontStyle.Italic);
            sub.color = ArayuzParcalari.MutedText;
            ArayuzParcalari.Size(sub, -1, 44);
            var story = ArayuzParcalari.Label(col.transform,
                "Büyük Deprem yolları yıktı, şehirler birbirinden koptu. Ayakta kalan tek ağ terk edilmiş demiryolu.\n" +
                "Makinist Nevra Demirci, dedesinden kalan lokomotifle şehirleri yeniden bağlıyor ve kayıp kardeşinin izini sürüyor.",
                22, TextAnchor.MiddleCenter);
            ArayuzParcalari.Size(story, -1, 120);

            ArayuzParcalari.Button(col.transform, "Yolculuğa Başla", () => Ui.Back(), 30, 70);
            ArayuzParcalari.Button(col.transform, "Nasıl Oynanır", () => Ui.Show(Ui.Help), 26);
            ArayuzParcalari.Button(col.transform, "Kervan Sıralaması", () => Ui.Show(Ui.SiralamaTablosu), 26);
            ArayuzParcalari.Button(col.transform, "Çıkış", Application.Quit, 26);
        }

        // Bu ekrandan Esc ile çıkılmaz
        public override void OnBack() { } // ana menüden Esc ile çıkılmaz
    }

    public sealed class MolaEkrani : Ekran
    {
        public override bool PausesGame => true;
        public override bool HidesHud => true;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Mola", new Vector2(520f, 560f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            ArayuzParcalari.Button(body.transform, "Devam", () => Ui.Back());
            ArayuzParcalari.Button(body.transform, "Harita ve Rotalar", () => Ui.Show(Ui.Map));
            ArayuzParcalari.Button(body.transform, "Kervan Sıralaması", () => Ui.Show(Ui.SiralamaTablosu));
            ArayuzParcalari.Button(body.transform, "Nasıl Oynanır", () => Ui.Show(Ui.Help));
            ArayuzParcalari.Button(body.transform, "Ana Menü (yeniden başla)", () => Ui.RestartGame());
        }
    }

    public sealed class YardimEkrani : Ekran
    {
        public override bool PausesGame => true;
        public override bool HidesHud => true;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Nasıl Oynanır", new Vector2(1180f, 860f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            ArayuzParcalari.Paragraph(body.transform,
                "AMAÇ: Şehirler arasında mal ve yolcu taşıyıp hedef akçeye ulaş.\n" +
                "KAYBETME: Tren 60 saniye vagonsuz kalırsa kervan dağılır, oyun biter.\n\n" +
                "SÜRÜŞ: W ileri, S geri, Boşluk fren. Bir istasyonun peronunda durunca istasyon menüsü açılır.\n" +
                "İSTASYON: Peronda yolcuları bindir (ilk gelen ilk biner, vali sırayı atlar). Pazarda ucuz al, başka şehirde pahalı sat.\n" +
                "ATÖLYE (Demirkapı): vagon al, motoru güçlendir, vagonları diz ya da döner platformda ters çevir.\n" +
                "HAYDUTLAR: Kuyruktaki vagona yetişip bağı keserler. Fareyle tıklayıp vur; zırhlı vagonlar kendiliğinden ateş eder.\n" +
                "KOPAN VAGON: Geri vitesle yanına gidip değ, yeniden bağlanır. Süre dolarsa kaybolur.\n" +
                "ZAMAN PUSULASI: T tuşunu basılı tut, son 10 saniye geri sarılır. Kopan vagon bile yerine döner.\n" +
                "FIRTINA: Tuz fırtınası olan hatta hız yarıya düşer. Harita en hızlı rotayı fırtınaya göre önerir.\n" +
                "KANYON ŞANTİYESİ: Rayları döşeyip kanyonu geç (Ctrl+Z geri al, Ctrl+Y yinele), ödülü kap.\n\n" +
                "SUNUM KISAYOLLARI: F1 +1000 akçe · F2 haydut dalgası · F3 burada fırtına · F4 son vagonu kopar · F5 vali gelir · F6 yenilgi",
                24, 700);
            ArayuzParcalari.Button(body.transform, "Geri", () => Ui.Back());
        }
    }

    public sealed class YenilgiEkrani : Ekran
    {
        public override bool PausesGame => true;
        public override bool HidesHud => true;
        Text _stats;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Kervan dağıldı", new Vector2(720f, 460f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            _stats = ArayuzParcalari.Paragraph(body.transform, "", 26, 220);
            ArayuzParcalari.Button(body.transform, "Yeniden başla", () => Ui.RestartGame());
        }

        // Ekran her açıldığında çalışır
        public override void OnShow()
        {
            _stats.text =
                "Haydutlar bütün vagonları aldı ve Nevra yenisini bulamadı.\n\n" +
                $"Kasadaki akçe: {Game.Money}\nToplam kazanç: {Game.TotalEarned}";
        }

        // Oyun bitti: Esc ile oyuna dönülmez
        public override void OnBack() { }
    }

    public sealed class ZaferEkrani : Ekran
    {
        public override bool PausesGame => true;
        public override bool HidesHud => true;
        Text _stats;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Bölüm 1 tamamlandı!", new Vector2(720f, 520f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            _stats = ArayuzParcalari.Paragraph(body.transform, "", 26, 260);
            ArayuzParcalari.Button(body.transform, "Yolculuğa devam et", () => Ui.Back());
            ArayuzParcalari.Button(body.transform, "Yeniden başla", () => Ui.RestartGame());
        }

        // Ekran her açıldığında çalışır
        public override void OnShow()
        {
            _stats.text =
                $"Nevra kardeşinin izini Bakır Vadisi'nde buldu.\n\n" +
                $"Kasadaki akçe: {Game.Money}\nToplam kazanç: {Game.TotalEarned}\n" +
                $"Vagon sayısı: {Game.Train.Chain.WagonCount}\nMotor seviyesi: {Game.EngineLevel}";
        }
    }
}
