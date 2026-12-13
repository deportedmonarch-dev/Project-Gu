$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePass2 = $PSScriptRoot
$workDir = Split-Path -Parent (Split-Path -Parent $sourcePass2)
$exportPass2 = Join-Path $workDir 'export\pass2'
New-Item -ItemType Directory -Force -Path $exportPass2 | Out-Null

# Compile a fast C# raster helper in-memory for 2x supersampled organic SDF painting,
# RimWorld contour stroking, soft directional shading, and natural stone/wood/jade textures.
$csCode = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class RimRaster {
    public struct Rgba {
        public float R, G, B, A;
        public Rgba(float r, float g, float b, float a) { R = r; G = g; B = b; A = a; }
    }

    public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    public static float Smoothstep(float e0, float e1, float x) {
        float t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    // Deterministic smooth 2D value noise for gentle hand-crafted stone/wood variation
    private static float Hash2(int ix, int iy, int seed) {
        unchecked {
            uint h = (uint)(ix * 374761393 + iy * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return (h & 0xFFFFu) / 65535.0f;
        }
    }

    public static float Noise2(float x, float y, int seed) {
        int ix = (int)Math.Floor(x);
        int iy = (int)Math.Floor(y);
        float fx = x - ix;
        float fy = y - iy;
        float u = fx * fx * (3f - 2f * fx);
        float v = fy * fy * (3f - 2f * fy);
        float a = Hash2(ix, iy, seed);
        float b = Hash2(ix + 1, iy, seed);
        float c = Hash2(ix, iy + 1, seed);
        float d = Hash2(ix + 1, iy + 1, seed);
        return Lerp(Lerp(a, b, u), Lerp(c, d, u), v);
    }

    public static float Fbm(float x, float y, int seed) {
        return 0.65f * Noise2(x, y, seed) + 0.35f * Noise2(x * 2.03f + 7.1f, y * 2.03f - 3.4f, seed + 17);
    }

    // Signed distance helpers (negative = inside)
    public static float SdRoundBox(float px, float py, float cx, float cy, float hx, float hy, float r) {
        float dx = Math.Abs(px - cx) - hx + r;
        float dy = Math.Abs(py - cy) - hy + r;
        float ox = Math.Max(dx, 0f);
        float oy = Math.Max(dy, 0f);
        return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0f) - r;
    }

    public static float SdChamferBox(float px, float py, float cx, float cy, float hx, float hy, float ch) {
        float x = Math.Abs(px - cx);
        float y = Math.Abs(py - cy);
        float dBox = Math.Max(x - hx, y - hy);
        // 45-degree corner chamfer plane
        float dChamf = ((x + y) - (hx + hy - ch)) * 0.70710678f;
        return Math.Max(dBox, dChamf);
    }

    public static float SdEllipse(float px, float py, float cx, float cy, float rx, float ry) {
        float nx = (px - cx) / rx;
        float ny = (py - cy) / ry;
        float d = (float)Math.Sqrt(nx * nx + ny * ny);
        if (d < 1e-5f) return -Math.Min(rx, ry);
        // Approximate Euclidean distance near boundary
        float gx = nx / rx;
        float gy = ny / ry;
        float grad = (float)Math.Sqrt(gx * gx + gy * gy);
        return (d - 1.0f) / Math.Max(grad, 1e-4f);
    }

    public static float SdSuperEllipse(float px, float py, float cx, float cy, float rx, float ry, float p) {
        float nx = Math.Abs((px - cx) / rx);
        float ny = Math.Abs((py - cy) / ry);
        float s = (float)Math.Pow(Math.Pow(nx, p) + Math.Pow(ny, p), 1.0 / p);
        float avgR = 0.5f * (rx + ry);
        return (s - 1.0f) * avgR * 0.85f;
    }

    public class LayerCanvas {
        public int W, H; // supersampled resolution
        public float[] R, G, B, A;

        public LayerCanvas(int w, int h) {
            W = w; H = h;
            int n = w * h;
            R = new float[n]; G = new float[n]; B = new float[n]; A = new float[n];
        }

        public void BlendPixel(int x, int y, float sr, float sg, float sb, float sa) {
            if (sa <= 0.001f) return;
            int i = y * W + x;
            float dstA = A[i];
            float outA = sa + dstA * (1f - sa);
            if (outA <= 0.0001f) return;
            R[i] = (sr * sa + R[i] * dstA * (1f - sa)) / outA;
            G[i] = (sg * sa + G[i] * dstA * (1f - sa)) / outA;
            B[i] = (sb * sa + B[i] * dstA * (1f - sa)) / outA;
            A[i] = outA;
        }

        // Apply crisp RimWorld outer silhouette contour around combined alpha mask
        public void AddOuterOutline(float thicknessPx, float r, float g, float b) {
            float[] dist = new float[W * H];
            bool[] inside = new bool[W * H];
            for (int i = 0; i < W * H; i++) {
                inside[i] = A[i] > 0.45f;
                dist[i] = inside[i] ? 0f : 1e6f;
            }
            // Fast 2-pass Chamfer 3-4 distance transform
            for (int y = 1; y < H - 1; y++) {
                for (int x = 1; x < W - 1; x++) {
                    int i = y * W + x;
                    if (dist[i] == 0f) continue;
                    float m = dist[i];
                    m = Math.Min(m, dist[i - 1] + 1f);
                    m = Math.Min(m, dist[i - W] + 1f);
                    m = Math.Min(m, dist[i - W - 1] + 1.414f);
                    m = Math.Min(m, dist[i - W + 1] + 1.414f);
                    dist[i] = m;
                }
            }
            for (int y = H - 2; y >= 1; y--) {
                for (int x = W - 2; x >= 1; x--) {
                    int i = y * W + x;
                    if (dist[i] == 0f) continue;
                    float m = dist[i];
                    m = Math.Min(m, dist[i + 1] + 1f);
                    m = Math.Min(m, dist[i + W] + 1f);
                    m = Math.Min(m, dist[i + W + 1] + 1.414f);
                    m = Math.Min(m, dist[i + W - 1] + 1.414f);
                    dist[i] = m;
                }
            }
            // Composite outline BEHIND existing interior pixels for clean anti-aliased inner/outer transition
            for (int i = 0; i < W * H; i++) {
                float d = dist[i];
                if (d <= thicknessPx + 1.2f) {
                    float oa = 1f - Smoothstep(thicknessPx - 0.6f, thicknessPx + 1.0f, d);
                    if (oa > 0.001f) {
                        float fgA = A[i];
                        float outA = fgA + oa * (1f - fgA);
                        if (outA > 0.001f) {
                            R[i] = (R[i] * fgA + r * oa * (1f - fgA)) / outA;
                            G[i] = (G[i] * fgA + g * oa * (1f - fgA)) / outA;
                            B[i] = (B[i] * fgA + b * oa * (1f - fgA)) / outA;
                            A[i] = outA;
                        }
                    }
                }
            }
        }

        public void SaveDownsampledPng(string path, int outW, int outH) {
            int ss = W / outW;
            using (var bmp = new Bitmap(outW, outH, PixelFormat.Format32bppArgb)) {
                var rect = new Rectangle(0, 0, outW, outH);
                var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                byte[] buf = new byte[outW * outH * 4];
                for (int oy = 0; oy < outH; oy++) {
                    for (int ox = 0; ox < outW; ox++) {
                        float sr = 0, sg = 0, sb = 0, sa = 0;
                        for (int dy = 0; dy < ss; dy++) {
                            for (int dx = 0; dx < ss; dx++) {
                                int i = (oy * ss + dy) * W + (ox * ss + dx);
                                float a = A[i];
                                sr += R[i] * a;
                                sg += G[i] * a;
                                sb += B[i] * a;
                                sa += a;
                            }
                        }
                        float inv = 1f / (ss * ss);
                        sa *= inv;
                        int bi = (oy * outW + ox) * 4;
                        if (sa > 0.001f) {
                            float unpre = 1f / (sa * ss * ss);
                            buf[bi + 0] = (byte)Math.Max(0, Math.Min(255, Math.Round(sb * unpre)));
                            buf[bi + 1] = (byte)Math.Max(0, Math.Min(255, Math.Round(sg * unpre)));
                            buf[bi + 2] = (byte)Math.Max(0, Math.Min(255, Math.Round(sr * unpre)));
                            buf[bi + 3] = (byte)Math.Max(0, Math.Min(255, Math.Round(sa * 255f)));
                        }
                    }
                }
                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                bmp.UnlockBits(data);
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }

    // Material shaders (broad RimWorld value groups + restrained organic drift)
    static void StoneColor(float x, float y, float nx, float ny, float light, int seed, out float r, out float g, out float b) {
        // Gentle mineral cloudiness (±3.5 RGB) — never noisy gravel
        float grain = (Fbm(x * 0.09f, y * 0.09f, seed) - 0.5f) * 8.0f;
        // Core granite hue (slightly warmer gray-taupe matching Core BlocksGranite 105,95,97)
        float baseV = 112f + light * 58f + grain;
        r = baseV * 1.03f;
        g = baseV * 0.98f;
        b = baseV * 0.99f;
    }

    static void WoodColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        // Soft horizontal timber grain drift (±4 RGB)
        float streak = (Fbm(x * 0.045f, y * 0.24f, seed) - 0.5f) * 9.0f;
        float t = Clamp01(light);
        r = Lerp(62f, 148f, t) + streak * 1.1f;
        g = Lerp(39f, 107f, t) + streak * 0.8f;
        b = Lerp(22f, 70f, t) + streak * 0.5f;
    }

    static void JadeColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        // Muted earthy mineral celadon-jade (never bright neon green)
        float mineral = (Fbm(x * 0.11f, y * 0.11f, seed) - 0.5f) * 6.0f;
        float t = Clamp01(light);
        r = Lerp(68f, 114f, t) + mineral * 0.7f;
        g = Lerp(92f, 146f, t) + mineral;
        b = Lerp(56f, 94f, t) + mineral * 0.7f;
    }

    // =========================================================================
    // 1. SMALL STORAGE BOWL — R2-A (Overhead Stone Pedestal + Shallow Wood Dish)
    // =========================================================================
    public static void PaintSmallBowlA(string outPath) {
        int S = 256; // 2x supersampled for 128x128
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.05f, y * 0.05f, 11) - 0.5f) * 1.3f;
                // Low stepped stone plinth at bottom (compact front reveal)
                float dPlinth = SdChamferBox(x, y, 128, 224, 90 + wobble * 0.5f, 16, 6);
                if (dPlinth < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dPlinth);
                    float ly = Clamp01((240f - y) / 30f);
                    float r, g, b; StoneColor(x, y, 0, 0, -0.34f + ly * 0.24f, 101, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Segmented lower stone course (y=168..216, aligned cleanly with upper course)
                float dBase = SdChamferBox(x, y, 128, 192, 85 + wobble * 0.5f, 24, 6);
                if (dBase < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dBase);
                    float lx = 1f - Math.Abs(x - 120f) / 110f;
                    float ly = Clamp01((216f - y) / 48f);
                    float r, g, b; StoneColor(x, y, 0, 0, -0.08f + lx * 0.18f + ly * 0.12f, 102, out r, out g, out b);
                    if (y < 175) {
                        float seam = Smoothstep(175f, 169f, y);
                        r -= seam * 18f; g -= seam * 18f; b -= seam * 18f;
                    }
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Overhead square granite block cap & top surface (y=32..170 -> ~68% height!)
                float dTopBlock = SdChamferBox(x, y, 128, 101, 86 + wobble * 0.5f, 69, 10);
                if (dTopBlock < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dTopBlock);
                    bool isFront = y > 147f + wobble * 0.35f;
                    float light;
                    if (!isFront) {
                        float radial = 1f - Clamp01((float)Math.Sqrt((x - 122f) * (x - 122f) + (y - 88f) * (y - 88f)) / 120f);
                        light = 0.44f + radial * 0.32f;
                        float lip = (float)Math.Exp(-Math.Pow((y - 144f) / 3.2f, 2));
                        light += lip * 0.14f;
                    } else {
                        float lx = 1f - Math.Abs(x - 118f) / 110f;
                        light = 0.10f + lx * 0.16f - Clamp01((y - 147f) / 24f) * 0.09f;
                    }
                    float r, g, b; StoneColor(x, y, 0, 0, light, 103, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Soft contact shadow under wooden dish on stone deck
                float dShadow = SdEllipse(x, y, 128, 105, 72, 46);
                if (dShadow < 6f) {
                    float sa = (1f - Smoothstep(-4f, 6f, dShadow)) * 0.28f;
                    c.BlendPixel(x, y, 36, 31, 32, sa);
                }

                // Shallow wide circular wooden dish seated cleanly inside the stone top deck
                float bowlWobble = (Fbm(x * 0.055f, y * 0.055f, 23) - 0.5f) * 1.1f;
                float dWall = SdEllipse(x, y, 128, 98, 70 + bowlWobble, 47 + bowlWobble * 0.7f);
                if (dWall < 1.2f && y >= 80) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dWall);
                    float lx = 1f - Math.Abs(x - 118f) / 85f;
                    float ly = Clamp01((145f - y) / 55f);
                    float r, g, b; WoodColor(x, y, 0.22f + lx * 0.30f + ly * 0.12f, 201, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dRim = SdEllipse(x, y, 128, 88, 71 + bowlWobble, 48 + bowlWobble * 0.7f);
                if (dRim < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dRim);
                    float rimLight = 0.58f + (1f - Clamp01((y - 40f) / 96f)) * 0.24f - Clamp01((x - 128f) / 95f) * 0.10f;
                    float r, g, b; WoodColor(x, y, rimLight, 202, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dInner = SdEllipse(x, y, 128, 87, 57 + bowlWobble * 0.7f, 36.5f + bowlWobble * 0.5f);
                if (dInner < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dInner);
                    float depth = Clamp01((y - 50f) / 73f);
                    float radial = 1f - Clamp01((float)Math.Sqrt((x - 124f) * (x - 124f) + (y - 92f) * (y - 92f)) / 66f);
                    float light = 0.08f + depth * 0.24f + radial * 0.14f;
                    if (dInner > -5f) light -= Smoothstep(-5f, 0f, dInner) * 0.14f;
                    float r, g, b; WoodColor(x, y, light, 203, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(6.6f, 20f, 18f, 16f);
        c.SaveDownsampledPng(outPath, 128, 128);
    }

    // =========================================================================
    // 2. SMALL STORAGE BOWL — R2-B (Chamfered Stone Block + Thick-Lipped Dish)
    // =========================================================================
    public static void PaintSmallBowlB(string outPath) {
        int S = 256;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.06f, y * 0.06f, 31) - 0.5f) * 2.2f;
                // Stepped chamfered stone plinth foot
                float dFoot = SdChamferBox(x, y, 128, 218, 86 + wobble * 0.5f, 20, 14);
                if (dFoot < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dFoot);
                    float lx = 1f - Math.Abs(x - 120f) / 100f;
                    float r, g, b; StoneColor(x, y, 0, 0, -0.25f + lx * 0.18f, 301, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                // Narrowed recessed stone waist block
                float dWaist = SdChamferBox(x, y, 128, 185, 74 + wobble * 0.5f, 22, 10);
                if (dWaist < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dWaist);
                    float underShadow = Smoothstep(172f, 162f, y) * 0.20f;
                    float lx = 1f - Math.Abs(x - 120f) / 90f;
                    float r, g, b; StoneColor(x, y, 0, 0, -0.05f + lx * 0.22f - underShadow, 302, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                // Broad octagonal-chamfered stone top pedestal cap (y=42..166)
                float dCap = SdChamferBox(x, y, 128, 104, 88 + wobble * 0.6f, 62, 22);
                if (dCap < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dCap);
                    bool isFront = y > 144f + wobble * 0.4f;
                    float light;
                    if (!isFront) {
                        float radial = 1f - Clamp01((float)Math.Sqrt((x - 122f) * (x - 122f) + (y - 90f) * (y - 90f)) / 115f);
                        light = 0.44f + radial * 0.34f + (float)Math.Exp(-Math.Pow((y - 141f) / 3.5f, 2)) * 0.14f;
                    } else {
                        float lx = 1f - Math.Abs(x - 118f) / 105f;
                        light = 0.14f + lx * 0.22f;
                    }
                    float r, g, b; StoneColor(x, y, 0, 0, light, 303, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                // Contact shadow
                float dShadow = SdEllipse(x, y, 128, 106, 78, 48);
                if (dShadow < 6f) c.BlendPixel(x, y, 36, 31, 32, (1f - Smoothstep(-4f, 6f, dShadow)) * 0.28f);

                // Slightly thicker-walled warm wood vessel
                float bw = (Fbm(x * 0.055f, y * 0.055f, 37) - 0.5f) * 1.8f;
                float dWall = SdEllipse(x, y, 128, 97, 74 + bw, 51 + bw * 0.7f);
                if (dWall < 1.2f && y >= 76) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dWall);
                    float lx = 1f - Math.Abs(x - 118f) / 85f;
                    float r, g, b; WoodColor(x, y, 0.24f + lx * 0.32f, 304, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dRim = SdEllipse(x, y, 128, 82, 77 + bw, 52 + bw * 0.7f);
                if (dRim < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dRim);
                    float rimLight = 0.64f + (1f - Clamp01((y - 30f) / 104f)) * 0.22f;
                    float r, g, b; WoodColor(x, y, rimLight, 305, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dInner = SdEllipse(x, y, 128, 81, 59 + bw * 0.7f, 38 + bw * 0.5f);
                if (dInner < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dInner);
                    float depth = Clamp01((y - 43f) / 76f);
                    float light = 0.06f + depth * 0.26f;
                    if (dInner > -5f) light -= Smoothstep(-5f, 0f, dInner) * 0.14f;
                    float r, g, b; WoodColor(x, y, light, 306, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(6.6f, 20f, 18f, 16f);
        c.SaveDownsampledPng(outPath, 128, 128);
    }

    // =========================================================================
    // 3. LARGE STORAGE BOWL — R2-A (Broad Stone Dais + Wide Round Wooden Basin)
    // =========================================================================
    public static void PaintLargeBowlA(string outPath) {
        int S = 512; // 2x supersampled for 256x256
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.03f, y * 0.03f, 41) - 0.5f) * 4.0f;
                // Low grounded stone plinth step at bottom (no cabinet, ~18% total height)
                float dPlinth = SdChamferBox(x, y, 256, 444, 208 + wobble * 0.6f, 28, 14);
                if (dPlinth < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dPlinth);
                    float lx = 1f - Math.Abs(x - 240f) / 230f;
                    float r, g, b; StoneColor(x, y, 0, 0, -0.28f + lx * 0.18f, 401, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Broad monolithic granite dais (y=58..424 -> ~78% top deck, low front edge!)
                float dDais = SdChamferBox(x, y, 256, 241, 198 + wobble * 0.7f, 183, 18);
                if (dDais < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dDais);
                    float frontY = 368f + wobble * 0.5f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        float radial = 1f - Clamp01((float)Math.Sqrt((x - 244f) * (x - 244f) + (y - 200f) * (y - 200f)) / 260f);
                        light = 0.42f + radial * 0.34f + (float)Math.Exp(-Math.Pow((y - 364f) / 5.0f, 2)) * 0.14f;
                    } else {
                        // Broad single carved stone front face with subtle horizontal masonry course line (NO inset cabinet panels!)
                        float lx = 1f - Math.Abs(x - 240f) / 220f;
                        float course = y > 395f ? -0.10f : 0.05f;
                        float seam = (float)Math.Exp(-Math.Pow((y - 395f) / 2.2f, 2)) * 0.14f;
                        light = 0.10f + lx * 0.16f + course - seam;
                    }
                    float r, g, b; StoneColor(x, y, 0, 0, light, 402, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Contact shadow on stone dais
                float dShadow = SdEllipse(x, y, 256, 232, 178, 124);
                if (dShadow < 10f) c.BlendPixel(x, y, 36, 31, 32, (1f - Smoothstep(-6f, 10f, dShadow)) * 0.28f);

                // Broad circular shallow clan wooden basin (massive top-down storage area!)
                float bw = (Fbm(x * 0.028f, y * 0.028f, 43) - 0.5f) * 3.2f;
                float dWall = SdEllipse(x, y, 256, 224, 174 + bw, 128 + bw * 0.75f);
                if (dWall < 1.5f && y >= 188) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dWall);
                    float lx = 1f - Math.Abs(x - 236f) / 195f;
                    float r, g, b; WoodColor(x, y, 0.22f + lx * 0.28f, 403, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dRim = SdEllipse(x, y, 256, 204, 176 + bw, 129 + bw * 0.75f);
                if (dRim < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dRim);
                    float rimLight = 0.60f + (1f - Clamp01((y - 75f) / 258f)) * 0.22f;
                    float r, g, b; WoodColor(x, y, rimLight, 404, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dInner = SdEllipse(x, y, 256, 202, 148 + bw * 0.8f, 104 + bw * 0.6f);
                if (dInner < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dInner);
                    float depth = Clamp01((y - 98f) / 206f);
                    float radial = 1f - Clamp01((float)Math.Sqrt((x - 248f) * (x - 248f) + (y - 210f) * (y - 210f)) / 180f);
                    // Subtle board-join variation across broad storage floor (NO concentric circles!)
                    float plank = ((int)((x + 12) / 56) % 2 == 0) ? 0.025f : -0.015f;
                    float light = 0.10f + depth * 0.24f + radial * 0.12f + plank;
                    if (dInner > -10f) light -= Smoothstep(-10f, 0f, dInner) * 0.14f;
                    float r, g, b; WoodColor(x, y, light, 405, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(12.5f, 20f, 18f, 16f);
        c.SaveDownsampledPng(outPath, 256, 256);
    }

    // =========================================================================
    // 4. LARGE STORAGE BOWL — R2-B (Stepped Stone Platform + Rounded-Square Basin)
    // =========================================================================
    public static void PaintLargeBowlB(string outPath) {
        int S = 512;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.03f, y * 0.03f, 51) - 0.5f) * 4.0f;
                // Wide stepped base plinth
                float dPlinth = SdChamferBox(x, y, 256, 442, 212 + wobble * 0.6f, 28, 22);
                if (dPlinth < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dPlinth);
                    float lx = 1f - Math.Abs(x - 240f) / 230f;
                    float r, g, b; StoneColor(x, y, 0, 0, -0.26f + lx * 0.18f, 501, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                // Heavy corner-chamfered stone platform (solid, no cabinet legs)
                float dPlat = SdChamferBox(x, y, 256, 238, 200 + wobble * 0.7f, 184, 34);
                if (dPlat < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dPlat);
                    float frontY = 374f + wobble * 0.5f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        float radial = 1f - Clamp01((float)Math.Sqrt((x - 246f) * (x - 246f) + (y - 200f) * (y - 200f)) / 260f);
                        light = 0.44f + radial * 0.34f + (float)Math.Exp(-Math.Pow((y - 370f) / 5.0f, 2)) * 0.14f;
                    } else {
                        // Subtle corner stone buttress thickening at far left/right (organic stone block feel)
                        bool cornerBlock = Math.Abs(x - 256f) > 128f;
                        float lx = 1f - Math.Abs(x - 240f) / 220f;
                        light = (cornerBlock ? 0.16f : 0.04f) + lx * 0.14f;
                    }
                    float r, g, b; StoneColor(x, y, 0, 0, light, 502, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                // Contact shadow
                float dShadow = SdSuperEllipse(x, y, 256, 224, 174, 134, 3.2f);
                if (dShadow < 10f) c.BlendPixel(x, y, 36, 31, 32, (1f - Smoothstep(-6f, 10f, dShadow)) * 0.28f);

                // Broad rounded-square shallow timber trough-basin (p=3.3 super-ellipse)
                float bw = (Fbm(x * 0.028f, y * 0.028f, 53) - 0.5f) * 3.0f;
                float dWall = SdSuperEllipse(x, y, 256, 218, 170 + bw, 136 + bw * 0.75f, 3.3f);
                if (dWall < 1.5f && y >= 180) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dWall);
                    float lx = 1f - Math.Abs(x - 236f) / 195f;
                    float r, g, b; WoodColor(x, y, 0.22f + lx * 0.28f, 503, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dRim = SdSuperEllipse(x, y, 256, 198, 172 + bw, 134 + bw * 0.75f, 3.3f);
                if (dRim < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dRim);
                    float rimLight = 0.62f + (1f - Clamp01((y - 64f) / 268f)) * 0.22f;
                    float r, g, b; WoodColor(x, y, rimLight, 504, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dInner = SdSuperEllipse(x, y, 256, 196, 144 + bw * 0.8f, 108 + bw * 0.6f, 3.2f);
                if (dInner < 1.5f) {
                    float a = 1f - Smoothstep(-1.0f, 1.2f, dInner);
                    float depth = Clamp01((y - 88f) / 216f);
                    float plank = ((int)((x + 28) / 64) % 2 == 0) ? 0.03f : -0.02f;
                    float light = 0.10f + depth * 0.26f + plank;
                    if (dInner > -10f) light -= Smoothstep(-10f, 0f, dInner) * 0.14f;
                    float r, g, b; WoodColor(x, y, light, 505, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(12.5f, 20f, 18f, 16f);
        c.SaveDownsampledPng(outPath, 256, 256);
    }

    // =========================================================================
    // 5. FEEDING ALTAR — R2-A (Grounded Ideology-Style Stone Offering Altar)
    // =========================================================================
    public static void PaintFeedingAltarA(string outPath) {
        int S = 256;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.05f, y * 0.05f, 61) - 0.5f) * 1.2f;

                // Grounded low stepped altar base (Altar1x1_south proportion: ~18% front reveal)
                float dStep = SdChamferBox(x, y, 128, 224, 102 + wobble * 0.5f, 18, 6);
                if (dStep < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dStep);
                    float lx = 1f - Math.Abs(x - 122f) / 120f;
                    float r, g, b; StoneColor(x, y, 0, 0, -0.28f + lx * 0.16f, 601, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Subtle notched ritual back-step/crest at north edge (echoing Ideology altar silhouette)
                float dCrest = SdChamferBox(x, y, 128, 36, 48 + wobble * 0.5f, 14, 6);
                if (dCrest < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dCrest);
                    float r, g, b; StoneColor(x, y, 0, 0, 0.56f, 602, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Broad horizontal granite offering table top (y=32..212 -> ~80% top surface!)
                float dTable = SdChamferBox(x, y, 128, 122, 96 + wobble * 0.5f, 90, 8);
                if (dTable < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dTable);
                    float frontY = 186f + wobble * 0.35f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        float radial = 1f - Clamp01((float)Math.Sqrt((x - 124f) * (x - 124f) + (y - 104f) * (y - 104f)) / 135f);
                        float cross = (Math.Abs(x - 128f) < 9f || Math.Abs(y - 110f) < 8f) ? -0.06f : 0f;
                        float lip = (float)Math.Exp(-Math.Pow((y - 183f) / 3.0f, 2)) * 0.14f;
                        light = 0.48f + radial * 0.28f + cross + lip;
                    } else {
                        float lx = 1f - Math.Abs(x - 122f) / 115f;
                        light = 0.08f + lx * 0.16f - Clamp01((y - frontY) / 26f) * 0.12f;
                    }
                    float r, g, b; StoneColor(x, y, 0, 0, light, 603, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Raised carved stone offering platter sitting slightly proud of the altar surface
                float jw = (Fbm(x * 0.055f, y * 0.055f, 65) - 0.5f) * 1.1f;
                float dPlatterShadow = SdEllipse(x, y, 128, 114, 68, 49);
                if (dPlatterShadow < 5f) c.BlendPixel(x, y, 42, 38, 39, (1f - Smoothstep(-3f, 5f, dPlatterShadow)) * 0.24f);

                float dPlatterRim = SdEllipse(x, y, 128, 108, 66 + jw, 47 + jw * 0.7f);
                if (dPlatterRim < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dPlatterRim);
                    float rimL = 0.56f + (1f - Clamp01((y - 61f) / 94f)) * 0.20f;
                    float r, g, b; StoneColor(x, y, 0, 0, rimL, 604, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Thin restrained muted-jade mineral inlay band inside the stone platter lip (natural stonecraft, not bright green tech)
                float dJadeInlay = SdEllipse(x, y, 128, 108, 56 + jw * 0.8f, 39 + jw * 0.6f);
                if (dJadeInlay < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dJadeInlay);
                    float radial = 1f - Clamp01((float)Math.Sqrt((x - 122f) * (x - 122f) + (y - 98f) * (y - 98f)) / 70f);
                    float r, g, b; JadeColor(x, y, 0.28f + radial * 0.28f, 605, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Deepened, clearly readable carved stone offering basin for food materials
                float dOfferDish = SdEllipse(x, y, 128, 109, 49 + jw * 0.75f, 33 + jw * 0.55f);
                if (dOfferDish < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dOfferDish);
                    float depth = Clamp01((y - 76f) / 66f);
                    float radial = 1f - Clamp01((float)Math.Sqrt((x - 126f) * (x - 126f) + (y - 114f) * (y - 114f)) / 56f);
                    float light = -0.18f + depth * 0.26f + radial * 0.14f;
                    if (dOfferDish > -6f) light -= Smoothstep(-6f, 0f, dOfferDish) * 0.18f;
                    float r, g, b; StoneColor(x, y, 0, 0, light, 606, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(6.6f, 20f, 18f, 16f);
        c.SaveDownsampledPng(outPath, 128, 128);
    }

    // =========================================================================
    // 6. FEEDING ALTAR — R2-B (Stone & Dark-Wood Ritual Offering Altar + Jade Lip)
    // =========================================================================
    public static void PaintFeedingAltarB(string outPath) {
        int S = 256;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.05f, y * 0.05f, 71) - 0.5f) * 1.2f;

                // Grounded stone plinth foot
                float dBase = SdChamferBox(x, y, 128, 222, 98 + wobble * 0.5f, 20, 8);
                if (dBase < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dBase);
                    float lx = 1f - Math.Abs(x - 122f) / 115f;
                    float r, g, b; StoneColor(x, y, 0, 0, -0.26f + lx * 0.16f, 701, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Warm dark-wood ritual altar body (ties directly to IncenseShrine + wooden Gu bowls)
                float dBody = SdChamferBox(x, y, 128, 122, 92 + wobble * 0.5f, 88, 10);
                if (dBody < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dBody);
                    float frontY = 184f + wobble * 0.35f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        float radial = 1f - Clamp01((float)Math.Sqrt((x - 122f) * (x - 122f) + (y - 105f) * (y - 105f)) / 128f);
                        light = 0.44f + radial * 0.24f;
                    } else {
                        float lx = 1f - Math.Abs(x - 122f) / 110f;
                        light = 0.18f + lx * 0.18f;
                    }
                    float r, g, b; WoodColor(x, y, light, 702, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Four carved granite corner bosses tucked cleanly inside the timber frame
                float[,] corners = new float[,] { {54, 51}, {202, 51}, {54, 169}, {202, 169} };
                for (int k = 0; k < 4; k++) {
                    float dCorner = SdRoundBox(x, y, corners[k, 0], corners[k, 1], 12, 10, 3.5f);
                    if (dCorner < 1.2f) {
                        float a = 1f - Smoothstep(-0.8f, 1.0f, dCorner);
                        float r, g, b; StoneColor(x, y, 0, 0, 0.50f - k * 0.04f, 703 + k, out r, out g, out b);
                        c.BlendPixel(x, y, r, g, b, a);
                    }
                }

                // Broad granite offering surface inset into the timber frame
                float dStoneDeck = SdChamferBox(x, y, 128, 109, 72 + wobble * 0.5f, 58, 12);
                if (dStoneDeck < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dStoneDeck);
                    float radial = 1f - Clamp01((float)Math.Sqrt((x - 124f) * (x - 124f) + (y - 98f) * (y - 98f)) / 95f);
                    float light = 0.52f + radial * 0.26f;
                    if (dStoneDeck > -4f) light -= Smoothstep(-4f, 0f, dStoneDeck) * 0.14f;
                    float r, g, b; StoneColor(x, y, 0, 0, light, 707, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Thin muted-jade stone inlay ring framing the central offering dish (no button-like side rectangles)
                float dw = (Fbm(x * 0.055f, y * 0.055f, 75) - 0.5f) * 1.1f;
                float dJadeCollar = SdEllipse(x, y, 128, 109, 52 + dw, 41 + dw * 0.7f);
                if (dJadeCollar < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dJadeCollar);
                    float radial = 1f - Clamp01((float)Math.Sqrt((x - 122f) * (x - 122f) + (y - 98f) * (y - 98f)) / 65f);
                    float r, g, b; JadeColor(x, y, 0.26f + radial * 0.28f, 708, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Broad shallow stone offering dish in center (clear depth for food offerings)
                float dDish = SdEllipse(x, y, 128, 110, 44 + dw * 0.8f, 34 + dw * 0.6f);
                if (dDish < 1.2f) {
                    float a = 1f - Smoothstep(-0.8f, 1.0f, dDish);
                    float depth = Clamp01((y - 76f) / 68f);
                    float light = -0.18f + depth * 0.28f;
                    if (dDish > -6f) light -= Smoothstep(-6f, 0f, dDish) * 0.18f;
                    float r, g, b; StoneColor(x, y, 0, 0, light, 709, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(6.6f, 20f, 18f, 16f);
        c.SaveDownsampledPng(outPath, 128, 128);
    }
}
'@

Add-Type -TypeDefinition $csCode -ReferencedAssemblies System.Drawing

$outputs = @(
    @{ Name='SmallStorageBowlA_v2'; Action={ param($p) [RimRaster]::PaintSmallBowlA($p) }; W=128; H=128 },
    @{ Name='SmallStorageBowlB_v2'; Action={ param($p) [RimRaster]::PaintSmallBowlB($p) }; W=128; H=128 },
    @{ Name='LargeStorageBowlA_v2'; Action={ param($p) [RimRaster]::PaintLargeBowlA($p) }; W=256; H=256 },
    @{ Name='LargeStorageBowlB_v2'; Action={ param($p) [RimRaster]::PaintLargeBowlB($p) }; W=256; H=256 },
    @{ Name='FeedingAltarA_v2';     Action={ param($p) [RimRaster]::PaintFeedingAltarA($p) }; W=128; H=128 },
    @{ Name='FeedingAltarB_v2';     Action={ param($p) [RimRaster]::PaintFeedingAltarB($p) }; W=128; H=128 }
)

$manifest = foreach ($o in $outputs) {
    $dest = Join-Path $exportPass2 "$($o.Name).png"
    & $o.Action $dest
    $bmp = [System.Drawing.Bitmap]::new($dest)
    try {
        if ($bmp.Width -ne $o.W -or $bmp.Height -ne $o.H) { throw "Size mismatch for $dest" }
        $alpha = @(0,0,0)
        $left = $o.W; $top = $o.H; $right = -1; $bottom = -1
        for ($y = 0; $y -lt $o.H; $y++) {
            for ($x = 0; $x -lt $o.W; $x++) {
                $a = $bmp.GetPixel($x, $y).A
                if ($a -eq 0) { $alpha[0]++; continue }
                if ($a -eq 255) { $alpha[2]++ } else { $alpha[1]++ }
                if ($x -lt $left) { $left = $x }
                if ($y -lt $top) { $top = $y }
                if ($x -gt $right) { $right = $x }
                if ($y -gt $bottom) { $bottom = $y }
            }
        }
        [pscustomobject]@{
            Asset = $o.Name
            Width = $bmp.Width
            Height = $bmp.Height
            AlphaBounds = "$left,$top..$right,$bottom"
            Transparent = $alpha[0]
            Translucent = $alpha[1]
            Opaque = $alpha[2]
            SHA256 = (Get-FileHash -LiteralPath $dest).Hash
        }
    } finally { $bmp.Dispose() }
}

$manifest | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath (Join-Path $exportPass2 'export-manifest-pass2.csv')
$manifest | Format-Table Asset, Width, Height, AlphaBounds, Translucent, Opaque -AutoSize
