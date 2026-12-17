using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 8 (2026-11-11, user: "uçağın sesi de yok"): the project had no audio at all. Sounds are synthesised in code at
    /// first use (no downloaded files, no licences): a rifle-calibre shot, a cannon shot and an explosion. Deterministic
    /// noise (fixed seed). <see cref="Cal"/> plays a clip at a point (3D, with distance roll-off).
    /// </summary>
    public static class SesBankasi
    {
        const int Hz = 44100;
        static AudioClip mermi, top, patlama, uyari;
        static AudioSource onizleme;

        /// <summary>Lab 12: a source that plays one clip; free again after <see cref="Bitis"/>.</summary>
        sealed class Kaynak { public AudioSource Ses; public float Bitis; }
        static readonly System.Collections.Generic.Dictionary<AudioClip, System.Collections.Generic.List<Kaynak>> kaynaklar =
            new System.Collections.Generic.Dictionary<AudioClip, System.Collections.Generic.List<Kaynak>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Baslat() => kaynaklar.Clear();

        /// <summary>Lab 12: a finished source of this clip, or a new one. The sources go with the scene.</summary>
        static Kaynak BosKaynak(AudioClip klip)
        {
            if (!kaynaklar.TryGetValue(klip, out var liste))
                kaynaklar[klip] = liste = new System.Collections.Generic.List<Kaynak>();
            for (int i = liste.Count - 1; i >= 0; i--)
            {
                if (liste[i].Ses == null) liste.RemoveAt(i);
                else if (NesneHavuzu.Etkin && Time.time >= liste[i].Bitis) return liste[i];
            }
            var yeni = new Kaynak { Ses = new GameObject("Ses " + klip.name).AddComponent<AudioSource>() };
            liste.Add(yeni);
            return yeni;
        }

        public static AudioClip Mermi => mermi ??= Uret("Mermi", 0.12f, 1, (t, r) =>
            (r() * 2f - 1f) * Mathf.Exp(-t / 0.018f) * 0.9f + Mathf.Sin(2f * Mathf.PI * 150f * t) * Mathf.Exp(-t / 0.03f) * 0.6f);

        public static AudioClip Top => top ??= Uret("Top", 0.7f, 2, (t, r) =>
            (r() * 2f - 1f) * Mathf.Exp(-t / 0.06f) * 0.8f + Mathf.Sin(2f * Mathf.PI * 62f * t) * Mathf.Exp(-t / 0.16f) * 0.9f);

        public static AudioClip Patlama => patlama ??= Uret("Patlama", 2.2f, 3, (t, r) =>
            (r() * 2f - 1f) * Mathf.Exp(-t / 0.45f) * (t < 0.02f ? t / 0.02f : 1f) + Mathf.Sin(2f * Mathf.PI * 38f * t) * Mathf.Exp(-t / 0.35f) * 0.8f);

        /// <summary>Lab 11: warning horn, two short tones (880 and 660 Hz) with soft edges.</summary>
        public static AudioClip Uyari => uyari ??= Uret("Uyari", 0.34f, 4, (t, r) =>
        {
            float yerel = t % 0.17f, f = t < 0.17f ? 880f : 660f;
            float zarf = Mathf.Clamp01(yerel / 0.008f) * Mathf.Clamp01((0.15f - yerel) / 0.02f);
            float w = 2f * Mathf.PI * f * t;
            return (Mathf.Sin(w) + 0.35f * Mathf.Sin(3f * w) + 0.15f * Mathf.Sin(5f * w)) * zarf;
        });

        /// <summary>Lab 11: one warning tone at the effects volume, also while the game is paused (settings page).</summary>
        public static void Onizle()
        {
            if (!Application.isPlaying) return;
            if (onizleme == null)
            {
                onizleme = new GameObject("Ses Onizleme").AddComponent<AudioSource>();
                onizleme.ignoreListenerPause = true;
                onizleme.spatialBlend = 0f;
            }
            onizleme.PlayOneShot(Uyari, 0.7f * OyunAyarlari.EfektSesi);
        }

        /// <summary>Builds a mono clip: <paramref name="f"/>(t, random) per sample, then a one-pole low-pass for weight.</summary>
        static AudioClip Uret(string ad, float sure, int tohum, System.Func<float, System.Func<float>, float> f)
        {
            int n = Mathf.CeilToInt(sure * Hz);
            var veri = new float[n];
            var rnd = new System.Random(tohum);
            System.Func<float> r = () => (float)rnd.NextDouble();
            float onceki = 0f, enCok = 1e-4f;
            for (int i = 0; i < n; i++)
            {
                float x = f(i / (float)Hz, r);
                onceki += (x - onceki) * (ad == "Mermi" || ad == "Uyari" ? 0.55f : 0.22f);
                veri[i] = onceki;
                enCok = Mathf.Max(enCok, Mathf.Abs(onceki));
            }
            for (int i = 0; i < n; i++) veri[i] = veri[i] / enCok * 0.9f;
            var c = AudioClip.Create(ad, n, 1, Hz, false);
            c.SetData(veri, 0);
            return c;
        }

        /// <summary>Plays <paramref name="klip"/> at <paramref name="nokta"/> (3D). Returns the source (used again later).</summary>
        public static AudioSource Cal(AudioClip klip, Vector3 nokta, float ses = 1f, float enAz = 15f, float enCok = 900f, float perde = 1f)
        {
            Kaynak k = BosKaynak(klip);
            AudioSource a = k.Ses;
            a.transform.position = nokta;
            a.clip = klip;
            a.volume = ses * OyunAyarlari.EfektSesi;
            a.pitch = perde;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = enAz;
            a.maxDistance = enCok;
            a.dopplerLevel = 0f;
            a.Play();
            float sure = klip.length / Mathf.Max(0.1f, perde) + 0.1f;
            k.Bitis = Time.time + sure;
            if (!NesneHavuzu.Etkin) Object.Destroy(a.gameObject, sure);   // as before Lab 12 (measurement)
            return a;
        }
    }
}
