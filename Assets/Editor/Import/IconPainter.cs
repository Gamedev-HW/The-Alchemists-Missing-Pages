using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PotionLab.EditorTools
{
    /// <summary>
    /// Paints the tutorial and shelf icons in Unity, in code: ui_guide_arrow (the gold arrow, pointing down),
    /// ui_guide_ring (the glowing ring around what to click) and ui_lock (the padlock on locked ingredients).
    /// They are saved as PNGs next to the other UI art, so they are imported like the rest of the art pack.
    /// Every shape is a signed distance function - how far a pixel is from the shape's edge, negative inside - which
    /// gives smooth, anti-aliased edges, outlines (a slightly bigger shape behind) and glows (fading with the distance).
    /// Runs from "Potion Lab > 1 - Set Up Assets"; change a colour or a size here and run it again.
    /// </summary>
    public static class IconPainter
    {
        static readonly string[] Names = { "ui_guide_arrow", "ui_guide_ring", "ui_lock" };

        static readonly Color GoldLight = Hex("#FFF2B8");
        static readonly Color Gold = Hex("#F2C25A");
        static readonly Color GoldDark = Hex("#C98A2A");
        static readonly Color Brown = Hex("#3A2412");
        static readonly Color Iron = Hex("#8D8799");
        static readonly Color IronDark = Hex("#4A4556");
        static readonly Color IronEdge = Hex("#2A2531");
        static readonly Color Steel = Hex("#A7A1B3");

        /// <summary>Paints all three icons (replacing the old files).</summary>
        public static void PaintAll()
        {
            string folder = UIFolder();
            if (folder == null)
            {
                Debug.LogWarning("[Potion Lab] Couldn't find the UI art (ui_bar.png), so the tutorial icons weren't painted.");
                return;
            }
            Save(folder, "ui_guide_arrow", Arrow());
            Save(folder, "ui_guide_ring", Ring());
            Save(folder, "ui_lock", Padlock());
        }

        /// <summary>Paints them only if one of them is missing (used before the scene is built).</summary>
        public static void PaintMissing()
        {
            foreach (string name in Names)
            {
                if (ArtFinder.FindTexture(name) != null) continue;
                PaintAll();
                return;
            }
        }

        // ---- the three icons (pixel coordinates from the top-left corner) ----

        /// <summary>120 x 150: a gold arrow with a dark outline and a soft glow; its tip is 10 px above the bottom.</summary>
        static Canvas Arrow()
        {
            var canvas = new Canvas(120, 150);
            Vector2[] arrow =
            {
                new Vector2(42, 14), new Vector2(78, 14), new Vector2(78, 74), new Vector2(104, 74),
                new Vector2(60, 140), new Vector2(16, 74), new Vector2(42, 74)
            };
            Func<Vector2, float> shape = p => Polygon(p, arrow);
            canvas.Glow(shape, new Color(Gold.r, Gold.g, Gold.b, 0.85f), 5f);
            canvas.Fill(p => shape(p) - 2.5f, Brown);                       // the outline
            canvas.Fill(p => shape(p) + 2.5f, p => VerticalGradient(p.y, 14f, 140f, GoldLight, Gold, GoldDark));
            canvas.Fill(p => Box(p, new Vector2(50, 22), new Vector2(56, 82), 0f), new Color(1f, 0.98f, 0.9f, 0.7f));   // shine
            return canvas;
        }

        /// <summary>256 x 256: a halo, a bright ring and a dashed gold ring on top of it, open in the middle.</summary>
        static Canvas Ring()
        {
            var canvas = new Canvas(256, 256);
            var centre = new Vector2(128, 128);
            const float radius = 104f;
            canvas.Fill(p => Circle(p, centre, 124f), p => new Color(Gold.r, Gold.g, Gold.b, Halo(Vector2.Distance(p, centre) / 124f)));
            Func<Vector2, float> band = p => Mathf.Abs(Vector2.Distance(p, centre) - radius) - 3f;
            canvas.Glow(band, new Color(Gold.r, Gold.g, Gold.b, 0.85f), 5f);
            canvas.Fill(band, Hex("#FFF0B8"));
            canvas.Fill(p => Dashed(p, centre, radius) ? Mathf.Abs(Vector2.Distance(p, centre) - radius) - 1.5f : 1f, Gold);
            return canvas;
        }

        /// <summary>96 x 112: an old iron padlock with a gold keyhole.</summary>
        static Canvas Padlock()
        {
            var canvas = new Canvas(96, 112);
            Func<Vector2, float> shackle = p => Shackle(p, new Vector2(48, 34), 22f, 52f);
            canvas.Fill(p => shackle(p) - 7f, IronEdge);
            canvas.Fill(p => shackle(p) - 3.5f, Steel);

            Func<Vector2, float> body = p => Box(p, new Vector2(12, 48), new Vector2(84, 104), 10f);
            canvas.Fill(p => body(p) - 2f, IronEdge);
            canvas.Fill(p => body(p) + 2f, p => VerticalGradient(p.y, 48f, 104f, Iron, Color.Lerp(Iron, IronDark, 0.5f), IronDark));
            canvas.Fill(p => Box(p, new Vector2(18, 54), new Vector2(78, 60), 3f), new Color(1f, 1f, 1f, 0.18f));

            Vector2[] slot = { new Vector2(44, 74), new Vector2(52, 74), new Vector2(50, 90), new Vector2(46, 90) };
            Func<Vector2, float> keyhole = p => Mathf.Min(Circle(p, new Vector2(48, 72), 8f), Polygon(p, slot));
            canvas.Fill(p => keyhole(p) - 1f, Brown);
            canvas.Fill(p => keyhole(p) + 1f, Gold);
            return canvas;
        }

        // ---- signed distance functions: negative inside the shape, positive outside, in pixels ----

        static float Circle(Vector2 p, Vector2 centre, float radius)
        {
            return Vector2.Distance(p, centre) - radius;
        }

        /// <summary>A rectangle from 'min' to 'max' with rounded corners.</summary>
        static float Box(Vector2 p, Vector2 min, Vector2 max, float cornerRadius)
        {
            Vector2 centre = (min + max) * 0.5f;
            Vector2 half = (max - min) * 0.5f;
            var q = new Vector2(Mathf.Abs(p.x - centre.x) - half.x + cornerRadius, Mathf.Abs(p.y - centre.y) - half.y + cornerRadius);
            var outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - cornerRadius;
        }

        /// <summary>Any polygon, given its corners in order (Inigo Quilez's sdPolygon).</summary>
        static float Polygon(Vector2 p, Vector2[] corners)
        {
            float distance = Vector2.Dot(p - corners[0], p - corners[0]);
            float sign = 1f;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i, i++)
            {
                Vector2 edge = corners[j] - corners[i];
                Vector2 toPoint = p - corners[i];
                Vector2 nearest = toPoint - edge * Mathf.Clamp01(Vector2.Dot(toPoint, edge) / Vector2.Dot(edge, edge));
                distance = Mathf.Min(distance, Vector2.Dot(nearest, nearest));
                bool above = p.y >= corners[i].y;
                bool below = p.y < corners[j].y;
                bool left = edge.x * toPoint.y > edge.y * toPoint.x;
                if ((above && below && left) || (!above && !below && !left)) sign = -sign;
            }
            return sign * Mathf.Sqrt(distance);
        }

        /// <summary>Distance to the padlock's shackle: the top half of a circle with two straight legs down to 'legsEnd'.</summary>
        static float Shackle(Vector2 p, Vector2 centre, float radius, float legsEnd)
        {
            float arc = p.y <= centre.y
                ? Mathf.Abs(Vector2.Distance(p, centre) - radius)
                : float.MaxValue;
            var left = new Vector2(centre.x - radius, centre.y);
            var right = new Vector2(centre.x + radius, centre.y);
            float leftLeg = Segment(p, left, new Vector2(left.x, legsEnd));
            float rightLeg = Segment(p, right, new Vector2(right.x, legsEnd));
            return Mathf.Min(arc, Mathf.Min(leftLeg, rightLeg));
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float along = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
            return Vector2.Distance(p, a + ab * along);
        }

        // ---- colours ----

        /// <summary>Top colour, middle colour (at 55 %), bottom colour.</summary>
        static Color VerticalGradient(float y, float top, float bottom, Color first, Color middle, Color last)
        {
            float t = Mathf.InverseLerp(top, bottom, y);
            return t < 0.55f ? Color.Lerp(first, middle, t / 0.55f) : Color.Lerp(middle, last, (t - 0.55f) / 0.45f);
        }

        /// <summary>The ring's halo: clear inside, brightest at 84 % of the radius, clear again at the edge.</summary>
        static float Halo(float t)
        {
            if (t < 0.72f) return 0f;
            return t < 0.84f ? Mathf.InverseLerp(0.72f, 0.84f, t) * 0.55f : (1f - Mathf.InverseLerp(0.84f, 1f, t)) * 0.55f;
        }

        /// <summary>14 px dashes with 10 px gaps around the ring.</summary>
        static bool Dashed(Vector2 p, Vector2 centre, float radius)
        {
            float angle = Mathf.Atan2(p.y - centre.y, p.x - centre.x) + Mathf.PI;
            return angle * radius % 24f < 14f;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }

        // ---- saving ----

        static string UIFolder()
        {
            string bar = ArtFinder.FindTexture("ui_bar");
            return bar != null ? ArtFinder.ParentFolder(bar) : null;
        }

        static void Save(string folder, string name, Canvas canvas)
        {
            string path = folder + "/" + name + ".png";
            Texture2D texture = canvas.ToTexture();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>A transparent picture that shapes are painted onto, one over the other.</summary>
        class Canvas
        {
            readonly int width;
            readonly int height;
            readonly Color[] pixels;

            public Canvas(int width, int height)
            {
                this.width = width;
                this.height = height;
                pixels = new Color[width * height];   // all clear
            }

            public void Fill(Func<Vector2, float> shape, Color color)
            {
                Fill(shape, p => color);
            }

            /// <summary>Paints the shape; its edge pixels are partly covered, which smooths the edge.</summary>
            public void Fill(Func<Vector2, float> shape, Func<Vector2, Color> paint)
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float coverage = Mathf.Clamp01(0.5f - shape(p));
                        if (coverage <= 0f) continue;
                        Color color = paint(p);
                        color.a *= coverage;
                        Blend(x, y, color);
                    }
                }
            }

            /// <summary>A soft glow around the shape that fades out over about 'reach' pixels.</summary>
            public void Glow(Func<Vector2, float> shape, Color color, float reach)
            {
                Fill(p => shape(p) - reach * 4f, p =>
                {
                    float outside = Mathf.Max(0f, shape(p));
                    return new Color(color.r, color.g, color.b, color.a * Mathf.Exp(-outside / reach));
                });
            }

            /// <summary>Paints 'color' over the pixel (y counts down from the top).</summary>
            void Blend(int x, int y, Color color)
            {
                int index = (height - 1 - y) * width + x;   // textures count rows from the bottom
                Color under = pixels[index];
                float alpha = color.a + under.a * (1f - color.a);
                if (alpha <= 0f) return;
                float keep = under.a * (1f - color.a);
                pixels[index] = new Color(
                    (color.r * color.a + under.r * keep) / alpha,
                    (color.g * color.a + under.g * keep) / alpha,
                    (color.b * color.a + under.b * keep) / alpha,
                    alpha);
            }

            public Texture2D ToTexture()
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.SetPixels(pixels);
                texture.Apply();
                return texture;
            }
        }
    }
}
