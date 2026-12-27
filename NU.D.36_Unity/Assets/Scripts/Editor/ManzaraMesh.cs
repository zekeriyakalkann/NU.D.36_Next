using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NU36.Editor
{
    /// <summary>Small mesh builder for the scenery of Hafta 1–3: tubes, boxes, bags, foliage cards; one submesh per material
    /// slot. Colour channel as NU36/ManzaraBitki reads it: r = self-shadowing, g = sway, b = hue.</summary>
    public sealed class ManzaraMesh
    {
        readonly List<Vector3> k = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color> c = new List<Color>();
        readonly List<List<int>> u = new List<List<int>>();
        public Matrix4x4 Yer = Matrix4x4.identity;
        public int Slot;
        public Color Renk = Color.white;

        public int UcgenSayisi { get { int t = 0; foreach (List<int> l in u) t += l.Count / 3; return t; } }

        int Kose(Vector3 p, Vector3 normal, Vector2 t)
        {
            k.Add(Yer.MultiplyPoint3x4(p));
            n.Add(Yer.MultiplyVector(normal).normalized);
            uv.Add(t);
            c.Add(Renk);
            return k.Count - 1;
        }

        void Ucgen(int a, int b, int d)
        {
            while (u.Count <= Slot) u.Add(new List<int>());
            u[Slot].Add(a); u[Slot].Add(b); u[Slot].Add(d);
        }

        void Dortgen(int a, int b, int d, int e) { Ucgen(a, b, d); Ucgen(a, d, e); }

        /// <summary>Flat quad facing Cross(b - a, c - a). NU36/UcakYuzeyi draws and lights both sides of it.</summary>
        public void Yuz(Vector3 a, Vector3 b, Vector3 d, Vector3 e)
        {
            Vector3 nn = Vector3.Cross(b - a, d - a).normalized;
            Dortgen(Kose(a, nn, Vector2.zero), Kose(b, nn, Vector2.up), Kose(d, nn, Vector2.one), Kose(e, nn, Vector2.right));
        }

        /// <summary>Cloth over a row of arches along z: a tent, a hangar, a tarpaulin. <paramref name="kesit"/> runs from the left foot
        /// over the ridge to the right foot (x, y).</summary>
        public void Ortu(Vector2[] kesit, float z0, float z1, int bolme, float sarkma, bool arka, bool on)
        {
            Vector3 P(int i, int j)
            {
                float t = j / (float)bolme, s = 1f - sarkma * Mathf.Abs(Mathf.Sin(t * bolme * 0.5f * Mathf.PI)) * (kesit[i].y > 0.05f ? 1f : 0f);
                return new Vector3(kesit[i].x * (kesit[i].y > 0.05f ? s : 1f), kesit[i].y * s, Mathf.Lerp(z0, z1, t));
            }
            for (int i = 0; i + 1 < kesit.Length; i++)
                for (int j = 0; j < bolme; j++)
                    Yuz(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j));
            foreach (bool son in new[] { false, true })
            {
                if (son ? !on : !arka) continue;
                int j = son ? bolme : 0;
                for (int i = 0; i + 1 < kesit.Length; i++)
                {
                    Vector3 a = P(i, j), b = P(i + 1, j), ay = new Vector3(a.x, 0f, a.z), by = new Vector3(b.x, 0f, b.z);
                    Yuz(ay, a, b, by);
                }
            }
        }

        /// <summary>Flat ring or disc laid on uneven ground: <paramref name="yer"/> gives the height for local x, z.</summary>
        public void ZemineDisk(float r0, float r1, int halka, int dilim, System.Func<float, float, float> yer)
        {
            int ilk = k.Count;
            for (int j = 0; j <= halka; j++)
                for (int i = 0; i <= dilim; i++)
                {
                    float a = i * 2f * Mathf.PI / dilim, r = Mathf.Lerp(r0, r1, j / (float)halka), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                    Kose(new Vector3(x, yer(x, z), z), Vector3.up, new Vector2(i / (float)dilim, j / (float)halka));
                }
            for (int j = 0; j < halka; j++)
                for (int i = 0; i < dilim; i++)
                {
                    int a = ilk + j * (dilim + 1) + i;
                    Dortgen(a, a + 1, a + dilim + 2, a + dilim + 1);
                }
        }

        public void Kutu(Vector3 orta, Vector3 boy)
        {
            for (int e = 0; e < 3; e++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 nn = Vector3.zero, a = Vector3.zero, b = Vector3.zero;
                    nn[e] = s; a[(e + 1) % 3] = s; b[(e + 2) % 3] = 1f;
                    Vector3 y = Vector3.Scale(boy, a) * 0.5f, z = Vector3.Scale(boy, b) * 0.5f, m = orta + Vector3.Scale(boy, nn) * 0.5f;
                    Dortgen(Kose(m - y - z, nn, Vector2.zero), Kose(m + y - z, nn, Vector2.right), Kose(m + y + z, nn, Vector2.one), Kose(m - y + z, nn, Vector2.up));
                }
        }

        public void Boru(Vector3 a, Vector3 b, float ra, float rb, int dilim = 8, bool kapak = true)
        {
            Vector3 d = (b - a).normalized, s = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized, t = Vector3.Cross(s, d);
            float boy = (b - a).magnitude;
            int ilk = k.Count;
            for (int i = 0; i <= dilim; i++)
            {
                float f = i * 2f * Mathf.PI / dilim;
                Vector3 r = s * Mathf.Cos(f) + t * Mathf.Sin(f), nn = (r * boy + d * (ra - rb)).normalized;
                Kose(a + r * ra, nn, new Vector2(i / (float)dilim, 0f));
                Kose(b + r * rb, nn, new Vector2(i / (float)dilim, 1f));
            }
            for (int i = 0; i < dilim; i++)
            {
                int q = ilk + i * 2;
                Dortgen(q, q + 1, q + 3, q + 2);
            }
            if (!kapak) return;
            foreach (bool ust in new[] { false, true })
            {
                float r0 = ust ? rb : ra;
                if (r0 < 0.004f) continue;
                Vector3 m = ust ? b : a, nn = ust ? d : -d;
                int o = Kose(m, nn, Vector2.one * 0.5f), once = -1, bas = -1;
                for (int i = 0; i <= dilim; i++)
                {
                    float f = i * 2f * Mathf.PI / dilim * (ust ? 1f : -1f);
                    int v = Kose(m + (s * Mathf.Cos(f) + t * Mathf.Sin(f)) * r0, nn, Vector2.zero);
                    if (i == 0) bas = v; else Ucgen(o, v, once);
                    once = v;
                }
                _ = bas;
            }
        }

        /// <summary>Tube whose whole surface shows one point of the texture (bark).</summary>
        public void BoruSabitUv(Vector3 a, Vector3 b, float ra, float rb, int dilim, Vector2 nokta)
        {
            int ilk = uv.Count;
            Boru(a, b, ra, rb, dilim, false);
            for (int i = ilk; i < uv.Count; i++) uv[i] = nokta;
        }

        /// <summary>Open cone with a ragged hem (far spruce).</summary>
        public void Koni(Vector3 alt, Vector3 tepe, float r, int dilim, float ucusma, float faz, Color hem, Color uc)
        {
            float h = tepe.y - alt.y;
            for (int i = 0; i < dilim; i++)
            {
                float a = (i + faz) * 2f * Mathf.PI / dilim, b = (i + 1 + faz) * 2f * Mathf.PI / dilim;
                float ra = r * (1f + ((i & 1) == 0 ? ucusma : -ucusma)), rb = r * (1f + (((i + 1) % dilim & 1) == 0 ? ucusma : -ucusma));
                Vector3 A = alt + new Vector3(Mathf.Cos(a) * ra, 0f, Mathf.Sin(a) * ra), B = alt + new Vector3(Mathf.Cos(b) * rb, 0f, Mathf.Sin(b) * rb);
                Vector3 na = new Vector3(Mathf.Cos(a), r / h + 0.35f, Mathf.Sin(a)).normalized, nb = new Vector3(Mathf.Cos(b), r / h + 0.35f, Mathf.Sin(b)).normalized;
                Renk = hem;
                int x = Kose(A, na, Vector2.zero), y = Kose(B, nb, Vector2.right);
                Renk = uc;
                int t = Kose(tepe, (na + nb + Vector3.up).normalized, Vector2.up);
                Ucgen(x, t, y);
            }
        }

        /// <summary>Upright grass card through the origin, normals up so it takes the light of the meadow.</summary>
        public void OtKarti(float derece, float en, float boy)
        {
            Vector3 x = Quaternion.Euler(0f, derece, 0f) * Vector3.right * en * 0.5f, on = Quaternion.Euler(0f, derece, 0f) * Vector3.forward * 0.12f;
            Renk = new Color(0.55f, 0f, 0.5f);
            int a = Kose(-x, Vector3.up, Vector2.zero), b = Kose(x, Vector3.up, Vector2.right);
            Renk = new Color(1f, 1f, 0.5f);
            int d = Kose(x + Vector3.up * boy + on, Vector3.up, Vector2.one), e = Kose(-x + Vector3.up * boy + on, Vector3.up, Vector2.up);
            Dortgen(a, e, d, b);
        }

        /// <summary>Flat disc in rings (water).</summary>
        public void Disk(float[] yaricap, int dilim)
        {
            int ilk = k.Count;
            foreach (float r in yaricap)
                for (int i = 0; i <= dilim; i++)
                {
                    float a = i * 2f * Mathf.PI / dilim;
                    Kose(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Vector3.up, Vector2.zero);
                }
            for (int j = 0; j + 1 < yaricap.Length; j++)
                for (int i = 0; i < dilim; i++)
                {
                    int a = ilk + j * (dilim + 1) + i;
                    Dortgen(a, a + 1, a + dilim + 2, a + dilim + 1);
                }
        }

        /// <summary>Rounded bag: a superellipsoid with a little irregularity.</summary>
        public void Torba(Vector3 yari, int tohum)
        {
            const int H = 10, V = 6;
            float Us(float x, float e) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e);
            var r = new System.Random(tohum);
            float sx = 1f + (float)(r.NextDouble() - 0.5) * 0.12f, bel = (float)r.NextDouble() * 0.10f;
            Vector3 P(int i, int j)
            {
                float a = i * 2f * Mathf.PI / H, b = -Mathf.PI / 2f + j * Mathf.PI / V;
                var q = new Vector3(Us(Mathf.Cos(b), 0.6f) * Us(Mathf.Cos(a), 0.62f) * sx, Us(Mathf.Sin(b), 0.75f), Us(Mathf.Cos(b), 0.6f) * Us(Mathf.Sin(a), 0.62f));
                q.y *= 1f - bel * (1f - q.x * q.x);
                return Vector3.Scale(q, yari);
            }
            int ilk = k.Count;
            for (int j = 0; j <= V; j++)
                for (int i = 0; i <= H; i++)
                {
                    Vector3 p = P(i, j), e = Vector3.Scale(p, new Vector3(1f / (yari.x * yari.x), 1f / (yari.y * yari.y), 1f / (yari.z * yari.z)));
                    Kose(p, e.normalized, new Vector2(i / (float)H, j / (float)V));
                }
            for (int j = 0; j < V; j++)
                for (int i = 0; i < H; i++)
                {
                    int a = ilk + j * (H + 1) + i;
                    Dortgen(a, a + H + 1, a + H + 2, a + 1);
                }
        }

        /// <summary>Foliage card folded along its middle like a roof. The picture's left edge sits at <paramref name="kok"/>.</summary>
        public void Dal(Vector3 kok, Vector3 yon, Vector3 yukari, float boy, float en, float kivrim, float sarkma, Vector3 merkez, Color ic, Color dis)
        {
            yon.Normalize();
            Vector3 yan = Vector3.Cross(yukari, yon).normalized;
            yukari = Vector3.Cross(yon, yan);
            const int B = 2;
            int ilk = k.Count;
            for (int i = 0; i <= B; i++)
                for (int s = -1; s <= 1; s++)
                {
                    float t = i / (float)B;
                    Vector3 p = kok + yon * (boy * t) - Vector3.up * (sarkma * boy * t * t) + yan * (s * en * 0.5f) - yukari * (Mathf.Abs(s) * en * 0.5f * kivrim);
                    Vector3 nn = ((p - merkez).normalized * 0.75f + Vector3.up * 0.55f).normalized;
                    Renk = Color.Lerp(ic, dis, t);
                    Kose(p, nn, new Vector2(Mathf.Lerp(0.02f, 0.99f, t), s * 0.5f + 0.5f));
                }
            for (int i = 0; i < B; i++)
                for (int s = 0; s < 2; s++)
                {
                    int a = ilk + i * 3 + s;
                    Dortgen(a, a + 3, a + 4, a + 1);
                }
        }

        /// <summary>Flat foliage card.</summary>
        public void Kart(Vector3 orta, Vector3 bakis, float don, float boy, Vector3 normal, Color renk)
        {
            Quaternion q = Quaternion.LookRotation(bakis, Mathf.Abs(bakis.normalized.y) > 0.95f ? Vector3.right : Vector3.up) * Quaternion.AngleAxis(don, Vector3.forward);
            Vector3 x = q * Vector3.right * boy * 0.5f, y = q * Vector3.up * boy * 0.5f;
            Renk = renk;
            Vector3 N1(Vector3 p) => (normal + (p - orta) * (0.5f / boy)).normalized;
            Dortgen(Kose(orta - x - y, N1(orta - x - y), Vector2.zero), Kose(orta - x + y, N1(orta - x + y), Vector2.up),
                Kose(orta + x + y, N1(orta + x + y), Vector2.one), Kose(orta + x - y, N1(orta + x - y), Vector2.right));
        }

        /// <summary>Closed lumpy ball; <paramref name="bicim"/> moves a unit direction to its place.</summary>
        public void Kure(int bolme, System.Func<Vector3, Vector3> bicim, System.Func<Vector3, Color> renk, bool keskin)
        {
            var yon = new List<Vector3>();
            var uc = new List<int>();
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            foreach (Vector3 p in new[] { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t),
                         new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) })
                yon.Add(p.normalized);
            uc.AddRange(new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 });
            for (int b = 0; b < bolme; b++)
            {
                var orta = new Dictionary<(int, int), int>();
                int M(int p, int q)
                {
                    var a = p < q ? (p, q) : (q, p);
                    if (!orta.TryGetValue(a, out int i)) { i = yon.Count; yon.Add((yon[p] + yon[q]).normalized); orta[a] = i; }
                    return i;
                }
                var y = new List<int>();
                for (int i = 0; i < uc.Count; i += 3)
                {
                    int a = uc[i], e = uc[i + 1], d = uc[i + 2], ae = M(a, e), ed = M(e, d), da = M(d, a);
                    y.AddRange(new[] { a, ae, da, e, ed, ae, d, da, ed, ae, ed, da });
                }
                uc = y;
            }
            var yer = new Vector3[yon.Count];
            var nor = new Vector3[yon.Count];
            for (int i = 0; i < yer.Length; i++) yer[i] = bicim(yon[i]);
            for (int i = 0; i < uc.Count; i += 3)
            {
                Vector3 nn = Vector3.Cross(yer[uc[i + 1]] - yer[uc[i]], yer[uc[i + 2]] - yer[uc[i]]);
                for (int j = 0; j < 3; j++) nor[uc[i + j]] += nn;
            }
            if (keskin)
            {
                for (int i = 0; i < uc.Count; i += 3)
                {
                    Vector3 nn = Vector3.Cross(yer[uc[i + 1]] - yer[uc[i]], yer[uc[i + 2]] - yer[uc[i]]).normalized;
                    var v = new int[3];
                    for (int j = 0; j < 3; j++) { Renk = renk(yer[uc[i + j]]); v[j] = Kose(yer[uc[i + j]], (nn * 1.2f + nor[uc[i + j]].normalized).normalized, new Vector2(yer[uc[i + j]].x, yer[uc[i + j]].z)); }
                    Ucgen(v[0], v[1], v[2]);
                }
                return;
            }
            int ilk = k.Count;
            for (int i = 0; i < yer.Length; i++) { Renk = renk(yer[i]); Kose(yer[i], nor[i].normalized, new Vector2(yon[i].x + yon[i].z * 0.5f, yon[i].y) * 0.5f + Vector2.one * 0.5f); }
            for (int i = 0; i < uc.Count; i += 3) Ucgen(ilk + uc[i], ilk + uc[i + 1], ilk + uc[i + 2]);
        }

        /// <summary>Writes the mesh asset, updating an existing one in place so references stay.</summary>
        public Mesh Kaydet(string yol)
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
            bool yeni = m == null;
            if (yeni) m = new Mesh();
            m.Clear();
            m.name = System.IO.Path.GetFileNameWithoutExtension(yol);
            m.indexFormat = k.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(k);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetColors(c);
            m.subMeshCount = Mathf.Max(1, u.Count);
            for (int i = 0; i < u.Count; i++) m.SetTriangles(u[i], i);
            m.RecalculateBounds();
            if (yeni) AssetDatabase.CreateAsset(m, yol);
            else EditorUtility.SetDirty(m);
            return m;
        }
    }
}
