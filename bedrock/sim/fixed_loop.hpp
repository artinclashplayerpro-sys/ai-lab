#pragma once
// sim/fixed_loop.hpp
// Pillar 3.2: deterministic fixed-timestep Verlet integrator with
// substep clamp, alpha interpolation, floating origin, and CCD guard
// (Pillar 8.1). IEEE-754 strict; no fast-math; ordered chunk iteration.

#include <algorithm>
#include <cmath>
#include <cstdint>
#include <vector>

#include "core/normative_constants.hpp"

namespace bedrock::sim {

struct Body {
    float px, pz;        // current position (camera-relative float space)
    float vx, vz;        // implicit Verlet velocity
    float ax, az;        // acceleration for this tick (forces applied before)
    float radius;
    bool highSpeed;      // CCD flag (Pillar 8.1)
    bool colliding;      // debug/diagnostic output of last tick
};

class SimWorld {
public:
    std::vector<Body> bodies;
    double accumulator = 0.0;

    // Static thin wall for CCD validation: plane x = wallX, normal +x.
    float wallX = 0.0f;
    bool wallEnabled = false;

    uint64_t ccdResolves = 0;

    void applyForces() {
        for (Body& b : bodies) {
            b.ax = 0.0f;             // gravity is -z in-world; keep 2D sim neutral
            b.az = -9.81f;
        }
    }

    // Conservative advancement vs the static wall plane (Pillar 8.1).
    // Tunneling is impossible when |v|*dt exceeds 0.25 * radius only if we
    // sweep; this resolves time-of-impact and reflects velocity.
    void resolveCcd(Body& b, float dt) {
        if (!wallEnabled || b.vx == 0.0f) return;
        const float travel = b.px + b.vx * dt;             // next-tick x
        const bool crossing = (b.px + b.radius - wallX) < 0.0f &&
                              (travel + b.radius - wallX) >= 0.0f;
        if (!crossing) {
            // cheap sub-step heuristic: fast small body near the plane
            const float speedDt = std::fabs(b.vx) * dt;
            if (speedDt <= norm::kCcdRadiusFactor * b.radius) return;
        }
        const float denom = b.vx;
        if (denom == 0.0f) return;
        const float toi = (wallX - b.radius - b.px) / denom;   // time of impact
        if (toi < 0.0f || toi > dt) return;
        // clamp to contact, reflect with restitution 0.5, zero z-velocity sink
        b.px = wallX - b.radius;
        b.vx = -b.vx * 0.5f;
        b.colliding = true;
        ++ccdResolves;
    }

    void integrate(float dt) {
        const float dt2 = dt * dt;
        for (Body& b : bodies) {
            b.colliding = false;
            if (b.highSpeed) resolveCcd(b, dt);
            const float nx = b.px + b.vx * dt + b.ax * dt2;
            const float nz = b.pz + b.vz * dt + b.az * dt2;
            b.vx = (nx - b.px) / dt;    // implicit velocity (Verlet)
            b.vz = (nz - b.pz) / dt;
            b.px = nx;
            b.pz = nz;
        }
    }

    void simulationTick(float dt) {
        applyForces();
        integrate(dt);
    }

    // Main loop segment (Pillar 3.2): accumulate, sub-step with clamp,
    // never spiral. dt clamp at 0.25 s handles OS stalls (Pillar 8.3).
    void advance(double frameDt) {
        accumulator += std::min(frameDt, static_cast<double>(norm::kMaxFrameDelta));
        int steps = 0;
        while (accumulator >= norm::kFixedTickDt && steps < norm::kMaxSubSteps) {
            simulationTick(static_cast<float>(norm::kFixedTickDt));
            accumulator -= norm::kFixedTickDt;
            ++steps;
        }
        if (steps == norm::kMaxSubSteps) accumulator = 0.0; // drop time, not correctness
    }

    float alpha() const {
        return static_cast<float>(accumulator / norm::kFixedTickDt);
    }

    // Pillar 3.1: floating origin. Shift all bodies into camera-relative
    // space; velocities untouched. Batched, once per frame, before render
    // extract.
    void shiftOrigin(float dx, float dz) {
        for (Body& b : bodies) { b.px -= dx; b.pz -= dz; }
        wallX -= dx;
    }

    // Deterministic world-state hash (Pillar 8.3 / test T-02). Bit-exact
    // FNV-1a over IEEE bits of every body - order fixed by index.
    uint64_t hashState() const {
        uint64_t h = 1469598103934665603ULL;
        auto mix = [&](uint32_t v) {
            h ^= v;
            h *= 1099511628211ULL;
        };
        for (const Body& b : bodies) {
            uint32_t w;
            std::memcpy(&w, &b.px, 4); mix(w);
            std::memcpy(&w, &b.pz, 4); mix(w);
            std::memcpy(&w, &b.vx, 4); mix(w);
            std::memcpy(&w, &b.vz, 4); mix(w);
        }
        return h;
    }
};

} // namespace bedrock::sim
