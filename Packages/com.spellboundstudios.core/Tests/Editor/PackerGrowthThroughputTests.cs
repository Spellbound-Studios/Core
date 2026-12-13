// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PackerGrowthThroughputTests {
        private const double GrowingPackNanosecondsPerItem = 100;
        private const double PooledPackNanoseconds = 300;
        private const int Items = 2100;
        private const int Repeats = 20;
        private const int TimedRuns = 3;

        private static readonly PackingLimits Small = new(sizeof(int) + 256 * 16, 8192, 1 << 24);

        private struct InventoryStack : IPacker {
            public int ItemId;
            public int Count;
            public int Slot;
            public float Durability;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, ItemId);
                Packer.WriteInt(ref buffer, Count);
                Packer.WriteInt(ref buffer, Slot);
                Packer.WriteFloat(ref buffer, Durability);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Count = Packer.ReadInt(ref buffer);
                Slot = Packer.ReadInt(ref buffer);
                Durability = Packer.ReadFloat(ref buffer);
            }
        }

        [Test]
        public void AGrowingPackStaysWithinTwiceItsMeasuredTimePerItem() {
            var stacks = new List<InventoryStack>(Items);

            for (var index = 0; index < Items; index++) {
                stacks.Add(new InventoryStack { ItemId = index, Count = 1, Slot = index, Durability = 1f });
            }

            var nanosecondsPerItem = BestNanoseconds("growing pack per item", Items * Repeats, () => {
                for (var repeat = 0; repeat < Repeats; repeat++) {
                    Packer.PackListToBytes(stacks, Small);
                }
            });

            Assert.LessOrEqual(nanosecondsPerItem, 2 * GrowingPackNanosecondsPerItem,
                "nanoseconds per item " + nanosecondsPerItem.ToString("F2"));
        }

        [Test]
        public void APooledPackStaysWithinTwiceItsMeasuredTime() {
            var stack = new InventoryStack { ItemId = 7, Count = 2, Slot = 3, Durability = 0.5f };

            void PackRepeatedly(int calls) {
                for (var repeat = 0; repeat < calls; repeat++) {
                    using var packed = Packer.PackPooled(in stack);
                }
            }

            PackRepeatedly(Items * Repeats);
            var nanosecondsPerPack = BatchTiming.FastestNanosecondsPerCall(PackRepeatedly);
            Log.Emit(LogLevel.Info, "PackerGrowthThroughput: pooled pack nanoseconds, fastest batch "
                                    + nanosecondsPerPack.ToString("F2"));

            Assert.LessOrEqual(nanosecondsPerPack, 2 * PooledPackNanoseconds,
                "nanoseconds per pack " + nanosecondsPerPack.ToString("F2"));
        }

        private static double BestNanoseconds(string label, int operations, Action action) {
            var samples = new double[TimedRuns];
            action();

            for (var run = 0; run < TimedRuns; run++) {
                var stopwatch = Stopwatch.StartNew();
                action();
                stopwatch.Stop();
                samples[run] = stopwatch.ElapsedTicks * 1e9 / Stopwatch.Frequency / operations;
            }

            Array.Sort(samples);
            Log.Emit(LogLevel.Info, "PackerGrowthThroughput: " + label + " nanoseconds, best "
                                    + samples[0].ToString("F2") + ", median " + samples[TimedRuns / 2].ToString("F2"));
            return samples[0];
        }
    }
}
