// ====================================================================================================
// NE YAPAR     : Unity açılınca World sahnesini açar ve sahnede dünyanın önizlemesini gösterir.
// ALGORİTMA    : Algoritma yok, editör aracı.
// NASIL ÇALIŞIR: Önizleme, oyunun kendi kurucu metotlarıyla (DunyaKurucu) yapılır; Play'e basınca silinir.
// NEREDE KULLANILIR: Unity menüsü: Iron Caravan, ve Unity'nin açılışı.
// ====================================================================================================
using IronCaravan.Data;
using IronCaravan.Simulation;
using IronCaravan.Track;
using IronCaravan.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IronCaravan.EditorTools
{
    [InitializeOnLoad]
    public static class SahneHazirlayici
    {
        const string ScenePath = "Assets/_Project/Scenes/World.unity";
        const string DataPath = "Assets/_Project/Data";
        const string PreviewName = "Onizleme";
        const string OpenedKey = "IronCaravan.SahneAcildi";
        const float HalfPlatform = 16f; // OyunYoneticisi.platformHalfLength ile aynı

        // Unity projeyi yükleyince çalışır
        static SahneHazirlayici()
        {
            if (!Application.isBatchMode) EditorApplication.delayCall += OpenOnStart;
        }

        // Unity boş bir sahneyle açıldıysa World sahnesini açar (oturumda bir kez)
        static void OpenOnStart()
        {
            if (SessionState.GetBool(OpenedKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(OpenedKey, true);
            var active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty) EditorSceneManager.OpenScene(ScenePath);

            var preview = GameObject.Find(PreviewName);
            if (preview == null || SceneView.lastActiveSceneView == null) return;
            var loco = preview.transform.Find("Lokomotif");
            if (loco != null) SceneView.lastActiveSceneView.LookAt(loco.position, Quaternion.Euler(35f, 40f, 0f), 22f);
        }

        // Sahnedeki önizlemeyi baştan kurup sahneyi kaydeder
        [MenuItem("Iron Caravan/Sahne Önizlemesini Yenile")]
        public static void Yenile()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var old = GameObject.Find(PreviewName);
            if (old != null) Object.DestroyImmediate(old);

            var config = AssetDatabase.LoadAssetAtPath<OyunAyarlari>(DataPath + "/GameConfig.asset");
            var track = Object.FindObjectOfType<RayYolu>();
            track.Bake();
            var distances = new float[config.stations.Length];
            for (int i = 0; i < distances.Length; i++) distances[i] = config.stations[i].TrackPosition * track.Length;
            var line = new DonguHatti(distances, track.Length);

            var root = new GameObject(PreviewName, typeof(SahneOnizleme)) { tag = "EditorOnly" }.transform;
            for (int i = 0; i < distances.Length; i++)
            {
                var station = DunyaKurucu.StationRoot(root, track, distances[i], config.stations[i].DisplayName, 4.5f);
                IstasyonGorunumu.BuildScenery(station, config, config.stations[i], HalfPlatform * 2f);
                DunyaKurucu.WaterTower(root, config, track, distances[i] + HalfPlatform + 6f);
            }
            DunyaKurucu.TelegraphLine(root, config, track, line, HalfPlatform);
            DunyaKurucu.Decor(root, config, track, 9f);

            // Tren: lokomotif, yolcu ve yük vagonu ilk perona dizilir
            float d = distances[0] + 6f;
            var loco = Car(root, track, AssetDatabase.LoadAssetAtPath<LokomotifTanimi>(DataPath + "/Locomotive.asset").Model, d, "Lokomotif");
            Car(root, track, AssetDatabase.LoadAssetAtPath<VagonTanimi>(DataPath + "/Wagon_Passenger.asset").Model, d - 6.6f, "Yolcu Vagonu");
            Car(root, track, AssetDatabase.LoadAssetAtPath<VagonTanimi>(DataPath + "/Wagon_Cargo.asset").Model, d - 12.7f, "Yük Vagonu");

            // Game penceresinde de Play'e basmadan tren görünsün
            var cam = Object.FindObjectOfType<Camera>();
            if (cam != null)
            {
                var from = loco.position + new Vector3(-16f, 20f, -16f);
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(loco.position - from));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[IronCaravan] Sahne önizlemesi hazır.");
        }

        // Bir aracı raydaki yerine koyar
        static Transform Car(Transform root, RayYolu track, ModelAyarlari model, float distance, string name)
        {
            track.Evaluate(distance, out var pos, out var fwd);
            var t = ModelFabrikasi.Build(model, root);
            t.name = name;
            t.SetPositionAndRotation(pos + Vector3.up * 0.3f, Quaternion.LookRotation(fwd));
            return t;
        }

        // Komut satırı: dokular, tekerlekler ve önizleme tek seferde
        public static void HepsiniGuncelle()
        {
            ProjeKurulumu.GorselleriYenile();
            TekerlekAyirici.Ayir();
            Yenile();
        }
    }
}
