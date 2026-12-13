// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Diagnostics;

namespace Spellbound.Core.Editor.Tests {
    internal static class BatchTiming {
        private const int Batches = 200;
        private const int CallsPerBatch = 5_000;

        internal static double FastestNanosecondsPerCall(Action<int> calls) {
            var fastest = double.MaxValue;

            for (var batch = 0; batch < Batches; batch++) {
                var stopwatch = Stopwatch.StartNew();
                calls(CallsPerBatch);
                stopwatch.Stop();
                var nanoseconds = stopwatch.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency / CallsPerBatch;
                fastest = Math.Min(fastest, nanoseconds);
            }

            return fastest;
        }
    }
}
