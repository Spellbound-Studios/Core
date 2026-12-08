// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Settings;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsPageCreateTests {
        private static readonly string Key = typeof(PageTestSettings).FullName;

        private SettingsLookupState _lookup;
        private AuthoringTestFolder _folder;
        private Object _storedBefore;

        [SetUp]
        public void StartFromDefaults() {
            _lookup = new SettingsLookupState(true);
            _folder = new AuthoringTestFolder();
            EditorBuildSettings.TryGetConfigObject(Key, out _storedBefore);
            EditorBuildSettings.RemoveConfigObject(Key);
        }

        [TearDown]
        public void RestoreProjectSettings() {
            EditorBuildSettings.RemoveConfigObject(Key);

            if (_storedBefore != null) {
                EditorBuildSettings.AddConfigObject(Key, _storedBefore, true);
            }

            _folder.Dispose();
            _lookup.Dispose();
        }

        [Test]
        public void TheCreateDialogOpensAtTheSettingsFolder() {
            Assert.AreEqual("Assets/Settings", SettingsAssignments.DialogFolder);
        }

        [Test]
        public void CreatingFromARowShowingDefaultsMakesTheAssetAndTheRowShowsIt() {
            var page = new SettingsPage(new[] { typeof(PageTestSettings) }, SettingsTypes.OwnerOf);
            var row = page.Q<SettingsRow>();
            Assert.AreEqual("Defaults", row.Q<Label>(className: SettingsPage.AssetClassName).text);
            var path = _folder.Path + "/Page Settings.asset";

            row.CreateAt(path);

            var made = AssetDatabase.LoadAssetAtPath<PageTestSettings>(path);
            Assert.IsNotNull(made, "No asset was made at " + path + ".");
            Assert.AreEqual(2, made.rounds, "The made asset does not carry the class's own values.");
            Assert.AreEqual(path, row.Q<Label>(className: SettingsPage.AssetClassName).text);
            Assert.AreSame(made, row.Q<ObjectField>(className: SettingsPage.AssignClassName).value);
            Assert.IsTrue(EditorBuildSettings.TryGetConfigObject(Key, out PageTestSettings stored),
                "Project Settings does not point at the made asset.");
            Assert.AreSame(made, stored);
            Assert.AreSame(made, CoreKit.Settings.Get<PageTestSettings>());
        }

        [Test]
        public void CreatingRaisesChangedOnceWithTheMadeAsset() {
            var page = new SettingsPage(new[] { typeof(PageTestSettings) }, SettingsTypes.OwnerOf);
            var path = _folder.Path + "/Page Settings.asset";

            page.Q<SettingsRow>().CreateAt(path);

            var changes = _lookup.Changes.Where(change => change.type == typeof(PageTestSettings)).ToList();
            Assert.AreEqual(1, changes.Count, "Creating did not raise Changed once.");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<SettingsAsset>(path), changes[0].instance);
        }
    }
}
