using UnityEngine;
using UnityEngine.Rendering;

namespace NU36
{
    /// <summary>
    /// Makes the Hafta 2 radar visible in the game: the field of view (half-angle and range of <see cref="Radar"/>) lies on
    /// the ground as a faint sector with range rings and a sweep, green while the target is seen and red while it is not,
    /// and the gun of the emplacement follows a seen target. Reads the radar; never changes it.
    /// </summary>
    [RequireComponent(typeof(Radar))]
    [DefaultExecutionOrder(130)]
    public class RadarGorseli : MonoBehaviour
    {
        [SerializeField] Material malzeme;
        [Tooltip("Turns about the vertical axis (gun carriage).")]
        [SerializeField] Transform kundak;
        [Tooltip("Elevates the barrels; child of the carriage.")]
        [SerializeField] Transform namlu;
        [SerializeField] Color goruyor = new Color(0.42f, 0.95f, 0.50f, 1f), gormuyor = new Color(1f, 0.42f, 0.28f, 1f);
        [SerializeField, Min(1f)] float donusHizi = 70f;

        const int Dilim = 72, Halka = 40;
        static readonly int RenkId = Shader.PropertyToID("_Renk"), MenzilId = Shader.PropertyToID("_Menzil"), YariAciId = Shader.PropertyToID("_YariAci");

        Radar radar;
        MeshRenderer cizici;
        Mesh mesh;
        MaterialPropertyBlock blok;
        Color renk;

        public void Kur(Material m, Transform yeniKundak, Transform yeniNamlu)
        {
            malzeme = m;
            kundak = yeniKundak;
            namlu = yeniNamlu;
        }

        /// <summary>Colour shown now (for tests).</summary>
        public Color Renk => renk;
        public MeshRenderer Alan => cizici;

        void Start()
        {
            radar = GetComponent<Radar>();
            blok = new MaterialPropertyBlock();
            renk = gormuyor;
            var go = new GameObject("Radar Alani") { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            mesh = AlanMeshi();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            cizici = go.AddComponent<MeshRenderer>();
            cizici.sharedMaterial = malzeme;
            cizici.shadowCastingMode = ShadowCastingMode.Off;
            cizici.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }

        // Polar grid draped over the ground; uv = (angle −1..1, distance 0..1).
        Mesh AlanMeshi()
        {
            var k = new Vector3[(Dilim + 1) * (Halka + 1)];
            var uv = new Vector2[k.Length];
            var u = new int[Dilim * Halka * 6];
            for (int j = 0; j <= Halka; j++)
                for (int i = 0; i <= Dilim; i++)
                {
                    int v = j * (Dilim + 1) + i;
                    float o = i * 2f / Dilim - 1f, d = Mathf.Lerp(0.03f, 1f, j / (float)Halka);
                    Vector3 w = transform.position + transform.rotation * Quaternion.Euler(0f, o * radar.YariAci, 0f) * Vector3.forward * (d * radar.Menzil);
                    w.y = Mathf.Max(ManzaraUretici.Yukseklik(w.x, w.z), ManzaraUretici.SuSeviyesi) + 0.45f + d * 0.5f;
                    k[v] = transform.InverseTransformPoint(w);
                    uv[v] = new Vector2(o, d);
                }
            int n = 0;
            for (int j = 0; j < Halka; j++)
                for (int i = 0; i < Dilim; i++)
                {
                    int a = j * (Dilim + 1) + i, b = a + 1, c = a + Dilim + 1, e = c + 1;
                    u[n++] = a; u[n++] = c; u[n++] = e;
                    u[n++] = a; u[n++] = e; u[n++] = b;
                }
            var m = new Mesh { name = "Radar Alani", vertices = k, uv = uv, triangles = u };
            m.RecalculateBounds();
            return m;
        }

        void LateUpdate()
        {
            bool gorur = radar.HedefGorunur;
            renk = Color.Lerp(renk, gorur ? goruyor : gormuyor, 1f - Mathf.Exp(-6f * Time.deltaTime));
            cizici.GetPropertyBlock(blok);
            blok.SetColor(RenkId, renk);
            blok.SetFloat(MenzilId, radar.Menzil);
            blok.SetFloat(YariAciId, radar.YariAci * Mathf.Deg2Rad);
            cizici.SetPropertyBlock(blok);

            if (kundak == null || radar.Hedef == null)
                return;
            // Resting position: along the radar axis, barrels raised a little.
            Vector3 yon = gorur ? radar.Hedef.position - (namlu != null ? namlu.position : kundak.position) : Quaternion.AngleAxis(-22f, transform.right) * transform.forward;
            Vector3 yatay = Vector3.ProjectOnPlane(yon, Vector3.up);
            if (yatay.sqrMagnitude > 0.01f)
                kundak.rotation = Quaternion.RotateTowards(kundak.rotation, Quaternion.LookRotation(yatay), donusHizi * Time.deltaTime);
            if (namlu != null)
            {
                float yukselis = Mathf.Atan2(yon.y, yatay.magnitude) * Mathf.Rad2Deg;
                namlu.localRotation = Quaternion.RotateTowards(namlu.localRotation, Quaternion.Euler(-Mathf.Clamp(yukselis, -3f, 85f), 0f, 0f), donusHizi * Time.deltaTime);
            }
        }
    }
}
