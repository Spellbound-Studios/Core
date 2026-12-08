// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Pipeline;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests.Pipeline {
    public class SpellboundRunCommandTests {
        private const string EchoLine = "fixture echo one";
        private const string FixtureDurationKey = "fixture.operations";

        private const string ProjectSettingsFolder = "Assets/SpellboundRunCommandSettings";
        private static readonly string ConfigObjectKey = typeof(OperationSettings).FullName;

        private readonly List<ObservationContext> _contexts = new List<ObservationContext>();
        private OperationSettings _settings;
        private IDisposable _settingsScope;

        [SetUp]
        public void RunUnderSettingsThisTestBuilds() {
            _settings = ScriptableObject.CreateInstance<OperationSettings>();
            _settingsScope = CoreKit.Settings.Override(_settings);
        }

        [TearDown]
        public void TearDown() {
            foreach (var context in _contexts) {
                context.Dispose();
            }

            _contexts.Clear();
            _settingsScope.Dispose();
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void ASucceededLineReturnsItsText() {
            var text = Answer("core help", null);
            StringAssert.StartsWith("succeeded: ", text);
        }

        [Test]
        public void ALineThatDoesNotBindThrowsArgumentException() {
            var exception = Assert.Throws<ArgumentException>(() => Answer("core nope", null));
            StringAssert.StartsWith("invalid: no operation 'core nope'", exception.Message);
        }

        [Test]
        public void AFailedLineThrowsInvalidOperationException() {
            var exception = Assert.Throws<InvalidOperationException>(() => Answer("fixture boom", null));
            StringAssert.StartsWith("failed: No match score exists.", exception.Message);
        }

        [Test]
        public void ARefusedLineThrowsInvalidOperationException() {
            var exception = Assert.Throws<InvalidOperationException>(() => Answer("fixture wipe", null));
            StringAssert.StartsWith("refused: this operation deletes data", exception.Message);
        }

        [Test]
        public void ADryRunReturnsThePreview() {
            StringAssert.StartsWith("previewed: would wipe 3 things", Answer("fixture wipe --dry-run", null));
        }

        [Test]
        public void AProjectAssetThatDisablesTheCoreGroupLeavesTheResultsUnchanged() {
            var disabling = ScriptableObject.CreateInstance<OperationSettings>();
            disabling.disabledGroups = new[] { "core" };
            var keptAssignment = EditorBuildSettings.TryGetConfigObject(ConfigObjectKey, out Object assigned)
                ? assigned
                : null;
            AssetDatabase.CreateFolder("Assets", ProjectSettingsFolder.Substring("Assets/".Length));

            try {
                AssetDatabase.CreateAsset(disabling, ProjectSettingsFolder + "/DisablingOperationSettings.asset");
                EditorBuildSettings.AddConfigObject(ConfigObjectKey, disabling, true);
                CoreKit.Operations.Settings = null;

                Assert.AreSame(_settings, CoreKit.Operations.Settings);
                StringAssert.StartsWith("succeeded: ", Answer("core help", null));
            }
            finally {
                EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);

                if (keptAssignment != null) {
                    EditorBuildSettings.AddConfigObject(ConfigObjectKey, keptAssignment, true);
                }

                AssetDatabase.DeleteAsset(ProjectSettingsFolder);
            }
        }

        [Test]
        public void TheApproverAudienceIsRefusedUntilAPersonGrantsIt() {
            var exception = Assert.Throws<InvalidOperationException>(() => Answer("fixture secret", null));
            StringAssert.StartsWith("refused: fixture secret needs audience 'approver'", exception.Message);
        }

        [Test]
        public void WithNoLiveWorldTheLineRunsAndNothingIsRecorded() {
            Assume.That(ObservationContexts.All, Is.Empty, "a live context from elsewhere");
            StringAssert.StartsWith("succeeded: ", Answer(EchoLine, null));
        }

        [Test]
        public void TheOneLiveWorldReceivesTheGroupDuration() {
            Assume.That(ObservationContexts.All, Is.Empty, "a live context from elsewhere");
            var world = World("only");
            Answer(EchoLine, null);
            Assert.IsTrue(world.TryRead(DurationKey(), out var reading));
            Assert.AreEqual(1, reading.Count);
        }

        [Test]
        public void SeveralLiveWorldsRecordNothingUntilOneIsNamed() {
            var first = World("first");
            var second = World("second");
            Answer(EchoLine, null);
            Assert.IsFalse(HasDuration(first));
            Assert.IsFalse(HasDuration(second));

            Answer(EchoLine, "second");
            Assert.IsFalse(HasDuration(first));
            Assert.IsTrue(HasDuration(second));
        }

        [Test]
        public void AWorldThatIsNotLiveThrowsArgumentExceptionNamingTheLiveWorlds() {
            World("first");
            World("second");
            var exception = Assert.Throws<ArgumentException>(() => Answer(EchoLine, "nowhere"));
            StringAssert.StartsWith("invalid: no world named 'nowhere' is live", exception.Message);
            StringAssert.Contains("\nLive worlds: ", exception.Message);
            StringAssert.EndsWith("first, second", exception.Message);
        }

        [Test]
        public void TheDeclarationNamesTheCommand() {
#if SPELLBOUND_PIPELINE_0_8
            Assert.AreEqual("spellbound_run", SpellboundRunCommandPipeline08.CommandName);
#elif SPELLBOUND_PIPELINE_0_9
            Assert.AreEqual("spellbound run",
                SpellboundRunCommandPipeline09.Group + " " + SpellboundRunCommandPipeline09.CommandName);
#elif SPELLBOUND_PIPELINE_0_10
            Assert.AreEqual("spellbound run",
                SpellboundRunCommandPipeline10.Group + " " + SpellboundRunCommandPipeline10.CommandName);
#else
            Assert.Fail("no Pipeline range define is set");
#endif
        }

        private static string Answer(string line, string world) {
            return SpellboundRunCommand.Run(line, world).GetAwaiter().GetResult();
        }

        private ObservationContext World(string name) {
            var context = CoreKit.Observations.CreateContext(name);
            _contexts.Add(context);
            return context;
        }

        private static bool HasDuration(ObservationContext context) => context.TryRead(DurationKey(), out _);

        private static ObservationKey DurationKey() {
            Assert.IsTrue(ObservationKey.TryParse(FixtureDurationKey, out var key, out var error), error);
            return key;
        }
    }
}
