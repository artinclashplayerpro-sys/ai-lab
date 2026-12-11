#pragma once
// core/pcg.hpp
// Deterministic PCG stream (Pillar 3.2: all randomness from checkpointed
// seeded PCG, never Date/random inside the sim).

#include <cstdint>

namespace bedrock::core {

class Pcg32 {
public:
    explicit Pcg32(uint64_t seed, uint64_t stream = 0xda3e39cb94b95bdbULL)
        : inc_((stream << 1u) | 1u) {
        state_ = 0;
        nextU32();
        state_ += seed;
        nextU32();
    }

    uint32_t nextU32() {
        const uint64_t old = state_;
        state_ = old * 6364136223846793005ULL + inc_;
        const uint32_t xorshifted = static_cast<uint32_t>(((old >> 18u) ^ old) >> 27u);
        const uint32_t rot = static_cast<uint32_t>(old >> 59u);
        return (xorshifted >> rot) | (xorshifted << ((~rot + 1u) & 31u));
    }

    // [0,1) deterministic float
    float nextFloat() {
        return static_cast<float>(nextU32() >> 8u) * (1.0f / 16777216.0f);
    }

    void checkpoint(uint64_t& state, uint64_t& inc) const { state = state_; inc = inc_; }
    void restore(uint64_t state, uint64_t inc) { state_ = state; inc_ = inc; }

private:
    uint64_t state_;
    uint64_t inc_;
};

} // namespace bedrock::core
