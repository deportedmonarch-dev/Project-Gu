# Supersampled breakthrough visual assets generator (Windows PowerShell 5.1)
# Produces:
#   1. Aperture-wall fracture overlays (5 progressive stages: 10/30/50/70/90 %, 256x256)
#   2. Aperture-wall shatter burst (flash + 2 follow-up frames, 256x256)
#   3. Pawn-side effects (assault aura, instability overlay, breakthrough burst, 128x128)
# All outputs are neutral grayscale + straight alpha for runtime tinting.
param(
    [string]$OutDir = (Join-Path $PSScriptRoot 'export'),
    [string[]]$Only = @()
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Import-Module (Join-Path $repoRoot '.agents\skills\vanilla-art\tools\RimWorldRaster.psm1') -Force

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

if (-not ([System.Management.Automation.PSTypeName]'BreakthroughPainter.Engine').Type) {
    $cs = @'
using System;
using System.Collections.Generic;

namespace BreakthroughPainter {
    internal static class MathUtil {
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

    public struct CrackSeg {
        public float X0, Y0, X1, Y1;
        public float W0, W1;
        public float Strength;
        public int StageMin;
        public bool IsStressCore;
    }

    public struct Shard {
        public float Cx, Cy;
        public float Angle;
        public float Len, HalfW;
        public float Alpha;
        public float Lum;
    }

    public static class Engine {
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

        private static float Hash1(int i, int seed) {
            unchecked {
                uint h = (uint)(i * 374761393 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= (h >> 16);
                return (h & 0xFFFFu) / 65535.0f;
            }
        }

        private static float WrapAngle(float a) {
            float twoPi = (float)(2.0 * Math.PI);
            a = a % twoPi;
            if (a < 0f) a += twoPi;
            return a;
        }

        private static float AngleDist(float a, float b) {
            float d = Math.Abs(WrapAngle(a) - WrapAngle(b));
            float twoPi = (float)(2.0 * Math.PI);
            return d > (float)Math.PI ? twoPi - d : d;
        }

        private static float DistToSeg(float px, float py, CrackSeg s, out float tOut, out float sideSign) {
            float dx = s.X1 - s.X0;
            float dy = s.Y1 - s.Y0;
            float len2 = dx * dx + dy * dy;
            if (len2 < 1e-8f) {
                tOut = 0f;
                sideSign = 1f;
                return (float)Math.Sqrt((px - s.X0) * (px - s.X0) + (py - s.Y0) * (py - s.Y0));
            }
            float t = ((px - s.X0) * dx + (py - s.Y0) * dy) / len2;
            t = MathUtil.Clamp01(t);
            tOut = t;
            float qx = s.X0 + dx * t;
            float qy = s.Y0 + dy * t;
            // Upper-left light direction (-0.6, -0.8): positive when pixel is lit-bevel side relative to crack tangent
            float vx = px - qx;
            float vy = py - qy;
            sideSign = vx * (-0.6f) + vy * (-0.8f);
            return (float)Math.Sqrt(vx * vx + vy * vy);
        }

        private static void AddCrackBranch(
            List<CrackSeg> list,
            float startR, float startAng,
            float dR, float dAng,
            int steps, float baseW, float strength,
            int stageMin, int seed, bool allowSubBranch, bool stressCore)
        {
            float r = startR;
            float a = startAng;
            float prevX = r * (float)Math.Sin(a);
            float prevY = -r * (float)Math.Cos(a);

            for (int i = 0; i < steps; i++) {
                float frac = (float)i / Math.Max(1, steps - 1);
                float nextFrac = (float)(i + 1) / Math.Max(1, steps - 1);

                float jitterR = (Hash1(i * 13 + 1, seed) - 0.5f) * 0.012f;
                float jitterA = (Hash1(i * 19 + 7, seed) - 0.5f) * 0.055f;

                // Subtle attraction toward nearest of the 24 crystalline plate seams
                float platePeriod = (float)(2.0 * Math.PI / 24.0);
                float nearestSeam = (float)Math.Round(a / platePeriod) * platePeriod;
                float seamPull = (nearestSeam - a) * 0.14f;

                r = MathUtil.Clamp01(r + dR / steps + jitterR);
                if (r < 0.797f) r = 0.797f + (0.797f - r) * 0.4f;
                if (r > 0.927f) r = 0.927f - (r - 0.927f) * 0.4f;
                a += dAng / steps + jitterA + seamPull;

                float nx = r * (float)Math.Sin(a);
                float ny = -r * (float)Math.Cos(a);

                float w0 = baseW * (1f - 0.65f * frac * frac);
                float w1 = baseW * (1f - 0.65f * nextFrac * nextFrac);

                list.Add(new CrackSeg {
                    X0 = prevX, Y0 = prevY, X1 = nx, Y1 = ny,
                    W0 = Math.Max(0.0022f, w0), W1 = Math.Max(0.0018f, w1),
                    Strength = strength, StageMin = stageMin, IsStressCore = stressCore
                });

                if (allowSubBranch && i >= 1 && i < steps - 1 && Hash1(i * 31 + 3, seed) > 0.52f) {
                    float sign = Hash1(i * 43 + 5, seed) > 0.5f ? 1f : -1f;
                    float subDR = (r > 0.86f ? -0.045f : 0.052f) + (Hash1(i * 59, seed) - 0.5f) * 0.02f;
                    float subDA = sign * (0.09f + Hash1(i * 61, seed) * 0.08f);
                    AddCrackBranch(list, r, a, subDR, subDA, 4, baseW * 0.62f, strength * 0.85f, Math.Min(5, stageMin + 1), seed + i * 97 + 19, false, false);
                }

                prevX = nx; prevY = ny;
            }
        }

        private static List<CrackSeg> BuildCrackNetwork() {
            var segs = new List<CrackSeg>();
            float twoPi = (float)(2.0 * Math.PI);
            // 16 asymmetric fracture origins around the 24-plate ring (angles in radians, 0 = top)
            // Carefully ordered so each stage expands organically from earlier fissures:
            //   Stage 1 (~10%): 2 clusters (index 0..1)
            //   Stage 2 (~30%): +3 clusters (index 2..4)
            //   Stage 3 (~50%): +4 clusters (index 5..8)
            //   Stage 4 (~70%): +4 clusters (index 9..12)
            //   Stage 5 (~90%): +4 clusters (index 13..16)
            float[] anglesDeg = {
                38f, 226f,                 // Stage 1 (~10%)
                108f, 304f, 162f,          // Stage 2 (~30%)
                14f, 76f, 266f, 338f,      // Stage 3 (~50%)
                134f, 196f, 246f, 318f,    // Stage 4 (~70%)
                56f, 92f, 178f, 286f       // Stage 5 (~90%)
            };
            int[] stageForOrigin = {
                1, 1,
                2, 2, 2,
                3, 3, 3, 3,
                4, 4, 4, 4,
                5, 5, 5, 5
            };

            for (int idx = 0; idx < anglesDeg.Length; idx++) {
                float a0 = anglesDeg[idx] * twoPi / 360f;
                int st = stageForOrigin[idx];
                int seed = 400 + idx * 137;
                // Primary radial-diagonal breach starting squarely inside the 24-plate wall ring (0.799..0.855)
                float startR = (idx % 2 == 0) ? 0.799f : 0.856f;
                float dR = (idx % 2 == 0) ? 0.112f : -0.056f;
                float dir = (Hash1(idx, 11) > 0.5f) ? 1f : -1f;
                float dA = dir * (0.065f + Hash1(idx, 23) * 0.085f);
                float baseW = st <= 2 ? 0.0092f : (st == 3 ? 0.0102f : 0.0112f);
                AddCrackBranch(segs, startR, a0, dR, dA, 6, baseW, 1.0f, st, seed, true, st <= 3);

                // Cross-plate diagonal splinter bridging adjacent plates inside r=0.80..0.865
                float tanDir = -dir;
                AddCrackBranch(segs, 0.818f + (Hash1(idx, 37) - 0.5f) * 0.025f, a0 + dir * 0.02f,
                    (idx % 2 == 0 ? 0.048f : -0.032f), tanDir * (0.14f + Hash1(idx, 47) * 0.09f),
                    5, baseW * 0.82f, 0.94f, Math.Min(5, st + 1), seed + 53, false, st >= 2);
            }
            return segs;
        }

        public static void RenderCrackStage(float[] R, float[] G, float[] B, float[] A, int W, int H, int stage) {
            var allSegs = BuildCrackNetwork();
            // Filter segments active at this stage; widen existing cracks slightly as stage rises
            var active = new List<CrackSeg>();
            float widen = 1.0f + (stage - 1) * 0.11f;
            float maxRAllowed = stage == 1 ? 0.878f : (stage == 2 ? 0.896f : (stage == 3 ? 0.914f : 0.928f));

            foreach (var s in allSegs) {
                if (s.StageMin <= stage) {
                    var copy = s;
                    copy.W0 *= widen;
                    copy.W1 *= widen;
                    active.Add(copy);
                }
            }

            float cx = (W - 1) * 0.5f;
            float cy = (H - 1) * 0.5f;
            float halfW = W * 0.5f;
            float halfH = H * 0.5f;

            for (int y = 0; y < H; y++) {
                float v = (y - cy) / halfH;
                for (int x = 0; x < W; x++) {
                    float u = (x - cx) / halfW;
                    float r = (float)Math.Sqrt(u * u + v * v);
                    if (r < 0.793f || r > 0.933f) continue;

                    // Strict confinement to wall ring (zero leak into primeval sea or outside outer shell)
                    float innerMask = MathUtil.Smoothstep(0.794f, 0.801f, r);
                    float outerMask = 1f - MathUtil.Smoothstep(maxRAllowed - 0.012f, maxRAllowed, r);
                    float ringMask = innerMask * outerMask;
                    if (ringMask <= 0.002f) continue;

                    float bestTrough = 0f;
                    float bestBevel = 0f;
                    float bestStress = 0f;

                    for (int k = 0; k < active.Count; k++) {
                        var s = active[k];
                        // Quick bounding check
                        float minX = Math.Min(s.X0, s.X1) - 0.04f;
                        float maxX = Math.Max(s.X0, s.X1) + 0.04f;
                        float minY = Math.Min(s.Y0, s.Y1) - 0.04f;
                        float maxY = Math.Max(s.Y0, s.Y1) + 0.04f;
                        if (u < minX || u > maxX || v < minY || v > maxY) continue;

                        float tSeg, side;
                        float dist = DistToSeg(u, v, s, out tSeg, out side);
                        float w = MathUtil.Lerp(s.W0, s.W1, tSeg);
                        float wobble = (MathUtil.Fbm(u * 38f + k * 0.7f, v * 38f - k * 0.5f, 901) - 0.5f) * 0.0025f;
                        float d = dist + wobble;

                        // Dark fissure trough
                        float trough = (1f - MathUtil.Smoothstep(w * 0.42f, w * 1.15f, d)) * s.Strength;
                        if (trough > bestTrough) bestTrough = trough;

                        // Pale mineral catchlight bevel on lit rim side
                        if (side > 0.0005f) {
                            float bevelBand = MathUtil.Smoothstep(w * 0.72f, w * 1.15f, d) * (1f - MathUtil.Smoothstep(w * 1.35f, w * 2.35f, d));
                            float bevel = bevelBand * s.Strength * 0.76f;
                            if (bevel > bestBevel) bestBevel = bevel;
                        }

                        // Subtle internal essence pressure line on severe stages (4 & 5)
                        if (stage >= 4 && s.IsStressCore) {
                            float stressW = stage == 5 ? w * 0.44f : w * 0.28f;
                            float stress = (1f - MathUtil.Smoothstep(0f, stressW, Math.Abs(d))) * (stage == 5 ? 0.52f : 0.26f);
                            if (stress > bestStress) bestStress = stress;
                        }
                    }

                    if (bestTrough <= 0.002f && bestBevel <= 0.002f) continue;

                    // Composite bevel under dark fissure trough, then inner stress glint
                    if (bestBevel > 0.002f) {
                        BlendPixel(R, G, B, A, W, H, x, y, 222f, 222f, 222f, bestBevel * ringMask);
                    }
                    if (bestTrough > 0.002f) {
                        float ta = MathUtil.Clamp01(bestTrough * 1.05f) * ringMask;
                        BlendPixel(R, G, B, A, W, H, x, y, 17f, 17f, 17f, ta);
                    }
                    if (bestStress > 0.002f) {
                        BlendPixel(R, G, B, A, W, H, x, y, 242f, 242f, 242f, bestStress * ringMask);
                    }
                }
            }
        }

        public static void RenderShatterFrame(float[] R, float[] G, float[] B, float[] A, int W, int H, int frame) {
            float cx = (W - 1) * 0.5f;
            float cy = (H - 1) * 0.5f;
            float halfW = W * 0.5f;
            float halfH = H * 0.5f;

            // Generate crystalline wall shards for frames 2 and 3
            var shards = new List<Shard>();
            if (frame >= 2) {
                int count = frame == 2 ? 24 : 16;
                for (int i = 0; i < count; i++) {
                    float a = (float)(i * 2.0 * Math.PI / count) + (Hash1(i, 71) - 0.5f) * 0.24f;
                    float baseR = frame == 2 ? 0.835f : 0.885f;
                    float radOff = (Hash1(i, 73) - 0.45f) * (frame == 2 ? 0.17f : 0.14f);
                    float rr = Math.Min(0.942f, Math.Max(0.66f, baseR + radOff));
                    shards.Add(new Shard {
                        Cx = rr * (float)Math.Sin(a),
                        Cy = -rr * (float)Math.Cos(a),
                        Angle = a + (Hash1(i, 79) - 0.5f) * 0.95f,
                        Len = (frame == 2 ? 0.044f : 0.028f) + Hash1(i, 83) * 0.024f,
                        HalfW = (frame == 2 ? 0.017f : 0.011f) + Hash1(i, 89) * 0.009f,
                        Alpha = (frame == 2 ? 1.0f : (i % 2 == 0 ? 1.0f : 0.72f)),
                        Lum = frame == 2 ? 250f : 238f
                    });
                }
            }

            for (int y = 0; y < H; y++) {
                float v = (y - cy) / halfH;
                for (int x = 0; x < W; x++) {
                    float u = (x - cx) / halfW;
                    float r = (float)Math.Sqrt(u * u + v * v);
                    if (r > 0.980f) continue;

                    float edgeFade = 1f - MathUtil.Smoothstep(0.945f, 0.980f, r);
                    float ang = (float)Math.Atan2(u, -v);
                    float n = MathUtil.Fbm(u * 7.5f + 4.1f, v * 7.5f - 2.3f, 511 + frame * 37);

                    if (frame == 1) {
                        // Breakthrough peak flash centered on the shattering wall ring (r ~ 0.835)
                        float ringCore = (float)Math.Exp(-Math.Pow((r - 0.835f) / 0.024f, 2));
                        float ringBloom = (float)Math.Exp(-Math.Pow((r - 0.835f) / 0.095f, 2)) * 0.78f;

                        // Asymmetric radial fracture-light rays (11 rays modulated by FBM)
                        float rayWave = 0.5f + 0.5f * (float)Math.Sin(ang * 11f + n * 3.4f);
                        float rayWave2 = 0.5f + 0.5f * (float)Math.Cos(ang * 7f - n * 2.1f);
                        float rays = (float)Math.Pow(rayWave * 0.65f + rayWave2 * 0.35f, 2.6f);
                        float rayEnv = MathUtil.Smoothstep(0.45f, 0.82f, r) * (1f - MathUtil.Smoothstep(0.84f, 0.975f, r));

                        // Crisp inner rim flash at sea/wall junction
                        float innerRim = (float)Math.Exp(-Math.Pow((r - 0.798f) / 0.015f, 2)) * 0.65f;

                        float alpha = MathUtil.Clamp01((ringCore * 1.05f + ringBloom + rays * rayEnv * 0.62f + innerRim) * edgeFade);
                        if (alpha > 0.002f) {
                            float lum = MathUtil.Lerp(228f, 255f, MathUtil.Clamp01(ringCore + 0.35f * rays));
                            BlendPixel(R, G, B, A, W, H, x, y, lum, lum, lum, alpha);
                        }
                    } else if (frame == 2) {
                        // Expanding ring + crisp crystalline wall fragments
                        float expRing = (float)Math.Exp(-Math.Pow((r - 0.885f) / 0.042f, 2)) * 0.62f * (0.75f + 0.25f * n);
                        float innerEcho = (float)Math.Exp(-Math.Pow((r - 0.780f) / 0.025f, 2)) * 0.24f;
                        float aRing = MathUtil.Clamp01((expRing + innerEcho) * edgeFade);
                        if (aRing > 0.002f) {
                            BlendPixel(R, G, B, A, W, H, x, y, 234f, 234f, 234f, aRing);
                        }
                    } else {
                        // Frame 3: soft dissipating halo + lingering dust motes
                        float mistRing = (float)Math.Exp(-Math.Pow((r - 0.915f) / 0.048f, 2)) * 0.32f * (0.6f + 0.4f * n);
                        float aMist = MathUtil.Clamp01(mistRing * edgeFade);
                        if (aMist > 0.002f) {
                            BlendPixel(R, G, B, A, W, H, x, y, 222f, 222f, 222f, aMist);
                        }
                    }

                    // Draw crystalline shards for frames 2 and 3
                    if (shards.Count > 0 && r > 0.58f) {
                        for (int sIdx = 0; sIdx < shards.Count; sIdx++) {
                            var sh = shards[sIdx];
                            float dx = u - sh.Cx;
                            float dy = v - sh.Cy;
                            if (Math.Abs(dx) > sh.Len * 1.6f || Math.Abs(dy) > sh.Len * 1.6f) continue;

                            float cs = (float)Math.Cos(sh.Angle);
                            float sn = (float)Math.Sin(sh.Angle);
                            float lx = dx * cs + dy * sn;
                            float ly = -dx * sn + dy * cs;

                            // Diamond/wedge crystal profile with crisp opaque core so shards read cleanly over orb
                            float dShard = Math.Abs(lx) / sh.Len + Math.Abs(ly) / sh.HalfW - 1.0f;
                            if (dShard < 0.25f) {
                                float sa = (dShard < -0.35f ? 1.0f : (1f - MathUtil.Smoothstep(-0.35f, 0.22f, dShard))) * sh.Alpha * edgeFade;
                                if (sa > 0.002f) {
                                    float facet = lx < 0f ? 252f : 216f;
                                    if (dShard > -0.06f && frame == 2) {
                                        BlendPixel(R, G, B, A, W, H, x, y, 165f, 165f, 165f, sa * 0.75f);
                                    } else {
                                        BlendPixel(R, G, B, A, W, H, x, y, Math.Min(255f, facet), Math.Min(255f, facet), Math.Min(255f, facet), sa);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public static void RenderAssaultAura(float[] R, float[] G, float[] B, float[] A, int W, int H) {
            // 128x128 (256x256 supersampled): soft pulsing ring around pawn, grayscale for essence tint
            float cx = (W - 1) * 0.5f;
            float cy = (H - 1) * 0.5f;
            float halfW = W * 0.5f;
            float halfH = H * 0.5f;

            for (int y = 0; y < H; y++) {
                float v = (y - cy) / halfH;
                for (int x = 0; x < W; x++) {
                    float u = (x - cx) / halfW;
                    float r = (float)Math.Sqrt(u * u + v * v);
                    if (r > 0.960f) continue;

                    float edgeFade = 1f - MathUtil.Smoothstep(0.890f, 0.960f, r);
                    float ang = (float)Math.Atan2(u, -v);
                    float n = MathUtil.Fbm(u * 4.2f + 1.7f, v * 4.2f - 3.1f, 801);

                    // Subtle non-CAD organic wobble on ring radius
                    float rWobble = r + (n - 0.5f) * 0.028f;

                    // Main soft pulsing aura ring (spine reaches A=1.0 for default-zoom readability, soft RimWorld bloom)
                    float mainRing = (float)Math.Exp(-Math.Pow((rWobble - 0.72f) / 0.068f, 2));
                    float softHalo = (float)Math.Exp(-Math.Pow((rWobble - 0.72f) / 0.165f, 2)) * 0.45f;

                    // Subtle secondary inner resonance halo
                    float innerRing = (float)Math.Exp(-Math.Pow((rWobble - 0.52f) / 0.052f, 2)) * 0.22f;

                    // Gentle organic azimuthal variation (avoids pinched 7-lobed gear look)
                    float wave = 0.88f + 0.12f * (float)Math.Sin(ang * 5f + n * 3.2f);

                    // Keep pawn center clear (r < 0.36 stays very quiet)
                    float centerMask = MathUtil.Smoothstep(0.24f, 0.44f, r);

                    float alpha = MathUtil.Clamp01(((mainRing * 1.02f + softHalo) * wave + innerRing) * centerMask * edgeFade);
                    if (alpha > 0.002f) {
                        float lum = MathUtil.Lerp(212f, 255f, MathUtil.Clamp01(mainRing * 0.9f + 0.1f));
                        BlendPixel(R, G, B, A, W, H, x, y, lum, lum, lum, alpha);
                    }
                }
            }
        }

        public static void RenderInstabilityOverlay(float[] R, float[] G, float[] B, float[] A, int W, int H) {
            // 128x128 (256x256 supersampled): asymmetric jitter/flicker arcs + tension flecks around pawn (NO skin cracks)
            float cx = (W - 1) * 0.5f;
            float cy = (H - 1) * 0.5f;
            float halfW = W * 0.5f;
            float halfH = H * 0.5f;

            // 3 asymmetric peripheral tension arcs + 7 sharp outer flecks
            float[] arcCenterAng = { 0.45f, 2.65f, 4.75f };
            float[] arcSpan = { 0.85f, 0.72f, 0.95f };
            float[] arcRad = { 0.67f, 0.74f, 0.61f };

            float[] moteAng = { 0.15f, 1.35f, 2.05f, 3.45f, 4.10f, 5.45f, 5.95f };
            float[] moteRad = { 0.82f, 0.58f, 0.84f, 0.63f, 0.86f, 0.79f, 0.55f };
            float[] moteSize = { 0.055f, 0.045f, 0.050f, 0.042f, 0.048f, 0.052f, 0.040f };

            for (int y = 0; y < H; y++) {
                float v = (y - cy) / halfH;
                for (int x = 0; x < W; x++) {
                    float u = (x - cx) / halfW;
                    float r = (float)Math.Sqrt(u * u + v * v);
                    if (r < 0.40f || r > 0.960f) continue; // Center completely clear of pawn body/face

                    float edgeFade = MathUtil.Smoothstep(0.41f, 0.47f, r) * (1f - MathUtil.Smoothstep(0.90f, 0.960f, r));
                    float ang = WrapAngle((float)Math.Atan2(u, -v));
                    float n = MathUtil.Fbm(u * 8.5f - 2.1f, v * 8.5f + 5.4f, 913);

                    float totalA = 0f;
                    float corePeak = 0f;

                    // Tension flicker arcs with continuous (u,v) FBM perturbation (zero 12-o'clock wrap seam)
                    for (int i = 0; i < arcCenterAng.Length; i++) {
                        float da = AngleDist(ang, arcCenterAng[i]);
                        if (da > arcSpan[i]) continue;
                        float endTaper = 1f - MathUtil.Smoothstep(arcSpan[i] * 0.42f, arcSpan[i], da);
                        float jitter = (MathUtil.Fbm(u * 5.2f + i * 3.1f, v * 5.2f - i * 2.3f, 940 + i) - 0.5f) * 0.088f;
                        float dr = Math.Abs(r - (arcRad[i] + jitter));

                        float spine = (float)Math.Exp(-Math.Pow(dr / 0.026f, 2)) * endTaper;
                        float bloom = (float)Math.Exp(-Math.Pow(dr / 0.072f, 2)) * endTaper * 0.52f;
                        totalA = Math.Max(totalA, spine + bloom);
                        corePeak = Math.Max(corePeak, spine);
                    }

                    // Sharp anisotropic tension sparks/flecks
                    for (int m = 0; m < moteAng.Length; m++) {
                        float mx = moteRad[m] * (float)Math.Sin(moteAng[m]);
                        float my = -moteRad[m] * (float)Math.Cos(moteAng[m]);
                        float dx = u - mx;
                        float dy = v - my;
                        float cs = (float)Math.Cos(moteAng[m]);
                        float sn = (float)Math.Sin(moteAng[m]);
                        float lx = dx * cs + dy * sn;
                        float ly = -dx * sn + dy * cs;
                        float dm = (float)Math.Sqrt((lx / (moteSize[m] * 1.4f)) * (lx / (moteSize[m] * 1.4f)) + (ly / (moteSize[m] * 0.55f)) * (ly / (moteSize[m] * 0.55f)));
                        if (dm < 2.5f) {
                            float ma = (float)Math.Exp(-dm * dm * 1.6f) * 0.92f;
                            totalA = Math.Max(totalA, ma);
                            corePeak = Math.Max(corePeak, (float)Math.Exp(-dm * dm * 4.5f));
                        }
                    }

                    float alpha = MathUtil.Clamp01(totalA * edgeFade * (0.85f + 0.15f * n));
                    if (alpha > 0.002f) {
                        float lum = MathUtil.Lerp(210f, 255f, corePeak);
                        BlendPixel(R, G, B, A, W, H, x, y, lum, lum, lum, alpha);
                    }
                }
            }
        }

        public static void RenderBreakthroughBurst(float[] R, float[] G, float[] B, float[] A, int W, int H) {
            // 128x128 (256x256 supersampled): sharp asymmetric shock front + 12 radiant outward rays + flying shards, grayscale
            float cx = (W - 1) * 0.5f;
            float cy = (H - 1) * 0.5f;
            float halfW = W * 0.5f;
            float halfH = H * 0.5f;
            float twoPi = (float)(2.0 * Math.PI);

            // 12 asymmetric outward breakthrough rays (alternating long primary & shorter secondary)
            int rayCount = 12;
            float[] rayDirX = new float[rayCount];
            float[] rayDirY = new float[rayCount];
            float[] rayLen  = new float[rayCount];
            float[] rayW    = new float[rayCount];
            float[] rayStr  = new float[rayCount];
            for (int i = 0; i < rayCount; i++) {
                bool primary = (i % 2 == 0);
                float a = i * twoPi / rayCount + (Hash1(i, 141) - 0.5f) * 0.16f;
                rayDirX[i] = (float)Math.Sin(a);
                rayDirY[i] = -(float)Math.Cos(a);
                rayLen[i]  = primary ? (0.86f + Hash1(i, 149) * 0.08f) : (0.72f + Hash1(i, 151) * 0.08f);
                rayW[i]    = primary ? 0.036f : 0.025f;
                rayStr[i]  = primary ? 0.96f : 0.72f;
            }

            // 10 crisp outward crystal/essence shards flying past the shock front in the ray gaps
            var shards = new List<Shard>();
            for (int i = 0; i < 10; i++) {
                float a = (i + 0.5f) * twoPi / 10.0f + (Hash1(i, 121) - 0.5f) * 0.22f;
                float rr = 0.71f + (Hash1(i, 127) - 0.35f) * 0.18f;
                shards.Add(new Shard {
                    Cx = rr * (float)Math.Sin(a),
                    Cy = -rr * (float)Math.Cos(a),
                    Angle = a + (Hash1(i, 139) - 0.5f) * 0.18f,
                    Len = 0.068f + Hash1(i, 131) * 0.030f,
                    HalfW = 0.019f + Hash1(i, 137) * 0.008f,
                    Alpha = 1.0f,
                    Lum = 254f
                });
            }

            for (int y = 0; y < H; y++) {
                float v = (y - cy) / halfH;
                for (int x = 0; x < W; x++) {
                    float u = (x - cx) / halfW;
                    float r = (float)Math.Sqrt(u * u + v * v);
                    if (r > 0.960f) continue;

                    float edgeFade = 1f - MathUtil.Smoothstep(0.890f, 0.960f, r);
                    float n = MathUtil.Fbm(u * 6.0f + 2.7f, v * 6.0f - 1.9f, 707);

                    // Crisp asymmetric shockwave front at r = 0.56 (sharp leading edge, soft trailing wake)
                    float rFront = 0.56f + (n - 0.5f) * 0.024f;
                    float dFront = r - rFront;
                    float sigmaFront = dFront > 0f ? 0.022f : 0.072f;
                    float shockFront = (float)Math.Exp(-(dFront * dFront) / (sigmaFront * sigmaFront));
                    float shockHalo  = (float)Math.Exp(-(dFront * dFront) / 0.016f) * 0.36f;

                    // Explicit tapered outward breakthrough rays (clearly protrude outside the shock front)
                    float rayVal = 0f;
                    if (r > 0.30f) {
                        for (int i = 0; i < rayCount; i++) {
                            float proj = u * rayDirX[i] + v * rayDirY[i];
                            if (proj <= 0.30f || proj >= rayLen[i]) continue;
                            float perp = Math.Abs(u * (-rayDirY[i]) + v * rayDirX[i]);
                            float tRay = (proj - 0.30f) / (rayLen[i] - 0.30f);
                            float wHere = rayW[i] * (1f - 0.80f * tRay);
                            if (perp > wHere * 3.0f) continue;
                            float spine = (float)Math.Exp(-(perp * perp) / (wHere * wHere));
                            float bloom = (float)Math.Exp(-(perp * perp) / (wHere * wHere * 4.5f)) * 0.38f;
                            float env = MathUtil.Smoothstep(0.30f, 0.48f, proj) * (1f - MathUtil.Smoothstep(rayLen[i] * 0.70f, rayLen[i], proj));
                            float rv = (spine + bloom) * env * rayStr[i];
                            if (rv > rayVal) rayVal = rv;
                        }
                    }

                    // Subtle central glow (kept quiet so pawn body/face stays legible)
                    float centerMist = (float)Math.Exp(-r * r / 0.14f) * 0.24f;

                    float alpha = Math.Max(shockFront + shockHalo, rayVal) + centerMist * (1f - 0.4f * shockFront);

                    // Flying outward shards
                    for (int m = 0; m < shards.Count; m++) {
                        var sh = shards[m];
                        float dx = u - sh.Cx;
                        float dy = v - sh.Cy;
                        if (Math.Abs(dx) > 0.14f || Math.Abs(dy) > 0.14f) continue;
                        float cs = (float)Math.Cos(sh.Angle);
                        float sn = (float)Math.Sin(sh.Angle);
                        float lx = dx * cs + dy * sn;
                        float ly = -dx * sn + dy * cs;
                        // Radial dart/diamond profile
                        float dShard = Math.Abs(lx) / sh.Len + Math.Abs(ly) / sh.HalfW - 1.0f;
                        if (dShard < 0.35f) {
                            float sa = (dShard < -0.25f ? 1.0f : (1f - MathUtil.Smoothstep(-0.25f, 0.32f, dShard))) * sh.Alpha;
                            alpha = Math.Max(alpha, sa);
                        }
                    }

                    alpha = MathUtil.Clamp01(alpha * edgeFade);
                    if (alpha > 0.002f) {
                        float lum = MathUtil.Lerp(226f, 255f, MathUtil.Clamp01(shockFront * 0.7f + rayVal * 0.6f));
                        BlendPixel(R, G, B, A, W, H, x, y, lum, lum, lum, alpha);
                    }
                }
            }
        }
    }
}
'@
    Add-Type -TypeDefinition $cs
}

function Export-Asset([string]$fileName, [int]$size, [scriptblock]$draw) {
    if ($Only.Count -gt 0 -and ($Only -notcontains $fileName)) { return }
    $canvas = New-RimRasterCanvas -Width $size -Height $size -Supersample 2
    & $draw $canvas
    $path = Join-Path $OutDir $fileName
    Save-RimRasterPng -Canvas $canvas -Path $path
    Write-Host "Exported $fileName (${size}x${size})"
}

# 1. Aperture-wall fracture overlays (256x256, 5 progressive stages)
Export-Asset 'ApertureWall_Crack_01_10.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderCrackStage($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 1) }
Export-Asset 'ApertureWall_Crack_02_30.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderCrackStage($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 2) }
Export-Asset 'ApertureWall_Crack_03_50.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderCrackStage($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 3) }
Export-Asset 'ApertureWall_Crack_04_70.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderCrackStage($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 4) }
Export-Asset 'ApertureWall_Crack_05_90.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderCrackStage($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 5) }

# 2. Aperture-wall shatter burst (256x256, flash + 2 follow-up frames)
Export-Asset 'ApertureWall_Shatter_01_Flash.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderShatterFrame($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 1) }
Export-Asset 'ApertureWall_Shatter_02_Ring.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderShatterFrame($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 2) }
Export-Asset 'ApertureWall_Shatter_03_Dissipate.png' 256 { param($c) [BreakthroughPainter.Engine]::RenderShatterFrame($c.R, $c.G, $c.B, $c.A, $c.W, $c.H, 3) }

# 3. Pawn-side effects (128x128, world scale, no skin cracks)
Export-Asset 'PawnFx_AssaultAura.png' 128 { param($c) [BreakthroughPainter.Engine]::RenderAssaultAura($c.R, $c.G, $c.B, $c.A, $c.W, $c.H) }
Export-Asset 'PawnFx_InstabilityOverlay.png' 128 { param($c) [BreakthroughPainter.Engine]::RenderInstabilityOverlay($c.R, $c.G, $c.B, $c.A, $c.W, $c.H) }
Export-Asset 'PawnFx_BreakthroughBurst.png' 128 { param($c) [BreakthroughPainter.Engine]::RenderBreakthroughBurst($c.R, $c.G, $c.B, $c.A, $c.W, $c.H) }

# Technical verification via Test-ExportPng.ps1
$testPng = Join-Path $repoRoot '.agents\skills\vanilla-art\tools\Test-ExportPng.ps1'
$manifest = Join-Path $OutDir 'export-manifest.csv'
& $testPng -Path $OutDir -MinMargin 1 -CheckCoolFringe -ManifestCsv $manifest
