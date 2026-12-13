// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Spellbound.Core.StableIds;
using Unity.Collections.LowLevel.Unsafe;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class StableIdTests {
        private const int MintCount = 100000;

        [Test]
        public void MintingOneHundredThousandTimesGivesNoNoneAndNoRepeat() {
            var minted = new HashSet<StableId>();

            for (var index = 0; index < MintCount; index++) {
                var id = StableId.Mint();
                Assert.IsFalse(id.IsNone, "mint " + index + " gave None");
                Assert.AreNotEqual(0UL, id.Value);
                Assert.IsTrue(minted.Add(id), "mint " + index + " repeated " + id);
            }
        }

        [Test]
        public void DefaultIsNoneAndAMintedIdComesBackThroughItsSixteenDigitText() {
            var empty = default(StableId);
            Assert.IsTrue(empty.IsNone);
            Assert.AreEqual(StableId.None, empty);
            Assert.IsTrue(empty == StableId.None);
            Assert.AreEqual(0UL, StableId.None.Value);

            var minted = StableId.Mint();
            var text = minted.ToString();
            Assert.AreEqual(16, text.Length);
            StringAssert.IsMatch("^[0-9A-F]{16}$", text);
            Assert.IsTrue(StableId.TryParse(text, out var parsed));
            Assert.AreEqual(minted, parsed);
            Assert.IsTrue(minted == parsed);
            Assert.IsFalse(minted != parsed);
        }

        [Test]
        public void TheTextIsSixteenUpperCaseDigitsWithLeadingZeros() {
            Assert.AreEqual("0123456789ABCDEF", new StableId(0x0123456789ABCDEFUL).ToString());
            Assert.AreEqual("0000000000000000", StableId.None.ToString());
            Assert.AreEqual("FFFFFFFFFFFFFFFF", new StableId(ulong.MaxValue).ToString());
        }

        [TestCase("0123456789ABCDEF", 0x0123456789ABCDEFUL)]
        [TestCase("0123456789abcdef", 0x0123456789ABCDEFUL)]
        [TestCase("f123456789AbCdEf", 0xF123456789ABCDEFUL)]
        [TestCase("ffffffffffffffff", ulong.MaxValue)]
        public void TryParseTakesSixteenHexadecimalDigitsInEitherCaseAndToStringGivesUpperCase(string text,
            ulong expected) {
            Assert.IsTrue(StableId.TryParse(text, out var id));
            Assert.AreEqual(expected, id.Value);
            Assert.AreEqual(text.ToUpperInvariant(), id.ToString());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("0123456789ABCDE")]
        [TestCase("0123456789ABCDEF0")]
        [TestCase("0x23456789ABCDEF")]
        [TestCase(" 123456789ABCDEF")]
        [TestCase("0123456789ABCDEG")]
        [TestCase("0123456789abcdeg")]
        [TestCase("-123456789ABCDEF")]
        public void TryParseRefusesAnythingButSixteenHexadecimalDigits(string text) {
            Assert.IsFalse(StableId.TryParse(text, out var id));
            Assert.AreEqual(StableId.None, id);
        }

        [Test]
        public void IdsCompareAndHashByTheirValue() {
            var smaller = new StableId(5);
            var larger = new StableId(9);
            Assert.Less(smaller.CompareTo(larger), 0);
            Assert.Greater(larger.CompareTo(smaller), 0);
            Assert.AreEqual(0, smaller.CompareTo(new StableId(5)));
            Assert.AreEqual(new StableId(5).GetHashCode(), smaller.GetHashCode());
            Assert.IsTrue(smaller.Equals((object)new StableId(5)));
            Assert.IsFalse(smaller.Equals((object)5UL));
        }

        [Test]
        public void AStableIdFieldOfAnAssetKeepsItsValueAfterSaveUnloadAndLoad() {
            using var folder = new AuthoringTestFolder();
            var aboveSignedRange = new StableId(0xF123456789ABCDEFUL);
            var ids = new[] { StableId.Mint(), aboveSignedRange };

            for (var index = 0; index < ids.Length; index++) {
                var path = folder.Path + "/Holder" + index + ".asset";
                var holder = ScriptableObject.CreateInstance<StableIdHolder>();
                holder.id = ids[index];
                AssetDatabase.CreateAsset(holder, path);
                AssetDatabase.SaveAssets();
                Resources.UnloadAsset(holder);
                Assert.IsTrue(holder == null, "the holder is still loaded");

                StringAssert.Contains("value: " + ids[index].Value, File.ReadAllText(path));
                var loaded = AssetDatabase.LoadAssetAtPath<StableIdHolder>(path);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(ids[index], loaded.id);
            }
        }

        [Test]
        public void StableIdPackerUsesEightBytesAndReadsBackTheSameId() {
            var minted = StableId.Mint();
            var bytes = new byte[16];
            Span<byte> writing = bytes;
            StableIdPacker.Write(ref writing, minted);
            Assert.AreEqual(8, bytes.Length - writing.Length);

            ReadOnlySpan<byte> reading = bytes.AsSpan(0, 8);
            Assert.AreEqual(minted, StableIdPacker.Read(ref reading));
            Assert.AreEqual(0, reading.Length);

            reading = bytes.AsSpan(0, 8);
            Assert.IsTrue(StableIdPacker.TryRead(ref reading, out var tried));
            Assert.AreEqual(minted, tried);
            Assert.AreEqual(0, reading.Length);

            Assert.AreEqual(8, UnsafeUtility.SizeOf<StableId>());
            Assert.IsTrue(UnsafeUtility.IsBlittable<StableId>());
        }

        [Test]
        public void StableIdPackerTryReadRefusesFewerThanEightBytesAndLeavesTheSpan() {
            ReadOnlySpan<byte> reading = new byte[7];
            Assert.IsFalse(StableIdPacker.TryRead(ref reading, out var id));
            Assert.AreEqual(StableId.None, id);
            Assert.AreEqual(7, reading.Length);
        }
    }
}
