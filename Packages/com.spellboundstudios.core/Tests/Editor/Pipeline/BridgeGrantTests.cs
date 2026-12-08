// Copyright (c) Spellbound Studios. All rights reserved.

using System.IO;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Operations;
using Spellbound.Core.Pipeline;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests.Pipeline {
    public class BridgeGrantTests {
        private const string GrantKey = "Spellbound.Core.Bridge.Audiences";

        private string _keptGrant;

        [SetUp]
        public void SetUp() {
            _keptGrant = EditorPrefs.HasKey(GrantKey) ? EditorPrefs.GetString(GrantKey) : null;
            EditorPrefs.DeleteKey(GrantKey);
        }

        [TearDown]
        public void TearDown() {
            if (_keptGrant != null) {
                EditorPrefs.SetString(GrantKey, _keptGrant);
            }
            else {
                EditorPrefs.DeleteKey(GrantKey);
            }
        }

        [Test]
        public void TheGrantIsReadFromTheMachineKey() {
            Assert.AreEqual(GrantKey, PipelineCaller.GrantKey);
        }

        [Test]
        public void WithNoGrantTheBridgeHoldsDeveloperOnly() {
            CollectionAssert.AreEquivalent(new[] { OperationAudiences.Developer }, PipelineCaller.Current.Audiences);
            Assert.AreEqual(PipelineCaller.Name, PipelineCaller.Current.Name);
        }

        [Test]
        public void APersonsGrantOnTheMachineAddsItsAudiences() {
            EditorPrefs.SetString(GrantKey, " approver ,");
            CollectionAssert.AreEquivalent(new[] { OperationAudiences.Developer, OperationAudiences.Approver },
                PipelineCaller.Current.Audiences);
        }

        [Test]
        public void TheGrantGivesApproverAtMostAndWarnsOnceOfTheRest() {
            EditorPrefs.SetString(GrantKey, "approver, authority, " + System.Guid.NewGuid().ToString("N"));
            var recording = new RecordingLogSink(LogLevel.Verbose);

            using (Log.AddScopedSink(recording, null, LogLevel.Verbose)) {
                var first = PipelineCaller.Current;
                var second = PipelineCaller.Current;
                Assert.IsFalse(first.Holds(OperationAudiences.Authority));
                Assert.IsFalse(second.Holds(OperationAudiences.Authority));
                CollectionAssert.AreEquivalent(new[] { OperationAudiences.Developer, OperationAudiences.Approver },
                    first.Audiences);
            }

            Assert.AreEqual(1, recording.CountOf(LogLevel.Warning));
            StringAssert.Contains("authority", recording.Entries[0].Message);
        }

        [Test]
        public void SettingsWithApproverInEveryFieldGrantNothing() {
            var settings = ScriptableObject.CreateInstance<OperationSettings>();

            foreach (var field in typeof(OperationSettings).GetFields(BindingFlags.Public | BindingFlags.Instance)) {
                if (field.FieldType == typeof(string)) {
                    field.SetValue(settings, OperationAudiences.Approver);
                }
                else if (field.FieldType == typeof(string[])) {
                    field.SetValue(settings, new[] { OperationAudiences.Developer, OperationAudiences.Approver });
                }
            }

            using (CoreKit.Settings.Override(settings)) {
                CoreKit.Operations.Settings = null;
                Assert.IsFalse(PipelineCaller.Current.Holds(OperationAudiences.Approver));
            }

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void OperationSettingsHoldsNoBridgeAudiences() {
            Assert.IsNull(typeof(OperationSettings).GetField("bridgeAudiences"));
            StringAssert.DoesNotContain("bridgeAudiences", PackageText("Runtime/Operations/OperationSettings.cs"));
        }

        [Test]
        public void PipelineCallerReadsNoAudienceFromTheSettings() {
            var source = PackageText("Runtime/Pipeline/PipelineCaller.cs");
            StringAssert.DoesNotContain("OperationSettings", source);
            StringAssert.DoesNotContain("Settings", source);
            StringAssert.Contains("EditorPrefs.GetString(GrantKey", source);
        }

        [Test]
        public void ThePackageAgentContextNamesTheGrantKey() {
            var text = PackageText("AGENTS.md");
            StringAssert.Contains("`PipelineCaller.GrantKey` names, \"" + GrantKey + "\"", text);
            StringAssert.DoesNotContain("bridgeAudiences", text);
        }

        private static string PackageText(string relativePath) {
            var package = PackageInfo.FindForAssembly(typeof(OperationSettings).Assembly);
            return File.ReadAllText(Path.Combine(package.resolvedPath, relativePath));
        }
    }
}
