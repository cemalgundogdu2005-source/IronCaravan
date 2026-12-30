// ====================================================================================================
// NE YAPAR     : Tek bir haydut: kovalar, bağı keser, kaçar ya da ölür.
// ALGORİTMA    : Durum makinesi (state machine): Kovalıyor, Kaçıyor, Ölüyor.
// NASIL ÇALIŞIR: Trenin kuyruğuna yetişip 2,5 saniye kalırsa vagonun bağını keser.
// NEREDE KULLANILIR: HaydutSistemi.
// ====================================================================================================
using IronCaravan.Data;
using IronCaravan.Train;
using IronCaravan.World;
using UnityEngine;

namespace IronCaravan.Game
{
    // Tek haydut. Ray boyunca bir mesafe + yan uzaklıkla hareket eder (rayın yanında koşar).
    // Meshy modeli varsa koşu / ölüm animasyonlarını oynatır, yoksa yer tutucu devrilir.
    public sealed class Haydut : MonoBehaviour
    {
        enum State { Chasing, Fleeing, Dying }

        Transform _model;
        ModelAnimasyonu _anim;
        State _state;
        float _distance;
        float _lateral;
        float _cutTimer;
        float _timer;

        public bool Alive => _state == State.Chasing;
        public bool Done { get; private set; }

        // Model bir kez bağlanır
        public void Init(Transform model)
        {
            _model = model;
            _anim = model.GetComponentInChildren<ModelAnimasyonu>();
        }

        // Havuzdan çıkan haydutu sıfırlayıp koşturmaya başlatır
        public void Begin(float distance, float lateral)
        {
            _state = State.Chasing;
            _distance = distance;
            _lateral = lateral;
            _cutTimer = 0f;
            _timer = 0f;
            Done = false;
            _model.localRotation = Quaternion.identity;
            if (_anim != null) _anim.Play(ModelAnimasyonu.Run, 1.4f, 0.05f);
        }

        // Bu animasyon modelde var mı?
        bool HasClip(string clip) => _anim != null && _anim.Has(clip);

        // true dönerse bu kare bağı kesti
        public bool Tick(float dt, float targetDistance, float trainSpeed, bool canCut, OyunAyarlari cfg)
        {
            switch (_state)
            {
                case State.Chasing:
                {
                    float gap = targetDistance - _distance;
                    float speed = gap > 0.5f ? cfg.banditSpeed : trainSpeed; // yetişince trenle aynı hız
                    _distance += Mathf.Min(speed * dt, Mathf.Max(0f, gap) + trainSpeed * dt);
                    if (gap < 2f && canCut)
                    {
                        _cutTimer += dt;
                        if (_cutTimer >= cfg.banditCutSeconds) return true;
                    }
                    else _cutTimer = Mathf.Max(0f, _cutTimer - dt);

                    // Çok geride kaldıysa (tren kaçtı) vazgeçer
                    if (gap > 120f) Flee();
                    break;
                }
                case State.Fleeing:
                    _lateral += Mathf.Sign(_lateral) * 9f * dt;
                    _distance -= 4f * dt;
                    if ((_timer += dt) > 3f) Done = true;
                    break;
                case State.Dying:
                    if (!HasClip(ModelAnimasyonu.Death)) _model.localRotation = Quaternion.Slerp(_model.localRotation, Quaternion.Euler(0f, 0f, 90f), dt * 8f);
                    if ((_timer += dt) > 2f) Done = true;
                    break;
            }
            return false;
        }

        // Raydaki mesafesini dünyadaki konuma çevirir
        public void Place(TrenKontrol train)
        {
            train.Evaluate(_distance, out var pos, out var fwd);
            var right = Vector3.Cross(Vector3.up, fwd);
            transform.SetPositionAndRotation(pos + right * _lateral, Quaternion.LookRotation(_state == State.Fleeing ? right * Mathf.Sign(_lateral) : fwd));
        }

        // Vuruldu: Ölüyor durumuna geç
        public void Kill()
        {
            if (_state != State.Chasing) return;
            _state = State.Dying;
            _timer = 0f;
            if (_anim != null) _anim.Play(ModelAnimasyonu.Death, 1f, 0.1f);
        }

        // Kaçıyor durumuna geç
        public void Flee()
        {
            if (_state != State.Chasing) return;
            _state = State.Fleeing;
            _timer = 0f;
        }
    }
}
