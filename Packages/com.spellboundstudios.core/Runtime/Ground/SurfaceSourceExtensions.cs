// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Unity.Collections;
using Unity.Jobs;

namespace Spellbound.Core.Ground {
    public static class SurfaceSourceExtensions {
        public static JobHandle Schedule(this ISurfaceSource source, in SurfaceRequest request,
            NativeArray<SurfaceSample> samples, JobHandle dependency) {
            if (source == null) {
                throw new ArgumentNullException(nameof(source));
            }

            var result = source.TrySchedule(request, samples, dependency);

            if (!result.IsScheduled) {
                throw new InvalidOperationException(result.Reason);
            }

            return result.Handle;
        }
    }
}
