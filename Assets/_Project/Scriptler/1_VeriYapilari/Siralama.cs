// ====================================================================================================
// NE YAPAR     : Oyundaki bütün sıralama algoritmaları.
// ALGORİTMA    : Insertion Sort, Merge Sort (dizi ve bağlı liste), hibrit Quick Sort, Heap Sort, Top-K.
// NASIL ÇALIŞIR: Karşılaştırma kuralı dışarıdan struct olarak verilir; aynı algoritma mal, vagon ya da kervan sıralayabilir.
// NEREDE KULLANILIR: Ambar (Insertion), pazar tablosu (Merge), vagon dizme (liste Merge), otomatik yükleme ve kervan sıralaması (Quick), en kârlı 5 rota (Top-K).
// ====================================================================================================
using System;
using System.Collections.Generic;

namespace IronCaravan.Collections
{
    // Oyun kodunda List.Sort / Array.Sort / OrderBy yasak: her iş için doğru algoritma burada.
    // TComparer generic struct olursa karşılaştırma çağrısı inline olur, boxing ve GC olmaz.
    public static class Siralama
    {
        const int InsertionThreshold = 16;

        // ---------- Insertion Sort ----------
        // Kararlı, yerinde. En kötü O(n^2), neredeyse sıralı veride O(n).
        // Oyunda: envantere tek tek mal eklerken.
        public static void InsertionSort<T, TComparer>(T[] a, int lo, int hi, TComparer cmp)
            where TComparer : IComparer<T>
        {
            // Soldaki parça hep sıralıdır; sıradaki elemanı (key) alıp o parçada yerine sokuyoruz
            for (int i = lo + 1; i <= hi; i++)
            {
                T key = a[i];
                int j = i - 1;
                // key'den büyük olanları birer sağa kaydır, boşalan yere key'i koy
                while (j >= lo && cmp.Compare(a[j], key) > 0)
                {
                    a[j + 1] = a[j];
                    j--;
                }
                a[j + 1] = key;
            }
        }

        // Dizinin tamamını sıralamak için kısa yol
        public static void InsertionSort<T, TComparer>(T[] a, int count, TComparer cmp)
            where TComparer : IComparer<T> => InsertionSort(a, 0, count - 1, cmp);

        // ---------- Merge Sort (dizi) ----------
        // Kararlı, O(n log n). buffer en az count uzunlukta olmalı (önceden ayrılır -> sıfır GC).
        // Oyunda: çok sütunlu pazar tablosu (önceki sütunun sırası korunur).
        public static void MergeSort<T, TComparer>(T[] a, int count, T[] buffer, TComparer cmp)
            where TComparer : IComparer<T>
        {
            if (buffer == null || buffer.Length < count) throw new ArgumentException("Buffer too small.", nameof(buffer));
            if (count > 1) MergeSortRange(a, 0, count - 1, buffer, cmp);
        }

        // lo ile hi arasını özyinelemeyle sıralar: böl, sırala, birleştir
        static void MergeSortRange<T, TComparer>(T[] a, int lo, int hi, T[] buf, TComparer cmp)
            where TComparer : IComparer<T>
        {
            if (hi - lo < InsertionThreshold) { InsertionSort(a, lo, hi, cmp); return; } // küçük parçada insertion daha hızlı, o da kararlı
            // BÖL: ortadan ikiye ayır, iki yarıyı kendi içinde sırala
            int mid = (lo + hi) / 2;
            MergeSortRange(a, lo, mid, buf, cmp);
            MergeSortRange(a, mid + 1, hi, buf, cmp);
            if (cmp.Compare(a[mid], a[mid + 1]) <= 0) return; // zaten sıralı

            // BİRLEŞTİR: iki sıralı yarıyı baştan karşılaştırıp küçük olanı yaz
            Array.Copy(a, lo, buf, lo, hi - lo + 1);
            int i = lo, j = mid + 1, k = lo;
            while (i <= mid && j <= hi)
            {
                if (cmp.Compare(buf[j], buf[i]) < 0)
                {
                    a[k] = buf[j]; // sağdaki daha küçük
                    j++;
                }
                else
                {
                    a[k] = buf[i]; // soldaki küçük ya da eşit: eşitte soldaki önce, bu yüzden KARARLI
                    i++;
                }
                k++;
            }
            // Bir taraf bitti: öbür tarafta kalanları olduğu gibi yaz
            while (i <= mid) { a[k] = buf[i]; i++; k++; }
            while (j <= hi) { a[k] = buf[j]; j++; k++; }
        }

        // ---------- Hibrit Quick Sort ----------
        // Yerinde, ortalama O(n log n). Ortanca-üçlü pivot, küçük parçada insertion,
        // derinlik sınırı aşılırsa heap sort (en kötü durum O(n log n) garantisi). Kararsız.
        // Oyunda: 10.000+ satırlık sıralama tablosu.
        public static void QuickSort<T, TComparer>(T[] a, int count, TComparer cmp)
            where TComparer : IComparer<T>
        {
            if (count < 2) return;
            int depthLimit = 2 * Log2(count);
            QuickSortRange(a, 0, count - 1, depthLimit, cmp);
        }

        // lo ile hi arasını sıralar; depth, Heap Sort'a geçmeden önce kalan derinlik hakkı
        static void QuickSortRange<T, TComparer>(T[] a, int lo, int hi, int depth, TComparer cmp)
            where TComparer : IComparer<T>
        {
            while (hi - lo >= InsertionThreshold)
            {
                // Pivotlar kötü denk gelip çok derine inildiyse Heap Sort'a geç: en kötü durum O(n²) olmasın
                if (depth == 0) { HeapSortRange(a, lo, hi, cmp); return; }
                depth--;
                // Pivotun kesin yerini bul: solunda küçükler, sağında büyükler kalır
                int p = Partition(a, lo, hi, cmp);
                // Küçük tarafı özyineleme, büyük tarafı döngü: yığın derinliği O(log n)
                if (p - lo < hi - p) { QuickSortRange(a, lo, p - 1, depth, cmp); lo = p + 1; }
                else { QuickSortRange(a, p + 1, hi, depth, cmp); hi = p - 1; }
            }
            InsertionSort(a, lo, hi, cmp);
        }

        // Diziyi pivota göre ikiye ayırır ve pivotun son yerini döndürür
        static int Partition<T, TComparer>(T[] a, int lo, int hi, TComparer cmp)
            where TComparer : IComparer<T>
        {
            int mid = (lo + hi) / 2;
            // Pivot seçimi: baş, orta ve son elemanın ortancası (sıralı veride kötü pivot seçmemek için)
            if (cmp.Compare(a[mid], a[lo]) < 0) Swap(a, mid, lo);
            if (cmp.Compare(a[hi], a[lo]) < 0) Swap(a, hi, lo);
            if (cmp.Compare(a[hi], a[mid]) < 0) Swap(a, hi, mid);
            Swap(a, mid, hi - 1); // pivot hi-1'e
            T pivot = a[hi - 1];

            int i = lo, j = hi - 1;
            while (true)
            {
                // Soldan pivottan büyüğü, sağdan pivottan küçüğü bul ve yerlerini değiştir
                i++;
                while (cmp.Compare(a[i], pivot) < 0) i++;
                j--;
                while (cmp.Compare(a[j], pivot) > 0) j--;
                if (i >= j) break;
                Swap(a, i, j);
            }
            Swap(a, i, hi - 1);
            return i;
        }

        // ---------- Heap Sort ----------
        // Yerinde, her durumda O(n log n). Quick Sort'un güvenlik ağı.
        public static void HeapSort<T, TComparer>(T[] a, int count, TComparer cmp)
            where TComparer : IComparer<T>
        {
            if (count > 1) HeapSortRange(a, 0, count - 1, cmp);
        }

        // lo ile hi arasını heap ile sıralar
        static void HeapSortRange<T, TComparer>(T[] a, int lo, int hi, TComparer cmp)
            where TComparer : IComparer<T>
        {
            int n = hi - lo + 1;
            // 1. adım: diziyi max-heap yap, en büyük eleman kökte olsun
            for (int i = n / 2 - 1; i >= 0; i--) SiftDownMax(a, lo, i, n, cmp);
            for (int end = n - 1; end > 0; end--)
            {
                // 2. adım: kökteki en büyüğü sona at, kalanları yeniden heap yap
                Swap(a, lo, lo + end);
                SiftDownMax(a, lo, 0, end, cmp);
            }
        }

        // Max-heap düzeltme: büyük olan çocuk yukarı çıkar
        static void SiftDownMax<T, TComparer>(T[] a, int offset, int i, int n, TComparer cmp)
            where TComparer : IComparer<T>
        {
            while (true)
            {
                int left = 2 * i + 1;
                int right = 2 * i + 2;
                int max = i;
                if (left < n && cmp.Compare(a[offset + left], a[offset + max]) > 0) max = left;
                if (right < n && cmp.Compare(a[offset + right], a[offset + max]) > 0) max = right;
                if (max == i) return;
                Swap(a, offset + i, offset + max);
                i = max;
            }
        }

        // ---------- Top-K (heap tabanlı kısmi sıralama) ----------
        // En büyük k elemanı büyükten küçüğe result'a yazar. O(n log k), hepsini sıralamaya gerek yok.
        // Oyunda: en kârlı 5 rota. Döndürdüğü değer: yazılan eleman sayısı (min(k, count)).
        public static int TopK<T, TComparer>(T[] source, int count, int k, T[] result, TComparer cmp)
            where TComparer : IComparer<T>
        {
            if (k > result.Length) throw new ArgumentException("Result too small.", nameof(result));
            int size = 0;
            for (int i = 0; i < count; i++)
            {
                if (size < k)
                {
                    // result[0..size) bir min-heap: kökte şimdiye kadarki en küçük "en iyi"
                    result[size] = source[i];
                    int c = size++;
                    while (c > 0)
                    {
                        int p = (c - 1) / 2;
                        if (cmp.Compare(result[c], result[p]) >= 0) break;
                        Swap(result, c, p);
                        c = p;
                    }
                }
                // Yeni eleman, seçilenlerin en kötüsünden (kökten) iyiyse onun yerine geçer
                else if (k > 0 && cmp.Compare(source[i], result[0]) > 0)
                {
                    result[0] = source[i];
                    SiftDownMin(result, 0, size, cmp);
                }
            }
            // Min-heap'i sırayla boşalt: en küçük sona gider -> büyükten küçüğe dizilmiş olur
            for (int end = size - 1; end > 0; end--)
            {
                Swap(result, 0, end);
                SiftDownMin(result, 0, end, cmp);
            }
            return size;
        }

        // Min-heap düzeltme: küçük olan çocuk yukarı çıkar
        static void SiftDownMin<T, TComparer>(T[] a, int i, int n, TComparer cmp)
            where TComparer : IComparer<T>
        {
            while (true)
            {
                int left = 2 * i + 1;
                int right = 2 * i + 2;
                int min = i;
                if (left < n && cmp.Compare(a[left], a[min]) < 0) min = left;
                if (right < n && cmp.Compare(a[right], a[min]) < 0) min = right;
                if (min == i) return;
                Swap(a, i, min);
                i = min;
            }
        }

        // ---------- Merge Sort (bağlı liste) ----------
        // Kopyalama yok: düğümleri yeniden bağlar. Kararlı, O(n log n), ek bellek O(1) (özyinelemesiz, aşağıdan yukarı).
        // Oyunda: manevra sahası Auto-Arrange.
        public static void MergeSort<T, TComparer>(CiftBagliListe<T> list, TComparer cmp)
            where TComparer : IComparer<T>
        {
            if (list.Count < 2) return;
            ListeDugumu<T> head = list.Head;

            // Önce 1'erli, sonra 2'şerli, 4'erli... parçaları birleştir; her turda parça boyu iki katına çıkar
            for (int width = 1; width < list.Count; width *= 2)
            {
                ListeDugumu<T> rest = head, newHead = null, newTail = null;
                while (rest != null)
                {
                    ListeDugumu<T> left = rest;
                    ListeDugumu<T> right = Cut(left, width);
                    rest = Cut(right, width);

                    // İki parçayı Next üzerinden birleştir
                    while (left != null || right != null)
                    {
                        // Sağ bittiyse ya da soldaki küçük/eşitse soldakini seç
                        bool takeLeft = right == null || (left != null && cmp.Compare(left.Value, right.Value) <= 0);
                        ListeDugumu<T> pick = takeLeft ? left : right;
                        if (takeLeft) left = left.Next;
                        else right = right.Next;

                        // Seçileni yeni listenin sonuna bağla
                        if (newTail == null) newHead = pick;
                        else newTail.Next = pick;
                        newTail = pick;
                    }
                }
                newTail.Next = null;
                head = newHead;
            }

            // Prev bağlarını tek geçişte düzelt
            ListeDugumu<T> prev = null, n2 = head;
            while (n2 != null)
            {
                n2.Prev = prev;
                prev = n2;
                n2 = n2.Next;
            }
            list.SetEnds(head, prev);
        }

        // node'dan itibaren n düğüm bırakır, kalanın başını döndürür
        static ListeDugumu<T> Cut<T>(ListeDugumu<T> node, int n)
        {
            for (int i = 1; node != null && i < n; i++) node = node.Next;
            if (node == null) return null;
            var rest = node.Next;
            node.Next = null;
            return rest;
        }

        // Dizideki iki elemanın yerini değiştirir
        static void Swap<T>(T[] a, int i, int j)
        {
            T temp = a[i];
            a[i] = a[j];
            a[j] = temp;
        }

        // n kaç kez ikiye bölünebilir? (log2)
        static int Log2(int n)
        {
            int times = 0;
            while (n > 1)
            {
                n /= 2;
                times++;
            }
            return times;
        }
    }
}
