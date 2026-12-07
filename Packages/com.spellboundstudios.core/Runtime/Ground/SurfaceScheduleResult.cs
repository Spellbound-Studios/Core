// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Unity.Jobs;

namespace Spellbound.Core.Ground {
    public readonly struct SurfaceScheduleResult {
        private SurfaceScheduleResult(bool isScheduled, JobHandle handle, string reason) {
            IsScheduled = isScheduled;
            Handle = handle;
            Reason = reason;
        }

        public bool IsScheduled { get; }

        public JobHandle Handle { get; }

        public string Reason { get; }

        public static SurfaceScheduleResult Scheduled(JobHandle handle) {
            return new SurfaceScheduleResult(true, handle, string.Empty);
        }

        public static SurfaceScheduleResult Refused(string reason) {
            if (string.IsNullOrWhiteSpace(reason)) {
                throw new ArgumentException("A refused surface request needs a reason.", nameof(reason));
            }

            return new SurfaceScheduleResult(false, default, reason);
        }
    }
}
