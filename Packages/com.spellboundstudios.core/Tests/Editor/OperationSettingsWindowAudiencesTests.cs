// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Authoring;
using Spellbound.Core.Operations;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationSettingsWindowAudiencesTests {
        private OperationSettings _settings;

        [SetUp]
        public void SetUp() {
            _settings = ScriptableObject.CreateInstance<OperationSettings>();
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(_settings);
        }

        private ValidationFinding[] WindowAudienceFindings() {
            var report = new ValidationReport("OperationSettings");
            _settings.Validate(report);
            return report.Findings.Where(finding => finding.Location == nameof(OperationSettings.windowAudiences))
                .ToArray();
        }

        [Test]
        public void WindowAudiencesListingAuthorityAreAnErrorAtWindowAudiences() {
            _settings.windowAudiences = new[] { OperationAudiences.Developer, "Authority" };

            var findings = WindowAudienceFindings();

            Assert.AreEqual(1, findings.Length);
            Assert.AreEqual(FindingSeverity.Error, findings[0].Severity);
            StringAssert.Contains("authority", findings[0].Message);
        }

        [Test]
        public void TheDefaultWindowAudiencesHaveNoFinding() {
            Assert.IsEmpty(WindowAudienceFindings());
        }
    }
}
