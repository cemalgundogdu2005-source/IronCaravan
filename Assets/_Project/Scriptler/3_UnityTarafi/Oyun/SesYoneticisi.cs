// ====================================================================================================
// NE YAPAR     : Bütün sesler ve müzik.
// ALGORİTMA    : Olay dinleme (C# event).
// NASIL ÇALIŞIR: Oyun sistemleri sesi bilmez. Burası olayları dinler ve uygun sesi çalar.
// NEREDE KULLANILIR: Sahnedeki Game nesnesi.
// ====================================================================================================
using IronCaravan.Collections;
using IronCaravan.Simulation;
using IronCaravan.Train;
using IronCaravan.UI;
using UnityEngine;

namespace IronCaravan.Game
{
    // Bütün sesler tek yerde. Oyun sistemleri ses bilmez; burası onların olaylarını dinler.
    // Sesler Editor/SesSentezi.cs ile koddan üretilir (Assets/_Project/Audio).
    public sealed class SesYoneticisi : MonoBehaviour
    {
        [SerializeField] OyunYoneticisi game;
        [SerializeField] HaydutSistemi bandits;
        [SerializeField] ZamanPusulasiKontrol compass;

        [Header("Klipler")]
        [SerializeField] AudioClip chuff, hissLoop, whistle, brake, clank, gunshot, coin, bell;
        [SerializeField] AudioClip windLoop, rewindLoop, click, lose, musicLoop;

        [Header("Ses düzeyleri")]
        [SerializeField, Range(0f, 1f)] float master = 0.9f;
        [SerializeField, Range(0f, 1f)] float music = 0.35f;
        [SerializeField, Range(0f, 1f)] float effects = 0.8f;

        [Header("Buhar pufu: 0 = kapalı")]
        [SerializeField, Range(0f, 1f)] float chuffVolume = 0f;
        [SerializeField, Min(0.5f)] float chuffEveryMeters = 3.2f;

        AudioSource[] _oneShots;   // sırayla kullanılır: perde değişimi çalan sesi bozmasın
        int _nextOneShot;
        AudioSource _music, _wind, _hiss, _rewind;
        TrenKontrol _train;
        float _lastDistance, _chuffMeter;
        float _coinCooldown, _brakeCooldown;

        // Ses kaynaklarını oluşturur
        void Awake()
        {
            _train = game.Train;
            _oneShots = new AudioSource[6];
            for (int i = 0; i < _oneShots.Length; i++) _oneShots[i] = Source("OneShot " + i, null, false);
            _music = Source("Music", musicLoop, true);
            _wind = Source("Wind", windLoop, true);
            _hiss = Source("Hiss", hissLoop, true);
            _rewind = Source("Rewind", rewindLoop, true);
            AudioListener.volume = master;
        }

        // Nesne açılınca olaylara abone ol (haber almaya başla)
        void OnEnable()
        {
            game.Docked += OnDocked;
            game.Undocked += OnUndocked;
            game.MoneyEarned += OnMoney;
            bandits.Fired += OnFired;
            _train.WagonsDetached += OnDetached;
            _train.WagonsRecoupled += OnRecoupled;
            _train.WagonsLost += OnLost;
            ArayuzSesi.Clicked += OnClick;
        }

        // Nesne kapanınca abonelikten çık (haber almayı bırak)
        void OnDisable()
        {
            game.Docked -= OnDocked;
            game.Undocked -= OnUndocked;
            game.MoneyEarned -= OnMoney;
            bandits.Fired -= OnFired;
            _train.WagonsDetached -= OnDetached;
            _train.WagonsRecoupled -= OnRecoupled;
            _train.WagonsLost -= OnLost;
            ArayuzSesi.Clicked -= OnClick;
        }

        // Müziği ve ortam seslerini başlatır
        void Start()
        {
            _lastDistance = _train.Sim.Distance;
            _music.volume = music;
            _music.Play();
            _wind.Play();
            _hiss.Play();
        }

        // Hıza göre buhar, fırtınaya göre rüzgâr sesi
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _coinCooldown -= dt;
            _brakeCooldown -= dt;

            float speed = Mathf.Abs(_train.Sim.Speed);
            float maxSpeed = Mathf.Max(1f, _train.Sim.Spec.MaxSpeed);
            bool paused = Time.timeScale <= 0f;

            // Buhar: hız arttıkça tıslama artar. Ritmik puf varsayılan olarak kapalı
            float moved = Mathf.Abs(_train.Sim.Distance - _lastDistance);
            _lastDistance = _train.Sim.Distance;
            if (chuffVolume > 0f && !paused && moved < 10f) // geri sarmada büyük sıçramaları sayma
            {
                _chuffMeter += moved;
                if (_chuffMeter >= chuffEveryMeters)
                {
                    _chuffMeter = 0f;
                    Play(chuff, chuffVolume * (0.35f + 0.4f * speed / maxSpeed), Random.Range(0.92f, 1.08f));
                }
            }

            _hiss.volume = paused ? 0f : effects * Mathf.Lerp(0.03f, 0.26f, speed / maxSpeed);
            _hiss.pitch = Mathf.Lerp(0.85f, 1.15f, speed / maxSpeed);

            // Fren gıcırtısı: hızlıyken frene basınca bir kez
            if (_train.IsBraking && speed > 5f && _brakeCooldown <= 0f && !paused)
            {
                Play(brake, 0.4f, 1f);
                _brakeCooldown = 2.5f;
            }

            // Rüzgâr: fırtınalı hatta yükselir
            bool storm = game.InStorm;
            _wind.volume = Mathf.MoveTowards(_wind.volume, paused ? 0f : effects * (storm ? 0.7f : 0.12f), dt * 0.5f);

            // Geri sarma döngüsü
            bool rewinding = compass.Rewinding;
            if (rewinding && !_rewind.isPlaying) _rewind.Play();
            else if (!rewinding && _rewind.isPlaying) _rewind.Stop();
            _rewind.volume = effects * 0.5f;
        }

        // Yanaşınca istasyon zili
        void OnDocked(int station) => Play(bell, 0.6f, 1f);
        // Kalkınca düdük
        void OnUndocked() => Play(whistle, 0.55f, 1f);
        // Atış sesi
        void OnFired(bool hit) => Play(gunshot, hit ? 0.7f : 0.5f, Random.Range(0.9f, 1.1f));
        // Vagon kopma sesi
        void OnDetached(CiftBagliListe<VagonDurumu> part) => Play(clank, 0.8f, 0.9f);
        // Vagon bağlanma sesi
        void OnRecoupled(int carsBefore) => Play(clank, 0.8f, 1.1f);
        // Vagon kaybetme sesi
        void OnLost(CiftBagliListe<VagonDurumu> part) => Play(lose, 0.6f, 1f);
        // Düğme sesi
        void OnClick() => Play(click, 0.5f, 1f);

        // Para sesi
        void OnMoney(int amount)
        {
            if (_coinCooldown > 0f) return; // art arda satışta kulak tırmalamasın
            _coinCooldown = 0.12f;
            Play(coin, 0.45f, amount >= 500 ? 1.12f : 1f);
        }

        // Tek seferlik sesi çalar
        void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            var s = _oneShots[_nextOneShot];
            _nextOneShot = (_nextOneShot + 1) % _oneShots.Length;
            s.pitch = pitch;
            s.volume = 1f;
            s.PlayOneShot(clip, volume * effects);
        }

        AudioSource Source(string name, AudioClip clip, bool loop)
        {
            var go = new GameObject("Audio " + name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            s.volume = 0f;
            return s;
        }
    }
}
