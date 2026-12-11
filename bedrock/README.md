# BEDROCK — Gate-1 Core (Month 1 of the Master Technical Spec v1.2)

Systemic 3D open-world engine. Target: i5-13420H, 16 GB shared memory,
60 FPS hard budget. This repository implements **Gate 1 (Month 1)** of the
Vertical Slice roadmap (spec Pillar 8.4): the deterministic core.

## What is implemented

| Spec item | File |
|---|---|
| Normative constants, single source of truth (Appendix K) | `core/normative_constants.hpp` |
| Deterministic seeded PCG stream, checkpointable (Pillar 3.2) | `core/pcg.hpp` |
| Arena allocator: zero hot-path malloc, exhaustion → degraded mode, never abort (Pillars 6.2, 8.3) | `core/arena.hpp` |
| Projectile SoA hot/cold chunk split, 16 KB hot chunk (Pillar 2.2) | `ecs/projectile_chunk.hpp` |
| Fixed-timestep Verlet integrator, substep clamp, alpha interpolation, floating origin, deterministic state hash (Pillar 3) | `sim/fixed_loop.hpp` |
| CCD / conservative advancement anti-tunneling for high-speed bodies (Pillar 8.1) | `sim/fixed_loop.hpp` (`resolveCcd`) |

## Tests (software subset of Appendix C)

| Test | Gate mapping |
|---|---|
| T-01 style 60 s soak, all-finite state | Gate 1 |
| T-02 determinism: bit-exact FNV-1a world hash across two runs, 7200 ticks | Gate 1 |
| T-07 CCD: 10k projectiles at 120 m/s vs 5 cm-radius wall, zero tunneling | Gate 1 |
| Alpha interpolation bounds | Pillar 3.2 |
| Arena exhaustion discipline | Pillars 6.2 / 8.3 |
| SoA chunk: exactly 16384 B, 1024 index-stable spawns | Pillar 2.2 |

## Build & run

```bash
cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build -j
./build/bedrock_gate1
```

Determinism flags (`-ffp-contract=off -fno-fast-math`) are mandatory and
enforced in `CMakeLists.txt`; do not remove them — test T-02 depends on them.

## Branch suffix

Work is delivered on `vibe/gate1-core-<suffix>` against the repository
default branch per session policy.
