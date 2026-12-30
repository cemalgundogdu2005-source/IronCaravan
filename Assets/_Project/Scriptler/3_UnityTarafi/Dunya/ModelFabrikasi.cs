// ====================================================================================================
// NE YAPAR     : Modeli sahneye koyar; model yoksa renkli kutu koyar.
// ALGORİTMA    : Algoritma yok.
// NASIL ÇALIŞIR: Renk MaterialPropertyBlock ile verilir, malzeme kopyalanmaz.
// NEREDE KULLANILIR: TrenGorunumu, IstasyonGorunumu, DunyaKurucu, HaydutSistemi.
// ====================================================================================================
using IronCaravan.Data;
using UnityEngine;

namespace IronCaravan.World
{
    // Tek kural: ModelAyarlari'te prefab (Meshy modeli) varsa onu koy, yoksa renkli yer tutucu.
    // Böylece model gelince kod değişmez, sadece asset'e prefab atanır.
    public static class ModelFabrikasi
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static MaterialPropertyBlock _block;

        // Model varsa onu, yoksa renkli şekli oluşturur
        public static Transform Build(in ModelAyarlari model, Transform parent, PrimitiveType placeholder = PrimitiveType.Cube, bool keepCollider = false)
        {
            var root = new GameObject("Model").transform;
            root.SetParent(parent, false);

            if (model.prefab != null)
            {
                var go = Object.Instantiate(model.prefab, root);
                go.transform.localPosition = model.positionOffset;
                go.transform.localRotation = Quaternion.Euler(model.rotationOffset);
                go.transform.localScale = Vector3.one * (model.scale > 0f ? model.scale : 1f);
                return root;
            }

            var shape = GameObject.CreatePrimitive(placeholder);
            if (!keepCollider) RemoveCollider(shape);
            shape.transform.SetParent(root, false);
            shape.transform.localScale = model.placeholderSize;
            float lift = placeholder == PrimitiveType.Capsule || placeholder == PrimitiveType.Cylinder ? model.placeholderSize.y : model.placeholderSize.y * 0.5f;
            shape.transform.localPosition = new Vector3(0f, lift, 0f) + model.positionOffset;
            Tint(shape.GetComponent<Renderer>(), model.placeholderColor);
            return root;
        }

        // Şekille gelen çarpışma kutusunu siler (editör önizlemesinde Destroy çalışmaz)
        public static void RemoveCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c);
        }

        // Aynı malzemeyi paylaşıp rengi blokla verir: malzeme kopyalanmaz, batching bozulmaz
        public static void Tint(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(_block);
        }
    }
}
