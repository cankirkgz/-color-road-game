using System;
using UnityEngine;

namespace RenkYolu.Mobile
{
    // Keep coordinates shared by the offline baker and runtime sprite slices.
    internal static class RoadAtlas
    {
        internal const int Size = 512;
        internal static readonly string[] Icons =
        {
            "star", "gem", "play", "triangle", "hex", "flag", "crown",
            "diamond", "spark", "right", "check", "ring", "plus", "sun",
            "gear", "eye", "infinity", "list", "left", "up", "down",
            "close", "pause", "spike", "wall", "undo", "dot"
        };
        internal static readonly Rect Fade = new Rect(488, 2, 2, 128);
        internal static readonly Rect[] Rounds = RoundedRegions();

        internal static Rect Icon(string name)
        {
            int index = Array.IndexOf(Icons, name);
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown UI symbol");
            return new Rect(2 + index % 7 * 68, 2 + index / 7 * 68, 64, 64);
        }

        private static Rect[] RoundedRegions()
        {
            var regions = new Rect[32];
            int x = 2, y = 274, row = 0;
            for (int r = regions.Length - 1; r >= 0; r--)
            {
                int side = 2 * r + 8;
                if (x + side + 2 > Size)
                {
                    x = 2;
                    y += row + 4;
                    row = 0;
                }
                regions[r] = new Rect(x, y, side, side);
                row = Math.Max(row, side);
                x += side + 4;
            }
            return regions;
        }
    }
}
