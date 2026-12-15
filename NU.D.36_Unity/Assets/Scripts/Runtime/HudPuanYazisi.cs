using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Lab 4, step 08: "+100" rises and fades when points are gained. Listens to <see cref="PuanCuzdani.PuanEklendi"/>,
    /// which carries the gain itself. Fast at first, then slower; fades in the second half.
    /// </summary>
    public class HudPuanYazisi : MonoBehaviour
    {
        [SerializeField] PuanCuzdani cuzdan;
        [SerializeField, Min(0.1f)] float sure = 1.6f;
        [SerializeField] float yukselme = 110f;
        [SerializeField, Min(8)] int yaziBoyu = 64;

        sealed class Yazi { public Text metin; public float gecen, taban; }

        readonly List<Yazi> yazilar = new List<Yazi>();
        bool etkin;

        public PuanCuzdani Cuzdan
        {
            get => cuzdan;
            set { Abone(false); cuzdan = value; if (etkin) Abone(true); }
        }
        public float Sure => sure;
        public int Sayi => yazilar.Count;
        public Text SonYazi => yazilar.Count > 0 ? yazilar[yazilar.Count - 1].metin : null;

        /// <summary>Rise 0..1 at time 0..1 (ease-out).</summary>
        public static float Yukselis(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
        /// <summary>Opacity at time 0..1: full in the first half, then fading to 0.</summary>
        public static float Saydamlik(float t) => 1f - Mathf.InverseLerp(0.5f, 1f, t);

        void OnEnable() { etkin = true; Abone(true); }
        void OnDisable() { etkin = false; Abone(false); }

        void Abone(bool ekle)
        {
            if (cuzdan == null)
                return;
            cuzdan.PuanEklendi -= Goster;
            if (ekle)
                cuzdan.PuanEklendi += Goster;
        }

        void Goster(int miktar)
        {
            // Gains at (almost) the same moment are stacked instead of drawn over each other.
            int ust = 0;
            foreach (Yazi y in yazilar)
                if (y.gecen < 0.35f)
                    ust++;
            Text m = HudYazi.Yap("PuanYazisi", transform, yaziBoyu, new Vector2(400f, 80f));
            m.text = $"+{miktar}";
            var yeni = new Yazi { metin = m, taban = -ust * yaziBoyu * 1.1f };
            yazilar.Add(yeni);
            Yerles(yeni);
        }

        void Update() => Adim(Time.deltaTime);

        public void Adim(float dt)
        {
            for (int i = yazilar.Count - 1; i >= 0; i--)
            {
                Yazi y = yazilar[i];
                y.gecen += dt;
                if (y.gecen >= sure)
                {
                    Destroy(y.metin.gameObject);
                    yazilar.RemoveAt(i);
                }
                else
                    Yerles(y);
            }
        }

        void Yerles(Yazi y)
        {
            float t = y.gecen / sure;
            y.metin.rectTransform.anchoredPosition = new Vector2(0f, y.taban + yukselme * Yukselis(t));
            Color c = y.metin.color;
            c.a = Saydamlik(t);
            y.metin.color = c;
        }
    }
}
