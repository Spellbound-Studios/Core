// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests {
    public class GeneratedBlockMarkerLayoutTests {
        [Test]
        public void TheMarkerCarriesTheNameTheHashTheGeneratorAndTheFormat() {
            Assert.AreEqual("<!-- spellbound:context 0123abcd core-context 2.0.0 -->",
                GeneratedBlock.Marker("context", "0123abcd", "2.0.0"));
        }

        [Test]
        public void ARenderedBlockOpensWithItsMarker() {
            var rendered = GeneratedBlock.Render("operations", "body text");

            var hash = GeneratedBlock.Hash("body text");

            Assert.AreEqual(GeneratedBlock.Marker("operations", hash, GeneratedBlock.Format),
                rendered.Substring(0, rendered.IndexOf('\n')));
        }
    }
}
