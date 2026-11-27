#pragma once
#include "body_scene48g.h"
#include <emmintrin.h>

namespace rr::game::detail {
inline bool matrixProductFinite(const BodyMatrix48G& local, const BodyMatrix48G& parent,
                                BodyMatrix48G& result) noexcept {
    // Four independent matrix columns, with the source binary32 multiply/add
    // order in each lane. A nonfinite intermediate propagates to the result.
    const auto a = _mm_loadu_ps(parent.v);
    const auto b = _mm_loadu_ps(parent.v + 4);
    const auto c = _mm_loadu_ps(parent.v + 8);
    const auto d = _mm_loadu_ps(parent.v + 12);
    auto invalid = _mm_setzero_si128();
    const auto exponent = _mm_set1_epi32(0x7f800000);
    for (unsigned row = 0; row < 4; ++row) {
        const auto* v = local.v + 4 * row;
        const auto xy = _mm_add_ps(_mm_mul_ps(a, _mm_set1_ps(v[0])), _mm_mul_ps(b, _mm_set1_ps(v[1])));
        const auto xyz = _mm_add_ps(xy, _mm_mul_ps(c, _mm_set1_ps(v[2])));
        const auto world = _mm_add_ps(xyz, _mm_mul_ps(d, _mm_set1_ps(v[3])));
        _mm_storeu_ps(result.v + 4 * row, world);
        invalid = _mm_or_si128(invalid, _mm_cmpeq_epi32(_mm_and_si128(_mm_castps_si128(world), exponent), exponent));
    }
    return _mm_movemask_epi8(invalid) == 0;
}
}
