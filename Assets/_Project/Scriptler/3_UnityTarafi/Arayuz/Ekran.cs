// ====================================================================================================
// NE YAPAR     : Bütün ekranların ortak temeli ve ekran geçmişi.
// ALGORİTMA    : Yığın (DiziYigin). Aç ve Geri O(1).
// NASIL ÇALIŞIR: Yeni ekran yığına girer, eskisi gizlenir. Geri deyince üstteki çıkar, altındaki görünür.
// NEREDE KULLANILIR: ArayuzYoneticisi.
// ====================================================================================================
using IronCaravan.Collections;
using IronCaravan.Game;
using UnityEngine;

namespace IronCaravan.UI
{
    // Her menü ekranı bunun alt sınıfı. Ekranlar bir kez kurulur, sonra sadece açılıp kapanır.
    public abstract class Ekran
    {
        public GameObject Root { get; private set; }
        protected ArayuzYoneticisi Ui { get; private set; }
        protected OyunYoneticisi Game => Ui.Game;

        public virtual bool PausesGame => false;   // açıkken zaman durur (Time.timeScale = 0)
        public virtual bool LocksTrain => true;    // açıkken tren sürülemez
        public virtual bool HidesHud => false;     // büyük pencereler göstergeyi gizler (üst üste binmesin)

        // Ekranı bir kez kurar ve gizli bekletir
        public void Create(ArayuzYoneticisi ui, Transform canvas)
        {
            Ui = ui;
            var rt = ArayuzParcalari.Stretch(ArayuzParcalari.Rect(canvas, GetType().Name));
            Root = rt.gameObject;
            Build(rt);
            Root.SetActive(false);
        }

        protected abstract void Build(RectTransform root);

        // Ekran her açıldığında çalışır
        public virtual void OnShow() { }
        // Ekran kapanırken çalışır
        public virtual void OnHide() { }
        // Ekran açıkken her karede çalışır
        public virtual void Tick() { }

        // Esc ve "Geri" düğmesi buraya gelir. Varsayılan: bir önceki ekrana dön.
        public virtual void OnBack() => Ui.Back();
    }

    // Menü geçmişi = yığın. Push yeni ekranı açar, Back her zaman bir öncekine döner.
    // Sunumdaki "EkranYigini": ray editöründeki undo ile aynı DiziYigin.
    public sealed class EkranYigini
    {
        readonly DiziYigin<Ekran> _stack = new DiziYigin<Ekran>(8);

        public int Count => _stack.Count;
        public Ekran Top => _stack.TryPeek(out var s) ? s : null;

        // Üstteki ekranı gizler, yenisini açar
        public void Push(Ekran screen)
        {
            var top = Top;
            if (top == screen) return;
            if (top != null) { top.OnHide(); top.Root.SetActive(false); }
            _stack.Push(screen);
            screen.Root.SetActive(true);
            screen.OnShow();
        }

        // Üstteki ekranı kapatır, altındakini geri getirir
        public bool Pop()
        {
            if (!_stack.TryPop(out var s)) return false;
            s.OnHide();
            s.Root.SetActive(false);
            var top = Top;
            if (top != null) { top.Root.SetActive(true); top.OnShow(); }
            return true;
        }

        // Aradaki ekranları göstermeden hepsini kapatır
        public void Clear()
        {
            while (_stack.TryPop(out var s))
            {
                s.OnHide();
                s.Root.SetActive(false);
            }
        }

        // Bu ekran geçmişte açık mı?
        public bool Contains(Ekran screen)
        {
            for (int i = 0; i < _stack.Count; i++) if (_stack.PeekAt(i) == screen) return true;
            return false;
        }
    }
}
