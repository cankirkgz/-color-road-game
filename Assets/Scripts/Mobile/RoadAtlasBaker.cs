#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace RenkYolu.Mobile
{
    internal static class RoadAtlasBaker
    {
        [MenuItem("Huehop Atlas/Bake UI atlas")]
        public static void Bake()
        {
            const string path = "Assets/Resources/RenkYolu/UiAtlas.png";
            const int side = RoadAtlas.Size;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false);
            var pixels = new Color32[side * side];
            foreach (string icon in RoadAtlas.Icons)
                Paint(RoadAtlas.Icon(icon), Shape(icon));
            Paint(RoadAtlas.Fade, (x, y) => Mathf.SmoothStep(1, 0, y / 126));
            for (int r = 0; r < RoadAtlas.Rounds.Length; r++)
            {
                Rect region = RoadAtlas.Rounds[r];
                int radius = r;
                Paint(region, (x, y) =>
                {
                    float max = region.width - radius;
                    Vector2 rounded = new Vector2(Mathf.Clamp(x, radius, max), Mathf.Clamp(y, radius, max));
                    return radius == 0 ? 1 : Mathf.Clamp01(radius + .5f - Vector2.Distance(new Vector2(x, y), rounded));
                });
            }

            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            void Paint(Rect rect, Func<float, float, float> alpha)
            {
                // Extend edge pixels into the gutter for bilinear sampling.
                for (int y = -1; y <= rect.height; y++)
                for (int x = -1; x <= rect.width; x++)
                {
                    float value = alpha(Mathf.Clamp(x, 0, rect.width - 1) + .5f, Mathf.Clamp(y, 0, rect.height - 1) + .5f);
                    pixels[((int)rect.y + y) * side + (int)rect.x + x] =
                        new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * value));
                }
            }
        }

        private static Func<float, float, float> Shape(string name)
        {
            Vector2[] points = name switch
            {
                "star" => StarPoints(),
                "play" => new[] { P(-.26f, .38f), P(.38f, 0), P(-.26f, -.38f) },
                "triangle" => new[] { P(0, .43f), P(.44f, -.35f), P(-.44f, -.35f) },
                "hex" => new[] { P(-.39f, .21f), P(0, .45f), P(.39f, .21f), P(.39f, -.21f), P(0, -.45f), P(-.39f, -.21f) },
                "gem" => new[] { P(-.47f,.12f), P(-.25f,.37f), P(.25f,.37f), P(.47f,.12f), P(0,-.43f) },
                "flag" => new[] { P(-.32f,-.41f), P(-.32f,.40f), P(.39f,.40f), P(.20f,.14f),
                    P(.39f,-.10f), P(-.20f,-.10f), P(-.20f,-.41f) },
                "crown" => new[] { P(-.48f, .29f), P(-.22f, .03f), P(0, .44f), P(.22f, .03f),
                    P(.48f, .29f), P(.37f, -.32f), P(-.37f, -.32f) },
                "diamond" => new[] { P(0, 0.45f), P(0.34f, 0), P(0, -0.45f), P(-0.34f, 0) },
                "spark" => new[]
                {
                    P(0, 0.46f), P(0.11f, 0.11f), P(0.46f, 0), P(0.11f, -0.11f),
                    P(0, -0.46f), P(-0.11f, -0.11f), P(-0.46f, 0), P(-0.11f, 0.11f)
                },
                _ => null
            };
            return (x, y) =>
            {
                var p = new Vector2(x / 64 - 0.5f, y / 64 - 0.5f);
                float distance = points == null ? Stroke(name, p) : PolygonDistance(points, p);
                return Mathf.Clamp01(0.5f - distance * 64);
            };
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);

        private static float Stroke(string icon, Vector2 p)
        {
            float Line(float x1, float y1, float x2, float y2) =>
                SegmentDistance(p, P(x1, y1), P(x2, y2)) - 0.053f;

            float Arrow(Vector2 point) =>
                Mathf.Min(SegmentDistance(point, P(-0.30f, 0), P(0.29f, 0)),
                    Mathf.Min(SegmentDistance(point, P(0.08f, 0.21f), P(0.29f, 0)),
                        SegmentDistance(point, P(0.08f, -0.21f), P(0.29f, 0)))) - 0.055f;

            switch (icon)
            {
                case "right": return Arrow(p);
                case "check": return Mathf.Min(Line(-.32f, .01f, -.10f, -.22f), Line(-.10f, -.22f, .34f, .26f));
                case "ring": return Mathf.Abs(p.magnitude - .30f) - .084f;
                case "plus": return Mathf.Min(Line(0, -.32f, 0, .32f), Line(-.32f, 0, .32f, 0)) - .04f;
                case "sun":
                    float rays = Mathf.Cos(8 * Mathf.Atan2(p.y, p.x));
                    return Mathf.Min(p.magnitude - .22f, Mathf.Max(Mathf.Abs(p.magnitude - .36f) - .072f, .54f - rays));
                case "gear":
                    float teeth = Mathf.Cos(8 * Mathf.Atan2(p.y, p.x));
                    return Mathf.Max(.14f - p.magnitude, p.magnitude - (teeth > 0 ? .43f : .33f));
                case "eye":
                    float lid = Mathf.Max((p - P(0, .21f)).magnitude, (p + P(0, .21f)).magnitude);
                    return Mathf.Min(Mathf.Abs(lid - .46f) - .041f, p.magnitude - .115f);
                case "infinity":
                    float loop = (P(Mathf.Abs(p.x), p.y) - P(.20f, 0)).magnitude;
                    return Mathf.Abs(loop - .19f) - .055f;
                case "list":
                    return Mathf.Min(Mathf.Min(Line(-.10f, .26f, .34f, .26f), Line(-.10f, 0, .34f, 0)),
                        Mathf.Min(Line(-.10f, -.26f, .34f, -.26f), P(p.x + .32f,
                            Mathf.Abs(p.y) > .13f ? Mathf.Abs(p.y) - .26f : p.y).magnitude - .065f));
                case "left": return Arrow(-p);
                case "up": return Arrow(P(p.y, -p.x));
                case "down": return Arrow(P(-p.y, p.x));
                case "close": return Mathf.Min(Line(-.27f, -.27f, .27f, .27f), Line(-.27f, .27f, .27f, -.27f));
                case "pause": return Mathf.Min(Line(-.14f, -.29f, -.14f, .29f), Line(.14f, -.29f, .14f, .29f));
                case "spike":
                    return Mathf.Min(
                        Mathf.Min(Line(-.38f, -.23f, -.22f, .22f), Line(-.22f, .22f, 0, -.23f)),
                        Mathf.Min(Line(0, -.23f, .22f, .22f), Line(.22f, .22f, .38f, -.23f)));
                case "wall":
                    return Mathf.Min(Mathf.Min(Line(-.27f, -.29f, .29f, .27f), Line(-.32f, 0, 0, .32f)),
                        Line(0, -.32f, .32f, 0));
                case "undo":
                    return Mathf.Min(Mathf.Min(Line(-.31f, .05f, .24f, .05f), Line(-.31f, .05f, -.12f, .24f)),
                        Mathf.Min(Line(-.31f, .05f, -.12f, -.14f), Line(.24f, .05f, .24f, -.20f)));
                default: return p.magnitude - 0.13f;
            }
        }

        private static Vector2[] StarPoints()
        {
            var star = new Vector2[10];
            for (int i = 0; i < star.Length; i++)
            {
                float angle = Mathf.PI / 2 + i * Mathf.PI / 5;
                star[i] = P(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? 0.47f : 0.22f);
            }

            return star;
        }

        private static float PolygonDistance(Vector2[] points, Vector2 p)
        {
            bool inside = false;
            float distance = float.MaxValue;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % points.Length];
                distance = Mathf.Min(distance, SegmentDistance(p, a, b));
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }

            return inside ? -distance : distance;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 edge = b - a;
            return (p - a - Mathf.Clamp01(Vector2.Dot(p - a, edge) / edge.sqrMagnitude) * edge).magnitude;
        }
    }
}
#endif
