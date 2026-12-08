// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsRenamedTypeTests {
        private const string OldKey = "Spellbound.Core.Editor.Tests.RetiredPageTestSettings";
        private static readonly string NewKey = typeof(PageTestSettings).FullName;

        private SettingsLookupState _lookup;
        private Log.SinkSuspension _suspension;
        private RecordingLogSink _log;
        private AuthoringTestFolder _folder;
        private Object _storedBefore;
        private PageTestSettings _asset;

        [SetUp]
        public void StoreAnAssetUnderARetiredTypeName() {
            _lookup = new SettingsLookupState(true);
            _folder = new AuthoringTestFolder();
            EditorBuildSettings.TryGetConfigObject(NewKey, out _storedBefore);
            EditorBuildSettings.RemoveConfigObject(NewKey);
            _asset = ScriptableObject.CreateInstance<PageTestSettings>();
            AssetDatabase.CreateAsset(_asset, _folder.Path + "/Renamed Page Settings.asset");
            EditorBuildSettings.AddConfigObject(OldKey, _asset, true);
            _suspension = Log.SuspendSinks();
            _log = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(_log, null, LogLevel.Verbose);
            SessionState.EraseBool(SettingsAssignments.ConflictSessionKey(OldKey, NewKey));
        }

        [TearDown]
        public void RestoreProjectSettings() {
            Log.ClearSinks();
            _suspension.Dispose();
            EditorBuildSettings.RemoveConfigObject(OldKey);
            EditorBuildSettings.RemoveConfigObject(NewKey);

            if (_storedBefore != null) {
                EditorBuildSettings.AddConfigObject(NewKey, _storedBefore, true);
            }

            SessionState.EraseBool(SettingsAssignments.ConflictSessionKey(OldKey, NewKey));
            _folder.Dispose();
            _lookup.Dispose();
        }

        [Test]
        public void OpeningThePageStoresTheAssetUnderTheNewNameWithOneWarning() {
            SettingsPageProvider.Create().activateHandler(string.Empty, new VisualElement());

            AssertMovedWithOneWarning();
        }

        [Test]
        public void StartingABuildStoresTheAssetUnderTheNewNameWithOneWarning() {
            new RenamedSettingsBuildStep().OnPreprocessBuild(null);

            AssertMovedWithOneWarning();
        }

        [Test]
        public void TheBuildMovesTheAssetBeforeTheStepThatPreloadsAssignedAssets() {
            Assert.IsTrue(typeof(IPreprocessBuildWithContext).IsAssignableFrom(typeof(RenamedSettingsBuildStep)));
            Assert.Less(new RenamedSettingsBuildStep().callbackOrder, new PreloadedSettingsBuildStep().callbackOrder);
        }

        [Test]
        public void OpeningThePageAgainMovesNothingAndWarnsNoMore() {
            SettingsPageProvider.Create().activateHandler(string.Empty, new VisualElement());
            SettingsPageProvider.Create().activateHandler(string.Empty, new VisualElement());

            AssertMovedWithOneWarning();
        }

        [Test]
        public void TheMovedAssetShowsOnItsRowAndRaisesChanged() {
            var root = new VisualElement();

            SettingsPageProvider.Create().activateHandler(string.Empty, root);

            var row = root.Query<SettingsRow>().Where(candidate => candidate.SettingsType == typeof(PageTestSettings))
                .First();
            var shown = row.Q<Label>(className: SettingsPage.AssetClassName).text;
            Assert.AreEqual(AssetDatabase.GetAssetPath(_asset), shown);
            Assert.IsTrue(_lookup.Changes.Any(change =>
                change.type == typeof(PageTestSettings) && ReferenceEquals(change.instance, _asset)));
        }

        [Test]
        public void AnAssetUnderItsOwnTypeNameStaysWithNoWarning() {
            EditorBuildSettings.RemoveConfigObject(OldKey);
            EditorBuildSettings.AddConfigObject(NewKey, _asset, true);

            SettingsAssignments.MoveAssetsOfRenamedTypes(true);

            Assert.IsTrue(EditorBuildSettings.TryGetConfigObject(NewKey, out PageTestSettings stored));
            Assert.AreSame(_asset, stored);
            Assert.AreEqual(0, _log.CountOf(LogLevel.Warning));
        }

        [Test]
        public void WhenTheNewNameHoldsAnotherAssetOpeningThePageKeepsBothAndWarnsOncePerSession() {
            var holding = HoldTheNewNameWithAnotherAsset();

            SettingsPageProvider.Create().activateHandler(string.Empty, new VisualElement());
            SettingsPageProvider.Create().activateHandler(string.Empty, new VisualElement());

            AssertBothKept(holding);
            AssertConflictWarnings(1, holding);
        }

        [Test]
        public void WhenTheNewNameHoldsAnotherAssetEachBuildWarnsOnce() {
            var holding = HoldTheNewNameWithAnotherAsset();

            new RenamedSettingsBuildStep().OnPreprocessBuild(null);
            new RenamedSettingsBuildStep().OnPreprocessBuild(null);

            AssertBothKept(holding);
            AssertConflictWarnings(2, holding);
        }

        private PageTestSettings HoldTheNewNameWithAnotherAsset() {
            var holding = ScriptableObject.CreateInstance<PageTestSettings>();
            AssetDatabase.CreateAsset(holding, _folder.Path + "/Current Page Settings.asset");
            EditorBuildSettings.AddConfigObject(NewKey, holding, true);
            return holding;
        }

        private void AssertBothKept(PageTestSettings holding) {
            Assert.IsTrue(EditorBuildSettings.TryGetConfigObject(OldKey, out PageTestSettings old),
                "The old name lost its asset.");
            Assert.AreSame(_asset, old);
            Assert.IsTrue(EditorBuildSettings.TryGetConfigObject(NewKey, out PageTestSettings current));
            Assert.AreSame(holding, current);
        }

        private void AssertConflictWarnings(int expected, PageTestSettings holding) {
            var warnings = _log.Entries.Where(entry => entry.Level == LogLevel.Warning).ToList();
            var lines = string.Join("\n", _log.Entries.Select(entry => entry.ToString()));
            Assert.AreEqual(expected, warnings.Count, lines);

            foreach (var warning in warnings) {
                StringAssert.Contains(OldKey, warning.Message);
                StringAssert.Contains(NewKey, warning.Message);
                StringAssert.Contains(AssetDatabase.GetAssetPath(_asset), warning.Message);
                StringAssert.Contains(AssetDatabase.GetAssetPath(holding), warning.Message);
            }
        }

        private void AssertMovedWithOneWarning() {
            Assert.IsTrue(EditorBuildSettings.TryGetConfigObject(NewKey, out PageTestSettings stored),
                "The asset is not stored under the type's new name.");
            Assert.AreSame(_asset, stored);
            CollectionAssert.DoesNotContain(EditorBuildSettings.GetConfigObjectNames(), OldKey);
            var warnings = _log.Entries.Where(entry => entry.Level == LogLevel.Warning).ToList();
            Assert.AreEqual(1, warnings.Count, string.Join("\n", _log.Entries.Select(entry => entry.ToString())));
            StringAssert.Contains(OldKey, warnings[0].Message);
            StringAssert.Contains(NewKey, warnings[0].Message);
        }
    }
}
