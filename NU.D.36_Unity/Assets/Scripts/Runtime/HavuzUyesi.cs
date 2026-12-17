using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 12: added by <see cref="NesneHavuzu"/> to every object it makes: which prefab it belongs to and whether it is in
    /// use. An effect whose particle system used to destroy itself when done (stop action "Destroy") is given back instead.
    /// </summary>
    public class HavuzUyesi : MonoBehaviour
    {
        ParticleSystem bitinceDonen;
        TrailRenderer[] izler;
        IHavuzNesnesi[] nesneler;

        public GameObject On { get; private set; }
        public bool Kullanimda { get; private set; }

        internal void Kur(GameObject on)
        {
            On = on;
            Kullanimda = true;
            izler = GetComponentsInChildren<TrailRenderer>(true);
            nesneler = GetComponentsInChildren<IHavuzNesnesi>(true);
            foreach (ParticleSystem p in GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule m = p.main;
                if (m.stopAction != ParticleSystemStopAction.Destroy) continue;
                m.stopAction = ParticleSystemStopAction.None;
                if (p.gameObject == gameObject) bitinceDonen = p;
            }
            enabled = bitinceDonen != null;   // no Update for bullets
        }

        internal void YenidenBasla()
        {
            Kullanimda = true;
            gameObject.SetActive(true);
            foreach (TrailRenderer t in izler) t.Clear();   // no line from where it last ended
            foreach (IHavuzNesnesi n in nesneler) n.HavuzdanAlindi();
        }

        internal void Dinlen()
        {
            Kullanimda = false;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (bitinceDonen != null && !bitinceDonen.IsAlive(true))
                NesneHavuzu.Ver(gameObject);
        }
    }
}
