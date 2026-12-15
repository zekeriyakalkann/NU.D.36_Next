using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Lab 4, step 07: a marker with the distance on every target that is still to be photographed, and on the base in the
    /// return phase. A target outside the free part of the screen is shown as an arrow at its edge. Display only.
    /// The free part is the canvas without the two instrument pods of the frame. Runs after the chase camera has moved.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class HudHedefIsaretleri : MonoBehaviour
    {
        // Boxes measured in hedef-isaretleri.png (1024 x 1024). Pixel rows count from the top, texture coordinates from the bottom.
        public static readonly Rect NisanKutusu = Kutu(624, 112, 912, 400);
        public static readonly Rect YanNisanKutusu = Kutu(88, 600, 424, 936);
        public static readonly Rect UsKutusu = Kutu(613, 613, 923, 923);
        public static readonly Rect OkKutusu = Kutu(220, 726, 292, 798);

        const float KenarSol = 80f, KenarUst = 190f, Pay = 40f;   // top: mission and take-off texts
        const float SagSinir = 620f;   // from the centre: left of the take-off label, the speed strip and the throttle plate
        // Frame outline (reference px): the pods are 484 high beyond 560 px from the centre, the sill between them 170.
        const float EsikYuksekligi = 170f, GovdeYuksekligi = 484f, EsikYarim = 390f, GovdeYarim = 560f;

        [SerializeField] GorevYoneticisi yonetici;
        [SerializeField] Transform ucak;
        [SerializeField] Camera kamera;
        [SerializeField] Texture sayfa;
        [Tooltip("Height of the marked point above the target's base (m): the orange ball of the prefab.")]
        [SerializeField] float hedefYuksekligi = 30f;
        [SerializeField, Min(8f)] float nisanBoyu = 76f;
        [SerializeField, Min(8f)] float okBoyu = 46f;

        public sealed class Isaret
        {
            public RectTransform kok;
            public RawImage simge;
            public Text etiket;
            public bool Gorunur => kok.gameObject.activeSelf;
            /// <summary>The target is outside the free part of the screen: the marker is an arrow.</summary>
            public bool Kenarda;
        }

        readonly List<Isaret> isaretler = new List<Isaret>();
        Isaret us;
        RectTransform alan;

        public GorevYoneticisi Yonetici { get => yonetici; set => yonetici = value; }
        public Transform Ucak { get => ucak; set => ucak = value; }
        public Camera Kamera { get => kamera; set => kamera = value; }
        public Texture Sayfa { get => sayfa; set => sayfa = value; }
        /// <summary>One marker per entry of <see cref="GorevYoneticisi.Hedefler"/>.</summary>
        public IReadOnlyList<Isaret> Isaretler => isaretler;
        public Isaret UsIsareti => us;

        static Rect Kutu(float x0, float y0, float x1, float y1) =>
            new Rect(x0 / 1024f, 1f - y1 / 1024f, (x1 - x0) / 1024f, (y1 - y0) / 1024f);

        /// <summary>True if a point (canvas units from the centre) is in the part of the canvas kept free for markers.</summary>
        public static bool BosAlandaMi(Vector2 p, Vector2 boy)
        {
            float alt = Mathf.Lerp(EsikYuksekligi, GovdeYuksekligi, Mathf.InverseLerp(EsikYarim, GovdeYarim, Mathf.Abs(p.x) + Pay)) + Pay;
            return p.x >= -boy.x / 2f + KenarSol && p.x <= SagSinir
                && p.y <= boy.y / 2f - KenarUst && p.y >= alt - boy.y / 2f;
        }

        /// <summary>
        /// Places a marker. <paramref name="v"/> = viewport point (z = depth), <paramref name="boy"/> = canvas size.
        /// Returns true if the target itself is visible there; otherwise the position is on the edge of the free area and
        /// <paramref name="yon"/> is the direction the arrow points to. Behind the camera: left or right, the shorter turn.
        /// </summary>
        public static bool Yerlestir(Vector3 v, Vector2 boy, out Vector2 yer, out Vector2 yon)
        {
            var p = new Vector2((v.x - 0.5f) * boy.x, (v.y - 0.5f) * boy.y);
            var merkez = new Vector2(0f, 0.17f * boy.y);
            if (v.z > 0f && BosAlandaMi(p, boy))
            {
                yer = p;
                yon = Vector2.zero;
                return true;
            }
            // Behind the camera the projection is mirrored, so the side is the opposite one.
            yon = v.z > 0f ? (p - merkez).normalized : new Vector2(p.x <= 0f ? 1f : -1f, 0f);
            float ic = 0f, dis = boy.x + boy.y;
            for (int i = 0; i < 24; i++)
            {
                float orta = (ic + dis) * 0.5f;
                if (BosAlandaMi(merkez + yon * orta, boy)) ic = orta;
                else dis = orta;
            }
            yer = merkez + yon * ic;
            return false;
        }

        void Awake() => alan = (RectTransform)transform;

        void LateUpdate() => Guncelle();

        public void Guncelle()
        {
            if (yonetici == null || kamera == null || ucak == null || sayfa == null)
                return;
            IReadOnlyList<KesifHedefi> hedefler = yonetici.Hedefler;
            while (isaretler.Count < hedefler.Count)
                isaretler.Add(Yap("HedefIsareti"));
            if (us == null)
                us = Yap("UsIsareti");

            bool aktif = yonetici.Durum == GorevDurumu.Aktif || yonetici.Durum == GorevDurumu.Donus;
            for (int i = 0; i < isaretler.Count; i++)
            {
                KesifHedefi h = i < hedefler.Count ? hedefler[i] : null;
                bool goster = aktif && h != null && !h.Fotografli && !h.Kapali;
                Ciz(isaretler[i], goster, goster ? h.transform.position + Vector3.up * hedefYuksekligi : Vector3.zero,
                    h == null || h.Zorunlu ? NisanKutusu : YanNisanKutusu);
            }
            bool donus = aktif && yonetici.DonusAsamasi && yonetici.Ussu != null;
            Ciz(us, donus, donus ? yonetici.Ussu.transform.position : Vector3.zero, UsKutusu);
        }

        void Ciz(Isaret i, bool goster, Vector3 dunya, Rect kutu)
        {
            if (i.kok.gameObject.activeSelf != goster)
                i.kok.gameObject.SetActive(goster);
            if (!goster)
                return;
            i.Kenarda = !Yerlestir(kamera.WorldToViewportPoint(dunya), alan.rect.size, out Vector2 yer, out Vector2 yon);
            i.kok.anchoredPosition = yer;
            i.simge.uvRect = i.Kenarda ? OkKutusu : kutu;
            i.simge.rectTransform.sizeDelta = Vector2.one * (i.Kenarda ? okBoyu : nisanBoyu);
            i.simge.rectTransform.localRotation = i.Kenarda
                ? Quaternion.Euler(0f, 0f, Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f) : Quaternion.identity;
            i.etiket.rectTransform.anchoredPosition = i.Kenarda
                ? new Vector2(-yon.x * 68f, -yon.y * 44f) : new Vector2(0f, -nisanBoyu / 2f - 18f);
            string metin = $"{Vector3.Distance(ucak.position, dunya):0} m";
            if (i.etiket.text != metin)
                i.etiket.text = metin;
        }

        Isaret Yap(string ad)
        {
            var kok = (RectTransform)new GameObject(ad, typeof(RectTransform)).transform;
            kok.SetParent(transform, false);
            kok.sizeDelta = Vector2.zero;
            var simge = new GameObject("Simge", typeof(RectTransform)).AddComponent<RawImage>();
            simge.transform.SetParent(kok, false);
            simge.texture = sayfa;
            simge.raycastTarget = false;
            return new Isaret { kok = kok, simge = simge, etiket = HudYazi.Yap("Mesafe", kok, 26, new Vector2(160f, 34f)) };
        }
    }
}
