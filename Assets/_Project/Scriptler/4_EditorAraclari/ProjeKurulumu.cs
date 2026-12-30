// ====================================================================================================
// NE YAPAR     : Sahneyi ve veri dosyalarını tek tuşla kurar.
// ALGORİTMA    : Algoritma yok, editör aracı.
// NASIL ÇALIŞIR: Malları, istasyonları, rayı, treni ve arayüzü oluşturup birbirine bağlar.
// NEREDE KULLANILIR: Unity menüsü: Iron Caravan.
// ====================================================================================================
using IronCaravan.Data;
using IronCaravan.Game;
using IronCaravan.Track;
using IronCaravan.Train;
using IronCaravan.UI;
using IronCaravan.View;
using IronCaravan.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace IronCaravan.EditorTools
{
    // Menü: Iron Caravan > Sahneyi Kur. Proje ayarlarını, veri asset'lerini ve World sahnesini kurar.
    // Var olan veri asset'lerine dokunmaz (tasarımcının ayarı kalsın); sahneyi her seferinde yeniden kurar.
    // Komut satırı: Unity -batchmode -executeMethod IronCaravan.EditorTools.ProjeKurulumu.Kur -quit
    public static class ProjeKurulumu
    {
        const string Root = "Assets/_Project";
        const string DataPath = Root + "/Data";
        const string ScenePath = Root + "/Scenes/World.unity";
        const string UrpPath = "Assets/Settings/URP-Balanced.asset";

        // Mal sırası istasyonların fiyat çarpanı dizileriyle aynı olmalı
        static readonly (string file, string name, int price, float weight, int rarity)[] GoodsData =
        {
            ("Good_Salt", "Tuz", 20, 1f, 1),
            ("Good_Coal", "Kömür", 26, 1.5f, 1),
            ("Good_Cloth", "Kumaş", 60, 0.5f, 2),
            ("Good_Tea", "Çay", 70, 0.4f, 2),
            ("Good_Copper", "Bakır", 90, 2f, 2),
            ("Good_Spice", "Baharat", 120, 0.3f, 3),
            ("Good_Powder", "Barut", 150, 0.8f, 3),
            ("Good_Clock", "Saat", 300, 0.2f, 4),
        };

        static readonly (string file, string name, string desc, float pos, float[] prices, bool workshop, bool canyon, float ppm)[] StationsData =
        {
            ("Station_0_Demirkapi", "Demirkapı", "Nevra'nın memleketi. Atölye burada: vagon al, motoru güçlendir. Kömür ve saat ucuz.",
                0.03f, new[] { 1.2f, 0.6f, 1.1f, 1.2f, 1.0f, 1.3f, 0.8f, 0.7f }, true, false, 6f),
            ("Station_1_Tuzla", "Tuzla Ovası", "Tuz fırtınalarının ortasında bir kasaba. Tuz neredeyse bedava.",
                0.20f, new[] { 0.5f, 1.3f, 1.2f, 1.0f, 1.2f, 1.1f, 1.2f, 1.3f }, false, false, 5f),
            ("Station_2_Kanyon", "Kanyon Şantiyesi", "Yıkık köprünün yanındaki şantiye. Kanyona ray döşersen şirket iyi para veriyor. Barut çok pahalı.",
                0.37f, new[] { 1.1f, 1.5f, 1.0f, 1.3f, 0.8f, 1.2f, 1.6f, 1.1f }, false, true, 4f),
            ("Station_3_Kervansaray", "Kervansaray", "Doğunun pazar yeri. Baharat, kumaş ve çay ucuz.",
                0.53f, new[] { 1.3f, 1.1f, 0.6f, 0.7f, 1.1f, 0.55f, 1.3f, 1.4f }, false, false, 8f),
            ("Station_4_Bakir", "Bakır Vadisi", "Maden kasabası. Bakır ucuz, geri kalan her şey pahalı.",
                0.70f, new[] { 1.4f, 1.2f, 1.3f, 1.2f, 0.5f, 1.3f, 1.0f, 1.2f }, false, false, 5f),
            ("Station_5_Bozkir", "Bozkır Hanı", "Haydutların arasında son durak. Lüks mallar burada altın değerinde.",
                0.86f, new[] { 1.2f, 1.0f, 1.4f, 1.5f, 1.3f, 1.5f, 0.7f, 1.6f }, false, false, 4f),
        };

        static readonly Vector3[] TrackPoints =
        {
            new Vector3(-20, 0, -10), new Vector3(20, 0, -18), new Vector3(60, 0, -8), new Vector3(80, 0, 20),
            new Vector3(65, 0, 50), new Vector3(35, 0, 45), new Vector3(15, 0, 62), new Vector3(-20, 0, 70),
            new Vector3(-45, 0, 45), new Vector3(-30, 0, 25), new Vector3(-45, 0, 5),
        };
        const float TrackScale = 2.5f;

        // Bütün kurulumu sırayla yapar
        [MenuItem("Iron Caravan/Sahneyi Kur")]
        public static void Kur()
        {
            ProjeAyarlari();
            var loco = Asset<LokomotifTanimi>("Locomotive", null);
            var wagons = new[]
            {
                WagonAsset("Wagon_Cargo", "Yük Vagonu", VagonTuru.Cargo, 14f, 5f, 30, 600, new Color(0.55f, 0.33f, 0.18f)),
                WagonAsset("Wagon_Passenger", "Yolcu Vagonu", VagonTuru.Yolcu, 10f, 6f, 16, 800, new Color(0.2f, 0.42f, 0.36f)),
                WagonAsset("Wagon_Armored", "Zırhlı Vagon", VagonTuru.Armored, 22f, 5f, 1, 1500, new Color(0.35f, 0.36f, 0.4f)),
            };
            var goods = new MalTanimi[GoodsData.Length];
            for (int i = 0; i < goods.Length; i++)
            {
                var g = GoodsData[i];
                goods[i] = Asset<MalTanimi>(g.file, so =>
                {
                    so.FindProperty("displayName").stringValue = g.name;
                    so.FindProperty("basePrice").intValue = g.price;
                    so.FindProperty("weight").floatValue = g.weight;
                    so.FindProperty("rarity").intValue = g.rarity;
                });
            }
            var stations = new IstasyonTanimi[StationsData.Length];
            for (int i = 0; i < stations.Length; i++)
            {
                var s = StationsData[i];
                stations[i] = Asset<IstasyonTanimi>(s.file, so =>
                {
                    so.FindProperty("displayName").stringValue = s.name;
                    so.FindProperty("description").stringValue = s.desc;
                    so.FindProperty("trackPosition").floatValue = s.pos;
                    so.FindProperty("hasWorkshop").boolValue = s.workshop;
                    so.FindProperty("hasCanyonWorks").boolValue = s.canyon;
                    so.FindProperty("passengersPerMinute").floatValue = s.ppm;
                    var arr = so.FindProperty("priceMultipliers");
                    arr.arraySize = s.prices.Length;
                    for (int k = 0; k < s.prices.Length; k++) arr.GetArrayElementAtIndex(k).floatValue = s.prices[k];
                });
            }
            var config = Asset<OyunAyarlari>("GameConfig", so =>
            {
                var gArr = so.FindProperty("goods");
                gArr.arraySize = goods.Length;
                for (int i = 0; i < goods.Length; i++) gArr.GetArrayElementAtIndex(i).objectReferenceValue = goods[i];
                var sArr = so.FindProperty("stations");
                sArr.arraySize = stations.Length;
                for (int i = 0; i < stations.Length; i++) sArr.GetArrayElementAtIndex(i).objectReferenceValue = stations[i];
            });
            Gorseller(config);
            AssetDatabase.SaveAssets();

            Sahne(loco, wagons, config);
            SahneHazirlayici.Yenile();
            Debug.Log("[IronCaravan] Kurulum tamam: " + ScenePath);
        }

        // Unity proje ayarlarını yapar
        static void ProjeAyarlari()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.companyName = "IronCaravan";
            PlayerSettings.productName = "Iron Caravan";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            var urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpPath);
            if (urp == null) { Debug.LogError("[IronCaravan] URP asset yok: " + UrpPath); return; }
            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        // Varsa olduğu gibi döndürür, yoksa yaratıp fill ile doldurur
        static T Asset<T>(string file, System.Action<SerializedObject> fill) where T : ScriptableObject
        {
            string path = DataPath + "/" + file + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            if (fill != null)
            {
                var so = new SerializedObject(asset);
                fill(so);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // Bir vagon veri dosyası oluşturur
        static VagonTanimi WagonAsset(string file, string name, VagonTuru kind, float mass, float length, int capacity, int price, Color color) =>
            Asset<VagonTanimi>(file, so =>
            {
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("kind").enumValueIndex = (int)kind;
                so.FindProperty("mass").floatValue = mass;
                so.FindProperty("length").floatValue = length;
                so.FindProperty("capacity").intValue = capacity;
                so.FindProperty("price").intValue = price;
                so.FindProperty("model.placeholderSize").vector3Value = new Vector3(2f, 2.2f, length - 0.2f);
                so.FindProperty("model.placeholderColor").colorValue = color;
            });

        // Işıktan etkilenen malzeme oluşturur
        static Material Mat(string file, Color color)
        {
            string path = Root + "/Art/Materials/" + file + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(GraphicsSettings.defaultRenderPipeline.defaultMaterial);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Sahneye dokunmadan sadece doku ve malzemeleri yeniler
        public static void GorselleriYenile()
        {
            Gorseller(AssetDatabase.LoadAssetAtPath<OyunAyarlari>(DataPath + "/GameConfig.asset"));
            AssetDatabase.SaveAssets();
        }

        // Koddan üretilen dokular ve malzemeler: peron tahtası, telgraf teli, duman
        static void Gorseller(OyunAyarlari config)
        {
            if (DokuSentezi.Load("pole") == null) DokuSentezi.Generate();
            var platform = Mat("Platform_Wood", Color.white);
            platform.SetTexture("_BaseMap", DokuSentezi.Load("planks"));
            platform.SetTextureScale("_BaseMap", new Vector2(1f, 8f));
            EditorUtility.SetDirty(platform);
            var pole = Mat("Pole_Wood", Color.white);
            pole.SetTexture("_BaseMap", DokuSentezi.Load("pole"));
            pole.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(pole);

            var so = new SerializedObject(config);
            so.FindProperty("platformMaterial").objectReferenceValue = platform;
            so.FindProperty("poleMaterial").objectReferenceValue = pole;
            so.FindProperty("wireMaterial").objectReferenceValue = UnlitMat("Wire", new Color(0.12f, 0.1f, 0.09f));
            so.FindProperty("smokeMaterial").objectReferenceValue = SmokeMat();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Işıktan etkilenmeyen malzeme oluşturur
        static Material UnlitMat(string file, Color color)
        {
            string path = Root + "/Art/Materials/" + file + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Yarı saydam parçacık malzemesi. Shader build'e asset referansıyla girer (Shader.Find oyunda kullanılmaz).
        static Material SmokeMat()
        {
            string path = Root + "/Art/Materials/Smoke.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetTexture("_BaseMap", DokuSentezi.Load("smoke"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Işık, zemin, ray, tren, oyun sistemleri ve arayüzle sahneyi kurar
        static void Sahne(LokomotifTanimi loco, VagonTanimi[] wagons, OyunAyarlari config)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Işık ve hava: çöl öğleden sonrası
            var sun = Object.FindObjectOfType<Light>();
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            sun.color = new Color(1f, 0.92f, 0.8f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.76f, 0.62f);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 300f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.56f, 0.5f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(45f, -0.02f, 65f);
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            var sand = Mat("Ground_Sand", new Color(0.78f, 0.66f, 0.48f));
            sand.SetColor("_BaseColor", Color.white);
            sand.SetTexture("_BaseMap", DokuSentezi.Load("sand"));
            sand.SetTextureScale("_BaseMap", new Vector2(70f, 70f)); // ~8.5 m'de bir tekrar
            EditorUtility.SetDirty(sand);
            ground.GetComponent<MeshRenderer>().sharedMaterial = sand;
            Object.DestroyImmediate(ground.GetComponent<Collider>()); // tıklama raycast'i haydutlara gitsin

            // Ray
            var points = new Vector3[TrackPoints.Length];
            for (int i = 0; i < points.Length; i++) points[i] = TrackPoints[i] * TrackScale;
            var trackGo = new GameObject("Track", typeof(RayYolu), typeof(MeshFilter), typeof(MeshRenderer), typeof(RayMeshUretici));
            var track = trackGo.GetComponent<RayYolu>();
            track.SetControlPoints(points, true);
            trackGo.GetComponent<MeshRenderer>().sharedMaterial = Mat("Rail_Iron", new Color(0.3f, 0.26f, 0.22f));
            Set(trackGo.GetComponent<RayMeshUretici>(), "path", track);
            trackGo.GetComponent<RayMeshUretici>().Build(); // editörde de görünsün

            // Tren
            var trainGo = new GameObject("Train", typeof(TrenKontrol), typeof(TrenGorunumu), typeof(TrenEfektleri));
            Set(trainGo.GetComponent<TrenEfektleri>(), "config", config);
            var train = trainGo.GetComponent<TrenKontrol>();
            var tso = new SerializedObject(train);
            tso.FindProperty("track").objectReferenceValue = track;
            tso.FindProperty("locomotive").objectReferenceValue = loco;
            var types = tso.FindProperty("wagonTypes");
            types.arraySize = wagons.Length;
            for (int i = 0; i < wagons.Length; i++) types.GetArrayElementAtIndex(i).objectReferenceValue = wagons[i];
            var start = tso.FindProperty("startingWagons");
            start.arraySize = 2;
            start.GetArrayElementAtIndex(0).intValue = 1; // yolcu
            start.GetArrayElementAtIndex(1).intValue = 0; // yük
            tso.ApplyModifiedPropertiesWithoutUndo();

            // Kamera
            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.farClipPlane = 450f;
            cam.fieldOfView = 40f;
            var follow = cam.gameObject.AddComponent<KameraTakip>();
            Set(follow, "target", trainGo.GetComponent<TrenGorunumu>());

            // Oyun sistemleri
            var gameGo = new GameObject("Game", typeof(OyunYoneticisi), typeof(HaydutSistemi), typeof(ZamanPusulasiKontrol), typeof(SunumKisayollari), typeof(DunyaKurucu));
            var session = gameGo.GetComponent<OyunYoneticisi>();
            var bandits = gameGo.GetComponent<HaydutSistemi>();
            var compass = gameGo.GetComponent<ZamanPusulasiKontrol>();
            Set(session, "config", config);
            Set(session, "train", train);
            Set(session, "trainView", trainGo.GetComponent<TrenGorunumu>());
            Set(session, "track", track);
            Set(session, "bandits", bandits);
            Set(bandits, "game", session);
            Set(bandits, "shootCamera", cam);
            Set(compass, "game", session);
            Set(compass, "bandits", bandits);
            Set(gameGo.GetComponent<SunumKisayollari>(), "game", session);
            Set(gameGo.GetComponent<DunyaKurucu>(), "game", session);
            Sesler(gameGo.AddComponent<SesYoneticisi>(), session, bandits, compass);

            // Arayüz
            var uiGo = new GameObject("UI", typeof(ArayuzYoneticisi));
            var ui = uiGo.GetComponent<ArayuzYoneticisi>();
            Set(ui, "game", session);
            Set(ui, "compass", compass);
            Set(ui, "bandits", bandits);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // Sesler yoksa üretir, SesYoneticisi'a adıyla bağlar: "hiss_loop" -> hissLoop alanı
        static void Sesler(SesYoneticisi audio, OyunYoneticisi session, HaydutSistemi bandits, ZamanPusulasiKontrol compass)
        {
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(SesSentezi.Folder + "/music_loop.wav") == null) SesSentezi.Generate();
            Set(audio, "game", session);
            Set(audio, "bandits", bandits);
            Set(audio, "compass", compass);
            foreach (var name in SesSentezi.Names)
            {
                var parts = name.Split('_');
                string field = parts[0];
                for (int i = 1; i < parts.Length; i++) field += char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
                Set(audio, field, AssetDatabase.LoadAssetAtPath<AudioClip>($"{SesSentezi.Folder}/{name}.wav"));
            }
        }

        // Bir bileşenin Inspector alanını doldurur
        static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[IronCaravan] {target.GetType().Name}.{property} bulunamadı"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
