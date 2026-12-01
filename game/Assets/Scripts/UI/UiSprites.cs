// Draws the interface's shapes and icons in code, so the HUD needs no image files yet.
// Each shape is rasterised once from a distance function and cached. Icons are described
// in a 32 x 32 grid with y pointing down, the same way the browser build's SVG icons are.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crease.UI
{
    public static class UiSprites
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // ---------- plain shapes ----------

        public static Sprite Circle => Get("circle", 128, Vector4.zero, (x, y) => Fill(Disc(x, y, 64, 64, 62)));
        public static Sprite Ring => Get("ring", 128, Vector4.zero, (x, y) => Stroke(Disc(x, y, 64, 64, 58), 7));

        // Rounded rectangle for panels and bars. Sliced, so it stretches to any size.
        public static Sprite Rounded => Get("rounded", 96, new Vector4(40, 40, 40, 40), (x, y) => Fill(RoundRect(x, y, 48, 48, 46, 46, 30)));

        // ---------- icons ----------

        // Shot icon: faint circle and pitch, with an arrow pointing where the shot goes.
        // phi in degrees: 0 = straight back past the bowler, positive = off side (right on screen).
        public static Sprite ShotIcon(float phi) => Get("shot" + phi, 128, Vector4.zero, (x, y) =>
        {
            Vector2 p = ToGrid(x, y, 128);
            float a = 0.45f * Stroke(Disc(p.x, p.y, 16, 16, 13) * 4, 2.2f * 4);
            a = Mathf.Max(a, 0.5f * Stroke(Segment(p, new Vector2(16, 13.4f), new Vector2(16, 19.6f)) * 4, 2.8f * 4));
            Vector2 tail = Rot(new Vector2(16, 17), phi), tip = Rot(new Vector2(16, 5), phi);
            Vector2 left = Rot(new Vector2(11.5f, 9.5f), phi), right = Rot(new Vector2(20.5f, 9.5f), phi);
            float d = Mathf.Min(Segment(p, tail, tip), Mathf.Min(Segment(p, left, tip), Segment(p, right, tip)));
            return Mathf.Max(a, Stroke(d * 4, 2.8f * 4));
        });

        // Defend: a shield outline.
        public static Sprite DefendIcon => Get("defend", 128, Vector4.zero, (x, y) =>
            Stroke(Polyline(ToGrid(x, y, 128), Shield, true) * 4, 2.4f * 4));

        // Loft: a rising curve with an arrowhead.
        public static Sprite LoftIcon => Get("loft", 128, Vector4.zero, (x, y) =>
        {
            Vector2 p = ToGrid(x, y, 128);
            float d = Mathf.Min(Polyline(p, LoftCurve, false), Polyline(p, LoftHead, false));
            return Stroke(d * 4, 2.6f * 4);
        });

        static readonly Vector2[] Shield =
        {
            new Vector2(16, 4), new Vector2(26, 8), new Vector2(26, 15), new Vector2(25, 19), new Vector2(22, 24),
            new Vector2(16, 28), new Vector2(10, 24), new Vector2(7, 19), new Vector2(6, 15), new Vector2(6, 8),
        };
        static readonly Vector2[] LoftHead = { new Vector2(27, 6), new Vector2(27, 14), new Vector2(19, 14) };
        static readonly Vector2[] LoftCurve = Bezier(new Vector2(4, 26), new Vector2(8, 8), new Vector2(20, 6), new Vector2(27, 14), 24);

        // ---------- rasterising ----------

        static Sprite Get(string key, int size, Vector4 border, Func<float, float, float> alpha)
        {
            Sprite s;
            if (Cache.TryGetValue(key, out s) && s != null) return s;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "ui-" + key };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f)) * 255));
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        // Distance d is in pixels; negative means inside the shape.
        static float Fill(float d) => Mathf.Clamp01(0.5f - d);
        static float Stroke(float d, float width) => Mathf.Clamp01(width * 0.5f + 0.5f - Mathf.Abs(d));

        static float Disc(float x, float y, float cx, float cy, float r) => new Vector2(x - cx, y - cy).magnitude - r;

        static float RoundRect(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(x - cx) - (hw - r), qy = Mathf.Abs(y - cy) - (hh - r);
            return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
            return (p - (a + ab * t)).magnitude;
        }

        static float Polyline(Vector2 p, Vector2[] pts, bool closed)
        {
            float d = float.MaxValue;
            int n = closed ? pts.Length : pts.Length - 1;
            for (int i = 0; i < n; i++) d = Mathf.Min(d, Segment(p, pts[i], pts[(i + 1) % pts.Length]));
            return d;
        }

        // Pixel centre to the 32 x 32 icon grid, y down.
        static Vector2 ToGrid(float x, float y, int size) => new Vector2(x / size * 32f, 32f - y / size * 32f);

        // Rotates a grid point about the centre. With y down, positive angles turn clockwise on screen.
        static Vector2 Rot(Vector2 p, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            float x = p.x - 16, y = p.y - 16;
            return new Vector2(16 + x * c - y * s, 16 + x * s + y * c);
        }

        static Vector2[] Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int steps)
        {
            var pts = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1 - t;
                pts[i] = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
            }
            return pts;
        }
    }
}
