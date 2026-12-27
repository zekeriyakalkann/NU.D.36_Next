using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NU36
{
    /// <summary>Hafta 6: the grey box is 2.4 km wide and its blocks are up to 200 m, so their shadows must reach further than
    /// the project's setting. Raises shadow distance and edge smoothing while the scene runs and puts them back.</summary>
    public class MaketGolgesi : MonoBehaviour
    {
        [SerializeField, Min(50f)] float golgeMesafesi = 1500f;

        UniversalRenderPipelineAsset boruHatti;
        float eskiGolge;
        int eskiMsaa, eskiCozunurluk;

        void OnEnable()
        {
            if (!Application.isPlaying || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset b)) return;
            boruHatti = b;
            eskiGolge = b.shadowDistance;
            eskiMsaa = b.msaaSampleCount;
            eskiCozunurluk = b.mainLightShadowmapResolution;
            b.shadowDistance = golgeMesafesi;
            if (QualitySettings.GetQualityLevel() == 0) return;
            b.msaaSampleCount = 4;
            b.mainLightShadowmapResolution = 4096;
        }

        void OnDisable()
        {
            if (boruHatti == null) return;
            boruHatti.shadowDistance = eskiGolge;
            boruHatti.msaaSampleCount = eskiMsaa;
            boruHatti.mainLightShadowmapResolution = eskiCozunurluk;
            boruHatti = null;
        }
    }
}
