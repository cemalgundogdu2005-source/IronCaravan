// ====================================================================================================
// NE YAPAR     : Tekerlekleri ve lokomotifin itme kolunu gidilen yola göre döndürür.
// ALGORİTMA    : Algoritma yok, geometri: açı = gidilen yol / yarıçap.
// NASIL ÇALIŞIR: Her karede aracın kaç metre ilerlediği ölçülür. Kol, tekerlekteki pime bağlı olarak ileri geri gider.
// NEREDE KULLANILIR: Lokomotif ve vagon prefab'ları (TekerlekAyirici ekler).
// ====================================================================================================
using System;
using UnityEngine;

namespace IronCaravan.Train
{
    // Hız yerine konuma baktığı için fren, geri vites ve zamanı geri sarma kendiliğinden doğru döner.
    // TrenGorunumu aracı yerine koyduktan sonra çalışır.
    [DefaultExecutionOrder(20)]
    public sealed class TekerlekDonusu : MonoBehaviour
    {
        [Serializable]
        public struct Dingil
        {
            public Transform parca;   // merkezi dingilin tam ortasında
            public float yaricap;     // metre
        }

        const float JumpLimit = 5f;   // ışınlanma gibi büyük sıçramalar dönüş sayılmaz

        [SerializeField] Dingil[] dingiller = new Dingil[0];

        [Header("İtme kolu (sadece lokomotif)")]
        [SerializeField] Transform kol;
        [SerializeField] int kolDingili;
        [SerializeField] Vector3 pim;      // kolun tekerleğe bağlandığı yer
        [SerializeField] Vector3 kolUcu;   // kolun ileri geri kayan ucu

        float[] _angles;
        Vector3 _lastPosition;

        public int DingilSayisi => dingiller.Length;
        // i numaralı dingilin şu anki açısı (derece)
        public float Aci(int i) => _angles[i];

        // Editör aracı parçaları buradan bağlar
        public void Bagla(Dingil[] axles, Transform rod, int rodAxle, Vector3 pin, Vector3 rodEnd)
        {
            dingiller = axles;
            kol = rod;
            kolDingili = rodAxle;
            pim = pin;
            kolUcu = rodEnd;
        }

        // Açı dizisini açar
        void Awake() => _angles = new float[dingiller.Length];

        // Görünür olunca eski konumdan kalan farkı saymaz
        void OnEnable() => _lastPosition = transform.position;

        // Gidilen yolu ölçüp bütün dingilleri döndürür
        void LateUpdate()
        {
            Vector3 moved = transform.position - _lastPosition;
            _lastPosition = transform.position;
            float meters = Vector3.Dot(moved, transform.forward); // geri gidince eksi olur
            if (meters == 0f || Mathf.Abs(meters) > JumpLimit) return;

            for (int i = 0; i < dingiller.Length; i++)
            {
                // Tekerlek kaymadan yuvarlanır: açı (radyan) = yol / yarıçap
                _angles[i] = Mathf.Repeat(_angles[i] + meters / dingiller[i].yaricap * Mathf.Rad2Deg, 360f);
                dingiller[i].parca.localRotation = Quaternion.AngleAxis(_angles[i], Vector3.right);
            }
            if (kol != null) MoveRod();
        }

        // Kolun bir ucu pimle döner, öbür ucu aynı yükseklikte ileri geri kayar
        void MoveRod()
        {
            Vector3 center = dingiller[kolDingili].parca.localPosition;
            Vector3 pin = center + dingiller[kolDingili].parca.localRotation * (pim - center);
            Vector3 rest = kolUcu - pim;
            float rise = kolUcu.y - pin.y;
            // Pisagor: kolun boyu sabit, yükseklik farkı belli, yatay uzunluk hesaplanır
            float run = Mathf.Sqrt(Mathf.Max(0f, rest.sqrMagnitude - rise * rise)) * Mathf.Sign(rest.z);
            kol.localPosition = pin;
            kol.localRotation = Quaternion.FromToRotation(rest, new Vector3(0f, rise, run));
        }
    }
}
