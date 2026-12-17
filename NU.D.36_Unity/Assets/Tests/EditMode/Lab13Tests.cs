using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NU36.Tests
{
    /// <summary>Lab 13 (Hafta 13 "Sortie Tamam"): version, credits against the asset register, and the ethics check of every
    /// scene in the build → Logs/lab13/etik_denetim.txt.</summary>
    public class Lab13Tests
    {
        [Test]
        public void Version_AndReleaseNote_Agree()
        {
            StringAssert.IsMatch(@"^\d+\.\d+\.\d+$", PlayerSettings.bundleVersion);
            string not = File.ReadAllText("../Documentation/SURUM_NOTU.md");
            StringAssert.Contains("Sürüm " + PlayerSettings.bundleVersion, not);
            foreach (string bolum in new[] { "Eklenenler", "Düzeltilenler", "Bilinen hatalar", "Etik karar" }) StringAssert.Contains("## " + bolum, not);
            StringAssert.IsMatch(@"\d{2}\.\d{2}\.\d{4}", not);
        }

        [Test]
        public void Credits_NameEveryReadyMadeAsset_OfTheRegister()
        {
            string kayit = File.ReadAllText("Assets/VARLIKLAR.md");
            string kunye = string.Join("\n", Kunye.Hazirlar.Select(v => v.Baslik + " " + v.Alt));
            foreach (Kunye.Varlik v in Kunye.Hazirlar)
            {
                Assert.IsNotEmpty(v.Yapimci);
                Assert.IsNotEmpty(v.Lisans);
                foreach (string kisi in v.Yapimci.Split(',').Select(k => Regex.Replace(k, @"\(.*\)|poly\.pizza.*", "").Trim()).Where(k => k.Length > 0))
                    StringAssert.Contains(kisi, kayit, v.Ad + " in VARLIKLAR.md");
            }
            // Every source named in the register's tables is on the page.
            foreach (string kaynak in new[] { "Modular Train", "Animated Tanks", "Ultimate Nature Pack", "Gilang Romadhan", "Poly Haven", "Emma_MA", "CC BY 3.0" })
            {
                StringAssert.Contains(kaynak, kayit);
                StringAssert.Contains(kaynak, kunye);
            }
            // Every model, sound and downloaded texture in the project belongs to a row of the register.
            foreach (string yol in Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories).Select(y => y.Replace('\\', '/'))
                         .Where(y => Regex.IsMatch(y, @"\.(fbx|ogg|wav|mp3|jpg|hdr|exr|ttf|otf|glb|obj)$", RegexOptions.IgnoreCase)))
            {
                if (yol == "Assets/Models/NU_D_36.fbx" || yol == "Assets/Lab7/Textures/Arazi_Renk.jpg") continue;   // our own
                string ad = Regex.Replace(Path.GetFileNameWithoutExtension(yol), @"_(diff|nor_gl)_2k$|_loop$", "");
                string kok = Regex.Replace(ad, @"_\d$", "");
                Assert.IsTrue(kayit.Contains(ad) || kayit.Contains(kok), yol + " is not in VARLIKLAR.md");
            }
            Debug.Log("[Lab13] built-in font: " + string.Join(", ", MenuArayuzu.Yazi.fontNames));
        }

        // ---- 1308 -----------------------------------------------------------------------------------------------------------------

        static readonly HashSet<string> Insan = new HashSet<string> { "insan", "asker", "pilot", "surucu", "human", "person", "people", "man", "woman", "soldier",
            "crew", "driver", "character", "figure", "civilian", "murettebat", "body_human" };
        static readonly HashSet<string> Sembol = new HashSet<string> { "flag", "bayrak", "arma", "emblem", "insignia", "roundel", "swastika", "cross", "hac",
            "star", "yildiz", "hilal", "crescent", "logo", "eagle", "parti", "party" };
        static readonly HashSet<string> Sivil = new HashSet<string> { "ev", "koy", "okul", "cami", "kilise", "hastane", "house", "village", "church", "school",
            "hospital", "mosque", "sivil", "civil", "apartman", "market" };

        static IEnumerable<string> Sozcukler(string ad) =>
            Regex.Split(Regex.Replace(ad ?? "", "([a-z])([A-Z])", "$1 $2"), @"[^\p{L}]+").Where(s => s.Length > 0)
                .Select(s => s.Replace('ı', 'i').Replace('İ', 'i').ToLowerInvariant().Replace('ö', 'o').Replace('ü', 'u').Replace('ç', 'c').Replace('ş', 's').Replace('ğ', 'g'));

        [Test]
        public void Ethics_NoPeople_NoSymbols_NoCivilianTargets_InAnyScene()
        {
            var b = new StringBuilder("Etik sınır denetimi: derlemedeki her sahne\n");
            var sorun = new List<string>();
            foreach (string yol in EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path))
            {
                EditorSceneManager.OpenScene(yol);
                // Looked at and accepted, as long as these stay true: the marker board on the ammunition post is one plain
                // colour, and the villages of the night mission are scenery that nothing can damage and no mission targets.
                bool Kabul(Transform t)
                {
                    if (t.name == "Bayrak") return t.GetComponent<Renderer>().sharedMaterial is Material m && m.name == "Isaret" && m.mainTexture == null;
                    Transform koy = t;
                    while (koy != null && !Regex.IsMatch(koy.name, @"^Koy \d$")) koy = koy.parent;
                    return koy != null && Regex.IsMatch(t.name, @"^(Koy \d|Ev \d+|Koy Lambasi)$") &&
                           koy.GetComponentInParent<Saglik>() == null && koy.GetComponentsInChildren<MonoBehaviour>(true).All(x => !(x is Saglik || x is Yikilabilir || x is Susturulabilir));
                }
                string sahne = Path.GetFileNameWithoutExtension(yol);
                var adlar = new HashSet<string>();
                var hedefler = new SortedDictionary<string, int>();
                int nesne = 0;
                void Bak(GameObject kok)
                {
                    foreach (Transform t in kok.GetComponentsInChildren<Transform>(true))
                    {
                        nesne++;
                        if (!Kabul(t)) adlar.Add(t.name);
                        if (t.TryGetComponent(out SkinnedMeshRenderer _)) sorun.Add($"{sahne}: {t.name} has a skinned mesh");
                        if (t.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null) adlar.Add(mf.sharedMesh.name);
                        if (t.TryGetComponent(out Renderer r))
                            foreach (Material m in r.sharedMaterials.Where(m => m != null))
                            {
                                adlar.Add(m.name);
                                foreach (int id in m.GetTexturePropertyNameIDs())
                                    if (m.GetTexture(id) is Texture d && d != null) adlar.Add(d.name);
                            }
                        // What a round or bomb can destroy.
                        if (t.GetComponent<Saglik>() != null || t.GetComponent<Yikilabilir>() != null || t.GetComponent<Susturulabilir>() != null)
                        {
                            string ad = Regex.Replace(t.name, @"[\s_]*\(?[\d]+\)?.*$", "");
                            hedefler[ad] = hedefler.TryGetValue(ad, out int n) ? n + 1 : 1;
                        }
                    }
                }
                foreach (GameObject kok in EditorSceneManager.GetActiveScene().GetRootGameObjects()) Bak(kok);
                foreach (GameObject on in EditorUtility.CollectDependencies(EditorSceneManager.GetActiveScene().GetRootGameObjects()).OfType<GameObject>()
                             .Where(g => PrefabUtility.IsPartOfPrefabAsset(g) && g.transform.parent == null).Distinct()) Bak(on);
                foreach (string ad in adlar)
                    foreach (string s in Sozcukler(ad))
                        if (Insan.Contains(s) || Sembol.Contains(s) || Sivil.Contains(s)) sorun.Add($"{sahne}: '{ad}' ({s})");
                b.AppendLine($"\n{sahne}: {nesne} nesne (prefab'larla), {adlar.Count} ayrı ad");
                b.AppendLine("  vurulabilenler: " + (hedefler.Count == 0 ? "yok" : string.Join(", ", hedefler.Select(h => $"{h.Key} ×{h.Value}"))));
            }
            b.AppendLine("\nİnsan, sembol ya da sivil yapı çağrıştıran ad: " + (sorun.Count == 0 ? "yok" : "\n  " + string.Join("\n  ", sorun)));
            Directory.CreateDirectory("../Logs/lab13");
            File.WriteAllText("../Logs/lab13/etik_denetim.txt", b.ToString());
            Assert.IsEmpty(sorun);
        }
    }
}
