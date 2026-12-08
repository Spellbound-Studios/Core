// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsPageAssignTests {
        private static readonly string Key = typeof(PageTestSettings).FullName;

        private SettingsLookupState _lookup;
        private AuthoringTestFolder _folder;
        private Object _storedBefore;
        private PageTestSettings _existing;
        private ControlTestWindow _window;

        [SetUp]
        public void MakeAnExistingAsset() {
            _lookup = new SettingsLookupState(true);
            _folder = new AuthoringTestFolder();
            EditorBuildSettings.TryGetConfigObject(Key, out _storedBefore);
            EditorBuildSettings.RemoveConfigObject(Key);
            _existing = ScriptableObject.CreateInstance<PageTestSettings>();
            AssetDatabase.CreateAsset(_existing, _folder.Path + "/Existing Page Settings.asset");
            AssetDatabase.SaveAssets();
        }

        [TearDown]
        public void RestoreProjectSettings() {
            if (_window != null) {
                _window.Close();
                _window = null;
            }

            EditorBuildSettings.RemoveConfigObject(Key);

            if (_storedBefore != null) {
                EditorBuildSettings.AddConfigObject(Key, _storedBefore, true);
            }

            AssetDatabase.SaveAssets();
            _folder.Dispose();
            _lookup.Dispose();
        }

        [Test]
        public void PickingAnAssetWithAssignPointsProjectSettingsAtItAndChangesNoOtherFile() {
            var row = OpenRow();
            AssetDatabase.SaveAssets();
            var before = Snapshot();

            row.Q<ObjectField>(className: SettingsPage.AssignClassName).value = _existing;
            AssetDatabase.SaveAssets();

            CollectionAssert.IsEmpty(before.Differences(Snapshot()));
            Assert.IsTrue(EditorBuildSettings.TryGetConfigObject(Key, out PageTestSettings stored),
                "Project Settings does not point at the picked asset.");
            Assert.AreSame(_existing, stored);
            Assert.AreSame(_existing, CoreKit.Settings.Get<PageTestSettings>());
            Assert.AreEqual(AssetDatabase.GetAssetPath(_existing),
                row.Q<Label>(className: SettingsPage.AssetClassName).text);
        }

        [Test]
        public void PickingAnAssetRaisesChangedOnceWithIt() {
            var row = OpenRow();

            row.Q<ObjectField>(className: SettingsPage.AssignClassName).value = _existing;

            var changes = _lookup.Changes.Where(change => change.type == typeof(PageTestSettings)).ToList();
            Assert.AreEqual(1, changes.Count, "Assigning did not raise Changed once.");
            Assert.AreSame(_existing, changes[0].instance);
        }

        [Test]
        public void ClearingTheAssignFieldShowsDefaultsAgain() {
            var row = OpenRow();
            var assign = row.Q<ObjectField>(className: SettingsPage.AssignClassName);
            assign.value = _existing;

            assign.value = null;

            Assert.IsFalse(EditorBuildSettings.GetConfigObjectNames().Contains(Key),
                "Project Settings still points at an asset after the field was cleared.");
            Assert.AreEqual("Defaults", row.Q<Label>(className: SettingsPage.AssetClassName).text);
            Assert.IsFalse(CoreKit.Settings.TryGet(out PageTestSettings _));
        }

        private SettingsRow OpenRow() {
            var page = new SettingsPage(new[] { typeof(PageTestSettings) }, SettingsTypes.OwnerOf);
            _window = ControlTestWindow.Open(page);
            Assert.IsNotNull(page.panel, "The test window gave the page no panel.");
            return page.Q<SettingsRow>();
        }

        private static FileSystemSnapshot Snapshot() {
            return FileSystemSnapshot.Take(new[] { "Assets" }, new[] { "Assets" });
        }
    }
}
