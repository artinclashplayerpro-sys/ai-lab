#pragma once
// ecs/projectile_chunk.hpp
// Pillar 2.2: hot SoA inside a 16 KB chunk, cold fields in a sibling
// chunk sharing the same index space. Fixed-tick integrator streams
// posXZ/velXZ linearly; rendering gathers only pos+radius (12 B/entity).

#include <cmath>
#include <cstdint>
#include <cstring>

#include "core/normative_constants.hpp"

namespace bedrock::ecs {

// Hot payload only - metadata (count) lives outside so the integrator
// streams exactly 16384 B per chunk (one L1d sweep).
struct alignas(64) ProjectileHotChunk {
    static constexpr uint32_t kMax = norm::kEntitiesPerChunk;

    // HOT - touched every fixed tick (auto-vectorizable SoA)
    float posXZ[kMax][2];   // 8192 B
    float velXZ[kMax][2];   // 8192 B  -> 16384 B total = one L1d sweep

    static constexpr uint32_t kInvalidIndex = 0xFFFFFFFFu;
};
static_assert(sizeof(ProjectileHotChunk) == norm::kChunkBytes,
              "hot chunk must be exactly 16 KB (Pillar 2.2)");

struct ProjectileColdChunk {
    static constexpr uint32_t kMax = norm::kEntitiesPerChunk;

    // COLD - sibling chunk, same index space; render gather = 12 B/entity
    float radius[kMax];
    float materialId[kMax];
    uint32_t ownerId[kMax];

    uint32_t count = 0;

    void registerEntity(uint32_t i, float r, float mat, uint32_t owner) {
        radius[i] = r; materialId[i] = mat; ownerId[i] = owner;
        count = i + 1;
    }
};


// Archetype storage: header (metadata) + hot payload + cold sibling.
struct ProjectileStore {
    ProjectileHotChunk hot{};
    ProjectileColdChunk cold;

    uint32_t count = 0;

    bool full() const { return count == ProjectileHotChunk::kMax; }

    uint32_t spawn(float px, float pz, float vx, float vz,
                   float radius, float materialId, uint32_t ownerId) {
        if (full()) return ProjectileHotChunk::kInvalidIndex;
        const uint32_t i = count;
        hot.posXZ[i][0] = px; hot.posXZ[i][1] = pz;
        hot.velXZ[i][0] = vx; hot.velXZ[i][1] = vz;
        cold.registerEntity(i, radius, materialId, ownerId);
        ++count;
        return i;
    }
};

// Render gather view: prev/curr positions + alpha -> interpolated render
// state (Pillar 3.2 alpha interpolation). nlerp of rotations omitted here;
// projectiles are orientation-free.
inline void gatherRenderState(const ProjectileStore& store, float alpha,
                              float* outX, float* outZ) {
    const ProjectileHotChunk& hot = store.hot;
    for (uint32_t i = 0; i < store.count; ++i) {
        // prev position is recovered from curr pos and implicit velocity:
        // prev = curr - vel * dt (verlet carries velocity explicitly here)
        const float px = hot.posXZ[i][0] - hot.velXZ[i][0] * norm::kFixedTickDt;
        const float pz = hot.posXZ[i][1] - hot.velXZ[i][1] * norm::kFixedTickDt;
        outX[i] = px + (hot.posXZ[i][0] - px) * alpha;
        outZ[i] = pz + (hot.posXZ[i][1] - pz) * alpha;
    }
}

} // namespace bedrock::ecs
