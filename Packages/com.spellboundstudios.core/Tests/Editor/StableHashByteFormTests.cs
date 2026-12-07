// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Text;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using Spellbound.Core.Hashing;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Spellbound.Core.Editor.Tests {
    public class StableHashByteFormTests {
        private const string NonAsciiText = "caf\u00e9";
        private const string LongerAsciiText = "foobar";

        private static readonly string[] AgreementTexts = {
            "a", LongerAsciiText, "spellbound.core.observation", NonAsciiText, "\u65e5\u672c\u8a9e",
            "smile \ud83d\ude00", "lone \ud800 surrogate", "trailing \udc00"
        };

        private readonly byte[] _bytes = Encoding.UTF8.GetBytes(LongerAsciiText);
        private uint _thirtyTwoBitHash;
        private ulong _sixtyFourBitHash;

        [Test]
        public void ANonAsciiStringHashesItsUtf8Bytes() {
            Assert.AreEqual(0xA82B5049u, StableHash.Fnv1A32(NonAsciiText));
            Assert.AreEqual(0x48E8823ACFA40D89UL, StableHash.Fnv1A64(NonAsciiText));
        }

        [Test]
        public void TheThirtyTwoBitByteFormMatchesTheKnownValues() {
            Assert.AreEqual(2166136261u, StableHash.Fnv1A32(ReadOnlySpan<byte>.Empty));
            Assert.AreEqual(0xE40C292Cu, StableHash.Fnv1A32(Encoding.UTF8.GetBytes("a")));
            Assert.AreEqual(0xBF9CF968u, StableHash.Fnv1A32(Encoding.UTF8.GetBytes(LongerAsciiText)));
        }

        [Test]
        public void TheSixtyFourBitByteFormMatchesTheKnownValues() {
            Assert.AreEqual(0xCBF29CE484222325UL, StableHash.Fnv1A64(ReadOnlySpan<byte>.Empty));
            Assert.AreEqual(0xAF63DC4C8601EC8CUL, StableHash.Fnv1A64(Encoding.UTF8.GetBytes("a")));
            Assert.AreEqual(0x85944171F73967E8UL, StableHash.Fnv1A64(Encoding.UTF8.GetBytes(LongerAsciiText)));
        }

        [Test]
        public void TheSixtyFourBitConstantsAreTheFnvOffsetAndPrime() {
            Assert.AreEqual(14695981039346656037UL, StableHash.Fnv1A64Offset);
            Assert.AreEqual(1099511628211UL, StableHash.Fnv1A64Prime);
        }

        [Test]
        public void TheSixtyFourBitByteFormContinuesFromAGivenHash() {
            var whole = StableHash.Fnv1A64(Encoding.UTF8.GetBytes(LongerAsciiText));
            var first = StableHash.Fnv1A64(Encoding.UTF8.GetBytes("foo"));
            Assert.AreEqual(whole, StableHash.Fnv1A64(Encoding.UTF8.GetBytes("bar"), first));
            Assert.AreEqual(StableHash.Fnv1A64Offset,
                StableHash.Fnv1A64(ReadOnlySpan<byte>.Empty, StableHash.Fnv1A64Offset));
        }

        [Test]
        public void TheSixtyFourBitStringFormReservesZeroForNullOrEmpty() {
            Assert.AreEqual(0UL, StableHash.Fnv1A64((string)null));
            Assert.AreEqual(0UL, StableHash.Fnv1A64(string.Empty));
            Assert.AreEqual(0xAF63DC4C8601EC8CUL, StableHash.Fnv1A64("a"));
        }

        [TestCaseSource(nameof(AgreementTexts))]
        public void TheStringFormsEqualTheByteFormsOverUtf8(string text) {
            var bytes = Encoding.UTF8.GetBytes(text);
            Assert.AreEqual(StableHash.Fnv1A32(bytes), StableHash.Fnv1A32(text));
            Assert.AreEqual(StableHash.Fnv1A64(bytes), StableHash.Fnv1A64(text));
        }

        [Test]
        public void TheThirtyTwoBitStringFormAllocatesNothing() {
            AssertAllocatesNothing(() => { _thirtyTwoBitHash = StableHash.Fnv1A32(NonAsciiText); });
        }

        [Test]
        public void TheThirtyTwoBitByteFormAllocatesNothing() {
            AssertAllocatesNothing(() => { _thirtyTwoBitHash = StableHash.Fnv1A32(_bytes); });
        }

        [Test]
        public void TheSixtyFourBitStringFormAllocatesNothing() {
            AssertAllocatesNothing(() => { _sixtyFourBitHash = StableHash.Fnv1A64(NonAsciiText); });
        }

        [Test]
        public void TheSixtyFourBitByteFormAllocatesNothing() {
            AssertAllocatesNothing(() => { _sixtyFourBitHash = StableHash.Fnv1A64(_bytes); });
            AssertAllocatesNothing(() => {
                _sixtyFourBitHash = StableHash.Fnv1A64(_bytes, StableHash.Fnv1A64Offset);
            });
        }

        private static void AssertAllocatesNothing(TestDelegate action) {
            for (var warm = 0; warm < 3; warm++) {
                action();
            }

            var constraint = ((IResolveConstraint)Is.Not.AllocatingGCMemory()).Resolve();
            constraint.ApplyTo(action);
            Assert.That(action, constraint);
        }
    }
}
