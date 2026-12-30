// ====================================================================================================
// NE YAPAR     : Geri al (Ctrl+Z) ve yinele (Ctrl+Y).
// ALGORİTMA    : İki yığın + Command (komut) deseni. Do, Undo ve Redo O(1).
// NASIL ÇALIŞIR: Yapılan komut birinci yığına girer. Geri alınınca ikinci yığına geçer. Yeni komut gelince ikinci yığın silinir.
// NEREDE KULLANILIR: Kanyon bulmacası (OyunYoneticisi, KanyonEkrani).
// ====================================================================================================
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // Command deseni: her düzenleme kendini geri alabilir.
    public interface IKomut
    {
        void Execute();
        void Undo();
    }

    // Undo / Redo: iki yığın. Yeni komut gelince redo yığını temizlenir (yeni dal başladı).
    // Oyunda: kanyonda ray döşerken Ctrl+Z / Ctrl+Y.
    public sealed class GeriAlGecmisi
    {
        readonly DiziYigin<IKomut> _undo;
        readonly DiziYigin<IKomut> _redo;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public GeriAlGecmisi(int capacity = 64)
        {
            _undo = new DiziYigin<IKomut>(capacity);
            _redo = new DiziYigin<IKomut>(capacity);
        }

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        // O(1) amortize
        public void Do(IKomut cmd)
        {
            cmd.Execute();
            _undo.Push(cmd);
            _redo.Clear(); // yeni bir dal başladı
        }

        // O(1)
        public bool Undo()
        {
            // Son yapılan komutu al, tersini uygula ve yinele yığınına koy
            if (!_undo.TryPop(out var c)) return false;
            c.Undo();
            _redo.Push(c);
            return true;
        }

        // O(1)
        public bool Redo()
        {
            // Son geri alınan komutu tekrar uygula
            if (!_redo.TryPop(out var c)) return false;
            c.Execute();
            _undo.Push(c);
            return true;
        }

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
        }
    }
}
