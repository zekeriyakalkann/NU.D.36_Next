using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace NU36.Editor
{
    /// <summary>
    /// Lab 11 (Hafta 11, Kokpit): the cockpit of Bölüm 5, in the Bölüm 5 scene itself (user decision: work in the scene
    /// concerned). Edits only that scene; re-runnable: what it built before is replaced.
    /// <list type="bullet">
    /// <item>HUD: the lines in the middle of the screen move to the top and bottom edges, the doubled task line goes, gun sight
    /// in the view, "ARKANDA AVCI" line above the bottom edge;</item>
    /// <item>"Kokpit": the warning (<see cref="ArkaUyarisi"/>) with its sound source, the music (<see cref="Muzik"/>);</item>
    /// <item>main camera: <see cref="EkranSarsintisi"/>.</item>
    /// </list>
    /// Run it again after a Lab 9 rebuild (and after Lab 10's Apply). Batch mode: -executeMethod NU36.Editor.Lab11SceneBuilder.Apply
    /// </summary>
    public static class Lab11SceneBuilder
    {
        public const string KokAdi = "Kokpit", NisangahAdi = "Nisangah", UyariAdi = "Arkada Avci";
        public const string MuzikYolu = "Assets/Bolum5/Sesler/determined_pursuit_loop.ogg";

        [MenuItem("NU36/Lab 11/Apply Kokpit To Bolum5")]
        public static void Apply()
        {
            bool ok = false;
            string message;
            try { message = Uygula(); ok = true; }
            catch (System.Exception e) { message = e.ToString(); }
            if (ok) Debug.Log($"[NU36 Lab11] {message}");
            else Debug.LogError($"[NU36 Lab11] {message}");
            if (Application.isBatchMode)
                EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Ayarla(Object o, System.Action<SerializedObject> ayarla)
        {
            var so = new SerializedObject(o);
            ayarla(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Yerlestir(Text t, Vector2 capa, Vector2 konum, Vector2 boyut, int yaziBoyu, TextAnchor hiza)
        {
            RectTransform r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = capa;
            r.anchoredPosition = konum;
            r.sizeDelta = boyut;
            t.fontSize = yaziBoyu;
            t.alignment = hiza;
        }

        static AudioClip MuzikYukle()
        {
            if (AssetImporter.GetAtPath(MuzikYolu) is not AudioImporter ai)
                throw new System.Exception($"Asset missing: {MuzikYolu}");
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.Streaming)
            {
                s.loadType = AudioClipLoadType.Streaming;   // a 108 s piece: read from disk while it plays
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                ai.defaultSampleSettings = s;
                ai.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(MuzikYolu);
        }

        static string Uygula()
        {
            AudioClip parca = MuzikYukle();
            var scene = EditorSceneManager.OpenScene(Lab9SceneBuilder.ScenePath, OpenSceneMode.Single);
            T Tek<T>() where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).Single();
            foreach (GameObject g in scene.GetRootGameObjects().Where(g => g.name == KokAdi).ToArray())
                Object.DestroyImmediate(g);

            var ucus = Tek<UcusKontrol>();
            var hud = Tek<Bolum5Hud>();
            foreach (Transform t in hud.GetComponentsInChildren<Transform>(true).Where(t => t.name == NisangahAdi || t.name == UyariAdi).ToArray())
                Object.DestroyImmediate(t.gameObject);
            Text Metin(string ad) => hud.GetComponentsInChildren<Text>(true).Single(t => t.name == ad);

            // ---- nothing but the gun sight in the middle: messages to the top edge, warnings above the bottom edge ----
            Metin("Gorev").gameObject.SetActive(false);   // the same line stands in the top left block
            Yerlestir(Metin("Bildirim"), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(680f, 44f), 30, TextAnchor.UpperCenter);
            Text uyari = Metin("Uyari");
            Yerlestir(uyari, new Vector2(0.5f, 0f), new Vector2(0f, 240f), new Vector2(1100f, 40f), 26, TextAnchor.LowerCenter);
            Text arkada = Object.Instantiate(uyari, uyari.transform.parent);
            arkada.name = UyariAdi;
            arkada.text = ArkaUyarisi.Yazi;
            arkada.color = new Color(1f, 0.22f, 0.16f);
            arkada.fontStyle = FontStyle.Bold;
            Yerlestir(arkada, new Vector2(0.5f, 0f), new Vector2(0f, 184f), new Vector2(1100f, 48f), 38, TextAnchor.LowerCenter);
            arkada.transform.SetSiblingIndex(uyari.transform.GetSiblingIndex() + 1);
            Text halka = Metin("Oncu Halka");
            halka.text = "(       )";   // the sight goes into the lead ring; a cross of its own would be a second sight

            var isaretKoku = (RectTransform)halka.transform.parent;
            var nisangah = new GameObject(NisangahAdi, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            nisangah.gameObject.layer = hud.gameObject.layer;
            nisangah.rectTransform.SetParent(isaretKoku, false);
            nisangah.rectTransform.sizeDelta = new Vector2(64f, 64f);
            nisangah.raycastTarget = false;
            nisangah.gameObject.SetActive(false);
            Ayarla(hud, so =>
            {
                so.FindProperty("gorevMetni").objectReferenceValue = null;
                so.FindProperty("nisangah").objectReferenceValue = nisangah;
            });

            // ---- warning, music ----------------------------------------------------------------------------------------
            var kok = new GameObject(KokAdi);
            var uyariGo = new GameObject("Arka Uyarisi", typeof(AudioSource));
            uyariGo.transform.SetParent(kok.transform, false);
            uyariGo.GetComponent<AudioSource>().playOnAwake = false;
            Ayarla(uyariGo.AddComponent<ArkaUyarisi>(), so =>
            {
                so.FindProperty("ucus").objectReferenceValue = ucus;
                so.FindProperty("koruma").objectReferenceValue = Tek<KorumaUcuslari>();
                so.FindProperty("gorev").objectReferenceValue = Tek<KartalGecidiGorevi>();
                so.FindProperty("metin").objectReferenceValue = arkada;
            });
            var muzikGo = new GameObject("Muzik", typeof(AudioSource));
            muzikGo.transform.SetParent(kok.transform, false);
            muzikGo.GetComponent<AudioSource>().playOnAwake = false;
            Ayarla(muzikGo.AddComponent<Muzik>(), so => so.FindProperty("parca").objectReferenceValue = parca);

            // ---- shake -------------------------------------------------------------------------------------------------------
            var takip = Tek<TakipKamerasi>();
            if (!takip.TryGetComponent(out EkranSarsintisi sarsinti)) sarsinti = takip.gameObject.AddComponent<EkranSarsintisi>();
            Ayarla(sarsinti, so =>
            {
                so.FindProperty("yuk").objectReferenceValue = ucus.GetComponent<BombaYuku>();
                so.FindProperty("ucakSagligi").objectReferenceValue = ucus.GetComponent<Saglik>();
            });

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.Exception($"Saving {scene.path} failed.");
            AssetDatabase.SaveAssets();
            return $"{scene.path}: gun sight, warning behind, shake, music {parca.name} ({parca.length:F0} s).";
        }
    }
}
