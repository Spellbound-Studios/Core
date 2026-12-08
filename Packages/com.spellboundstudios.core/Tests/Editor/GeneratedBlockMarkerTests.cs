// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;

namespace Spellbound.Core.Editor.Tests {
    public class GeneratedBlockMarkerTests {
        private const string PackageCheckEditorAssemblyName = "Spellbound.PackageCheck.Editor";

        [Test]
        public void TheMarkerNamesTheGeneratorAndTheFormatBesideTheHash() {
            var rendered = GeneratedBlock.Render("operations", "body text");
            var marker = rendered.Substring(0, rendered.IndexOf('\n'));
            var expected = "<!-- spellbound:operations " + GeneratedBlock.Hash("body text") + " core-context 1 -->";
            Assert.AreEqual(expected, marker);
        }

        [Test]
        public void AMarkerInTheNamedFormIsCurrent() {
            var hash = GeneratedBlock.Hash("body text");
            var text = "<!-- spellbound:operations " + hash + " core-context 1 -->\nbody text\n"
                       + "<!-- /spellbound:operations -->";
            Assert.IsTrue(GeneratedBlock.IsCurrent(text, "operations"));
            Assert.AreEqual(hash, GeneratedBlock.StoredHash(text, "operations"));
        }

        [Test]
        public void IsCurrentRefusesTheMarkerThatCarriesTheHashAlone() {
            var text = "<!-- spellbound:operations " + GeneratedBlock.Hash("body text") + " -->\nbody text\n"
                       + "<!-- /spellbound:operations -->";
            Assert.IsFalse(GeneratedBlock.IsCurrent(text, "operations"));
        }

        [Test]
        public void IsCurrentRefusesAnotherGeneratorOrFormat() {
            var hash = GeneratedBlock.Hash("body text");
            var otherGenerator = "<!-- spellbound:operations " + hash + " other-context 1 -->\nbody text\n"
                                 + "<!-- /spellbound:operations -->";
            var otherFormat = "<!-- spellbound:operations " + hash + " core-context 2 -->\nbody text\n"
                              + "<!-- /spellbound:operations -->";
            Assert.IsFalse(GeneratedBlock.IsCurrent(otherGenerator, "operations"));
            Assert.IsFalse(GeneratedBlock.IsCurrent(otherFormat, "operations"));
        }

        [Test]
        public void TheBlockAndTheVersionRangeAreInternalAndVisibleToPackageCheck() {
            Assert.IsFalse(typeof(GeneratedBlock).IsPublic);
            Assert.IsFalse(typeof(PackageVersionRange).IsPublic);
            CollectionAssert.Contains(FriendsOf(typeof(GeneratedBlock).Assembly), PackageCheckEditorAssemblyName);
            CollectionAssert.Contains(FriendsOf(typeof(PackageVersionRange).Assembly), PackageCheckEditorAssemblyName);
        }

        private static string[] FriendsOf(Assembly assembly) {
            return assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
                .Select(attribute => attribute.AssemblyName)
                .ToArray();
        }
    }
}
