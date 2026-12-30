// ====================================================================================================
// NE YAPAR     : İstasyonları, telgraf hattını, su kulelerini, kaya ve çalıları yerleştirir.
// ALGORİTMA    : Tohumlu rastgele yerleştirme ve raya uzaklık denetimi.
// NASIL ÇALIŞIR: Aynı tohum her açılışta aynı dünyayı verir. Raya çok yakın yerlere kaya konmaz.
// NEREDE KULLANILIR: Sahnedeki Game nesnesi.
// ====================================================================================================
using IronCaravan.Data;
using IronCaravan.Game;
using IronCaravan.Simulation;
using IronCaravan.Track;
using UnityEngine;

namespace IronCaravan.World
{
    // Sahneyi veriden kurar: istasyon binaları (IstasyonTanimi.trackPosition'a göre) ve dekor.
    // İstasyonun yerini değiştirmek = asset'te tek sayı; kod ve sahne değişmez.
    public sealed class DunyaKurucu : MonoBehaviour
    {
        [SerializeField] OyunYoneticisi game;
        [SerializeField, Min(2f)] float platformOffset = 4.5f;
        [SerializeField, Min(2f)] float decorClearance = 9f;

        const float CrossbarHalfWidth = 0.6f;
        const float PoleHeight = 6.5f;

        IstasyonGorunumu[] _stations;

        // Unity, ilk kareden hemen önce bir kez çağırır
        void Start()
        {
            BuildStations();
            TelegraphLine(Group("Telegraph"), game.Config, game.Track, game.Line, game.PlatformHalfLength, game.ShortcutTracks);
            Decor(Group("Decor"), game.Config, game.Track, decorClearance, game.ShortcutTracks);
        }

        // Boş bir üst nesne oluşturur (Hierarchy düzenli dursun)
        Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        // Her istasyonun peronunu, binasını ve su kulesini koyar
        void BuildStations()
        {
            var track = game.Track;
            _stations = new IstasyonGorunumu[game.StationCount];
            for (int i = 0; i < game.StationCount; i++)
            {
                var def = game.Station(i);
                float at = game.Line.StationDistance(i);
                var root = StationRoot(transform, track, at, def.DisplayName, platformOffset);
                var view = root.gameObject.AddComponent<IstasyonGorunumu>();
                view.Build(game, i, game.PlatformHalfLength * 2f);
                _stations[i] = view;

                WaterTower(transform, game.Config, track, at + game.PlatformHalfLength + 6f);
            }
        }

        // İstasyonun yerini belirler: rayın sağında, raya paralel
        public static Transform StationRoot(Transform parent, RayYolu track, float distance, string name, float offset)
        {
            track.Evaluate(distance, out var pos, out var fwd);
            var t = new GameObject("Station " + name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(pos + Vector3.Cross(Vector3.up, fwd) * offset, Quaternion.LookRotation(fwd));
            return t;
        }

        // Su kulesi: rayın karşı tarafında, peronun ucunda
        public static void WaterTower(Transform parent, OyunAyarlari cfg, RayYolu track, float distance)
        {
            track.Evaluate(distance, out var pos, out var fwd);
            var tower = ModelFabrikasi.Build(cfg.waterTowerModel, parent);
            tower.SetPositionAndRotation(pos - Vector3.Cross(Vector3.up, fwd) * 7f, Quaternion.LookRotation(fwd));
        }

        // Telgraf hattı: ray boyunca eşit aralıklı direkler, aralarında sarkık teller (iki tel).
        // İstasyon bölgelerinde direk dikilmez, hat orada kesilir.
        public static void TelegraphLine(Transform parent, OyunAyarlari cfg, RayYolu track, DonguHatti line, float platformHalfLength, RayYolu[] shortcuts = null)
        {
            int count = Mathf.FloorToInt(track.Length / cfg.telegraphSpacing);
            Vector3 prevA = default, prevB = default;
            bool hasPrev = false;
            for (int i = 0; i < count; i++)
            {
                float d = i * cfg.telegraphSpacing;
                line.NearestStation(d, out float gap);
                if (gap < platformHalfLength + 12f) { hasPrev = false; continue; }

                track.Evaluate(d, out var p, out var fwd);
                var right = Vector3.Cross(Vector3.up, fwd);
                var spot = p + right * cfg.telegraphLateral;
                if (NearShortcut(spot, shortcuts, 4f)) { hasPrev = false; continue; } // kestirme rayın üstüne direk dikme
                var pole = BuildPole(parent, cfg.poleMaterial);
                pole.SetPositionAndRotation(spot, Quaternion.LookRotation(fwd));

                // Teller üst traversin uçlarındaki izolatörlere bağlanır
                Vector3 top = pole.position + Vector3.up * (PoleHeight - 0.25f);
                Vector3 a = top + right * CrossbarHalfWidth;
                Vector3 c = top - right * CrossbarHalfWidth;

                if (hasPrev)
                {
                    Wire(parent, prevA, a, cfg.wireMaterial);
                    Wire(parent, prevB, c, cfg.wireMaterial);
                }
                prevA = a;
                prevB = c;
                hasPrev = true;
            }
        }

        // Nokta bir kestirme raya bu kadar yakın mı?
        static bool NearShortcut(Vector3 point, RayYolu[] shortcuts, float distance)
        {
            if (shortcuts == null) return false;
            for (int k = 0; k < shortcuts.Length; k++)
                for (float d = 0f; d < shortcuts[k].Length; d += 3f)
                {
                    shortcuts[k].Evaluate(d, out var p, out _);
                    if ((p - point).sqrMagnitude < distance * distance) return true;
                }
            return false;
        }

        // İki direk arasına sarkık tel çeker
        static void Wire(Transform parent, Vector3 from, Vector3 to, Material material)
        {
            const int points = 10;
            var lr = new GameObject("Wire").AddComponent<LineRenderer>();
            lr.transform.SetParent(parent, false);
            lr.positionCount = points;
            lr.startWidth = lr.endWidth = 0.05f;
            lr.sharedMaterial = material;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float sag = Vector3.Distance(from, to) * 0.025f;
            for (int i = 0; i < points; i++)
            {
                float t = i / (points - 1f);
                lr.SetPosition(i, Vector3.Lerp(from, to, t) + Vector3.down * (4f * sag * t * (1f - t))); // parabolik sarkma
            }
        }

        // Telgraf direği koddan: ahşap direk, iki travers, cam izolatörler.
        // (Meshy'nin direk modeli içine gömülü uzun bir tel parçasıyla geldi; direk merkezde durmuyordu.)
        static Transform BuildPole(Transform parent, Material wood)
        {
            var root = new GameObject("Pole").transform;
            root.SetParent(parent, false);
            var upright = Quaternion.identity;
            var across = Quaternion.Euler(0f, 0f, 90f); // travers yan yatar, ahşabın damarı boyunca uzanır
            var glass = new Color(0.35f, 0.62f, 0.5f);
            Part(root, PrimitiveType.Cylinder, new Vector3(0f, PoleHeight * 0.5f, 0f), upright, new Vector3(0.28f, PoleHeight * 0.5f, 0.28f), wood);
            Part(root, PrimitiveType.Cube, new Vector3(0f, PoleHeight - 0.45f, 0.1f), across, new Vector3(0.16f, CrossbarHalfWidth * 2f + 0.3f, 0.14f), wood);
            Part(root, PrimitiveType.Cube, new Vector3(0f, PoleHeight - 1.05f, 0.1f), across, new Vector3(0.14f, CrossbarHalfWidth * 1.6f, 0.12f), wood);
            for (int side = -1; side <= 1; side += 2)
            {
                // Üst traversi direğe bağlayan çapraz destek
                Part(root, PrimitiveType.Cube, new Vector3(side * 0.22f, PoleHeight - 0.75f, 0.14f), Quaternion.Euler(0f, 0f, side * -38f), new Vector3(0.06f, 0.7f, 0.05f), wood);
                Part(root, PrimitiveType.Cylinder, new Vector3(side * CrossbarHalfWidth, PoleHeight - 0.29f, 0.1f), upright, new Vector3(0.1f, 0.09f, 0.1f), null, glass);
            }
            return root;
        }

        // Direğin bir parçasını oluşturur
        static void Part(Transform root, PrimitiveType type, Vector3 position, Quaternion rotation, Vector3 scale, Material material, Color color = default)
        {
            var go = GameObject.CreatePrimitive(type);
            ModelFabrikasi.RemoveCollider(go);
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (material != null) r.sharedMaterial = material;
            else ModelFabrikasi.Tint(r, color);
        }

        // Rastgele ama tohumlu (her açılışta aynı) kaya/çalı. Raya çok yakın olanlar atlanır.
        public static void Decor(Transform parent, OyunAyarlari cfg, RayYolu track, float clearance, RayYolu[] shortcuts = null)
        {
            var rng = new System.Random(cfg.seed + 7);
            int samples = Mathf.CeilToInt(track.Length / 4f);
            var trackPoints = new Vector3[samples];
            for (int i = 0; i < samples; i++) { track.Evaluate(i * 4f, out trackPoints[i], out _); }

            Bounds area = new Bounds(trackPoints[0], Vector3.zero);
            for (int i = 1; i < samples; i++) area.Encapsulate(trackPoints[i]);
            area.Expand(new Vector3(70f, 0f, 70f));

            float clearSq = clearance * clearance;

            for (int n = 0, tries = 0; n < cfg.decorCount && tries < cfg.decorCount * 4; tries++)
            {
                var p = new Vector3(
                    Mathf.Lerp(area.min.x, area.max.x, (float)rng.NextDouble()), 0f,
                    Mathf.Lerp(area.min.z, area.max.z, (float)rng.NextDouble()));

                bool nearTrack = false;
                for (int i = 0; i < samples && !nearTrack; i++) nearTrack = (trackPoints[i] - p).sqrMagnitude < clearSq;
                if (nearTrack || NearShortcut(p, shortcuts, 7f)) continue;

                Transform t;
                if (cfg.decorModels != null && cfg.decorModels.Length > 0)
                {
                    t = ModelFabrikasi.Build(cfg.decorModels[rng.Next(cfg.decorModels.Length)], parent);
                    t.localScale *= 0.7f + (float)rng.NextDouble() * 0.7f; // aynı model hep aynı boyda durmasın
                }
                else
                    t = Placeholder(parent, rng);
                t.position = p;
                t.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                n++;
            }
        }

        // 3D model yoksa basit şekilden kaya ya da çalı
        static Transform Placeholder(Transform parent, System.Random rng)
        {
            bool rock = rng.NextDouble() < 0.6;
            float s = 1f + (float)rng.NextDouble() * (rock ? 3f : 1.2f);
            var model = ModelAyarlari.Default(
                rock ? new Vector3(s * 1.4f, s * 0.8f, s) : new Vector3(s * 0.7f, s * 1.1f, s * 0.7f),
                rock ? new Color(0.72f, 0.5f, 0.33f) : new Color(0.62f, 0.58f, 0.3f));
            return ModelFabrikasi.Build(model, parent, rock ? PrimitiveType.Cube : PrimitiveType.Sphere);
        }
    }
}
