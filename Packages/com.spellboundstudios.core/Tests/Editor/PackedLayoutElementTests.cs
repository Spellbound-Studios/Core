// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Hashing;

namespace Spellbound.Core.Editor.Tests {
    public class PackedLayoutElementTests {
        private struct ArrayAlpha {
            public Element[] Items;

            public struct Element {
                public int Alpha;
            }
        }

        private struct ArrayBeta {
            public Element[] Items;

            public struct Element {
                public int Beta;
            }
        }

        private struct ArrayGamma {
            public Element[] Items;

            public struct Element {
                public int Alpha;
            }
        }

        private struct ListAlpha {
            public List<Element> Items;

            public struct Element {
                public int Alpha;
            }
        }

        private struct ListBeta {
            public List<Element> Items;

            public struct Element {
                public int Beta;
            }
        }

        private struct NestedCollection {
            public List<Element[]> Rows;

            public struct Element {
                public int Alpha;
            }
        }

        private struct Branch {
            public Branch[] Children;
            public List<Branch> Siblings;
            public int Value;
        }

        private struct Forward {
            public Backward[] Backwards;
        }

        private struct Backward {
            public Forward[] Forwards;
            public int Value;
        }

        [Test]
        public void ARenamedFieldInsideAnArrayElementChangesTheFingerprint() {
            Assert.AreNotEqual(Fingerprint(typeof(ArrayAlpha)), Fingerprint(typeof(ArrayBeta)));
        }

        [Test]
        public void ARenamedFieldInsideAListElementChangesTheFingerprint() {
            Assert.AreNotEqual(Fingerprint(typeof(ListAlpha)), Fingerprint(typeof(ListBeta)));
        }

        [Test]
        public void ElementsOfTheSameShapeGiveTheSameFingerprint() {
            Assert.AreEqual(Fingerprint(typeof(ArrayAlpha)), Fingerprint(typeof(ArrayGamma)));
        }

        [Test]
        public void AnArrayElementIsExpandedOneLevelDeeper() {
            var lines = CoreKit.Packing.Describe(typeof(ArrayAlpha)).Split('\n');
            Assert.AreEqual(3, lines.Length);
            Assert.AreEqual("  Items : " + typeof(ArrayAlpha.Element).FullName + "[]", lines[1]);
            Assert.AreEqual("    Alpha : System.Int32", lines[2]);
        }

        [Test]
        public void AListElementIsExpandedOneLevelDeeper() {
            var lines = CoreKit.Packing.Describe(typeof(ListAlpha)).Split('\n');
            Assert.AreEqual(3, lines.Length);
            Assert.AreEqual("  Items : System.Collections.Generic.List<" + typeof(ListAlpha.Element).FullName + ">",
                lines[1]);
            Assert.AreEqual("    Alpha : System.Int32", lines[2]);
        }

        [Test]
        public void AnArrayInsideAListIsExpandedToItsElement() {
            var lines = CoreKit.Packing.Describe(typeof(NestedCollection)).Split('\n');
            Assert.AreEqual(3, lines.Length);
            Assert.AreEqual("    Alpha : System.Int32", lines[2]);
        }

        [Test]
        public void AnElementTypeThatHoldsItselfIsNamedAndNotExpanded() {
            var lines = CoreKit.Packing.Describe(typeof(Branch)).Split('\n');
            Assert.AreEqual(4, lines.Length);
            Assert.AreEqual("  Children : " + typeof(Branch).FullName + "[]", lines[1]);
            Assert.AreEqual("  Siblings : System.Collections.Generic.List<" + typeof(Branch).FullName + ">",
                lines[2]);
            Assert.AreEqual("  Value : System.Int32", lines[3]);
        }

        [Test]
        public void ElementTypesThatHoldEachOtherStopAtTheFirstRepeat() {
            var lines = CoreKit.Packing.Describe(typeof(Forward)).Split('\n');
            Assert.AreEqual(4, lines.Length);
            Assert.AreEqual("  Backwards : " + typeof(Backward).FullName + "[]", lines[1]);
            Assert.AreEqual("    Forwards : " + typeof(Forward).FullName + "[]", lines[2]);
            Assert.AreEqual("    Value : System.Int32", lines[3]);
        }

        private static uint Fingerprint(Type type) {
            return StableHash.Fnv1A32(CoreKit.Packing.Describe(type).Replace(type.Name, string.Empty));
        }
    }
}
