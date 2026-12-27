using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 5: ground height under a point. Casts a ray straight down against the "Arazi" layer (terrain chunks with
    /// Mesh Colliders and the hills), so hills count; where nothing is hit (no collider yet, or the layer does not
    /// exist) it falls back to the terrain function <see cref="AraziUretici.YuzeyYuksekligi"/>.
    /// </summary>
    public static class ZeminOlcer
    {
        public const string AraziKatmani = "Arazi";
        const float IsinBaslangici = 5000f;

        /// <summary>Mask of the "Arazi" layer (0 if the layer is not defined).</summary>
        public static int AraziMaskesi => LayerMask.GetMask(AraziKatmani);

        public static float Yukseklik(float x, float z)
        {
            int maske = AraziMaskesi;
            if (maske != 0 && Physics.Raycast(new Vector3(x, IsinBaslangici, z), Vector3.down, out RaycastHit vurus,
                    IsinBaslangici * 2f, maske, QueryTriggerInteraction.Ignore))
                return Temas(out float su) ? Mathf.Max(su, vurus.point.y) : vurus.point.y;
            return Kaba(x, z);
        }

        /// <summary>Ground without colliders: the drawn surface of a level with its own country (Hafta 4 and 5; the water counts
        /// as its surface), otherwise the Lab 3 terrain function.</summary>
        public static float Kaba(float x, float z) =>
            Temas(out float su) ? Mathf.Max(su, ManzaraUretici.YuzeyYuksekligi(x, z)) : AraziUretici.YuzeyYuksekligi(x, z);

        /// <summary>True over the river or a lake of Hafta 4 and 5.</summary>
        public static bool Suda(float x, float z) => Temas(out float su) && ManzaraUretici.YuzeyYuksekligi(x, z) < su;

        static bool Temas(out float su)
        {
            ManzaraHaritasi h = ManzaraUretici.Harita;
            su = h?.Su ?? 0f;
            return h != null && h.Temas;
        }

        /// <summary>Height of <paramref name="p"/> above the ground under it (metres).</summary>
        public static float Irtifa(Vector3 p) => p.y - Yukseklik(p.x, p.z);
    }
}
