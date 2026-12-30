// ====================================================================================================
// NE YAPAR     : Tek parça gelen tren modellerinden tekerlekleri ayırır ki dönebilsinler.
// ALGORİTMA    : Birleşim-bul (union-find) ile birbirine bağlı üçgenleri parçalara ayırma.
// NASIL ÇALIŞIR: Yuvarlak ve yere yakın parçalar janttır. Jantın dairesi içindeki parçalar o dingile, kalanı gövdeye gider.
// NEREDE KULLANILIR: Unity menüsü: Iron Caravan, MeshyIceAktar.
// ====================================================================================================
using System.Collections.Generic;
using IronCaravan.Train;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronCaravan.EditorTools
{
    public static class TekerlekAyirici
    {
        const string PrefabRoot = "Assets/_Project/Prefabs";
        const string ModelRoot = "Assets/_Project/Art/Models";

        // ad, itme kolu var mı (kolun yeri lokomotif modelinden ölçüldü; model ters geldiği için önü -Z)
        static readonly (string name, bool rod)[] Models =
        {
            ("lokomotif", true), ("vagon_yuk", false), ("vagon_yolcu_v2", false), ("vagon_zirhli", false),
        };

        // Bir modelin köşeleri, prefab kökünün uzayında
        sealed class Veri
        {
            public Vector3[] V, N;
            public Vector4[] T;
            public Vector2[] Uv;
            public int[] Tri;
        }

        // Bütün tren modellerinin tekerleklerini ayırır
        [MenuItem("Iron Caravan/Tekerlekleri Ayır")]
        public static void Ayir()
        {
            foreach (var m in Models) Ayir(m.name, m.rod);
            AssetDatabase.SaveAssets();
        }

        // Tek bir prefab: gövde + dingiller + (varsa) itme kolu
        static void Ayir(string name, bool hasRod)
        {
            string path = $"{PrefabRoot}/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<TekerlekDonusu>() != null) return; // zaten ayrılmış
                var filter = root.GetComponentInChildren<MeshFilter>();
                var material = filter.GetComponent<MeshRenderer>().sharedMaterial;
                var data = Read(filter.sharedMesh, root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix);

                int[] part = Parts(data);
                var bounds = PartBounds(data, part);
                var axles = FindAxles(bounds);
                if (axles.Count == 0) { Debug.LogWarning("[IronCaravan] Tekerlek bulunamadı: " + name); return; }

                // Her parça nereye gidecek? 0..n-1 dingil, n kol, n+1 gövde
                int rodId = axles.Count, bodyId = axles.Count + 1;
                var owner = new Dictionary<int, int>();
                foreach (var p in bounds) owner[p.Key] = Owner(p.Value, axles, hasRod, rodId, bodyId);

                string meshPath = $"{ModelRoot}/{name}/{name}_parcalar.asset";
                AssetDatabase.DeleteAsset(meshPath);
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

                var body = Extract(data, part, owner, bodyId, Vector3.zero, 1f, "Govde");
                AssetDatabase.CreateAsset(body, meshPath);
                Child(root.transform, body, material, Vector3.zero);

                var result = new TekerlekDonusu.Dingil[axles.Count];
                for (int i = 0; i < axles.Count; i++)
                {
                    var mesh = Extract(data, part, owner, i, axles[i].center, axles[i].extents.y / axles[i].extents.z, "Dingil_" + i);
                    AssetDatabase.AddObjectToAsset(mesh, meshPath);
                    result[i] = new TekerlekDonusu.Dingil { parca = Child(root.transform, mesh, material, axles[i].center), yaricap = axles[i].extents.y };
                }

                Transform rod = null;
                int rodAxle = 0;
                Vector3 pin = new Vector3(0f, 0.34f, -0.115f), end = new Vector3(0f, 0.35f, -1.45f);
                if (hasRod)
                {
                    var mesh = Extract(data, part, owner, rodId, pin, 1f, "ItmeKolu");
                    AssetDatabase.AddObjectToAsset(mesh, meshPath);
                    rod = Child(root.transform, mesh, material, pin);
                    // Pime en yakın dingil kolu taşır
                    for (int i = 1; i < axles.Count; i++)
                        if (Mathf.Abs(axles[i].center.z - pin.z) < Mathf.Abs(axles[rodAxle].center.z - pin.z)) rodAxle = i;
                }

                root.AddComponent<TekerlekDonusu>().Bagla(result, rod, rodAxle, pin, end);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[IronCaravan] {name}: {axles.Count} dingil ayrıldı{(rod != null ? ", itme kolu var" : "")}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Jant: en ve boyu eşit, yere yakın, ince parça. Sağ ve sol jant aynı dingilde birleşir.
        static List<Bounds> FindAxles(Dictionary<int, Bounds> bounds)
        {
            var axles = new List<Bounds>();
            foreach (var b in bounds.Values)
            {
                Vector3 s = b.size;
                bool round = s.y > 0.6f && Mathf.Abs(s.y - s.z) < s.y * 0.22f;
                if (!round || b.min.y > 0.1f || s.x > 0.35f || s.x < 0.07f) continue;
                int same = axles.FindIndex(a => Mathf.Abs(a.center.z - b.center.z) < 0.2f);
                if (same < 0) { axles.Add(b); continue; }
                var both = axles[same];
                Vector3 center = (both.center + b.center) * 0.5f;
                Vector3 size = Vector3.Max(both.size, b.size);
                size.x = 2f * Mathf.Max(Mathf.Abs(both.center.x), Mathf.Abs(b.center.x)) + size.x;
                center.x = 0f;
                axles[same] = new Bounds(center, size);
            }
            return axles;
        }

        // Parça bir jantın dairesi içindeyse o dingile aittir
        static int Owner(Bounds p, List<Bounds> axles, bool hasRod, int rodId, int bodyId)
        {
            for (int i = 0; i < axles.Count; i++)
            {
                var a = axles[i];
                float ry = a.extents.y * 1.04f, rz = a.extents.z * 1.04f;
                float dy = p.center.y - a.center.y, dz = p.center.z - a.center.z;
                float reachY = Mathf.Abs(dy) + p.extents.y, reachZ = Mathf.Abs(dz) + p.extents.z;
                if (reachY > ry || reachZ > rz) continue;

                float outer = a.extents.x + 0.03f, inner = a.extents.x - 0.28f;
                float near = p.center.x >= 0f ? p.min.x : -p.max.x, far = p.center.x >= 0f ? p.max.x : -p.min.x;
                bool inRim = near > inner && far < outer;                          // jant ve teller
                bool onAxis = dy * dy + dz * dz < 0.0225f * a.extents.y * a.extents.y * 4f; // dingil ve göbek
                if (inRim || onAxis) return i;
            }
            if (hasRod)
            {
                float front = -p.center.z, side = Mathf.Max(Mathf.Abs(p.min.x), Mathf.Abs(p.max.x));
                bool rod = side > 0.5f && p.min.y > 0.2f && p.max.y < 0.55f && front - p.extents.z > 0.04f && front + p.extents.z < 1.7f;
                if (rod) return rodId;
            }
            return bodyId;
        }

        // Mesh verisini okur ve prefab kökünün uzayına taşır
        static Veri Read(Mesh mesh, Matrix4x4 m)
        {
            using var array = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var src = array[0];
            int n = src.vertexCount;
            using var v = new NativeArray<Vector3>(n, Allocator.Temp);
            using var nor = new NativeArray<Vector3>(n, Allocator.Temp);
            using var tan = new NativeArray<Vector4>(n, Allocator.Temp);
            using var uv = new NativeArray<Vector2>(n, Allocator.Temp);
            using var tri = new NativeArray<int>(src.GetSubMesh(0).indexCount, Allocator.Temp);
            src.GetVertices(v);
            src.GetNormals(nor);
            src.GetTangents(tan);
            src.GetUVs(0, uv);
            src.GetIndices(tri, 0);
            var d = new Veri { V = v.ToArray(), N = nor.ToArray(), T = tan.ToArray(), Uv = uv.ToArray(), Tri = tri.ToArray() };
            for (int i = 0; i < n; i++)
            {
                d.V[i] = m.MultiplyPoint3x4(d.V[i]);
                d.N[i] = m.MultiplyVector(d.N[i]).normalized;
                Vector3 t = m.MultiplyVector(d.T[i]).normalized;
                d.T[i] = new Vector4(t.x, t.y, t.z, d.T[i].w);
            }
            return d;
        }

        // BİRLEŞİM-BUL: aynı yerdeki köşeler ve aynı üçgenin köşeleri tek kümede toplanır
        static int[] Parts(Veri d)
        {
            var parent = new int[d.V.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int a)
            {
                while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; }
                return a;
            }

            var seen = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < d.V.Length; i++)
            {
                var key = Vector3Int.RoundToInt(d.V[i] * 3000f); // 0,3 mm
                if (seen.TryGetValue(key, out int other)) parent[Find(i)] = Find(other);
                else seen[key] = i;
            }
            for (int i = 0; i < d.Tri.Length; i += 3)
            {
                parent[Find(d.Tri[i])] = Find(d.Tri[i + 1]);
                parent[Find(d.Tri[i + 1])] = Find(d.Tri[i + 2]);
            }
            for (int i = 0; i < parent.Length; i++) parent[i] = Find(i);
            return parent;
        }

        // Her parçanın kapladığı kutu
        static Dictionary<int, Bounds> PartBounds(Veri d, int[] part)
        {
            var result = new Dictionary<int, Bounds>();
            for (int i = 0; i < part.Length; i++)
            {
                if (!result.TryGetValue(part[i], out var b)) b = new Bounds(d.V[i], Vector3.zero);
                b.Encapsulate(d.V[i]);
                result[part[i]] = b;
            }
            return result;
        }

        // Seçilen sahibin üçgenlerinden, merkezi pivot'ta olan yeni mesh yapar
        // squeezeZ: Meshy tekerlekleri hafif oval; dönünce yalpalamasın diye tam daireye getirilir
        static Mesh Extract(Veri d, int[] part, Dictionary<int, int> owner, int id, Vector3 pivot, float squeezeZ, string name)
        {
            var map = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<Vector4>(); var uv = new List<Vector2>();
            var tri = new List<int>();
            foreach (int index in d.Tri)
            {
                if (owner[part[index]] != id) continue;
                if (!map.TryGetValue(index, out int k))
                {
                    map[index] = k = v.Count;
                    Vector3 local = d.V[index] - pivot;
                    local.z *= squeezeZ;
                    v.Add(local); n.Add(d.N[index]); t.Add(d.T[index]); uv.Add(d.Uv[index]);
                }
                tri.Add(k);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTangents(t);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Mesh'i gösteren alt nesneyi oluşturur
        static Transform Child(Transform root, Mesh mesh, Material material, Vector3 position)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go.transform;
        }
    }
}
