using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NU36
{
    /// <summary>Told when its object is taken from the pool again: back to the state of a new one.</summary>
    public interface IHavuzNesnesi
    {
        void HavuzdanAlindi();
    }

    /// <summary>
    /// Lab 12 (Hafta 12), worksheet: "Mermiler ve patlamalar her atışta yeniden yaratılmıyor: nesne havuzundan alınıp geri
    /// veriliyor". One pool per prefab. <see cref="Al"/> hands out a resting object or makes the first ones;
    /// <see cref="Ver"/> puts it to rest (inactive) instead of destroying it. An object that did not come from the pool is
    /// destroyed as before, so a round made directly by a test behaves as in Labs 5–11. The pool lives in the scene: loading
    /// a scene empties it. Outside Play Mode it only instantiates.
    /// </summary>
    public static class NesneHavuzu
    {
        static readonly Dictionary<GameObject, Stack<HavuzUyesi>> bostakiler = new Dictionary<GameObject, Stack<HavuzUyesi>>();
        static Transform kok;

        /// <summary>false = instantiate and destroy as before Lab 12 (only for the before / after measurement).</summary>
        public static bool Etkin { get; set; } = true;
        /// <summary>Objects really created, handed out and given back since the last <see cref="SayaclariSifirla"/>.</summary>
        public static int Yaratilan { get; private set; }
        public static int Alinan { get; private set; }
        public static int Donen { get; private set; }

        public static void SayaclariSifirla() => Yaratilan = Alinan = Donen = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Baslat()
        {
            bostakiler.Clear();
            kok = null;
            Etkin = true;
            SayaclariSifirla();
            SceneManager.sceneUnloaded -= SahneBosaldi;
            SceneManager.sceneUnloaded += SahneBosaldi;
        }

        static void SahneBosaldi(Scene s)
        {
            if (kok == null) bostakiler.Clear();   // the resting objects went with the scene
        }

        public static T Al<T>(T on, Vector3 konum, Quaternion yon, Transform ust = null) where T : Component =>
            Al(on.gameObject, konum, yon, ust).GetComponent<T>();

        /// <summary>Like Instantiate(prefab, position, rotation, parent), but reuses a resting object when there is one.</summary>
        public static GameObject Al(GameObject on, Vector3 konum, Quaternion yon, Transform ust = null)
        {
            if (!Application.isPlaying || !Etkin)
                return Object.Instantiate(on, konum, yon, ust);
            if (kok == null) kok = new GameObject("Nesne Havuzu").transform;
            if (ust == null) ust = kok;
            Alinan++;

            HavuzUyesi u = null;
            if (bostakiler.TryGetValue(on, out Stack<HavuzUyesi> yigin))
                while (u == null && yigin.Count > 0) u = yigin.Pop();   // skips objects destroyed meanwhile
            if (u == null)
            {
                Yaratilan++;
                GameObject yeni = Object.Instantiate(on, konum, yon, ust);
                yeni.AddComponent<HavuzUyesi>().Kur(on);
                return yeni;
            }
            Transform t = u.transform;
            if (t.parent != ust) t.SetParent(ust, false);
            t.localScale = on.transform.localScale;
            t.SetPositionAndRotation(konum, yon);
            u.YenidenBasla();
            return u.gameObject;
        }

        /// <summary>Gives an object back. One that did not come from the pool is destroyed.</summary>
        public static void Ver(GameObject go)
        {
            if (go == null) return;
            if (!go.TryGetComponent(out HavuzUyesi u))
            {
                Object.Destroy(go);
                return;
            }
            if (!u.Kullanimda) return;   // already back
            Donen++;
            u.Dinlen();
            if (kok != null && go.transform.parent != kok) go.transform.SetParent(kok, false);   // not lost with its aircraft
            if (!bostakiler.TryGetValue(u.On, out Stack<HavuzUyesi> yigin))
                bostakiler[u.On] = yigin = new Stack<HavuzUyesi>();
            yigin.Push(u);
        }
    }
}
