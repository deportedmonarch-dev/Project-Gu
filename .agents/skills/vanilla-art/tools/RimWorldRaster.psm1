# Reusable RimWorld-style supersampled raster painting module (Windows PowerShell 5.1)
Add-Type -AssemblyName System.Drawing

if (-not ([System.Management.Automation.PSTypeName]'RimWorldRaster.Canvas').Type) {
    $cs = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace RimWorldRaster {
    public static class MathUtil {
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
    }

    public static class Sdf {
        public static float RoundBox(float px, float py, float cx, float cy, float hx, float hy, float r) {
            float dx = Math.Abs(px - cx) - hx + r;
            float dy = Math.Abs(py - cy) - hy + r;
            float ox = Math.Max(dx, 0f);
            float oy = Math.Max(dy, 0f);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0f) - r;
        }

        public static float AsymChamferBox(float px, float py, float cx, float cy, float hx, float hy, float chL, float chR) {
            float dx = px - cx;
            float dy = py - cy;
            float x = Math.Abs(dx);
            float y = Math.Abs(dy);
            float dBox = Math.Max(x - hx, y - hy);
            float ch = dx < 0f ? chL : chR;
            if (dy > 0f) ch *= 0.78f;
            float dChamf = ((x + y) - (hx + hy - ch)) * 0.70710678f;
            return Math.Max(dBox, dChamf);
        }

        public static float Ellipse(float px, float py, float cx, float cy, float rx, float ry) {
            float nx = (px - cx) / rx;
            float ny = (py - cy) / ry;
            float d = (float)Math.Sqrt(nx * nx + ny * ny);
            if (d < 1e-5f) return -Math.Min(rx, ry);
            float gx = nx / rx;
            float gy = ny / ry;
            float grad = (float)Math.Sqrt(gx * gx + gy * gy);
            return (d - 1.0f) / Math.Max(grad, 1e-4f);
        }

        public static float SuperEllipse(float px, float py, float cx, float cy, float rx, float ry, float p) {
            float nx = Math.Abs((px - cx) / rx);
            float ny = Math.Abs((py - cy) / ry);
            float s = (float)Math.Pow(Math.Pow(nx, p) + Math.Pow(ny, p), 1.0 / p);
            float avgR = 0.5f * (rx + ry);
            return (s - 1.0f) * avgR * 0.85f;
        }
    }

    public static class Palette {
        // Directional stone plane shader (subtle mineral drift, avoids pillowy domes)
        public static void Stone(float x, float y, float light, int seed, out float r, out float g, out float b) {
            float mineral = (MathUtil.Fbm(x * 0.08f, y * 0.08f, seed) - 0.5f) * 6.5f;
            float baseV = 114f + light * 58f + mineral;
            r = baseV * 1.03f;
            g = baseV * 0.98f;
            b = baseV * 0.99f;
        }

        // Baked timber shader (matte RimWorld wood tones + subtle horizontal grain drift)
        public static void Wood(float x, float y, float light, int seed, out float r, out float g, out float b) {
            float streak = (MathUtil.Fbm(x * 0.04f, y * 0.22f, seed) - 0.5f) * 7.5f;
            float t = MathUtil.Clamp01(light);
            r = MathUtil.Lerp(64f, 150f, t) + streak * 1.1f;
            g = MathUtil.Lerp(41f, 109f, t) + streak * 0.8f;
            b = MathUtil.Lerp(23f, 72f, t) + streak * 0.5f;
        }

        // Muted earthy jade mineral shader (no bright neon green)
        public static void Jade(float x, float y, float light, int seed, out float r, out float g, out float b) {
            float mineral = (MathUtil.Fbm(x * 0.10f, y * 0.10f, seed) - 0.5f) * 5.0f;
            float t = MathUtil.Clamp01(light);
            r = MathUtil.Lerp(66f, 110f, t) + mineral * 0.7f;
            g = MathUtil.Lerp(90f, 142f, t) + mineral;
            b = MathUtil.Lerp(55f, 90f, t) + mineral * 0.7f;
        }

        // Neutral grayscale shader for stuff-tinted vanilla-style fixtures
        public static void NeutralGray(float x, float y, float light, int seed, out float r, out float g, out float b) {
            float mineral = (MathUtil.Fbm(x * 0.08f, y * 0.08f, seed) - 0.5f) * 4.0f;
            float v = Math.Max(0f, Math.Min(255f, 150f + light * 85f + mineral));
            r = v; g = v; b = v;
        }
    }

    public class Canvas {
        public int OutW, OutH, Supersample, W, H;
        public float[] R, G, B, A;

        public Canvas(int outW, int outH, int supersample = 2) {
            OutW = outW; OutH = outH; Supersample = supersample;
            W = outW * supersample;
            H = outH * supersample;
            int n = W * H;
            R = new float[n]; G = new float[n]; B = new float[n]; A = new float[n];
        }

        public void BlendPixel(int x, int y, float sr, float sg, float sb, float sa) {
            if (sa <= 0.001f || x < 0 || y < 0 || x >= W || y >= H) return;
            int i = y * W + x;
            float dstA = A[i];
            float outA = sa + dstA * (1f - sa);
            if (outA <= 0.0001f) return;
            R[i] = (sr * sa + R[i] * dstA * (1f - sa)) / outA;
            G[i] = (sg * sa + G[i] * dstA * (1f - sa)) / outA;
            B[i] = (sb * sa + B[i] * dstA * (1f - sa)) / outA;
            A[i] = outA;
        }

        public void AddOuterOutline(float thicknessPx, float r = 18f, float g = 16f, float b = 15f) {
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
                    float oa = 1f - MathUtil.Smoothstep(thicknessPx - 0.5f, thicknessPx + 0.9f, d);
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

        public void SavePng(string path) {
            using (var bmp = new Bitmap(OutW, OutH, PixelFormat.Format32bppArgb)) {
                var rect = new Rectangle(0, 0, OutW, OutH);
                var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                byte[] buf = new byte[OutW * OutH * 4];
                int ss = Supersample;
                float inv = 1f / (ss * ss);
                for (int oy = 0; oy < OutH; oy++) {
                    for (int ox = 0; ox < OutW; ox++) {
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
                        sa *= inv;
                        int bi = (oy * OutW + ox) * 4;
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
}
'@
    Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing
}

function New-RimRasterCanvas {
    param(
        [Parameter(Mandatory = $true)][int]$Width,
        [Parameter(Mandatory = $true)][int]$Height,
        [int]$Supersample = 2
    )
    return [RimWorldRaster.Canvas]::new($Width, $Height, $Supersample)
}

function Add-RimOutline {
    param(
        [Parameter(Mandatory = $true)][RimWorldRaster.Canvas]$Canvas,
        [double]$ThicknessPx = 6.5,
        [int]$R = 18,
        [int]$G = 16,
        [int]$B = 15
    )
    $Canvas.AddOuterOutline([float]$ThicknessPx, [float]$R, [float]$G, [float]$B)
}

function Save-RimRasterPng {
    param(
        [Parameter(Mandatory = $true)][RimWorldRaster.Canvas]$Canvas,
        [Parameter(Mandatory = $true)][string]$Path
    )
    $dir = Split-Path -Parent $Path
    if ($dir) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $Canvas.SavePng($Path)
}

Export-ModuleMember -Function New-RimRasterCanvas, Add-RimOutline, Save-RimRasterPng
