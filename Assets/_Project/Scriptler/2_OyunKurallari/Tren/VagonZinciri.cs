// ====================================================================================================
// NE YAPAR     : Tren: başta lokomotif, arkasında vagonlar.
// ALGORİTMA    : Çift yönlü bağlı liste + liste Merge Sort.
// NASIL ÇALIŞIR: Her vagon Prev bağıyla önündekinin konumuna bakar ve arkasında durur. Kopma SplitAfter, bağlanma Concat, ters çevirme Reverse.
// NEREDE KULLANILIR: TrenKontrol, TrenGorunumu, Atölye ekranı.
// ====================================================================================================
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // Zincirdeki bir aracın çalışma anı durumu. Düz struct: ScriptableObject'e yazmıyoruz.
    public struct VagonDurumu
    {
        public int Id;          // görsel eşleşme için (TrenGorunumu dizisinde indeks)
        public int Definition;  // hangi tanımdan geldiği (vagon tanım dizisinde indeks)
        public float Distance;  // ray boyunca merkez konumu, m
        public float Length;    // m
        public float Mass;      // ton
        public float Load;      // taşınan yük, ton
    }

    // Tren = çift yönlü bağlı liste. Head her zaman lokomotif.
    // Kopma = SplitAfter, yeniden bağlanma = Concat, ortaya vagon = InsertAfter.
    public sealed class VagonZinciri
    {
        public readonly CiftBagliListe<VagonDurumu> Cars = new CiftBagliListe<VagonDurumu>();
        public float CouplingGap = 0.4f; // iki araç arasındaki boşluk, m

        public ListeDugumu<VagonDurumu> Locomotive => Cars.Head;
        public int WagonCount => Cars.Count == 0 ? 0 : Cars.Count - 1;

        // Kurucu: gerekli dizileri ve başlangıç değerlerini hazırlar
        public VagonZinciri(VagonDurumu locomotive) { Cars.AddFirst(locomotive); }

        // O(n). Ağır tren yavaş hızlanır, toplam kütle her adımda lazım.
        public float TotalMass
        {
            get
            {
                float m = 0f;
                for (var n = Cars.Head; n != null; n = n.Next) m += n.Value.Mass + n.Value.Load;
                return m;
            }
        }

        // O(1)
        public ListeDugumu<VagonDurumu> AddLast(VagonDurumu wagon)
        {
            var node = Cars.AddLast(wagon);
            Follow();
            return node;
        }

        // O(1): lokomotifin hemen arkasına (ör. zırhlı vagon)
        public ListeDugumu<VagonDurumu> InsertAfter(ListeDugumu<VagonDurumu> node, VagonDurumu wagon)
        {
            var added = Cars.InsertAfter(node, wagon);
            Follow();
            return added;
        }

        // node'dan sonraki her şey kopar. Lokomotif kopamaz. Kopan parçayı döndürür.
        public CiftBagliListe<VagonDurumu> DetachAfter(ListeDugumu<VagonDurumu> node) => Cars.SplitAfter(node);

        // Son vagonu kopar (haydut bağı kesti). Vagon yoksa null.
        public CiftBagliListe<VagonDurumu> DetachLast()
        {
            if (Cars.Count < 2) return null;
            return Cars.SplitAfter(Cars.Tail.Prev);
        }

        // Kopan parça trenin arkasına yeterince yaklaştıysa geri bağlar. O(k)
        public bool TryRecouple(CiftBagliListe<VagonDurumu> detached)
        {
            if (detached == null || detached.Count == 0) return false;
            if (GapTo(detached) > CouplingGap + 0.05f) return false;
            Cars.Concat(detached);
            Follow();
            return true;
        }

        // Trenin kuyruğu ile kopan parçanın başı arasındaki boşluk (m). Negatifse iç içe girmişler.
        public float GapTo(CiftBagliListe<VagonDurumu> detached)
        {
            var tail = Cars.Tail.Value;
            var head = detached.Head.Value;
            return (tail.Distance - tail.Length * 0.5f) - (head.Distance + head.Length * 0.5f);
        }

        // Her araç öndekini takip eder (Prev bağı). LateUpdate'te değil sim adımında çağrılır. O(n)
        public void Follow()
        {
            for (var n = Cars.Head.Next; n != null; n = n.Next)
            {
                // Öndeki aracın konumunu Prev bağından oku, boyları ve boşluğu düşerek arkasına yerleş
                var front = n.Prev.Value;
                n.Value.Distance = front.Distance - (front.Length + n.Value.Length) * 0.5f - CouplingGap;
            }
        }

        // Döner platform: lokomotif önde kalır, vagonların sırası ters döner. O(n)
        public void ReverseWagons()
        {
            if (Cars.Count < 3) return;
            var wagons = Cars.SplitAfter(Cars.Head);
            // Lokomotif ayrıldı; vagonların sırasını ters çevir, sonra yeniden bağla
            wagons.Reverse();
            Cars.Concat(wagons);
            Follow();
        }

        // Manevra sahası (Auto-Arrange): vagonları düğüm kopyalamadan, bağlantıları değiştirerek sıralar.
        // Bağlı listede Merge Sort, kararlı. O(n log n)
        public void SortWagons<TComparer>(TComparer comparer) where TComparer : System.Collections.Generic.IComparer<VagonDurumu>
        {
            if (Cars.Count < 3) return;
            var wagons = Cars.SplitAfter(Cars.Head);
            // Vagonları kopyalamadan, sadece bağlarını değiştirerek sırala
            Siralama.MergeSort(wagons, comparer);
            Cars.Concat(wagons);
            Follow();
        }

        // Geri sarma: son bağlanmayı geri al (Recoupled olayının tersi)
        public CiftBagliListe<VagonDurumu> SplitAtCount(int carCount)
        {
            if (carCount < 1 || carCount >= Cars.Count) return null;
            return Cars.SplitAfter(Cars.NodeAt(carCount - 1));
        }

        // Lokomotifi yerine koyar, vagonları arkasına dizer
        public void SetLocomotiveDistance(float distance)
        {
            Cars.Head.Value.Distance = distance;
            Follow();
        }
    }
}
