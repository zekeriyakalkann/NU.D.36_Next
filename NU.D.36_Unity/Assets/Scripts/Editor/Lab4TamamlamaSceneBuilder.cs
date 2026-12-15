using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace NU36.Editor
{
    /// <summary>
    /// Completes Rota04Hud with the parts of the Hafta 4 worksheet that were missing: landing points, target markers with edge
    /// arrows, the "+100" text, and the speed strip with the take-off speed. Edits only Rota04Hud, in place; re-runnable (its own
    /// HUD objects are replaced). Batch mode: -executeMethod NU36.Editor.Lab4TamamlamaSceneBuilder.Apply
    /// </summary>
    public static class Lab4TamamlamaSceneBuilder
    {
        // Worksheet values (PuanCuzdani: inisPuani, hasarsizPuani; prompt 04: take-off speed).
        public const int InisPuani = 30;
        public const int HasarsizPuani = 40;
        public const float KalkisHizi = 26f;
        public const int BolmeSayisi = 25;   // 2 m/s each, so that 26 m/s falls between two segments
        const float SeritBoyu = 400f, SeritEni = 30f;
        const string IsaretAdi = "HedefIsaretleri", PuanAdi = "PuanYazilari", SeritAdi = "HizSeridi", KalkisAdi = "KalkisMetni";

        [MenuItem("NU36/Lab 4/Complete Rota04Hud (Worksheet Items)")]
        public static void Apply()
        {
            bool ok = false;
            string message;
            try { message = Uygula(); ok = true; }
            catch (System.Exception e) { message = e.ToString(); }
            if (ok) Debug.Log($"[NU36 Lab4 Tamamlama] {message}");
            else Debug.LogError($"[NU36 Lab4 Tamamlama] {message}");
            if (Application.isBatchMode)
                EditorApplication.Exit(ok ? 0 : 1);
        }

        static string Uygula()
        {
            var scene = EditorSceneManager.OpenScene(Lab4HudSceneBuilder.ScenePath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject ucak = roots.Single(g => g.GetComponent<UcusKontrol>() != null);
            GameObject oyun = roots.Single(g => g.name == "Oyun");
            GameObject hud = roots.Single(g => g.name == "HUD");
            Camera kamera = roots.Single(g => g.GetComponent<TakipKamerasi>() != null).GetComponent<Camera>();
            var ucus = ucak.GetComponent<UcusKontrol>();
            var algilayici = ucak.GetComponent<InisAlgilayici>();
            var yonetici = oyun.GetComponent<GorevYoneticisi>();
            var cuzdan = oyun.GetComponent<PuanCuzdani>();
            Transform kok = hud.transform.Find("Kok");

            cuzdan.InisPuani = InisPuani;
            cuzdan.TemizInisPuani = HasarsizPuani;
            yonetici.Cuzdan = cuzdan;
            algilayici.KalkisHizi = KalkisHizi;

            foreach (Transform t in hud.GetComponentsInChildren<Transform>(true)
                         .Where(t => t != null && (t.name == IsaretAdi || t.name == PuanAdi || t.name == SeritAdi || t.name == KalkisAdi)).ToArray())
                if (t != null)
                    Object.DestroyImmediate(t.gameObject);

            // Markers: the whole canvas, first child = drawn under the frame, the dials and the texts.
            RectTransform isaretKok = Dikdortgen(IsaretAdi, hud.transform);
            isaretKok.anchorMin = Vector2.zero;
            isaretKok.anchorMax = Vector2.one;
            isaretKok.offsetMin = isaretKok.offsetMax = Vector2.zero;
            isaretKok.SetAsFirstSibling();
            var isaret = isaretKok.gameObject.AddComponent<HudHedefIsaretleri>();
            isaret.Yonetici = yonetici;
            isaret.Ucak = ucak.transform;
            isaret.Kamera = kamera;
            isaret.Sayfa = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/hedef-isaretleri.png")
                ?? throw new System.Exception("hedef-isaretleri.png is missing.");

            // "+100": starts above the centre, clear of the end panel.
            RectTransform puanKok = Dikdortgen(PuanAdi, hud.transform);
            puanKok.anchoredPosition = new Vector2(0f, 170f);
            puanKok.sizeDelta = Vector2.zero;
            puanKok.gameObject.AddComponent<HudPuanYazisi>().Cuzdan = cuzdan;

            SeridiKur(hud.transform, kok, ucus, algilayici, yonetici);

            foreach (Object o in new Object[] { cuzdan, yonetici, algilayici, isaret })
                EditorUtility.SetDirty(o);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.Exception("Saving Rota04Hud failed.");
            return $"Rota04Hud: landing {InisPuani}+{HasarsizPuani}, markers, score text, speed strip (take-off {KalkisHizi} m/s).";
        }

        static void SeridiKur(Transform hud, Transform kok, UcusKontrol ucus, InisAlgilayici algilayici, GorevYoneticisi yonetici)
        {
            // Left of the throttle plate (centre x 1850, y 330 from the top), same height as its slot.
            RectTransform serit = Dikdortgen(SeritAdi, kok);
            serit.anchorMin = serit.anchorMax = Vector2.zero;
            serit.anchoredPosition = new Vector2(1752f, 1080f - 330f);
            serit.sizeDelta = new Vector2(SeritEni + 16f, SeritBoyu + 16f);
            Renk(serit, new Color32(0xB0, 0x8D, 0x57, 0xFF));
            RectTransform yuva = Dikdortgen("Yuva", serit);
            yuva.sizeDelta = new Vector2(SeritEni + 6f, SeritBoyu + 6f);
            Renk(yuva, new Color32(0x2B, 0x2A, 0x26, 0xFF));

            float adim = SeritBoyu / BolmeSayisi;
            var bolmeler = new Image[BolmeSayisi];
            for (int i = 0; i < BolmeSayisi; i++)
            {
                RectTransform b = Dikdortgen($"Bolme_{i:00}", yuva);
                b.sizeDelta = new Vector2(SeritEni, adim - 3f);
                b.anchoredPosition = new Vector2(0f, -SeritBoyu / 2f + (i + 0.5f) * adim);
                bolmeler[i] = Renk(b, HudHizSeridi.SonukRenk);
            }

            var bilesen = serit.gameObject.AddComponent<HudHizSeridi>();
            float esikY = -SeritBoyu / 2f + KalkisHizi / bilesen.Azami * SeritBoyu;
            RectTransform cizgi = Dikdortgen("KalkisEsigi", serit);
            cizgi.sizeDelta = new Vector2(SeritEni + 30f, 5f);
            cizgi.anchoredPosition = new Vector2(0f, esikY);
            Renk(cizgi, new Color32(0xD2, 0x4A, 0x32, 0xFF));

            Text baslik = HudYazi.Yap("Baslik", serit, 22, new Vector2(80f, 28f));
            baslik.text = "HIZ";
            baslik.rectTransform.anchoredPosition = new Vector2(0f, SeritBoyu / 2f + 26f);
            Text esik = HudYazi.Yap("EsikYazisi", serit, 20, new Vector2(110f, 48f));
            esik.text = $"KALKIŞ\n{KalkisHizi:0} m/s";
            esik.alignment = TextAnchor.MiddleRight;
            esik.rectTransform.anchoredPosition = new Vector2(-SeritEni / 2f - 75f, esikY);

            Text kalkis = HudYazi.Yap(KalkisAdi, hud, 34, new Vector2(1000f, 44f));
            kalkis.rectTransform.anchorMin = kalkis.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            kalkis.rectTransform.anchoredPosition = new Vector2(0f, -124f);
            kalkis.enabled = false;

            bilesen.Kur(ucus, algilayici, yonetici, bolmeler, kalkis);
            EditorUtility.SetDirty(bilesen);
        }

        static RectTransform Dikdortgen(string ad, Transform ust)
        {
            var r = (RectTransform)new GameObject(ad, typeof(RectTransform)).transform;
            r.SetParent(ust, false);
            return r;
        }

        static Image Renk(RectTransform r, Color c)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.color = c;
            i.raycastTarget = false;
            return i;
        }
    }
}
