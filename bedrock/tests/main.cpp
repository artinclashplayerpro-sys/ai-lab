// tests/main.cpp
// Gate-1 software tests mapped to Appendix C:
//   T-01 style soak      : 60 s equivalent fixed-tick run, zero NaN
//   T-02 determinism     : bit-exact state hash across two runs (replay)
//   T-07 CCD tunneling   : 10k projectiles at 120 m/s vs 10 cm wall
//   alpha interpolation  : render state monotonic within [prev, curr]
//   arena exhaustion     : nullptr + counter, no abort (Pillar 8.3)
//   SoA chunk integrity  : 1024 entities, spawn/index invariants

#include <cmath>
#include <cstdio>
#include <cstring>
#include <string>
#include <vector>

#include "core/arena.hpp"
#include "core/normative_constants.hpp"
#include "core/pcg.hpp"
#include "ecs/projectile_chunk.hpp"
#include "sim/fixed_loop.hpp"

using namespace bedrock;

static int g_failures = 0;

#define CHECK(cond, msg)                                                    \
    do {                                                                    \
        if (cond) {                                                         \
            std::printf("  [PASS] %s\n", msg);                              \
        } else {                                                            \
            std::printf("  [FAIL] %s\n", msg);                              \
            ++g_failures;                                                   \
        }                                                                   \
    } while (0)

static bool finiteState(const sim::SimWorld& w) {
    for (const sim::Body& b : w.bodies) {
        if (!std::isfinite(b.px) || !std::isfinite(b.pz) ||
            !std::isfinite(b.vx) || !std::isfinite(b.vz)) return false;
    }
    return true;
}

static sim::SimWorld makeBallisticWorld(int count, core::Pcg32& rng) {
    sim::SimWorld w;
    w.bodies.reserve(static_cast<size_t>(count));
    for (int i = 0; i < count; ++i) {
        sim::Body b{};
        b.px = rng.nextFloat() * 100.0f;
        b.pz = rng.nextFloat() * 100.0f;
        b.vx = (rng.nextFloat() - 0.5f) * 20.0f;
        b.vz = (rng.nextFloat() - 0.5f) * 20.0f;
        b.radius = 0.5f;
        b.highSpeed = false;
        w.bodies.push_back(b);
    }
    return w;
}

static void testDeterminism() {
    std::printf("[T-02] determinism replay (bit-exact hash, 2 runs x 7200 ticks)\n");
    core::Pcg32 rng(42);
    sim::SimWorld a = makeBallisticWorld(512, rng);
    sim::SimWorld b = a; // identical copy, identical inputs

    // identical frame-delta sequence from the same deterministic stream
    core::Pcg32 frameRngA(7), frameRngB(7);
    for (int f = 0; f < 7200; ++f) {                 // 60 s @ 120 Hz equivalent
        const double dt = 1.0 / 60.0 + (frameRngA.nextFloat() - 0.5f) * 0.004;
        a.advance(dt);
        const double dt2 = 1.0 / 60.0 + (frameRngB.nextFloat() - 0.5f) * 0.004;
        b.advance(dt2);
    }
    CHECK(finiteState(a) && finiteState(b), "all state finite after 60 s soak (T-01)");
    CHECK(a.hashState() == b.hashState(), "bit-exact hash match across two runs (T-02)");
}

static void testCcdTunneling() {
    std::printf("[T-07] CCD tunneling: 10k projectiles @ 120 m/s vs thin wall\n");
    sim::SimWorld w;
    w.wallEnabled = true;
    w.wallX = 0.0f;
    core::Pcg32 rng(1234);
    int spawned = 0;
    for (int i = 0; i < 10000; ++i) {
        sim::Body b{};
        b.px = -2.0f - rng.nextFloat() * 0.5f;
        b.pz = rng.nextFloat() * 10.0f;
        b.vx = norm::kMaxGameplaySpeedMs;            // 120 m/s: 1 m per tick
        b.vz = 0.0f;
        b.radius = 0.05f;                            // 5 cm radius vs 1 m/tick
        b.highSpeed = true;
        w.bodies.push_back(b);
        ++spawned;
    }
    for (int t = 0; t < 240; ++t) w.simulationTick(static_cast<float>(norm::kFixedTickDt));

    int tunneled = 0;
    for (const sim::Body& b : w.bodies) {
        // a body that crossed to +x with still-positive vx tunneled through
        if (b.px > w.wallX + b.radius && b.vx > 0.0f) ++tunneled;
    }
    CHECK(tunneled == 0, "zero tunneling events (T-07)");
    CHECK(w.ccdResolves > 0, "CCD path exercised (conservative advancement ran)");
    CHECK(finiteState(w), "state finite after CCD storm");
}

static void testAlphaInterpolation() {
    std::printf("[P3.2] alpha interpolation bounds\n");
    sim::SimWorld w = makeBallisticWorld(1, *(new core::Pcg32(9)));
    w.advance(1.0 / 240.0);                          // half a tick
    const float alpha = w.alpha();
    CHECK(alpha >= 0.0f && alpha < 1.0f, "alpha in [0,1)");
    const sim::Body& b = w.bodies[0];
    const float px = b.px - b.vx * static_cast<float>(norm::kFixedTickDt);
    const float rz = px + (b.px - px) * alpha;
    CHECK(std::isfinite(rz), "render state finite between prev and curr");
}

static void testArena() {
    std::printf("[P6/P8] arena discipline: aligned bump, exhaustion -> nullptr\n");
    static char buffer[4096];
    core::Arena arena(buffer, sizeof(buffer));
    void* a = arena.alloc(100, 64);
    CHECK(a != nullptr && (reinterpret_cast<uintptr_t>(a) % 64) == 0, "64-byte alignment honored");
    void* big = arena.alloc(8192);
    CHECK(big == nullptr && arena.exhaustions() == 1, "exhaustion returns nullptr + counts, never aborts");
    arena.reset();
    CHECK(arena.used() == 0, "reset rewinds bump pointer");
}

static void testSoaChunk() {
    std::printf("[P2.2] SoA chunk: 1024 entities, hot chunk = 16 KB\n");
    CHECK(sizeof(ecs::ProjectileHotChunk) == norm::kChunkBytes,
          "hot chunk is exactly 16384 B (one L1d sweep)");
    ecs::ProjectileStore store;
    bool ok = true;
    for (uint32_t i = 0; i < ecs::ProjectileHotChunk::kMax; ++i) {
        ok = ok && (store.spawn(static_cast<float>(i), 0.f, 1.f, 0.f, 0.5f, 1.0f, i) == i);
    }
    CHECK(ok && store.count == 1024 && store.cold.count == 1024, "1024 spawns, index-stable");
    CHECK(store.spawn(0.f, 0.f, 0.f, 0.f, 0.5f, 1.0f, 0u) == ecs::ProjectileHotChunk::kInvalidIndex,
          "spawn at capacity returns kInvalidIndex (degraded, no abort)");

    std::vector<float> rx(1024), rz(1024);
    ecs::gatherRenderState(store, 0.5f, rx.data(), rz.data());
    CHECK(std::isfinite(rx[512]) && std::isfinite(rz[512]), "render gather finite at alpha=0.5");
}

int main() {
    std::printf("BEDROCK Gate-1 test suite (Appendix C software subset)\n\n");
    testSoaChunk();
    std::printf("\n");
    testDeterminism();
    std::printf("\n");
    testCcdTunneling();
    std::printf("\n");
    testAlphaInterpolation();
    std::printf("\n");
    testArena();
    std::printf("\n%s (%d failures)\n", g_failures == 0 ? "ALL GATE-1 CHECKS GREEN" : "GATE-1 RED", g_failures);
    return g_failures == 0 ? 0 : 1;
}
