using UnityEngine;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>Lab 4 HUD: one outlined, centred label in the style of the mission text (built-in font, Turkish glyphs).</summary>
    public static class HudYazi
    {
        public static readonly Color Krem = new Color(0.93f, 0.85f, 0.65f);

        public static Text Yap(string ad, Transform ust, int boy, Vector2 kutu)
        {
            var t = new GameObject(ad, typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(ust, false);
            t.rectTransform.sizeDelta = kutu;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = boy;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.color = Krem;
            t.raycastTarget = false;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.02f, 0.015f, 0.01f, 0.95f);
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }
    }
}
