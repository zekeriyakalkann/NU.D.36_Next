using UnityEngine;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Lab 11 (Kokpit), worksheet: "Düşman avcısı arkana geçince ekranda 'arkanda avcı' uyarısı beliriyor" and "Aynı uyarı bir
    /// sesle de geliyor; ses kapalıyken yazılı uyarı yine görünüyor". Watches the guard fighters: one inside
    /// <see cref="menzil"/> m and within ±<see cref="yarimAci"/>° of straight behind the aircraft shows the text with its
    /// distance and side and repeats a warning tone, faster the closer it is. The text does not depend on the sound. Wider
    /// limits for letting go, so it does not flicker at the edge. A fighter that is withdrawing is no threat and is left out.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ArkaUyarisi : MonoBehaviour
    {
        public const string Yazi = "ARKANDA AVCI";

        [SerializeField] UcusKontrol ucus;
        [SerializeField] KorumaUcuslari koruma;
        [SerializeField] KartalGecidiGorevi gorev;
        [SerializeField] Text metin;
        [SerializeField, Min(10f)] float menzil = 800f;
        [Tooltip("Half angle of the cone behind the aircraft (degrees).")]
        [SerializeField, Range(5f, 90f)] float yarimAci = 50f;
        [Tooltip("The warning ends beyond these (m, degrees).")]
        [SerializeField, Min(10f)] float birakmaMenzili = 950f;
        [SerializeField, Range(5f, 90f)] float birakmaAcisi = 60f;
        [Tooltip("Seconds between two tones: close, at the end of the range.")]
        [SerializeField] Vector2 sesAraligi = new Vector2(0.45f, 1.1f);
        [SerializeField, Range(0f, 1f)] float ses = 0.7f;

        AudioSource kaynak;
        float sonrakiSes;

        /// <summary>The nearest fighter behind the aircraft, or null.</summary>
        public DusmanUcagi Avci { get; private set; }
        public float Mesafe { get; private set; }
        public bool Gorunuyor => metin != null && metin.gameObject.activeInHierarchy && metin.enabled;
        public string SonYazi => Gorunuyor ? metin.text : "";
        /// <summary>Tones played so far (none while the effects are switched off).</summary>
        public int CalinanSes { get; private set; }
        public float Menzil => menzil;
        public float YarimAci => yarimAci;

        void Awake()
        {
            kaynak = GetComponent<AudioSource>();
            kaynak.playOnAwake = false;
            kaynak.loop = false;
            kaynak.spatialBlend = 0f;
            if (metin != null) metin.gameObject.SetActive(false);
        }

        /// <summary>The rule: in range and inside the cone round the direction straight behind.</summary>
        public static bool Arkada(Vector3 konum, Vector3 ileri, Vector3 avci, float menzil, float yarimAci)
        {
            Vector3 d = avci - konum;
            return d.sqrMagnitude <= menzil * menzil && Vector3.Angle(-ileri, d) <= yarimAci;
        }

        DusmanUcagi Bul(Vector3 p, Vector3 ileri)
        {
            DusmanUcagi enYakin = null;
            float enAz = float.MaxValue;
            foreach (DusmanUcagi u in koruma.Ucaklar)
            {
                if (u == null || !u.gameObject.activeInHierarchy || !u.Aktif) continue;
                if (u.Akil != null && u.Akil.Simdiki == AvciAkli.Hal.GeriCekil) continue;
                bool tutulan = u == Avci;
                if (!Arkada(p, ileri, u.transform.position, tutulan ? birakmaMenzili : menzil, tutulan ? birakmaAcisi : yarimAci)) continue;
                float d = Vector3.Distance(p, u.transform.position);
                if (d < enAz) { enAz = d; enYakin = u; }
            }
            Mesafe = enYakin != null ? enAz : 0f;
            return enYakin;
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            bool ucuyor = ucus != null && ucus.enabled && koruma != null && (gorev == null || !gorev.Bitti);
            bool vardi = Avci != null;
            Avci = ucuyor ? Bul(ucus.transform.position, ucus.transform.forward) : null;
            if (metin != null)
            {
                if (metin.gameObject.activeSelf != (Avci != null)) metin.gameObject.SetActive(Avci != null);
                if (Avci != null)
                {
                    // Side arrows only when it is clearly off to one side.
                    Vector3 yerel = ucus.transform.InverseTransformDirection(Avci.transform.position - ucus.transform.position);
                    float yan = Mathf.Atan2(yerel.x, -yerel.z) * Mathf.Rad2Deg;
                    string s = $"{Yazi}  ·  {Mesafe / 1000f:F1} km";
                    metin.text = yan < -15f ? "<<  " + s : yan > 15f ? s + "  >>" : s;
                    Color c = metin.color;
                    c.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 9f);
                    metin.color = c;
                }
            }
            if (Avci == null) return;
            if (!vardi) sonrakiSes = 0f;
            if (Time.time < sonrakiSes) return;
            sonrakiSes = Time.time + Mathf.Lerp(sesAraligi.x, sesAraligi.y, Mesafe / menzil);
            if (OyunAyarlari.EfektSesi <= 0f) return;
            kaynak.PlayOneShot(SesBankasi.Uyari, ses * OyunAyarlari.EfektSesi);
            CalinanSes++;
        }
    }
}
