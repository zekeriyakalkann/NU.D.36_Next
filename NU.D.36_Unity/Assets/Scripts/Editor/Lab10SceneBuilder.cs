using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using H = NU36.KartalGecidiHaritasi;

namespace NU36.Editor
{
    /// <summary>
    /// Lab 10 (Hafta 10, Düşman Hattı): gives the enemies of Bölüm 5 their minds, in the Bölüm 5 scene itself (user decision:
    /// no new scene). Edits only that scene; re-runnable: what it built before is replaced.
    /// <list type="bullet">
    /// <item>fighters: <see cref="AvciAkli"/> on the six guard aircraft, 120 health (so the withdrawal can be seen);</item>
    /// <item>fleet: layout from a seed, the steel beach obstacles rebuilt along the whole beach (cleared before each berth);</item>
    /// <item>"Dusman Hatti": rocks and burnt-out tanks behind the beach to drive round, three rock stacks in the bay to hide
    /// behind;</item>
    /// <item>HUD: the lines with the enemies' states and the seed.</item>
    /// </list>
    /// Batch mode: -executeMethod NU36.Editor.Lab10SceneBuilder.Apply
    /// </summary>
    public static class Lab10SceneBuilder
    {
        public const string KokAdi = "Dusman Hatti", EngelKokAdi = "Kumsal Engelleri", MetinAdi = "Dusman Durumu";
        public const int AvciCani = 120, KayaSayisi = 18, EnkazSayisi = 4;

        /// <summary>Rock stacks in the bay: place, base radius, height. Clear of the ships' ways (berths |z| ≤ 617, way out ≤ 770).</summary>
        public static readonly (Vector2 yer, float yaricap, float boy)[] Kayaliklar =
        {
            (new Vector2(1950f, -1080f), 85f, 170f), (new Vector2(2650f, 1060f), 95f, 190f), (new Vector2(3150f, -1150f), 80f, 150f),
        };

        [MenuItem("NU36/Lab 10/Apply Dusman Hatti To Bolum5")]
        public static void Apply()
        {
            bool ok = false;
            string message;
            try { message = Uygula(); ok = true; }
            catch (System.Exception e) { message = e.ToString(); }
            if (ok) Debug.Log($"[NU36 Lab10] {message}");
            else Debug.LogError($"[NU36 Lab10] {message}");
            if (Application.isBatchMode)
                EditorApplication.Exit(ok ? 0 : 1);
        }

        static T Yukle<T>(string yol) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(yol) ?? throw new System.Exception($"Asset missing: {yol}");

        static void Ayarla(Object o, System.Action<SerializedObject> ayarla)
        {
            var so = new SerializedObject(o);
            ayarla(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static string Uygula()
        {
            int arazi = LayerMask.NameToLayer("Arazi"), yapi = LayerMask.NameToLayer("Yapi");
            var enkazMat = Lab9Varliklar.Lit("Enkaz", new Color(0.10f, 0.085f, 0.075f), 0.12f, 0.2f);
            var engelMat = Yukle<Material>($"{Lab9Varliklar.Malzemeler}/Kumsal_Engel.mat");
            GameObject[] kayaOn = Lab8Varliklar.Kayalar.Select(k => Yukle<GameObject>($"{Lab8Varliklar.Prefablar}/Doga/{k.ad}.prefab")).ToArray();

            var scene = EditorSceneManager.OpenScene(Lab9SceneBuilder.ScenePath, OpenSceneMode.Single);
            foreach (GameObject g in scene.GetRootGameObjects())
                if (g.name == KokAdi || g.name == EngelKokAdi)
                    Object.DestroyImmediate(g);
            T Tek<T>() where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).Single();

            // ---- beach obstacles along the whole beach; the fleet clears those before the berths of the day ----
            var engelKok = new GameObject(EngelKokAdi);
            var rnd = new System.Random(55);
            int sira = 0;
            for (float z = -696f; z <= 700f; z += 24f)
            {
                float x = H.KiyiX(z) - 18f - sira++ % 2 * 14f;
                GameObject e = Lab9Varliklar.Engel(engelKok.transform, engelMat, new Vector3(x, H.Yukseklik(x, z), z), (float)rnd.NextDouble() * 120f);
                YolEngeli.Ekle(e, 1.6f);
            }

            // ---- rocks and wrecks on the tanks' way, rock stacks in the bay -------------------------------------
            var kok = new GameObject(KokAdi);
            var yerler = YerSec();
            for (int i = 0; i < yerler.Count; i++)
            {
                if (i < EnkazSayisi) EnkazKur(kok.transform, enkazMat, yerler[i], i, yapi);
                else KayaKur(kok.transform, kayaOn[i % kayaOn.Length], yerler[i], 2.6f + (float)rnd.NextDouble() * 2.2f, rnd, yapi);
            }
            foreach (var k in Kayaliklar) KayalikKur(kok.transform, kayaOn, k.yer, k.yaricap, k.boy, rnd, arazi);

            // ---- fleet, fighters ------------------------------------------------------------------------------------
            var filo = Tek<CikarmaFilosu>();
            Ayarla(filo, so =>
            {
                so.FindProperty("tohumluDuzen").boolValue = true;
                so.FindProperty("sabitTohum").intValue = 0;
                so.FindProperty("kumsalEngelleri").objectReferenceValue = engelKok.transform;
            });
            var koruma = Tek<KorumaUcuslari>();
            Ayarla(koruma, so => so.FindProperty("filo").objectReferenceValue = filo);
            foreach (DusmanUcagi u in koruma.Ucaklar)
            {
                if (!u.TryGetComponent(out AvciAkli a)) a = u.gameObject.AddComponent<AvciAkli>();
                Ayarla(a, so => so.FindProperty("engel").intValue = 1 << arazi | 1 << yapi);
                Ayarla(u.GetComponent<Saglik>(), so => so.FindProperty("baslangicCani").intValue = AvciCani);
            }

            // ---- HUD --------------------------------------------------------------------------------------------------
            var hud = Tek<Bolum5Hud>();
            Text ornek = hud.GetComponentsInChildren<Text>(true).Single(t => t.name == "Durum");
            foreach (Text t in hud.GetComponentsInChildren<Text>(true).Where(t => t.name == MetinAdi).ToArray())
                Object.DestroyImmediate(t.gameObject);
            Text metin = Object.Instantiate(ornek, ornek.transform.parent);
            metin.name = MetinAdi;
            metin.fontSize = 21;
            metin.color = new Color(1f, 0.86f, 0.62f);
            metin.text = "";
            metin.rectTransform.anchoredPosition = new Vector2(28f, -206f);
            metin.rectTransform.sizeDelta = new Vector2(760f, 90f);
            metin.transform.SetSiblingIndex(ornek.transform.GetSiblingIndex() + 1);
            Ayarla(hud, so => so.FindProperty("dusmanMetni").objectReferenceValue = metin);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.Exception($"Saving {scene.path} failed.");
            AssetDatabase.SaveAssets();
            return $"{scene.path}: {koruma.Ucaklar.Length} fighters with AvciAkli, {engelKok.transform.childCount} beach obstacles, " +
                   $"{yerler.Count - EnkazSayisi} rocks, {EnkazSayisi} wrecks, {Kayaliklar.Length} rock stacks.";
        }

        /// <summary>Places between the beach and the assembly area, at least 24 m apart; the first ones (wrecks) lie on the
        /// straight line from a Lab 9 berth to the assembly area.</summary>
        static List<Vector2> YerSec()
        {
            var l = new List<Vector2>();
            for (int i = 0; i < EnkazSayisi; i++)
            {
                Vector3 a = H.KaraNoktasi(i), b = H.ToplanmaMerkezi;
                Vector3 p = Vector3.Lerp(a, b, i % 2 == 0 ? 0.45f : 0.38f);
                l.Add(new Vector2(p.x, p.z));
            }
            var r = new System.Random(1010);
            for (int d = 0; d < 20000 && l.Count < EnkazSayisi + KayaSayisi; d++)
            {
                float z = (float)(r.NextDouble() * 1200.0 - 600.0), x = H.KiyiX(z) - 55f - (float)r.NextDouble() * 95f;
                if (Mathf.Abs(z) < 62f && x < H.ToplanmaMerkezi.x + 90f) continue;   // the assembly area stays clear
                if (l.Any(q => (q - new Vector2(x, z)).sqrMagnitude < 24f * 24f)) continue;
                l.Add(new Vector2(x, z));
            }
            return l;
        }

        static Bounds Sinir(GameObject g) => Lab8Dusmanlar.DunyaSiniri(g);

        static GameObject Kaya(Transform ust, GameObject on, string ad, Vector3 konum, Vector3 boyut, float yon, int katman)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(on, ust);
            g.name = ad;
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Bounds b = Sinir(g);
            g.transform.localScale = new Vector3(boyut.x / b.size.x, boyut.y / b.size.y, boyut.z / b.size.z);
            g.transform.SetPositionAndRotation(konum, Quaternion.Euler(0f, yon, 0f));
            g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
            g.layer = katman;
            return g;
        }

        static void KayaKur(Transform ust, GameObject on, Vector2 yer, float yaricap, System.Random r, int katman)
        {
            float y = H.Yukseklik(yer.x, yer.y) - 0.4f;
            GameObject g = Kaya(ust, on, "Sahil Kayasi", new Vector3(yer.x, y, yer.y), new Vector3(2f, 1.1f, 2f) * yaricap, (float)r.NextDouble() * 360f, katman);
            // The models are not centred: put the middle of the rock on the spot.
            Bounds b = Sinir(g);
            g.transform.position += new Vector3(yer.x - b.center.x, 0f, yer.y - b.center.z);
            var merkez = new GameObject("Yol Engeli");
            merkez.transform.SetParent(ust, false);
            merkez.transform.position = new Vector3(yer.x, y, yer.y);
            b = Sinir(g);
            YolEngeli.Ekle(merkez, Mathf.Max(b.extents.x, b.extents.z));
        }

        /// <summary>A stack of rocks standing in the sea, high enough to hide an aircraft behind it. On the Arazi layer: it counts
        /// as ground (flight assist, crash, fighters' floor) and blocks the fighters' sight.</summary>
        static void KayalikKur(Transform ust, GameObject[] on, Vector2 yer, float yaricap, float boy, System.Random r, int katman)
        {
            var g = new GameObject("Kayalik");
            g.transform.SetParent(ust, false);
            float taban = H.Yukseklik(yer.x, yer.y) - 5f;
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f + (float)r.NextDouble() * 40f, u = i == 0 ? 0f : yaricap * 0.5f;
                Vector3 p = new Vector3(yer.x + Mathf.Sin(a * Mathf.Deg2Rad) * u, taban, yer.y + Mathf.Cos(a * Mathf.Deg2Rad) * u);
                float k = i == 0 ? 1f : 0.45f + (float)r.NextDouble() * 0.3f;
                GameObject kaya = Kaya(g.transform, on[i % on.Length], "Kaya", p, new Vector3(yaricap * 1.3f * Mathf.Lerp(1f, k, 0.5f), boy * k - taban, yaricap * 1.3f * Mathf.Lerp(1f, k, 0.5f)), a, katman);
                Bounds b = Sinir(kaya);
                kaya.transform.position += new Vector3(p.x - b.center.x, 0f, p.z - b.center.z);
            }
        }

        /// <summary>A burnt-out tank from an earlier fight: the landing tank's model, charred, sunk in a little, smoking.</summary>
        static void EnkazKur(Transform ust, Material mat, Vector2 yer, int i, int katman)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Yukle<GameObject>(Lab9Varliklar.TankYolu), ust);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.name = "Tank Enkazi";
            Object.DestroyImmediate(g.GetComponent<CikarmaTanki>());
            foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true)) Object.DestroyImmediate(ps.gameObject);
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            Lab8Dusmanlar.KatmanAyarla(g, katman);
            g.transform.SetPositionAndRotation(new Vector3(yer.x, H.Yukseklik(yer.x, yer.y) - 0.35f, yer.y), Quaternion.Euler(4f, 35f + 80f * i, i % 2 == 0 ? 7f : -6f));
            ParticleSystem duman = Lab8Dusmanlar.Duman(g.transform, new Vector3(0f, 2f, 0f), 2.2f, false);
            var ana = duman.main;
            ana.playOnAwake = true;
            duman.gameObject.SetActive(true);
            YolEngeli.Ekle(g, 2.2f, 4.5f);
        }
    }
}
