using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NU36.Editor
{
    /// <summary>
    /// TÜM HAFTALAR (D-139, user request 2026-12-11: every week in one menu): writes <see cref="AnaMenu.TumHaftalar"/>
    /// (name, scene, description) into the AnaMenu scene's list and assigns each week's preview picture from
    /// <see cref="OnizlemeKlasoru"/>/&lt;scene&gt;.png (taken by the explicit Play Mode test HaftaOnizlemeKayit; a week
    /// without a picture shows "Önizleme yok"). GÖREVE BAŞLA and the subtitle are not touched. Idempotent.
    /// Batch mode: -executeMethod NU36.Editor.HaftalarMenu.Guncelle
    /// </summary>
    public static class HaftalarMenu
    {
        public const string OnizlemeKlasoru = "Assets/UI/Haftalar";

        public static string OnizlemeYolu(string ad) => $"{OnizlemeKlasoru}/{ad}.png";
        public static string OnizlemeYolu(AnaMenu.Bolum b) => OnizlemeYolu(b.OnizlemeAdi);

        [MenuItem("NU36/Menu/Update TÜM HAFTALAR List")]
        public static void Guncelle()
        {
            int kod = 0;
            try { Debug.Log($"[NU36 Haftalar] {Uygula()}"); }
            catch (System.Exception e) { Debug.LogError($"[NU36 Haftalar] {e}"); kod = 1; }
            if (Application.isBatchMode)
                EditorApplication.Exit(kod);
        }

        /// <summary>Opens AnaMenu, rewrites its week list and saves it (the previously open scenes are not restored).</summary>
        public static string Uygula()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(MenuSceneBuilder.ScenePath, OpenSceneMode.Single);
            AnaMenu menu = Object.FindAnyObjectByType<AnaMenu>();
            if (menu == null)
                throw new System.Exception("AnaMenu component not found in the menu scene.");
            AnaMenu.Bolum[] haftalar = AnaMenu.TumHaftalar();
            var so = new SerializedObject(menu);
            SerializedProperty liste = so.FindProperty("bolumler");
            liste.arraySize = haftalar.Length;
            int resimli = 0;
            for (int i = 0; i < haftalar.Length; i++)
            {
                SerializedProperty e = liste.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("hafta").intValue = haftalar[i].hafta;
                e.FindPropertyRelative("ad").stringValue = haftalar[i].ad;
                e.FindPropertyRelative("sahne").stringValue = haftalar[i].sahne;
                e.FindPropertyRelative("sayfa").stringValue = haftalar[i].sayfa;
                e.FindPropertyRelative("aciklama").stringValue = haftalar[i].aciklama;
                e.FindPropertyRelative("adimlar").stringValue = haftalar[i].adimlar;
                var resim = AssetDatabase.LoadAssetAtPath<Texture2D>(OnizlemeYolu(haftalar[i]));
                e.FindPropertyRelative("onizleme").objectReferenceValue = resim;
                if (resim != null) resimli++;
            }
            var kapak = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuSceneBuilder.KapakYolu);   // D-197: the cover shows the game itself
            if (kapak != null) so.FindProperty("arkaplan").objectReferenceValue = kapak;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.Exception("Saving AnaMenu failed.");
            return $"AnaMenu: TÜM HAFTALAR has {haftalar.Length} weeks, {resimli} with a preview.";
        }
    }

    /// <summary>Week previews: plain UI pictures (no mipmaps, clamped, at most 1024 px).</summary>
    public class HaftaOnizlemePostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string yol = assetPath.Replace('\\', '/');
            bool kapak = yol == MenuSceneBuilder.KapakYolu;
            if (!kapak && !yol.StartsWith(HaftalarMenu.OnizlemeKlasoru + "/"))
                return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = kapak ? 4096 : 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
