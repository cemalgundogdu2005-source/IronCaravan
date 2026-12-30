// ====================================================================================================
// NE YAPAR     : Peron, bina ve sıradaki yolcuların görüntüsü.
// ALGORİTMA    : Peron kuyruğunu çizer, yürüyen yolcular nesne havuzundan gelir.
// NASIL ÇALIŞIR: Sıradaki kişi sayısı kadar model açılır. Biniş olunca baştakiler trene yürür.
// NEREDE KULLANILIR: DunyaKurucu.
// ====================================================================================================
using IronCaravan.Collections;
using IronCaravan.Data;
using IronCaravan.Game;
using UnityEngine;

namespace IronCaravan.World
{
    // Bir istasyonun görseli: peron, bina ve sıradaki yolcular. Yolcular peron boyunca SIRA halinde dizilir:
    // kuyruğun ekranda görünen hali. Görseller önceden yaratılır, sadece açılıp kapanır (havuz mantığı).
    // Yolcu binince sıranın başındakiler trene yürür (yürüyenler NesneHavuzu'dan gelir).
    public sealed class IstasyonGorunumu : MonoBehaviour
    {
        const int MaxVisible = 14;
        const float WalkSeconds = 1.6f;
        const float QueueX = 0.6f, TrainX = -4f;

        struct Walker
        {
            public Transform Body;
            public Vector3 From, To;
            public float Time;
        }

        OyunYoneticisi _game;
        int _index;
        float _platformLength;
        Transform[] _people;
        Renderer[] _peopleRenderers;
        NesneHavuzu<Transform> _walkerPool;
        readonly Walker[] _walkers = new Walker[MaxVisible];
        int _walkerCount;
        float _refresh;
        int _shownCount = -1;
        int _shownVip = -1;

        bool HasModel => _game.Config.passengerModel.prefab != null;

        // İstasyonu kurar ve yolcu modellerini hazırlar
        public void Build(OyunYoneticisi game, int index, float platformLength)
        {
            _game = game;
            _index = index;
            _platformLength = platformLength;
            var def = game.Station(index);

            BuildScenery(transform, game.Config, def, platformLength);

            _people = new Transform[MaxVisible];
            _peopleRenderers = new Renderer[MaxVisible];
            for (int i = 0; i < MaxVisible; i++)
            {
                var p = CreatePerson();
                p.localPosition = QueueSpot(i);
                _people[i] = p;
                _peopleRenderers[i] = p.GetComponentInChildren<Renderer>();
                p.gameObject.SetActive(false);
            }
            _walkerPool = new NesneHavuzu<Transform>(CreatePerson, t => t.gameObject.SetActive(true), t => t.gameObject.SetActive(false));
            game.PassengersBoarded += OnBoarded;
        }

        // Peron ve bina. Editör önizlemesi de bunu kullanır
        public static void BuildScenery(Transform parent, OyunAyarlari config, IstasyonTanimi def, float platformLength)
        {
            // Peron: tahta dokulu zemin
            var platform = ModelFabrikasi.Build(ModelAyarlari.Default(new Vector3(3f, 0.5f, platformLength), new Color(0.48f, 0.34f, 0.22f)), parent);
            var platformRenderer = platform.GetComponentInChildren<Renderer>();
            if (config.platformMaterial != null && platformRenderer != null)
            {
                platformRenderer.sharedMaterial = config.platformMaterial;
                platformRenderer.SetPropertyBlock(null); // yer tutucu rengi dokuyu boyamasın
            }

            var building = ModelFabrikasi.Build(def.Building, parent);
            building.localPosition = new Vector3(7.5f, 0f, 0f);
        }

        void OnDestroy() { if (_game != null) _game.PassengersBoarded -= OnBoarded; }

        // Bir yolcu modeli oluşturur, raya döndürür
        Transform CreatePerson()
        {
            var p = ModelFabrikasi.Build(_game.Config.passengerModel, transform, PrimitiveType.Capsule);
            if (!HasModel) p.localScale = Vector3.one * 0.5f; // kapsül boyu ölçeğin iki katı
            p.localRotation = Quaternion.Euler(0f, -90f, 0f);   // raya baksın
            return p;
        }

        Vector3 QueueSpot(int i) => new Vector3(QueueX, 0.5f, _platformLength * 0.4f - i * 1.1f);

        // Sıranın başındaki yolcular trene doğru yürür, sonra kaybolur
        void OnBoarded(int station, int count)
        {
            if (station != _index) return;
            for (int i = 0; i < count && i < _shownCount && _walkerCount < _walkers.Length; i++)
            {
                var body = _walkerPool.Get();
                var from = QueueSpot(i);
                body.localPosition = from;
                body.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var anim = body.GetComponentInChildren<ModelAnimasyonu>();
                if (anim != null) anim.Play(ModelAnimasyonu.Walk, 1f, 0.05f);
                _walkers[_walkerCount++] = new Walker { Body = body, From = from, To = new Vector3(TrainX, 0.3f, from.z), Time = 0f };
            }
            _refresh = 0f; // sırayı hemen güncelle
        }

        // Yürüyenleri ilerletir, sıradaki kişi sayısını günceller
        void Update()
        {
            if (_game == null) return;
            UpdateWalkers(Time.deltaTime);
            if ((_refresh -= Time.deltaTime) > 0f) return;
            _refresh = 0.4f;

            var q = _game.Platforms[_index];
            int vip = Mathf.Min(q.VipWaiting, MaxVisible);
            int count = Mathf.Min(MaxVisible, vip + q.Waiting);
            if (count == _shownCount && vip == _shownVip) return;
            _shownCount = count;
            _shownVip = vip;

            for (int i = 0; i < MaxVisible; i++)
            {
                bool on = i < count;
                if (_people[i].gameObject.activeSelf != on) _people[i].gameObject.SetActive(on);
                if (on && !HasModel)
                    ModelFabrikasi.Tint(_peopleRenderers[i], i < vip ? new Color(0.95f, 0.75f, 0.2f) : _game.Config.passengerModel.placeholderColor);
            }
        }

        // Trene yürüyen yolcuları ilerletir, varanı havuza geri koyar
        void UpdateWalkers(float dt)
        {
            for (int i = _walkerCount - 1; i >= 0; i--)
            {
                ref var w = ref _walkers[i];
                w.Time += dt;
                float t = Mathf.Clamp01(w.Time / WalkSeconds);
                w.Body.localPosition = Vector3.Lerp(w.From, w.To, t);
                if (t < 1f) continue;
                _walkerPool.Release(w.Body);
                _walkers[i] = _walkers[--_walkerCount]; // swap-remove
            }
        }
    }
}
