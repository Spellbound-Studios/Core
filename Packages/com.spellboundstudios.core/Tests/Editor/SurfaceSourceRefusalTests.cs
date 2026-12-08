// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Ground;
using Spellbound.Core.ReferenceFrames;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class SurfaceSourceRefusalTests {
        private const string WorldFrameOnly = "This source samples the world frame only.";

        private sealed class WorldFrameSurfaceSource : ISurfaceSource {
            public SurfaceScheduleResult TrySchedule(in SurfaceRequest request, NativeArray<SurfaceSample> samples,
                JobHandle dependency) {
                if (!request.ReferenceFrame.IsWorld) {
                    return SurfaceScheduleResult.Refused(WorldFrameOnly);
                }

                for (var index = 0; index < samples.Length; index++) {
                    samples[index] = new SurfaceSample { Height = 1f };
                }

                return SurfaceScheduleResult.Scheduled(dependency);
            }
        }

        [Test]
        public void AFrameTheSourceCannotServeIsRefusedWithAReasonAndNoException() {
            ISurfaceSource source = new WorldFrameSurfaceSource();
            var request = new SurfaceRequest {
                Count = new Vector2Int(2, 2), Spacing = 1f, ReferenceFrame = new ReferenceFrameId(7)
            };
            var samples = new NativeArray<SurfaceSample>(request.SampleCount, Allocator.Temp);

            try {
                var result = default(SurfaceScheduleResult);
                Assert.DoesNotThrow(() => result = source.TrySchedule(request, samples, default));
                Assert.IsFalse(result.IsScheduled);
                Assert.AreEqual(WorldFrameOnly, result.Reason);
            }
            finally {
                samples.Dispose();
            }
        }

        [Test]
        public void AServedFrameIsScheduledWithNoReason() {
            ISurfaceSource source = new WorldFrameSurfaceSource();
            var request = new SurfaceRequest { Count = new Vector2Int(2, 2), Spacing = 1f };
            var samples = new NativeArray<SurfaceSample>(request.SampleCount, Allocator.Temp);

            try {
                var result = source.TrySchedule(request, samples, default);
                result.Handle.Complete();
                Assert.IsTrue(result.IsScheduled);
                Assert.AreEqual(string.Empty, result.Reason);
                Assert.AreEqual(1f, samples[3].Height);
            }
            finally {
                samples.Dispose();
            }
        }

        [Test]
        public void ScheduleThrowsTheRefusalReason() {
            ISurfaceSource source = new WorldFrameSurfaceSource();
            var request = new SurfaceRequest { Count = new Vector2Int(1, 1), ReferenceFrame = new ReferenceFrameId(3) };
            var samples = new NativeArray<SurfaceSample>(request.SampleCount, Allocator.Temp);

            try {
                var thrown = Assert.Throws<InvalidOperationException>(() => source.Schedule(request, samples, default));
                Assert.AreEqual(WorldFrameOnly, thrown.Message);
            }
            finally {
                samples.Dispose();
            }
        }

        [Test]
        public void ARefusalWithoutAReasonIsRefused() {
            Assert.Throws<ArgumentException>(() => SurfaceScheduleResult.Refused(" "));
        }
    }
}
