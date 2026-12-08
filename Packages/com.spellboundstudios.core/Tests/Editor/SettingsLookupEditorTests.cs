// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Settings;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsLookupEditorTests {
        private static readonly string ConfigObjectKey = typeof(RetryTestSettings).FullName;

        private SettingsLookupState _state;
        private AuthoringTestFolder _folder;
        private RetryTestSettings _stored;
        private RetryTestSettings _announcing;
        private SettingsManifest _manifest;

        [SetUp]
        public void StoreAnAssetInProjectSettingsAndListAnotherInAManifest() {
            _state = new SettingsLookupState(true);
            _folder = new AuthoringTestFolder();
            _stored = ScriptableObject.CreateInstance<RetryTestSettings>();
            _stored.attempts = 7;
            AssetDatabase.CreateAsset(_stored, _folder.Path + "/StoredRetrySettings.asset");
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, _stored, true);
            _announcing = ScriptableObject.CreateInstance<RetryTestSettings>();
            _announcing.attempts = 9;
            _manifest = SettingsLookupState.Manifest((typeof(RetryTestSettings), _announcing));
            SettingsLookup.Announce(_manifest);
        }

        [TearDown]
        public void RemoveTheStoredAndListedAssets() {
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            Object.DestroyImmediate(_manifest);
            Object.DestroyImmediate(_announcing);
            _folder.Dispose();
            _state.Dispose();
        }

        [Test]
        public void GetReturnsTheAssetStoredInProjectSettings() {
            Assert.AreSame(_stored, CoreKit.Settings.Get<RetryTestSettings>(),
                "The editor answered with something other than the asset stored in Project Settings.");
        }

        [Test]
        public void TryGetReturnsTrueWithTheAssetStoredInProjectSettings() {
            var found = CoreKit.Settings.TryGet(out RetryTestSettings settings);

            Assert.IsTrue(found, "TryGet missed the asset stored in Project Settings.");
            Assert.AreSame(_stored, settings);
        }

        [Test]
        public void AManifestChangesNothingInTheEditor() {
            CoreKit.Settings.Get<RetryTestSettings>();

            Assert.IsEmpty(_state.Changes, "A manifest's announcement raised Changed in the editor.");
        }

        [Test]
        public void AttachingTheProjectSettingsReaderRaisesChangedForAKeptDefault() {
            SettingsLookup.ReadStoredAssetsWith(null);

            try {
                var kept = CoreKit.Settings.Get<RetryTestSettings>();
                Assert.AreNotSame(_stored, kept, "The lookup read Project Settings with no reader attached.");
            }
            finally {
                SettingsLookup.ReadStoredAssetsWith(SettingsConfigObjects.Find);
            }

            Assert.AreEqual(1, _state.Changes.Count, "Attaching the reader did not raise Changed once.");
            Assert.AreEqual(typeof(RetryTestSettings), _state.Changes[0].type);
            Assert.AreSame(_stored, _state.Changes[0].instance);
            Assert.AreSame(_stored, CoreKit.Settings.Get<RetryTestSettings>());
        }
    }
}
