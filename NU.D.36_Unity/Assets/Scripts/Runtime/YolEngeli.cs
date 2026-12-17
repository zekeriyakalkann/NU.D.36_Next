using System.Collections.Generic;
using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 10: something a landed tank has to drive round (rock, wreck, steel beach obstacle, parked tank, stopped ship): a
    /// disc, or with <see cref="uzunluk"/> a capsule along the object's forward axis. While enabled it is listed;
    /// <see cref="Surum"/> changes whenever the list does, so a moving tank knows it has to check its way again.
    /// </summary>
    public class YolEngeli : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float yaricap = 3f;
        [Tooltip("Length of the capsule's axis along local Z (0 = a disc).")]
        [SerializeField, Min(0f)] float uzunluk;

        static readonly List<YolEngeli> hepsi = new List<YolEngeli>();
        public static IReadOnlyList<YolEngeli> Hepsi => hepsi;
        public static int Surum { get; private set; }

        public float Yaricap => yaricap;

        /// <summary>Adds an obstacle to an object at run time.</summary>
        public static YolEngeli Ekle(GameObject go, float yaricap, float uzunluk = 0f)
        {
            if (!go.TryGetComponent(out YolEngeli e)) e = go.AddComponent<YolEngeli>();
            e.yaricap = yaricap;
            e.uzunluk = uzunluk;
            Surum++;
            return e;
        }

        void OnEnable() { hepsi.Add(this); Surum++; }
        void OnDisable() { hepsi.Remove(this); Surum++; }

        /// <summary>Plan distance from (x, z) to the obstacle's edge; negative inside.</summary>
        public float Uzaklik(float x, float z) => Al().Uzaklik(x, z);

        /// <summary>Where the obstacle lies now, as plain numbers: for many distance questions in a row (Lab 12).</summary>
        public Iz Al()
        {
            Vector3 m = transform.position, f = transform.forward;
            float b = new Vector2(f.x, f.z).magnitude;
            return new Iz { X = m.x, Z = m.z, Fx = b > 1e-3f ? f.x / b : 0f, Fz = b > 1e-3f ? f.z / b : 0f, Yarim = b > 1e-3f ? 0.5f * uzunluk : 0f, Yaricap = yaricap };
        }

        public struct Iz
        {
            public float X, Z, Fx, Fz, Yarim, Yaricap;

            public float Uzaklik(float x, float z)
            {
                float dx = x - X, dz = z - Z;
                if (Yarim > 0f)
                {
                    float t = Mathf.Clamp(dx * Fx + dz * Fz, -Yarim, Yarim);
                    dx -= Fx * t;
                    dz -= Fz * t;
                }
                return Mathf.Sqrt(dx * dx + dz * dz) - Yaricap;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Vector3 u = transform.forward * (0.5f * uzunluk);
            Gizmos.DrawWireSphere(transform.position + u, yaricap);
            if (uzunluk > 0f) Gizmos.DrawWireSphere(transform.position - u, yaricap);
        }
    }
}
