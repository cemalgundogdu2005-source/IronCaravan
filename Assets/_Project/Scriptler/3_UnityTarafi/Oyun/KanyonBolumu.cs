// ====================================================================================================
// NE YAPAR     : Kanyon bulmacasının haritası.
// ALGORİTMA    : Metinden ızgara kurma, O(genişlik x yükseklik).
// NASIL ÇALIŞIR: 'R' kaya, '.' boş yerdir. Haritayı değiştirmek için sadece bu metin değişir.
// NEREDE KULLANILIR: OyunYoneticisi.
// ====================================================================================================
using IronCaravan.Simulation;

namespace IronCaravan.Game
{
    // Kanyon bulmacasının haritası. 'R' = kaya. Giriş solda 1. satır, çıkış sağda 4. satır.
    public static class KanyonBolumu
    {
        static readonly string[] Map =
        {
            "...R.....",
            "...R..R..",
            ".R....R..",
            ".R..R....",
            "....R..R.",
            "..R....R.",
        };

        public const int EntryRow = 1;
        public const int ExitRow = 4;

        // Metin haritayı ızgaraya çevirir
        public static KanyonIzgarasi Create()
        {
            var grid = new KanyonIzgarasi(Map[0].Length, Map.Length, EntryRow, ExitRow);
            for (int y = 0; y < Map.Length; y++)
            for (int x = 0; x < Map[y].Length; x++)
                if (Map[y][x] == 'R') grid.SetRock(x, y, true);
            return grid;
        }
    }
}
