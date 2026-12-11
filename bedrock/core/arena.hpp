#pragma once
// core/arena.hpp
// Frame-loop allocator discipline (Pillar 6.2): zero malloc on the hot path.
// Bump allocator per size class; exhaustion returns nullptr and the calling
// system enters its declared degraded mode (Pillar 8.3) - never abort.

#include <cassert>
#include <cstdint>
#include <cstdlib>
#include <new>

namespace bedrock::core {

class Arena {
public:
    Arena(char* base, size_t bytes) : base_(base), capacity_(bytes) {}

    void* alloc(size_t bytes, size_t align = alignof(std::max_align_t)) {
        const uintptr_t raw = reinterpret_cast<uintptr_t>(base_) + offset_;
        const uintptr_t aligned = (raw + (align - 1)) & ~(align - 1);
        const size_t pad = static_cast<size_t>(aligned - raw);
        if (bytes + pad > capacity_ - offset_) {
            ++exhaustions_;
            return nullptr; // degraded mode at caller; never abort (Pillar 8.3)
        }
        offset_ += pad + bytes;
        ++allocations_;
        return reinterpret_cast<void*>(aligned);
    }

    template <typename T>
    T* alloc(size_t count = 1) {
        void* p = alloc(count * sizeof(T), alignof(T));
        return static_cast<T*>(p);
    }

    void reset() { offset_ = 0; }

    size_t used() const { return offset_; }
    size_t capacity() const { return capacity_; }
    uint64_t exhaustions() const { return exhaustions_; }
    uint64_t allocations() const { return allocations_; }

private:
    char* base_;
    size_t capacity_;
    size_t offset_ = 0;
    uint64_t exhaustions_ = 0;
    uint64_t allocations_ = 0;
};

} // namespace bedrock::core
