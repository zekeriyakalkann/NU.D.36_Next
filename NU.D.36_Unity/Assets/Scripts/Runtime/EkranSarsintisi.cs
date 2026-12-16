using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 11 (Kokpit), worksheet: "Bomba isabet edince ve uçak vurulunca ekran kısa bir an sarsılıyor". On the follow camera:
    /// a short, fading tremble of the view. A bomb counts as a hit when its blast damaged something
    /// (<see cref="Patlama.SonHasar"/>); a miss does not shake. Strength from the settings
    /// (<see cref="OyunAyarlari.Sarsinti"/>: full, half, off).
    /// Only the rotation is touched, after <see cref="TakipKamerasi"/> has set it anew in this frame, so nothing adds up and
    /// the follow movement stays as it is.
    /// </summary>
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(TakipKamerasi))]
    public class EkranSarsintisi : MonoBehaviour
    {
        [SerializeField] BombaYuku yuk;
        [SerializeField] Saglik ucakSagligi;
        [Tooltip("Largest turn of the view at full strength (degrees).")]
        [SerializeField, Min(0f)] float enCokAci = 2.5f;
        [SerializeField, Min(0.1f)] float frekans = 14f;
        [Tooltip("Strength lost per second (1 = full).")]
        [SerializeField, Min(0.1f)] float sonme = 1.7f;
        [SerializeField, Range(0f, 1f)] float bombaSiddeti = 1f;
        [SerializeField, Range(0f, 1f)] float vurulmaSiddeti = 0.75f;
        [Tooltip("Hits closer together than this (s) count as one: a burst does not shake without end.")]
        [SerializeField, Min(0f)] float vurulmaAraligi = 0.6f;

        TakipKamerasi takip;
        float sonVurulma = -100f;

        /// <summary>1 right after a bomb hit, fading to 0.</summary>
        public float Siddet { get; private set; }
        /// <summary>Angle the view was turned by in the last frame (degrees).</summary>
        public float SonAci { get; private set; }
        /// <summary>Strength used in the last frame, with the setting in it (0 … 1).</summary>
        public float SonGuc { get; private set; }
        public int SarsintiSayisi { get; private set; }

        void Awake() => takip = GetComponent<TakipKamerasi>();

        void OnEnable()
        {
            if (yuk != null) yuk.BombaBirakildi += BombaBirakildi;
            if (ucakSagligi != null) ucakSagligi.CanDegisti += Vuruldu;
        }

        void OnDisable()
        {
            if (yuk != null) yuk.BombaBirakildi -= BombaBirakildi;
            if (ucakSagligi != null) ucakSagligi.CanDegisti -= Vuruldu;
        }

        void BombaBirakildi(Bomba b) => b.Patlayinca += (_, __) => { if (this != null && Patlama.SonHasar > 0) Sars(bombaSiddeti); };

        void Vuruldu(int _)
        {
            if (Time.time - sonVurulma < vurulmaAraligi) return;
            sonVurulma = Time.time;
            Sars(vurulmaSiddeti);
        }

        /// <summary>Starts a tremble (the stronger one wins while another is fading).</summary>
        public void Sars(float siddet)
        {
            Siddet = Mathf.Max(Siddet, Mathf.Clamp01(siddet));
            SarsintiSayisi++;
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;   // paused: the follow camera does not reset the rotation either
            SonAci = 0f;
            float k = SonGuc = Siddet * Siddet * OyunAyarlari.Sarsinti;
            Siddet = Mathf.MoveTowards(Siddet, 0f, sonme * Time.deltaTime);
            if (k <= 1e-4f || !takip.isActiveAndEnabled) return;
            float t = Time.time * frekans;
            float G(float y) => Mathf.Clamp(Mathf.PerlinNoise(t, y) * 2f - 1f, -1f, 1f);
            Quaternion q = Quaternion.Euler(G(0.5f) * enCokAci * k, G(7.5f) * enCokAci * k, G(13.5f) * enCokAci * k);
            transform.rotation *= q;
            SonAci = Quaternion.Angle(Quaternion.identity, q);
        }
    }
}
