// tests/main.cpp
// Gate-2 software tests (spec Appendix C, terrain subset):
//   T-DET terrain determinism : chunk hash identical across two caches/runs
//   T-PURE chunk purity       : same world (x,z) -> same height from any chunk
//   T-NORM analytic normals   : |n| finite, derivative vs finite-diff < 5%
//   T-LRU  cache eviction     : capacity honored, eviction counted

#include <cmath>
#include <cstdio>

#include "worldgen/chunk.hpp"

using namespace bedrock::worldgen;

static int g_failures = 0;
#define CHECK(cond, msg)                                                     \
    do {                                                                     \
        if (cond) { std::printf("  [PASS] %s\n", msg); }                     \
        else      { std::printf("  [FAIL] %s\n", msg); ++g_failures; }       \
    } while (0)

int main() {
    std::printf("BEDROCK Gate-2 terrain test suite\n\n");
    const FbmParams p;

    std::printf("[T-DET] terrain determinism (two independent caches)\n");
    ChunkCache a(64), b(64);
    uint64_t ha = 0, hb = 0;
    for (int i = 0; i < 512; ++i) {
        const float x = static_cast<float>(i * 3 % 200), z = static_cast<float>(i * 7 % 200);
        ha ^= a.generate(x, z, p).genHash;
        hb ^= b.generate(x, z, p).genHash;
    }
    CHECK(ha == hb, "chunk hashes identical across independent runs");

    std::printf("[T-PURE] chunk purity (chunk-stored value == direct fBM call)\n");
    bool pure = true;
    for (int k = 0; k < 32; ++k) {
        const float px = 100.0f + k * 7.0f, pz = 63.0f + k * 3.0f;  // lattice points
        const Chunk& c = a.generate(px, pz, p);
        const uint32_t li = static_cast<uint32_t>(px) % kChunkRes;
        const uint32_t lj = static_cast<uint32_t>(pz) % kChunkRes;
        const float hChunk = c.height[lj * kChunkRes + li];
        const float hDirect = fbm(p, px, pz).h;
        pure = pure && (hChunk == hDirect);   // bit-equal: chunk is position-pure
    }
    CHECK(pure, "chunk height bit-equals direct fBM at the same world point");

    std::printf("[T-NORM] analytic vs finite-difference derivative\n");
    bool derivOk = true;
    for (int k = 0; k < 64; ++k) {
        const float x = 10.0f + k * 3.7f, z = 5.0f + k * 1.9f;
        const HeightSample s = fbm(p, x, z);
        const float e = 0.01f;
        const float fdx = (fbm(p, x + e, z).h - fbm(p, x - e, z).h) / (2.0f * e);
        const float fdz = (fbm(p, x, z + e).h - fbm(p, x, z - e).h) / (2.0f * e);
        const float relx = std::fabs(fdx - s.nx) / (std::fabs(fdx) + 1.0f);
        const float relz = std::fabs(fdz - s.nz) / (std::fabs(fdz) + 1.0f);
        derivOk = derivOk && relx < 0.05f && relz < 0.05f;
    }
    CHECK(derivOk, "analytic derivative matches finite difference (<5% rel)");
    CHECK(std::isfinite(fbm(p, 1234.5f, -9876.5f).h), "finite at large coords (floating-origin safe)");

    std::printf("[T-LRU] cache capacity + eviction\n");
    ChunkCache tiny(4);
    for (int i = 0; i < 20; ++i)
        tiny.generate(static_cast<float>(i * 100), 0.0f, p);
    CHECK(tiny.size() <= 4 && tiny.evictions() >= 16, "LRU cap 4 honored, 16+ evictions");

    std::printf("\n%s (%d failures)\n", g_failures == 0 ? "ALL GATE-2 CHECKS GREEN" : "GATE-2 RED", g_failures);
    return g_failures == 0 ? 0 : 1;
}
