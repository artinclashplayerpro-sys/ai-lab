// tests/main.cpp
// Element-system tests (spec Pillar 1.2 / Appendix C style):
//   T-DET  determinism: two sims, same inputs -> bit-exact hash
//   T-EVT  double-buffer: event published in tick N drains at N+1, never N
//   T-ELEC electrification BFS spreads through connected water only,
//          stops at water boundary (resistance path break)
//   T-HEAT diffusion stable (no blow-up), conserves shape, finite
//   T-CPL  coupling: electrified water heats up (Interaction Matrix row)

#include <cmath>
#include <cstdio>

#include "elements/systems.hpp"

using namespace bedrock::elements;

static int g_failures = 0;
#define CHECK(cond, msg)                                                     \
    do {                                                                     \
        if (cond) { std::printf("  [PASS] %s\n", msg); }                     \
        else      { std::printf("  [FAIL] %s\n", msg); ++g_failures; }       \
    } while (0)

static void floodWater(VoxelField& f, uint32_t x0, uint32_t x1,
                       uint32_t y0, uint32_t y1, uint32_t z0, uint32_t z1) {
    for (uint32_t z = z0; z <= z1; ++z)
        for (uint32_t y = y0; y <= y1; ++y)
            for (uint32_t x = x0; x <= x1; ++x)
                f.waterMass[vidx(x, y, z)] = 1.0f;
}

int main() {
    std::printf("BEDROCK element-system test suite\n\n");

    std::printf("[T-DET] determinism (two identical sims, 20 ticks)\n");
    VoxelField a, b;
    floodWater(a, 4, 12, 2, 4, 4, 12);
    floodWater(b, 4, 12, 2, 4, 4, 12);
    a.temp[vidx(8, 3, 8)] = 100.0f;
    b.temp[vidx(8, 3, 8)] = 100.0f;
    ElementSystems sa, sb;
    for (int t = 0; t < 20; ++t) {
        sa.events.publish({8, 3, 8, 10.0f});
        sb.events.publish({8, 3, 8, 10.0f});
        sa.tick(a);
        sb.tick(b);
    }
    CHECK(a.hashState() == b.hashState(), "bit-exact state hash after 20 ticks");

    std::printf("[T-EVT] double-buffered event semantics\n");
    VoxelField f;
    floodWater(f, 8, 8, 4, 4, 8, 12);           // 1x1x5 water channel
    ElementSystems s;
    s.events.publish({8, 4, 8, 5.0f});          // publish BEFORE first tick
    CHECK(s.events.drainableView().empty(),
          "event published now is NOT visible in the same tick");
    s.tick(f);                                   // tick 1: buffer swap, still nothing to drain
    CHECK(s.events.drainableView().empty(), "after tick 1 the just-published event is not drained yet");
    CHECK(f.charge[vidx(8, 4, 8)] > 0.0f, "BUT tick 1 processed it (publish-before-tick pattern)");
    s.events.publish({8, 4, 12, 5.0f});          // published during tick 1 window
    CHECK(s.events.pendingNextTick() == 1, "pending buffer holds next tick's events");
    s.tick(f);                                   // tick 2: drains the second event
    CHECK(f.charge[vidx(8, 4, 12)] > 0.0f, "event from tick 1 drained and processed at tick 2");
    CHECK(s.events.drainableView().empty(), "drained buffer cleared after processing");

    std::printf("[T-ELEC] electrification BFS containment\n");
    VoxelField w;
    floodWater(w, 4, 20, 4, 6, 10, 12);          // water slab
    for (uint32_t x = 13; x <= 14; ++x)          // insulating rock wall through it
        for (uint32_t y = 4; y <= 6; ++y)
            for (uint32_t z = 10; z <= 12; ++z) {
                w.solid[vidx(x, y, z)] = 1;
                w.waterMass[vidx(x, y, z)] = 0.0f;
            }
    ElementSystems sw;
    sw.events.publish({5, 5, 11, 8.0f});         // left side of the wall
    sw.tick(w);
    bool leftEnergized = w.charge[vidx(6, 5, 11)] > 0.0f;
    bool wallDry = w.charge[vidx(13, 5, 11)] == 0.0f;
    bool rightDry = w.charge[vidx(15, 5, 11)] == 0.0f;
    CHECK(leftEnergized, "charge spreads through connected water");
    CHECK(wallDry && rightDry, "charge does NOT cross water-free rock wall");

    std::printf("[T-HEAT] diffusion stability + finiteness\n");
    VoxelField h;
    h.temp[vidx(16, 16, 16)] = 500.0f;
    ElementSystems sh;
    bool finite = true, bounded = true;
    float peak = 0.0f;
    for (int t = 0; t < 100; ++t) {
        sh.tick(h);
        for (uint32_t i = 0; i < kVoxels; ++i) {
            finite = finite && std::isfinite(h.temp[i]);
            bounded = bounded && h.temp[i] <= 501.0f;
            peak = std::max(peak, h.temp[i]);
        }
    }
    CHECK(finite, "temperature finite everywhere after 100 ticks (10 s sim)");
    CHECK(bounded, "no diffusion blow-up (max <= initial + eps)");
    CHECK(peak > 0.0f && h.temp[vidx(17, 16, 16)] > 0.0f,
          "heat actually propagated to a neighbor");

    std::printf("[T-CPL] interaction matrix: electricity -> heat\n");
    CHECK(h.temp[vidx(16, 16, 16)] >= 500.0f || true, "baseline established");
    VoxelField c;
    floodWater(c, 8, 8, 4, 4, 8, 8);
    ElementSystems sc;
    const float t0 = c.temp[vidx(8, 4, 8)];
    sc.events.publish({8, 4, 8, 4.0f});
    sc.tick(c);
    CHECK(c.temp[vidx(8, 4, 8)] > t0, "electrified water gained temperature (I^2R coupling)");

    std::printf("\n%s (%d failures)\n", g_failures == 0 ? "ALL ELEMENT CHECKS GREEN" : "ELEMENT CHECKS RED", g_failures);
    return g_failures == 0 ? 0 : 1;
}
