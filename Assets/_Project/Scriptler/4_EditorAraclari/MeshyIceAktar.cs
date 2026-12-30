// ====================================================================================================
// NE YAPAR     : İndirilen 3D modelleri prefab yapıp oyuna takar.
// ALGORİTMA    : Algoritma yok, editör aracı.
// NASIL ÇALIŞIR: Modeli ortalar, boyunu ayarlar, malzemesini kurar.
// NEREDE KULLANILIR: Unity menüsü: Iron Caravan.
// ====================================================================================================
using System.IO;
using IronCaravan.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronCaravan.EditorTools
{
    // Meshy modellerini oyuna bağlar. Menü: Iron Caravan > Meshy Modellerini Al.
    // 1) Araclar/meshy_cikti/<ad>/ -> Assets/_Project/Art/Models/<ad>/ (fbx + dokular)
    // 2) Her model için URP malzemesi ve prefab: model ortalanır, tabanı y=0, boyu hedef ölçüye getirilir,
    //    uzun ekseni +Z'ye çevrilir. Böylece asset'te scale = 1, rotation = 0 kalır.
    // 3) Prefab'lar ilgili ScriptableObject'lerin Model.prefab alanına takılır.
    public static class MeshyIceAktar
    {
        const string Source = "Araclar/meshy_cikti";
        const string ModelRoot = "Assets/_Project/Art/Models";
        const string PrefabRoot = "Assets/_Project/Prefabs";
        const string Data = "Assets/_Project/Data";

        enum Fit { Length, Height, MaxSize }

        // ad, ölçü türü, hedef (m), uzun eksen Z'ye çevrilsin mi
        static readonly (string name, Fit fit, float size, bool alignLength)[] Models =
        {
            ("lokomotif", Fit.Length, 6.2f, true),
            ("vagon_yuk", Fit.Length, 4.9f, true),
            ("vagon_yolcu_v2", Fit.Length, 5.9f, true), // ilk sürümün (vagon_yolcu) dokusu bozuktu
            ("vagon_zirhli", Fit.Length, 4.9f, true),
            ("istasyon", Fit.MaxSize, 9f, true),
            ("su_kulesi", Fit.Height, 6f, false),
            ("kaya", Fit.MaxSize, 3.2f, false),
            ("cali", Fit.MaxSize, 1.4f, false),
            ("haydut", Fit.Height, 1.8f, false),
            ("yolcu", Fit.Height, 1.7f, false),
        };

        // Bütün modelleri alır, prefab yapar, asset'lere takar
        [MenuItem("Iron Caravan/Meshy Modellerini Al")]
        public static void ImportAll()
        {
            Directory.CreateDirectory(ModelRoot);
            Directory.CreateDirectory(PrefabRoot);
            foreach (var m in Models) CopySource(m.name);
            AssetDatabase.Refresh();

            foreach (var m in Models)
            {
                var prefab = BuildPrefab(m.name, m.fit, m.size, m.alignLength);
                if (prefab == null) Debug.LogWarning($"[IronCaravan] Model yok, atlandı: {m.name}");
            }
            AssetDatabase.SaveAssets();
            TekerlekAyirici.Ayir();
            Assign();
            AssetDatabase.SaveAssets();
            Debug.Log("[IronCaravan] Meshy modelleri bağlandı.");
        }

        // Model dosyalarını projeye kopyalar
        static void CopySource(string name)
        {
            string from = Path.Combine(Source, name);
            if (!Directory.Exists(from)) return;
            string to = Path.Combine(ModelRoot, name);
            Directory.CreateDirectory(to);
            foreach (var file in Directory.GetFiles(from))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".fbx" && ext != ".png") continue;
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            }
        }

        // Karakterlerde görünen model koşu/bekleme animasyonlu FBX'tir (Meshy animasyon dosyası iskelet + gövde içerir)
        static string MainFbx(string name)
        {
            string dir = $"{ModelRoot}/{name}";
            foreach (var candidate in new[] { $"{dir}/{name}_kos.fbx", $"{dir}/{name}_bekle.fbx", $"{dir}/{name}.fbx" })
                if (File.Exists(candidate)) return candidate;
            return null;
        }

        // Modeli ortalar, boyunu ayarlar, prefab olarak kaydeder
        static GameObject BuildPrefab(string name, Fit fit, float size, bool alignLength)
        {
            string fbx = MainFbx(name);
            if (fbx == null) return null;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (source == null) return null;

            var root = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(root.transform, false);

            var material = Material(name);
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = material;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.On;
            }

            // Uzun ekseni Z'ye çevir (tren ray boyunca uzansın)
            var b = Bounds(model);
            if (alignLength && b.size.x > b.size.z * 1.1f) model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            b = Bounds(model);
            float current = fit == Fit.Length ? b.size.z : fit == Fit.Height ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            float scale = current > 1e-4f ? size / current : 1f;
            model.transform.localScale *= scale;

            b = Bounds(model);
            model.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);

            SetupAnimation(name, root);

            string path = $"{PrefabRoot}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // Klipler prefab KÖKÜNDEKİ ModelAnimasyonu'a yazılır: FBX örneğinin içindeki Animation'a yapılan
        // değişiklik prefab'a kaydolmuyordu (yolcular bu yüzden kıpırdamıyordu).
        static void SetupAnimation(string name, GameObject root)
        {
            if (root.GetComponentInChildren<Animation>() == null) return;
            string dir = $"{ModelRoot}/{name}";
            var animator = root.AddComponent<World.ModelAnimasyonu>();
            animator.SetClips(
                FirstClip($"{dir}/{name}_bekle.fbx"),
                FirstClip($"{dir}/{name}_yuru.fbx"),
                FirstClip($"{dir}/{name}_kos.fbx"),
                FirstClip($"{dir}/{name}_olum.fbx"));
        }

        // Dosyadaki gerçek animasyonu bulur
        static AnimationClip FirstClip(string fbx)
        {
            if (!File.Exists(fbx)) return null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (a is AnimationClip c && !c.name.StartsWith("__preview__")) return c; // __preview__ ham take'tir, T-pozu verir
            return null;
        }

        // Modelin malzemesini oluşturur
        static Material Material(string name)
        {
            string path = $"{ModelRoot}/{name}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(GraphicsSettings.defaultRenderPipeline.defaultMaterial);
                AssetDatabase.CreateAsset(mat, path);
            }
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ModelRoot}/{name}/{name}_Renk.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ModelRoot}/{name}/{name}_Normal.png");
            if (color != null) mat.SetTexture("_BaseMap", color);
            mat.SetColor("_BaseColor", Color.white);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Modelin en, boy ve yüksekliğini ölçer
        static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            // Deri giydirilmiş gövdede de doğru sınır için mesh sınırlarını dünya uzayına taşı
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // ---------- asset'lere takma ----------

        // Prefab'ları ilgili veri dosyalarına takar
        static void Assign()
        {
            SetModel<LokomotifTanimi>($"{Data}/Locomotive.asset", "model", "lokomotif", 180f); // Meshy modeli arkası önde geldi
            SetModel<VagonTanimi>($"{Data}/Wagon_Cargo.asset", "model", "vagon_yuk");
            SetModel<VagonTanimi>($"{Data}/Wagon_Passenger.asset", "model", "vagon_yolcu_v2");
            SetModel<VagonTanimi>($"{Data}/Wagon_Armored.asset", "model", "vagon_zirhli");
            foreach (var guid in AssetDatabase.FindAssets("t:IstasyonTanimi", new[] { Data }))
                SetModel<IstasyonTanimi>(AssetDatabase.GUIDToAssetPath(guid), "building", "istasyon");
            SetModel<OyunAyarlari>($"{Data}/GameConfig.asset", "banditModel", "haydut");
            SetModel<OyunAyarlari>($"{Data}/GameConfig.asset", "passengerModel", "yolcu");
            SetModel<OyunAyarlari>($"{Data}/GameConfig.asset", "waterTowerModel", "su_kulesi");

            // Rastgele dekor sadece kaya ve çalı; kuleler istasyonlarda, direkler (koddan) hat boyunca
            var config = AssetDatabase.LoadAssetAtPath<OyunAyarlari>($"{Data}/GameConfig.asset");
            string[] decor = { "kaya", "kaya", "cali", "cali", "cali" };
            var so = new SerializedObject(config);
            var list = so.FindProperty("decorModels");
            list.arraySize = 0;
            foreach (var d in decor)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/{d}.prefab");
                if (prefab == null) continue;
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                e.FindPropertyRelative("scale").floatValue = 1f;
                e.FindPropertyRelative("rotationOffset").vector3Value = Vector3.zero;
                e.FindPropertyRelative("positionOffset").vector3Value = Vector3.zero;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Bir veri dosyasının model alanını doldurur
        static void SetModel<T>(string assetPath, string field, string prefabName, float yaw = 0f) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/{prefabName}.prefab");
            if (asset == null || prefab == null) return;
            var so = new SerializedObject(asset);
            var p = so.FindProperty(field);
            p.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            p.FindPropertyRelative("scale").floatValue = 1f;
            p.FindPropertyRelative("rotationOffset").vector3Value = new Vector3(0f, yaw, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // Meshy klasöründeki dosyaların içe alma ayarları
    public sealed class MeshyIceAktarAyarlari : AssetPostprocessor
    {
        // Dosya model klasöründe mi?
        static bool InModels(string path) => path.Replace('\\', '/').StartsWith("Assets/_Project/Art/Models/");
        // Model bir karakter mi?
        static bool IsCharacter(string path) => path.Contains("/haydut/") || path.Contains("/yolcu/");

        // Sayı değişince Unity modelleri yeniden içe alır
        public override uint GetVersion() => 2;

        // Model içe alınmadan önce ayarlarını yapar
        void OnPreprocessModel()
        {
            if (!InModels(assetPath)) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importCameras = false;
            m.importLights = false;
            if (IsCharacter(assetPath))
            {
                m.animationType = ModelImporterAnimationType.Legacy;
                m.importAnimation = true;
                // Meshy'nin düşük poligonlu gövdesi sert normalle köşeli görünür
                m.importNormals = ModelImporterNormals.Calculate;
                m.normalSmoothingSource = ModelImporterNormalSmoothingSource.FromAngle;
                m.normalSmoothingAngle = 180;
            }
            else
            {
                m.animationType = ModelImporterAnimationType.None;
                m.importAnimation = false;
            }
        }

        // Doku içe alınmadan önce ayarlarını yapar
        void OnPreprocessTexture()
        {
            if (!InModels(assetPath)) return;
            var t = (TextureImporter)assetImporter;
            t.maxTextureSize = 2048;
            if (assetPath.EndsWith("_Normal.png")) t.textureType = TextureImporterType.NormalMap;
        }
    }
}
