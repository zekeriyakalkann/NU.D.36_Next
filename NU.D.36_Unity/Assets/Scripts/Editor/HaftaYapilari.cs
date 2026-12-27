using UnityEngine;

namespace NU36.Editor
{
    /// <summary>Things that stand in the scenery of the later weeks: canvas hangars, tents, stores, listening horns, wreckage.
    /// Meshes only, one submesh per material; layouts that lie on the ground take its height from a function.</summary>
    static class HaftaYapilari
    {
        const string Yol = ManzaraVarliklari.Meshler + "/";
        public delegate float Yer(float x, float z);

        static readonly Vector2[] HangarKesiti = Kesit(9.5f, 6.6f, 0.62f, 12);

        // Half a superellipse from the left foot over the top to the right foot.
        static Vector2[] Kesit(float yari, float boy, float us, int n)
        {
            var k = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * (1f - i / (float)n), c = Mathf.Cos(a), s = Mathf.Sin(a);
                k[i] = new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), us) * yari, Mathf.Pow(Mathf.Max(0f, s), us) * boy);
            }
            return k;
        }

        /// <summary>Canvas field hangar, open at +z. Slots: 0 canvas, 1 wood.</summary>
        static void Hangar(ManzaraMesh m, Matrix4x4 yer)
        {
            m.Yer = yer;
            m.Slot = 0;
            m.Ortu(HangarKesiti, -9f, 9f, 8, 0.012f, true, false);
            foreach (int s in new[] { -1, 1 }) // tied-back door
                m.Yuz(new Vector3(9.4f * s, 0f, 9.05f), new Vector3(8.6f * s, 4.4f, 9.05f), new Vector3(6.0f * s, 5.7f, 9.05f), new Vector3(7.4f * s, 0f, 9.4f));
            m.Slot = 1;
            for (int j = 0; j <= 4; j++)
            {
                float z = -8.9f + j * 4.45f;
                for (int i = 0; i + 1 < HangarKesiti.Length; i++)
                    m.Boru(new Vector3(HangarKesiti[i].x * 0.985f, HangarKesiti[i].y * 0.985f, z), new Vector3(HangarKesiti[i + 1].x * 0.985f, HangarKesiti[i + 1].y * 0.985f, z), 0.09f, 0.09f, 6, false);
            }
            foreach (int s in new[] { -1, 1 }) // guy ropes
                for (int j = 0; j <= 4; j++)
                {
                    float z = -8.9f + j * 4.45f;
                    m.Boru(new Vector3(8.7f * s, 4.2f, z), new Vector3(12.2f * s, 0f, z), 0.025f, 0.025f, 4, false);
                }
        }

        /// <summary>Ridge tent, entrance at +z. Slots: 0 canvas, 1 wood.</summary>
        static void Cadir(ManzaraMesh m, Matrix4x4 yer)
        {
            m.Yer = yer;
            m.Slot = 0;
            m.Ortu(new[] { new Vector2(-2.3f, 0f), new Vector2(-2.15f, 1.05f), new Vector2(0f, 2.9f), new Vector2(2.15f, 1.05f), new Vector2(2.3f, 0f) }, -3f, 3f, 4, 0.02f, true, false);
            foreach (int s in new[] { -1, 1 })
                m.Yuz(new Vector3(2.3f * s, 0f, 3f), new Vector3(2.15f * s, 1.05f, 3f), new Vector3(0.05f * s, 2.85f, 3f), new Vector3(0.95f * s, 0f, 3.15f));
            m.Slot = 1;
            foreach (int e in new[] { -1, 1 }) m.Boru(new Vector3(0f, 0f, 2.95f * e), new Vector3(0f, 3.05f, 2.95f * e), 0.05f, 0.05f, 6);
            foreach (int s in new[] { -1, 1 })
                for (int j = -1; j <= 1; j++) m.Boru(new Vector3(2.15f * s, 1.05f, 2.8f * j), new Vector3(3.6f * s, 0f, 3.1f * j), 0.015f, 0.015f, 4, false);
        }

        static void Sandik(ManzaraMesh m, Matrix4x4 yer, Vector3 boy)
        {
            m.Yer = yer;
            m.Kutu(new Vector3(0f, boy.y * 0.5f, 0f), boy);
            foreach (int s in new[] { -1, 1 }) m.Kutu(new Vector3(boy.x * 0.36f * s, boy.y * 0.5f, 0f), new Vector3(0.10f, boy.y + 0.05f, boy.z + 0.05f));
        }

        static void Varil(ManzaraMesh m, Matrix4x4 yer)
        {
            m.Yer = yer;
            m.Boru(Vector3.zero, Vector3.up * 0.88f, 0.29f, 0.29f, 12);
            foreach (float y in new[] { 0.02f, 0.29f, 0.58f, 0.86f }) m.Boru(new Vector3(0f, y - 0.015f, 0f), new Vector3(0f, y + 0.015f, 0f), 0.305f, 0.305f, 12);
        }

        static Matrix4x4 Koy(Yer h, float x, float z, float d, float batik = 0f) => Matrix4x4.TRS(new Vector3(x, h(x, z) - batik, z), Quaternion.Euler(0f, d, 0f), Vector3.one);

        static float D(System.Random r, float a) => ((float)r.NextDouble() * 2f - 1f) * a;

        /// <summary>The store that a reconnaissance target looks at: tents, crates under a sheet, drums, a wireless mast.
        /// Slots: 0 canvas, 1 wood, 2 green paint, 3 steel.</summary>
        public static Mesh Kamp(string ad, Yer h, int tohum)
        {
            var m = new ManzaraMesh();
            var r = new System.Random(tohum);
            float don = tohum * 73f;
            Vector2 Don(float x, float z) { float a = don * Mathf.Deg2Rad; return new Vector2(x * Mathf.Cos(a) + z * Mathf.Sin(a), z * Mathf.Cos(a) - x * Mathf.Sin(a)); }
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = Don(-18f + i * 8.4f + D(r, 0.8f), 15f + D(r, 1.4f));
                Cadir(m, Koy(h, p.x, p.y, don + 180f + D(r, 6f), 0.05f));
            }
            for (int s = 0; s < 3; s++) // three stacks of crates
            {
                Vector2 o = Don(-13f + s * 11f, -11f + D(r, 1.5f));
                float dd = don + D(r, 9f);
                Matrix4x4 taban = Koy(h, o.x, o.y, dd, 0.06f);
                for (int y = 0; y < 3; y++)
                    for (int i = 0; i < 4 - y; i++)
                        for (int j = 0; j < 3; j++)
                        {
                            if (y == 2 && r.NextDouble() < 0.35) continue;
                            m.Slot = 1;
                            Sandik(m, taban * Matrix4x4.TRS(new Vector3((i - (3 - y) * 0.5f) * 1.36f + D(r, 0.05f), y * 0.72f, (j - 1f) * 0.98f + D(r, 0.04f)), Quaternion.Euler(0f, D(r, 3f), 0f), Vector3.one), new Vector3(1.28f, 0.70f, 0.90f));
                        }
                if (s == 1)
                {
                    m.Yer = taban;
                    m.Slot = 0;
                    m.Ortu(new[] { new Vector2(-3.1f, 0.25f), new Vector2(-2.9f, 1.55f), new Vector2(-1.4f, 2.30f), new Vector2(1.5f, 2.33f), new Vector2(2.95f, 1.5f), new Vector2(3.2f, 0.2f) }, -1.75f, 1.75f, 4, 0.03f, false, false);
                }
            }
            m.Slot = 2;
            for (int i = 0; i < 14; i++)
            {
                Vector2 p = Don(17f + (i % 4) * 0.72f + D(r, 0.1f), -4f + (i / 4) * 0.74f + D(r, 0.1f));
                Varil(m, Koy(h, p.x, p.y, D(r, 90f), 0.03f));
            }
            // Wireless mast with its guys
            Vector2 q = Don(-20f, 0f);
            float y0 = h(q.x, q.y);
            m.Yer = Matrix4x4.identity;
            m.Slot = 3;
            var dip = new Vector3(q.x, y0 - 0.2f, q.y);
            for (int i = 0; i < 4; i++) m.Boru(dip + Vector3.up * (i * 4f), dip + Vector3.up * ((i + 1) * 4f), 0.13f - i * 0.02f, 0.11f - i * 0.02f, 8);
            m.Boru(dip + new Vector3(-1.7f, 15.4f, 0f), dip + new Vector3(1.7f, 15.4f, 0f), 0.035f, 0.035f, 5);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 20f) * Mathf.Deg2Rad, x = q.x + Mathf.Cos(a) * 7f, z = q.y + Mathf.Sin(a) * 7f;
                var ayak = new Vector3(x, h(x, z), z);
                m.Boru(dip + Vector3.up * 14f, ayak, 0.022f, 0.022f, 4, false);
                m.Boru(dip + Vector3.up * 8f, ayak, 0.022f, 0.022f, 4, false);
            }
            return m.Kaydet(Yol + ad + ".asset");
        }

        /// <summary>Grass airfield: two canvas hangars, tents, drums, crates, boards along the strip, wind sleeve.
        /// Slots: 0 canvas, 1 wood, 2 green paint, 3 white boards, 4 red.</summary>
        public static Mesh Meydan(string ad, Yer h, Vector2 bas, Vector2 son, float yari, (Vector2 yer, float yon)[] hangarlar, Vector2 ruzgar)
        {
            var m = new ManzaraMesh();
            var r = new System.Random(36);
            foreach ((Vector2 p, float yon) in hangarlar)
            {
                Hangar(m, Koy(h, p.x, p.y, yon, 0.15f));
                Quaternion q = Quaternion.Euler(0f, yon, 0f);
                m.Slot = 2;
                for (int i = 0; i < 9; i++)
                {
                    Vector3 v = q * new Vector3(12.5f + (i % 3) * 0.7f + D(r, 0.06f), 0f, 4f + (i / 3) * 0.7f + D(r, 0.06f));
                    Varil(m, Koy(h, p.x + v.x, p.y + v.z, D(r, 90f), 0.03f));
                }
                m.Slot = 1;
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = q * new Vector3(-13f + (i % 3) * 1.5f, 0f, 5f + (i / 3) * 1.2f);
                    Sandik(m, Koy(h, p.x + v.x, p.y + v.z, yon + D(r, 8f), 0.04f), new Vector3(1.3f, 0.7f, 0.9f));
                }
                Vector3 c = q * new Vector3(-17f, 0f, -4f);
                Cadir(m, Koy(h, p.x + c.x, p.y + c.z, yon + 4f, 0.05f));
            }
            Vector2 d = (son - bas).normalized, yan = new Vector2(d.y, -d.x);
            float boy = Vector2.Distance(bas, son), aci = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            m.Slot = 3;
            int n = Mathf.RoundToInt(boy / 24f);
            for (int i = 0; i <= n; i++) // low boards, painted white
                foreach (int s in new[] { -1, 1 })
                {
                    Vector2 p = bas + d * (boy * i / n) + yan * (yari * s);
                    m.Yer = Koy(h, p.x, p.y, aci);
                    m.Kutu(new Vector3(0f, 0.16f, 0f), new Vector3(0.5f, 0.14f, 2.2f));
                }
            foreach (Vector2 u in new[] { bas, son })
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 p = u + yan * (i * yari * 0.36f);
                    m.Yer = Koy(h, p.x, p.y, aci);
                    m.Kutu(new Vector3(0f, 0.16f, 0f), new Vector3(yari * 0.26f, 0.14f, 0.7f));
                }
            // Wind sleeve
            m.Yer = Matrix4x4.TRS(new Vector3(ruzgar.x, h(ruzgar.x, ruzgar.y), ruzgar.y), Quaternion.Euler(0f, 62f, 0f), Vector3.one);
            m.Boru(new Vector3(0f, -0.2f, 0f), new Vector3(0f, 8.2f, 0f), 0.09f, 0.06f, 8);
            var agiz = new Vector3(0f, 7.9f, 0.15f);
            for (int i = 0; i < 6; i++)
            {
                m.Slot = i % 2 == 0 ? 4 : 3;
                Vector3 A(int j) => agiz + new Vector3(0f, -0.012f * j * j, j * 0.72f);
                m.Boru(A(i), A(i + 1), 0.52f - i * 0.052f, 0.52f - (i + 1) * 0.052f, 14, false);
            }
            return m.Kaydet(Yol + ad + ".asset");
        }

        /// <summary>Ammunition stack of Hafta 5 inside its collider (14 × 5 × 10): crates, a sheet, drums, a sandbag bank.
        /// Slots: 0 canvas, 1 wood, 2 green paint, 3 bags.</summary>
        public static Mesh Cephanelik()
        {
            var m = new ManzaraMesh();
            var r = new System.Random(1205);
            void Yigin(Vector3 o, int nx, int ny, int nz, float bos)
            {
                for (int y = 0; y < ny; y++)
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                        {
                            if (y == ny - 1 && r.NextDouble() < bos) continue;
                            m.Slot = 1;
                            Sandik(m, Matrix4x4.TRS(o + new Vector3((i - (nx - 1) * 0.5f) * 1.62f + D(r, 0.05f), y * 0.78f, (j - (nz - 1) * 0.5f) * 1.14f + D(r, 0.05f)), Quaternion.Euler(0f, D(r, 2.5f), 0f), Vector3.one), new Vector3(1.54f, 0.76f, 1.05f));
                        }
            }
            Yigin(new Vector3(-4f, -0.05f, 0f), 3, 4, 7, 0.3f);
            Yigin(new Vector3(3f, -0.05f, -1f), 3, 3, 5, 0f);
            Yigin(new Vector3(2.2f, 2.29f, -0.4f), 2, 2, 3, 0.2f);
            m.Yer = Matrix4x4.TRS(new Vector3(3f, 0f, -2.6f), Quaternion.identity, Vector3.one);
            m.Slot = 0;
            m.Ortu(new[] { new Vector2(-2.9f, 0.3f), new Vector2(-2.6f, 2.35f), new Vector2(-1.2f, 2.62f), new Vector2(1.4f, 2.6f), new Vector2(2.6f, 2.35f), new Vector2(3f, 0.25f) }, -1.7f, 1.3f, 4, 0.02f, false, false);
            m.Slot = 2;
            for (int i = 0; i < 11; i++)
                Varil(m, Matrix4x4.TRS(new Vector3(2.2f + (i % 5) * 0.72f + D(r, 0.05f), -0.03f, 3.0f + (i / 5) * 0.74f + D(r, 0.05f)), Quaternion.identity, Vector3.one));
            m.Slot = 3; // bank of bags round three sides
            for (int kat = 0; kat < 4; kat++)
                for (int kenar = 0; kenar < 3; kenar++)
                {
                    Vector3 a = kenar == 0 ? new Vector3(-7.6f, 0f, 5.2f) : kenar == 1 ? new Vector3(-7.6f, 0f, -5.4f) : new Vector3(7.4f, 0f, -5.4f);
                    Vector3 b = kenar == 0 ? new Vector3(-7.6f, 0f, -5.4f) : kenar == 1 ? new Vector3(7.4f, 0f, -5.4f) : new Vector3(7.4f, 0f, 3.4f);
                    float boy = Vector3.Distance(a, b), yon = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg + 90f;
                    int n = Mathf.RoundToInt(boy / 0.92f);
                    for (int i = 0; i < n - kat; i++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, (i + 0.5f + kat * 0.5f) / n);
                        m.Yer = Matrix4x4.TRS(p + new Vector3(D(r, 0.05f), 0.14f + kat * 0.27f, D(r, 0.05f)), Quaternion.Euler(D(r, 3f), yon + D(r, 5f), D(r, 3f)), Vector3.one);
                        m.Torba(new Vector3(0.52f, 0.18f, 0.32f), r.Next());
                    }
                }
            return m.Kaydet(Yol + "Cephanelik.asset");
        }

        /// <summary>What an explosion leaves of the stack. Slots: 0 charred, 1 burnt steel.</summary>
        public static Mesh Enkaz()
        {
            var m = new ManzaraMesh();
            var r = new System.Random(77);
            m.Slot = 0;
            m.Kure(3, d => { float a = Mathf.Atan2(d.z, d.x); float s = 6.6f + 1.1f * Mathf.Sin(3f * a + 1f) + 0.7f * Mathf.Sin(7f * a) + 0.4f * Mathf.Sin(17f * a); return new Vector3(d.x * s, Mathf.Max(-0.3f, d.y * 0.45f * (0.7f + 0.5f * Mathf.Sin(d.x * 9f + d.z * 7f) * Mathf.Cos(d.z * 11f))), d.z * s * 0.8f); }, _ => Color.white, true);
            for (int i = 0; i < 170; i++) // planks
            {
                float a = (float)r.NextDouble() * 6.283f, u = Mathf.Sqrt((float)r.NextDouble()) * 7.5f;
                m.Yer = Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * u, 0.55f * Mathf.Max(0f, 1f - u / 7f) + 0.12f + (float)r.NextDouble() * 0.3f, Mathf.Sin(a) * u * 0.8f), Quaternion.Euler(D(r, 28f), D(r, 180f), D(r, 24f)), Vector3.one);
                m.Kutu(Vector3.zero, new Vector3(0.18f, 0.05f, 1.0f + (float)r.NextDouble() * 1.2f));
            }
            m.Slot = 1;
            for (int i = 0; i < 9; i++)
            {
                float a = (float)r.NextDouble() * 6.283f, u = 2f + (float)r.NextDouble() * 5f;
                Varil(m, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * u, 0.45f, Mathf.Sin(a) * u * 0.8f), Quaternion.Euler(70f + D(r, 25f), D(r, 180f), 0f), new Vector3(1f, 0.92f, 0.8f)));
            }
            return m.Kaydet(Yol + "Enkaz.asset");
        }

        /// <summary>Listening apparatus: four trumpets on a turntable, facing +z, foot at 0. Slots: 0 green paint, 1 steel, 2 wood.</summary>
        public static Mesh Dinleyici()
        {
            var m = new ManzaraMesh();
            m.Slot = 1;
            m.Boru(new Vector3(0f, 0f, 0f), new Vector3(0f, 0.28f, 0f), 1.5f, 1.45f, 24);
            m.Boru(new Vector3(0f, 0.28f, 0f), new Vector3(0f, 3.9f, 0f), 0.24f, 0.16f, 12);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                m.Boru(new Vector3(Mathf.Cos(a) * 1.35f, 0.28f, Mathf.Sin(a) * 1.35f), new Vector3(0f, 2.1f, 0f), 0.05f, 0.05f, 6);
            }
            m.Boru(new Vector3(-1.75f, 3.4f, 0f), new Vector3(1.75f, 3.4f, 0f), 0.08f, 0.08f, 8);
            m.Boru(new Vector3(0f, 2.3f, 0f), new Vector3(0f, 4.9f, 0f), 0.08f, 0.08f, 8);
            m.Slot = 0;
            foreach (Vector3 o in new[] { new Vector3(-1.75f, 3.4f, 0f), new Vector3(1.75f, 3.4f, 0f), new Vector3(0f, 2.35f, 0f), new Vector3(0f, 4.75f, 0f) })
            {
                float[] rz = { 0.07f, 0.09f, 0.14f, 0.24f, 0.42f, 0.72f, 0.90f }, z = { -1.1f, -0.7f, -0.3f, 0.2f, 0.75f, 1.35f, 1.6f };
                for (int i = 0; i + 1 < rz.Length; i++)
                {
                    m.Boru(o + Vector3.forward * z[i], o + Vector3.forward * z[i + 1], rz[i], rz[i + 1], 20, false);
                    m.Boru(o + Vector3.forward * z[i + 1], o + Vector3.forward * z[i], rz[i + 1] * 0.96f, rz[i] * 0.96f, 20, false); // inside
                }
            }
            m.Slot = 2;
            for (int i = 0; i < 7; i++) m.Kutu(new Vector3(-1.5f + i * 0.5f, 0.05f, 0f), new Vector3(0.44f, 0.1f, 4.4f));
            m.Kutu(new Vector3(0f, 0.75f, -1.25f), new Vector3(0.5f, 0.08f, 0.45f)); // seat
            m.Boru(new Vector3(0f, 0.28f, -1.25f), new Vector3(0f, 0.72f, -1.25f), 0.05f, 0.05f, 8);
            return m.Kaydet(Yol + "Dinleyici.asset");
        }

        /// <summary>Marker disc lying on the ground: radius <paramref name="r"/>, heights relative to the object at (x, y, z).</summary>
        public static Mesh ZeminHalkasi(string ad, float r, Vector3 merkez, Yer h)
        {
            var m = new ManzaraMesh();
            m.ZemineDisk(0.01f, r * 1.02f, 24, 72, (x, z) => h(merkez.x + x, merkez.z + z) - merkez.y + 0.3f);
            return m.Kaydet(Yol + ad + ".asset");
        }
    }
}
