using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NU36.Editor
{
    /// <summary>
    /// Gives the flat-coloured materials of Hafta 7–12 a surface (NU36/YapiYuzeyi): concrete, stone, planks, riveted plate …
    /// The material files stay the same assets with the same colours, so scenes, prefabs and builders keep their references.
    /// </summary>
    static class YapiMalzemeleri
    {
        readonly struct Is
        {
            public readonly string Yol, Tur;
            public readonly float Kir, Pas, Boyut;
            public readonly Color? Renk;          // only where the old colour does not suit the new surface
            public Is(string yol, string tur, float kir = 0.5f, float pas = 0f, float boyut = 1f, Color? renk = null) { Renk = renk; Yol = yol; Tur = tur; Kir = kir; Pas = pas; Boyut = boyut; }
        }

        static readonly string[] Turler = { "BOYA", "BETON", "TAS", "AHSAP", "SAC", "KIREMIT", "ASFALT", "PLAKA", "KOMUR", "CUVAL", "CAM", "KAYA" };
        const string L7 = "Assets/Lab7/Materials/", B4 = "Assets/Bolum4/Malzemeler/", B5 = "Assets/Bolum5/Malzemeler/";

        static readonly Is[] Isler =
        {
            new Is(L7 + "Ahsap", "AHSAP"), new Is(L7 + "Arduaz", "KIREMIT"), new Is(L7 + "Asfalt", "ASFALT", 0.5f, 0f, 1f, ManzaraVarliklari.C(0.085f, 0.085f, 0.088f)), new Is(L7 + "Badana", "BOYA", 0.7f), new Is(L7 + "Beton", "BETON", 0.7f),
            new Is(L7 + "Celik", "BOYA", 0.6f, 0.45f), new Is(L7 + "Hangar", "SAC", 0.7f, 0.35f), new Is(L7 + "Karanlik", "BOYA", 0f), new Is(L7 + "KaranlikCam", "CAM", 0f),
            new Is(L7 + "Kiremit", "KIREMIT"), new Is(L7 + "KopruGuvertesi", "AHSAP", 0.7f), new Is(L7 + "KumTorbasi", "CUVAL", 0.4f), new Is(L7 + "PistIsareti", "ASFALT", 0.4f),
            new Is(L7 + "Tas", "TAS"), new Is(L7 + "TasDuvar", "TAS"), new Is(L7 + "Toprak", "BOYA", 0.8f), new Is(L7 + "YakitTanki", "PLAKA", 0.6f, 0.4f),
            new Is(B4 + "Doga_Rock", "KAYA", 0.3f, 0f, 1f, ManzaraVarliklari.C(0.150f, 0.140f, 0.126f)), new Is(B4 + "Doga_Green", "KAYA", 0.3f, 0f, 1f, ManzaraVarliklari.C(0.085f, 0.105f, 0.045f)), new Is(B4 + "RayCelik", "BOYA", 0.4f, 0.55f), new Is(B4 + "RayTraversi", "AHSAP", 0.7f),
            new Is(B4 + "Tren_Base", "PLAKA", 0.6f, 0.3f, 0.5f), new Is(B4 + "Tren_Black", "PLAKA", 0.6f, 0.25f, 0.5f), new Is(B4 + "Tren_Coal", "KOMUR", 0.2f), new Is(B4 + "Tren_Container", "PLAKA", 0.6f, 0.3f, 0.6f),
            new Is(B4 + "Tren_DarkWood", "AHSAP", 0.6f), new Is(B4 + "Tren_Grey", "PLAKA", 0.6f, 0.35f, 0.5f), new Is(B4 + "Tren_LightWood", "AHSAP", 0.6f),
            new Is(B4 + "Ucaksavar_Celik", "BOYA", 0.6f, 0.3f), new Is(B4 + "Ucaksavar_Kum", "CUVAL", 0.4f),
            new Is(B4 + "Yapi_Ahsap", "AHSAP"), new Is(B4 + "Yapi_Asfalt", "ASFALT"), new Is(B4 + "Yapi_Beton", "BETON", 0.6f), new Is(B4 + "Yapi_Cam", "CAM", 0f), new Is(B4 + "Yapi_Cati", "KIREMIT"),
            new Is(B4 + "Yapi_Duvar", "BOYA", 0.7f), new Is(B4 + "Yapi_KumTorbasi", "CUVAL", 0.4f), new Is(B4 + "Yapi_Metal", "SAC", 0.6f, 0.35f), new Is(B4 + "Yapi_PistCizgisi", "ASFALT", 0.5f),
            new Is(B4 + "Yapi_Tas", "TAS"), new Is(B4 + "Yapi_Yesil", "SAC", 0.6f, 0.2f),
            new Is(B5 + "Enkaz", "PLAKA", 0.8f, 0.9f), new Is(B5 + "Gemi_Cam", "CAM", 0f), new Is(B5 + "Gemi_Govde", "PLAKA", 0.7f, 0.42f), new Is(B5 + "Gemi_Guverte", "PLAKA", 0.8f, 0.3f),
            new Is(B5 + "Gemi_Karina", "PLAKA", 0.7f, 0.3f), new Is(B5 + "Gemi_Koyu", "PLAKA", 0.6f, 0.35f), new Is(B5 + "Kumsal_Engel", "PLAKA", 0.6f, 0.8f, 0.5f),
        };

        public static void Uygula(string onek = "Assets/")
        {
            Shader s = Shader.Find("NU36/YapiYuzeyi");
            if (s == null || ShaderUtil.ShaderHasError(s)) throw new System.InvalidOperationException("NU36/YapiYuzeyi missing or broken");
            Texture2D gurultu = ManzaraVarliklari.Doku("Gurultu.png");
            foreach (Is i in Isler)
            {
                if (!i.Yol.StartsWith(onek)) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(i.Yol + ".mat");
                if (m == null) throw new System.InvalidOperationException("No material " + i.Yol);
                Texture doku = i.Tur == "ASFALT" || i.Tur == "BETON" ? null : m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                Color renk = i.Renk ?? m.GetColor("_BaseColor");
                float metal = m.GetFloat("_Metallic"), parlak = m.GetFloat("_Smoothness");
                m.shader = s;
                m.SetColor("_BaseColor", renk);
                m.SetTexture("_BaseMap", doku);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", parlak);
                m.SetTexture("_Gurultu", gurultu);
                foreach (string t in Turler) m.DisableKeyword("_YAPI_" + t);
                m.EnableKeyword("_YAPI_" + i.Tur);
                m.SetFloat("_Yapi", System.Array.IndexOf(Turler, i.Tur));
                m.SetFloat("_Kir", i.Kir);
                m.SetFloat("_Pas", i.Pas);
                m.SetFloat("_Boyut", i.Boyut);
                EditorUtility.SetDirty(m);
            }
        }
    }
}
