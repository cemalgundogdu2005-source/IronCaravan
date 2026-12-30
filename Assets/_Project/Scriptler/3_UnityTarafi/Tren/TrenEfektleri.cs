// ====================================================================================================
// NE YAPAR     : Baca dumanı ve fren buharı.
// ALGORİTMA    : Parçacık sistemi (ParticleSystem).
// NASIL ÇALIŞIR: Duman hız arttıkça yoğunlaşır. Frene basınca tekerleklerden buhar çıkar.
// NEREDE KULLANILIR: Sahnedeki Train nesnesi.
// ====================================================================================================
using IronCaravan.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronCaravan.Train
{
    // Lokomotif efektleri: bacadan hıza göre koyulaşan duman, her "puf"ta duman bulutu, frende tekerlek buharı.
    // TrenGorunumu lokomotif görselini Start'ta yarattığı için bundan sonra çalışır.
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(TrenKontrol), typeof(TrenGorunumu))]
    public sealed class TrenEfektleri : MonoBehaviour
    {
        [SerializeField] OyunAyarlari config;
        [SerializeField, Min(0.5f)] float puffEveryMeters = 3.2f;
        [SerializeField] Vector2 smokeRate = new Vector2(3f, 22f);   // durgun .. tam hız

        TrenKontrol _train;
        ParticleSystem _smoke, _steam;
        float _lastDistance, _meter;

        // Duman ve buhar parçacıklarını lokomotife ekler
        void Start()
        {
            _train = GetComponent<TrenKontrol>();
            var loco = GetComponent<TrenGorunumu>().Locomotive;
            var b = LocalBounds(loco);

            // Baca: modelin ön tarafında, en tepede
            var chimney = new Vector3(0f, b.max.y - 0.15f, Mathf.Lerp(b.min.z, b.max.z, 0.78f));
            _smoke = Create(loco, "Smoke", chimney, Quaternion.Euler(-90f, 0f, 0f), new Color(0.5f, 0.48f, 0.46f, 0.75f), 2.6f, 0.7f, 3.5f, 2f, -0.08f);
            // Frende tekerlek hizasında beyaz buhar
            _steam = Create(loco, "BrakeSteam", new Vector3(0f, 0.6f, Mathf.Lerp(b.min.z, b.max.z, 0.35f)), Quaternion.Euler(0f, 90f, 0f), new Color(0.95f, 0.95f, 0.95f, 0.6f), 0.7f, 0.4f, 1.6f, 4f, -0.02f);
            var shape = _steam.shape;
            shape.angle = 70f;
            _lastDistance = _train.Sim.Distance;
        }

        // Hıza göre dumanı, frene göre buharı ayarlar
        void Update()
        {
            if (_smoke == null || Time.deltaTime <= 0f) return;
            float speed = Mathf.Abs(_train.Sim.Speed);
            float t = Mathf.Clamp01(speed / Mathf.Max(1f, _train.Sim.Spec.MaxSpeed));

            var smokeEmission = _smoke.emission;
            smokeEmission.rateOverTime = Mathf.Lerp(smokeRate.x, smokeRate.y, t);

            // Buhar sesiyle aynı ritimde bulut (SesYoneticisi da her ~3 m'de puf çalar)
            float moved = Mathf.Abs(_train.Sim.Distance - _lastDistance);
            _lastDistance = _train.Sim.Distance;
            if (moved < 10f && (_meter += moved) >= puffEveryMeters)
            {
                _meter = 0f;
                _smoke.Emit(3);
            }

            var steamEmission = _steam.emission;
            steamEmission.rateOverTime = _train.IsBraking && speed > 3f ? 45f : 0f;
        }

        ParticleSystem Create(Transform parent, string name, Vector3 localPos, Quaternion localRot, Color color,
                              float lifetime, float startSize, float endSize, float speed, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(localPos, localRot);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.8f, lifetime * 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed * 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.8f, startSize * 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World; // duman trenin arkasında kalsın
            main.maxParticles = 400;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.15f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, endSize / startSize));

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.88f, 0.85f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.4f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = config.smokeMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            ps.Play();
            return ps;
        }

        // Modelin, lokomotif kökünün kendi uzayındaki sınırları (baca yüksekliği ve önü için)
        static Bounds LocalBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var b = new Bounds(Vector3.up * 2f, Vector3.zero);
            bool first = true;
            foreach (var r in renderers)
            {
                var lb = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = root.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }
    }
}
