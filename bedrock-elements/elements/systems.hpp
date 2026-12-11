#pragma once
// elements/systems.hpp
// Pillar 1.2 Interaction Matrix, element side (10 Hz tick order):
//   1. beginTick (event buffer swap)
//   2. ELECTRIFICATION: BFS over connected water from last tick's
//      Electrified events; resistance decay caps the path (charge *=
//      kHopDecay per hop until < kMinCharge).
//   3. COUPLING: electrified water -> resistive heating (P = I^2R proxy:
//      dT += charge * kChargeHeat)
//   4. HEAT DIFFUSION: explicit Jacobi; stability: alpha*dt/dx^2 <= 1/6
//   5. WATER SETTLE: cellular flow down, then sideways split (ordered,
//      deterministic iteration)
//   6. charge decay (visual persistence, fades in ~2 s)
// All iteration in fixed index order - bit-exact determinism.

#include <algorithm>
#include <cmath>
#include <cstdint>
#include <vector>

#include "events.hpp"
#include "field.hpp"

namespace bedrock::elements {

struct ElementParams {
    float diffusivity   = 0.08f;   // alpha; alpha*dt/dx^2 = 0.032 <= 1/6 stable
    float hopDecay      = 0.70f;   // resistance per water voxel (charge multiplier)
    float minCharge     = 0.01f;   // below this the path "breaks"
    float chargeDecay   = 0.90f;   // per-tick fade of existing charge
    float chargeHeat    = 0.50f;   // degC per unit charge per tick (I^2R proxy)
    float flowDown      = 0.9f;    // fraction of surplus mass moving down
    float flowSide      = 0.25f;   // fraction split to each wet side neighbor
    float maxTemp       = 1000.0f; // sanity clamp (Pillar 8.3 NaN/degenerate guard)
};

class ElementSystems {
public:
    DoubleBufferedEventQueue<ElectrifiedEvent> events;
    uint64_t electrifiedVoxelCount = 0;   // cumulative metric (Pillar 7)

    explicit ElementSystems(const ElementParams& p = {}) : p_(p) {
        frontier_.reserve(4096);
    }

    void tick(VoxelField& f) {
        events.beginTick();                              // 1. buffer swap
        processElectrification(f);                       // 2. BFS from last tick
        applyChargeHeat(f);                              // 3. element coupling
        diffuseHeat(f);                                  // 4. heat
        settleWater(f);                                  // 5. water
        decayCharge(f);                                  // 6. fade
        events.clearDrained();                           // drain after processing
    }

private:
    ElementParams p_;
    std::vector<std::pair<uint32_t, float>> frontier_;   // (voxel, charge)

    void processElectrification(VoxelField& f) {
        for (const ElectrifiedEvent& e : events.drainableView()) {
            const uint32_t s = vidx(e.x, e.y, e.z);
            if (f.waterMass[s] < VoxelField::kWaterMin) continue;
            frontier_.clear();
            frontier_.push_back({s, e.voltage});
            f.charge[s] += e.voltage;
            ++electrifiedVoxelCount;
            // BFS in insertion order (index-vector queue) - deterministic
            for (size_t qi = 0; qi < frontier_.size(); ++qi) {
                const auto [v, c] = frontier_[qi];
                const float next = c * p_.hopDecay;
                if (next < p_.minCharge) continue;       // resistance path break
                const uint32_t x = v % kGridW;
                const uint32_t y = (v / kGridW) % kGridH;
                const uint32_t z = v / (kGridW * kGridH);
                for (uint32_t d = 0; d < 6; ++d) {       // fixed neighbor order
                    static const int32_t off[6][3] = {
                        {1,0,0},{-1,0,0},{0,1,0},{0,-1,0},{0,0,1},{0,0,-1}};
                    const int32_t nx = static_cast<int32_t>(x) + off[d][0];
                    const int32_t ny = static_cast<int32_t>(y) + off[d][1];
                    const int32_t nz = static_cast<int32_t>(z) + off[d][2];
                    if (nx < 0 || ny < 0 || nz < 0 ||
                        nx >= static_cast<int32_t>(kGridW) ||
                        ny >= static_cast<int32_t>(kGridH) ||
                        nz >= static_cast<int32_t>(kGridD)) continue;
                    const uint32_t n = vidx(static_cast<uint32_t>(nx),
                                            static_cast<uint32_t>(ny),
                                            static_cast<uint32_t>(nz));
                    if (f.waterMass[n] < VoxelField::kWaterMin) continue;
                    if (f.charge[n] >= p_.minCharge && f.charge[n] >= next) continue;
                    f.charge[n] += next;
                    ++electrifiedVoxelCount;
                    frontier_.push_back({n, next});
                }
            }
        }
    }

    void applyChargeHeat(VoxelField& f) {
        for (uint32_t i = 0; i < kVoxels; ++i)
            if (f.charge[i] > 0.0f)
                f.temp[i] = std::min(f.temp[i] + f.charge[i] * p_.chargeHeat, p_.maxTemp);
    }

    void diffuseHeat(VoxelField& f) {
        const float coeff = p_.diffusivity * kElementDt / (kVoxelSize * kVoxelSize);
        for (uint32_t z = 0; z < kGridD; ++z) {
            for (uint32_t y = 0; y < kGridH; ++y) {
                for (uint32_t x = 0; x < kGridW; ++x) {
                    const uint32_t i = vidx(x, y, z);
                    float lap = 0.0f;
                    float t = f.temp[i];
                    if (x > 0)            lap += f.temp[i - 1] - t;
                    if (x < kGridW - 1)   lap += f.temp[i + 1] - t;
                    if (y > 0)            lap += f.temp[i - kGridW] - t;
                    if (y < kGridH - 1)   lap += f.temp[i + kGridW] - t;
                    if (z > 0)            lap += f.temp[i - kGridW * kGridH] - t;
                    if (z < kGridD - 1)   lap += f.temp[i + kGridW * kGridH] - t;
                    f.tempNext[i] = t + coeff * lap;
                }
            }
        }
        f.swapTemp();
    }

    void settleWater(VoxelField& f) {
        // down first, then sideways - fixed order, in-place with ordered scan
        for (uint32_t z = 0; z < kGridD; ++z) {
            for (uint32_t y = kGridH; y-- > 0;) {        // bottom-up flow
                for (uint32_t x = 0; x < kGridW; ++x) {
                    const uint32_t i = vidx(x, y, z);
                    const float m = f.waterMass[i];
                    if (m <= VoxelField::kWaterMin) continue;
                    if (y > 0) {
                        const uint32_t below = vidx(x, y - 1, z);
                        if (!f.solid[below] && f.waterMass[below] < 1.0f) {
                            const float move = std::min(m * p_.flowDown, 1.0f - f.waterMass[below]);
                            f.waterMass[i] -= move;
                            f.waterMass[below] += move;
                        }
                    }
                    if (y == 0 || f.waterMass[vidx(x, y - 1, z)] >= 0.99f) {
                        // settled: split sideways to drier neighbors
                        const uint32_t side[4] = {
                            (x > 0) ? vidx(x - 1, y, z) : i,
                            (x < kGridW - 1) ? vidx(x + 1, y, z) : i,
                            (z > 0) ? vidx(x, y, z - 1) : i,
                            (z < kGridD - 1) ? vidx(x, y, z + 1) : i };
                        for (uint32_t s = 0; s < 4; ++s) {
                            if (side[s] == i || f.solid[side[s]]) continue;
                            if (f.waterMass[side[s]] < f.waterMass[i] - 0.01f) {
                                const float move = (f.waterMass[i] - f.waterMass[side[s]]) * p_.flowSide;
                                f.waterMass[i] -= move;
                                f.waterMass[side[s]] += move;
                            }
                        }
                    }
                }
            }
        }
    }

    void decayCharge(VoxelField& f) {
        for (uint32_t i = 0; i < kVoxels; ++i)
            if (f.charge[i] > 0.0f) {
                f.charge[i] *= p_.chargeDecay;
                if (f.charge[i] < p_.minCharge) f.charge[i] = 0.0f;
            }
    }
};

} // namespace bedrock::elements
