using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace NU36
{
    /// <summary>
    /// Life on the NU.D.36 model (Hafta 1–3): the propeller turns about its hub and blurs into a disc, and ailerons, elevator
    /// and rudder move about their hinges with the measured rotation of the aircraft, so it works for the automatic flight of
    /// Hafta 2 and the pilot's flight of Hafta 3 alike. Only transforms and materials of the instance change; the geometry of
    /// the protected model stays as it is. The hinge lines are measured from the meshes by the scene builder.
    /// </summary>
    [DefaultExecutionOrder(150)] // after flight and bank
    public class UcakGorseli : MonoBehaviour
    {
        public enum Is { Kanatcik, Irtifa, Istikamet }

        [Serializable]
        public struct Yuzey
        {
            public Transform parca;
            public Is gorev;
            [Tooltip("Point on the hinge line, in the part's own space.")] public Vector3 mentese;
            [Tooltip("Direction of the hinge line, in the part's own space.")] public Vector3 eksen;
            [Tooltip("Largest deflection (degrees); the sign gives the side.")] public float azami;
        }

        [SerializeField] Transform model;
        [Header("Pervane")]
        [SerializeField] Transform pervane;
        [Tooltip("Middle of the hub in the propeller's own space.")]
        [SerializeField] Vector3 gobek;
        [SerializeField] Material diskMalzemesi;
        [Tooltip("Blade material while the disc is shown (draws nothing).")]
        [SerializeField] Material gorunmez;
        [SerializeField, Min(0.1f)] float pervaneYaricapi = 1.05f;
        [SerializeField] float rolantiDevri = 700f, tamDevir = 2100f;
        [Header("Kumanda yüzeyleri")]
        [SerializeField] Yuzey[] yuzeyler = Array.Empty<Yuzey>();
        [SerializeField, Min(0.1f)] float yumusatma = 9f;

        UcusKontrol ucus;
        MeshRenderer pervaneCizici, disk;
        Material[] kanatli, kanatsiz;
        MaterialPropertyBlock blok;
        static readonly int DevirId = Shader.PropertyToID("_Devir");
        float aci, diskAcisi, devir;
        Quaternion oncekiRotasyon;
        Vector3 pervaneYeri;
        Vector3[] yerler = Array.Empty<Vector3>(); // where the parts stand in the model
        Vector3 oran; // smoothed pitch, yaw and roll rate, −1..1

        public Transform Model { get => model; set => model = value; }
        public Yuzey[] Yuzeyler => yuzeyler;
        public float Devir => devir;
        public Vector3 Gobek => gobek;

        public void Kur(Transform yeniModel, Transform yeniPervane, Vector3 yeniGobek, float yaricap, Material disk_, Material gizli, Yuzey[] y)
        {
            model = yeniModel;
            pervane = yeniPervane;
            gobek = yeniGobek;
            pervaneYaricapi = yaricap;
            diskMalzemesi = disk_;
            gorunmez = gizli;
            yuzeyler = y;
        }

        void Awake()
        {
            ucus = GetComponent<UcusKontrol>();
            blok = new MaterialPropertyBlock();
            devir = HedefDevir;
            if (model != null)
                oncekiRotasyon = model.rotation;
            yerler = new Vector3[yuzeyler.Length];
            for (int i = 0; i < yerler.Length; i++)
                if (yuzeyler[i].parca != null)
                    yerler[i] = yuzeyler[i].parca.localPosition;
            if (pervane != null)
                pervaneYeri = pervane.localPosition;
            if (pervane == null || !pervane.TryGetComponent(out pervaneCizici))
                return;
            kanatli = pervaneCizici.sharedMaterials;
            kanatsiz = (Material[])kanatli.Clone();
            for (int i = 0; i < kanatsiz.Length; i++)
                if (kanatsiz[i] != null && kanatsiz[i].name.Contains("Wood")) // the blades; the hub stays
                    kanatsiz[i] = gorunmez;
            DiskKur();
        }

        // Created at run time, so the scene still holds exactly the parts of the model.
        void DiskKur()
        {
            if (diskMalzemesi == null)
                return;
            var go = new GameObject("Pervane Diski") { layer = pervane.gameObject.layer };
            go.transform.SetParent(pervane.parent, false);
            go.transform.localPosition = pervaneYeri + gobek;
            const int n = 48;
            var k = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var u = new int[n * 3];
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                uv[i + 1] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                k[i + 1] = uv[i + 1] * pervaneYaricapi;
                u[i * 3] = 0;
                u[i * 3 + 1] = i + 1;
                u[i * 3 + 2] = (i + 1) % n + 1;
            }
            var mesh = new Mesh { name = "Pervane Diski", vertices = k, uv = uv, triangles = u };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            disk = go.AddComponent<MeshRenderer>();
            disk.sharedMaterial = diskMalzemesi;
            disk.shadowCastingMode = ShadowCastingMode.Off;
            disk.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (disk != null)
                Destroy(disk.GetComponent<MeshFilter>().sharedMesh);
        }

        float HedefDevir => Mathf.Lerp(rolantiDevri, tamDevir, ucus != null ? ucus.GazOrani : 0.65f);

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (model == null || dt <= 0f)
                return;

            if (pervane != null)
            {
                devir = Mathf.MoveTowards(devir, HedefDevir, 900f * dt);
                aci = Mathf.Repeat(aci - devir * 6f * dt, 360f); // clockwise seen from the cockpit
                Quaternion q = Quaternion.AngleAxis(aci, Vector3.forward);
                pervane.localRotation = q;
                pervane.localPosition = pervaneYeri + gobek - q * gobek;
                bool bulanik = devir > 420f && disk != null;
                if (pervaneCizici != null)
                    pervaneCizici.sharedMaterials = bulanik ? kanatsiz : kanatli;
                if (disk != null)
                {
                    disk.enabled = bulanik;
                    // The smear drifts slowly: at the true speed it would only flicker from frame to frame.
                    diskAcisi = Mathf.Repeat(diskAcisi - devir * 0.05f * dt, 360f);
                    blok.SetFloat(DevirId, diskAcisi * Mathf.Deg2Rad);
                    disk.SetPropertyBlock(blok);
                }
            }

            // Rotation of this frame in the aircraft's own axes, relative to the rates of full stick in Hafta 3.
            Quaternion fark = Quaternion.Inverse(oncekiRotasyon) * model.rotation;
            oncekiRotasyon = model.rotation;
            // For small angles the vector part is half the turn; ToAngleAxis drops the tiny steps of a high frame rate.
            Vector3 donus = new Vector3(fark.x, fark.y, fark.z) * (fark.w < 0f ? -2f : 2f) * Mathf.Rad2Deg;
            Vector3 hiz = donus.magnitude > 25f ? Vector3.zero : donus / dt; // a jump is not a manoeuvre
            var hedef = new Vector3(Mathf.Clamp(hiz.x / 55f, -1f, 1f), Mathf.Clamp(hiz.y / 30f, -1f, 1f), Mathf.Clamp(hiz.z / 90f, -1f, 1f));
            oran = Vector3.Lerp(oran, hedef, 1f - Mathf.Exp(-yumusatma * dt));

            for (int i = 0; i < yuzeyler.Length; i++)
            {
                Yuzey y = yuzeyler[i];
                if (y.parca == null)
                    continue;
                float o = y.gorev == Is.Irtifa ? oran.x : y.gorev == Is.Istikamet ? oran.y : oran.z;
                Quaternion q = Quaternion.AngleAxis(o * y.azami, y.eksen);
                y.parca.localRotation = q;
                y.parca.localPosition = yerler[i] + y.mentese - q * y.mentese;
            }
        }
    }
}
