using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NU36.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NU36.Tests
{
    /// <summary>
    /// Lab 11 (Kokpit) in Edit Mode (Documentation/Lab11_Plan.md): HUD layout (TEST-1102), the "behind" rule (TEST-1103),
    /// settings steps (TEST-1108, 1109), the shapes (TEST-1110), no people among the pictures of HUD and menus (TEST-1111).
    /// </summary>
    public class Lab11Tests
    {
        Scene scene;

        [TearDown]
        public void Close()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        GameObject[] Ac()
        {
            scene = EditorSceneManager.OpenScene(Lab9SceneBuilder.ScenePath, OpenSceneMode.Additive);
            return scene.GetRootGameObjects();
        }

        static T[] Hepsi<T>(GameObject[] r) where T : Component => r.SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void Behind_ConeAndRange()
        {
            Vector3 p = new Vector3(100f, 300f, -50f), ileri = Vector3.right;
            bool A(Vector3 d) => ArkaUyarisi.Arkada(p, ileri, p + d, 800f, 50f);
            Assert.IsTrue(A(new Vector3(-400f, 0f, 0f)), "straight behind");
            Assert.IsTrue(A(Quaternion.Euler(0f, 48f, 0f) * Vector3.left * 600f), "inside the edge");
            Assert.IsFalse(A(Quaternion.Euler(0f, 52f, 0f) * Vector3.left * 600f), "outside the edge");
            Assert.IsFalse(A(new Vector3(400f, 0f, 0f)), "ahead");
            Assert.IsFalse(A(new Vector3(0f, 0f, 300f)), "beside");
            Assert.IsFalse(A(new Vector3(-801f, 0f, 0f)), "too far");
        }

        [Test]
        public void Settings_MusicEffectsShake_AreSeparate_AndCycle()
        {
            Assert.AreEqual(0.75f, OyunAyarlari.SonrakiAdim(OyunAyarlari.SesAdimlari, 1f));
            Assert.AreEqual(1f, OyunAyarlari.SonrakiAdim(OyunAyarlari.SesAdimlari, 0f));
            CollectionAssert.AreEqual(new[] { 1f, 0.5f, 0f }, OyunAyarlari.SarsintiAdimlari, "full, reduced, off");
            Assert.AreEqual(0f, OyunAyarlari.SonrakiAdim(OyunAyarlari.SarsintiAdimlari, 0.5f));
            string[] anahtarlar = { OyunAyarlari.MuzikAnahtari, OyunAyarlari.EfektAnahtari, OyunAyarlari.SesAnahtari, OyunAyarlari.SarsintiAnahtari };
            Assert.AreEqual(4, anahtarlar.Distinct().Count());
            CollectionAssert.IsSubsetOf(new[] { "Muzik", "Efekt", "Sarsinti" }, OyunAyarlari.Liste.Select(a => a.Ad).ToArray());
        }

        /// <summary>Corners of the outline: white pixels of the sprite on a ray from the middle, per direction.</summary>
        static float Uzanim(Texture2D t, float aci)
        {
            int n = t.width;
            float enUzak = 0f;
            for (float r = 0f; r < 1f; r += 0.01f)
            {
                int i = Mathf.FloorToInt((Mathf.Sin(aci * Mathf.Deg2Rad) * r + 1f) * 0.5f * n), j = Mathf.FloorToInt((Mathf.Cos(aci * Mathf.Deg2Rad) * r + 1f) * 0.5f * n);
                if (t.GetPixel(Mathf.Clamp(i, 0, n - 1), Mathf.Clamp(j, 0, n - 1)).a > 0.5f) enUzak = r;
            }
            return enUzak;
        }

        [Test]
        public void Shapes_TriangleAndHexagon_DifferWithoutColour()
        {
            Texture2D ucgen = HudSekil.Ucgen.texture, altigen = HudSekil.Altigen.texture;
            // Hexagon: the same in six directions, longer towards the corners than towards the sides.
            float[] kose = { 90f, 30f, -30f, -90f, 150f, -150f }, yan = { 0f, 60f, 120f, 180f, -60f, -120f };
            foreach (float a in kose) Assert.AreEqual(Uzanim(altigen, 90f), Uzanim(altigen, a), 0.05f, $"hexagon corner {a}");
            foreach (float a in yan) Assert.Less(Uzanim(altigen, a), Uzanim(altigen, 90f) - 0.07f, $"hexagon side {a}");
            // Triangle: a point ahead, narrow at the top, wide at the bottom.
            Assert.Greater(Uzanim(ucgen, 0f), 0.85f);
            Assert.Less(Uzanim(ucgen, 60f), 0.6f);
            // Both keep a dark rim under any tint.
            foreach (Texture2D t in new[] { ucgen, altigen })
            {
                Assert.Greater(t.GetPixel(t.width / 2, t.height / 2).grayscale, 0.95f, "white inside (tinted by the Image)");
                Assert.IsTrue(t.GetPixels().Any(c => c.a > 0.95f && c.grayscale < 0.1f), "dark rim");
            }
            Color.RGBToHSV(HudSekil.DostRengi, out float ton, out float doygun, out _);
            Assert.That(ton * 360f, Is.InRange(15f, 35f), "copper");
            Assert.Greater(doygun, 0.5f);
            Color.RGBToHSV(HudSekil.DusmanRengi, out _, out float griDoygun, out _);
            Assert.Less(griDoygun, 0.1f, "grey");
        }

        [Test]
        public void Scene_HudAtTheEdges_OnlyTheSightInTheMiddle_Wired()
        {
            GameObject[] roots = Ac();
            var hud = Hepsi<Bolum5Hud>(roots).Single();
            var hso = new SerializedObject(hud);
            Assert.IsNotNull(hso.FindProperty("nisangah").objectReferenceValue, "gun sight");
            Assert.IsNull(hso.FindProperty("gorevMetni").objectReferenceValue, "the doubled task line is gone");

            // Anchored positions on the 1920×1080 canvas: nothing but target markers, the sight and the end panel is
            // placed in the middle (the inner 44 % × 44 % of the screen).
            var kok = (RectTransform)hud.transform;
            var orta = new Rect(1920f * 0.28f, 1080f * 0.28f, 1920f * 0.44f, 1080f * 0.44f);
            var yerler = new List<string>();
            foreach (RectTransform r in kok)
            {
                if (!r.gameObject.activeSelf && r.name != Lab11SceneBuilder.UyariAdi && r.name != "Kiyi Kamerasi Paneli") continue;
                if (r.name == "Hedef Isaretleri" || r.name == "Son Paneli") continue;
                if (r.anchorMin != r.anchorMax) continue;
                Vector2 sol = Vector2.Scale(r.anchorMin, new Vector2(1920f, 1080f)) + r.anchoredPosition - Vector2.Scale(r.pivot, r.sizeDelta);
                var alan = new Rect(sol, r.sizeDelta);
                yerler.Add($"{r.name} {alan}");
                Assert.IsFalse(alan.Overlaps(orta), $"{r.name} {alan} lies in the middle of the screen");
            }
            Assert.GreaterOrEqual(yerler.Count, 8, string.Join("; ", yerler));

            var uyari = new SerializedObject(Hepsi<ArkaUyarisi>(roots).Single());
            foreach (string ad in new[] { "ucus", "koruma", "gorev", "metin" })
                Assert.IsNotNull(uyari.FindProperty(ad).objectReferenceValue, ad);
            var sarsinti = Hepsi<EkranSarsintisi>(roots).Single();
            Assert.AreEqual("MainCamera", sarsinti.tag);
            foreach (string ad in new[] { "yuk", "ucakSagligi" })
                Assert.IsNotNull(new SerializedObject(sarsinti).FindProperty(ad).objectReferenceValue, ad);
            var muzik = Hepsi<Muzik>(roots).Single();
            Assert.AreEqual(Lab11SceneBuilder.MuzikYolu, AssetDatabase.GetAssetPath(muzik.Parca));
            Assert.Greater(muzik.Parca.length, 60f);
            Assert.IsNotNull(Hepsi<SavasSesleri>(roots).Single());
            Assert.IsFalse(roots.SelectMany(r => r.GetComponentsInChildren<Component>(true)).Any(c => c == null), "missing script");
        }

        [Test]
        public void HudAndMenuPictures_AreTheKnownOnes_WithoutPeople()
        {
            // Every picture file the HUD and the menus show; each was looked at (Lab11_Implementation.md §3): dial, needle,
            // throttle plate, button sheet, menu background with the aircraft, week previews. A new picture fails here until
            // somebody has looked at it. The other shapes are drawn in code.
            string[] bakilan =
            {
                "Assets/UI/dugme-seti.png", "Assets/UI/menu-arkaplan.png", "Assets/UI/menu-arkaplan-ucus.png", "Assets/UI/gosterge-ibre.png", "Assets/UI/gaz-kolu-plakasi.png",
                "Assets/UI/gaz-kolu-topuz.png", "Assets/Lab7/UI/gece-hiz-kadrani.png",
            };
            GameObject[] roots = Ac();
            var resimler = Hepsi<Image>(roots).Select(i => (Object)i.sprite).Concat(Hepsi<RawImage>(roots).Select(i => (Object)i.texture))
                .Append(Hepsi<DuraklatmaMenusu>(roots).Single().DugmeSeti)
                .Where(o => o != null).Select(AssetDatabase.GetAssetPath).Where(y => y.StartsWith("Assets/")).Distinct().ToArray();
            Assert.IsNotEmpty(resimler);
            CollectionAssert.IsSubsetOf(resimler, bakilan);
            string[] insan = { "pilot", "insan", "yuz", "portre", "face", "person", "human", "soldier", "asker", "murettebat", "crew" };
            foreach (Transform t in Hepsi<Bolum5Hud>(roots).Single().GetComponentsInChildren<Transform>(true))
                Assert.IsFalse(insan.Any(i => t.name.ToLowerInvariant().Contains(i)), t.name);
        }
    }
}
