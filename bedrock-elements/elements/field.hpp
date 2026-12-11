#pragma once
// elements/field.hpp
// Pillar 1.2 / Pillar 6: element systems run on a COARSE VOXEL GRID at
// 10 Hz, not per-body. 32^3 voxels of 0.5 m = 16 m domain, ~1 MB SoA.
// All buffers SoA; temperature is double-buffered (Jacobi diffusion).

#include <array>
#include <cstdint>
#include <cstring>
#include <vector>

namespace bedrock::elements {

inline constexpr uint32_t kGridW = 32;
inline constexpr uint32_t kGridH = 32;
inline constexpr uint32_t kGridD = 32;
inline constexpr uint32_t kVoxels = kGridW * kGridH * kGridD;
inline constexpr float kVoxelSize = 0.5f;        // meters (Pillar 1.2)
inline constexpr float kElementHz = 10.0f;       // normative (Appendix K)
inline constexpr float kElementDt = 1.0f / kElementHz;

inline uint32_t vidx(uint32_t x, uint32_t y, uint32_t z) {
    return x + y * kGridW + z * kGridW * kGridH;
}

struct VoxelField {
    // SoA state
    std::vector<float> temp;        // Kelvin-scale delta (Celsius offset fine)
    std::vector<float> tempNext;    // diffusion write target (double buffer)
    std::vector<float> waterMass;   // kg per voxel; > kWaterMin = fluid
    std::vector<float> charge;      // electrification intensity (decays)
    std::vector<uint8_t> solid;     // 1 = terrain/rock (blocks flow + diffuses slower)

    static constexpr float kWaterMin = 0.001f;

    VoxelField() {
        temp.assign(kVoxels, 0.0f);
        tempNext.assign(kVoxels, 0.0f);
        waterMass.assign(kVoxels, 0.0f);
        charge.assign(kVoxels, 0.0f);
        solid.assign(kVoxels, 0);
    }

    void swapTemp() { temp.swap(tempNext); }

    // Bit-exact deterministic state hash (Pillar 8.3 / T-02 pattern).
    uint64_t hashState() const {
        uint64_t h = 1469598103934665603ULL;
        auto mix = [&](const void* p, size_t bytes) {
            const uint8_t* b = static_cast<const uint8_t*>(p);
            for (size_t i = 0; i < bytes; ++i) {
                h ^= b[i];
                h *= 1099511628211ULL;
            }
        };
        mix(temp.data(), temp.size() * 4);
        mix(waterMass.data(), waterMass.size() * 4);
        mix(charge.data(), charge.size() * 4);
        return h;
    }
};

} // namespace bedrock::elements
