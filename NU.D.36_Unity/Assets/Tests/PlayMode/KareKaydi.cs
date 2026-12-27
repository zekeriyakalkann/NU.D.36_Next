using System.Collections;
using System.IO;
using UnityEngine;

namespace NU36.Tests
{
    /// <summary>A camera's picture as the player sees it: drawn within ordinary frames (the instanced plants are only in
    /// those, not in Camera.Render) with the edge smoothing of the target.</summary>
    static class KareKaydi
    {
        public static IEnumerator Cek(Camera cam, string dosya, int en, int boy)
        {
            var rt = new RenderTexture(en, boy, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            RenderTexture eski = cam.targetTexture;
            cam.targetTexture = rt;
            for (int i = 0; i < 4; i++) yield return null; // WaitForEndOfFrame never returns in batch mode
            RenderTexture.active = rt;
            var t = new Texture2D(en, boy, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, en, boy), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = eski;
            Directory.CreateDirectory(Path.GetDirectoryName(dosya));
            File.WriteAllBytes(dosya, t.EncodeToPNG());
            Object.Destroy(t);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
