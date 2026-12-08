// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Authoring;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Controls.Editor;
using Spellbound.Core.Editor.Tests.AuthoringFixture;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class DefinitionCheckContractTests {
        private const string PaletteCheckName = "test.palette-contrast";
        private const string LineLengthCode = "core.operation-line-length-under-one";
        private const string DraftsFolderCode = "core.operation-drafts-folder-outside-assets";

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
            EditorLook.ForgetSettings();
        }

        [Test]
        public void ACheckOverATypeOutsideTheContractIsRefusedWithItsReason() {
            var refusal = Assert.Throws<ArgumentException>(
                () => DefinitionCheckDescription.From(typeof(PaletteContrastCheck<ColorPalette>)));
            Assert.AreEqual("A check for ColorPalette is refused: a check runs over a type that implements "
                            + "IAuthoredDefinition, and ColorPalette does not.", refusal.Message);
        }

        [Test]
        public void TheRegistryDoesNotListARefusedCheck() {
            using (Log.SuspendSinks()) {
                var registry = new DefinitionCheckRegistry(() => new[] {
                    typeof(PaletteContrastCheck<ColorPalette>), typeof(PaletteContrastCheck<FixtureDefinition>)
                });
                Assert.AreEqual(1, registry.Checks.Count);
                Assert.AreEqual(typeof(FixtureDefinition), registry.Checks[0].DefinitionType);
                Assert.AreEqual(0, registry.For(typeof(ColorPalette)).Count);
            }
        }

        [Test]
        public void ACheckOverADefinitionIsAcceptedAndRuns() {
            var described = DefinitionCheckDescription.From(typeof(PaletteContrastCheck<FixtureDefinition>));
            Assert.AreEqual(1, described.Count);
            Assert.AreEqual(PaletteCheckName, described[0].Name);
            var asset = ScriptableObject.CreateInstance<FixtureDefinition>();

            try {
                var report = new ValidationReport("memory");
                described[0].Run(asset, report);
                Assert.AreEqual(PaletteCheckName, report.Findings.Single().Code);
            }
            finally {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void TheOperationAndEditorLookSettingsAreAuthoredDefinitions() {
            Assert.IsTrue(typeof(IAuthoredDefinition).IsAssignableFrom(typeof(OperationSettings)));
            Assert.IsTrue(typeof(IAuthoredDefinition).IsAssignableFrom(typeof(EditorLookSettings)));
            CollectionAssert.Contains(DefinitionAssets.DefinitionTypes(), typeof(OperationSettings));
            CollectionAssert.Contains(DefinitionAssets.DefinitionTypes(), typeof(EditorLookSettings));
        }

        [Test]
        public void ValidatingEverythingListsBothSettingsAssetsWithNoFindings() {
            var operation = CreateAsset<OperationSettings>("Operation");
            var look = CreateAsset<EditorLookSettings>("Look");

            var text = _host.Run("core validate --timings true", OperationCaller.Development(),
                ObservationContext.Discard).Result.Text;
            var run = new DefinitionValidationRunner().ValidateAll();

            StringAssert.Contains(operation, text);
            StringAssert.Contains(look, text);
            CollectionAssert.Contains(run.Assets, operation);
            CollectionAssert.Contains(run.Assets, look);

            foreach (var path in new[] { operation, look }) {
                Assert.IsTrue(DefinitionReportCache.TryGet(path, out var own), path);
                Assert.AreEqual("no findings", own.Report.Summary(), path + "\n" + own.Report.ToText());
            }
        }

        [Test]
        public void AnOperationSettingsAssetWithNoLineLengthIsAnErrorAtTheField() {
            var path = CreateAsset<OperationSettings>("NoLines", settings => settings.maximumLineLength = 0);

            var result = _host.Run("core validate --path " + path, OperationCaller.Development(),
                ObservationContext.Discard).Result;

            StringAssert.DoesNotContain("does not implement IAuthoredDefinition", result.Text);
            StringAssert.StartsWith("failed: 1 error in 1 asset", result.Text);
            Assert.IsTrue(DefinitionReportCache.TryGet(path, out var run), result.Text);
            var finding = run.Report.Findings.Single(each => each.Code == LineLengthCode);
            Assert.AreEqual(FindingSeverity.Error, finding.Severity);
            Assert.AreEqual(nameof(OperationSettings.maximumLineLength), finding.Location);
        }

        [Test]
        public void AnOperationSettingsAssetWithDraftsOutsideAssetsIsAnErrorAtTheField() {
            var outside = CreateAsset<OperationSettings>("Outside",
                settings => settings.draftsFolder = "Library/Drafts");
            var unset = CreateAsset<OperationSettings>("Unset", settings => settings.draftsFolder = string.Empty);
            var runner = new DefinitionValidationRunner();

            var finding = runner.Validate(outside).Report.Findings.Single(each => each.Code == DraftsFolderCode);
            Assert.AreEqual(FindingSeverity.Error, finding.Severity);
            Assert.AreEqual(nameof(OperationSettings.draftsFolder), finding.Location);
            Assert.Throws<InvalidOperationException>(
                () => DefinitionDrafts.Folder(AssetDatabase.LoadAssetAtPath<OperationSettings>(outside)));
            Assert.IsTrue(runner.Validate(unset).Report.IsEmpty);
        }

        [UnityTest]
        public IEnumerator AnInspectorShowingOperationSettingsDrawsTheBannerAboveItsFields() {
            var path = CreateAsset<OperationSettings>("Shown");
            var previous = Selection.activeObject;
            Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(path);
            var inspector = InspectorTestWindow.Open();

            try {
                yield return InspectorTestWindow.Frames();
                DefinitionInspectorBanner.Refresh();
                var banner = inspector.Banner;
                Assert.IsNotNull(banner, "no definition banner in the Inspector");
                Assert.IsTrue(banner.Query<Button>().ToList()
                    .Any(button => button.text == DefinitionInspectorBanner.RunChecksText));
                var host = inspector.MainContainer;
                Assert.AreSame(host, banner.parent);
                Assert.AreEqual(0, host.IndexOf(banner));
                var field = host.Query<PropertyField>().ToList()
                    .FirstOrDefault(each => each.bindingPath == nameof(OperationSettings.maximumLineLength));
                Assert.IsNotNull(field, "the Inspector drew no maximumLineLength field");
                Assert.IsFalse(banner.Contains(field));
            }
            finally {
                inspector.Dispose();
                Selection.activeObject = previous;
            }
        }

        private string CreateAsset<T>(string name, Action<T> author = null) where T : ScriptableObject {
            var asset = ScriptableObject.CreateInstance<T>();
            author?.Invoke(asset);
            var path = _folder.Path + "/" + name + ".asset";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return path;
        }

        [RegisteredDefinitionCheck(PaletteCheckName)]
        private sealed class PaletteContrastCheck<TPalette> : IDefinitionCheck<TPalette>
            where TPalette : ScriptableObject {
            public void Check(TPalette definition, ValidationReport report) {
                report.Information(PaletteCheckName, "seen");
            }
        }

        private sealed class ColorPalette : ScriptableObject { }
    }
}
