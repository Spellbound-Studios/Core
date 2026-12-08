// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Authoring;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class LogConfigValidationTests {
        private const string QueueLimitCode = "core.log-file-queue-limit-under-one";
        private const string ProcessNameCode = "core.log-process-name-invalid-character";

        private AuthoringTestFolder _folder;
        private OperationSettings _hostSettings;
        private OperationHost _host;

        [SetUp]
        public void SetUp() {
            _folder = new AuthoringTestFolder();
            _hostSettings = ScriptableObject.CreateInstance<OperationSettings>();
            _host = new OperationHost(
                new OperationCatalog(() => new[] {
                    typeof(OperationHost).Assembly, typeof(AuthoringOperations).Assembly
                }),
                () => _hostSettings);
            DefinitionReportCache.Clear();
        }

        [TearDown]
        public void TearDown() {
            _folder.Dispose();
            Object.DestroyImmediate(_hostSettings);
            DefinitionReportCache.Clear();
        }

        [Test]
        public void TheLogSettingsAreAnAuthoredDefinition() {
            Assert.IsTrue(typeof(IAuthoredDefinition).IsAssignableFrom(typeof(LogConfig)));
            CollectionAssert.Contains(DefinitionAssets.DefinitionTypes(), typeof(LogConfig));
        }

        [Test]
        public void TheQueueLimitIsNeverUnderOneInTheInspector() {
            var smallest = typeof(LogConfig).GetField(nameof(LogConfig.fileQueueLimit))
                .GetCustomAttributes(typeof(MinAttribute), false);
            Assert.AreEqual(1, smallest.Length);
            Assert.AreEqual(1f, ((MinAttribute)smallest[0]).min);
        }

        [Test]
        public void AQueueLimitUnderOneIsAnErrorAtTheField() {
            var path = CreateAsset("NoQueue", settings => settings.fileQueueLimit = 0);

            var result = _host.Run("core validate --path " + path, OperationCaller.Development(),
                ObservationContext.Discard).Result;

            StringAssert.StartsWith("failed: 1 error in 1 asset", result.Text);
            Assert.IsTrue(DefinitionReportCache.TryGet(path, out var run), result.Text);
            var finding = run.Report.Findings.Single(each => each.Code == QueueLimitCode);
            Assert.AreEqual(FindingSeverity.Error, finding.Severity);
            Assert.AreEqual(nameof(LogConfig.fileQueueLimit), finding.Location);
        }

        [Test]
        public void AProcessNameWithACharacterAFileNameCannotHoldIsAnErrorAtTheField() {
            var path = CreateAsset("Slashed", settings => settings.processName = "host/one");

            var finding = new DefinitionValidationRunner().Validate(path).Report.Findings
                .Single(each => each.Code == ProcessNameCode);

            Assert.AreEqual(FindingSeverity.Error, finding.Severity);
            Assert.AreEqual(nameof(LogConfig.processName), finding.Location);
        }

        [Test]
        public void ValidatingEverythingListsDefaultLogSettingsWithNoFindings() {
            var path = CreateAsset("Defaults", settings => settings.processName = "host");

            var text = _host.Run("core validate --timings true", OperationCaller.Development(),
                ObservationContext.Discard).Result.Text;
            var run = new DefinitionValidationRunner().ValidateAll();

            StringAssert.Contains(path, text);
            CollectionAssert.Contains(run.Assets, path);
            Assert.IsTrue(DefinitionReportCache.TryGet(path, out var own), text);
            Assert.AreEqual("no findings", own.Report.Summary(), own.Report.ToText());
        }

        private string CreateAsset(string name, Action<LogConfig> author) {
            var asset = ScriptableObject.CreateInstance<LogConfig>();
            author(asset);
            var path = _folder.Path + "/" + name + ".asset";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return path;
        }
    }
}
