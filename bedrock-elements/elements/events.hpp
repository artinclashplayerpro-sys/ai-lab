#pragma once
// elements/events.hpp
// Pillar 2.4: double-buffered event queues. Producers write buffer B
// during tick N; consumers drain buffer A at the start of tick N+1.
// STRICT SEMANTICS (Pillar B.2 of spec): an event published in tick N
// is NEVER visible in tick N - determinism and replay correctness.

#include <cstdint>
#include <vector>

namespace bedrock::elements {

struct ElectrifiedEvent {
    uint32_t x, y, z;
    float voltage;
};

template <typename E>
class DoubleBufferedEventQueue {
public:
    void publish(const E& e) { buffers_[writeIdx_].push_back(e); }

    // Call once per tick, BEFORE processing: switches buffers so that
    // everything published last tick becomes readable now.
    void beginTick() { writeIdx_ ^= 1; }

    // Events published during the PREVIOUS tick. Clear after processing.
    const std::vector<E>& drainableView() const { return buffers_[writeIdx_ ^ 1u]; }
    void clearDrained() { buffers_[writeIdx_ ^ 1u].clear(); }

    size_t pendingNextTick() const { return buffers_[writeIdx_].size(); }

private:
    std::vector<E> buffers_[2];
    uint32_t writeIdx_ = 0;
};

} // namespace bedrock::elements
