// Copyright (c) Spellbound Studios. All rights reserved.

using Unity.Collections;
using Unity.Jobs;

namespace Spellbound.Core.Ground {
    public interface ISurfaceSource {
        SurfaceScheduleResult TrySchedule(in SurfaceRequest request, NativeArray<SurfaceSample> samples,
            JobHandle dependency);
    }
}
