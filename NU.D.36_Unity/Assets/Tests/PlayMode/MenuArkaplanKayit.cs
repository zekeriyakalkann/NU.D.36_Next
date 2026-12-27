using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>
    /// The cover picture of the main menu, taken in the game itself (explicit): the aircraft over the pass and over the river
    /// at dawn → Logs/gorsel/resim/menu_*.png; the chosen one is copied to Assets/UI/menu-arkaplan-ucus.png by hand. The left
    /// third is darkened for the button column.
    /// </summary>
    [Explicit("Writes Logs/gorsel/resim/menu_*.png")]
    public class MenuArkaplanKayit
    {
        static IEnumerator Cek(string sahne, string ad, Vector3 ucakYeri, Quaternion ucakYonu, Vector3 kameraYerel, Vector3 bakisYerel, float aci, float guc, System.Action hazirla = null)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics device");
            yield return SceneManager.LoadSceneAsync(sahne, LoadSceneMode.Single);
            for (int i = 0; i < 20; i++) yield return null;
            hazirla?.Invoke();
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            ucus.enabled = false;
            ucus.GetComponent<Rigidbody>().isKinematic = true;
            Camera cam = Camera.main;
            foreach (MonoBehaviour m in cam.GetComponents<MonoBehaviour>())
                if (m is TakipKamerasi) m.enabled = false;
            foreach (Renderer r0 in ucus.GetComponentsInChildren<Renderer>()) if (r0.name.StartsWith("Seyir")) r0.enabled = false;
            // A photographer's light on the aircraft only: the low sun of the picture.
            var isik = new GameObject("Kapak Isigi").AddComponent<Light>();
            isik.type = LightType.Spot;
            isik.range = 40f; isik.spotAngle = 60f; isik.innerSpotAngle = 40f;
            isik.color = new Color(1f, 0.74f, 0.50f); isik.intensity = guc;
            float t = 0f;
            while (t < 4f)
            {
                ucus.transform.SetPositionAndRotation(ucakYeri, ucakYonu);
                cam.transform.position = ucakYeri + Quaternion.Euler(0f, ucakYonu.eulerAngles.y, 0f) * kameraYerel;
                cam.transform.LookAt(ucakYeri + Quaternion.Euler(0f, ucakYonu.eulerAngles.y, 0f) * bakisYerel);
                cam.fieldOfView = aci;
                isik.transform.position = cam.transform.position + cam.transform.right * 11f + Vector3.up * 7f;
                isik.transform.LookAt(ucakYeri);
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            string yol = Path.GetFullPath(Path.Combine(Application.dataPath, $"../../Logs/gorsel/resim/{ad}.png"));
            yield return KareKaydi.Cek(cam, yol, 2560, 1440);
            var r = new Texture2D(2, 2, TextureFormat.RGB24, false);
            r.LoadImage(File.ReadAllBytes(yol));
            Color[] p = r.GetPixels();
            for (int y = 0, k = 0; y < r.height; y++)
                for (int x = 0; x < r.width; x++, k++)
                {
                    float u = x / (float)r.width, a = Mathf.Lerp(0.20f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.50f, u)));
                    p[k] = new Color(p[k].r * a * Mathf.Lerp(1.12f, 1f, a), p[k].g * a, p[k].b * a * Mathf.Lerp(0.92f, 1f, a), 1f);
                }
            r.SetPixels(p);
            File.WriteAllBytes(yol, r.EncodeToPNG());
            Object.Destroy(r);
        }

        [UnityTest]
        public IEnumerator Safak() => Cek("Rota07", "menu_safak", new Vector3(-240f, 190f, 40f), Quaternion.Euler(-3f, 200f, 9f), new Vector3(6.5f, 1.6f, 13f), new Vector3(3.4f, 0.4f, 0f), 40f, 900f, () =>
        {
            var g = Object.FindAnyObjectByType<GeceGorevi>();
            g.Adim(g.SafakSuresi * 0.97f - g.GecenSure);
        });

        [UnityTest]
        public IEnumerator Gecit() => Cek("Bolum4_KursunDaglari", "menu_vadi", new Vector3(-960f, 330f, -1500f), Quaternion.Euler(-3f, 190f, 9f), new Vector3(6.5f, 1.8f, 13f), new Vector3(3.4f, 0.4f, 0f), 40f, 250f);
    }
}
