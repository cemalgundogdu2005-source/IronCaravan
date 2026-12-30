// ====================================================================================================
// NE YAPAR     : Kamerayı trenin üstünde tutar, fare tekerleğiyle yaklaştırır.
// ALGORİTMA    : Yumuşak takip (SmoothDamp).
// NASIL ÇALIŞIR: Tren hareket ettikten sonra LateUpdate'te çalışır.
// NEREDE KULLANILIR: Sahnedeki Main Camera.
// ====================================================================================================
using IronCaravan.Train;
using UnityEngine;

namespace IronCaravan.View
{
    // İzometrik kamera. Tren görselleri LateUpdate'te yerleşir, kamera onlardan SONRA çalışır.
    [DefaultExecutionOrder(100)]
    public sealed class KameraTakip : MonoBehaviour
    {
        [SerializeField] TrenGorunumu target;
        [SerializeField] Vector3 angles = new Vector3(50f, 45f, 0f);
        [SerializeField, Min(5f)] float distance = 45f;
        [SerializeField] Vector2 distanceRange = new Vector2(15f, 90f);
        [SerializeField, Min(0f)] float zoomSpeed = 8f;
        [SerializeField, Min(0.01f)] float smoothTime = 0.25f;

        Vector3 _focus;
        Vector3 _velocity;
        bool _snapped;

        // Tren yerine konduktan sonra kamerayı ona doğru kaydırır
        void LateUpdate()
        {
            if (target == null || target.Locomotive == null) return;
            if (!_snapped) { SnapToTarget(); _snapped = true; } // ilk karede kayarak gelmesin

            float scroll = Input.mouseScrollDelta.y;
            if (scroll != 0f) distance = Mathf.Clamp(distance - scroll * zoomSpeed, distanceRange.x, distanceRange.y);

            _focus = Vector3.SmoothDamp(_focus, target.Locomotive.position, ref _velocity, smoothTime);
            var rot = Quaternion.Euler(angles);
            transform.SetPositionAndRotation(_focus - rot * Vector3.forward * distance, rot);
        }

        // Kamerayı kaydırmadan doğrudan trenin üstüne koyar
        public void SnapToTarget()
        {
            if (target == null || target.Locomotive == null) return;
            _focus = target.Locomotive.position;
            _velocity = Vector3.zero;
        }
    }
}
