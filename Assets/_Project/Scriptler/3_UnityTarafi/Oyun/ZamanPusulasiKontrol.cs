// ====================================================================================================
// NE YAPAR     : Zaman Pusulası'nın Unity tarafı: T tuşu.
// ALGORİTMA    : ZamanPusulasi'ndaki halka tamponu kullanır.
// NASIL ÇALIŞIR: Her FixedUpdate'te kayıt yapar. T basılıysa kayıtları geriye doğru oynatır ve kopan vagonu geri takar.
// NEREDE KULLANILIR: Sahnedeki Game nesnesi, Gosterge.
// ====================================================================================================
using IronCaravan.Collections;
using IronCaravan.Simulation;
using IronCaravan.Train;
using UnityEngine;

namespace IronCaravan.Game
{
    // Zaman Pusulası'nın Unity tarafı: FixedUpdate'te kayıt (50 Hz), T basılıyken geri sarma.
    // Geri sarılan andan sonraki zincir olayları (kopma, bağlanma, kayıp) tersine çevrilir.
    [DefaultExecutionOrder(-5)] // TrenKontrol'dan (-10) sonra, kendi sim adımından önce değil
    public sealed class ZamanPusulasiKontrol : MonoBehaviour
    {
        [SerializeField] OyunYoneticisi game;
        [SerializeField] HaydutSistemi bandits;
        [SerializeField] KeyCode rewindKey = KeyCode.T;

        ZamanPusulasi _compass;
        TrenKontrol _train;
        float _clock;
        bool _wantRewind;

        public ZamanPusulasi Compass => _compass;
        public bool Rewinding { get; private set; }

        // Pusulayı ayarlardaki süreye göre kurar
        void Awake()
        {
            _train = game.Train;
            int hz = Mathf.RoundToInt(1f / Time.fixedDeltaTime);
            _compass = new ZamanPusulasi(hz, game.Config.compassSeconds) { RechargePerSecond = 1f / game.Config.compassRechargeSeconds };
        }

        // Nesne açılınca olaylara abone ol (haber almaya başla)
        void OnEnable()
        {
            _train.WagonsDetached += OnDetached;
            _train.WagonsRecoupled += OnRecoupled;
            _train.WagonsLost += OnLost;
            game.Docked += OnDocked;
        }

        // Nesne kapanınca abonelikten çık (haber almayı bırak)
        void OnDisable()
        {
            _train.WagonsDetached -= OnDetached;
            _train.WagonsRecoupled -= OnRecoupled;
            _train.WagonsLost -= OnLost;
            game.Docked -= OnDocked;
        }

        // T tuşu basılı mı?
        void Update() => _wantRewind = Input.GetKey(rewindKey) && _train.ControlsEnabled;

        // T basılıysa bir adım geri sarar, değilse o anı kaydeder
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            HareketKaydi snapshot = default;
            bool rewind = _wantRewind && game.DockedStation < 0 && _compass.TryRewindStep(dt, out snapshot);

            if (rewind)
            {
                _clock = snapshot.Time;
                _train.ApplySnapshot(snapshot);
                while (_compass.TryPopEventAfter(_clock, out var e)) Undo(e);
            }
            else
            {
                _clock += dt;
                // Tren kendi adımını bu karede attı (sıra -10); onun sonucunu kaydet
                _compass.Record(new HareketKaydi { Time = _clock, Distance = _train.Sim.Distance, Speed = _train.Sim.Speed });
                if (!_wantRewind) _compass.Recharge(dt);
            }

            if (rewind != Rewinding)
            {
                Rewinding = rewind;
                _train.SimulationPaused = rewind;
                bandits.Frozen = rewind;
            }
        }

        // Olayı tersine çevirir: kopan vagonu bağlar, bağlananı ayırır, kaybolanı getirir
        void Undo(in ZincirOlayi e)
        {
            switch (e.Kind)
            {
                case ZincirOlayTuru.Detached: _train.UndoDetach(); break;
                case ZincirOlayTuru.Recoupled: _train.UndoRecouple(e.CarCountBefore); break;
                case ZincirOlayTuru.Lost: _train.RestoreLost(e.Part); break;
            }
        }

        // Kopma olayını kaydet
        void OnDetached(CiftBagliListe<VagonDurumu> part) =>
            _compass.RecordEvent(new ZincirOlayi { Time = _clock, Kind = ZincirOlayTuru.Detached, Part = part });

        // Bağlanma olayını kaydet
        void OnRecoupled(int carCountBefore) =>
            _compass.RecordEvent(new ZincirOlayi { Time = _clock, Kind = ZincirOlayTuru.Recoupled, CarCountBefore = carCountBefore });

        // Kaybolma olayını kaydet
        void OnLost(CiftBagliListe<VagonDurumu> part) =>
            _compass.RecordEvent(new ZincirOlayi { Time = _clock, Kind = ZincirOlayTuru.Lost, Part = part });

        // İstasyonda alışveriş geri sarılmasın: geçmiş silinir
        void OnDocked(int station) => _compass.Clear();
    }
}
