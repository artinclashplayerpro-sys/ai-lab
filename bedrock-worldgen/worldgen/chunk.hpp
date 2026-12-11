#pragma once
// worldgen/chunk.hpp
// Pillar 4.2: chunk = 64x64 m heightfield. Pipeline:
//   request -> LRU hit? promote : generate (fBM + analytic normals)
// Spatial hash: id = hash(floor(x/64), floor(z/64)); eviction by distance.

#include <array>
#include <cmath>
#include <cstdint>
#include <list>
#include <memory>
#include <unordered_map>

#include "fbm.hpp"

namespace bedrock::worldgen {

inline constexpr uint32_t kChunkRes    = 64;   // 64x64 height samples
inline constexpr float    kChunkSizeM  = 64.0f;
inline constexpr uint32_t kChunkHotLRU = 512; // normative cap (Appendix K)

inline uint64_t chunkId(float worldX, float worldZ) {
    const int64_t cx = static_cast<int64_t>(std::floor(worldX / kChunkSizeM));
    const int64_t cz = static_cast<int64_t>(std::floor(worldZ / kChunkSizeM));
    uint64_t h = 0x9E3779B97F4A7C15ULL;
    h ^= static_cast<uint64_t>(cx) + 0x9E3779B9u + (h << 6) + (h >> 2);
    h ^= static_cast<uint64_t>(cz) + 0x85EBCA6Bu + (h << 6) + (h >> 2);
    return h;
}

struct Chunk {
    uint64_t id = 0;
    float originX = 0.0f, originZ = 0.0f;
    std::array<float, kChunkRes * kChunkRes> height{};
    std::array<float, kChunkRes * kChunkRes> nx{};   // -dh/dx (unnormalized)
    std::array<float, kChunkRes * kChunkRes> nz{};   // -dh/dz
    uint64_t genHash = 0;                            // determinism check
};

class ChunkCache {
public:
    explicit ChunkCache(uint32_t capacity = kChunkHotLRU) : capacity_(capacity) {}

    // Returns nullptr if not resident; caller then calls generate().
    Chunk* find(uint64_t id) {
        auto it = map_.find(id);
        if (it == map_.end()) return nullptr;
        lru_.splice(lru_.begin(), lru_, it->second);   // promote (MRU front)
        return it->second->second.get();
    }

    Chunk& generate(float worldX, float worldZ, const FbmParams& p) {
        const uint64_t id = chunkId(worldX, worldZ);
        if (Chunk* hit = find(id)) return *hit;
        auto c = std::make_unique<Chunk>();
        c->id = id;
        c->originX = std::floor(worldX / kChunkSizeM) * kChunkSizeM;
        c->originZ = std::floor(worldZ / kChunkSizeM) * kChunkSizeM;
        for (uint32_t j = 0; j < kChunkRes; ++j) {
            for (uint32_t i = 0; i < kChunkRes; ++i) {
                const float x = c->originX + static_cast<float>(i);   // 1 m spacing
                const float z = c->originZ + static_cast<float>(j);
                const HeightSample s = fbm(p, x, z);
                const uint32_t idx = j * kChunkRes + i;
                c->height[idx] = s.h;
                c->nx[idx] = -s.nx;
                c->nz[idx] = -s.nz;
                // ordered mix - deterministic across runs/machines
                c->genHash = c->genHash * 1099511628211ULL
                           ^ (static_cast<uint64_t>(*reinterpret_cast<const uint32_t*>(&s.h)));
            }
        }
        insert(id, std::move(c));
        return *map_[id]->second;
    }

    size_t size() const { return lru_.size(); }
    uint64_t evictions() const { return evictions_; }

private:
    using Entry = std::pair<uint64_t, std::unique_ptr<Chunk>>;
    void insert(uint64_t id, std::unique_ptr<Chunk> c) {
        lru_.emplace_front(id, std::move(c));
        map_[id] = lru_.begin();
        if (lru_.size() > capacity_) {
            map_.erase(lru_.back().first);
            lru_.pop_back();
            ++evictions_;
        }
    }
    std::list<Entry> lru_;
    std::unordered_map<uint64_t, typename std::list<Entry>::iterator> map_;
    uint32_t capacity_;
    uint64_t evictions_ = 0;
};

} // namespace bedrock::worldgen
