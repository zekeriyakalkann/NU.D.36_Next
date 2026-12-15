using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace NU36.Editor
{
    /// <summary>
    /// Gives Rota05 an airspeed dial that covers its aircraft (30–90 m/s): face printed 0–100 m/s instead of the Lab 4 face
    /// (0–50). Edits only Rota05, in place; re-runnable. Batch mode: -executeMethod NU36.Editor.Lab5HizKadrani.Apply
    /// </summary>
    public static class Lab5HizKadrani
    {
        public const string Klasor = "Assets/Lab5/UI";
        public const string KadranYolu = Klasor + "/hiz-kadrani-100.png";
        public const string KadranKaynagi = "../Exports/Lab5_UI/hiz-kadrani-100.png";   // from the Unity project folder
        public const float KadranAzami = 100f;

        [MenuItem("NU36/Lab 5/Set Airspeed Dial 0-100 (Rota05)")]
        public static void Apply()
        {
            bool ok = false;
            string message;
            try { message = Uygula(); ok = true; }
            catch (System.Exception e) { message = e.ToString(); }
            if (ok) Debug.Log($"[NU36 Lab5 Kadran] {message}");
            else Debug.LogError($"[NU36 Lab5 Kadran] {message}");
            if (Application.isBatchMode)
                EditorApplication.Exit(ok ? 0 : 1);
        }

        static string Uygula()
        {
            Texture2D yuz = Yukle();
            var scene = EditorSceneManager.OpenScene(Lab5SceneBuilder.ScenePath, OpenSceneMode.Single);
            HudGosterge hiz = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<HudGosterge>(true)).Single(g => g.Kaynak == HudKaynak.Hiz);
            var resim = hiz.GetComponent<RawImage>();
            resim.texture = yuz;
            resim.uvRect = new Rect(0f, 0f, 1f, 1f);
            hiz.Azami = KadranAzami;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.Exception("Saving Rota05 failed.");
            return $"Airspeed dial 0–{KadranAzami:F0} m/s set in {scene.path}.";
        }

        static Texture2D Yukle()
        {
            if (!File.Exists(KadranYolu))
            {
                string kaynak = Path.GetFullPath(KadranKaynagi);
                if (!File.Exists(kaynak))
                    throw new System.Exception("Dial face missing: " + kaynak + " (Blender: build_ui_assets.py -- lab5_speed Exports/Lab5_UI)");
                Directory.CreateDirectory(Klasor);
                File.Copy(kaynak, KadranYolu);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(KadranYolu);
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 512;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(KadranYolu);
        }
    }
}
