// tools/render_heightmap.cpp
// Demo tool: renders a 4x4-chunk (256x256 m) region to an uncompressed
// 24-bit BMP using the analytic normals for lambert shading.
// This is the "you can SEE it" artifact for Gate 2 (Pillar 4).

#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <fstream>
#include <vector>

#include "worldgen/chunk.hpp"

using namespace bedrock::worldgen;

static void writeBmp(const char* path, int w, int h, const std::vector<uint8_t>& bgr) {
    const int rowSize = (w * 3 + 3) & ~3;
    const uint32_t dataSize = static_cast<uint32_t>(rowSize * h);
    uint8_t hdr[54] = {};
    hdr[0] = 'B'; hdr[1] = 'M';
    const uint32_t fileSize = 54 + dataSize;
    std::memcpy(hdr + 2, &fileSize, 4);
    const uint32_t offset = 54; std::memcpy(hdr + 10, &offset, 4);
    const uint32_t dibSize = 40; std::memcpy(hdr + 14, &dibSize, 4);
    std::memcpy(hdr + 18, &w, 4);
    std::memcpy(hdr + 22, &h, 4);
    const uint16_t planes = 1; std::memcpy(hdr + 26, &planes, 2);
    const uint16_t bpp = 24;   std::memcpy(hdr + 28, &bpp, 2);
    std::memcpy(hdr + 34, &dataSize, 4);
    std::ofstream f(path, std::ios::binary);
    f.write(reinterpret_cast<char*>(hdr), 54);
    std::vector<uint8_t> row(rowSize, 0);
    for (int y = h - 1; y >= 0; --y) {              // BMP is bottom-up
        for (int x = 0; x < w; ++x) {
            const uint32_t idx = (static_cast<uint32_t>(y) * w + x) * 3;
            row[x * 3 + 0] = bgr[idx + 0];
            row[x * 3 + 1] = bgr[idx + 1];
            row[x * 3 + 2] = bgr[idx + 2];
        }
        f.write(reinterpret_cast<char*>(row.data()), rowSize);
    }
}

int main(int argc, char** argv) {
    const char* out = (argc > 1) ? argv[1] : "terrain_demo.bmp";
    const int W = 512, H = 512;                     // 4x4 chunks at 1 m spacing
    const FbmParams p;                              // seed 1337, 6 octaves, warp 24

    ChunkCache cache(16);
    std::vector<uint8_t> bgr(static_cast<size_t>(W * H) * 3);
    const float lightAz = 0.8f, lightEl = 0.9f;     // sun direction
    const float lx = std::cos(lightAz) * std::cos(lightEl);
    const float lz = std::sin(lightAz) * std::cos(lightEl);
    const float ly = std::sin(lightEl);

    for (int y = 0; y < H; ++y) {
        for (int x = 0; x < W; ++x) {
            // cross chunk borders freely - heightfield is chunk-pure
            const Chunk& c = cache.generate(static_cast<float>(x), static_cast<float>(y), p);
            const uint32_t li = static_cast<uint32_t>(x - static_cast<int>(c.originX));
            const uint32_t lj = static_cast<uint32_t>(y - static_cast<int>(c.originZ));
            const uint32_t ci = lj * kChunkRes + li;
            // normal = normalize(-dh/dx, 1, -dh/dz) with analytic derivatives
            const float len = std::sqrt(c.nx[ci] * c.nx[ci] + 1.0f + c.nz[ci] * c.nz[ci]);
            const float ndl = (c.nx[ci] * lx + ly + c.nz[ci] * lz) / len;
            float shade = 0.25f + 0.75f * (ndl < 0.0f ? 0.0f : ndl);
            // height tint: valley green -> rock gray -> peak white
            const float hn = (c.height[ci] + 40.0f) / 80.0f;
            float r = 0.35f * shade + 0.55f * shade * hn;
            float g = 0.45f * shade;
            float b = 0.30f * shade + 0.20f * shade * hn;
            if (hn > 0.75f) { r = g = b = shade; }  // snow caps
            const size_t o = (static_cast<size_t>(y) * W + x) * 3;
            bgr[o + 0] = static_cast<uint8_t>(b * 255.0f);
            bgr[o + 1] = static_cast<uint8_t>(g * 255.0f);
            bgr[o + 2] = static_cast<uint8_t>(r * 255.0f);
        }
    }
    writeBmp(out, W, H, bgr);
    std::printf("wrote %s (%dx%d, 4x4 chunks, seed %u, evictions %llu)\n",
                out, W, H, p.seed,
                static_cast<unsigned long long>(cache.evictions()));
    return 0;
}
