#pragma once
// worldgen/fbm.hpp
// Pillar 4.1:
//   h(x,z) = sum_{i=0}^{N-1} A_i * Noise(f_i * x, f_i * z)
//   A_i    = A0 * gain^i,   f_i = f0 * lacunarity^i,   N = 6
// with ANALYTIC derivative for normals:
//   dh/dx = sum A_i f_i dNoise/du,  dh/dz = sum A_i f_i dNoise/dv
//   normal = normalize(-dh/dx, 1, -dh/dz)
// Deterministic, chunk-pure: output depends only on (x, z, seed).

#include <cmath>
#include <cstdint>

#include "noise.hpp"

namespace bedrock::worldgen {

struct FbmParams {
    uint32_t seed       = 1337;
    int      octaves    = 6;
    float    baseFreq   = 1.0f / 256.0f;   // f0: feature size ~256 m
    float    lacunarity = 2.0f;
    float    gain       = 0.5f;
    float    amplitude  = 48.0f;           // A0 in meters
    float    warp       = 24.0f;           // domain-warp strength (Pillar 4.1)
};

struct HeightSample { float h; float nx; float nz; };  // normal = normalize(-nx, 1, -nz)

inline HeightSample fbm(const FbmParams& p, float x, float z) {
    // Domain warp with FULL chain rule (Jacobian):
    //   px = x + Wx(x,z),  pz = z + Wz(x,z)
    //   dh/dx = fpx*(1 + dWx/dx) + fpz*(dWz/dx)
    //   dh/dz = fpx*(dWx/dz)     + fpz*(1 + dWz/dz)
    float px = x, pz = z;
    float wxx = 0.0f, wxz = 0.0f, wzx = 0.0f, wzz = 0.0f;
    if (p.warp > 0.0f) {
        const FbmParams wp{};
        float a = 1.0f, f = wp.baseFreq * 2.0f;
        for (int i = 0; i < 3; ++i) {
            const NoiseSample sx = noise2(x * f, z * f, p.seed ^ 0x5F356495u);
            const NoiseSample sz = noise2(x * f + 31.416f, z * f - 27.183f, p.seed ^ 0x2C1B3C6Du);
            px += sx.value * a * p.warp;
            pz += sz.value * a * p.warp;
            wxx += sx.dx * a * f * p.warp; wxz += sx.dy * a * f * p.warp;
            wzx += sz.dx * a * f * p.warp; wzz += sz.dy * a * f * p.warp;
            a *= wp.gain; f *= wp.lacunarity;
        }
    }

    float h = 0.0f, fpx = 0.0f, fpz = 0.0f;
    float amp = p.amplitude, freq = p.baseFreq;
    for (int i = 0; i < p.octaves; ++i) {
        const NoiseSample s = noise2(px * freq, pz * freq, p.seed + static_cast<uint32_t>(i) * 0x9E37u);
        h   += s.value * amp;
        fpx += s.dx * amp * freq;
        fpz += s.dy * amp * freq;
        amp *= p.gain;
        freq *= p.lacunarity;
    }
    return HeightSample{h,
                        fpx * (1.0f + wxx) + fpz * wzx,
                        fpx * wxz + fpz * (1.0f + wzz)};
}

} // namespace bedrock::worldgen
