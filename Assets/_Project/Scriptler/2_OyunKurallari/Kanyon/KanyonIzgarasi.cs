// ====================================================================================================
// NE YAPAR     : Kanyon bulmacasının ızgarası, karo koyma komutu ve çözüm denetimi.
// ALGORİTMA    : Izgarada yol takibi, O(genişlik x yükseklik). Yönler bit bayrağıdır.
// NASIL ÇALIŞIR: Çözücü girişten başlar, her karoda diğer uca geçer. Çıkışa varırsa bulmaca çözülmüştür.
// NEREDE KULLANILIR: OyunYoneticisi, KanyonEkrani.
// ====================================================================================================
using System;

namespace IronCaravan.Simulation
{
    // Bir karonun hangi yönlere bağlandığı (bit bayrakları). Kuzey = y - 1 (üst satır).
    [Flags]
    public enum KaroYonleri : byte { None = 0, N = 1, E = 2, S = 4, W = 8 }

    // Kanyon bulmacası: ızgaraya ray karoları döşeyip soldaki girişi sağdaki çıkışa bağla.
    public sealed class KanyonIzgarasi
    {
        // Tıklayınca karo bu sırayla döner
        public static readonly KaroYonleri[] Cycle =
        {
            KaroYonleri.None,
            KaroYonleri.E | KaroYonleri.W, KaroYonleri.N | KaroYonleri.S,
            KaroYonleri.N | KaroYonleri.E, KaroYonleri.E | KaroYonleri.S, KaroYonleri.S | KaroYonleri.W, KaroYonleri.W | KaroYonleri.N,
        };

        readonly KaroYonleri[] _tiles;
        readonly bool[] _rock;

        public int Width { get; }
        public int Height { get; }
        public int EntryRow { get; }
        public int ExitRow { get; }

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public KanyonIzgarasi(int width, int height, int entryRow, int exitRow)
        {
            Width = width;
            Height = height;
            EntryRow = entryRow;
            ExitRow = exitRow;
            _tiles = new KaroYonleri[width * height];
            _rock = new bool[width * height];
        }

        public KaroYonleri this[int x, int y] => _tiles[y * Width + x];
        // Bu karede kaya mı var? Kayaya ray döşenmez
        public bool IsRock(int x, int y) => _rock[y * Width + x];
        public void SetRock(int x, int y, bool rock) { _rock[y * Width + x] = rock; if (rock) _tiles[y * Width + x] = KaroYonleri.None; }

        // Sadece komutlar üzerinden çağrılır (geri alınabilsin)
        internal void Set(int x, int y, KaroYonleri t) => _tiles[y * Width + x] = t;

        public int PlacedCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _tiles.Length; i++) if (_tiles[i] != KaroYonleri.None) c++;
                return c;
            }
        }

        // Tıklayınca gelecek sıradaki karo
        public static KaroYonleri Next(KaroYonleri t)
        {
            for (int i = 0; i < Cycle.Length; i++)
                if (Cycle[i] == t) return Cycle[(i + 1) % Cycle.Length];
            return KaroYonleri.None;
        }

        // Yönün tersi: kuzey-güney, doğu-batı
        public static KaroYonleri Opposite(KaroYonleri d)
        {
            switch (d)
            {
                case KaroYonleri.N: return KaroYonleri.S;
                case KaroYonleri.S: return KaroYonleri.N;
                case KaroYonleri.E: return KaroYonleri.W;
                default: return KaroYonleri.E;
            }
        }
    }

    // Karo döşeme komutu: eski ve yeni karoyu bilir -> geri alınabilir.
    public sealed class KaroKoyKomutu : IKomut
    {
        readonly KanyonIzgarasi _grid;
        readonly int _x, _y;
        readonly KaroYonleri _before, _after;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public KaroKoyKomutu(KanyonIzgarasi grid, int x, int y, KaroYonleri after)
        {
            _grid = grid;
            _x = x;
            _y = y;
            _before = grid[x, y];
            _after = after;
        }

        // Hamleyi yap: yeni karoyu koy
        public void Execute() => _grid.Set(_x, _y, _after);
        // Hamleyi geri al: eski karoyu koy
        public void Undo() => _grid.Set(_x, _y, _before);
    }

    public static class KanyonCozucu
    {
        // Girişten (sol kenar, EntryRow) yürür; her karonun iki ucu olduğundan yol tektir. O(W·H)
        public static bool IsSolved(KanyonIzgarasi g, out int length)
        {
            int x = 0, y = g.EntryRow;
            KaroYonleri from = KaroYonleri.W;
            length = 0;

            for (int steps = 0; steps <= g.Width * g.Height; steps++)
            {
                if (g.IsRock(x, y)) return false;
                KaroYonleri t = g[x, y];
                // Karo geldiğimiz yöne bağlı değilse yol kopuktur
                if ((t & from) == 0) return false;   // bu karo geldiğimiz yöne bağlı değil
                // Karonun diğer ucu: girdiğimiz yön dışındaki yön
                KaroYonleri exit = t & ~from;
                length++;

                if (exit == KaroYonleri.E && x == g.Width - 1 && y == g.ExitRow) return true;

                switch (exit)
                {
                    case KaroYonleri.N: y--; break;
                    case KaroYonleri.S: y++; break;
                    case KaroYonleri.E: x++; break;
                    case KaroYonleri.W: x--; break;
                    default: return false;
                }
                if (x < 0 || y < 0 || x >= g.Width || y >= g.Height) return false;
                from = KanyonIzgarasi.Opposite(exit);
            }
            return false; // döngüye girdi
        }
    }
}
