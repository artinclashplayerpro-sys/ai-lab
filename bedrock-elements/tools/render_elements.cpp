// tools/render_elements.cpp
// Demo: slice render (z = mid plane) of the element grid after a scripted
// scenario: water channel + heat source + electrification event.
// Blue = water, red = heat, yellow = charge. Output: elements_demo.bmp

#include <cmath>
#include <cstdint>
#include <cstring>
#include <fstream>
#include <vector>

#include "elements/systems.hpp"

using namespace bedrock::elements;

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
    for (int y = h - 1; y >= 0; --y) {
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
    const char* out = (argc > 1) ? argv[1] : "elements_demo.bmp";
    VoxelField f;
    // water pool in the middle band of the slice plane (z = 16)
    for (uint32_t x = 4; x <= 27; ++x)
        for (uint32_t y = 4; y <= 9; ++y)
            f.waterMass[vidx(x, y, 16)] = 1.0f;
    // insulating rock pillar splitting the pool
    for (uint32_t y = 4; y <= 12; ++y)
        for (uint32_t x = 14; x <= 15; ++x) {
            f.solid[vidx(x, y, 16)] = 1;
            f.waterMass[vidx(x, y, 16)] = 0.0f;
        }
    // hot rock pocket on the right
    f.temp[vidx(24, 5, 16)] = 300.0f;
    f.temp[vidx(25, 5, 16)] = 300.0f;

    ElementSystems sys;
    sys.events.publish({8, 5, 16, 12.0f});       // voltage source, left pool
    for (int t = 0; t < 12; ++t) sys.tick(f);    // 1.2 s simulated

    const uint32_t Z = 16;
    const int S = 8;                              // upscale for visibility
    const int W = kGridW * S, H = kGridH * S;
    std::vector<uint8_t> bgr(static_cast<size_t>(W * H) * 3, 30);
    for (uint32_t y = 0; y < kGridH; ++y) {
        for (uint32_t x = 0; x < kGridW; ++x) {
            const uint32_t i = vidx(x, y, Z);
            float r = 0.12f, g = 0.12f, b = 0.14f;                 // background
            if (f.solid[i]) { r = 0.30f; g = 0.28f; b = 0.26f; }   // rock
            if (f.waterMass[i] > VoxelField::kWaterMin) { r = 0.05f; g = 0.20f; b = 0.70f; }
            const float th = std::min(f.temp[i] / 100.0f, 1.0f);   // heat glow
            r = std::min(1.0f, r + th); g *= (1.0f - 0.5f * th);
            const float ch = std::min(f.charge[i] / 6.0f, 1.0f);   // charge
            if (ch > 0.0f) { r = std::min(1.0f, r + ch); g = std::min(1.0f, g + ch * 0.9f); }
            for (int dy = 0; dy < S; ++dy)
                for (int dx = 0; dx < S; ++dx) {
                    const size_t o = (static_cast<size_t>((kGridH - 1 - y) * S + dy) * W + x * S + dx) * 3;
                    bgr[o + 0] = static_cast<uint8_t>(b * 255.0f);
                    bgr[o + 1] = static_cast<uint8_t>(g * 255.0f);
                    bgr[o + 2] = static_cast<uint8_t>(r * 255.0f);
                }
        }
    }
    writeBmp(out, W, H, bgr);
    std::printf("wrote %s (%dx%d slice, z=%u; %llu voxels energized cumulative)\n",
                out, W, H, Z,
                static_cast<unsigned long long>(sys.electrifiedVoxelCount));
    return 0;
}
