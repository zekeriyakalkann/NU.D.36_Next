using System;
using System.Collections.Generic;
using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 10 (Düşman Hattı): the mind of a guard fighter. Worksheet: five states that change while playing —
    /// Devriye (patrol over the landing) → Tespit (noticed something: turns there and looks) → Takip (chases the player it
    /// sees) → Ateş (the player is in its sights) → Geri çekil (low health: leaves the fight, circles over the ships).
    /// <list type="bullet">
    /// <item>It sees only inside a cone ahead of the nose (<see cref="gorusMenzili"/>, ±<see cref="gorusKonisi"/>) and only
    /// along a free line of sight: mountains and rocks (<see cref="engel"/>) hide the player (the Lab 5 radar rule).</item>
    /// <item>Out of sight for <see cref="kayipSuresi"/> s the track is lost: it searches where it last saw the player, then
    /// patrols again.</item>
    /// <item>It hears the player's guns within <see cref="isitmeYaricapi"/> m, as late as the sound needs, and turns there.</item>
    /// </list>
    /// <see cref="DusmanUcagi"/> flies the aircraft and fires; with this component on it, it asks here where to go. Without it
    /// (Bölüm 4) it behaves as before.
    /// </summary>
    [RequireComponent(typeof(DusmanUcagi))]
    public class AvciAkli : MonoBehaviour
    {
        public enum Hal { Devriye, Tespit, Takip, Ates, GeriCekil }

        /// <summary>What the aircraft should do in this step.</summary>
        public struct Karar
        {
            public Vector3 Yon;
            /// <summary>Set in Takip and Ateş.</summary>
            public Transform Hedef;
            public Vector3 Nisan;
            public bool AtesSerbest;
        }

        [Header("Görüş")]
        [SerializeField, Min(50f)] float gorusMenzili = 1400f;
        [Tooltip("Half angle of the vision cone ahead of the nose (degrees).")]
        [SerializeField, Range(5f, 90f)] float gorusKonisi = 45f;
        [Tooltip("Layers that block the line of sight (terrain, rocks).")]
        [SerializeField] LayerMask engel;
        [Tooltip("Seconds the player must be in sight before the chase starts.")]
        [SerializeField, Min(0f)] float tespitSuresi = 1.2f;
        [Tooltip("Seconds without sight after which the track is lost.")]
        [SerializeField, Min(0f)] float kayipSuresi = 1.5f;
        [Tooltip("Seconds it searches at the last known place or at a sound before it patrols again.")]
        [SerializeField, Min(0f)] float aramaSuresi = 8f;
        [Header("İşitme")]
        [SerializeField, Min(0f)] float isitmeYaricapi = 1200f;
        [SerializeField, Min(1f)] float sesHizi = 343f;
        [Header("Can")]
        [Tooltip("At or below this share of its health it leaves the fight.")]
        [SerializeField, Range(0f, 1f)] float cekilmeOrani = 0.5f;
        [Header("Uçuş")]
        [Tooltip("Breaks away for a few seconds when closer than this to the player.")]
        [SerializeField, Min(10f)] float siyrilmaMesafesi = 220f;
        [SerializeField, Min(0.5f)] float siyrilmaSuresi = 4f;
        [Tooltip("Patrol: half extents (x, z) of the crossing pattern over the bay.")]
        [SerializeField] Vector2 devriyeYarimBoyu = new Vector2(550f, 700f);
        [Tooltip("Withdrawn: radius and height of the circle over the ships.")]
        [SerializeField, Min(50f)] float siginakYaricapi = 260f;
        [SerializeField, Min(50f)] float siginakYuksekligi = 170f;

        DusmanUcagi ucak;
        UcusKontrol oyuncu;
        Makineli oyuncuSilahi;
        Func<Vector3> siginak;
        Vector3 devriyeMerkezi, iz, siyrilmaYonu;
        float devriyeYuksekligi, korumaYaricapi, halZamani, gorulme, sonGorme = -100f, siyrilmaBitis, sonSes = -100f;
        int devriyeSirasi, taraf = 1;
        bool kuruldu;
        readonly Queue<(float varis, Vector3 yer)> sesler = new Queue<(float, Vector3)>();

        public Hal Simdiki { get; private set; } = Hal.Devriye;
        /// <summary>Old state, new state.</summary>
        public event Action<Hal, Hal> HalDegisti;
        /// <summary>The player is in the cone, in range and not hidden right now.</summary>
        public bool Goruyor { get; private set; }
        /// <summary>Where it last saw or heard the player.</summary>
        public Vector3 Iz => iz;
        public int DuyulanSes { get; private set; }
        public float GorusMenzili => gorusMenzili;
        public float GorusKonisi => gorusKonisi;
        public float IsitmeYaricapi => isitmeYaricapi;
        public float CekilmeOrani => cekilmeOrani;
        public LayerMask Engel => engel;

        public static string Ad(Hal h) => h switch
        {
            Hal.Devriye => "DEVRİYE",
            Hal.Tespit => "TESPİT",
            Hal.Takip => "TAKİP",
            Hal.Ates => "ATEŞ",
            _ => "GERİ ÇEKİL",
        };

        /// <summary>Hands it the player, the guarded area and the point to withdraw to (set by <see cref="KorumaUcuslari"/>).</summary>
        public void Kur(UcusKontrol hedef, Vector3 merkez, float yukseklik, float korumaR, int sira, Func<Vector3> siginakNoktasi)
        {
            DinlemeyiBirak();
            oyuncu = hedef;
            oyuncuSilahi = hedef != null ? hedef.GetComponent<Makineli>() : null;
            devriyeMerkezi = merkez;
            devriyeYuksekligi = yukseklik;
            korumaYaricapi = korumaR;
            devriyeSirasi = sira % 2 * 2;   // two fighters fly opposite halves of the pattern
            taraf = sira % 2 == 0 ? 1 : -1;
            siginak = siginakNoktasi;
            kuruldu = true;
            if (isActiveAndEnabled) Dinle();
        }

        void Awake() => ucak = GetComponent<DusmanUcagi>();
        void OnEnable() => Dinle();
        void OnDisable() => DinlemeyiBirak();
        void Dinle() { if (oyuncuSilahi != null) oyuncuSilahi.AtesEdildi += AtesDuyuldu; }
        void DinlemeyiBirak() { if (oyuncuSilahi != null) oyuncuSilahi.AtesEdildi -= AtesDuyuldu; }

        public void Basla() => HalAyarla(Hal.Devriye);

        void HalAyarla(Hal h)
        {
            halZamani = Time.time;
            if (h == Simdiki) return;
            Hal eski = Simdiki;
            Simdiki = h;
            HalDegisti?.Invoke(eski, h);
        }

        /// <summary>The vision rule: range, cone round the nose, free line of sight.</summary>
        public static bool Gorebilir(Vector3 goz, Vector3 ileri, Vector3 hedef, float menzil, float yarimAci, LayerMask engel)
        {
            Vector3 d = hedef - goz;
            return d.sqrMagnitude <= menzil * menzil && Vector3.Angle(ileri, d) <= yarimAci && !Radar.GorusEngelliMi(goz, hedef, engel);
        }

        /// <summary>The player's guns fired: the sound is heard inside the radius, after distance / speed of sound.</summary>
        void AtesDuyuldu(Mermi _)
        {
            if (oyuncu == null || Time.time - sonSes < 0.25f) return;
            float d = Vector3.Distance(transform.position, oyuncu.transform.position);
            if (d > isitmeYaricapi) return;
            sonSes = Time.time;
            sesler.Enqueue((Time.time + d / sesHizi, oyuncu.transform.position));
        }

        /// <summary>One step of thinking, called by the aircraft before it moves.</summary>
        public Karar Dusun(Vector3 p, Vector3 ileri)
        {
            var k = new Karar { Yon = ileri };
            if (!kuruldu) return k;
            float simdi = Time.time;

            Goruyor = OyuncuVar(out Vector3 op) && Gorebilir(p, ileri, op, gorusMenzili, gorusKonisi, engel);
            if (Goruyor)
            {
                sonGorme = simdi;
                iz = op;
            }
            bool duydu = false;
            while (sesler.Count > 0 && sesler.Peek().varis <= simdi)
            {
                Vector3 yer = sesler.Dequeue().yer;
                if (Goruyor || (Simdiki != Hal.Devriye && Simdiki != Hal.Tespit)) continue;   // busy or already sees it
                iz = yer;
                duydu = true;
                DuyulanSes++;
            }

            Saglik s = ucak.Saglik;
            if (s != null && s.BaslangicCani > 0 && s.Can <= s.BaslangicCani * cekilmeOrani && Simdiki != Hal.GeriCekil)
                HalAyarla(Hal.GeriCekil);

            switch (Simdiki)
            {
                case Hal.Devriye:
                    if (Goruyor || duydu) { gorulme = 0f; HalAyarla(Hal.Tespit); }
                    break;
                case Hal.Tespit:
                    if (duydu) halZamani = simdi;
                    if (Goruyor)
                    {
                        gorulme += Time.deltaTime;
                        halZamani = simdi;
                        if (gorulme >= tespitSuresi) HalAyarla(Hal.Takip);
                    }
                    else
                    {
                        gorulme = 0f;
                        bool vardi = simdi >= siyrilmaBitis && (iz - p).sqrMagnitude < 150f * 150f;
                        if (vardi || simdi - halZamani > aramaSuresi) HalAyarla(Hal.Devriye);
                    }
                    break;
                case Hal.Takip:
                case Hal.Ates:
                    if (simdi - sonGorme > kayipSuresi) { gorulme = 0f; HalAyarla(Hal.Tespit); }
                    break;
            }

            switch (Simdiki)
            {
                case Hal.Devriye:
                    k.Yon = DevriyeYonu(p);
                    break;
                case Hal.Tespit:
                    k.Yon = simdi < siyrilmaBitis ? siyrilmaYonu : (iz - p).normalized;
                    break;
                case Hal.Takip:
                case Hal.Ates:
                    if (simdi < siyrilmaBitis) { k.Yon = siyrilmaYonu; break; }
                    if ((iz - p).sqrMagnitude < siyrilmaMesafesi * siyrilmaMesafesi)
                    {
                        siyrilmaBitis = simdi + siyrilmaSuresi;
                        Vector3 yatay = new Vector3(ileri.x, 0f, ileri.z).normalized;
                        siyrilmaYonu = (Quaternion.Euler(0f, taraf * 35f, 0f) * yatay + Vector3.up * 0.45f).normalized;
                        taraf = -taraf;
                        HalAyarla(Hal.Takip);
                        k.Yon = siyrilmaYonu;
                        break;
                    }
                    if (Goruyor)
                    {
                        k.Hedef = oyuncu.transform;
                        k.Nisan = Tank.OncuNokta(p, op, oyuncu.HizVektoru, ucak.MermiHizi);
                        k.Yon = (k.Nisan - p).normalized;
                        bool nisanda = DusmanUcagi.AtisMenzilinde(p, ileri, k.Nisan, ucak.Koni, ucak.Menzil);
                        if (nisanda) HalAyarla(Hal.Ates);
                        else if (Simdiki == Hal.Ates && simdi - halZamani > 0.6f) HalAyarla(Hal.Takip);
                        k.AtesSerbest = Simdiki == Hal.Ates;
                    }
                    else
                        k.Yon = (iz - p).normalized;
                    break;
                case Hal.GeriCekil:
                    k.Yon = SiginakYonu(p);
                    break;
            }
            return k;
        }

        /// <summary>The player flies and is inside the guarded radius.</summary>
        bool OyuncuVar(out Vector3 yer)
        {
            yer = Vector3.zero;
            if (oyuncu == null || !oyuncu.enabled) return false;
            yer = oyuncu.transform.position;
            float dx = yer.x - devriyeMerkezi.x, dz = yer.z - devriyeMerkezi.z;
            return dx * dx + dz * dz <= korumaYaricapi * korumaYaricapi;
        }

        /// <summary>Corner i of the patrol: two legs along the beach joined by diagonals, so the cone sweeps the whole bay.</summary>
        public Vector3 DevriyeNoktasi(int i)
        {
            float x = i == 0 || i == 3 ? -1f : 1f, z = i % 2 == 0 ? -1f : 1f;   // (−,−) → (+,+) → (+,−) → (−,+)
            return devriyeMerkezi + new Vector3(x * devriyeYarimBoyu.x, devriyeYuksekligi, z * devriyeYarimBoyu.y);
        }

        Vector3 DevriyeYonu(Vector3 p)
        {
            Vector3 d = DevriyeNoktasi(devriyeSirasi) - p;
            if (d.x * d.x + d.z * d.z < 200f * 200f)
            {
                devriyeSirasi = (devriyeSirasi + 1) % 4;
                d = DevriyeNoktasi(devriyeSirasi) - p;
            }
            return d.normalized;
        }

        /// <summary>Towards a point 40° further round the circle over the ships.</summary>
        Vector3 SiginakYonu(Vector3 p)
        {
            Vector3 m = siginak != null ? siginak() : devriyeMerkezi;
            Vector3 r = new Vector3(p.x - m.x, 0f, p.z - m.z);
            if (r.sqrMagnitude < 1f) r = Vector3.right;
            Vector3 q = Quaternion.Euler(0f, 40f, 0f) * r.normalized * siginakYaricapi;
            return (new Vector3(m.x + q.x, m.y + siginakYuksekligi, m.z + q.z) - p).normalized;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Goruyor ? Color.green : Color.yellow;
            Vector3 p = transform.position;
            for (int i = 0; i < 12; i++)
            {
                Vector3 kenar = Quaternion.AngleAxis(i * 30f, transform.forward) * (Quaternion.AngleAxis(gorusKonisi, transform.up) * transform.forward);
                Gizmos.DrawLine(p, p + kenar * gorusMenzili);
            }
            Gizmos.color = new Color(0.4f, 0.7f, 1f);
            Gizmos.DrawWireSphere(p, isitmeYaricapi);
        }
    }
}
