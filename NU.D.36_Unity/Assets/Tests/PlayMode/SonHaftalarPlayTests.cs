using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>Hafta 4–12 in play with the new look: land and plants are there from the first second, the ground is met where
    /// it is drawn, and leaving the scene puts the shared settings back.</summary>
    public class SonHaftalarPlayTests
    {
        [UnityTest]
        public IEnumerator Scenery_Runs([Values("Rota04", "Rota04Hud", "Rota05", "Rota07", "Bolum4_KursunDaglari", "Bolum5_KartalGecidi")] string ad)
        {
            yield return SceneManager.LoadSceneAsync(ad, LoadSceneMode.Single);
            yield return null;
            var arazi = Object.FindAnyObjectByType<SonsuzArazi>();
            var bitki = Object.FindAnyObjectByType<BitkiOrtusu>();
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            Vector3 p = ucus.transform.position;
            Assert.IsTrue(arazi.KapsiyorMu(p.x, p.z), "land under the aircraft in the first frame");
            float t = 0f;
            while (t < 1.5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.Greater(bitki.CizilenSayi, 100, "plants are drawn");
            int bakilan = 0;
            var r = new System.Random(3);
            for (int i = 0; i < 40; i++)
            {
                float x = p.x + (float)r.NextDouble() * 300f - 150f, z = p.z + (float)r.NextDouble() * 300f - 150f;
                if (!Physics.Raycast(new Vector3(x, 1600f, z), Vector3.down, out RaycastHit v, 3000f, LayerMask.GetMask("Arazi"))) continue;
                if (v.collider is BoxCollider) continue;       // runway or water plate
                bakilan++;
                Assert.AreEqual(v.point.y, ManzaraUretici.YuzeyYuksekligi(x, z), 0.3f, $"{ad}: ground at {x:F0}, {z:F0}");
            }
            if (ad.StartsWith("Rota04")) Assert.AreEqual(0, bakilan, "Lab 4 has no ground collider: the flight model asks for the height");
            else Assert.Greater(bakilan, 10, "ground colliders around the start");
            yield return SceneManager.LoadSceneAsync("AnaMenu", LoadSceneMode.Single);
            yield return null;
            Assert.IsNull(ManzaraUretici.Harita);
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_Hava"));
            if (DuraklatmaMenusu.Kalici != null) Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
        }
    }
}
