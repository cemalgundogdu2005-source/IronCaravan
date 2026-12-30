// ====================================================================================================
// NE YAPAR     : Vagon modellerini raydaki yerlerine koyar.
// ALGORİTMA    : Bağlı listeyi gezme O(n), kimlikle dizi erişimi O(1).
// NASIL ÇALIŞIR: LateUpdate'te her vagonun mesafesi TrenKontrol.Evaluate ile konuma çevrilir, hıza göre hafif sallanır.
// NEREDE KULLANILIR: Sahnedeki Train nesnesi, KameraTakip.
// ====================================================================================================
using IronCaravan.Collections;
using IronCaravan.Simulation;
using IronCaravan.World;
using UnityEngine;

namespace IronCaravan.Train
{
    // Görsel katman: zincirdeki her aracı rayda yerine koyar. LateUpdate'te çalışır,
    // böylece kamera simülasyonun son halini görür. Kaybolan vagonları gizler.
    [RequireComponent(typeof(TrenKontrol))]
    public sealed class TrenGorunumu : MonoBehaviour
    {
        [SerializeField, Min(8)] int viewCapacity = 64;
        [SerializeField, Range(0f, 3f)] float swayDegrees = 0.9f;
        [SerializeField, Range(0f, 0.1f)] float bobMeters = 0.02f;

        TrenKontrol _train;
        Transform[] _views;   // VagonDurumu.Id -> görsel. Sözlük yerine dizi: O(1), sıfır GC
        int[] _seenFrame;
        bool[] _shown;

        public Transform Locomotive { get; private set; }

        // Haydutlar ve nişancılar için: kuyruktaki aracın dünya konumu
        public bool TryGetView(int id, out Transform view)
        {
            view = id >= 0 && id < _views.Length ? _views[id] : null;
            return view != null;
        }

        // Vagon numarasıyla erişilen görsel dizilerini açar
        void Awake()
        {
            _train = GetComponent<TrenKontrol>();
            _views = new Transform[viewCapacity];
            _seenFrame = new int[viewCapacity];
            _shown = new bool[viewCapacity];
        }

        // Nesne açılınca olaylara abone ol (haber almaya başla)
        void OnEnable() => _train.WagonSpawned += OnWagonSpawned;
        // Nesne kapanınca abonelikten çık (haber almayı bırak)
        void OnDisable() => _train.WagonSpawned -= OnWagonSpawned;

        // Lokomotifin görselini oluşturur
        void Start()
        {
            var loco = _train.Chain.Locomotive.Value;
            OnWagonSpawned(loco);
            Locomotive = _views[loco.Id];
            LateUpdate();
        }

        // Bütün araçları raydaki yerine koyar, kaybolanları gizler
        void LateUpdate()
        {
            int frame = Time.frameCount;
            float motion = Mathf.Clamp01(Mathf.Abs(_train.Sim.Speed) / Mathf.Max(1f, _train.Sim.Spec.MaxSpeed));
            Place(_train.Chain.Cars, frame, motion);
            if (_train.Detached != null) Place(_train.Detached, frame, 0f); // kopan parça durur, sallanmaz

            // Bu karede yerleşmeyen (kaybolmuş) araçları gizle
            for (int id = 0; id < _views.Length; id++)
            {
                if (_views[id] == null) continue;
                bool visible = _seenFrame[id] == frame;
                if (visible == _shown[id]) continue;
                _shown[id] = visible;
                _views[id].gameObject.SetActive(visible);
            }
        }

        // motion: 0..1 hız oranı. Hızlandıkça vagonlar hafifçe yalpalar ve sarsılır (her biri kendi fazında).
        void Place(CiftBagliListe<VagonDurumu> cars, int frame, float motion)
        {
            float time = Time.time;
            for (var n = cars.Head; n != null; n = n.Next)
            {
                int id = n.Value.Id;
                var view = _views[id];
                if (view == null) continue;
                _seenFrame[id] = frame;
                _train.Evaluate(n.Value.Distance, out var pos, out var fwd);
                float roll = Mathf.Sin(time * 2.3f + id * 1.7f) * swayDegrees * motion;
                float bob = Mathf.Sin(time * 9f + id * 2.1f) * bobMeters * motion;
                view.SetPositionAndRotation(pos + Vector3.up * bob, Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, 0f, roll));
            }
        }

        // Yeni vagon eklenince modelini oluşturur
        void OnWagonSpawned(VagonDurumu state)
        {
            if (state.Id >= _views.Length)
            {
                int size = Mathf.Max(_views.Length * 2, state.Id + 1);
                System.Array.Resize(ref _views, size);
                System.Array.Resize(ref _seenFrame, size);
                System.Array.Resize(ref _shown, size);
            }

            bool isLoco = state.Definition < 0;
            var model = isLoco ? _train.Locomotive.Model : _train.WagonTypes[state.Definition].Model;
            string label = isLoco ? _train.Locomotive.DisplayName : _train.WagonTypes[state.Definition].DisplayName;

            var root = new GameObject($"{label} #{state.Id}").transform;
            root.SetParent(transform, false);
            var body = ModelFabrikasi.Build(model, root);
            body.localPosition = new Vector3(0f, 0.3f, 0f); // ray üstü
            _views[state.Id] = root;
            _shown[state.Id] = true;
        }
    }
}
