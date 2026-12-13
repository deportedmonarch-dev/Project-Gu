$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePass3 = $PSScriptRoot
$workDir = Split-Path -Parent (Split-Path -Parent $sourcePass3)
$exportPass3 = Join-Path $workDir 'export\pass3'
New-Item -ItemType Directory -Force -Path $exportPass3 | Out-Null

$csCode = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class RimRasterV3 {
    public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    public static float Smoothstep(float e0, float e1, float x) {
        float t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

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
        return 0.65f * Noise2(x, y, seed) + 0.35f * Noise2(x * 2.07f + 5.3f, y * 2.07f - 4.1f, seed + 29);
    }

    // Asymmetric chamfered box: slightly different corner chamfers / subtle organic drift to avoid CAD perfection
    public static float SdAsymChamferBox(float px, float py, float cx, float cy, float hx, float hy, float chL, float chR) {
        float dx = px - cx;
        float dy = py - cy;
        float x = Math.Abs(dx);
        float y = Math.Abs(dy);
        float dBox = Math.Max(x - hx, y - hy);
        float ch = dx < 0f ? chL : chR;
        if (dy > 0f) ch *= 0.78f; // slightly firmer bottom corners than top corners
        float dChamf = ((x + y) - (hx + hy - ch)) * 0.70710678f;
        return Math.Max(dBox, dChamf);
    }

    public static float SdEllipse(float px, float py, float cx, float cy, float rx, float ry) {
        float nx = (px - cx) / rx;
        float ny = (py - cy) / ry;
        float d = (float)Math.Sqrt(nx * nx + ny * ny);
        if (d < 1e-5f) return -Math.Min(rx, ry);
        float gx = nx / rx;
        float gy = ny / ry;
        float grad = (float)Math.Sqrt(gx * gx + gy * gy);
        return (d - 1.0f) / Math.Max(grad, 1e-4f);
    }

    public class LayerCanvas {
        public int W, H;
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

        public void AddOuterOutline(float thicknessPx, float r, float g, float b) {
            float[] dist = new float[W * H];
            for (int i = 0; i < W * H; i++) {
                dist[i] = (A[i] > 0.45f) ? 0f : 1e6f;
            }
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
            for (int i = 0; i < W * H; i++) {
                float d = dist[i];
                if (d <= thicknessPx + 1.0f) {
                    float oa = 1f - Smoothstep(thicknessPx - 0.5f, thicknessPx + 0.9f, d);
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

    // Crisp RimWorld stone, wood, and muted jade shaders (flat directional planes, never pillowy)
    static void StoneColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        float mineral = (Fbm(x * 0.08f, y * 0.08f, seed) - 0.5f) * 6.5f;
        float baseV = 114f + light * 58f + mineral;
        r = baseV * 1.03f;
        g = baseV * 0.98f;
        b = baseV * 0.99f;
    }

    static void WoodColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        float streak = (Fbm(x * 0.04f, y * 0.22f, seed) - 0.5f) * 7.5f;
        float t = Clamp01(light);
        r = Lerp(64f, 150f, t) + streak * 1.1f;
        g = Lerp(41f, 109f, t) + streak * 0.8f;
        b = Lerp(23f, 72f, t) + streak * 0.5f;
    }

    static void JadeColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        float mineral = (Fbm(x * 0.10f, y * 0.10f, seed) - 0.5f) * 5.0f;
        float t = Clamp01(light);
        r = Lerp(66f, 110f, t) + mineral * 0.7f;
        g = Lerp(90f, 142f, t) + mineral;
        b = Lerp(55f, 90f, t) + mineral * 0.7f;
    }

    // =========================================================================
    // 1. SMALL STORAGE BOWL A — V3 (Firm carved stone planes, slight hand-carved asymmetry)
    // =========================================================================
    public static void PaintSmallBowlA_V3(string outPath) {
        int S = 256;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.048f, y * 0.048f, 111) - 0.5f) * 1.8f;
                // Slightly asymmetric corner chamfers (chL=9, chR=6.5) and gentle 1px center shift
                float dPlinth = SdAsymChamferBox(x, y, 128.5f, 224, 90 + wobble * 0.5f, 16, 6, 4);
                if (dPlinth < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dPlinth);
                    float sideL = (128f - x) * 0.0007f;
                    float r, g, b; StoneColor(x, y, -0.26f + sideL, 1101, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Segmented lower masonry course (chunky flat face, subtle top seam shadow)
                float dBase = SdAsymChamferBox(x, y, 128f, 192, 85 + wobble * 0.55f, 24, 5, 4);
                if (dBase < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dBase);
                    float sideL = (128f - x) * 0.0009f;
                    float edgeShade = (dBase > -3.5f) ? Smoothstep(-3.5f, 0f, dBase) * 0.08f : 0f;
                    float light = -0.02f + sideL - edgeShade;
                    if (y < 174) light -= Smoothstep(174f, 168f, y) * 0.22f;
                    float r, g, b; StoneColor(x, y, light, 1102, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Firm carved granite top block (flat directional stone plane, crisp front edge step)
                float dTopBlock = SdAsymChamferBox(x, y, 128f, 100.5f, 86 + wobble * 0.6f, 68.5f, 10, 7.5f);
                if (dTopBlock < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dTopBlock);
                    float frontY = 146.5f + wobble * 0.4f + (x - 128f) * 0.006f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        // Crisp directional flat stone slab (upper-left slightly brighter than lower-right)
                        float dir = ((128f - x) * 0.0007f + (100f - y) * 0.0009f);
                        float edgeDark = (dTopBlock > -4.0f) ? Smoothstep(-4.0f, 0f, dTopBlock) * 0.07f : 0f;
                        float lip = (float)Math.Exp(-Math.Pow((y - (frontY - 2.2f)) / 2.2f, 2)) * 0.13f;
                        light = 0.62f + dir - edgeDark + lip;
                    } else {
                        float sideL = (128f - x) * 0.0009f;
                        light = 0.14f + sideL - Clamp01((y - frontY) / 22f) * 0.06f;
                    }
                    float r, g, b; StoneColor(x, y, light, 1103, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Restrained contact shadow under wooden dish
                float dShadow = SdEllipse(x, y, 129, 104, 71, 45);
                if (dShadow < 5f) c.BlendPixel(x, y, 36, 31, 32, (1f - Smoothstep(-3f, 5f, dShadow)) * 0.26f);

                // Shallow hand-turned wooden dish (subtle 1px rim thickness asymmetry)
                float bw = (Fbm(x * 0.05f, y * 0.05f, 123) - 0.5f) * 1.4f;
                float dWall = SdEllipse(x, y, 128, 97, 69 + bw, 46 + bw * 0.7f);
                if (dWall < 1.0f && y >= 78) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dWall);
                    float sideL = (128f - x) * 0.0014f;
                    float r, g, b; WoodColor(x, y, 0.34f + sideL, 1201, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dRim = SdEllipse(x, y, 128, 87.5f, 70 + bw, 47.5f + bw * 0.7f);
                if (dRim < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dRim);
                    float dir = (128f - x) * 0.0011f + (87f - y) * 0.0016f;
                    float r, g, b; WoodColor(x, y, 0.68f + dir, 1202, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                // Slight offset inner opening so left/right rim wall isn't robotically identical
                float dInner = SdEllipse(x, y, 128.8f, 86.8f, 56 + bw * 0.7f, 36 + bw * 0.5f);
                if (dInner < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dInner);
                    float depth = Clamp01((y - 51f) / 72f);
                    float light = 0.09f + depth * 0.24f + (128f - x) * 0.0006f;
                    if (dInner > -4.5f) light -= Smoothstep(-4.5f, 0f, dInner) * 0.14f;
                    float r, g, b; WoodColor(x, y, light, 1203, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(6.5f, 18f, 16f, 15f);
        c.SaveDownsampledPng(outPath, 128, 128);
    }

    // =========================================================================
    // 2. LARGE STORAGE BOWL A — V3 (Firm stone dais planes + natural shallow clan bowl)
    // =========================================================================
    public static void PaintLargeBowlA_V3(string outPath) {
        int S = 512;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.026f, y * 0.026f, 141) - 0.5f) * 3.6f;
                float dPlinth = SdAsymChamferBox(x, y, 256.5f, 444, 208 + wobble * 0.55f, 28, 14, 11);
                if (dPlinth < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dPlinth);
                    float sideL = (256f - x) * 0.00038f;
                    float r, g, b; StoneColor(x, y, -0.24f + sideL, 1401, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Firm carved monolithic granite dais (flat directional top slab, crisp step front)
                float dDais = SdAsymChamferBox(x, y, 256f, 240, 198 + wobble * 0.65f, 183, 19, 14);
                if (dDais < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dDais);
                    float frontY = 368f + wobble * 0.5f + (x - 256f) * 0.004f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        float dir = (256f - x) * 0.00038f + (220f - y) * 0.00045f;
                        float edgeDark = (dDais > -8f) ? Smoothstep(-8f, 0f, dDais) * 0.07f : 0f;
                        float lip = (float)Math.Exp(-Math.Pow((y - (frontY - 4f)) / 3.8f, 2)) * 0.13f;
                        light = 0.60f + dir - edgeDark + lip;
                    } else {
                        float sideL = (256f - x) * 0.00042f;
                        bool lowerCourse = y > (396f + wobble * 0.35f);
                        float seam = (float)Math.Exp(-Math.Pow((y - (396f + wobble * 0.35f)) / 2.2f, 2)) * 0.15f;
                        light = (lowerCourse ? 0.04f : 0.14f) + sideL - seam;
                    }
                    float r, g, b; StoneColor(x, y, light, 1402, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Contact shadow
                float dShadow = SdEllipse(x, y, 258, 232, 177, 123);
                if (dShadow < 9f) c.BlendPixel(x, y, 36, 31, 32, (1f - Smoothstep(-5f, 9f, dShadow)) * 0.25f);

                // Broad shallow wooden clan basin
                float bw = (Fbm(x * 0.025f, y * 0.025f, 143) - 0.5f) * 3.0f;
                float dWall = SdEllipse(x, y, 256, 224, 173 + bw, 127 + bw * 0.75f);
                if (dWall < 1.2f && y >= 186) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dWall);
                    float sideL = (256f - x) * 0.0007f;
                    float r, g, b; WoodColor(x, y, 0.34f + sideL, 1403, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dRim = SdEllipse(x, y, 256, 204, 175 + bw, 128 + bw * 0.75f);
                if (dRim < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dRim);
                    float dir = (256f - x) * 0.00055f + (204f - y) * 0.00075f;
                    float r, g, b; WoodColor(x, y, 0.68f + dir, 1404, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dInner = SdEllipse(x, y, 257.5f, 202.5f, 147 + bw * 0.8f, 103 + bw * 0.6f);
                if (dInner < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dInner);
                    float depth = Clamp01((y - 99f) / 206f);
                    float plank = ((int)((x + 14) / 58) % 2 == 0) ? 0.025f : -0.015f;
                    float light = 0.11f + depth * 0.24f + plank + (256f - x) * 0.00025f;
                    if (dInner > -9f) light -= Smoothstep(-9f, 0f, dInner) * 0.14f;
                    float r, g, b; WoodColor(x, y, light, 1405, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(12.2f, 18f, 16f, 15f);
        c.SaveDownsampledPng(outPath, 256, 256);
    }

    // =========================================================================
    // 3. LARGE STORAGE BOWL B — V3 (Revised away from rounded-square tub:
    //    broad octagonally chamfered low stone plinth + shallow wide oval wooden dish)
    // =========================================================================
    public static void PaintLargeBowlB_V3(string outPath) {
        int S = 512;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.026f, y * 0.026f, 151) - 0.5f) * 3.6f;
                // Wide stepped octagonal-chamfered stone base
                float dPlinth = SdAsymChamferBox(x, y, 256f, 438, 212 + wobble * 0.5f, 30, 32, 28);
                if (dPlinth < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dPlinth);
                    float sideL = (256f - x) * 0.0004f;
                    float r, g, b; StoneColor(x, y, -0.24f + sideL, 1501, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Broad low chamfered stone platform (heavier corner bevels than A, shallower front skirt)
                float dPlat = SdAsymChamferBox(x, y, 256f, 236, 200 + wobble * 0.6f, 180, 44, 40);
                if (dPlat < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dPlat);
                    float frontY = 372f + wobble * 0.45f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        float dir = (256f - x) * 0.00038f + (220f - y) * 0.00045f;
                        float edgeDark = (dPlat > -8f) ? Smoothstep(-8f, 0f, dPlat) * 0.07f : 0f;
                        float lip = (float)Math.Exp(-Math.Pow((y - (frontY - 4f)) / 3.8f, 2)) * 0.13f;
                        light = 0.62f + dir - edgeDark + lip;
                    } else {
                        float sideL = (256f - x) * 0.0004f;
                        light = 0.12f + sideL - Clamp01((y - frontY) / 40f) * 0.08f;
                    }
                    float r, g, b; StoneColor(x, y, light, 1502, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Contact shadow
                float dShadow = SdEllipse(x, y, 257, 234, 178, 128);
                if (dShadow < 8f) c.BlendPixel(x, y, 36, 31, 32, (1f - Smoothstep(-4f, 8f, dShadow)) * 0.24f);

                // Shallower, simpler, conventional broad oval wooden dish (replaces deep rounded-square tub!)
                float bw = (Fbm(x * 0.025f, y * 0.025f, 153) - 0.5f) * 2.8f;
                // Much lower wall overhang (shallow tray-dish silhouette)
                float dWall = SdEllipse(x, y, 256, 224, 175 + bw, 130 + bw * 0.75f);
                if (dWall < 1.2f && y >= 204) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dWall);
                    float sideL = (256f - x) * 0.0007f;
                    float r, g, b; WoodColor(x, y, 0.34f + sideL, 1503, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                float dRim = SdEllipse(x, y, 256, 212, 176 + bw, 131 + bw * 0.75f);
                if (dRim < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dRim);
                    float dir = (256f - x) * 0.00055f + (212f - y) * 0.00075f;
                    float r, g, b; WoodColor(x, y, 0.68f + dir, 1504, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
                // Shallower inner depth (wider open interior, lighter gentle basin gradient)
                float dInner = SdEllipse(x, y, 255.5f, 211f, 154 + bw * 0.8f, 111 + bw * 0.6f);
                if (dInner < 1.2f) {
                    float a = 1f - Smoothstep(-0.9f, 1.1f, dInner);
                    float depth = Clamp01((y - 100f) / 222f);
                    float light = 0.16f + depth * 0.22f + (256f - x) * 0.00025f;
                    if (dInner > -7f) light -= Smoothstep(-7f, 0f, dInner) * 0.11f;
                    float r, g, b; WoodColor(x, y, light, 1505, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(12.2f, 18f, 16f, 15f);
        c.SaveDownsampledPng(outPath, 256, 256);
    }

    // =========================================================================
    // 4. FEEDING ALTAR A — V3 (Light RimWorldification: firmer stone planes,
    //    wider/flatter open offering tray surface for immediate gameplay-scale read)
    // =========================================================================
    public static void PaintFeedingAltarA_V3(string outPath) {
        int S = 256;
        var c = new LayerCanvas(S, S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float wobble = (Fbm(x * 0.048f, y * 0.048f, 161) - 0.5f) * 1.6f;

                // Grounded stepped granite altar base (~18% front step)
                float dStep = SdAsymChamferBox(x, y, 128.5f, 224, 102 + wobble * 0.5f, 18, 7, 5);
                if (dStep < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dStep);
                    float sideL = (128f - x) * 0.0007f;
                    float r, g, b; StoneColor(x, y, -0.26f + sideL, 1601, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Slightly simpler carved back altar crest
                float dCrest = SdAsymChamferBox(x, y, 128f, 35, 48 + wobble * 0.45f, 13, 6, 5);
                if (dCrest < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dCrest);
                    float r, g, b; StoneColor(x, y, 0.54f + (128f - x) * 0.0006f, 1602, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Broad horizontal granite offering table top (firm flat RimWorld stone plane)
                float dTable = SdAsymChamferBox(x, y, 128f, 122, 96 + wobble * 0.55f, 90, 9, 7);
                if (dTable < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dTable);
                    float frontY = 186f + wobble * 0.35f + (x - 128f) * 0.005f;
                    bool isFront = y > frontY;
                    float light;
                    if (!isFront) {
                        float dir = (128f - x) * 0.00065f + (106f - y) * 0.00075f;
                        // Subtle Altar1x1 cross line (restrained, slightly off-center organic feel)
                        float cross = (Math.Abs(x - 128f) < 8.5f || Math.Abs(y - 109f) < 7.5f) ? -0.055f : 0f;
                        float edgeDark = (dTable > -4.0f) ? Smoothstep(-4.0f, 0f, dTable) * 0.07f : 0f;
                        float lip = (float)Math.Exp(-Math.Pow((y - (frontY - 2.2f)) / 2.2f, 2)) * 0.14f;
                        light = 0.60f + dir + cross - edgeDark + lip;
                    } else {
                        float sideL = (128f - x) * 0.0008f;
                        light = 0.12f + sideL - Clamp01((y - frontY) / 24f) * 0.10f;
                    }
                    float r, g, b; StoneColor(x, y, light, 1603, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Broader, crisper stone offering platter (stronger usable offering surface read at 28 px/cell)
                float jw = (Fbm(x * 0.05f, y * 0.05f, 165) - 0.5f) * 1.2f;
                float dPlatterShadow = SdEllipse(x, y, 129, 114, 73, 53);
                if (dPlatterShadow < 4.5f) c.BlendPixel(x, y, 42, 38, 39, (1f - Smoothstep(-2.5f, 4.5f, dPlatterShadow)) * 0.24f);

                // Raised carved stone offering tray rim
                float dPlatterRim = SdEllipse(x, y, 128, 108, 72 + jw, 51 + jw * 0.7f);
                if (dPlatterRim < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dPlatterRim);
                    float rimL = 0.64f + (128f - x) * 0.0008f + (108f - y) * 0.0011f;
                    float r, g, b; StoneColor(x, y, rimL, 1604, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Restrained muted-jade mineral collar inlay (thinner & crisper mineral ring around the offering tray)
                float dJadeInlay = SdEllipse(x, y, 128, 108, 62 + jw * 0.85f, 43.5f + jw * 0.6f);
                if (dJadeInlay < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dJadeInlay);
                    float dir = (128f - x) * 0.0012f + (108f - y) * 0.0015f;
                    float r, g, b; JadeColor(x, y, 0.42f + dir, 1605, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }

                // Broad flat-bottomed stone offering tray well (reads clearly as a usable surface to hold feed, not a deep hole)
                float dOfferTray = SdEllipse(x, y, 128.5f, 108.8f, 55 + jw * 0.75f, 38 + jw * 0.55f);
                if (dOfferTray < 1.0f) {
                    float a = 1f - Smoothstep(-0.7f, 0.9f, dOfferTray);
                    float depth = Clamp01((y - 70f) / 76f);
                    // Flat warm dark-stone platter floor with crisp upper-lip recess shadow
                    float light = -0.10f + depth * 0.16f + (128f - x) * 0.0005f;
                    if (dOfferTray > -4.5f) light -= Smoothstep(-4.5f, 0f, dOfferTray) * 0.20f;
                    float r, g, b; StoneColor(x, y, light, 1606, out r, out g, out b);
                    c.BlendPixel(x, y, r, g, b, a);
                }
            }
        }
        c.AddOuterOutline(6.5f, 18f, 16f, 15f);
        c.SaveDownsampledPng(outPath, 128, 128);
    }
}
'@

Add-Type -TypeDefinition $csCode -ReferencedAssemblies System.Drawing

$outputs = @(
    @{ Name='SmallStorageBowlA_v3'; Action={ param($p) [RimRasterV3]::PaintSmallBowlA_V3($p) }; W=128; H=128 },
    @{ Name='LargeStorageBowlA_v3'; Action={ param($p) [RimRasterV3]::PaintLargeBowlA_V3($p) }; W=256; H=256 },
    @{ Name='LargeStorageBowlB_v3'; Action={ param($p) [RimRasterV3]::PaintLargeBowlB_V3($p) }; W=256; H=256 },
    @{ Name='FeedingAltarA_v3';     Action={ param($p) [RimRasterV3]::PaintFeedingAltarA_V3($p) }; W=128; H=128 }
)

$manifest = foreach ($o in $outputs) {
    $dest = Join-Path $exportPass3 "$($o.Name).png"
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

$manifest | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath (Join-Path $exportPass3 'export-manifest-pass3.csv')
$manifest | Format-Table Asset, Width, Height, AlphaBounds, Translucent, Opaque -AutoSize
