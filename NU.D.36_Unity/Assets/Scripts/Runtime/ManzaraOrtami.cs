using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NU36
{
    /// <summary>
    /// Light and air of the scenery in Hafta 2 and 3: hands the haze, ambient light, wind, cloud shadows and dirt tracks to
    /// the NU36/Manzara* shaders, keeps the water surface under the camera, and widens the shadow distance while the scene
    /// runs (the pipeline asset is shared by all weeks, so its values are put back when the scene is left).
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-200)] // before the plants are placed (they keep off the tracks)
    public class ManzaraOrtami : MonoBehaviour
    {
        [Serializable]
        public struct Yol
        {
            public Vector2 bas, son;
            [Tooltip("Half width (m).")] public float genislik;
            [Tooltip("Softness of the edge (m).")] public float kenar;
        }

        [SerializeField] Transform su;
        [SerializeField] Texture2D gurultu;
        [SerializeField] Cubemap yansima;

        [Header("Işık")]
        [SerializeField, ColorUsage(false, true)] Color gok = new Color(0.34f, 0.44f, 0.64f);
        [SerializeField, ColorUsage(false, true)] Color yan = new Color(0.34f, 0.37f, 0.42f);
        [SerializeField, ColorUsage(false, true)] Color zemin = new Color(0.14f, 0.14f, 0.09f);

        [Header("Hava")]
        [SerializeField, ColorUsage(false, true)] Color hava = new Color(0.43f, 0.53f, 0.68f);
        [SerializeField, ColorUsage(false, true)] Color havaGunes = new Color(0.86f, 0.80f, 0.70f);
        [Tooltip("Distance (m) at which the haze at sea level hides 63 %.")]
        [SerializeField, Min(100f)] float gorus = 6200f;
        [Tooltip("Height (m) at which the air is 63 % thinner.")]
        [SerializeField, Min(50f)] float havaYuksekligi = 1100f;

        [Tooltip("Night scene: light and fog come from the scene's RenderSettings every frame (Safak changes them at dawn).")]
        [SerializeField] bool sahneyiIzle;

        [Header("Rüzgâr ve bulut gölgeleri")]
        [SerializeField] Vector2 ruzgarYonu = new Vector2(0.8f, 0.6f);
        [SerializeField, Range(0f, 2f)] float ruzgar = 0.8f;
        [SerializeField, Range(0f, 1f)] float bulutGolgesi = 0.55f;
        [SerializeField, Min(100f)] float bulutBoyutu = 3400f;
        [SerializeField, Min(0f)] float bulutHizi = 14f;

        [Tooltip("Water surface (m) for the wet banks; the water itself follows ManzaraUretici.Su.")]
        [SerializeField] float suSeviyesi = ManzaraUretici.SuSeviyesi;

        [Header("Yollar")]
        [SerializeField] Yol[] yollar = Array.Empty<Yol>();

        [Header("Gölge (sahne süresince)")]
        [SerializeField, Min(10f)] float golgeMesafesi = 380f;
        [SerializeField] int kenarYumusatma = 4;

        const int EnCokYol = 24;
        static readonly int GokId = Shader.PropertyToID("_ManzaraGok"), YanId = Shader.PropertyToID("_ManzaraYan"),
            ZeminId = Shader.PropertyToID("_ManzaraZemin"), HavaRenkId = Shader.PropertyToID("_HavaRenk"),
            HavaGunesId = Shader.PropertyToID("_HavaGunes"), HavaId = Shader.PropertyToID("_Hava"),
            BulutId = Shader.PropertyToID("_BulutGolge"), RuzgarId = Shader.PropertyToID("_Ruzgar"),
            GurultuId = Shader.PropertyToID("_ManzaraGurultu"), YansimaId = Shader.PropertyToID("_ManzaraYansima"),
            YollarId = Shader.PropertyToID("_Yollar"), YolGenislikId = Shader.PropertyToID("_YolGenislik"),
            YolSayisiId = Shader.PropertyToID("_YolSayisi"), SuId = Shader.PropertyToID("_SuSeviyesi"),
            YansimaGunId = Shader.PropertyToID("_YansimaGun");
        const string SadeAnahtari = "_MANZARA_SADE";

        UniversalRenderPipelineAsset boruHatti;
        float eskiGolge;
        int eskiMsaa, eskiCozunurluk;
        Camera kamera;
        float ilkSis = -1f;

        /// <summary>Low quality level: fewer plants, no grass, simpler ground and water.</summary>
        public static bool Sade => QualitySettings.GetQualityLevel() == 0;

        public Color Gok => gok;
        public Color Yan => yan;
        public Color Zemin => zemin;
        public Color Hava => hava;

        /// <summary>Puts light, air and shadow back to the values in this file (used by the scene builder).</summary>
        public void Varsayilan()
        {
            gok = new Color(0.34f, 0.44f, 0.64f);
            yan = new Color(0.34f, 0.37f, 0.42f);
            zemin = new Color(0.14f, 0.14f, 0.09f);
            hava = new Color(0.43f, 0.53f, 0.68f);
            havaGunes = new Color(0.86f, 0.80f, 0.70f);
            gorus = 10500f;
            havaYuksekligi = 1100f;
            bulutGolgesi = 0.55f;
            bulutBoyutu = 3400f;
            golgeMesafesi = 340f;
            kenarYumusatma = 4;
            suSeviyesi = ManzaraUretici.SuSeviyesi;
            sahneyiIzle = false;
        }

        public bool SahneyiIzle { get => sahneyiIzle; set => sahneyiIzle = value; }

        public float SuKotu { get => suSeviyesi; set => suSeviyesi = value; }
        public float Gorus { get => gorus; set => gorus = value; }
        public float HavaYuksekligi { get => havaYuksekligi; set => havaYuksekligi = value; }
        public float BulutGolgesi { get => bulutGolgesi; set => bulutGolgesi = value; }
        public float GolgeMesafesi { get => golgeMesafesi; set => golgeMesafesi = value; }

        /// <summary>Ambient light and air of another time of day (linear HDR colours).</summary>
        public void Isik(Color gokYeni, Color yanYeni, Color zeminYeni, Color havaYeni, Color havaGunesYeni)
        {
            gok = gokYeni; yan = yanYeni; zemin = zeminYeni; hava = havaYeni; havaGunes = havaGunesYeni;
        }

        public Transform Su { get => su; set => su = value; }
        public Texture2D Gurultu { get => gurultu; set => gurultu = value; }
        public Cubemap Yansima { get => yansima; set => yansima = value; }
        public Yol[] Yollar { get => yollar; set => yollar = value; }

        void OnEnable()
        {
            Uygula();
            if (Application.isPlaying)
                BoruHattiAyarla();
        }

        void OnDisable()
        {
            BoruHattiGeriAl();
            Shader.SetGlobalVector(HavaId, Vector4.zero); // scenes without this scenery: no haze from it
            Shader.SetGlobalInteger(YolSayisiId, 0);
            Shader.SetGlobalVector(YansimaGunId, Vector4.zero);
        }

        void OnValidate() { if (isActiveAndEnabled) Uygula(); }

        /// <summary>Hands every value to the shaders.</summary>
        public void Uygula()
        {
            Shader.SetGlobalVector(GokId, gok);       // HDR colours typed in linear values
            Shader.SetGlobalVector(YanId, yan);
            Shader.SetGlobalVector(ZeminId, zemin);
            Shader.SetGlobalVector(HavaRenkId, hava);
            Shader.SetGlobalVector(HavaGunesId, havaGunes);
            Shader.SetGlobalVector(HavaId, new Vector4(1f / gorus, 1f / havaYuksekligi, 0f, 0f));
            Vector2 r = ruzgarYonu.normalized;
            Shader.SetGlobalVector(RuzgarId, new Vector4(r.x, r.y, ruzgar, 0f));
            if (gurultu != null) Shader.SetGlobalTexture(GurultuId, gurultu);
            if (yansima != null) Shader.SetGlobalTexture(YansimaId, yansima);

            var y = new Vector4[EnCokYol];
            var g = new Vector4[EnCokYol];
            int n = Mathf.Min(yollar.Length, EnCokYol);
            BitkiOrtusu.Yollar = new Vector4[n];
            BitkiOrtusu.YolGenisligi = new float[n];
            for (int i = 0; i < n; i++)
            {
                y[i] = new Vector4(yollar[i].bas.x, yollar[i].bas.y, yollar[i].son.x, yollar[i].son.y);
                g[i] = new Vector4(yollar[i].genislik, Mathf.Max(0.05f, yollar[i].kenar), 0f, 0f);
                BitkiOrtusu.Yollar[i] = y[i];
                BitkiOrtusu.YolGenisligi[i] = yollar[i].genislik;
            }
            Shader.SetGlobalVectorArray(YollarId, y);
            Shader.SetGlobalVectorArray(YolGenislikId, g);
            Shader.SetGlobalInteger(YolSayisiId, n);
            Shader.SetGlobalFloat(SuId, suSeviyesi);
            BulutlariKaydir();
            Shader.SetGlobalVector(YansimaGunId, Vector4.zero);
            if (sahneyiIzle) SahneyiAl();
        }

        /// <summary>The scene's own ambient light and exponential-squared fog for the scenery shaders; as the fog brightens at dawn
        /// the water reflects the brighter sky instead of the baked night.</summary>
        void SahneyiAl()
        {
            Shader.SetGlobalVector(GokId, RenderSettings.ambientSkyColor.linear);
            Shader.SetGlobalVector(YanId, RenderSettings.ambientEquatorColor.linear);
            Shader.SetGlobalVector(ZeminId, RenderSettings.ambientGroundColor.linear);
            Color sis = RenderSettings.fogColor.linear;
            Shader.SetGlobalVector(HavaRenkId, sis);
            Shader.SetGlobalVector(HavaGunesId, sis);
            Shader.SetGlobalVector(HavaId, new Vector4(0f, 0f, 0f, RenderSettings.fog ? RenderSettings.fogDensity : 0f));
            float isik = sis.grayscale;
            if (ilkSis < 0f || !Application.isPlaying) ilkSis = isik;
            Color gun = sis * 0.55f + RenderSettings.ambientSkyColor.linear * 0.45f;
            gun.a = Mathf.Clamp01((isik - ilkSis) / 0.08f);
            Shader.SetGlobalVector(YansimaGunId, gun);
        }

        void BulutlariKaydir()
        {
            Vector2 k = ruzgarYonu.normalized * (-bulutHizi * (Application.isPlaying ? Time.timeSinceLevelLoad : 0f));
            Shader.SetGlobalVector(BulutId, new Vector4(k.x, k.y, 1f / bulutBoyutu, bulutGolgesi));
        }

        void BoruHattiAyarla()
        {
            BoruHattiGeriAl();
            if (Sade) Shader.EnableKeyword(SadeAnahtari);
            else Shader.DisableKeyword(SadeAnahtari);
            boruHatti = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (boruHatti == null)
                return;
            eskiGolge = boruHatti.shadowDistance;
            eskiMsaa = boruHatti.msaaSampleCount;
            eskiCozunurluk = boruHatti.mainLightShadowmapResolution;
            boruHatti.shadowDistance = Sade ? 120f : golgeMesafesi;
            if (!Sade)
            {
                boruHatti.msaaSampleCount = kenarYumusatma;
                boruHatti.mainLightShadowmapResolution = 4096;
            }
        }

        void BoruHattiGeriAl()
        {
            if (boruHatti == null)
                return;
            boruHatti.shadowDistance = eskiGolge;
            boruHatti.msaaSampleCount = eskiMsaa;
            boruHatti.mainLightShadowmapResolution = eskiCozunurluk;
            boruHatti = null;
        }

        void LateUpdate()
        {
            if (Application.isPlaying && boruHatti != GraphicsSettings.currentRenderPipeline)
                BoruHattiAyarla(); // the graphics setting was changed in the pause menu
            BulutlariKaydir();
            if (sahneyiIzle) SahneyiAl();
            if (su == null)
                return;
            if (kamera == null)
                kamera = Camera.main;
            if (kamera == null)
                return;
            Vector3 k = kamera.transform.position;
            su.position = new Vector3(k.x, ManzaraUretici.Su, k.z);
        }
    }
}
