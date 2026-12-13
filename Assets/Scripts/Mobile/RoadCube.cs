using UnityEngine;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    internal sealed class RoadCube
    {
        private readonly Image shadow;
        private readonly Image face;
        private readonly Image edge;
        private readonly Image mouth;
        private readonly RectTransform leftEye;
        private readonly RectTransform rightEye;
        private readonly RectTransform body;
        private readonly float size;

        internal RoadCube(RoadTheme theme, RectTransform parent, float size, int style = 0,
            string outfit = null, string accessory = null)
        {
            this.size = size;
            float ratio = size / 100;
            shadow = theme.Box(parent, "Küp gölgesi", 0, 0, size * .88f, size * .24f,
                new Color(.04f, .03f, .10f, .44f), Mathf.Max(4, (int)(11 * ratio)));
            body = RoadTheme.Place(parent, "Küp", 0, 0, size, size);
            body.pivot = new Vector2(.5f, .5f);
            var clothes = new RoadWardrobeArt(theme, body, size);
            clothes.Behind(outfit, accessory);
            int radius = Mathf.Max(6, Mathf.RoundToInt(20 * ratio));
            edge = theme.Box(body, "Yüzey", 0, 6 * ratio, size, size, RoadTheme.Amber, radius);
            face = theme.Box(body, "Yüz", 0, 0, size, size * .95f, RoadTheme.Amber, radius);
            theme.Box(body, "Işık", 13 * ratio, 9 * ratio, 52 * ratio, 5 * ratio,
                new Color(1, 1, 1, .58f), Mathf.Max(2, (int)(3 * ratio)));
            leftEye = Eye(30);
            rightEye = Eye(70);
            mouth = Box(39, 61, 22, 15, RoadTheme.Ink, 7);
            Box(44, 69, 12, 5, RoadTheme.Pink, 2);
            Color blush = new Color(.95f, .27f, .40f, .52f);
            Box(12, 56, 14, 6, blush, 3);
            Box(74, 56, 14, 6, blush, 3);

            // A worn crown takes the place of the skin's built-in headwear.
            bool crown = accessory == "accessory_3";
            switch (style)
            {
                case 1:
                    Box(20, 26, 20, 5, RoadTheme.Ink, 2).rectTransform.localRotation = Quaternion.Euler(0, 0, -14);
                    Box(60, 29, 20, 5, RoadTheme.Ink, 2).rectTransform.localRotation = Quaternion.Euler(0, 0, 14);
                    break;
                case 2:
                    Icon("spark", 69, 7, 24, RoadTheme.Cream);
                    Icon("spark", 57, 18, 12, RoadTheme.Cream);
                    break;
                case 3 when !crown:
                    for (int i = 0; i < 5; i++)
                        Box(7 + i * 16, i % 2 == 0 ? -4 : -10, 24, 22, RoadTheme.Cream, 11);
                    break;
                case 4:
                    if (!crown)
                    {
                        Box(42, -9, 16, 27, RoadTheme.Ink, 8);
                        Box(47, -23, 7, 22, RoadTheme.Ink, 3);
                        Box(41, -30, 19, 18, RoadTheme.Pink, 9);
                    }
                    if (accessory != "accessory_1")
                    {
                        Box(-6, 35, 10, 26, RoadTheme.Ink, 4);
                        Box(96, 35, 10, 26, RoadTheme.Ink, 4);
                    }
                    break;
                case 5 when !crown:
                    Color ribbon = RoadTheme.Hex(0xEF4B80);
                    Box(11, -8, 34, 23, ribbon, 11);
                    Box(48, -8, 34, 23, ribbon, 11);
                    Box(39, -5, 17, 18, RoadTheme.Cream, 8);
                    break;
                case 6:
                    Box(10, 30, 35, 26, RoadTheme.Ink, 10);
                    Box(55, 30, 35, 26, RoadTheme.Ink, 10);
                    Box(40, 36, 21, 5, RoadTheme.Ink, 2);
                    Box(18, 35, 14, 5, RoadTheme.Mint, 2);
                    Box(63, 35, 14, 5, RoadTheme.Mint, 2);
                    break;
                case 7:
                    Box(2, 12, 96, 14, RoadTheme.Ink, 6);
                    if (accessory != "accessory_2")
                    {
                        Box(70, 8, 23, 22, RoadTheme.Pink, 10);
                        Icon("spark", 74, 11, 15, RoadTheme.Cream);
                    }
                    break;
                case 8:
                    Box(10, -12, 24, 25, RoadTheme.Ink, 10);
                    Box(66, -12, 24, 25, RoadTheme.Ink, 10);
                    Box(15, -6, 14, 14, RoadTheme.Pink, 7);
                    Box(71, -6, 14, 14, RoadTheme.Pink, 7);
                    Box(16, 28, 28, 31, RoadTheme.Ink, 14);
                    Box(56, 28, 28, 31, RoadTheme.Ink, 14);
                    Box(24, 34, 9, 12, RoadTheme.Cream, 5);
                    Box(64, 34, 9, 12, RoadTheme.Cream, 5);
                    break;
                case 9 when !crown:
                    Box(15, -22, 70, 34, RoadTheme.Hex(0x483567), 7);
                    Box(15, 2, 70, 10, RoadTheme.Pink, 3);
                    Box(3, 11, 94, 8, RoadTheme.Hex(0x483567), 4);
                    Icon("star", 39, -20, 21, RoadTheme.Amber);
                    break;
                case 10 when !crown:
                    Box(24, -5, 52, 12, RoadTheme.Cream, 6);
                    Icon("star", 34, -24, 32, RoadTheme.Amber);
                    Icon("spark", 10, 8, 20, RoadTheme.Cream);
                    Icon("spark", 73, 7, 17, RoadTheme.Cream);
                    break;
                case 11 when !crown:
                    Icon("crown", 22, -32, 56, RoadTheme.Amber);
                    Icon("diamond", 43, -4, 14, RoadTheme.Pink);
                    break;
            }
            clothes.InFront(outfit, accessory);

            Image Box(float x, float y, float w, float h, Color color, int round) =>
                theme.Box(body, "Detail", x * ratio, y * ratio, w * ratio, h * ratio, color,
                    Mathf.Max(2, Mathf.RoundToInt(round * ratio)));

            void Icon(string name, float x, float y, float width, Color color) =>
                theme.Icon(body, name, x * ratio, y * ratio, width * ratio, color);

            RectTransform Eye(float x)
            {
                Image eye = Box(x, 44, 12, 20, RoadTheme.Ink, 6);
                eye.rectTransform.pivot = new Vector2(.5f, .5f);
                theme.Box(eye.rectTransform, "Catchlight", 2 * ratio, 3 * ratio, 4 * ratio, 5 * ratio,
                    RoadTheme.Cream, Mathf.Max(1, (int)(ratio * 2)));
                return eye.rectTransform;
            }
        }

        internal void Draw(Vector2 center, float rise, float squash, float tilt, Color color, bool surprised = false)
        {
            float shadowScale = 1 - Mathf.Clamp01(rise / (size * 0.8f)) * .30f;
            float shadowWidth = size * .88f * shadowScale;
            RoadTheme.Move(shadow.rectTransform, center.x - shadowWidth / 2, center.y + size * .27f,
                shadowWidth, size * .24f);
            body.anchoredPosition = new Vector2(center.x, -center.y + rise + size * .18f);
            body.localRotation = Quaternion.Euler(0, 0, tilt);
            body.localScale = new Vector3(1 + squash, 1 - squash, 1);
            float blink = Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(Time.unscaledTime + size * .013f, 3.8f) - 1) * 14);
            leftEye.localScale = rightEye.localScale = new Vector3(1, Mathf.Max(.12f, blink), 1);
            face.color = color;
            edge.color = Color.Lerp(color, RoadTheme.Ink, .35f);
            mouth.rectTransform.anchoredPosition = size * (surprised ? new Vector2(.405f, -.56f) : new Vector2(.39f, -.61f));
            mouth.rectTransform.sizeDelta = size * (surprised ? new Vector2(.19f, .23f) : new Vector2(.22f, .14f));
        }
    }
}
