using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>The look of Hafta 1–3 while it runs: control surfaces, propeller, radar colour, plants and terrain in flight,
    /// and that nothing of it stays behind in the other weeks.</summary>
    public class Hafta123PlayTests
    {
        static IEnumerator Bekle(float s) { float t = 0f; while (t < s) { t += Time.deltaTime; yield return null; } }

        static object Hat(string ad) => GraphicsSettings.currentRenderPipeline.GetType().GetProperty(ad).GetValue(GraphicsSettings.currentRenderPipeline);

        /// <summary>Height of the trailing edge against its resting place, in the axes of the aircraft.</summary>
        static Vector3 ArkaKenar(UcakGorseli.Yuzey y)
        {
            Vector3 p = y.mentese + Vector3.back * 0.3f;
            return y.parca.localRotation * (p - y.mentese) - (p - y.mentese);
        }

        [UnityTest]
        public IEnumerator Surfaces_MoveTheRightWay_AndPropellerTurns()
        {
            yield return SceneManager.LoadSceneAsync("Rota03", LoadSceneMode.Single);
            yield return Bekle(0.3f);
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            var g = ucus.GetComponent<UcakGorseli>();
            ucus.GetComponent<UnityEngine.InputSystem.PlayerInput>().enabled = false;
            UcakGorseli.Yuzey[] k = g.Yuzeyler.Where(y => y.gorev == UcakGorseli.Is.Kanatcik).OrderBy(y => y.parca.localPosition.x).ToArray();
            UcakGorseli.Yuzey irtifa = g.Yuzeyler.First(y => y.gorev == UcakGorseli.Is.Irtifa), dumen = g.Yuzeyler.First(y => y.gorev == UcakGorseli.Is.Istikamet);
            Assert.Less(k[0].parca.localPosition.x, -2f, "Parts stay where the model has them");
            Assert.Greater(k[1].parca.localPosition.x, 2f);

            Transform pervane = g.Model.GetComponentsInChildren<Transform>().Single(t => t.name == "NU36_Propeller");
            Vector3 yer = g.Model.InverseTransformPoint(pervane.TransformPoint(g.Gobek));
            Assert.Greater(yer.z, 3f, "The propeller is at the nose");
            Quaternion q0 = pervane.localRotation;
            yield return null;
            Assert.Greater(Quaternion.Angle(q0, pervane.localRotation), 1f, "The propeller turns");
            Assert.Less(Vector3.Distance(yer, g.Model.InverseTransformPoint(pervane.TransformPoint(g.Gobek))), 0.01f, "about its hub");
            Assert.Greater(g.Devir, 420f);

            ucus.Yatis = 1f;   // to the right
            yield return Bekle(0.35f);
            float egim = ucus.YatisAcisi;
            Assert.Greater(egim, 3f, "rolls right");
            Assert.Greater(ArkaKenar(k[1]).y, 0.02f, "right aileron up");
            Assert.Less(ArkaKenar(k[0]).y, -0.02f, "left aileron down");
            ucus.Yatis = 0f;
            yield return Bekle(1.2f);
            Assert.Less(Mathf.Abs(ArkaKenar(k[1]).y), 0.03f, "back to neutral");

            float burun = ucus.transform.forward.y;
            ucus.Yunuslama = 1f;
            yield return Bekle(0.35f);
            float yon = Mathf.Sign(ucus.transform.forward.y - burun); // + nose went up
            Assert.Greater(ArkaKenar(irtifa).y * yon, 0.02f, "elevator up lifts the nose");
            ucus.Yunuslama = 0f;
            yield return Bekle(1f);

            Vector3 ileri = ucus.transform.forward;
            ucus.Sapma = 1f;
            yield return Bekle(0.35f);
            float sag = Mathf.Sign(Vector3.Dot(ucus.transform.forward - ileri, ucus.transform.right));
            Assert.Greater(ArkaKenar(dumen).x * sag, 0.02f, "rudder goes to the side of the turn");
        }

        [UnityTest]
        public IEnumerator RadarArea_ShowsWhetherItSees()
        {
            yield return SceneManager.LoadSceneAsync("Rota02", LoadSceneMode.Single);
            yield return Bekle(0.2f);
            var radar = Object.FindAnyObjectByType<Radar>();
            var g = radar.GetComponent<RadarGorseli>();
            Transform ucak = radar.Hedef;
            ucak.GetComponents<MonoBehaviour>().ToList().ForEach(b => b.enabled = b is UcakGorseli);
            foreach ((Vector3 yer, bool gorur) in new[] { (new Vector3(0f, 20f, 50f), true), (new Vector3(0f, 20f, -50f), false), (new Vector3(10f, 15f, 60f), true) })
            {
                ucak.position = yer;
                yield return Bekle(1.6f);
                Assert.AreEqual(gorur, radar.HedefGorunur);
                Assert.AreEqual(gorur, g.Renk.g > g.Renk.r, $"{yer}: green when it sees, red when not");
            }
            Transform namlu = radar.transform.Find("Kundak/Namlu");
            Assert.Less(Vector3.Angle(namlu.forward, ucak.position - namlu.position), 6f, "The barrels follow the seen aircraft");
            Assert.IsTrue(g.Alan.enabled);
        }

        [UnityTest]
        public IEnumerator Scenery_KeepsUpWithTheAircraft_AndLeavesNothingBehind()
        {
            yield return SceneManager.LoadSceneAsync("AnaMenu", LoadSceneMode.Single); // a scene without the scenery
            yield return null;
            float golge = (float)Hat("shadowDistance");
            int msaa = (int)Hat("msaaSampleCount");
            yield return SceneManager.LoadSceneAsync("Rota03", LoadSceneMode.Single);
            yield return null;
            Assert.Greater((float)Hat("shadowDistance"), golge, "wide shadows while the scenery is shown");
            var arazi = Object.FindAnyObjectByType<SonsuzArazi>();
            var bitki = Object.FindAnyObjectByType<BitkiOrtusu>();
            var uzak = Object.FindAnyObjectByType<UzakArazi>();
            Assert.AreEqual(0, uzak.BekleyenKaro, "The horizon is complete in the first frame");
            Transform ucak = arazi.Hedef;
            ucak.GetComponent<UcusKontrol>().enabled = false;
            var takip = Camera.main.GetComponent<TakipKamerasi>();
            int cocuk = arazi.transform.childCount, enAz = int.MaxValue;
            for (int i = 0; i < 240; i++) // 3 km at about 12 m a frame, far faster than any flight
            {
                ucak.position = new Vector3(i * 12.5f, 160f, i * 4f);
                takip.Yerles();
                yield return null;
                Assert.IsTrue(arazi.KapsiyorMu(ucak.position.x, ucak.position.z), $"ground under the aircraft, frame {i}");
                enAz = Mathf.Min(enAz, bitki.CizilenSayi);
            }
            yield return Bekle(2f);
            Assert.AreEqual(arazi.MerkezChunk, arazi.PencereMerkezi);
            Assert.AreEqual(arazi.HavuzBoyutu, arazi.HazirChunkSayisi);
            Assert.AreEqual(cocuk, arazi.transform.childCount);
            Assert.Greater(enAz, 200, "plants in every frame");

            int hucre = bitki.HucreSayisi;
            ucak.position = new Vector3(52_000f, 200f, -37_000f); // a jump
            takip.Yerles();
            yield return null;
            Assert.IsTrue(arazi.KapsiyorMu(ucak.position.x, ucak.position.z));
            yield return Bekle(4f);
            Assert.AreEqual(hucre, bitki.HucreSayisi, 90, "The plants have moved along and no place in the buffer is lost");

            yield return SceneManager.LoadSceneAsync("AnaMenu", LoadSceneMode.Single);
            yield return null;
            Assert.AreEqual(golge, (float)Hat("shadowDistance"), "A scene without the scenery has the project's own settings back");
            Assert.AreEqual(msaa, (int)Hat("msaaSampleCount"));
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_Hava"));
        }
    }
}
