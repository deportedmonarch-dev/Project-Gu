param(
    [switch]$OnlyOpenEast
)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot '..\..\.agents\skills\vanilla-art\tools\RimWorldRaster.psm1') -Force

$outDir = Join-Path $PSScriptRoot 'export'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

if (-not ([System.Management.Automation.PSTypeName]'MoonlightManualPainter').Type) {
    $cs = @'
using System;

public static class MoonlightManualPainter {
    private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    private static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    private static float Smoothstep(float e0, float e1, float x) {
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

    private static float Noise2(float x, float y, int seed) {
        int ix = (int)Math.Floor(x);
        int iy = (int)Math.Floor(y);
        float fx = x - ix;
        float fy = y - iy;
        float u = fx * fx * (3f - 2f * fx);
        float v = fy * fy * (3f - 2f * fy);
        return Lerp(
            Lerp(Hash2(ix, iy, seed), Hash2(ix + 1, iy, seed), u),
            Lerp(Hash2(ix, iy + 1, seed), Hash2(ix + 1, iy + 1, seed), u),
            v);
    }

    private static float Fbm(float x, float y, int seed) {
        return 0.65f * Noise2(x, y, seed) + 0.35f * Noise2(x * 2.07f + 5.3f, y * 2.07f - 4.1f, seed + 29);
    }

    private static float SdRoundBox(float px, float py, float cx, float cy, float hx, float hy, float r) {
        float dx = Math.Abs(px - cx) - hx + r;
        float dy = Math.Abs(py - cy) - hy + r;
        float ox = Math.Max(dx, 0f);
        float oy = Math.Max(dy, 0f);
        return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0f) - r;
    }

    private static float SdAsymChamferBox(float px, float py, float cx, float cy, float hx, float hy, float chL, float chR) {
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

    private static float SdCrescent(float px, float py, float cx, float cy, float rOuter, float rInner, float ox, float oy) {
        float d1 = (float)Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy)) - rOuter;
        float d2 = (float)Math.Sqrt((px - (cx + ox)) * (px - (cx + ox)) + (py - (cy + oy)) * (py - (cy + oy))) - rInner;
        return Math.Max(d1, -d2);
    }

    private static float Cross2(float ax, float ay, float bx, float by) {
        return ax * by - ay * bx;
    }

    private static float DistSeg(float px, float py, float ax, float ay, float bx, float by) {
        float dx = bx - ax, dy = by - ay;
        float len2 = dx * dx + dy * dy;
        float t = len2 > 1e-6f ? Clamp01(((px - ax) * dx + (py - ay) * dy) / len2) : 0f;
        float qx = ax + t * dx - px, qy = ay + t * dy - py;
        return (float)Math.Sqrt(qx * qx + qy * qy);
    }

    // Signed distance to a convex clockwise/CCW quadrilateral (auto-handles winding)
    private static float SdQuad(float px, float py, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3) {
        float[] xs = new float[] { x0, x1, x2, x3 };
        float[] ys = new float[] { y0, y1, y2, y3 };
        // Determine winding via first two edges
        float w = Cross2(x1 - x0, y1 - y0, x2 - x1, y2 - y1);
        float sign = w >= 0f ? 1f : -1f;
        bool inside = true;
        float minD = 1e6f;
        for (int i = 0; i < 4; i++) {
            int j = (i + 1) & 3;
            float ex = xs[j] - xs[i], ey = ys[j] - ys[i];
            float c = Cross2(ex, ey, px - xs[i], py - ys[i]) * sign;
            if (c < 0f) inside = false;
            float d = DistSeg(px, py, xs[i], ys[i], xs[j], ys[j]);
            if (d < minD) minD = d;
        }
        return inside ? -minD : minD;
    }

    private static float Aa(float dist, float width) {
        return 1f - Smoothstep(-width, width, dist);
    }

    private static void BlendPixel(float[] R, float[] G, float[] B, float[] A, int W, int H, int x, int y, float sr, float sg, float sb, float sa) {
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

    // Lifted ~15% from Pass 1 for crisp dark-stone readability while preserving muted indigo-slate character
    private static void CoverColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        float weave = (Fbm(x * 0.14f, y * 0.14f, seed) - 0.5f) * 7.0f;
        float fine = (Fbm(x * 0.42f, y * 0.18f, seed + 17) - 0.5f) * 3.5f;
        float t = Clamp01(light);
        r = Lerp(54f, 96f, t) + weave * 0.85f + fine * 0.7f;
        g = Lerp(70f, 118f, t) + weave * 0.95f + fine * 0.85f;
        b = Lerp(92f, 146f, t) + weave * 1.1f + fine;
    }

    private static void SpineColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        float weave = (Fbm(x * 0.16f, y * 0.16f, seed + 5) - 0.5f) * 5.0f;
        float t = Clamp01(light);
        r = Lerp(40f, 74f, t) + weave * 0.8f;
        g = Lerp(52f, 92f, t) + weave * 0.9f;
        b = Lerp(69f, 117f, t) + weave;
    }

    private static void PaperColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        float grain = (Fbm(x * 0.15f, y * 0.25f, seed + 31) - 0.5f) * 5.0f;
        float t = Clamp01(light);
        r = Lerp(156f, 228f, t) + grain;
        g = Lerp(145f, 218f, t) + grain * 0.95f;
        b = Lerp(132f, 202f, t) + grain * 0.85f;
    }

    private static void SlipColor(float x, float y, float light, int seed, out float r, out float g, out float b) {
        float grain = (Fbm(x * 0.25f, y * 0.25f, seed + 71) - 0.5f) * 4.0f;
        float t = Clamp01(light);
        r = Lerp(182f, 222f, t) + grain;
        g = Lerp(173f, 213f, t) + grain;
        b = Lerp(158f, 196f, t) + grain;
    }

    // 1. CLOSED MANUAL (64x64 @ SS=4 -> 256x256; matches Novel bbox ~14,6..49,57)
    public static void PaintClosed(float[] R, float[] G, float[] B, float[] A, int W, int H) {
        float r, g, b, pr, pg, pb, cr, cg, cb, sr, sg, sb, str, stg, stb, slr, slg, slb;
        float[] stitchY = new float[] { 54f, 89f, 124f, 159f };
        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                float px = x + 0.5f, py = y + 0.5f;
                float wob = (Fbm(px * 0.035f, py * 0.035f, 101) - 0.5f) * 1.4f;

                float dOuter = SdAsymChamferBox(px, py, 127f, 126f, 68f, 99f, 13f, 3.2f) + wob * 0.45f;
                float aOuter = Aa(dOuter, 1.3f);
                if (aOuter <= 0.001f) continue;

                float lightBack = 0.25f + 0.35f * (1f - (px - 59f) / 136f) * 0.5f;
                SpineColor(px, py, lightBack, 11, out r, out g, out b);

                float dPages = SdAsymChamferBox(px, py, 131f, 202f, 59f, 15.5f, 10f, 1.5f);
                float aPages = Aa(dPages, 1.3f);
                if (aPages > 0.001f) {
                    float striation = (float)Math.Sin((py - 188f) * 0.95f) * 0.08f;
                    float pageDepth = Smoothstep(186f, 216f, py);
                    float pageLight = Clamp01(0.86f - pageDepth * 0.26f - (px - 70f) / 240f * 0.14f + striation);
                    PaperColor(px, py, pageLight, 12, out pr, out pg, out pb);
                    float overhang = 1f - Smoothstep(186f, 195f, py);
                    pr *= (1f - 0.16f * overhang); pg *= (1f - 0.16f * overhang); pb *= (1f - 0.16f * overhang);
                    r = Lerp(r, pr, aPages); g = Lerp(g, pg, aPages); b = Lerp(b, pb, aPages);
                }

                float dCover = SdAsymChamferBox(px, py, 127.5f, 108f, 67.5f, 81f, 12.5f, 2.8f) + wob * 0.35f;
                float aCover = Aa(dCover, 1.3f);
                if (aCover > 0.001f) {
                    float lx = 1f - Clamp01((px - 60f) / 135f);
                    float ly = 1f - Clamp01((py - 27f) / 162f);
                    float cLight = 0.26f + 0.54f * (0.58f * lx + 0.42f * ly);

                    float spineT = 1f - Smoothstep(77f, 83f, px);
                    CoverColor(px, py, cLight, 13, out cr, out cg, out cb);
                    if (spineT > 0.001f) {
                        float cyl = (float)Math.Sin(Clamp01((px - 60f) / 21f) * Math.PI);
                        SpineColor(px, py, 0.28f + 0.55f * cyl * (0.6f + 0.4f * ly), 14, out sr, out sg, out sb);
                        cr = Lerp(cr, sr, spineT); cg = Lerp(cg, sg, spineT); cb = Lerp(cb, sb, spineT);
                    }

                    float creaseSh = (float)Math.Exp(-Math.Pow((px - 82.5f) / 2.2f, 2));
                    float creaseHi = (float)Math.Exp(-Math.Pow((px - 86.0f) / 2.0f, 2));
                    cr = cr * (1f - 0.16f * creaseSh) + 12f * creaseHi;
                    cg = cg * (1f - 0.16f * creaseSh) + 13f * creaseHi;
                    cb = cb * (1f - 0.16f * creaseSh) + 15f * creaseHi;

                    float lipHi = (float)Math.Exp(-Math.Pow((py - 186.5f) / 2.0f, 2)) * Smoothstep(80f, 92f, px);
                    cr += 16f * lipHi; cg += 18f * lipHi; cb += 20f * lipHi;

                    for (int si = 0; si < stitchY.Length; si++) {
                        float aSt = Aa(SdRoundBox(px, py, 71.5f, stitchY[si], 8.5f, 2.0f, 1.0f), 1.0f);
                        if (aSt > 0.001f) {
                            float stL = 0.72f + 0.18f * (1f - Math.Abs(py - stitchY[si]) / 2.0f);
                            SlipColor(px, py, stL, 19, out str, out stg, out stb);
                            cr = Lerp(cr, str * 0.92f, aSt * 0.9f);
                            cg = Lerp(cg, stg * 0.92f, aSt * 0.9f);
                            cb = Lerp(cb, stb * 0.94f, aSt * 0.9f);
                        }
                    }

                    float aSlip = Aa(SdRoundBox(px, py, 159f, 82f, 12.5f, 34f, 2.0f), 1.1f);
                    if (aSlip > 0.001f) {
                        float sLight = 0.78f - 0.15f * ((px - 146f) / 26f) - 0.12f * ((py - 46f) / 72f);
                        SlipColor(px, py, sLight, 21, out slr, out slg, out slb);
                        float b1 = Aa(SdRoundBox(px, py, 159f, 64f, 5.5f, 2.2f, 0.8f), 1.0f);
                        float b2 = Aa(SdRoundBox(px, py, 159f, 77f, 6.0f, 2.2f, 0.8f), 1.0f);
                        float b3 = Aa(SdRoundBox(px, py, 159f, 90f, 5.0f, 2.2f, 0.8f), 1.0f);
                        float b4 = Aa(SdRoundBox(px, py, 159f, 102f, 4.2f, 2.2f, 0.8f), 1.0f);
                        float ink = Clamp01(b1 + b2 + b3 + b4) * 0.68f;
                        slr = Lerp(slr, 64f, ink); slg = Lerp(slg, 70f, ink); slb = Lerp(slb, 82f, ink);
                        cr = Lerp(cr, slr, aSlip); cg = Lerp(cg, slg, aSlip); cb = Lerp(cb, slb, aSlip);
                    }

                    float aMoon = Aa(SdCrescent(px, py, 118f, 134f, 15.5f, 12.8f, 6.2f, -4.5f), 1.1f);
                    if (aMoon > 0.001f) {
                        cr = Lerp(cr, 174f, aMoon * 0.84f);
                        cg = Lerp(cg, 194f, aMoon * 0.84f);
                        cb = Lerp(cb, 218f, aMoon * 0.84f);
                    }

                    r = Lerp(r, cr, aCover); g = Lerp(g, cg, aCover); b = Lerp(b, cb, aCover);
                }

                BlendPixel(R, G, B, A, W, H, x, y, r, g, b, aOuter);
            }
        }
    }

    // 2. OPEN SOUTH (matches Novel_Open_south bbox ~5,9..58,55)
    public static void PaintOpenSouth(float[] R, float[] G, float[] B, float[] A, int W, int H) {
        float pr, pg, pb, cr, cg, cb, sr, sg, sb, str, stg, stb, slr, slg, slb;
        float[] stY = new float[] { 88f, 122f, 156f, 190f };
        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                float px = x + 0.5f, py = y + 0.5f;
                float dx = px - 128f;
                float adx = Math.Abs(dx);
                if (adx > 112f) continue;

                float tSide = Clamp01(adx / 104f);
                float topCoverY = 68f - 10f * tSide + 2f * (float)Math.Sin(tSide * Math.PI);
                float botCoverY = 216f - 14f * tSide - 2f * (float)Math.Sin(tSide * Math.PI);

                float dCover = Math.Max(adx - 104f, Math.Max(topCoverY - py, py - botCoverY));
                float topPageY = 50f - 10f * (float)Math.Sin(tSide * Math.PI * 0.85f) + 6f * (1f - tSide);
                float dPage = Math.Max(adx - 98f, Math.Max(topPageY - py, py - (topCoverY + 6f)));

                float aCover = Aa(dCover, 1.3f);
                float aPage = Aa(dPage, 1.3f);
                if (aCover <= 0.001f && aPage <= 0.001f) continue;

                if (aPage > 0.001f) {
                    float pageDepth = Clamp01((py - topPageY) / 20f);
                    float pageLight = 0.90f - pageDepth * 0.25f - (adx < 12f ? 0.14f * (1f - adx / 12f) : 0f);
                    PaperColor(px, py, pageLight, 21, out pr, out pg, out pb);
                    BlendPixel(R, G, B, A, W, H, x, y, pr, pg, pb, aPage);
                }

                if (aCover > 0.001f) {
                    float sideShade = (dx < 0f) ? 0.66f : 0.46f;
                    float vertShade = 1f - Clamp01((py - topCoverY) / (botCoverY - topCoverY));
                    float cLight = 0.28f + 0.48f * (0.6f * sideShade + 0.4f * vertShade);
                    CoverColor(px, py, cLight, 22, out cr, out cg, out cb);

                    float spineT = 1f - Smoothstep(4f, 15f, adx);
                    if (spineT > 0.001f) {
                        SpineColor(px, py, 0.32f + 0.25f * vertShade, 23, out sr, out sg, out sb);
                        cr = Lerp(cr, sr, spineT); cg = Lerp(cg, sg, spineT); cb = Lerp(cb, sb, spineT);
                    }

                    for (int si = 0; si < stY.Length; si++) {
                        float aSt = Aa(SdRoundBox(px, py, 128f, stY[si], 6.5f, 2.0f, 0.8f), 1.0f);
                        if (aSt > 0.001f) {
                            SlipColor(px, py, 0.72f, 24, out str, out stg, out stb);
                            cr = Lerp(cr, str * 0.9f, aSt * 0.85f);
                            cg = Lerp(cg, stg * 0.9f, aSt * 0.85f);
                            cb = Lerp(cb, stb * 0.92f, aSt * 0.85f);
                        }
                    }

                    float aSlip = Aa(SdRoundBox(px, py, 178f, 114f, 10.5f, 27f, 1.5f), 1.0f);
                    if (aSlip > 0.001f) {
                        SlipColor(px, py, 0.68f, 25, out slr, out slg, out slb);
                        cr = Lerp(cr, slr, aSlip); cg = Lerp(cg, slg, aSlip); cb = Lerp(cb, slb, aSlip);
                    }

                    float topHi = (float)Math.Exp(-Math.Pow((py - (topCoverY + 2f)) / 2.0f, 2));
                    cr += 12f * topHi; cg += 13f * topHi; cb += 15f * topHi;

                    BlendPixel(R, G, B, A, W, H, x, y, cr, cg, cb, aCover);
                }
            }
        }
    }

    // 3. OPEN NORTH (matches Novel_Open_north bbox ~5,8..58,51)
    public static void PaintOpenNorth(float[] R, float[] G, float[] B, float[] A, int W, int H) {
        float r, g, b, pr, pg, pb;
        float[] lineBoxes = new float[] {
            78f, 124f, 25f, 3.2f,
            78f, 138f, 22f, 3.2f,
            75f, 152f, 18f, 3.2f,
            178f, 68f, 26f, 3.2f,
            178f, 82f, 24f, 3.2f,
            178f, 96f, 26f, 3.2f,
            178f, 116f, 25f, 12f,
            178f, 144f, 24f, 3.2f,
            174f, 158f, 19f, 3.2f
        };
        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                float px = x + 0.5f, py = y + 0.5f;
                float dx = px - 128f;
                float adx = Math.Abs(dx);
                if (adx > 112f) continue;

                float tSide = Clamp01(adx / 104f);
                float botCurve = 192f + 10f * (1f - tSide * tSide);
                float topCurve = 38f + 3f * (float)Math.Cos(tSide * Math.PI);

                float dCover = Math.Max(adx - 104f, Math.Max(topCurve - py, py - botCurve));
                float aCover = Aa(dCover, 1.3f);
                if (aCover <= 0.001f) continue;

                float cLight = 0.34f + 0.35f * (1f - (px - 24f) / 208f);
                CoverColor(px, py, cLight, 31, out r, out g, out b);

                float pageTop = 44f + 2f * (1f - tSide);
                float pageBot = 178f + 6f * (1f - tSide * tSide);
                float dPages = Math.Max(adx - 96f, Math.Max(pageTop - py, py - pageBot));
                float aPages = Aa(dPages, 1.3f);
                if (aPages > 0.001f) {
                    float gutter = (float)Math.Exp(-Math.Pow(adx / 10f, 2));
                    float outerCurl = Smoothstep(74f, 96f, adx);
                    float pageL = 0.88f - 0.30f * gutter - 0.12f * outerCurl - 0.08f * ((px - 32f) / 192f);
                    PaperColor(px, py, pageL, 32, out pr, out pg, out pb);

                    float aDiag = Aa(SdRoundBox(px, py, 78f, 84f, 26f, 22f, 2.5f), 1.0f);
                    if (aDiag > 0.001f) {
                        pr = Lerp(pr, 162f, aDiag * 0.52f);
                        pg = Lerp(pg, 158f, aDiag * 0.52f);
                        pb = Lerp(pb, 152f, aDiag * 0.52f);
                        float aGlyph = Aa(SdCrescent(px, py, 76f, 84f, 11f, 8.8f, 4.5f, -3.5f), 1.0f);
                        if (aGlyph > 0.001f) {
                            pr = Lerp(pr, 82f, aGlyph * 0.65f);
                            pg = Lerp(pg, 98f, aGlyph * 0.65f);
                            pb = Lerp(pb, 122f, aGlyph * 0.65f);
                        }
                    }

                    for (int li = 0; li < lineBoxes.Length; li += 4) {
                        float aL = Aa(SdRoundBox(px, py, lineBoxes[li], lineBoxes[li + 1], lineBoxes[li + 2], lineBoxes[li + 3], 1.2f), 1.0f);
                        if (aL > 0.001f) {
                            float tint = (lineBoxes[li + 3] > 6f) ? 0.35f : 0.45f;
                            pr = Lerp(pr, 116f, aL * tint);
                            pg = Lerp(pg, 114f, aL * tint);
                            pb = Lerp(pb, 118f, aL * tint);
                        }
                    }

                    r = Lerp(r, pr, aPages); g = Lerp(g, pg, aPages); b = Lerp(b, pb, aPages);
                }

                BlendPixel(R, G, B, A, W, H, x, y, r, g, b, aCover);
            }
        }
    }

    // 4. OPEN EAST (Closely modeled on Novel_Open_east & Textbook_Open_east: ~14% exposed pages in upper-right V-cleft,
    // ~86% tilted cover with spine + 4 linen stitches on upper-left edge matching MoonlightManual.png closed binding identity)
    public static void PaintOpenEast(float[] R, float[] G, float[] B, float[] A, int W, int H) {
        float pr, pg, pb, cr, cg, cb, sr, sg, sb, str, stg, stb, slr, slg, slb, bcr, bcg, bcb;

        // Viewer-facing front cover rotated ~34 deg clockwise (in 256x256 SS=4 space, matching Novel_Open_east 64px coords x4)
        // Spine = upper-left edge TL(106,52) -> BL(32,178); Top = TL(106,52) -> TR(216,102); Fore-edge = TR(216,102) -> BR(116,232)
        float tlX = 106f, tlY = 52f;
        float trX = 216f, trY = 102f;
        float brX = 116f, brY = 232f;
        float blX = 32f,  blY = 178f;

        // Orthonormal frame aligned with tilted cover: u along spine-to-fore-edge (BL->BR / TL->TR), v along spine top-to-bottom (TL->BL)
        float spx = blX - tlX, spy = blY - tlY; // downward along left spine
        float spLen = (float)Math.Sqrt(spx * spx + spy * spy);
        float vx = spx / spLen, vy = spy / spLen; // unit vector pointing down-left along spine height
        float ux = vy, uy = -vx;                   // unit vector pointing down-right from left spine across cover width
        float covCx = 117f, covCy = 141f;

        // Compact diagonal gutter fold inside the upper-right V-cleft: from V-notch (166, 48) down-right to cover meeting (216, 100)
        float gx0 = 166f, gy0 = 48f, gx1 = 216f, gy1 = 100f;
        float gdx = gx1 - gx0, gdy = gy1 - gy0;
        float gLen = (float)Math.Sqrt(gdx * gdx + gdy * gdy);
        float gnx = gdy / gLen, gny = -gdx / gLen; // unit normal pointing up-right into the right page curl

        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                float px = x + 0.5f, py = y + 0.5f;

                // 1) Compact right page curl rising inside upper-right cleft (~14% total page area, flush inside TR)
                float dRightQuad = SdQuad(px, py, 168f, 52f, 200f, 47f, 209f, 86f, 204f, 96f) - 7.0f;
                float vCutR = (166f - px) * 0.55f + (49f - py) * 0.85f;
                float dRightPage = Math.Max(dRightQuad, vCutR);
                float aRightPage = Aa(dRightPage, 1.3f);

                // 2) Slim 1.5px back-cover rim hugging the outer top-right & right edge of the right page curl, merging cleanly into TR(216,102)
                float dBackOffset = SdQuad(px - 4.5f, py + 1.0f, 174f, 50f, 202f, 45f, 211f, 90f, 206f, 98f) - 8.5f;
                float backMask = (182f - px) * 0.7f + (48f - py) * 0.7f;
                float dBack = Math.Max(dBackOffset, backMask);
                float aBack = Aa(dBack, 1.3f);

                // 3) Subtle left-page sliver peeking ~2px above front cover slope (136,64)->(166,50)->(212,98)
                float dLeftPage = SdQuad(px, py, 138f, 65f, 155f, 53f, 166f, 50f, 210f, 96f) - 1.4f;
                float creaseWall = (px - gx0) * gnx + (py - gy0) * gny;
                dLeftPage = Math.Max(dLeftPage, creaseWall);
                float aLeftPage = Aa(dLeftPage, 1.3f);

                // 4) Viewer-facing tilted front cover (~86% of area, matching Novel_Open_east)
                float dFrontQuad = SdQuad(px, py, tlX, tlY, trX, trY, brX, brY, blX, blY) - 4.8f;
                float aFront = Aa(dFrontQuad, 1.3f);

                if (aBack <= 0.001f && aRightPage <= 0.001f && aLeftPage <= 0.001f && aFront <= 0.001f) continue;

                // Paint slim back cover behind right page curl
                if (aBack > 0.001f) {
                    float bcL = 0.24f + 0.34f * (1f - Clamp01((px - 180f) / 56f));
                    SpineColor(px, py, bcL, 48, out bcr, out bcg, out bcb);
                    BlendPixel(R, G, B, A, W, H, x, y, bcr, bcg, bcb, aBack);
                }

                float gPerp = (px - gx0) * gnx + (py - gy0) * gny;
                float gAlong = Clamp01(((px - gx0) * gdx + (py - gy0) * gdy) / (gLen * gLen));

                // Paint subtle left-page sliver
                if (aLeftPage > 0.001f) {
                    float gutterSh = (float)Math.Exp(-Math.Pow(Math.Abs(gPerp) / 9f, 2));
                    float archHi = 0.88f - 0.26f * gutterSh - 0.14f * gAlong;
                    PaperColor(px, py, archHi, 41, out pr, out pg, out pb);
                    BlendPixel(R, G, B, A, W, H, x, y, pr, pg, pb, aLeftPage);
                }

                // Paint compact right page curl
                if (aRightPage > 0.001f) {
                    float distToGutter = Math.Max(0f, gPerp);
                    float gutterSh = (float)Math.Exp(-Math.Pow(distToGutter / 12f, 2));
                    float pageCurl = Smoothstep(8f, 26f, distToGutter) * (1f - 0.28f * Smoothstep(32f, 48f, distToGutter));
                    float rEdgeSh = Smoothstep(214f, 228f, px) * 0.20f;
                    float pageL = 0.85f - 0.34f * gutterSh + 0.10f * pageCurl - rEdgeSh - 0.08f * gAlong;
                    PaperColor(px, py, Clamp01(pageL), 42, out pr, out pg, out pb);
                    float foldLine = (float)Math.Exp(-Math.Pow(gPerp / 2.2f, 2));
                    pr *= (1f - 0.20f * foldLine); pg *= (1f - 0.20f * foldLine); pb *= (1f - 0.20f * foldLine);
                    BlendPixel(R, G, B, A, W, H, x, y, pr, pg, pb, aRightPage);
                }

                // Paint viewer-facing front cover on top
                if (aFront > 0.001f) {
                    float dxC = px - covCx, dyC = py - covCy;
                    float cu = dxC * ux + dyC * uy; // -left(spine) to +right(fore-edge), range ~ -55..+65
                    float cv = dxC * vx + dyC * vy; // -top to +bottom, range ~ -75..+75

                    // Broad directional top-left lighting with subtle bottom-right cover falloff (matches Novel & Textbook)
                    float lx = 1f - Clamp01((cu + 55f) / 120f);
                    float ly = 1f - Clamp01((cv + 75f) / 150f);
                    float cLight = 0.25f + 0.56f * (0.52f * lx + 0.48f * ly);
                    // Gentle fore-edge / bottom-right darkening like Textbook_Open_east
                    float foreSh = Smoothstep(38f, 64f, cu) * 0.14f + Smoothstep(46f, 75f, cv) * 0.12f;
                    CoverColor(px, py, Clamp01(cLight - foreSh), 43, out cr, out cg, out cb);

                    // Left spine band along TL->BL (matches MoonlightManual.png left spine!)
                    float distSpine = DistSeg(px, py, tlX, tlY, blX, blY);
                    float spineT = 1f - Smoothstep(15f, 21f, distSpine);
                    if (spineT > 0.001f) {
                        float cyl = (float)Math.Sin(Clamp01(distSpine / 20f) * Math.PI);
                        SpineColor(px, py, 0.26f + 0.50f * cyl * (0.6f + 0.4f * ly), 44, out sr, out sg, out sb);
                        cr = Lerp(cr, sr, spineT); cg = Lerp(cg, sg, spineT); cb = Lerp(cb, sb, spineT);
                    }

                    // Soft spine crease highlight/shadow at ~21px from left spine edge (zero dark stroke)
                    float creaseSh = (float)Math.Exp(-Math.Pow((distSpine - 21f) / 2.2f, 2));
                    float creaseHi = (float)Math.Exp(-Math.Pow((distSpine - 24.5f) / 2.0f, 2));
                    cr = cr * (1f - 0.16f * creaseSh) + 12f * creaseHi;
                    cg = cg * (1f - 0.16f * creaseSh) + 13f * creaseHi;
                    cb = cb * (1f - 0.16f * creaseSh) + 15f * creaseHi;

                    // 4 pale-linen thread-stitch ticks along the LEFT spine edge (matching MoonlightManual.png!)
                    float[] stFrac = new float[] { 0.20f, 0.40f, 0.60f, 0.80f };
                    for (int si = 0; si < stFrac.Length; si++) {
                        float stCx = Lerp(tlX, blX, stFrac[si]) + ux * 10.5f;
                        float stCy = Lerp(tlY, blY, stFrac[si]) + uy * 10.5f;
                        float dxs = px - stCx, dys = py - stCy;
                        float su = dxs * ux + dys * uy;
                        float sv = dxs * vx + dys * vy;
                        float aSt = Aa(SdRoundBox(su, sv, 0f, 0f, 8.0f, 2.1f, 0.9f), 1.0f);
                        if (aSt > 0.001f) {
                            SlipColor(px, py, 0.78f, 45, out str, out stg, out stb);
                            cr = Lerp(cr, str * 0.94f, aSt * 0.90f);
                            cg = Lerp(cg, stg * 0.94f, aSt * 0.90f);
                            cb = Lerp(cb, stb * 0.96f, aSt * 0.90f);
                        }
                    }

                    // Aged rice-paper vertical title slip on upper-right area of front cover (matching MoonlightManual.png!)
                    float aSlip = Aa(SdRoundBox(cu, cv, 24f, -22f, 9.5f, 23f, 1.6f), 1.0f);
                    if (aSlip > 0.001f) {
                        SlipColor(px, py, 0.74f, 46, out slr, out slg, out slb);
                        float b1 = Aa(SdRoundBox(cu, cv, 24f, -33f, 4.2f, 1.8f, 0.7f), 1.0f);
                        float b2 = Aa(SdRoundBox(cu, cv, 24f, -22f, 4.6f, 1.8f, 0.7f), 1.0f);
                        float b3 = Aa(SdRoundBox(cu, cv, 24f, -11f, 3.8f, 1.8f, 0.7f), 1.0f);
                        float ink = Clamp01(b1 + b2 + b3) * 0.64f;
                        slr = Lerp(slr, 64f, ink); slg = Lerp(slg, 70f, ink); slb = Lerp(slb, 82f, ink);
                        cr = Lerp(cr, slr, aSlip); cg = Lerp(cg, slg, aSlip); cb = Lerp(cb, slb, aSlip);
                    }

                    // Quiet pale moon-silver crescent seal in lower-center-left (matching MoonlightManual.png!)
                    float aMoon = Aa(SdCrescent(cu, cv, -8f, 18f, 12.5f, 10.2f, 4.8f, -3.5f), 1.0f);
                    if (aMoon > 0.001f) {
                        cr = Lerp(cr, 174f, aMoon * 0.84f);
                        cg = Lerp(cg, 194f, aMoon * 0.84f);
                        cb = Lerp(cb, 218f, aMoon * 0.84f);
                    }

                    // Subtle top-edge lip highlight along TL->TR where cover meets open cleft
                    float distTop = DistSeg(px, py, tlX, tlY, trX, trY);
                    float topHi = (float)Math.Exp(-Math.Pow((distTop - 4.0f) / 2.0f, 2));
                    cr += 12f * topHi; cg += 13f * topHi; cb += 15f * topHi;

                    BlendPixel(R, G, B, A, W, H, x, y, cr, cg, cb, aFront);
                }
            }
        }
    }

    // 5. VERTICAL SOUTH (matches Novel_Vertical_south bbox 27,9..36,54; rounded top arch, NO outer black outline)
    public static void PaintVerticalSouth(float[] R, float[] G, float[] B, float[] A, int W, int H) {
        float pr, pg, pb, cr, cg, cb;
        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                float px = x + 0.5f, py = y + 0.5f;
                // Slightly softer rounded top cap matching Novel_Vertical_south
                float chTop = (py < 60f) ? 11.5f : 2.0f;
                float dOuter = SdAsymChamferBox(px, py, 128f, 127f, 19.5f, 90.5f, chTop, chTop);
                float aOuter = Aa(dOuter, 1.3f);
                if (aOuter <= 0.001f) continue;

                float boardL = 1f - Smoothstep(112.5f, 114.5f, px);
                float boardR = Smoothstep(141.5f, 143.5f, px);
                float boardTop = 1f - Smoothstep(42f, 45f, py);
                float isBoard = Clamp01(boardL + boardR + boardTop);

                float topSection = 1f - Smoothstep(98f, 106f, py);
                float pageLight = Lerp(0.56f, 0.88f, topSection) - 0.08f * Clamp01((px - 114f) / 28f);
                PaperColor(px, py, pageLight, 51, out pr, out pg, out pb);

                float bLight = 0.28f + 0.38f * (1f - Clamp01((px - 108f) / 40f));
                CoverColor(px, py, bLight, 52, out cr, out cg, out cb);

                BlendPixel(R, G, B, A, W, H, x, y, Lerp(pr, cr, isBoard), Lerp(pg, cg, isBoard), Lerp(pb, cb, isBoard), aOuter);
            }
        }
    }

    // 6. VERTICAL NORTH (matches Novel_Vertical_north bbox 27,9..36,54; rounded bottom tip, NO outer black outline)
    public static void PaintVerticalNorth(float[] R, float[] G, float[] B, float[] A, int W, int H) {
        float cr, cg, cb, tr, tg, tb, br, bg, bb, pr, pg, pb;
        float[] bands = new float[] { 126f, 168f };
        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                float px = x + 0.5f, py = y + 0.5f;
                // Rounded bottom spine tip matching Novel_Vertical_north
                float chBot = (py > 185f) ? 10.0f : 1.5f;
                float dOuter = SdAsymChamferBox(px, py, 128f, 127f, 19.5f, 90.5f, chBot, chBot);
                float aOuter = Aa(dOuter, 1.3f);
                if (aOuter <= 0.001f) continue;

                float inTopZone = 1f - Smoothstep(58f, 66f, py);
                float inPageWidth = (1f - Smoothstep(140f, 143f, px)) * Smoothstep(113f, 116f, px);
                float lipY = 62f + 4f * (float)Math.Cos(((px - 128f) / 20f) * Math.PI * 0.5f);
                float isSpine = Smoothstep(lipY - 1.5f, lipY + 1.5f, py);

                float cyl = (float)Math.Sin(Clamp01((px - 108f) / 40f) * Math.PI);
                float spineL = 0.26f + 0.48f * cyl * (0.75f + 0.25f * (1f - (px - 108f) / 40f));
                SpineColor(px, py, spineL, 61, out cr, out cg, out cb);

                float aTab = Aa(SdRoundBox(px, py, 128f, 96f, 9.5f, 14f, 1.2f), 1.0f);
                if (aTab > 0.001f) {
                    SlipColor(px, py, 0.58f + 0.16f * cyl, 62, out tr, out tg, out tb);
                    cr = Lerp(cr, tr, aTab * 0.9f); cg = Lerp(cg, tg, aTab * 0.9f); cb = Lerp(cb, tb, aTab * 0.9f);
                }

                for (int bi = 0; bi < bands.Length; bi++) {
                    float aB = Aa(SdRoundBox(px, py, 128f, bands[bi], 14f, 2.2f, 0.8f), 1.0f);
                    if (aB > 0.001f) {
                        SlipColor(px, py, 0.65f * cyl, 63, out br, out bg, out bb);
                        cr = Lerp(cr, br, aB * 0.72f); cg = Lerp(cg, bg, aB * 0.72f); cb = Lerp(cb, bb, aB * 0.72f);
                    }
                }

                float botFade = Smoothstep(206f, 218f, py);
                cr *= (1f - 0.18f * botFade); cg *= (1f - 0.18f * botFade); cb *= (1f - 0.18f * botFade);

                PaperColor(px, py, 0.82f - 0.10f * ((px - 114f) / 28f), 64, out pr, out pg, out pb);
                float pageMask = inTopZone * inPageWidth * (1f - isSpine);
                BlendPixel(R, G, B, A, W, H, x, y, Lerp(cr, pr, pageMask), Lerp(cg, pg, pageMask), Lerp(cb, pb, pageMask), aOuter);
            }
        }
    }

    // 7. VERTICAL EAST (matches Novel_Vertical_east bbox 21,15..42,50; clean crease + slip, NO outer black outline)
    public static void PaintVerticalEast(float[] R, float[] G, float[] B, float[] A, int W, int H) {
        float cr, cg, cb, sr, sg, sb, slr, slg, slb, pr, pg, pb;
        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                float px = x + 0.5f, py = y + 0.5f;
                float dOuter = SdAsymChamferBox(px, py, 126f, 130f, 42f, 70f, 1.5f, 8.5f);
                float aOuter = Aa(dOuter, 1.3f);
                if (aOuter <= 0.001f) continue;

                float inTop = 1f - Smoothstep(77f, 80f, py);
                float leftOfSpine = 1f - Smoothstep(153f, 157f, px);
                float pageMask = inTop * leftOfSpine;

                float cLight = 0.32f + 0.45f * (1f - (px - 84f) / 84f) * 0.55f + 0.30f * (1f - (py - 80f) / 120f);
                CoverColor(px, py, cLight, 71, out cr, out cg, out cb);

                // Clean spine edge on right (x ~ 154..168) without noisy micro-ticks
                float spineT = Smoothstep(152f, 160f, px);
                if (spineT > 0.001f) {
                    SpineColor(px, py, 0.28f + 0.35f * (1f - (px - 154f) / 14f), 72, out sr, out sg, out sb);
                    cr = Lerp(cr, sr, spineT); cg = Lerp(cg, sg, spineT); cb = Lerp(cb, sb, spineT);
                }

                float creaseSh = (float)Math.Exp(-Math.Pow((px - 151.5f) / 1.8f, 2)) * (1f - pageMask);
                cr *= (1f - 0.14f * creaseSh); cg *= (1f - 0.14f * creaseSh); cb *= (1f - 0.14f * creaseSh);

                float aSlip = Aa(SdRoundBox(px, py, 124f, 124f, 9.5f, 22f, 1.5f), 1.0f);
                if (aSlip > 0.001f) {
                    SlipColor(px, py, 0.72f, 73, out slr, out slg, out slb);
                    cr = Lerp(cr, slr, aSlip); cg = Lerp(cg, slg, aSlip); cb = Lerp(cb, slb, aSlip);
                }

                PaperColor(px, py, 0.88f - 0.14f * ((py - 60f) / 18f), 75, out pr, out pg, out pb);
                BlendPixel(R, G, B, A, W, H, x, y, Lerp(cr, pr, pageMask), Lerp(cg, pg, pageMask), Lerp(cb, pb, pageMask), aOuter);
            }
        }
    }
}
'@
    Add-Type -TypeDefinition $cs
}

$jobs = @(
    @{ Name = 'MoonlightManual.png';                Method = 'PaintClosed';        Outline = $true },
    @{ Name = 'MoonlightManual_Open_south.png';     Method = 'PaintOpenSouth';     Outline = $true },
    @{ Name = 'MoonlightManual_Open_north.png';     Method = 'PaintOpenNorth';     Outline = $true },
    @{ Name = 'MoonlightManual_Open_east.png';      Method = 'PaintOpenEast';      Outline = $true },
    @{ Name = 'MoonlightManual_Vertical_south.png'; Method = 'PaintVerticalSouth'; Outline = $false },
    @{ Name = 'MoonlightManual_Vertical_north.png'; Method = 'PaintVerticalNorth'; Outline = $false },
    @{ Name = 'MoonlightManual_Vertical_east.png';  Method = 'PaintVerticalEast';  Outline = $false }
)

foreach ($j in $jobs) {
    if ($OnlyOpenEast -and $j.Name -ne 'MoonlightManual_Open_east.png') { continue }
    $c = New-RimRasterCanvas -Width 64 -Height 64 -Supersample 4
    [MoonlightManualPainter]::($j.Method)($c.R, $c.G, $c.B, $c.A, $c.W, $c.H)
    if ($j.Outline) {
        Add-RimOutline -Canvas $c -ThicknessPx 6.5 -R 12 -G 11 -B 11
    }
    $path = Join-Path $outDir $j.Name
    Save-RimRasterPng -Canvas $c -Path $path
    Write-Host "Painted $path"
}
