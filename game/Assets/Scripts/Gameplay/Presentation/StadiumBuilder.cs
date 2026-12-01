// Builds the stadium around the field in code: mown outfield, two-tier stands with a painted crowd,
// roof, floodlight towers, advertising boards, sight screen and sky. All textures are generated at
// start-up, so the ground needs no art files. Real stadium models can replace this piece by piece.
// Every sponsor and ground name is invented.
using UnityEngine;
using UnityEngine.UI;

namespace Crease.Game.Presentation
{
    public static class StadiumBuilder
    {
        static readonly string[] Sponsors = { "ZENITH", "NOVA TEA", "PEAK SPORTS", "ORBIT MOBILE", "KESTREL AIR", "LUMEN BANK" };
        static readonly string[] SponsorColours = { "#0d3b8c", "#b3261e", "#0f7a4a", "#f2b90c", "#3a2a7a", "#111a2b" };

        public sealed class Look
        {
            public Color SkyTop, SkyHorizon, GrassA, GrassB, Pitch, Seats, Roof, Light;
        }

        public static Look DayLook()
        {
            return new Look
            {
                SkyTop = Hex("#2f7fd6"), SkyHorizon = Hex("#cfe6f7"), GrassA = Hex("#4d8f3f"), GrassB = Hex("#437f37"),
                Pitch = Hex("#cdb98a"), Seats = Hex("#3f6fb0"), Roof = Hex("#e3e7ee"), Light = Hex("#fff6e0"),
            };
        }

        // centre: middle of the field in world space. radius: boundary distance in metres.
        public static void Build(Transform parent, Vector3 centre, float radius, Material lit, Material unlit, Look look, Transform pitch)
        {
            var root = new GameObject("Stadium").transform;
            root.SetParent(parent, false);
            root.localPosition = centre;
            var rnd = new System.Random(1234);

            // Outfield: a disc with mowing stripes along the line of the pitch.
            int stripes = Mathf.RoundToInt((radius * 2 + 12) / 5f);
            var grass = MakeTexture(1024, 1024, (x, y) =>
            {
                float u = x / 1024f, v = y / 1024f;
                Color c = (Mathf.FloorToInt(u * stripes) % 2 == 0) ? look.GrassA : look.GrassB;
                float edge = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;          // 0 at centre, 1 at the edge of the disc
                c *= Mathf.Lerp(1.04f, 0.9f, Mathf.Clamp01((edge - 0.7f) / 0.3f));
                return c;
            }, rnd, 0.035f);
            var outfield = MeshObject(root, "Outfield", Disc(radius + 6f, 128), Material(lit, Color.white, grass));
            outfield.localPosition = new Vector3(0, -0.01f, 0);
            var apron = MeshObject(root, "Apron", Ring(radius + 6f, radius + 60f, 0f, 0f, 128, false), Material(lit, Hex("#5d6470"), null));
            apron.localPosition = new Vector3(0, -0.02f, 0);

            // Pitch: worn, with darker footmarks at both ends.
            if (pitch != null)
            {
                var pitchTex = MakeTexture(128, 1024, (x, y) =>
                {
                    Color c = look.Pitch;
                    foreach (float end in new[] { 0.1f, 0.9f })
                    {
                        float d = new Vector2((x - 64) / 64f, (y / 1024f - end) * 8f).magnitude;
                        c = Color.Lerp(c * 0.82f, c, Mathf.Clamp01(d));
                    }
                    float centreLine = Mathf.Abs(x - 64) / 64f;
                    return c * Mathf.Lerp(1.04f, 0.97f, centreLine);
                }, rnd, 0.05f);
                var r = pitch.GetComponent<Renderer>();
                r.material = Material(lit, Color.white, pitchTex);
            }

            // Stands: a lower and an upper tier, with seats and spectators painted into one texture.
            var crowd = CrowdTexture(look, rnd);
            var profile = new[]
            {
                new Vector3(radius + 5f, 0f, 0f), new Vector3(radius + 5f, 1.6f, 0.06f),        // front wall
                new Vector3(radius + 28f, 13f, 0.5f),                                           // lower tier
                new Vector3(radius + 30f, 13f, 0.53f), new Vector3(radius + 30f, 15f, 0.56f),   // concourse
                new Vector3(radius + 50f, 29f, 0.97f), new Vector3(radius + 50f, 33f, 1f),      // upper tier and back wall
            };
            MeshObject(root, "Stands", Lathe(profile, 160, 40f), Material(lit, Color.white, crowd));

            // Roof canopy over the upper tier, seen from below.
            var roof = MeshObject(root, "Roof", Ring(radius + 34f, radius + 56f, 37f, 35f, 160, true), Material(lit, look.Roof, null));
            roof.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Floodlight towers with bright heads.
            var poleMat = Material(lit, Hex("#9aa1ad"), null);
            var headMat = Material(unlit, look.Light, null);
            for (int i = 0; i < 4; i++)
            {
                float a = (45 + i * 90) * Mathf.Deg2Rad;
                var basePos = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (radius + 60f);
                var pole = Primitive(root, PrimitiveType.Cylinder, "Floodlight pole", basePos + Vector3.up * 30f, new Vector3(1.6f, 30f, 1.6f), poleMat);
                pole.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var head = Primitive(root, PrimitiveType.Cube, "Floodlight head", basePos + Vector3.up * 61f, new Vector3(16f, 10f, 1.2f), headMat);
                head.LookAt(root.position + Vector3.up * 5f);
                head.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Advertising boards just outside the rope.
            BuildBoards(root, radius + 3.4f, 32);

            // Sight screen behind the bowler.
            var screen = Primitive(root, PrimitiveType.Cube, "Sight screen", new Vector3(0, 3.4f, radius + 4.4f), new Vector3(14f, 6.8f, 0.4f), Material(lit, Hex("#f4f4f0"), null));
            screen.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Sky dome.
            var skyTex = MakeTexture(4, 256, (x, y) =>
            {
                float v = y / 256f;
                return v < 0.5f ? look.SkyHorizon : Color.Lerp(look.SkyHorizon, look.SkyTop, Mathf.SmoothStep(0, 1, (v - 0.5f) / 0.5f));
            }, null, 0f);
            var skyMat = Material(unlit, Color.white, skyTex);
            skyMat.SetFloat("_Cull", 0f);
            var sky = Primitive(root, PrimitiveType.Sphere, "Sky", Vector3.zero, Vector3.one * 1100f, skyMat);
            var sr = sky.GetComponent<Renderer>();
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }

        static void BuildBoards(Transform root, float r, int count)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            float width = 2 * Mathf.PI * r / count - 0.3f;
            for (int i = 0; i < count; i++)
            {
                float a = (i + 0.5f) / count * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var go = new GameObject("Board " + (i + 1), typeof(RectTransform), typeof(Canvas));
                go.transform.SetParent(root, false);
                var rt = (RectTransform)go.transform;
                rt.localPosition = dir * r + Vector3.up * 0.6f;
                rt.localRotation = Quaternion.LookRotation(dir);
                rt.sizeDelta = new Vector2(width * 100f, 110f);
                rt.localScale = Vector3.one * 0.01f;
                go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

                int s = i % Sponsors.Length;
                var back = new GameObject("Back", typeof(RectTransform), typeof(Image));
                back.transform.SetParent(go.transform, false);
                var brt = (RectTransform)back.transform;
                brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
                back.GetComponent<Image>().color = Hex(SponsorColours[s]);

                var text = new GameObject("Name", typeof(RectTransform), typeof(Text));
                text.transform.SetParent(go.transform, false);
                var trt = (RectTransform)text.transform;
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
                var t = text.GetComponent<Text>();
                t.font = font; t.fontSize = 64; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter;
                t.color = s == 3 ? Hex("#1a1a1a") : Color.white;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.text = Sponsors[s];
            }
        }

        // ---------- textures ----------

        static Texture2D CrowdTexture(Look look, System.Random rnd)
        {
            // 16 seat rows per tile; v from 0 (front wall) to 1 (back wall), matching the lathe profile.
            Color[] shirts = { Hex("#e8e8e8"), Hex("#d94b3d"), Hex("#2f6fd0"), Hex("#f2c230"), Hex("#2a9d5c"), Hex("#f08a24"), Hex("#7d4bc0"), Hex("#1d1f26") };
            Color[] skins = { Hex("#b9825a"), Hex("#8f5e3c"), Hex("#c4946c"), Hex("#a06a43") };
            const int W = 512, H = 1024;
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)H;
                Color baseCol = v < 0.06f || (v > 0.5f && v < 0.56f) || v > 0.97f ? Hex("#2a3142") : look.Seats;
                for (int x = 0; x < W; x++) px[y * W + x] = baseCol;
            }
            // Spectators on the two tiers: a body and a head in each seat, a few empty seats.
            DrawCrowd(px, W, H, 0.06f, 0.5f, 22, rnd, shirts, skins);
            DrawCrowd(px, W, H, 0.56f, 0.97f, 22, rnd, shirts, skins);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }

        static void DrawCrowd(Color[] px, int W, int H, float v0, float v1, int rows, System.Random rnd, Color[] shirts, Color[] skins)
        {
            int y0 = (int)(v0 * H), y1 = (int)(v1 * H);
            float rowH = (y1 - y0) / (float)rows;
            int cols = 32;
            float colW = W / (float)cols;
            for (int r = 0; r < rows; r++)
            {
                int yb = y0 + (int)(r * rowH);
                for (int x = yb; x < yb + 2 && x < H; x++) for (int i = 0; i < W; i++) px[x * W + i] *= 0.7f;   // row edge shadow
                for (int c = 0; c < cols; c++)
                {
                    if (rnd.NextDouble() < 0.1) continue;
                    Color shirt = shirts[rnd.Next(shirts.Length)], skin = skins[rnd.Next(skins.Length)];
                    int cx = (int)(c * colW + colW / 2 + (rnd.NextDouble() - 0.5) * 3);
                    int bw = (int)(colW * 0.55f), bh = (int)(rowH * 0.45f);
                    for (int y = yb + 3; y < yb + 3 + bh && y < H; y++)
                        for (int x = cx - bw / 2; x < cx + bw / 2; x++) px[y * W + ((x % W) + W) % W] = shirt;
                    int hr = Mathf.Max(2, (int)(colW * 0.17f)), hy = yb + 3 + bh + hr;
                    for (int y = hy - hr; y <= hy + hr && y < H; y++)
                        for (int x = cx - hr; x <= cx + hr; x++)
                            if ((x - cx) * (x - cx) + (y - hy) * (y - hy) <= hr * hr) px[y * W + ((x % W) + W) % W] = skin;
                }
            }
        }

        delegate Color Painter(int x, int y);

        static Texture2D MakeTexture(int w, int h, Painter paint, System.Random rnd, float grain)
        {
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = paint(x, y);
                    if (rnd != null && grain > 0) c *= 1f + (float)(rnd.NextDouble() - 0.5) * 2f * grain;
                    c.a = 1;
                    px[y * w + x] = c;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }

        // ---------- meshes ----------

        static Mesh Disc(float r, int seg)
        {
            var v = new Vector3[seg + 1]; var uv = new Vector2[seg + 1]; var tri = new int[seg * 3];
            v[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v[i + 1] = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
                uv[i + 1] = new Vector2(0.5f + Mathf.Sin(a) * 0.5f, 0.5f + Mathf.Cos(a) * 0.5f);
                tri[i * 3] = 0; tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = (i + 1) % seg + 1;
            }
            return Finish(v, uv, tri);
        }

        // Flat ring between two radii and heights. facingDown makes it visible from below (a roof).
        static Mesh Ring(float r0, float r1, float y0, float y1, int seg, bool facingDown)
        {
            var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f, s = Mathf.Sin(a), c = Mathf.Cos(a);
                v[i * 2] = new Vector3(s * r0, y0, c * r0); v[i * 2 + 1] = new Vector3(s * r1, y1, c * r1);
                uv[i * 2] = new Vector2(i / (float)seg * 20f, 0); uv[i * 2 + 1] = new Vector2(i / (float)seg * 20f, 1);
                if (i == seg) break;
                int b = i * 2, k = i * 6;
                if (facingDown) { tri[k] = b; tri[k + 1] = b + 2; tri[k + 2] = b + 1; tri[k + 3] = b + 1; tri[k + 4] = b + 2; tri[k + 5] = b + 3; }
                else { tri[k] = b; tri[k + 1] = b + 1; tri[k + 2] = b + 2; tri[k + 3] = b + 1; tri[k + 4] = b + 3; tri[k + 5] = b + 2; }
            }
            return Finish(v, uv, tri);
        }

        // Revolves a profile (radius, height, v) around the centre. Faces point inwards, towards the field.
        static Mesh Lathe(Vector3[] profile, int seg, float uRepeat)
        {
            int n = profile.Length;
            var v = new Vector3[(seg + 1) * n]; var uv = new Vector2[v.Length];
            var tri = new int[seg * (n - 1) * 6];
            int t = 0;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f, s = Mathf.Sin(a), c = Mathf.Cos(a);
                for (int j = 0; j < n; j++)
                {
                    v[i * n + j] = new Vector3(s * profile[j].x, profile[j].y, c * profile[j].x);
                    uv[i * n + j] = new Vector2(i / (float)seg * uRepeat, profile[j].z);
                }
                if (i == seg) break;
                for (int j = 0; j < n - 1; j++)
                {
                    int p = i * n + j, q = (i + 1) * n + j;
                    tri[t++] = p; tri[t++] = p + 1; tri[t++] = q;
                    tri[t++] = q; tri[t++] = p + 1; tri[t++] = q + 1;
                }
            }
            return Finish(v, uv, tri);
        }

        static Mesh Finish(Vector3[] v, Vector2[] uv, int[] tri)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------- objects ----------

        static Transform MeshObject(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        static Transform Primitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            return go.transform;
        }

        static Material Material(Material source, Color color, Texture tex)
        {
            var m = new Material(source) { color = color };
            if (tex != null) m.SetTexture("_BaseMap", tex);
            return m;
        }

        static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
    }
}
