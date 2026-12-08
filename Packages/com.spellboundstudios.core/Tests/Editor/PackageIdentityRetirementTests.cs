// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Authoring;
using Spellbound.Core.Packages.Editor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class PackageIdentityRetirementTests {
        private const string Note = "Spellbound.Inventory holds the slots this package held.";

        private readonly List<PackageIdentity> _created = new List<PackageIdentity>();

        [TearDown]
        public void TearDown() {
            foreach (var identity in _created) {
                Object.DestroyImmediate(identity);
            }

            _created.Clear();
        }

        [Test]
        public void ARetiredIdentityWithANoteValidatesAndTheReportCarriesTheNote() {
            var identity = Retired(Note);
            var report = Validated(identity);
            Assert.IsFalse(report.HasErrors, report.ToText());
            var finding = report.Findings.Single();
            Assert.AreEqual(PackageIdentity.RetiredCode, finding.Code);
            Assert.AreEqual(FindingSeverity.Information, finding.Severity);
            Assert.AreEqual(nameof(PackageIdentity.retirementNote), finding.Location);
            StringAssert.Contains(Note, report.ToText());
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void ARetiredIdentityWithoutANoteIsAnError(string note) {
            var findings = Validated(Retired(note)).Findings;
            Assert.AreEqual(1, findings.Count, string.Join("\n", findings.Select(finding => finding.ToText())));
            Assert.AreEqual(PackageIdentity.RetirementNoteEmptyCode, findings[0].Code);
            Assert.AreEqual(FindingSeverity.Error, findings[0].Severity);
            Assert.AreEqual(nameof(PackageIdentity.retirementNote), findings[0].Location);
        }

        [Test]
        public void AnActiveIdentityNeedsNoNote() {
            var identity = Retired(string.Empty);
            identity.status = PackageIdentity.ActiveStatus;
            Assert.IsTrue(Validated(identity).IsEmpty);
        }

        private PackageIdentity Retired(string note) {
            var identity = ScriptableObject.CreateInstance<PackageIdentity>();
            _created.Add(identity);
            identity.kind = "library";
            identity.layer = "mechanism";
            identity.status = PackageIdentity.RetiredStatus;
            identity.retirementNote = note;
            identity.job = "Gives a game one plain thing.";
            identity.frontDoor = "FixtureKit";
            return identity;
        }

        private static ValidationReport Validated(PackageIdentity identity) {
            var report = new ValidationReport("Packages/com.fixture/Identity.asset");
            identity.Validate(report);
            return report;
        }
    }
}
