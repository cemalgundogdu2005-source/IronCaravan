// ====================================================================================================
// NE YAPAR     : Çift yönlü bağlı liste: her düğüm öncekini (Prev) ve sonrakini (Next) bilir.
// ALGORİTMA    : Ekleme ve çıkarma O(1); Reverse O(n); SplitAfter ve Concat O(k).
// NASIL ÇALIŞIR: Eleman eklerken ya da çıkarırken sadece komşu düğümlerin bağları değişir, dizideki gibi kaydırma olmaz.
// NEREDE KULLANILIR: Trenin kendisi (VagonZinciri): vagon ekleme, kopma, yeniden bağlanma, ters çevirme.
// ====================================================================================================
using System;

namespace IronCaravan.Collections
{
    public sealed class ListeDugumu<T>
    {
        // Alan (property değil): struct değerler yerinde değişebilsin -> n.Value.Distance = ...
        public T Value;
        public ListeDugumu<T> Prev { get; internal set; }
        public ListeDugumu<T> Next { get; internal set; }
        public CiftBagliListe<T> List { get; internal set; }

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        internal ListeDugumu(T value) { Value = value; }
    }

    // Çift yönlü bağlı liste. Düğüm elimizdeyse ortaya ekleme/çıkarma O(1) (dizide O(n) kaydırma olurdu).
    // Oyunda: vagon zinciri. Kopma = SplitAfter, yeniden bağlanma = Concat, döner platform = Reverse.
    public sealed class CiftBagliListe<T>
    {
        public ListeDugumu<T> Head { get; private set; }
        public ListeDugumu<T> Tail { get; private set; }
        public int Count { get; private set; }

        // O(1)
        public ListeDugumu<T> AddFirst(T value)
        {
            var n = new ListeDugumu<T>(value) { List = this };
            if (Head == null)
            {
                // Liste boştu: tek eleman hem baş hem son
                Head = n;
                Tail = n;
            }
            else
            {
                // Yeni eleman eski başın önüne bağlanır ve yeni baş olur
                n.Next = Head;
                Head.Prev = n;
                Head = n;
            }
            Count++;
            return n;
        }

        // O(1)
        public ListeDugumu<T> AddLast(T value)
        {
            var n = new ListeDugumu<T>(value) { List = this };
            if (Tail == null)
            {
                // Liste boştu: tek eleman hem baş hem son
                Head = n;
                Tail = n;
            }
            else
            {
                // Yeni eleman eski sonun arkasına bağlanır ve yeni son olur
                n.Prev = Tail;
                Tail.Next = n;
                Tail = n;
            }
            Count++;
            return n;
        }

        // O(1)
        public ListeDugumu<T> InsertAfter(ListeDugumu<T> node, T value)
        {
            Own(node);
            if (node == Tail) return AddLast(value);
            var n = new ListeDugumu<T>(value) { List = this, Prev = node, Next = node.Next };
            // Araya girme: sadece iki komşunun bağı değişir, bu yüzden O(1)
            node.Next.Prev = n;
            node.Next = n;
            Count++;
            return n;
        }

        // O(1)
        public ListeDugumu<T> InsertBefore(ListeDugumu<T> node, T value)
        {
            Own(node);
            if (node == Head) return AddFirst(value);
            return InsertAfter(node.Prev, value);
        }

        // O(1)
        public void Remove(ListeDugumu<T> node)
        {
            Own(node);
            // Çıkarma: önceki ve sonraki birbirine bağlanır, aradaki düşer
            if (node.Prev != null) node.Prev.Next = node.Next; else Head = node.Next;
            if (node.Next != null) node.Next.Prev = node.Prev; else Tail = node.Prev;
            node.Prev = node.Next = null;
            node.List = null;
            Count--;
        }

        // node'dan SONRAKİ her şeyi yeni listeye taşır. Bağlantı O(1), sahiplik güncellemesi O(k).
        public CiftBagliListe<T> SplitAfter(ListeDugumu<T> node)
        {
            Own(node);
            var tailPart = new CiftBagliListe<T>();
            if (node.Next == null) return tailPart;

            // Kopma: node'un arkası yeni bir liste olur
            tailPart.Head = node.Next;
            tailPart.Tail = Tail;
            tailPart.Head.Prev = null;
            node.Next = null;
            Tail = node;

            int moved = 0;
            for (var n = tailPart.Head; n != null; n = n.Next) { n.List = tailPart; moved++; }
            tailPart.Count = moved;
            Count -= moved;
            return tailPart;
        }

        // other'ı bu listenin sonuna ekler, other boşalır. Bağlantı O(1), sahiplik O(k).
        public void Concat(CiftBagliListe<T> other)
        {
            if (other == null || other == this || other.Count == 0) return;
            for (var n = other.Head; n != null; n = n.Next) n.List = this;

            if (Tail == null) { Head = other.Head; Tail = other.Tail; }
            else
            {
                // Bağlanma: bizim sonumuz ile diğer listenin başı birbirine bağlanır
                Tail.Next = other.Head;
                other.Head.Prev = Tail;
                Tail = other.Tail;
            }
            Count += other.Count;
            other.Head = other.Tail = null;
            other.Count = 0;
        }

        // O(n): her düğümün Prev/Next'i yer değiştirir
        public void Reverse()
        {
            var n = Head;
            while (n != null)
            {
                var next = n.Next;
                // Ters çevirme: her düğümün ileri ve geri bağını yer değiştir
                n.Next = n.Prev;
                n.Prev = next;
                n = next;
            }
            var oldHead = Head;
            Head = Tail;
            Tail = oldHead;
        }

        // O(n)
        public ListeDugumu<T> NodeAt(int index)
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            var n = Head;
            for (int i = 0; i < index; i++) n = n.Next;
            return n;
        }

        // Bütün elemanları siler, baştan kullanılabilir hâle getirir
        public void Clear()
        {
            var n = Head;
            while (n != null)
            {
                var next = n.Next;
                n.Prev = n.Next = null;
                n.List = null;
                n = next;
            }
            Head = Tail = null;
            Count = 0;
        }

        // Siralama.MergeSort(list) düğümleri yeniden bağladıktan sonra çağırır
        internal void SetEnds(ListeDugumu<T> head, ListeDugumu<T> tail) { Head = head; Tail = tail; }

        // Düğüm gerçekten bu listeye mi ait? Değilse hata ver
        void Own(ListeDugumu<T> node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (node.List != this) throw new InvalidOperationException("Node belongs to another list.");
        }
    }
}
