using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RenkYolu.Grid;

namespace RenkYolu.Mobile
{
    internal sealed class RoadTheme
    {
        internal static readonly Color32 Background = Hex(0x101632);
        internal static readonly Color32 Panel = Hex(0x1B2349);
        internal static readonly Color32 Rim = Hex(0x414E80);
        internal static readonly Color32 Raised = Hex(0x2B3665);
        internal static readonly Color32 Cream = Hex(0xFFFAED);
        internal static readonly Color32 Muted = Hex(0xBAC5EB);
        internal static readonly Color32 Amber = Hex(0xFFCF57);
        internal static readonly Color32 Mint = Hex(0x61F0CA);
        internal static readonly Color32 Pink = Hex(0xFF96BA);
        internal static readonly Color32 Ink = Hex(0x171C3D);
        internal static readonly Color32 Lilac = Hex(0xC5AEFF);
        internal static readonly Color32 Sky = Hex(0x91D9FF);

        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        internal Font Display { get; } = Load("Inter-ExtraBold");
        internal Font Bold { get; } = Load("Inter-Bold");
        internal Font Body { get; } = Load("Inter-Regular");

        internal static Color32 Hex(uint rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        internal static Color32 ColorOf(TileColorType color)
        {
            return color switch
            {
                TileColorType.Red => Hex(0xFFA5B6),
                TileColorType.Blue => Hex(0x9EC9FF),
                TileColorType.Green => Hex(0x91E5BF),
                TileColorType.Yellow => Hex(0xFFE08B),
                TileColorType.Purple => Hex(0xCDB2FD),
                _ => Hex(0xFFBD95)
            };
        }

        internal Image Box(RectTransform parent, string name, float x, float y, float w, float h, Color color, int radius = 20)
        {
            return Picture(parent, name, x, y, w, h, color, Rounded(radius),
                radius < 2 ? Image.Type.Simple : Image.Type.Sliced);
        }

        internal Image Icon(RectTransform parent, string icon, float x, float y, float size, Color color) =>
            Picture(parent, icon, x, y, size, size, color, Symbol(icon), Image.Type.Simple);

        private readonly Texture2D islands = Resources.Load<Texture2D>("RenkYolu/Islands");

        internal void Scenery(RectTransform parent, float top, float size, bool dim)
        {
            var sky = Place(parent, "Islands", (540 - size) / 2, top, size, size).gameObject.AddComponent<RawImage>();
            sky.texture = islands;
            sky.raycastTarget = false;
            if (dim)
                Box(parent, "Twilight", (540 - size) / 2, top, size, size, new Color(.04f, .06f, .19f, .90f), 0);
            float depth = size * (dim ? .65f : .24f);
            Picture(parent, "Horizon", (540 - size) / 2, top + size - depth, size, depth + 1,
                Background, Symbol("fade"), Image.Type.Simple);
        }

        internal Text Text(RectTransform parent, string value, float x, float y, float w, float h,
            int size, Color color, Font font, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            RectTransform rt = Place(parent, value, x, y, w, h);
            Text text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.text = value;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        internal Button Button(RectTransform parent, string label, float x, float y, float w, float h,
            Color fill, Color ink, Action click, string icon = null)
        {
            int radius = Mathf.Min(22, (int)(h / 2));
            Image background = Box(parent, label, x, y, w, h, fill, radius);
            background.raycastTarget = true;
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.96f, 0.90f),
                pressedColor = new Color(0.76f, 0.70f, 0.82f),
                selectedColor = Color.white,
                disabledColor = new Color(0.60f, 0.57f, 0.67f, 0.68f),
                colorMultiplier = 1f,
                fadeDuration = 0.10f
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (click != null)
                button.onClick.AddListener(() => click());
            if (icon != null)
                Icon(background.rectTransform, icon, label.Length == 0 ? (w - 26) / 2 : 19, (h - 26) / 2, 26, ink);
            if (label.Length > 0)
            {
                float offset = icon == null ? 10 : 48;
                Text title = Text(background.rectTransform, label, offset, 0, w - offset - 10, h,
                    h >= 58 ? 24 : 20, ink, Bold, TextAnchor.MiddleCenter);
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 16;
                title.resizeTextMaxSize = title.fontSize;
            }

            return button;
        }

        internal Button Primary(RectTransform parent, string label, float x, float y, float w, float h,
            Action click, string icon = "right")
        {
            Box(parent, "Depth", x, y + 6, w, h, Hex(0xC77531), 22);
            Button button = Button(parent, label, x, y, w, h, Amber, Ink, click, icon);
            Box((RectTransform)button.transform, "Highlight", 22, 3, w - 44, 2,
                new Color(1, 1, 1, .36f), 1);
            return button;
        }

        internal static RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            Move(rect, x, y, w, h);
            return rect;
        }

        internal static void Move(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private readonly Texture2D atlas = Resources.Load<Texture2D>("RenkYolu/UiAtlas");
        private readonly Sprite[] rounds = new Sprite[RoadAtlas.Rounds.Length];

        internal Sprite Rounded(int radius)
        {
            int r = radius < 2 ? 0 : Math.Min(radius, rounds.Length - 1);
            if (rounds[r] == null)
                rounds[r] = Slice(RoadAtlas.Rounds[r], r + 1);
            return rounds[r];
        }

        internal Sprite Symbol(string name)
        {
            if (!sprites.TryGetValue(name, out Sprite sprite))
            {
                sprite = Slice(name == "fade" ? RoadAtlas.Fade : RoadAtlas.Icon(name), 0);
                sprites.Add(name, sprite);
            }
            return sprite;
        }

        private Sprite Slice(Rect rect, int border) => Sprite.Create(atlas, rect, Vector2.zero,
            100, 0, SpriteMeshType.FullRect, Vector4.one * border);

        private static Image Picture(RectTransform parent, string name, float x, float y, float w, float h,
            Color color, Sprite sprite, Image.Type type)
        {
            Image image = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = type;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Font Load(string name) =>
            Resources.Load<Font>("RenkYolu/Fonts/" + name) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
