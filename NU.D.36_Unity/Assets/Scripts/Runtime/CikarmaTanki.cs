using System;
using System.Collections.Generic;
using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 9 (Bölüm 5): a tank carried by a landing ship (worksheet: "gemiden yalnız araç iniyor"). It rides on the well deck
    /// until the ship releases it, then drives off:
    /// <list type="number">
    /// <item>along the deck to the bow (slowly) and down the ramp, pitched with it; where the ramp meets the surf the water
    /// splashes;</item>
    /// <item>onto the wet sand — out of the water, it has landed (<see cref="KarayaCikti"/>, the worksheet's count);</item>
    /// <item>up the beach and inland to its place in the assembly area like a vehicle: it speeds up, steers in curves towards
    /// each point, follows the ground (pitch and roll from the slope) and raises dust; it slows down and stops at its
    /// spot.</item>
    /// </list>
    /// Lab 10: on land it finds its own way (<see cref="KiyiYolu"/>) round rocks and wrecks, plans again when a new obstacle
    /// (<see cref="YolEngeli"/>) lies on the way, gives way to other tanks, and is an obstacle itself once parked.
    /// Unarmed: the worksheet only counts the landing. No crew model.
    /// </summary>
    public class CikarmaTanki : MonoBehaviour
    {
        public enum Durum { Gemide, Iniyor, Karada, Park }

        [Tooltip("Speeds (m/s): along the deck, down the ramp, on land; acceleration (m/s²).")]
        [SerializeField, Min(0.5f)] float guverteHizi = 3.5f;
        [SerializeField, Min(0.5f)] float rampaHizi = 2.2f;
        [SerializeField, Min(0.5f)] float karaHizi = 6f;
        [SerializeField, Min(0.1f)] float ivme = 2f;
        [Tooltip("Steering rate on land (°/s).")]
        [SerializeField, Min(5f)] float donusHizi = 40f;
        [Tooltip("Dust behind the tracks on land (child, world simulation space).")]
        [SerializeField] ParticleSystem toz;
        [Tooltip("Water splash where the tank leaves the ramp into the surf (prefab, removes itself).")]
        [SerializeField] GameObject sicramaOn;

        /// <summary>Radius of a parked tank as an obstacle; distance at which a tank waits for the one ahead.</summary>
        const float ParkYaricapi = 3f, YolVermeMesafesi = 13f;
        static readonly List<CikarmaTanki> yuruyenler = new List<CikarmaTanki>();
        static int sonrakiNo;
        int no, yolSurumu;
        float sonrakiKontrol;

        Vector3[] yol = new Vector3[0];
        int sira, karaSirasi;
        float yon, hiz, egim, yatma;

        public Durum Simdiki { get; private set; } = Durum.Gemide;
        public bool KaradaMi => Simdiki == Durum.Karada || Simdiki == Durum.Park;
        public float Hiz => hiz;
        public float KaraHizi => karaHizi;
        /// <summary>Pitch of the hull (°, nose down positive), smoothed.</summary>
        public float Egim => egim;
        public bool TozCikiyor => toz != null && toz.emission.enabled;
        /// <summary>The planned way (from the landing point on) and how often it was planned.</summary>
        public IReadOnlyList<Vector3> Yol => yol;
        public int PlanSayisi { get; private set; }
        public event Action<CikarmaTanki> KarayaCikti;

        void Awake()
        {
            if (toz != null)
            {
                var e = toz.emission;
                e.enabled = false;
            }
        }

        /// <summary>
        /// Starts unloading through <paramref name="noktalar"/> (world): points up to <paramref name="kara"/> are followed in a
        /// straight line (deck edge, ramp tip, wet sand); reaching <paramref name="kara"/> is the landing; the rest is driven
        /// over the ground. Point 1 is taken as the ramp tip (splash).
        /// </summary>
        public void IndirmeyeBasla(Vector3[] noktalar, int kara)
        {
            if (Simdiki != Durum.Gemide) return;
            yol = noktalar;
            karaSirasi = Mathf.Clamp(kara, 0, noktalar.Length - 1);
            sira = 0;
            hiz = 0.5f;
            transform.SetParent(null, true);
            // Off the ship: a body of its own so its colliders move as a kinematic body, not as moved static colliders.
            if (!TryGetComponent(out Rigidbody rb))
            {
                rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            yon = transform.eulerAngles.y;
            egim = 0f;
            no = sonrakiNo++;
            Simdiki = Durum.Iniyor;
            if (toz != null) toz.Play(true);
        }

        void OnDisable() => yuruyenler.Remove(this);

        /// <summary>Plans the way from <paramref name="p"/> to the last point; a straight line when there is no way.</summary>
        void YolPlanla(Vector3 p)
        {
            Vector3 son = yol[yol.Length - 1];
            List<Vector3> y = KiyiYolu.Bul(p, son);
            if (y == null || y.Count == 0)
            {
                Debug.LogWarning($"[CikarmaTanki] {name}: no way to the assembly area, drives straight");
                y = new List<Vector3> { son };
            }
            yol = y.ToArray();
            sira = 0;
            karaSirasi = -1;
            yolSurumu = YolEngeli.Surum;
            PlanSayisi++;
        }

        /// <summary>When obstacles have appeared or gone since the plan: plans again if the rest of the way is blocked.</summary>
        void YoluKontrolEt(Vector3 p)
        {
            if (yolSurumu == YolEngeli.Surum || Time.time < sonrakiKontrol) return;
            sonrakiKontrol = Time.time + 0.3f;
            yolSurumu = YolEngeli.Surum;
            Vector3 a = p;
            for (int i = sira; i < yol.Length; i++)
            {
                if (!KiyiYolu.DuzYolAcik(a, yol[i])) { YolPlanla(p); return; }
                a = yol[i];
            }
        }

        /// <summary>Another tank drives close ahead: the one behind waits; where two ways cross, the later one.</summary>
        bool YolVer(Vector3 p, Vector3 ileri)
        {
            foreach (CikarmaTanki t in yuruyenler)
            {
                if (t == this || t == null) continue;
                Vector3 d = t.transform.position - p;
                d.y = 0f;
                if (d.sqrMagnitude > YolVermeMesafesi * YolVermeMesafesi || Vector3.Angle(ileri, d) > 55f) continue;
                if (t.no < no || Vector3.Angle(ileri, t.transform.forward) < 60f) return true;
            }
            return false;
        }

        void Update()
        {
            if (Time.deltaTime > 0f) Adim(Time.deltaTime);
        }

        static float Zemin(Vector3 p) => ZeminOlcer.Yukseklik(p.x, p.z);

        /// <summary>One step of the drive (public for tests).</summary>
        public void Adim(float dt)
        {
            if (Simdiki == Durum.Gemide || Simdiki == Durum.Park || sira >= yol.Length)
                return;
            Vector3 p = transform.position;
            float k = 1f - Mathf.Exp(-6f * dt);

            if (sira <= karaSirasi)
            {
                // Deck, ramp, out of the surf: straight lines, pitched along the way.
                float istenen = sira == 0 ? guverteHizi : rampaHizi;
                hiz = Mathf.MoveTowards(hiz, istenen, ivme * dt);
                Vector3 d = yol[sira] - p;
                float adim = hiz * dt;
                Vector3 yatay = new Vector3(d.x, 0f, d.z);
                if (yatay.sqrMagnitude > 0.01f)
                    yon = Mathf.MoveTowardsAngle(yon, Mathf.Atan2(yatay.x, yatay.z) * Mathf.Rad2Deg, 120f * dt);
                float hedefEgim = d.sqrMagnitude > 0.01f ? -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg : 0f;   // nose down on the ramp
                egim = Mathf.Lerp(egim, hedefEgim, k);
                if (d.magnitude <= adim)
                {
                    p = yol[sira];
                    if (sira == 1) Sicrat(p);
                    if (sira == karaSirasi)
                    {
                        Simdiki = Durum.Karada;
                        KarayaCikti?.Invoke(this);
                        yuruyenler.Add(this);
                        YolPlanla(p);
                    }
                    else
                        sira++;
                }
                else
                    p += d.normalized * adim;
                yatma = Mathf.Lerp(yatma, 0f, k);
            }
            else
            {
                // On land: a vehicle steering towards the next point, slowing for the last one.
                YoluKontrolEt(p);
                Vector3 hedef = yol[sira];
                Vector3 d = new Vector3(hedef.x - p.x, 0f, hedef.z - p.z);
                bool son = sira == yol.Length - 1;
                float mesafe = d.magnitude;
                if (d.sqrMagnitude > 0.01f)
                    yon = Mathf.MoveTowardsAngle(yon, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, donusHizi * dt);
                float istenen = son ? Mathf.Min(karaHizi, 0.6f * mesafe) : karaHizi;
                // Slow down in a sharp turn.
                float aci = Mathf.Abs(Mathf.DeltaAngle(yon, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg));
                istenen *= Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(20f, 90f, aci));
                Vector3 ileri = Quaternion.Euler(0f, yon, 0f) * Vector3.forward;
                if (YolVer(p, ileri)) istenen = 0f;
                hiz = Mathf.MoveTowards(hiz, istenen, (istenen < hiz ? 2f : 1f) * ivme * dt);
                p += ileri * (hiz * dt);
                if (mesafe < (son ? 0.6f : 5f))
                {
                    sira++;
                    if (sira >= yol.Length)
                    {
                        Simdiki = Durum.Park;
                        hiz = 0f;
                        yuruyenler.Remove(this);
                        YolEngeli.Ekle(gameObject, ParkYaricapi);
                    }
                }
                // Sit on the ground: height under the centre, pitch and roll from the slope under the tracks.
                Vector3 sag = Quaternion.Euler(0f, yon, 0f) * Vector3.right;
                p.y = Zemin(p);
                float on = Zemin(p + ileri * 3f), arka = Zemin(p - ileri * 3f);
                float sg = Zemin(p + sag * 1.7f), sl = Zemin(p - sag * 1.7f);
                egim = Mathf.Lerp(egim, -Mathf.Atan2(on - arka, 6f) * Mathf.Rad2Deg, k);
                yatma = Mathf.Lerp(yatma, Mathf.Atan2(sg - sl, 3.4f) * Mathf.Rad2Deg, k);
            }

            if (toz != null)
            {
                var e = toz.emission;
                e.enabled = KaradaMi && Simdiki != Durum.Park && hiz > 1f;
            }
            transform.SetPositionAndRotation(p, Quaternion.Euler(egim, yon, yatma));
        }

        void Sicrat(Vector3 p)
        {
            if (sicramaOn != null && p.y < 0.8f)
                NesneHavuzu.Al(sicramaOn, new Vector3(p.x, Mathf.Max(p.y, 0f), p.z), Quaternion.identity);
        }
    }
}
