using UnityEngine;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Lab 4, steps 06-08: segmented speed strip beside the throttle with the take-off speed as a red line, and the take-off
    /// message while the aircraft is on the ground. The limit itself belongs to <see cref="InisAlgilayici.KalkisHizi"/>.
    /// </summary>
    public class HudHizSeridi : MonoBehaviour
    {
        public static readonly Color EsikAltiRengi = new Color32(0x8E, 0x9A, 0x5C, 0xFF);   // olive, lightened to stand out on the dark strip
        public static readonly Color EsikUstuRengi = new Color32(0xE8, 0xE2, 0xD0, 0xFF);
        public static readonly Color SonukRenk = new Color32(0x45, 0x42, 0x39, 0xFF);

        [SerializeField] UcusKontrol ucus;
        [SerializeField] InisAlgilayici algilayici;
        [SerializeField] GorevYoneticisi yonetici;
        [Tooltip("Segments from the bottom to the top.")]
        [SerializeField] Image[] bolmeler;
        [SerializeField] Text kalkisMetni;
        [Tooltip("Speed at the top of the strip (m/s); same scale as the dial.")]
        [SerializeField, Min(1f)] float azami = 50f;

        public float Azami => azami;
        public Image[] Bolmeler => bolmeler;
        public Text KalkisMetni => kalkisMetni;

        public void Kur(UcusKontrol u, InisAlgilayici a, GorevYoneticisi y, Image[] b, Text metin)
        {
            ucus = u; algilayici = a; yonetici = y; bolmeler = b; kalkisMetni = metin;
        }

        /// <summary>Number of full segments at a speed: segment i is full once the speed has reached its upper end.</summary>
        public static int DoluSayisi(float hiz, float azami, int bolme) =>
            Mathf.Clamp(Mathf.FloorToInt(hiz / azami * bolme + 1e-3f), 0, bolme);

        public static string KalkisYazisi(float hiz, float esik) => hiz < esik
            ? $"KALKIŞ İÇİN HIZLAN: {Mathf.FloorToInt(hiz)} / {esik:0} m/s   (YUKARI OK: GAZ)"
            : "KALKIŞ HIZINDASIN   (S: BURNU KALDIR)";

        void LateUpdate() => Guncelle();

        public void Guncelle()
        {
            if (ucus == null || algilayici == null || bolmeler == null)
                return;
            float esik = algilayici.KalkisHizi;
            int dolu = DoluSayisi(ucus.Hiz, azami, bolmeler.Length);
            for (int i = 0; i < bolmeler.Length; i++)
            {
                float ust = (i + 1) * azami / bolmeler.Length;
                bolmeler[i].color = i >= dolu ? SonukRenk : ust <= esik + 1e-3f ? EsikAltiRengi : EsikUstuRengi;
            }
            if (kalkisMetni == null)
                return;
            bool bitti = yonetici != null && (yonetici.Tamamlandi || yonetici.Basarisiz);
            kalkisMetni.enabled = algilayici.Yerde && !bitti;
            if (kalkisMetni.enabled)
            {
                string m = KalkisYazisi(ucus.Hiz, esik);
                if (kalkisMetni.text != m)
                    kalkisMetni.text = m;
            }
        }
    }
}
