#pragma once
// worldgen/noise.hpp
// Pillar 4.1: 2D gradient noise returning (value, d/du, d/dv) in one pass
// - analytic derivatives, no numerical differencing (exact, seam-free).
// Deterministic: hash is pure integer math, no runtime RNG state.

#include <cmath>
#include <cstdint>

namespace bedrock::worldgen {

// Integer hash (xxhash-style mix) -> deterministic per-lattice gradient.
inline uint32_t hash2(uint32_t x, uint32_t y, uint32_t seed) {
    uint32_t h = seed ^ 0x9E3779B9u;
    h ^= x; h *= 0x85EBCA6Bu; h ^= h >> 13;
    h ^= y; h *= 0xC2B2AE35u; h ^= h >> 16;
    return h;
}

inline void gradient(uint32_t h, float& gx, float& gy) {
    // 16 uniform directions from hash bits - good enough for terrain,
    // no trig call (deterministic and fast).
    static const float tab[16][2] = {
        { 1, 0}, {-1, 0}, { 0, 1}, { 0,-1},
        { 0.7071f, 0.7071f}, {-0.7071f, 0.7071f}, {0.7071f,-0.7071f}, {-0.7071f,-0.7071f},
        { 0.9239f, 0.3827f}, {-0.9239f, 0.3827f}, {0.9239f,-0.3827f}, {-0.9239f,-0.3827f},
        { 0.3827f, 0.9239f}, {-0.3827f, 0.9239f}, {0.3827f,-0.9239f}, {-0.3827f,-0.9239f},
    };
    gx = tab[h & 15u][0];
    gy = tab[(h >> 4) & 15u][1];
}

// Quintic fade and its derivative (smoother than cubic, C2-continuous).
inline float fade(float t)  { return t * t * t * (t * (t * 6.0f - 15.0f) + 10.0f); }
inline float dfade(float t) { return 30.0f * t * t * (t - 1.0f) * (t - 1.0f); }

struct NoiseSample { float value; float dx; float dy; };

// Perlin-style gradient noise with analytic partial derivatives:
//   value(u,v) = sum over corners g_ij . d_ij * fade(w_ij)
//   d/du       = sum [ g.x * fade(w) + (g . d) * dfade(w) * du/dx-corner ]
inline NoiseSample noise2(float u, float v, uint32_t seed) {
    const float fu = std::floor(u), fv = std::floor(v);
    const int x0 = static_cast<int>(fu), y0 = static_cast<int>(fv);
    const float tx = u - fu, ty = v - fv;

    const float wx = fade(tx), wy = fade(ty);
    const float dwx = dfade(tx), dwy = dfade(ty);

    float g[2][2][2];
    for (int j = 0; j < 2; ++j)
        for (int i = 0; i < 2; ++i)
            gradient(hash2(static_cast<uint32_t>(x0 + i),
                           static_cast<uint32_t>(y0 + j), seed),
                     g[j][i][0], g[j][i][1]);

    // corner distances
    const float dxr[2] = { tx, tx - 1.0f };
    const float dyr[2] = { ty, ty - 1.0f };

    NoiseSample out{0.0f, 0.0f, 0.0f};
    for (int j = 0; j < 2; ++j) {
        for (int i = 0; i < 2; ++i) {
            const float dotp = g[j][i][0] * dxr[i] + g[j][i][1] * dyr[j];
            const float fx = (i == 0) ? (1.0f - wx) : wx;   // weight in u
            const float fy = (j == 0) ? (1.0f - wy) : wy;   // weight in v
            const float dfx = (i == 0) ? -dwx : dwx;
            const float dfy = (j == 0) ? -dwy : dwy;
            const float w = fx * fy;
            out.value += dotp * w;
            out.dx += g[j][i][0] * w + dotp * dfx * fy;
            out.dy += g[j][i][1] * w + dotp * fx * dfy;
        }
    }
    return out; // value ~ [-0.7, 0.7] for these gradients
}

} // namespace bedrock::worldgen
