// ====================================================================================================
// NE YAPAR     : Harita, rota bulma ve en kârlı 5 rota.
// ALGORİTMA    : Dijkstra, BFS (RotaBulucu) ve Top-K (TicaretAnalizi).
// NASIL ÇALIŞIR: Hedef seçilince rota hesaplanıp haritada boyanır, fırtınalı hatlar kırmızı görünür.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI.Screens
{
    // Harita: gerçek ray şekli noktalarla çizilir. Hedef seçince Dijkstra en hızlı rotayı (fırtına çarpanlı),
    // BFS durak sayısını bulur. Sağda Top-K ile en kârlı 5 ticaret rotası.
    public sealed class HaritaEkrani : Ekran
    {
        public override bool HidesHud => true;
        public override bool PausesGame => Game.DockedStation < 0; // yolda açılırsa oyun durur

        const float DotSpacing = 8f;
        static readonly Color DotNormal = new Color(0.55f, 0.48f, 0.38f);
        static readonly Color DotRoute = new Color(1f, 0.8f, 0.3f);
        static readonly Color DotStorm = new Color(0.9f, 0.35f, 0.25f);

        static readonly Color DotShortcut = new Color(0.25f, 0.5f, 0.62f);

        Image[] _shortcutDots;  // kestirme rayların noktaları
        int[] _shortcutLine;    // her noktanın hat numarası
        Image[] _dots;
        int[] _dotLine;
        Image[] _stationMarks;
        Image _trainMark;
        RectTransform _mapArea;
        Vector2 _min, _scale;
        Text _route, _weather, _top;
        Button[] _destinations;
        int[] _path;
        bool[] _routeLines;
        int _selected = -1;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var body = ArayuzParcalari.Window(root, "Harita ve Rotalar", new Vector2(1640f, 920f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            var row = ArayuzParcalari.Row(body.transform, 24f);
            ArayuzParcalari.Size(row, -1, 720);

            var mapBg = ArayuzParcalari.Image(row.transform, new Color(0.86f, 0.78f, 0.62f, 1f), "Map");
            ArayuzParcalari.Size(mapBg, 820, 720);
            _mapArea = mapBg.rectTransform;

            var side = ArayuzParcalari.Column(row.transform, 8f);
            ArayuzParcalari.Size(side, 720, 720);
            var hint = ArayuzParcalari.Paragraph(side.transform, "Hedef seç: Dijkstra en hızlı rotayı bulur. Fırtınalı hat 2 kat uzun sayılır, mavi noktalar ücretli kestirme raydır (yolda V).", 20, 52);
            hint.color = ArayuzParcalari.MutedText;

            int n = Game.StationCount;
            _destinations = new Button[n];
            var grid = ArayuzParcalari.Row(side.transform, 6f);
            ArayuzParcalari.Size(grid, -1, 110);
            var g1 = ArayuzParcalari.Column(grid.transform, 6f);
            var g2 = ArayuzParcalari.Column(grid.transform, 6f);
            ArayuzParcalari.Size(g1, 350, 110);
            ArayuzParcalari.Size(g2, 350, 110);
            for (int i = 0; i < n; i++)
            {
                int dest = i;
                _destinations[i] = ArayuzParcalari.Button(i % 2 == 0 ? g1.transform : g2.transform, Game.Station(i).DisplayName, () => Select(dest), 20, 32);
            }

            _route = ArayuzParcalari.Paragraph(side.transform, "", 22, 130);
            _route.color = ArayuzParcalari.Accent;
            _weather = ArayuzParcalari.Paragraph(side.transform, "", 20, 90);
            var topTitle = ArayuzParcalari.Paragraph(side.transform, "En kârlı 5 rota (Top-K heap, O(n log k)):", 22, 32);
            topTitle.color = ArayuzParcalari.Accent;
            _top = ArayuzParcalari.Paragraph(side.transform, "", 20, 200);

            ArayuzParcalari.Button(body.transform, "Geri", () => Ui.Back());

            BuildMap(n);
            _path = new int[n + 1];
            _routeLines = new bool[Game.Graph.LineCount]; // ray hatları + kestirmeler
        }

        // Rayı noktalarla çizer, istasyonları yerleştirir
        void BuildMap(int stationCount)
        {
            var track = Game.Track;
            int dots = Mathf.CeilToInt(track.Length / DotSpacing);
            var points = new Vector2[dots];
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < dots; i++)
            {
                track.Evaluate(i * DotSpacing, out var p, out _);
                points[i] = new Vector2(p.x, p.z);
                min = Vector2.Min(min, points[i]);
                max = Vector2.Max(max, points[i]);
            }

            // Oranı koruyarak harita alanına sığdır
            const float pad = 50f;
            Vector2 area = new Vector2(820f - pad * 2f, 720f - pad * 2f);
            float s = Mathf.Min(area.x / Mathf.Max(1f, max.x - min.x), area.y / Mathf.Max(1f, max.y - min.y));
            _min = min - (area / s - (max - min)) * 0.5f;
            _scale = new Vector2(s, s);

            _dots = new Image[dots];
            _dotLine = new int[dots];
            for (int i = 0; i < dots; i++)
            {
                _dots[i] = ArayuzParcalari.Image(_mapArea, DotNormal, "Dot");
                ArayuzParcalari.Place(_dots[i].rectTransform, Vector2.zero, ToMap(points[i]), new Vector2(9f, 9f));
                _dotLine[i] = Game.Line.LineAt(i * DotSpacing);
            }

            BuildShortcuts();

            _stationMarks = new Image[stationCount];
            for (int i = 0; i < stationCount; i++)
            {
                track.Evaluate(Game.Line.StationDistance(i), out var p, out _);
                var pos = ToMap(new Vector2(p.x, p.z));
                _stationMarks[i] = ArayuzParcalari.Image(_mapArea, new Color(0.25f, 0.17f, 0.1f), "Station");
                ArayuzParcalari.Place(_stationMarks[i].rectTransform, Vector2.zero, pos, new Vector2(22f, 22f));
                var label = ArayuzParcalari.Label(_mapArea, Game.Station(i).DisplayName, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
                label.color = new Color(0.2f, 0.13f, 0.07f);
                ArayuzParcalari.Place(label.rectTransform, Vector2.zero, pos + new Vector2(-100f, 18f), new Vector2(200f, 28f));
            }

            _trainMark = ArayuzParcalari.Image(_mapArea, new Color(0.1f, 0.35f, 0.75f), "Train");
        }

        // Kestirme rayların gerçek şeklini noktalarla çizer
        void BuildShortcuts()
        {
            var tracks = Game.ShortcutTracks;
            int total = 0;
            for (int k = 0; k < tracks.Length; k++) total += Mathf.CeilToInt(tracks[k].Length / DotSpacing);
            _shortcutDots = new Image[total];
            _shortcutLine = new int[total];
            int dot = 0;
            for (int k = 0; k < tracks.Length; k++)
                for (float d = 0f; d < tracks[k].Length; d += DotSpacing)
                {
                    tracks[k].Evaluate(d, out var p, out _);
                    _shortcutDots[dot] = ArayuzParcalari.Image(_mapArea, DotShortcut, "Shortcut");
                    ArayuzParcalari.Place(_shortcutDots[dot].rectTransform, Vector2.zero, ToMap(new Vector2(p.x, p.z)), new Vector2(6f, 6f));
                    _shortcutLine[dot] = Game.StationCount + k;
                    dot++;
                }
        }

        Vector2 ToMap(Vector2 world) => Vector2.Scale(world - _min, _scale) + new Vector2(50f, 50f);

        // Ekran her açıldığında çalışır
        public override void OnShow()
        {
            _selected = -1;
            for (int i = 0; i < _routeLines.Length; i++) _routeLines[i] = false;
            _route.text = $"Buradasın: {Game.Station(Game.CurrentOrNearestStation()).DisplayName}. Bir hedef seç.";
            RefreshWeather();
            RefreshTopRoutes();
            Paint();
        }

        // Hedef seçilince Dijkstra ile rotayı, BFS ile durak sayısını bulur
        void Select(int dest)
        {
            _selected = dest;
            int from = Game.CurrentOrNearestStation();
            for (int i = 0; i < _routeLines.Length; i++) _routeLines[i] = false;
            if (dest == from) { _route.text = "Zaten buradasın."; Paint(); return; }

            var sw = Stopwatch.StartNew();
            bool found = Game.Planner.FindFastest(Game.Graph, Game.Weather, from, dest, _path, out int len, out float cost);
            sw.Stop();
            int hops = Game.Planner.Hops(Game.Graph, from, dest);
            if (!found) { _route.text = "Rota yok."; Paint(); return; }
            WriteRoute(len, cost, RailOnlySeconds(from, dest), hops, sw.Elapsed.TotalMilliseconds);
            Paint();
        }

        // Kestirmesiz en hızlı süre: aynı Dijkstra, sadece ray grafında
        float RailOnlySeconds(int from, int dest)
        {
            var path = new int[_path.Length];
            Game.Planner.FindFastest(Game.RailGraph, Game.Weather, from, dest, path, out _, out float seconds);
            return seconds;
        }

        // Bulunan rotayı yazar ve geçtiği hatları işaretler
        void WriteRoute(int len, float cost, float railCost, int hops, double ms)
        {

            int n = Game.StationCount;
            var sb = new System.Text.StringBuilder(256);
            bool reverse = false;
            int fee = 0;
            bool usesShortcut = false;
            for (int i = 0; i < len; i++)
            {
                if (i > 0) sb.Append(" → ");
                sb.Append(Game.Station(_path[i]).DisplayName);
                if (i + 1 < len)
                {
                    int a = _path[i], b = _path[i + 1];
                    int k = Game.ShortcutBetween(a, b);
                    if (k >= 0)
                    {
                        usesShortcut = true;
                        fee += Game.Config.shortcuts[k].Fee;
                        _routeLines[n + k] = true;
                        sb.Append(" (kestirme)");
                    }
                    else if (b == (a + 1) % n) _routeLines[a] = true; // ileri
                    else { reverse = true; _routeLines[b] = true; }   // geri vites
                }
            }
            sb.Append("\nEn hızlı: ").Append(Mathf.CeilToInt(cost)).Append(" sn");
            if (usesShortcut) sb.Append(" (").Append(fee).Append(" akçe)   ·   sadece raydan: ").Append(Mathf.CeilToInt(railCost)).Append(" sn");
            if (reverse) sb.Append("   ·   geri vites var");
            sb.Append("\nEn az durak (BFS): ").Append(hops).Append("   ·   Dijkstra ").Append(ms.ToString("0.000")).Append(" ms");
            _route.text = sb.ToString();
        }

        // Fırtınalı hatları yazar
        void RefreshWeather()
        {
            var sb = new System.Text.StringBuilder(128);
            sb.Append("Hava: ");
            bool any = false;
            for (int line = 0; line < Game.Weather.LineCount; line++)
            {
                if (!Game.Weather.IsStormy(line)) continue;
                if (any) sb.Append(", ");
                sb.Append(Game.Director.LineName(line));
                any = true;
            }
            if (!any) sb.Append("bütün hatlar açık.");
            else sb.Append(" hattında tuz fırtınası (kırmızı).");
            _weather.text = sb.ToString();
        }

        // En kârlı 5 rotayı Top-K ile bulup yazar
        void RefreshTopRoutes()
        {
            int k = Game.Trade.FindTop(Game.Markets);
            var sb = new System.Text.StringBuilder(256);
            for (int i = 0; i < k; i++)
            {
                var r = Game.Trade.Top(i);
                sb.Append(i + 1).Append(". ").Append(Game.Station(r.From).DisplayName).Append(" → ").Append(Game.Station(r.To).DisplayName)
                  .Append(": ").Append(Game.Goods[r.Good].Name).Append(", ton başı ").Append(Mathf.RoundToInt(r.ProfitPerTon)).Append(" akçe\n");
            }
            if (k == 0) sb.Append("Şu an kârlı rota yok.");
            _top.text = sb.ToString();
        }

        // Noktaları boyar: fırtına kırmızı, rota altın rengi
        void Paint()
        {
            for (int i = 0; i < _dots.Length; i++)
            {
                int line = _dotLine[i];
                _dots[i].color = Game.Weather.IsStormy(line) ? DotStorm : _routeLines[line] ? DotRoute : DotNormal;
            }
            for (int i = 0; i < _shortcutDots.Length; i++)
                _shortcutDots[i].color = _routeLines[_shortcutLine[i]] ? DotRoute : DotShortcut;
            for (int i = 0; i < _stationMarks.Length; i++)
                _stationMarks[i].color = i == _selected ? DotRoute : i == Game.CurrentOrNearestStation() ? new Color(0.1f, 0.35f, 0.75f) : new Color(0.25f, 0.17f, 0.1f);

            Game.Train.Evaluate(Game.Train.Sim.Distance, out var p, out _);
            ArayuzParcalari.Place(_trainMark.rectTransform, Vector2.zero, ToMap(new Vector2(p.x, p.z)), new Vector2(16f, 16f));
        }
    }
}
