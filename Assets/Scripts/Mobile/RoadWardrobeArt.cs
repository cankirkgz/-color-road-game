using UnityEngine;
using static RenkYolu.Mobile.RoadTheme;

namespace RenkYolu.Mobile
{
    // Centre coordinates on a 100-unit canvas. Every piece uses the existing UI atlas.
    internal readonly struct RoadWardrobeArt
    {
        private readonly RoadTheme theme;
        private readonly RectTransform parent;
        private readonly float scale;

        internal RoadWardrobeArt(RoadTheme theme, RectTransform parent, float size)
        {
            this.theme = theme;
            this.parent = parent;
            scale = size / 100;
        }

        internal RectTransform Patch(float x, float y, float w, float h, Color color,
            float angle = 0, float radius = 50)
        {
            int r = Mathf.Max(2, Mathf.RoundToInt(Mathf.Min(radius, Mathf.Min(w, h) * .5f) * scale));
            var rect = theme.Box(parent, "Patch", x * scale, y * scale, w * scale, h * scale, color, r).rectTransform;
            rect.pivot = new Vector2(.5f, .5f);
            if (angle != 0)
                rect.localRotation = Quaternion.Euler(0, 0, angle);
            return rect;
        }

        internal void Mark(string symbol, float x, float y, float w, float h, Color color, float angle = 0)
        {
            var rect = theme.Icon(parent, symbol, x * scale, y * scale, w * scale, color).rectTransform;
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(w * scale, h * scale);
            if (angle != 0)
                rect.localRotation = Quaternion.Euler(0, 0, angle);
        }

        internal void Behind(string outfit, string accessory)
        {
            if (outfit == "outfit_2")
            {
                Patch(50, 48, 114, 113, Hex(0xC53B59), radius: 30);
                Patch(50, 47, 110, 107, Hex(0xFF7865), radius: 28);
            }
            if (accessory == "accessory_1")
            {
                Patch(50, 33, 115, 89, Ink, radius: 33);
                Patch(50, 34, 109, 83, Hex(0x7266DE), radius: 30);
                Patch(50, 39, 104, 82, Ink, radius: 27);
            }
            if (outfit == "outfit_3" || outfit == "outfit_4")
            {
                bool stars = outfit == "outfit_3";
                for (int side = -1; side <= 1; side += 2)
                {
                    Mark("triangle", 50 + side * 45, 82, 39, 52,
                        stars ? Hex(0x5036AC) : Hex(0x12644F), side * 17);
                    Mark("triangle", 50 + side * 42, 79, 35, 49,
                        stars ? Hex(0x9872FF) : Hex(0x4CCD88), side * 17);
                }
            }
        }

        internal void InFront(string outfit, string accessory)
        {
            switch (outfit)
            {
                case "outfit_1":
                    Patch(50, 93, 98, 23, Hex(0x264185), radius: 11);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Patch(50 + side * 24, 86, 52, 15, Cream, side * 17);
                        Patch(50 + side * 24, 86, 43, 4, Hex(0x3A74CB), side * 17);
                    }
                    Mark("diamond", 50, 97, 21, 23, Hex(0xE03B53));
                    Patch(50, 89, 15, 11, Hex(0xFF655C));
                    break;
                case "outfit_2":
                    Patch(50, 94, 105, 23, Hex(0xD63854), radius: 10);
                    Patch(50, 92, 103, 19, Hex(0xF6575A));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Patch(50 + side * 27, 84, 59, 15, Hex(0xFF8B73), side * 15);
                        Patch(50 + side * 15, 94, 5, 16, Cream, side * 8);
                        Patch(50 + side * 16, 100, 6, 6, Amber);
                    }
                    break;
                case "outfit_3":
                    Patch(50, 94, 97, 22, Hex(0x45309B));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Patch(50 + side * 27, 85, 58, 15, Hex(0x7356DD), side * 18);
                        Patch(50 + side * 27, 81, 49, 4, Amber, side * 18);
                        Mark("spark", 50 + side * 33, 91, 13, 14, Cream);
                    }
                    Patch(50, 91, 28, 28, Hex(0x5538AE));
                    Mark("star", 50, 90, 31, 31, Amber);
                    Mark("star", 50, 89, 16, 16, Cream);
                    break;
                case "outfit_4":
                    Patch(50, 94, 97, 21, Hex(0x116552));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Patch(50 + side * 35, 92, 30, 17, Hex(0x24AB71), side * 34);
                        Patch(50 + side * 24, 85, 54, 16, Hex(0x9DE564), side * 17);
                        Patch(50 + side * 25, 87, 32, 4, Hex(0x4FAC59), side * 17);
                    }
                    Mark("gem", 50, 91, 27, 24, Amber);
                    Mark("spark", 47, 87, 12, 12, Cream);
                    break;
            }

            switch (accessory)
            {
                case "accessory_1":
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Patch(50 + side * 50, 45, 21, 42, Ink);
                        Patch(50 + side * 55, 45, 15, 34, Hex(0x9B89FF));
                        Patch(50 + side * 57, 43, 7, 18, Mint);
                    }
                    break;
                case "accessory_2":
                    Patch(71, 9, 27, 12, Hex(0x16AC6F), 18);
                    Patch(93, 1, 24, 12, Hex(0x73D852), 46);
                    for (int i = 0; i < 5; i++)
                    {
                        float t = i * Mathf.PI * 2 / 5;
                        Patch(84 + 11 * Mathf.Sin(t), 10 - 11 * Mathf.Cos(t), 17, 17, Hex(0xFC537D));
                    }
                    Patch(84, 10, 17, 17, Amber);
                    Patch(82, 8, 7, 7, Cream);
                    break;
                case "accessory_3":
                    Mark("crown", 50, -6, 80, 49, Hex(0xDE822E));
                    Mark("crown", 50, -10, 78, 47, Amber);
                    Patch(50, 6, 62, 9, Hex(0xE38B34));
                    Patch(50, 4, 61, 6, Hex(0xFFF196));
                    Patch(50, -3, 27, 27, Hex(0x6742BE));
                    Mark("star", 50, -4, 23, 23, Cream);
                    Mark("spark", 15, -21, 17, 17, Cream);
                    Mark("spark", 85, -21, 17, 17, Cream);
                    break;
                case "accessory_4":
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Patch(50 + side * 40, -9, 10, 40, Hex(0x9C553E), -side * 26);
                        Patch(50 + side * 48, -11, 24, 9, Hex(0xCB793F), side * 28);
                        Patch(50 + side * 42, -16, 7, 26, Hex(0xF7B563), -side * 26);
                        Patch(50 + side * 48, 4, 22, 13, Hex(0x26AE70), side * 22);
                        Patch(50 + side * 31, 3, 22, 13, Hex(0x9DE564), -side * 35);
                        Patch(50 + side * 39, 9, 12, 12, Hex(0xEC4D68));
                    }
                    break;
            }
        }
    }

    internal sealed class RoadPet
    {
        private readonly RectTransform body;
        private readonly RectTransform leftEye;
        private readonly RectTransform rightEye;
        private readonly RectTransform leftWing;
        private readonly RectTransform rightWing;
        private readonly float size;
        private readonly float wingSpeed;

        internal RoadPet(RoadTheme theme, RectTransform parent, float size, string pet, string charm)
        {
            if (pet != "pet_1" && pet != "pet_2" && pet != "pet_3" && pet != "pet_4")
                return;

            this.size = size;
            body = Place(parent, pet, 0, 0, size, size);
            body.pivot = new Vector2(.5f, .5f);
            var art = new RoadWardrobeArt(theme, body, size);
            var fur = Cream;
            switch (pet)
            {
                case "pet_1":
                    for (int side = -1; side <= 1; side += 2)
                    {
                        art.Patch(50 + side * 22, 21, 23, 49, fur, -side * 13);
                        art.Patch(50 + side * 22, 19, 11, 31, Pink, -side * 13);
                    }
                    break;
                case "pet_2":
                    fur = Amber;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        art.Patch(50 + side * 15, 24, 5, 24, Hex(0x974A31), -side * 25);
                        art.Patch(50 + side * 20, 13, 12, 12, Amber);
                    }
                    leftWing = art.Patch(14, 38, 43, 25, Sky, -35);
                    rightWing = art.Patch(86, 38, 43, 25, Sky, 35);
                    wingSpeed = 25;
                    break;
                case "pet_3":
                    fur = Hex(0xAA91FF);
                    leftWing = art.Patch(14, 61, 35, 20, Hex(0x7D63E6), -34);
                    rightWing = art.Patch(86, 61, 35, 20, Hex(0x7D63E6), 34);
                    wingSpeed = 11;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        art.Mark("triangle", 50 + side * 25, 26, 32, 45, Amber, -side * 24);
                        art.Mark("triangle", 50 + side * 35, 39, 31, 39, fur, -side * 60);
                    }
                    art.Mark("triangle", 50, 23, 33, 43, Mint);
                    break;
                case "pet_4":
                    fur = Hex(0xFF9148);
                    art.Patch(87, 71, 23, 39, Hex(0xEF612F), -35);
                    art.Patch(94, 60, 22, 18, Cream, -35);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        art.Mark("triangle", 50 + side * 26, 28, 43, 53, fur, -side * 24);
                        art.Mark("triangle", 50 + side * 28, 27, 24, 30, Hex(0x8A3730), -side * 24);
                    }
                    break;
            }

            // Leave room below the eyes for every charm, including on the smallest cards.
            if (pet == "pet_2")
            {
                art.Patch(50, 84, 44, 22, Ink);
                art.Patch(50, 80, 55, 18, Amber);
                art.Patch(50, 70, 65, 23, Ink);
                art.Patch(50, 48, 70, 50, fur, radius: 24);
            }
            else
            {
                art.Patch(50, 65, 64, 54, Color.Lerp(fur, Ink, .23f));
                art.Patch(50, 55, 78, 59, fur, radius: 26);
                art.Patch(29, 85, 17, 17, fur);
                art.Patch(71, 85, 17, 17, fur);
            }
            if (pet == "pet_3")
            {
                art.Mark("star", 50, 34, 25, 25, Amber);
                art.Patch(50, 67, 37, 20, Mint);
            }
            if (pet == "pet_4")
            {
                art.Patch(31, 70, 39, 23, Cream, -20);
                art.Patch(69, 70, 39, 23, Cream, 20);
                art.Patch(50, 71, 31, 23, Cream);
            }
            leftEye = art.Patch(33, 54, 10, 16, Ink);
            rightEye = art.Patch(67, 54, 10, 16, Ink);
            new RoadWardrobeArt(theme, leftEye, size).Patch(4, 5, 4, 4, Cream);
            new RoadWardrobeArt(theme, rightEye, size).Patch(4, 5, 4, 4, Cream);
            art.Patch(50, 66, 11, 8, Ink);
            art.Patch(23, 64, 12, 6, Pink);
            art.Patch(77, 64, 12, 6, Pink);

            switch (charm)
            {
                case "charm_1":
                    art.Patch(68, 30, 20, 23, Hex(0xFA425C), -18, 6);
                    art.Patch(90, 25, 20, 23, Hex(0xFA425C), -6, 6);
                    art.Patch(79, 28, 14, 14, Amber);
                    break;
                case "charm_2":
                    art.Patch(72, 88, 14, 28, Hex(0xBB314F), 28);
                    art.Patch(50, 83, 70, 14, Hex(0xF94B5E));
                    art.Patch(32, 83, 7, 14, Cream, -13);
                    art.Patch(43, 83, 7, 14, Cream, -13);
                    break;
                case "charm_3":
                    art.Mark("ring", 50, -2, 77, 24, Amber, 8);
                    art.Mark("spark", 77, -8, 18, 18, Cream);
                    break;
                case "charm_4":
                    art.Patch(49, 24, 6, 23, Hex(0x137752), -14);
                    art.Patch(38, 15, 26, 15, Hex(0x55CF75), -28);
                    art.Patch(59, 9, 31, 17, Hex(0xA5EF62), 32);
                    break;
            }
        }

        internal void Show(Vector2 center, float time)
        {
            if (body == null)
                return;
            float bob = Mathf.Sin(time * 3.6f);
            body.anchoredPosition = new Vector2(center.x, -center.y + bob * size * .035f);
            body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 2.7f) * 5);
            float blink = Mathf.Abs(Mathf.Repeat(time, 3.4f) - 2.6f) * 13;
            leftEye.localScale = rightEye.localScale = new Vector3(1, Mathf.Clamp(blink, .14f, 1), 1);
            if (leftWing != null)
            {
                float beat = Mathf.Sin(time * wingSpeed);
                leftWing.localRotation = Quaternion.Euler(0, 0, -35 + beat * 24);
                rightWing.localRotation = Quaternion.Euler(0, 0, 35 - beat * 24);
            }
        }
    }
}
