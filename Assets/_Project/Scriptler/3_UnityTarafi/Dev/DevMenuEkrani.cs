// ====================================================================================================
// NE YAPAR     : Dev menüsü: her istasyona, her ekrana ve her olaya tek tıkla ulaşım.
// ALGORİTMA    : Doğrusal arama O(n): atölyesi ya da kanyonu olan istasyonu bulur.
// NASIL ÇALIŞIR: Pazar, peron ve atölye istasyon ister; menü treni önce uygun istasyona ışınlar, sonra ekranı açar.
// NEREDE KULLANILIR: DevKontrol (Tab tuşu).
// ====================================================================================================
using System;
using IronCaravan.Data;
using IronCaravan.Dev;
using UnityEngine;

namespace IronCaravan.UI.Screens
{
    public sealed class DevMenuEkrani : Ekran
    {
        public override bool PausesGame => true;
        public override bool HidesHud => true;

        readonly DevKontrol _dev;

        // Kurucu: baskını başlatabilmek için dev kontrolünü alır
        public DevMenuEkrani(DevKontrol dev) { _dev = dev; }

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Dev Menüsü", new Vector2(1260f, 760f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            var row = ArayuzParcalari.Row(body.transform, 20f);
            ArayuzParcalari.Size(row, -1, 580);

            var go = Section(row.transform, "IŞINLAN");
            for (int i = 0; i < Game.StationCount; i++)
            {
                int station = i; // her düğme kendi numarasını hatırlasın
                ArayuzParcalari.Button(go, Game.Station(i).DisplayName, () => Game.TeleportTo(station), 22);
            }

            var screens = Section(row.transform, "EKRAN AÇ");
            ArayuzParcalari.Button(screens, "Pazar", () => OpenAt(_ => true, Ui.Market), 22);
            ArayuzParcalari.Button(screens, "Peron", () => OpenAt(_ => true, Ui.Platform), 22);
            ArayuzParcalari.Button(screens, "Atölye", () => OpenAt(s => s.HasWorkshop, Ui.Workshop), 22);
            ArayuzParcalari.Button(screens, "Kanyon bulmacası", () => OpenAt(s => s.HasCanyonWorks, Ui.Canyon), 22);
            ArayuzParcalari.Button(screens, "Harita ve rotalar", () => Ui.Show(Ui.Map), 22);
            ArayuzParcalari.Button(screens, "Kervan sıralaması", () => Ui.Show(Ui.SiralamaTablosu), 22);
            ArayuzParcalari.Button(screens, "Zafer ekranı", () => Ui.Show(Ui.Victory), 22);
            ArayuzParcalari.Button(screens, "Yenilgi ekranı", () => Game.ForceDefeat(), 22);

            var events = Section(row.transform, "OLAY BAŞLAT");
            ArayuzParcalari.Button(events, "Soyguncu baskını", () => OnRoad(_dev.StartRaid), 22);
            ArayuzParcalari.Button(events, "Burada fırtına", () => OnRoad(Game.Director.TriggerStormHere), 22);
            ArayuzParcalari.Button(events, "Son vagonu kopar", () => OnRoad(() => Game.Train.DetachLast()), 22);
            ArayuzParcalari.Button(events, "Vali getir", () => { Game.SpawnVip(Game.CurrentOrNearestStation()); Ui.Back(); }, 22);
            ArayuzParcalari.Button(events, "+5000 akçe", () => Game.Earn(5000), 22);
            ArayuzParcalari.Button(events, "Zırhlı vagon ekle", () => { if (Game.Train.CanAddWagon) Game.Train.AddWagon(2); Ui.Back(); }, 22);
            ArayuzParcalari.Button(events, "Kanyonu sıfırla", () => { Game.ResetCanyon(); Ui.Back(); }, 22);

            ArayuzParcalari.Button(body.transform, "Kapat  (Tab)", () => Ui.Back(), 22);
        }

        // Başlıklı düğme sütunu
        static Transform Section(Transform parent, string title)
        {
            var col = ArayuzParcalari.Column(parent, 8f);
            ArayuzParcalari.Size(col, 385);
            var label = ArayuzParcalari.Label(col.transform, title, 22, TextAnchor.MiddleLeft, FontStyle.Bold);
            label.color = ArayuzParcalari.Accent;
            ArayuzParcalari.Size(label, -1, 36);
            return col.transform;
        }

        // Koşula uyan istasyona ışınlar (önce en yakındakine bakar), sonra ekranı açar
        void OpenAt(Func<IstasyonTanimi, bool> fits, Ekran screen)
        {
            int start = Game.CurrentOrNearestStation();
            for (int i = 0; i < Game.StationCount; i++)
            {
                int s = (start + i) % Game.StationCount;
                if (!fits(Game.Station(s))) continue;
                Game.TeleportTo(s); // yanaşınca istasyon menüsü açılır
                Ui.Show(screen);
                return;
            }
        }

        // Yol olayları için menüleri kapatıp treni yola çıkarır, sonra olayı başlatır
        void OnRoad(Action action)
        {
            Ui.Depart();
            action();
        }
    }
}
