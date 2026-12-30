// ====================================================================================================
// NE YAPAR     : Karakterlerin bekleme, yürüme, koşma ve ölüm animasyonları.
// ALGORİTMA    : Algoritma yok.
// NASIL ÇALIŞIR: Animasyon rastgele bir yerden başlar, böylece kalabalık aynı anda kıpırdamaz.
// NEREDE KULLANILIR: Haydut, IstasyonGorunumu.
// ====================================================================================================
using UnityEngine;

namespace IronCaravan.World
{
    // Meshy karakterlerinin animasyonları. Klipler prefab kökünde saklanır (FBX içindeki Animation bileşenine
    // yapılan değişiklik prefab'a kaydolmuyordu); oyun başında Animation bileşenine eklenir.
    public sealed class ModelAnimasyonu : MonoBehaviour
    {
        public const string Idle = "idle", Walk = "walk", Run = "run", Death = "death";

        [SerializeField] AnimationClip idle, walk, run, death;

        Animation _anim;

        // Animasyonları modele ekler
        void Awake()
        {
            _anim = GetComponentInChildren<Animation>();
            if (_anim == null) return;
            _anim.playAutomatically = false;
            _anim.cullingType = AnimationCullingType.BasedOnRenderers;
            Add(idle, Idle, WrapMode.Loop);
            Add(walk, Walk, WrapMode.Loop);
            Add(run, Run, WrapMode.Loop);
            Add(death, Death, WrapMode.ClampForever);
        }

        // Her açılışta varsayılan döngü, rastgele bir yerden: kalabalık aynı anda kıpırdamasın
        void OnEnable()
        {
            string start = Has(Idle) ? Idle : Has(Run) ? Run : null;
            if (start == null) return;
            _anim.Play(start);
            _anim[start].normalizedTime = Random.value;
        }

        // Bu animasyon var mı?
        public bool Has(string clip) => _anim != null && _anim.GetClip(clip) != null;

        // Animasyona yumuşak geçiş yapar
        public void Play(string clip, float speed = 1f, float fade = 0.15f)
        {
            if (!Has(clip)) return;
            _anim[clip].speed = speed;
            _anim.CrossFade(clip, fade);
        }

        // Editör aracı, animasyonları buraya kaydeder
        public void SetClips(AnimationClip idleClip, AnimationClip walkClip, AnimationClip runClip, AnimationClip deathClip)
        {
            idle = idleClip;
            walk = walkClip;
            run = runClip;
            death = deathClip;
        }

        // Bir animasyonu adıyla ekler
        void Add(AnimationClip clip, string name, WrapMode wrap)
        {
            if (clip == null) return; // klipler içe aktarmada Legacy işaretli
            _anim.AddClip(clip, name);
            _anim[name].wrapMode = wrap;
        }
    }
}
