using System;
using System.Collections.Generic;
using UnityEngine;

namespace GundamGame.BossDomain
{
    /// <summary>
    /// Generates anti-aliased high-resolution procedural RGBA32 Sprites for the AAA Audition HUD:
    /// - 3D glossy glass arrow orbs, thick beveled directional arrows, 9-sliced frosted capsules,
    /// - Iconic red-core/white-rim Beat Orb, 4 crystalline shatter shard shapes, 4-point star flares,
    /// - Shockwave rings, glass fracture crack overlay, Gaussian soft glow, anamorphic streak & edge vignette.
    /// Zero external texture dependencies; cleanly disposes all GPU textures on Destroy.
    /// </summary>
    public sealed class AuditionProceduralSprites : IDisposable
    {
        public Sprite GlossyOrb { get; private set; }
        public Sprite OrbOutlineRing { get; private set; }
        public Sprite ArrowGlyph { get; private set; }
        public Sprite Capsule { get; private set; }
        public Sprite BeatOrb { get; private set; }
        public Sprite[] Shards { get; private set; }
        public Sprite StarSpark { get; private set; }
        public Sprite ShockwaveRing { get; private set; }
        public Sprite CrackOverlay { get; private set; }
        public Sprite SoftGlow { get; private set; }
        public Sprite EdgeVignette { get; private set; }
        public Sprite StreakFlare { get; private set; }
        public Sprite ShieldHex { get; private set; }

        readonly List<UnityEngine.Object> owned = new();

        public AuditionProceduralSprites()
        {
            GlossyOrb = BuildGlossyOrb(192);
            OrbOutlineRing = BuildOutlineRing(192);
            ArrowGlyph = BuildArrowGlyph(192);
            Capsule = BuildCapsule(128);
            BeatOrb = BuildBeatOrb(128);
            Shards = new[]
            {
                BuildShard(64, 0),
                BuildShard(64, 1),
                BuildShard(64, 2),
                BuildShard(64, 3),
            };
            StarSpark = BuildStarSpark(128);
            ShockwaveRing = BuildShockwaveRing(192);
            CrackOverlay = BuildCrackOverlay(192);
            SoftGlow = BuildSoftGlow(128);
            EdgeVignette = BuildEdgeVignette(192);
            StreakFlare = BuildStreakFlare(256, 64);
            ShieldHex = BuildShieldHex(96);
        }

        Sprite Register(Texture2D tex, Vector4 border = default)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            owned.Add(tex);
            owned.Add(sp);
            return sp;
        }

        static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>3D glossy spherical glass button (white base so Image.color tints into Sapphire, Ruby, Amber-Gold, or Flash White).</summary>
        Sprite BuildGlossyOrb(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = 1f - Smooth(0.92f, 0.985f, r);
                    if (alpha <= 0.001f) { px[y * size + x] = Color.clear; continue; }

                    // Spherical surface normal for crisp 3D depth shading
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Min(1f, r * r)));
                    // Base body gradient: brighter upper-left, deeper lower-right, bright bottom bounce
                    float ndl = Mathf.Clamp01(nx * -0.35f + ny * 0.55f + nz * 0.78f);
                    float shade = Mathf.Lerp(0.46f, 1.04f, ndl);

                    // Crisp outer dark-to-bright bevel rim (Audition orb glass rim look)
                    float rimOuter = Smooth(0.84f, 0.94f, r);
                    float rimInner = Smooth(0.75f, 0.86f, r) * (1f - Smooth(0.88f, 0.95f, r));
                    shade = Mathf.Lerp(shade, 0.34f, rimOuter * 0.65f);

                    // Upper curved glass specular highlight (classic glossy bubble reflection!)
                    float hx = (nx + 0.14f) / 0.62f;
                    float hy = (ny - 0.44f) / 0.30f;
                    float specDome = (1f - Smooth(0.55f, 1.0f, hx * hx + hy * hy)) * Smooth(0.08f, 0.55f, ny);

                    // Secondary crisp glint dot top-left
                    float gx = (nx + 0.34f) / 0.18f;
                    float gy = (ny - 0.50f) / 0.14f;
                    float glint = 1f - Smooth(0.25f, 1.0f, gx * gx + gy * gy);

                    // Bottom crescent bounce light
                    float bx = nx / 0.72f;
                    float by = (ny + 0.62f) / 0.24f;
                    float bounce = (1f - Smooth(0.35f, 1.0f, bx * bx + by * by)) * 0.28f;

                    float lum = Mathf.Clamp01(shade + rimInner * 0.28f + specDome * 0.52f + glint * 0.42f + bounce);
                    // Preserve tintability while adding pure white specular gleam
                    px[y * size + x] = new Color(lum, lum, lum, alpha);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        Sprite BuildOutlineRing(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float core = Smooth(0.78f, 0.85f, r) * (1f - Smooth(0.90f, 0.97f, r));
                    float halo = Mathf.Exp(-Mathf.Pow((r - 0.875f) / 0.095f, 2f)) * 0.55f;
                    float a = Mathf.Clamp01(core + halo);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        /// <summary>Chunky, razor-sharp Audition UP arrow with subtle bevel & dark drop-shadow for extreme readability.</summary>
        Sprite BuildArrowGlyph(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);

            static float ArrowMask(float ax, float ay)
            {
                // Triangle head: tip at (0, 0.58), base at y = 0.04, half-width = 0.54
                float headMask = 0f;
                if (ay >= 0.00f && ay <= 0.62f)
                {
                    float t = Mathf.Clamp01((0.58f - ay) / 0.54f);
                    float hw = t * 0.56f;
                    float dSide = hw - Mathf.Abs(ax);
                    float dBot = ay - 0.04f;
                    float dTop = 0.58f - ay;
                    float d = Mathf.Min(dSide, Mathf.Min(dBot, dTop));
                    headMask = Smooth(-0.025f, 0.025f, d);
                }
                // Rounded thick shaft: x in [-0.21, 0.21], y in [-0.54, 0.14]
                float dx = Mathf.Max(0f, Mathf.Abs(ax) - 0.19f);
                float dy = Mathf.Max(0f, Mathf.Abs(ay + 0.19f) - 0.31f);
                float shaftDist = 0.045f - Mathf.Sqrt(dx * dx + dy * dy);
                float shaftMask = Smooth(-0.025f, 0.025f, shaftDist);
                return Mathf.Max(headMask, shaftMask);
            }

            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float main = ArrowMask(nx, ny);
                    float shadow = ArrowMask(nx, ny + 0.07f);
                    float a = Mathf.Max(main, shadow * 0.55f);
                    if (a <= 0.001f) { px[y * size + x] = Color.clear; continue; }

                    // Subtle metallic vertical sheen on the arrow body
                    float sheen = Mathf.Lerp(0.86f, 1.0f, Smooth(-0.55f, 0.55f, ny));
                    float rgb = Mathf.Lerp(0.05f, sheen, main / Mathf.Max(0.001f, a));
                    px[y * size + x] = new Color(rgb, rgb, rgb, a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        /// <summary>9-sliced rounded pill capsule with frosted metallic rim.</summary>
        Sprite BuildCapsule(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rad = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 1f - Smooth(rad - 1.8f, rad + 0.8f, d);
                    if (a <= 0.001f) { px[y * size + x] = Color.clear; continue; }

                    // Bright top inner bevel for sleek glass bar look
                    float ny = dy / rad;
                    float bevel = Smooth(rad - 5f, rad - 1.5f, d) * 0.35f;
                    float topHighlight = Smooth(0.25f, 0.95f, ny) * 0.14f;
                    float lum = Mathf.Clamp01(0.82f + bevel + topHighlight);
                    px[y * size + x] = new Color(lum, lum, lum, a);
                }
            }
            tex.SetPixels(px);
            float b = size * 0.42f;
            return Register(tex, new Vector4(b, b, b, b));
        }

        /// <summary>Classic Audition Beat Orb: blazing crimson core, pure white luminous ring, outer halo.</summary>
        Sprite BuildBeatOrb(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 1f) { px[y * size + x] = Color.clear; continue; }

                    float outerGlow = Mathf.Exp(-r * r * 3.6f) * 0.65f;
                    float whiteRing = Smooth(0.46f, 0.55f, r) * (1f - Smooth(0.68f, 0.78f, r));
                    float core = 1f - Smooth(0.38f, 0.52f, r);
                    float hotCenter = 1f - Smooth(0.0f, 0.24f, r);

                    Color col = new Color(1f, 0.18f, 0.26f, 1f) * core
                              + new Color(1f, 0.85f, 0.88f, 1f) * hotCenter * 0.85f
                              + Color.white * whiteRing * 1.15f
                              + new Color(1f, 0.48f, 0.58f, 1f) * outerGlow * (1f - core * 0.5f);
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(core, whiteRing), outerGlow));
                    px[y * size + x] = new Color(Mathf.Clamp01(col.r), Mathf.Clamp01(col.g), Mathf.Clamp01(col.b), a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        /// <summary>Crystalline sharp glass shard polygon (4 distinct variants) with glossy edge bevel.</summary>
        Sprite BuildShard(int size, int variant)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);

            Vector2[] poly = variant switch
            {
                0 => new[] { new Vector2(0.05f, 0.90f), new Vector2(0.62f, -0.35f), new Vector2(-0.58f, -0.72f) },
                1 => new[] { new Vector2(-0.15f, 0.92f), new Vector2(0.66f, 0.12f), new Vector2(0.18f, -0.88f), new Vector2(-0.55f, -0.18f) },
                2 => new[] { new Vector2(0.12f, 0.88f), new Vector2(0.42f, -0.82f), new Vector2(-0.46f, -0.52f), new Vector2(-0.34f, 0.35f) },
                _ => new[] { new Vector2(-0.08f, 0.95f), new Vector2(0.32f, -0.15f), new Vector2(0.04f, -0.92f), new Vector2(-0.36f, 0.10f) },
            };

            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    var p = new Vector2(nx, ny);
                    float minEdge = 999f;
                    bool inside = true;
                    for (int i = 0; i < poly.Length; i++)
                    {
                        Vector2 a = poly[i];
                        Vector2 b = poly[(i + 1) % poly.Length];
                        Vector2 e = b - a;
                        // Clockwise winding check -> inward normal is (e.y, -e.x) normalized
                        Vector2 n = new Vector2(-e.y, e.x).normalized;
                        float side = Vector2.Dot(p - a, n);
                        if (side > 0f) inside = false;
                        minEdge = Mathf.Min(minEdge, Mathf.Abs(side));
                    }

                    float signedDist = inside ? minEdge : -minEdge;
                    float alpha = Smooth(-0.05f, 0.04f, signedDist);
                    if (alpha <= 0.001f) { px[y * size + x] = Color.clear; continue; }

                    // Faceted crystalline gradient + razor-bright outer glass highlight
                    float facet = Mathf.Clamp01(0.72f + nx * 0.22f + ny * 0.28f);
                    float edgeGleam = (1f - Smooth(0.02f, 0.18f, signedDist)) * 0.45f;
                    float lum = Mathf.Clamp01(facet + edgeGleam);
                    px[y * size + x] = new Color(lum, lum, lum, alpha);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        /// <summary>Razor-sharp glowing 4-point Audition star flare.</summary>
        Sprite BuildStarSpark(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float ax = Mathf.Abs(nx);
                    float ay = Mathf.Abs(ny);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    // Sharp 4-point cross spikes + subtle 45-deg diamond rays + glowing core
                    float spikeH = Mathf.Exp(-ay * 11f) * Mathf.Clamp01(1f - ax * 1.04f);
                    float spikeV = Mathf.Exp(-ax * 11f) * Mathf.Clamp01(1f - ay * 1.04f);
                    float diag = Mathf.Exp(-Mathf.Abs(ax - ay) * 14f) * Mathf.Clamp01(1f - r * 1.55f) * 0.45f;
                    float core = Mathf.Exp(-r * r * 14f);
                    float halo = Mathf.Exp(-r * r * 3.8f) * 0.35f;
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(spikeH, spikeV), Mathf.Max(core, diag)) + halo);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        Sprite BuildShockwaveRing(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.84f) / 0.055f, 2f));
                    float trail = Smooth(0.55f, 0.84f, r) * (1f - Smooth(0.84f, 0.94f, r)) * 0.38f;
                    float a = Mathf.Clamp01(ring + trail) * (1f - Smooth(0.92f, 1.0f, r));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        /// <summary>Jagged glass fracture crack web overlaid on broken orbs & mistake shields.</summary>
        Sprite BuildCrackOverlay(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);

            // 6 jagged fracture rays radiating from center with sharp kinks
            Vector2[][] branches =
            {
                new[] { new Vector2(0f, 0f), new Vector2(0.18f, 0.22f), new Vector2(0.45f, 0.28f), new Vector2(0.76f, 0.56f) },
                new[] { new Vector2(0f, 0f), new Vector2(-0.24f, 0.16f), new Vector2(-0.42f, 0.46f), new Vector2(-0.72f, 0.60f) },
                new[] { new Vector2(0f, 0f), new Vector2(0.22f, -0.18f), new Vector2(0.55f, -0.12f), new Vector2(0.82f, -0.34f) },
                new[] { new Vector2(0f, 0f), new Vector2(-0.14f, -0.28f), new Vector2(-0.44f, -0.44f), new Vector2(-0.62f, -0.74f) },
                new[] { new Vector2(0.18f, 0.22f), new Vector2(0.10f, 0.58f), new Vector2(0.24f, 0.84f) },
                new[] { new Vector2(-0.14f, -0.28f), new Vector2(0.14f, -0.58f), new Vector2(0.06f, -0.84f) },
            };

            static float SegDist(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                return Vector2.Distance(p, a + ab * t);
            }

            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.94f) { px[y * size + x] = Color.clear; continue; }

                    var p = new Vector2(nx, ny);
                    float dMin = 999f;
                    for (int b = 0; b < branches.Length; b++)
                        for (int s = 0; s < branches[b].Length - 1; s++)
                            dMin = Mathf.Min(dMin, SegDist(p, branches[b][s], branches[b][s + 1]));

                    float coreLine = 1f - Smooth(0.012f, 0.036f, dMin);
                    float glowLine = (1f - Smooth(0.02f, 0.09f, dMin)) * 0.45f;
                    float impactCore = Mathf.Exp(-r * r * 26f) * 0.85f;
                    float fadeOut = 1f - Smooth(0.75f, 0.94f, r);
                    float a = Mathf.Clamp01((coreLine + glowLine + impactCore) * fadeOut);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        Sprite BuildSoftGlow(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float r2 = nx * nx + ny * ny;
                    float a = Mathf.Clamp01(Mathf.Exp(-r2 * 4.2f) * (1f - Smooth(0.75f, 1.0f, Mathf.Sqrt(r2))));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        /// <summary>Transparent center, vibrant edge glow frame for danger/fever feedback without obstructing visibility.</summary>
        Sprite BuildEdgeVignette(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float rad = Mathf.Sqrt(nx * nx + ny * ny) * 0.78f;
                    float m = Mathf.Max(edge, rad);
                    float a = Smooth(0.56f, 1.02f, m);
                    px[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        Sprite BuildStreakFlare(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (h - 1f)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (w - 1f)) * 2f - 1f;
                    float a = Mathf.Exp(-ny * ny * 10f) * Mathf.Exp(-nx * nx * 2.8f) * (1f - Smooth(0.85f, 1f, Mathf.Abs(nx)));
                    px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        Sprite BuildShieldHex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inv = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float ax = Mathf.Abs(nx);
                    float ay = Mathf.Abs(ny);
                    // Rounded hexagon / diamond shield silhouette
                    float d = Mathf.Max(ax * 0.866f + ay * 0.5f, ay) - 0.84f;
                    float a = 1f - Smooth(-0.04f, 0.04f, d);
                    if (a <= 0.001f) { px[y * size + x] = Color.clear; continue; }
                    float rim = Smooth(-0.18f, -0.04f, d) * 0.30f;
                    float spec = Smooth(0.05f, 0.75f, ny) * 0.25f;
                    float lum = Mathf.Clamp01(0.76f + rim + spec);
                    px[y * size + x] = new Color(lum, lum, lum, a);
                }
            }
            tex.SetPixels(px);
            return Register(tex);
        }

        public void Dispose()
        {
            for (int i = 0; i < owned.Count; i++)
            {
                if (!owned[i]) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(owned[i]);
                else UnityEngine.Object.DestroyImmediate(owned[i]);
            }
            owned.Clear();
        }
    }
}
