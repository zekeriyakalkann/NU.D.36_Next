using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>Pictures of the new look of Hafta 4–13 (explicit) → Logs/gorsel/resim/. One test per week.
    /// -runTests -testPlatform PlayMode -testFilter NU36.Tests.HaftaGorselKayit</summary>
    [Explicit("Writes Logs/gorsel/resim/*.png")]
    public class HaftaGorselKayit
    {
        static string Klasor => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/gorsel/resim"));

        [TearDown]
        public void Bitir() { Time.timeScale = 1f; AudioListener.pause = false; }

        static IEnumerator Bekle(float s) { float t = 0f; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        static IEnumerator Cek(string ad) => KareKaydi.Cek(Camera.main, Path.Combine(Klasor, ad + ".png"), 1600, 900);

        static IEnumerator Bak(string ad, Vector3 konum, Vector3 hedef, float aci = 50f)
        {
            Camera cam = Camera.main;
            foreach (MonoBehaviour m in cam.GetComponents<MonoBehaviour>())
                if (m is TakipKamerasi || m.GetType().Name.Contains("Kamera") && m.GetType().Namespace == "NU36") m.enabled = false;
            cam.transform.position = konum;
            cam.transform.LookAt(hedef);
            cam.fieldOfView = aci;
            foreach (SonsuzArazi a in Object.FindObjectsByType<SonsuzArazi>(FindObjectsSortMode.None)) a.Hedef = cam.transform;   // in play the aircraft is here
            yield return Bekle(1.6f);
            cam.transform.position = konum;
            cam.transform.LookAt(hedef);
            yield return Cek(ad);
        }

        static IEnumerator Ac(string sahne, float bekle = 1f)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics device");
            yield return SceneManager.LoadSceneAsync(sahne, LoadSceneMode.Single);
            yield return Bekle(bekle);
        }

        static Vector3 Yer(float x, float y, float z) => new Vector3(x, ManzaraUretici.Yukseklik(x, z) + y, z);

        [UnityTest]
        public IEnumerator Hafta4()
        {
            yield return Ac("Rota04Hud");
            yield return Cek("h4_01_baslangic");
            Object.FindAnyObjectByType<UcusKontrol>().enabled = false;
            yield return Bak("h4_02_meydan", Yer(-8f, 14f, -40f), Yer(-52f, 2f, 45f));
            yield return Bak("h4_03_hangar", Yer(-34f, 4.5f, 22f), Yer(-66f, 2f, 48f));
            yield return Bak("h4_04_kamp", Yer(150f + 40f, 16f, 400f - 42f), Yer(150f, 4f, 400f), 55f);
            yield return Bak("h4_05_hedefler", new Vector3(-20f, 95f, -160f), new Vector3(20f, 20f, 200f), 60f);
            yield return Bak("h4_06_kamp3", Yer(300f - 55f, 34f, -300f - 40f), Yer(300f, 2f, -300f), 50f);
            Resources.FindObjectsOfTypeAll<UsGirisi>().First(u => u.gameObject.scene.isLoaded).gameObject.SetActive(true);
            yield return Bak("h4_07_us", new Vector3(80f, 60f, -110f), new Vector3(-5f, 5f, 10f), 55f);
        }

        [UnityTest]
        public IEnumerator Hafta5()
        {
            yield return Ac("Rota05");
            yield return Cek("h5_01_baslangic");
            Object.FindAnyObjectByType<UcusKontrol>().enabled = false;
            yield return Bak("h5_02_us", new Vector3(80f, 60f, -110f), new Vector3(-20f, 0f, 20f), 55f);
            yield return Bak("h5_03_top", Yer(1650f - 11f, 5f, 1150f - 2f), Yer(1650f, 1.5f, 1150f), 45f);
            yield return Bak("h5_04_depo", Yer(1000f + 24f, 11f, 650f - 20f), Yer(1000f, 2f, 650f), 50f);
            yield return Bak("h5_05_dinleyici", Yer(1700f + 9f, 5f, -150f + 9f), Yer(1700f, 3f, -150f), 45f);
            yield return Bak("h5_06_tepeler", new Vector3(500f, 260f, -100f), new Vector3(1600f, 100f, 350f), 60f);
            yield return Bak("h5_07_burun", new Vector3(3000f, 420f, 1700f), new Vector3(1500f, 0f, 200f), 60f);
            MuhimmatMevzii mm = Object.FindObjectsByType<MuhimmatMevzii>(FindObjectsSortMode.None).First(x => x.name.EndsWith("1"));
            mm.GetComponent<Saglik>().Vur(9999);
            Patlama gorsel = Resources.FindObjectsOfTypeAll<Patlama>().First(p => !p.gameObject.scene.IsValid() && p.name == "Patlama");
            Patlama.Yarat(mm.transform.position, 25f, 1, 0, gorsel);
            Camera.main.transform.position = Yer(1000f + 55f, 20f, 650f - 45f);
            Camera.main.transform.LookAt(mm.transform.position + Vector3.up * 8f);
            yield return Bekle(0.12f);
            yield return Cek("h5_08_patlama");
            yield return Bak("h5_09_enkaz", Yer(1000f + 24f, 11f, 650f - 20f), Yer(1000f, 2f, 650f), 50f);
        }

        [UnityTest]
        public IEnumerator Hafta6()
        {
            yield return Ac("Bolum3_GriKutu");
            yield return Cek("h6_01_baslangic");
            Object.FindAnyObjectByType<UcusKontrol>().enabled = false;
            yield return Bak("h6_02_genel", new Vector3(1700f, 900f, -1500f), new Vector3(3050f, 0f, -50f), 55f);
            yield return Bak("h6_03_kopru", new Vector3(3150f, 120f, -260f), new Vector3(3550f, 20f, 30f), 50f);
            yield return Bak("h6_04_ustten", new Vector3(3000f, 2300f, -60f), new Vector3(3000f, 0f, 0f), 50f);
        }

        /// <summary>A place 12 m away from which the gun can be seen past the hillside.</summary>
        static Vector3 AcikYer(Vector3 p)
        {
            Vector3 bak = p + Vector3.up * 2.5f;
            for (int i = 0; i < 24; i++)
            {
                Vector3 q = p + Quaternion.Euler(0f, i * 15f, 0f) * new Vector3(0f, 6f, 12f);
                if (!Physics.Linecast(q, bak, LayerMask.GetMask("Arazi")) && !Physics.Raycast(q + Vector3.up * 300f, Vector3.down, 298f, LayerMask.GetMask("Arazi"))) return q;
            }
            return p + Vector3.up * 14f + Vector3.forward * 4f;
        }

        [UnityTest]
        public IEnumerator Hafta7()
        {
            yield return Ac("Rota07");
            yield return Cek("h7_01_baslangic");
            Object.FindAnyObjectByType<UcusKontrol>().enabled = false;
            Vector3 kopru = GeceHaritasi.KopruMerkezi, pist = GeceHaritasi.PistSonu, kule = GeceHaritasi.KuleKonumu(1);
            yield return Bak("h7_02_havaalani", pist + new Vector3(-150f, 230f, -250f), kopru);
            yield return Bak("h7_03_kopru", kopru + new Vector3(-120f, 70f, -330f), kopru + Vector3.right * 40f);
            yield return Bak("h7_04_isildak", kule + new Vector3(70f, 45f, -80f), kule + Vector3.up * 22f);
            Vector3 ses = GeceHaritasi.SesDinleyiciKonumu, top = GeceHaritasi.UcaksavarKonumu(0);
            yield return Bak("h7_05_dinleyici", ses + new Vector3(13f, 7f, -12f), ses + Vector3.up * 2.5f);
            yield return Bak("h7_06_top", top + new Vector3(-9f, 6f, -9f), top + Vector3.up * 1.2f);
            yield return Bak("h7_07_hangar", new Vector3(-1165f, 34f, -520f), new Vector3(-1240f, 26f, -435f));
            yield return Bak("h7_08_koy", GeceHaritasi.Kare("G6") + new Vector3(-330f, 60f, 130f), GeceHaritasi.Kare("G6") + new Vector3(-110f, 20f, 30f));
            var gorev = Object.FindAnyObjectByType<GeceGorevi>();
            gorev.Adim(gorev.SafakSuresi * 0.985f - gorev.GecenSure);
            yield return Bak("h7_09_safak", GeceHaritasi.Kare("D6") + Vector3.up * 160f, GeceHaritasi.Kare("L5") + Vector3.up * 60f);
        }

        static Vector3 Hat(float s, float yan, float yukari)
        {
            RayEgrisi e = KursunDaglariHaritasi.Egri;
            Vector3 y = e.YatayYon(s);
            return e.Nokta(s) + new Vector3(y.z, 0f, -y.x) * yan + Vector3.up * yukari;
        }

        [UnityTest]
        public IEnumerator Hafta8()
        {
            yield return Ac("Bolum4_KursunDaglari");
            yield return Cek("h8_01_baslangic");
            Object.FindAnyObjectByType<UcusKontrol>().enabled = false;
            Tren tren = Object.FindAnyObjectByType<Tren>();
            Vector3 t = tren.GetComponentInChildren<TrenAraci>().transform.position;
            yield return Bak("h8_02_tren", t + new Vector3(16f, 5f, 18f), t + new Vector3(0f, 1.5f, -8f));
            yield return Bak("h8_03_istasyon", new Vector3(-930f, 160f, -1090f), new Vector3(-1000f, 120f, -950f));
            yield return Bak("h8_04_vadi", Hat(1100f, 25f, 60f), Hat(1450f, 0f, 20f), 60f);
            Vector3 v = new Vector3(0f, 190f, 911f);
            yield return Bak("h8_05_viyaduk", v + new Vector3(15f, 10f, -300f), v + new Vector3(0f, -30f, 0f), 60f);
            Transform tank = Object.FindObjectsByType<Tank>(FindObjectsInactive.Include, FindObjectsSortMode.None).First().transform;
            tank.gameObject.SetActive(true);
            foreach (Transform u in tank.GetComponentsInParent<Transform>(true)) u.gameObject.SetActive(true);
            yield return Bak("h8_06_tank", tank.position + new Vector3(10f, 5f, -11f), tank.position + Vector3.up * 1.2f);
            Transform top = Object.FindObjectsByType<UcaksavarMevzii>(FindObjectsInactive.Include, FindObjectsSortMode.None).First().transform;
            foreach (Transform u in top.GetComponentsInParent<Transform>(true)) u.gameObject.SetActive(true);
            yield return null;
            yield return Bak("h8_07_top", AcikYer(top.position), top.position + Vector3.up * 1.2f);
            yield return Bak("h8_08_us", new Vector3(-1500f, 175f, -1340f), new Vector3(-1750f, 112f, -1150f), 55f);
            yield return Bak("h8_09_varis", new Vector3(780f, 215f, -430f), new Vector3(688f, 148f, -650f), 55f);
            yield return Bak("h8_10_genel", new Vector3(-300f, 900f, -1900f), new Vector3(0f, 200f, 300f), 60f);
        }

        [UnityTest]
        public IEnumerator Hafta9()
        {
            yield return Ac("Bolum5_KartalGecidi", 2f);
            yield return Cek("h9_01_baslangic");
            Object.FindAnyObjectByType<UcusKontrol>().enabled = false;
            Object.FindAnyObjectByType<UcusKontrol>().GetComponent<Saglik>().enabled = false;
            Vector3 g = KartalGecidiHaritasi.Gecit.Nokta(1900f);
            yield return Bak("h9_02_gecit", g + Vector3.up * 110f, KartalGecidiHaritasi.Gecit.Nokta(2400f) + Vector3.up * 60f, 60f);
            float kx = KartalGecidiHaritasi.KiyiX(0f);
            yield return Bak("h9_03_koy", new Vector3(kx - 500f, 260f, -200f), new Vector3(kx + 700f, 0f, 60f), 60f);
            yield return Bak("h9_04_kumsal", new Vector3(kx + 60f, 45f, -420f), new Vector3(kx - 60f, 0f, 60f), 55f);
            CikarmaGemisi gemi = Object.FindObjectsByType<CikarmaGemisi>(FindObjectsSortMode.None).OrderBy(x => x.transform.position.x).First();
            Vector3 p = gemi.transform.position;
            yield return Bak("h9_05_gemi", p + new Vector3(-48f, 16f, -34f), p + Vector3.up * 4f, 50f);
            p = gemi.transform.position;
            yield return Bak("h9_06_gemi_kic", p + new Vector3(42f, 22f, 32f), p + Vector3.up * 4f, 50f);
            Time.timeScale = 6f;
            float son = Time.time + 170f;
            while (Time.time < son && !Object.FindObjectsByType<CikarmaTanki>(FindObjectsSortMode.None).Any(x => x.transform.parent == null || x.transform.position.x < KartalGecidiHaritasi.KiyiX(x.transform.position.z) - 25f)) yield return null;
            Time.timeScale = 0.2f;
            Transform tank = Object.FindObjectsByType<CikarmaTanki>(FindObjectsSortMode.None).OrderBy(x => x.transform.position.x).First().transform;
            yield return Bak("h9_07_tank", tank.position + new Vector3(-12f, 6f, -12f), tank.position + Vector3.up, 50f);
            yield return Bak("h9_08_toplanma", KartalGecidiHaritasi.ToplanmaMerkezi + new Vector3(-90f, 60f, -110f), KartalGecidiHaritasi.ToplanmaMerkezi + new Vector3(120f, 0f, 40f), 60f);
        }
    }
}
