// ====================================================================================================
// NE YAPAR     : Rayların ve traverslerin 3D şeklini koddan üretir.
// ALGORİTMA    : Mesh üretimi, O(ray uzunluğu).
// NASIL ÇALIŞIR: Ray boyunca ilerleyip köşe ve üçgenleri tek bir mesh'e yazar.
// NEREDE KULLANILIR: Sahnedeki Track nesnesi.
// ====================================================================================================
using UnityEngine;
using UnityEngine.Rendering;

namespace IronCaravan.Track
{
    // Ray görselini tek mesh olarak üretir: iki ray + traversler. Tek draw call.
    // Meshy'den ray modeli gelirse bu bileşen kapatılıp modeller dizilebilir.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class RayMeshUretici : MonoBehaviour
    {
        [SerializeField] RayYolu path;
        [SerializeField, Min(0.5f)] float gauge = 1.435f;      // ray açıklığı (standart hat)
        [SerializeField, Min(0.02f)] float railWidth = 0.12f;
        [SerializeField, Min(0.02f)] float railHeight = 0.15f;
        [SerializeField, Min(0.2f)] float sleeperSpacing = 0.7f;
        [SerializeField] Vector3 sleeperSize = new Vector3(2.4f, 0.12f, 0.25f);
        [SerializeField, Min(0.1f)] float railStep = 0.5f;

        // Unity, ilk kareden hemen önce bir kez çağırır
        void Start() => Build();

        // İki rayı ve traversleri tek mesh olarak oluşturur
        [ContextMenu("Build")]
        public void Build()
        {
            if (path == null) path = GetComponent<RayYolu>();
            path.Bake();
            float length = path.Length;
            if (length <= 0f) return;

            int railSteps = Mathf.CeilToInt(length / railStep);
            int sleepers = Mathf.FloorToInt(length / sleeperSpacing);
            // Her ray: adım başı 4 köşe; her travers: 8 köşe
            int vCount = 2 * (railSteps + 1) * 4 + sleepers * 8;
            int iCount = 2 * railSteps * 18 + sleepers * 36;

            var verts = new Vector3[vCount];
            var tris = new int[iCount];
            int v = 0, t = 0;
            Matrix4x4 toLocal = transform.worldToLocalMatrix;

            for (int side = -1; side <= 1; side += 2)
            {
                int start = v;
                for (int i = 0; i <= railSteps; i++)
                {
                    Frame(Mathf.Min(i * railStep, length), toLocal, out var p, out var right);
                    Vector3 c = p + right * (side * gauge * 0.5f) + Vector3.up * sleeperSize.y;
                    Vector3 hw = right * (railWidth * 0.5f);
                    verts[v++] = c - hw;
                    verts[v++] = c - hw + Vector3.up * railHeight;
                    verts[v++] = c + hw + Vector3.up * railHeight;
                    verts[v++] = c + hw;
                }
                for (int i = 0; i < railSteps; i++)
                {
                    int a = start + i * 4, b = a + 4;
                    // sol yüz, üst yüz, sağ yüz
                    Quad(tris, ref t, a + 0, b + 0, b + 1, a + 1);
                    Quad(tris, ref t, a + 1, b + 1, b + 2, a + 2);
                    Quad(tris, ref t, a + 2, b + 2, b + 3, a + 3);
                }
            }

            for (int s = 0; s < sleepers; s++)
            {
                Frame((s + 0.5f) * sleeperSpacing, toLocal, out var p, out var right);
                Vector3 fwd = Vector3.Cross(right, Vector3.up);
                Vector3 hx = right * (sleeperSize.x * 0.5f), hz = fwd * (sleeperSize.z * 0.5f), h = Vector3.up * sleeperSize.y;
                int a = v;
                verts[v++] = p - hx - hz; verts[v++] = p + hx - hz; verts[v++] = p + hx + hz; verts[v++] = p - hx + hz;
                verts[v++] = p - hx - hz + h; verts[v++] = p + hx - hz + h; verts[v++] = p + hx + hz + h; verts[v++] = p - hx + hz + h;
                Quad(tris, ref t, a + 4, a + 7, a + 6, a + 5); // üst
                Quad(tris, ref t, a + 0, a + 4, a + 5, a + 1); // ön
                Quad(tris, ref t, a + 2, a + 6, a + 7, a + 3); // arka
                Quad(tris, ref t, a + 3, a + 7, a + 4, a + 0); // sol
                Quad(tris, ref t, a + 1, a + 5, a + 6, a + 2); // sağ
                Quad(tris, ref t, a + 0, a + 1, a + 2, a + 3); // alt
            }

            var mesh = new Mesh { name = "TrackMesh", indexFormat = vCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        // Raydaki bir mesafenin konumunu ve sağ yönünü verir
        void Frame(float d, Matrix4x4 toLocal, out Vector3 localPos, out Vector3 localRight)
        {
            path.Evaluate(d, out var pos, out var fwd);
            localPos = toLocal.MultiplyPoint3x4(pos);
            Vector3 f = toLocal.MultiplyVector(fwd);
            f.y = 0f;
            localRight = Vector3.Cross(Vector3.up, f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward);
        }

        // Dört köşeden iki üçgen yazar
        static void Quad(int[] tris, ref int t, int a, int b, int c, int d)
        {
            tris[t++] = a; tris[t++] = b; tris[t++] = c;
            tris[t++] = a; tris[t++] = c; tris[t++] = d;
        }
    }
}
