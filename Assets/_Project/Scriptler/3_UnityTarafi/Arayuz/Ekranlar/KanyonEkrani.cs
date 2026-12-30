// ====================================================================================================
// NE YAPAR     : Kanyon bulmacası ekranı.
// ALGORİTMA    : İki yığınla geri al/yinele (GeriAlGecmisi).
// NASIL ÇALIŞIR: Kareye tıklayınca karo değişir. Ctrl+Z geri alır, Ctrl+Y yineler.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using IronCaravan.Game;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace IronCaravan.UI.Screens
{
    // Kanyon bulmacası: karoya tıkla = KaroKoyKomutu (GeriAlGecmisi.Do). Ctrl+Z / Ctrl+Y = iki yığınla undo/redo.
    public sealed class KanyonEkrani : Ekran
    {
        public override bool HidesHud => true;
        const float Cell = 84f;
        static readonly Color Sand = new Color(0.82f, 0.68f, 0.48f);
        static readonly Color Rock = new Color(0.38f, 0.27f, 0.2f);
        static readonly Color Rail = new Color(0.25f, 0.2f, 0.17f);
        static readonly Color Solved = new Color(0.35f, 0.65f, 0.3f);

        Image[,] _arms;   // [hücre, yön] N E S W
        Image[] _hubs;
        Text _status;
        int _w, _h;

        // Ekranın düğme ve yazılarını bir kez kurar
        protected override void Build(RectTransform root)
        {
            var grid = Game.Canyon;
            _w = grid.Width;
            _h = grid.Height;

            var body = ArayuzParcalari.Window(root, "Kanyon Şantiyesi", new Vector2(1100f, 900f), new Vector2(0.5f, 0.5f), Vector2.zero, out _);
            var note = ArayuzParcalari.Paragraph(body.transform, "Soldaki girişi sağdaki çıkışa bağla. Tıkla: karo döner (düz, köşe, boş). Kayalara ray döşenmez.", 20, 50);
            note.color = ArayuzParcalari.MutedText;

            var boardHolder = ArayuzParcalari.Rect(body.transform, "BoardHolder");
            ArayuzParcalari.Size(boardHolder, -1, _h * Cell + 20f);
            var board = ArayuzParcalari.Rect(boardHolder, "Board");
            ArayuzParcalari.Place(board, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_w * Cell, _h * Cell));

            _arms = new Image[_w * _h, 4];
            _hubs = new Image[_w * _h];
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                int cx = x, cy = y, i = y * _w + x;
                var cellRt = ArayuzParcalari.Rect(board, $"Cell {x},{y}");
                ArayuzParcalari.Place(cellRt, new Vector2(0f, 1f), new Vector2(x * Cell, -y * Cell), new Vector2(Cell - 4f, Cell - 4f));
                var bg = cellRt.gameObject.AddComponent<Image>();
                bg.color = grid.IsRock(x, y) ? Rock : Sand;
                if (!grid.IsRock(x, y))
                {
                    var b = cellRt.gameObject.AddComponent<Button>();
                    b.targetGraphic = bg;
                    b.onClick.AddListener(() => { Game.PlaceCanyonTile(cx, cy); Refresh(); });
                }
                _arms[i, 0] = Arm(cellRt, new Vector2(0.5f, 0.75f), new Vector2(14f, Cell * 0.5f));
                _arms[i, 1] = Arm(cellRt, new Vector2(0.75f, 0.5f), new Vector2(Cell * 0.5f, 14f));
                _arms[i, 2] = Arm(cellRt, new Vector2(0.5f, 0.25f), new Vector2(14f, Cell * 0.5f));
                _arms[i, 3] = Arm(cellRt, new Vector2(0.25f, 0.5f), new Vector2(Cell * 0.5f, 14f));
                _hubs[i] = Arm(cellRt, new Vector2(0.5f, 0.5f), new Vector2(14f, 14f));
            }

            // Giriş ve çıkış okları
            Arrow(board, new Vector2(-34f, -(grid.EntryRow + 0.5f) * Cell), "▶");
            Arrow(board, new Vector2(_w * Cell + 2f, -(grid.ExitRow + 0.5f) * Cell), "▶");

            _status = ArayuzParcalari.Paragraph(body.transform, "", 24, 40);
            var row = ArayuzParcalari.Row(body.transform, 10f);
            ArayuzParcalari.Size(row, -1, 56);
            var undo = ArayuzParcalari.Button(row.transform, "Geri Al (Ctrl+Z)", () => { Game.UndoCanyon(); Refresh(); }, 22);
            ArayuzParcalari.Size(undo, 300, 56);
            var redo = ArayuzParcalari.Button(row.transform, "Yinele (Ctrl+Y)", () => { Game.RedoCanyon(); Refresh(); }, 22);
            ArayuzParcalari.Size(redo, 300, 56);
            var back = ArayuzParcalari.Button(row.transform, "Geri", () => Ui.Back(), 22);
            ArayuzParcalari.Size(back, 200, 56);
        }

        // Karonun bir yöne uzanan ray parçası
        static Image Arm(RectTransform cell, Vector2 anchor, Vector2 size)
        {
            var img = ArayuzParcalari.Image(cell, Rail, "Arm");
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            img.enabled = false;
            return img;
        }

        // Giriş ve çıkışı gösteren ok
        static void Arrow(RectTransform board, Vector2 pos, string glyph)
        {
            var t = ArayuzParcalari.Label(board, glyph, 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.color = ArayuzParcalari.Accent;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(32f, 40f);
        }

        // Ekran her açıldığında çalışır
        public override void OnShow() => Refresh();

        // Ctrl+Z ve Ctrl+Y tuşlarını dinler
        public override void Tick()
        {
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (!ctrl) return;
            if (Input.GetKeyDown(KeyCode.Z)) { Game.UndoCanyon(); Refresh(); }
            if (Input.GetKeyDown(KeyCode.Y)) { Game.RedoCanyon(); Refresh(); }
        }

        // Ekrandaki bilgileri güncel değerlerle yeniden yazar
        void Refresh()
        {
            var g = Game.Canyon;
            Color rail = Game.CanyonSolved ? Solved : Rail;
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                int i = y * _w + x;
                var t = g[x, y];
                Set(_arms[i, 0], (t & KaroYonleri.N) != 0, rail);
                Set(_arms[i, 1], (t & KaroYonleri.E) != 0, rail);
                Set(_arms[i, 2], (t & KaroYonleri.S) != 0, rail);
                Set(_arms[i, 3], (t & KaroYonleri.W) != 0, rail);
                Set(_hubs[i], t != KaroYonleri.None, rail);
            }

            var h = Game.CanyonHistory;
            _status.text = Game.CanyonSolved
                ? $"Hat tamam! Ödül alındı: {Game.Config.canyonReward} akçe."
                : $"Döşenen karo: {g.PlacedCount}   ·   geri alınabilir: {h.UndoCount}   ·   yinelenebilir: {h.RedoCount}";
            _status.color = Game.CanyonSolved ? ArayuzParcalari.Good : ArayuzParcalari.TextColor;
        }

        // Ray parçasını gösterir ya da gizler
        static void Set(Image img, bool on, Color c)
        {
            img.enabled = on;
            if (on) img.color = c;
        }
    }
}
