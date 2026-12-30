// ====================================================================================================
// NE YAPAR     : Düğme, yazı, pencere gibi arayüz parçalarını koddan üretir.
// ALGORİTMA    : SayiOnbellegi: hazır metin dizisi, O(1).
// NASIL ÇALIŞIR: Renkler dosyanın başındadır, değişince bütün arayüz değişir.
// NEREDE KULLANILIR: Bütün ekranlar ve Gosterge.
// ====================================================================================================
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IronCaravan.UI
{
    // Arayüzü koddan kuran küçük fabrika. Bütün renkler ve yazı boyları burada: tema tek yerden değişir.
    public static class ArayuzParcalari
    {
        public static readonly Color PanelColor = new Color(0.11f, 0.08f, 0.06f, 0.96f);
        public static readonly Color PanelLight = new Color(0.2f, 0.15f, 0.1f, 0.95f);
        public static readonly Color Accent = new Color(0.9f, 0.68f, 0.3f);
        public static readonly Color TextColor = new Color(0.97f, 0.93f, 0.85f);
        public static readonly Color MutedText = new Color(0.75f, 0.68f, 0.58f);
        public static readonly Color ButtonColor = new Color(0.36f, 0.25f, 0.14f);
        public static readonly Color Good = new Color(0.45f, 0.8f, 0.4f);
        public static readonly Color Danger = new Color(0.9f, 0.35f, 0.25f);

        static Font _font;
        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        // Boş bir arayüz nesnesi oluşturur
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // Nesneyi, kenarlardan verilen boşluklarla ebeveynine yayar
        public static RectTransform Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // anchor = pivot: (0,1) sol üst, (0.5,0.5) orta ...
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        // Düz renkli kutu oluşturur
        public static Image Image(Transform parent, Color color, string name = "Image")
        {
            var img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // Yazı oluşturur
        public static Text Label(Transform parent, string text, int size = 24, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var t = Rect(parent, "Label").gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        // Tıklanınca onClick'i çalıştıran düğme oluşturur
        public static Button Button(Transform parent, string label, UnityAction onClick, int fontSize = 24, float height = 52f)
        {
            var rt = Rect(parent, "Button " + label);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = ButtonColor;
            var b = rt.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.25f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.7f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.colorMultiplier = 1.5f;
            b.colors = colors;
            b.targetGraphic = img;
            b.onClick.AddListener(ArayuzSesi.RaiseClick);
            if (onClick != null) b.onClick.AddListener(onClick);

            var text = Label(rt, label, fontSize, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 8, 2, 8, 2);
            Size(rt, -1, height);
            return b;
        }

        // Düğmenin üstündeki yazıyı değiştirir
        public static void SetLabel(Button b, string text) => b.GetComponentInChildren<Text>().text = text;

        // İçindekileri alt alta dizen kutu
        public static VerticalLayoutGroup Column(Transform parent, float spacing = 8f, int padding = 0, string name = "Column")
        {
            var v = Rect(parent, name).gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        // İçindekileri yan yana dizen kutu
        public static HorizontalLayoutGroup Row(Transform parent, float spacing = 8f, string name = "Row")
        {
            var h = Rect(parent, name).gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false; // true olursa satır esnek sayılır, sütundaki boşluğu yutar
            return h;
        }

        // Dizilim içindeki istenen boyutu ayarlar
        public static LayoutElement Size(Component c, float width = -1f, float height = -1f, float flexibleWidth = -1f)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f) le.preferredWidth = width;
            if (height >= 0f) le.preferredHeight = height;
            if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
            return le;
        }

        // Ortalanmış pencere: başlık + içerik sütunu. İçerik sütununu döndürür.
        public static VerticalLayoutGroup Window(Transform parent, string title, Vector2 size, Vector2 anchor, Vector2 position, out Text titleLabel)
        {
            var panel = Image(parent, PanelColor, "Window");
            panel.raycastTarget = true; // arkadaki dünyaya tıklama geçmesin
            Place(panel.rectTransform, anchor, position, size);

            var bar = Image(panel.transform, Accent, "TitleBar");
            var barRt = bar.rectTransform;
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 6f);

            titleLabel = Label(panel.transform, title, 34, TextAnchor.UpperLeft, FontStyle.Bold);
            titleLabel.color = Accent;
            var tr = titleLabel.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -18f);
            tr.sizeDelta = new Vector2(-48f, 44f);

            var body = Column(panel.transform, 10f, 0, "Body");
            Stretch((RectTransform)body.transform, 24, 76, 24, 20);
            return body;
        }

        // Çok satırlı yazı oluşturur
        public static Text Paragraph(Transform parent, string text, int size = 22, float height = -1f)
        {
            var t = Label(parent, text, size, TextAnchor.UpperLeft);
            if (height > 0f) Size(t, -1, height);
            return t;
        }
    }

    // Arayüz ses kancası: düğmeler buraya haber verir, SesYoneticisi dinler (UI sesi bilmez).
    public static class ArayuzSesi
    {
        public static event System.Action Clicked;
        // Düğmeye basıldığını ses sistemine haber verir
        public static void RaiseClick() => Clicked?.Invoke();
    }

    // Sık değişen sayılar için önbellekli string: hız göstergesi her kare yeni string üretmesin.
    public static class SayiOnbellegi
    {
        static readonly string[] Small = Build();

        // 0-999 arası sayıların metnini oyun başında hazırlar
        static string[] Build()
        {
            var a = new string[1000];
            for (int i = 0; i < a.Length; i++) a[i] = i.ToString();
            return a;
        }

        // Sayının hazır metnini verir, her karede yeni metin üretilmez
        public static string Get(int n) => n >= 0 && n < Small.Length ? Small[n] : n.ToString();
    }
}
