#pragma once
// core/normative_constants.hpp
// Single Source of Truth (BEDROCK spec, Appendix K).
// Changes only via ADR.

#include <cstddef>
#include <cstdint>

namespace bedrock::norm {

inline constexpr double   kFixedTickHz        = 120.0;       // Pillar 3.2
inline constexpr double   kFixedTickDt        = 1.0 / kFixedTickHz;
inline constexpr int      kMaxSubSteps        = 8;           // Pillar 3.2
inline constexpr int      kFrameBudgetUs      = 16'670;      // Pillar 7.1
inline constexpr double   kSimSliceBudgetMs   = 6.5;         // Pillar 7.1
inline constexpr double   kP99LimitMs         = 16.0;        // Pillar 7.1
inline constexpr double   kFrameSigmaMaxMs    = 1.2;         // Pillar 7.1
inline constexpr uint32_t kChunkSizeM         = 64;          // Pillar 4.2
inline constexpr uint32_t kChunkHotLRU        = 512;         // Pillar 4.2
inline constexpr int      kElementHz          = 10;          // Pillar 1.2
inline constexpr size_t   kChunkBytes         = 16'384;      // Pillar 2.2
inline constexpr uint32_t kMaxDrawCalls       = 150;         // Pillar 5.3
inline constexpr size_t   kGpuFlushPerFrame   = 2'097'152;   // 2 MB, Pillar 6.2
inline constexpr size_t   kPsoCacheBytes      = 40'000'000;  // Pillar 8.2
inline constexpr float    kMaxGameplaySpeedMs = 120.0f;      // Pillar 8.1
inline constexpr double   kMemoryAlarmGB      = 12.0;        // Test T-05

inline constexpr uint32_t kEntitiesPerChunk   = 1024;        // 16 KB hot SoA
inline constexpr float    kMaxFrameDelta      = 0.25f;       // Pillar 3.2 clamp
inline constexpr float    kCcdRadiusFactor    = 0.25f;       // Pillar 8.1: |v|*dt > 0.25 * r

} // namespace bedrock::norm
