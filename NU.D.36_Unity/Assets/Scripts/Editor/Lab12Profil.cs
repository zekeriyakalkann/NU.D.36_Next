using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace NU36.Editor
{
    /// <summary>
    /// Lab 12 (Hafta 12): reads the Profiler recording made by <see cref="KareOlcumu"/> (development build).
    /// <see cref="Rapor"/> (batch mode): the most expensive work of the main thread, averaged over the frames, as text.
    /// <see cref="PencereAc"/> (editor with its window): opens the recording in the Profiler window on the longest frame, for
    /// the screenshot. Both take -nu36Raw file; Rapor also -nu36Cikti file.
    /// </summary>
    public static class Lab12Profil
    {
        static string Arg(string ad)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, ad);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        static bool Yukle()
        {
            ProfilerDriver.ClearAllFrames();
            return ProfilerDriver.LoadProfile(Arg("-nu36Raw"), false) && ProfilerDriver.lastFrameIndex >= 0;
        }

        static HierarchyFrameDataView Kare(int i) => ProfilerDriver.GetHierarchyFrameDataView(i, 0,
            HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);

        static int EnUzunKare()
        {
            // Without the first frames: switching the recording on costs time itself.
            int bas = Mathf.Min(ProfilerDriver.firstFrameIndex + 10, ProfilerDriver.lastFrameIndex), en = bas;
            float sure = 0f;
            for (int i = bas; i <= ProfilerDriver.lastFrameIndex; i++)
                using (HierarchyFrameDataView v = Kare(i))
                    if (v != null && v.valid && v.frameTimeMs > sure) { sure = v.frameTimeMs; en = i; }
            return en;
        }

        public static void Rapor()
        {
            if (!Yukle())
            {
                Debug.LogError("[NU36 Lab12] Profil kaydı açılamadı.");
                EditorApplication.Exit(1);
                return;
            }
            var kendi = new Dictionary<string, float>();
            var toplam = new Dictionary<string, float>();
            float kareToplam = 0f;
            int n = 0;
            var cocuk = new List<int>();
            for (int i = ProfilerDriver.firstFrameIndex; i <= ProfilerDriver.lastFrameIndex; i++)
                using (HierarchyFrameDataView v = Kare(i))
                {
                    if (v == null || !v.valid) continue;
                    n++;
                    kareToplam += v.frameTimeMs;
                    var yigin = new Stack<int>();
                    yigin.Push(v.GetRootItemID());
                    while (yigin.Count > 0)
                    {
                        int id = yigin.Pop();
                        if (id != v.GetRootItemID())
                        {
                            string ad = v.GetItemName(id);
                            kendi[ad] = kendi.GetValueOrDefault(ad) + v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime);
                            toplam[ad] = toplam.GetValueOrDefault(ad) + v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);
                        }
                        v.GetItemChildren(id, cocuk);
                        foreach (int c in cocuk) yigin.Push(c);
                    }
                }
            CultureInfo k = CultureInfo.InvariantCulture;
            var b = new StringBuilder();
            b.AppendLine(string.Format(k, "{0} kare, ortalama {1:F2} ms (geliştirici derlemesi, profil kaydı açık)", n, kareToplam / Mathf.Max(1, n)));
            int uzun = EnUzunKare();
            using (HierarchyFrameDataView v = Kare(uzun))
            {
                b.AppendLine(string.Format(k, "\nEn uzun kare: {0:F2} ms; içindekiler (toplam > 2 ms):", v.frameTimeMs));
                void Dok(int id, int derinlik)
                {
                    var c = new List<int>();
                    v.GetItemChildren(id, c);
                    foreach (int x in c)
                    {
                        float ms = v.GetItemColumnDataAsFloat(x, HierarchyFrameDataView.columnTotalTime);
                        if (ms < 2f || derinlik > 12) continue;
                        b.AppendLine(string.Format(k, "{0}{1:F2}  {2}", new string(' ', 2 * derinlik), ms, v.GetItemName(x)));
                        Dok(x, derinlik + 1);
                    }
                }
                Dok(v.GetRootItemID(), 1);
            }
            b.AppendLine("\nKendi süresi en uzun işler (ms/kare):");
            foreach (var p in kendi.OrderByDescending(p => p.Value).Take(20)) b.AppendLine(string.Format(k, "{0,8:F3}  {1}", p.Value / n, p.Key));
            b.AppendLine("\nToplam süresi (altındakilerle) en uzun işler (ms/kare):");
            foreach (var p in toplam.OrderByDescending(p => p.Value).Take(40)) b.AppendLine(string.Format(k, "{0,8:F3}  {1}", p.Value / n, p.Key));
            File.WriteAllText(Arg("-nu36Cikti"), b.ToString());
            Debug.Log("[NU36 Lab12] profil raporu yazıldı");
            EditorApplication.Exit(0);
        }

        public static void PencereAc()
        {
            var w = EditorWindow.GetWindow<ProfilerWindow>("Profiler", true, typeof(SceneView));   // a tab of the main window
            w.Focus();
            int bekle = 0;
            bool yuklendi = false;
            void Adim()
            {
                if (++bekle < 50) return;   // the window draws itself first
                if (!yuklendi)
                {
                    yuklendi = Yukle();
                    if (!yuklendi) { EditorApplication.update -= Adim; Debug.LogError("[NU36 Lab12] Profil kaydı açılamadı."); }
                    bekle = 0;
                    return;
                }
                EditorApplication.update -= Adim;
                w.position = new Rect(40f, 40f, 1600f, 900f);
                w.selectedFrameIndex = EnUzunKare();
                w.Repaint();
                Debug.Log($"[NU36 Lab12] profil penceresi hazir, kare {w.selectedFrameIndex} / {ProfilerDriver.firstFrameIndex}-{ProfilerDriver.lastFrameIndex}");
            }
            EditorApplication.update += Adim;
        }
    }
}
